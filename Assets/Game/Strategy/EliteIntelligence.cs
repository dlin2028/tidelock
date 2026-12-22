using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Store observations, never a live enemy reference across decisions.
        readonly struct Report
        {
            public readonly Spec Spec;
            public readonly Vector2 Point;
            public readonly int Tick;
            public readonly float Hull, Surface, AirDefense;
            public readonly Targets Category;

            public Report(Unit u, int tick, bool visual)
            {
                Spec = u.Def;
                Point = u.Pos;
                Tick = tick;
                Category = CombatCategory(u);
                Hull = visual ? u.HP + u.Shield : Spec.HP + Spec.Shield;
                Surface = visual && !u.Ready ? 0 : FightingPower(Spec, Hull, Targets.Surface);
                AirDefense = visual && !u.Ready ? 0 : FightingPower(Spec, Hull, Targets.Air);
            }
        }

        struct Front
        {
            public float Friendly, Hostile, Flak, Assets;
        }

        enum Duty { Main, Raid, Reserve }

        sealed class OperationsPlan
        {
            public readonly ReservePolicy Reserves;
            public bool DefendByDefault => Reserves == ReservePolicy.DefenseFirst;
            public OperationsPlan(ReservePolicy reserves) => Reserves = reserves;

            // Rebuilt each decision before evaluating what the remaining force can attack.
            public readonly List<(float Distance, int Index)> ByDistance = new();
            public readonly HashSet<int> Defenders = new();
            public bool MainAttack => !DefendByDefault || Main != 0 &&
                (Main != Raid || !Assignments.ContainsValue(Duty.Raid));
            public readonly Dictionary<int, Report> Reports = new();
            public readonly Dictionary<int, Front> Fronts = new();
            public readonly Dictionary<int, int> Scouted = new();
            public readonly List<int> Expired = new();
            public readonly Dictionary<int, Duty> Assignments = new();
            public readonly List<Unit> Line = new();
            public readonly List<Unit> Bombers = new();
            public int Main, Raid, Strike, Finish, RetreatUntil, MobileAir, EnemyAA, Forts;
            public int NextPush, HoldUntil, NextRoute;
            public Vector2 Approach, RouteGoal;
            public Vector2 Defense, Rally;
            public bool Defending;
            public Rule Rule;
            public float Force, StrikeDamage;

            public void Hash(ref ReplayHash hash)
            {
                hash.Add(Main); hash.Add(Raid); hash.Add(Strike);
                hash.Add(RetreatUntil); hash.Add(NextPush); hash.Add(HoldUntil); hash.Add(Rally);
                hash.Add(Approach); hash.Add(RouteGoal); hash.Add(NextRoute);
                hash.Add(Assignments.Count);
                foreach (var pair in Assignments) { hash.Add(pair.Key); hash.Add((int)pair.Value); }
                hash.Add(Reports.Count);
                foreach (var item in Reports)
                {
                    var r = item.Value;
                    hash.Add(item.Key); hash.Add(r.Tick); hash.Add(r.Spec.Id); hash.Add(r.Point);
                    hash.Add((int)r.Category); hash.Add(r.Hull); hash.Add(r.Surface); hash.Add(r.AirDefense);
                }
                hash.Add(Scouted.Count);
                foreach (var item in Scouted) { hash.Add(item.Key); hash.Add(item.Value); }
            }
        }

        // Approximate the force that can trade fire together. A unit that cannot
        // hit the relevant domain adds no strength, regardless of tech level.
        static float DamageRate(Spec spec, Targets against, out float range)
        {
            float rate = 0;
            range = 0;
            foreach (var g in spec.Guns)
            {
                if ((g.Hits & against) == 0 || CombatIntercepts(g) || CombatManual(g)) continue;
                range = Mathf.Max(range, g.Range);
                rate += g.Damage * g.Salvo / Mathf.Max(Dt, g.Reload + (g.Salvo - 1) * g.SalvoDelay);
            }
            return rate;
        }

        static float FightingPower(Spec spec, float hull, Targets against)
        {
            float rate = DamageRate(spec, against, out float range);
            return Mathf.Sqrt(Mathf.Max(0, rate * hull)) * Mathf.Clamp(.65f + range / 100, .75f, 1.65f);
        }

        int FrontKey(Vector2 p) => Bin(p.y) / 2 * across + Bin(p.x) / 2;

        Front LocalFront(OperationsPlan plan, Vector2 p)
        {
            plan.Fronts.TryGetValue(FrontKey(p), out var result);
            return result;
        }

        void Influence(OperationsPlan plan, Vector2 point, float friendly, float enemy, float flak,
            float assets, float reach)
        {
            // 64-unit sectors. Discount reinforcements beyond immediate weapon range.
            float radius = Mathf.Clamp(reach + 40, 70, 198);
            int right = Bin(point.x + radius) / 2, top = Bin(point.y + radius) / 2;
            for (int y = Bin(point.y - radius) / 2; y <= top; y++)
                for (int x = Bin(point.x - radius) / 2; x <= right; x++)
                {
                    var center = new Vector2((x * 2 + 1) * Cell, (y * 2 + 1) * Cell);
                    float weight = Mathf.Clamp01((radius + Cell - Vector2.Distance(center, point)) / (Cell * 2));
                    if (weight <= 0) continue;
                    int key = y * across + x;
                    plan.Fronts.TryGetValue(key, out var f);
                    f.Friendly += friendly * weight;
                    f.Hostile += enemy * weight;
                    f.Flak += flak * weight;
                    f.Assets += assets * weight;
                    plan.Fronts[key] = f;
                }
        }

        void StrategyIntelligence(Player player, StrategyBrain brain, Vector2 home, Vector2 enemy, bool wave)
        {
            var plan = brain.Operations;
            plan.Rule = Config.Mode == Rule.Scenario ? strategyScenario?.Elimination ?? Rule.Assassination : Config.Mode;
            plan.Fronts.Clear();
            plan.Line.Clear();
            plan.Bombers.Clear();
            plan.Force = plan.StrikeDamage = 0;
            plan.Forts = plan.EnemyAA = plan.MobileAir = 0;
            foreach (var u in brain.Contacts)
                plan.Reports[u.Id] = new Report(u, Tick, Seen(player.Id, u) == Visibility.Visible);

            plan.Expired.Clear();
            foreach (var item in plan.Reports)
            {
                var r = item.Value;
                int age = Tick - r.Tick;
                int lifetime = brain.Skill.MemoryTicks(r.Spec);
                if (age >= lifetime || age > 0 && Lit(player.Id, r.Point))
                {
                    plan.Expired.Add(item.Key);
                    continue;
                }
                float confidence = 1 - (float)age / lifetime;
                if (r.Category == Targets.Air && age < 120)
                {
                    // Size the response to a spotted air experimental in T3 fighter hulls.
                    // A wounded contact needs fewer interceptors. Unarmed transports count once.
                    bool experimental = ReplayVersion >= Tape.FactionBalanceVersion &&
                        r.Spec.Tier == 4 && r.Spec.Guns.Length != 0;
                    plan.MobileAir += experimental ? Mathf.Max(1, Mathf.CeilToInt(r.Hull / 2250f)) : 1;
                }
                if (r.AirDefense > 0) plan.EnemyAA++;
                if (r.Spec.Building && r.Surface > 0) plan.Forts++;
                DamageRate(r.Spec, Targets.All, out float reach);
                Influence(plan, r.Point, 0, r.Surface * confidence, r.AirDefense * confidence, 0, reach);
            }
            foreach (int id in plan.Expired) plan.Reports.Remove(id);

            // Team vision is shared by the match. Count nearby allied forces
            // and defend their industry without issuing orders to their units.
            if (Players.Length > 2)
                foreach (var ally in Units)
                {
                    if (ally.Owner == player.Id || !Allies(player.Id, ally.Owner) || !ally.Ready || ally.Off) continue;
                    float assets = ally.Role is Role.Commander or Role.Factory ? 3 : ally.Def.Building ? .5f : 0;
                    float power = FightingPower(ally.Def, ally.HP + ally.Shield, Targets.Surface);
                    if (power + assets > 0) Influence(plan, ally.Pos, power, 0, 0, assets, StrategyRange(ally));
                }
            foreach (var site in brain.Economy.Buildings)
                Influence(plan, site.Pos, site.Ready ? FightingPower(site.Def, site.HP + site.Shield, Targets.Surface) : 0,
                    0, 0, site.Role == Role.Factory ? 4 : 1, StrategyRange(site));
            var commander = Get(player.Commander);
            if (commander != null)
                Influence(plan, commander.Pos, FightingPower(commander.Def, commander.HP + commander.Shield, Targets.Surface),
                    0, 0, 5, StrategyRange(commander));
            foreach (var u in brain.Army)
            {
                if (u.Launch != null || u.Paused || u.Off) continue;
                if (u.Layer == Layer.Air)
                {
                    float dps = DamageRate(u.Def, Targets.Ground, out _);
                    if (dps > 0 && u.Role != Role.Scout && !EliteServicing(u, brain))
                    {
                        plan.Bombers.Add(u);
                        plan.StrikeDamage += dps * 10;
                    }
                    continue;
                }
                float strength = FightingPower(u.Def, u.HP + u.Shield, Targets.Surface);
                if (strength <= 0) continue;
                Influence(plan, u.Pos, strength, 0, 0, 0, StrategyRange(u) + Mathf.Min(30, u.Def.Speed * 4));
                if (StrategySea(u.Layer) || u.Role is Role.Scout or Role.Radar) continue;
                plan.Line.Add(u);
                plan.Force += strength;
            }
            foreach (var deposit in Map.Deposits)
                if (Lit(player.Id, deposit.Pos)) plan.Scouted[FrontKey(deposit.Pos)] = Tick;
            if (Lit(player.Id, enemy)) plan.Scouted[FrontKey(enemy)] = Tick;
            EliteObjectives(brain, home);
            if (wave) return;
            EliteGroups(plan, player.Id, brain.Skill);
            if (!plan.DefendByDefault || plan.Main != 0) EliteApproach(brain, home, enemy);
        }

        bool EliteRoadClear(OperationsPlan plan, Vector2 start, List<Vector2> path)
        {
            foreach (var end in path)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) / Cell));
                for (int i = 1; i <= steps; i++)
                {
                    var f = LocalFront(plan, Vector2.Lerp(start, end, (float)i / steps));
                    if (f.Hostile > 30 + .8f * f.Friendly) return false;
                }
                start = end;
            }
            return true;
        }

        Vector2 EliteScout(OperationsPlan plan, Unit scout, Vector2 enemy)
        {
            bool air = scout.Layer == Layer.Air;
            Vector2 goal = enemy;
            float best = 0;
            if (plan.Reports.TryGetValue(plan.Strike, out var strike) && Tick > strike.Tick + 30)
                goal = strike.Point;
            if (!plan.Scouted.TryGetValue(FrontKey(goal), out int last) || Tick - last > 180)
                return goal;
            foreach (var deposit in Map.Deposits)
            {
                var point = deposit.Pos;
                if (!air && !Map.Pass(point, scout.Layer, scout.Def.Radius)) continue;
                int age = plan.Scouted.TryGetValue(FrontKey(point), out int seen) ? Tick - seen : 600;
                float score = Mathf.Min(age, 600) / (80 + Vector2.Distance(scout.Pos, point) +
                    .6f * Vector2.Distance(point, enemy) + (air ? LocalFront(plan, point).Flak : 0));
                if (score > best) { best = score; goal = point; }
            }
            return goal;
        }
    }
}
