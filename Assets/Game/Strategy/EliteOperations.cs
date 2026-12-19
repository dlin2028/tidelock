using UnityEngine;

namespace Tide
{
    public partial class World
    {
        static float EliteObjectiveValue(Spec d, Rule rule)
        {
            if (rule == Rule.Supremacy && (d.Builder || d.Factory != Branch.None)) return 220 + d.Tier * 20;
            if (d.Role == Role.Commander && rule == Rule.Assassination) return 145;
            return d.Role switch
            {
                Role.Silo or Role.Supergun => 190,
                Role.AntiNuke => 120,
                Role.Extractor or Role.Fabricator => 65 + d.MassIn * 4,
                Role.Engineer => 95,
                Role.Factory => 85 + d.Tier * 12,
                Role.Generator or Role.Hydro or Role.Reactor => 60 + d.Tier * 20,
                Role.Turret or Role.Artillery or Role.AA => 55,
                _ => rule == Rule.Annihilation ? 45 + d.Tier * 7 : 15 + d.Tier * 7
            };
        }

        static bool EliteIntercepted(ElitePlan plan, Vector2 point)
        {
            foreach (var r in plan.Reports.Values)
                if (r.Spec.Role == Role.AntiNuke)
                    foreach (var gun in r.Spec.Guns)
                        if (gun.Kind == ShotKind.AntiNuke && (point - r.Point).sqrMagnitude < gun.Range * gun.Range)
                            return true;
            return false;
        }

        void EliteObjectives(ElitePlan plan, Vector2 home, Vector2 enemy)
        {
            int main = 0, raid = 0, strike = 0;
            float priority = 0, soft = 0, air = 0, danger = 0;
            plan.Finish = 0;
            plan.Defending = false;
            plan.Defense = home;
            foreach (var item in plan.Reports)
            {
                int id = item.Key;
                var r = item.Value;
                var f = LocalFront(plan, r.Point);
                float distance = Vector2.Distance(home, r.Point);
                float urgency = (f.Assets + (distance < 105 ? 10 : 0)) * r.Surface / (100 + f.Friendly);
                if (urgency > danger && Tick - r.Tick < 65)
                {
                    plan.Defending = true;
                    plan.Defense = r.Point;
                    danger = urgency;
                }
                if ((r.Category & Targets.Surface) == 0) continue;
                bool commander = plan.Rule == Rule.Assassination && r.Spec.Role == Role.Commander;
                bool objective = strategyScenario?.Goal == ScenarioGoal.Destroy && strategyObjective == id &&
                    r.Tick == Tick;
                float value = EliteObjectiveValue(r.Spec, plan.Rule) / (1 + (Tick - r.Tick) * .002f);
                // Commit a snipe only on current intel, when a strike or nearby army can finish.
                if (objective || commander && r.Tick == Tick &&
                    (plan.StrikeDamage > r.Hull * .85f && plan.StrikeDamage > f.Flak * 4 ||
                     f.Friendly > f.Hostile * .8f || r.Hull < r.Spec.HP * .28f && plan.Force > 300))
                {
                    value += 900;
                    plan.Finish = id;
                }
                float resistance = Mathf.Max(0, f.Hostile - f.Friendly);
                float weight = value / (1 + distance / Size + resistance / (300 + plan.Force));
                if (plan.Main == id) weight *= 1.35f;
                if (weight > priority) { priority = weight; main = id; }
                if (r.Spec.Role is Role.Extractor or Role.Engineer or Role.Fabricator or Role.Generator)
                {
                    float exposed = value * (id == plan.Raid ? 1.35f : 1) / (1 + resistance / 95 + distance / Size);
                    if (exposed > soft) { soft = exposed; raid = id; }
                }
                float opportunity = value * (id == plan.Strike ? 1.25f : 1) /
                    (1 + f.Flak / (130 + plan.Bombers.Count * 35) + Mathf.Min(2, r.Hull / 4500));
                if (opportunity > air) { air = opportunity; strike = id; }
            }
            plan.Main = main;
            plan.Raid = raid;
            plan.Strike = strike;
            if (plan.Line.Count == 0) { plan.Rally = home; plan.HoldUntil = 0; return; }

            // A retreating front gets time to reform. Fresh reinforcements join
            // the same approach instead of trickling through a defended choke.
            var lead = plan.Line[0];
            var local = LocalFront(plan, lead.Pos);
            if (Tick >= plan.HoldUntil && local.Hostile > 1.5f * local.Friendly + 90 &&
                (lead.Pos - home).sqrMagnitude > 110 * 110 && plan.Finish == 0)
            {
                plan.Rally = Vector2.MoveTowards(lead.Pos, home, 82);
                plan.HoldUntil = Tick + 110;
            }
        }

        static bool EliteServicing(Unit u, StrategyBrain brain) => brain.Count(Role.Staging) > 0 &&
            (u.HP < u.MaxHP * .48f || u.Def.Fuel > 0 && u.Fuel < u.Def.Fuel * .18f);

        void EliteTravel(Unit u, Vector2 destination, ActionKind kind, float spread = 0)
        {
            var order = u.First;
            if (spread > 0) destination += StrategyPolar(u.Id * 137.508f, spread);
            destination = Map.Clamp(destination);
            if (order != null && order.Kind == kind && (order.Pos - destination).sqrMagnitude < 10 * 10 &&
                Tick - order.Started < 160) return;
            if ((u.Pos - destination).sqrMagnitude < 5 * 5)
            {
                if (order != null && (order.Pos - destination).sqrMagnitude > 18 * 18) StrategySend(u, ActionKind.Stop);
                return;
            }
            if (u.Layer == Layer.Air || StrategyOpenGoal(u, destination, 32, out destination))
                StrategySend(u, kind, destination);
        }

        // Only issue targeted orders for confirmed contacts. Old reports provide
        // search coordinates, even if the original object has since moved or died.
        Unit EliteContact(StrategyBrain brain, int id)
        {
            if (id == 0 || !brain.Elite.Reports.TryGetValue(id, out var report) || report.Tick != Tick) return null;
            foreach (var contact in brain.Contacts)
                if (contact.Id == id) return contact;
            return null;
        }

        void EliteOrders(Player player, StrategyBrain brain, Vector2 home, Vector2 enemy)
        {
            var plan = brain.Elite;
            float aggression = Mathf.Clamp(brain.Tuning?.Aggression ?? 1, .2f, 3);
            int opening = brain.Tuning?.AssaultAt ?? 0;
            bool ready = Tick >= (opening > 0 ? opening * 10 : 120 / aggression);
            int minimum = Mathf.Max(2, Mathf.CeilToInt(2 / aggression));
            int count = plan.Line.Count;
            int reserve = count >= 7 ? Mathf.Min(5, count / 6) : 0;
            int raiders = count >= 5 && plan.Raid != 0 ? Mathf.Min(5, count / 4) : 0;
            int rank = 0;
            Vector2 main = plan.Reports.TryGetValue(plan.Main, out var front) ? front.Point : enemy;
            Vector2 flank = plan.Reports.TryGetValue(plan.Raid, out var soft) ? soft.Point : main;
            Vector2 bombing = plan.Reports.TryGetValue(plan.Strike, out var report) ? report.Point : enemy;
            Unit finish = EliteContact(brain, plan.Finish);
            Unit strike = finish ?? EliteContact(brain, plan.Strike);
            Unit raider = EliteContact(brain, plan.Raid);
            Unit intercept = brain.Battle.Air;
            foreach (var u in brain.Army)
            {
                if (u.Paused || u.Off || u.Launch != null || u.Role == Role.Transport) continue;
                bool air = u.Layer == Layer.Air, ship = StrategySea(u.Layer);
                int index = rank < count && plan.Line[rank] == u ? rank++ : -1;
                if (air && EliteServicing(u, brain))
                {
                    if (u.First != null) StrategySend(u, ActionKind.Stop);
                    continue;
                }
                if (u.Role is Role.Scout or Role.Radar)
                {
                    if (u.First == null || Tick - u.First.Started >= 110)
                        EliteTravel(u, EliteScout(plan, u, enemy), ActionKind.Move, 5);
                    continue;
                }
                if (air && u.Role == Role.Fighter)
                {
                    if (intercept != null && StrategyAttack(u, intercept)) continue;
                    Vector2 screen = plan.Defending ? plan.Defense : plan.Bombers.Count > 0 ?
                        plan.Bombers[0].Pos : Vector2.Lerp(home, enemy, .3f);
                    EliteTravel(u, screen, ActionKind.Patrol, 15);
                    continue;
                }
                if (air && u.Role != Role.TorpedoBomber)
                {
                    if (brain.Threat != null && finish == null && StrategyAttack(u, brain.Threat)) continue;
                    if (ready && (plan.Bombers.Count >= 2 || Tick > 1600 || finish != null))
                    {
                        if (strike != null && StrategyAttack(u, strike)) continue;
                        EliteTravel(u, bombing, ActionKind.Advance, 6);
                    }
                    continue;
                }
                if (StrategySupport(u, brain)) continue;
                if (u.First?.Kind == ActionKind.Move && Tick - u.First.Started < 16) continue;
                if (ship || u.Role == Role.TorpedoBomber)
                {
                    if (StrategyEngage(u, brain, home, false)) continue;
                    if (brain.Battle.Ship != null && StrategyAttack(u, brain.Battle.Ship)) continue;
                    if (ready && brain.Coastal) EliteTravel(u, brain.Coast, ActionKind.Advance, 8);
                    continue;
                }
                if (index < 0)
                {
                    if (u.Role == Role.AA && intercept != null && (u.Pos - intercept.Pos).sqrMagnitude < 55 * 55 &&
                        StrategyAttack(u, intercept)) continue;
                    if (!StrategyEscort(u, brain.Battle) && count > 0)
                        EliteTravel(u, plan.Line[count - 1].Pos, ActionKind.Move, 6);
                    continue;
                }

                bool defend = plan.Defending && (index >= count - reserve ||
                    (u.Pos - plan.Defense).sqrMagnitude < 105 * 105 || brain.Threat != null && index >= count / 2);
                bool raid = !defend && index < raiders && finish == null;
                var local = LocalFront(plan, u.Pos);
                if (finish != null && !defend && (u.Pos - finish.Pos).sqrMagnitude < 100 * 100 &&
                    StrategyAttack(u, finish)) continue;
                if (!defend && local.Hostile > 1.6f * local.Friendly + 120 && (home - u.Pos).sqrMagnitude > 85 * 85 &&
                    StrategyDanger(brain, u.Pos) is Unit threat && StrategyWithdraw(u, brain, home, threat, 26)) continue;
                if (raid && raider != null && (u.Pos - raider.Pos).sqrMagnitude < 70 * 70 &&
                    StrategyAttack(u, raider)) continue;
                if (StrategyEngage(u, brain, home, false)) continue;

                Vector2 destination;
                if (defend) destination = plan.Defense;
                else if (!ready || count < minimum || !brain.Economy.LandRoute && u.Layer == Layer.Land ||
                         index >= count - reserve && finish == null)
                {
                    EliteTravel(u, Vector2.MoveTowards(home, enemy, 33), ActionKind.Move, 12);
                    continue;
                }
                else if (raid) destination = flank;
                else if (plan.HoldUntil > Tick && finish == null) destination = plan.Rally;
                else destination = finish?.Pos ?? main;
                if (u.Role == Role.Artillery) destination = Vector2.MoveTowards(destination, home, 26);
                EliteTravel(u, destination, ActionKind.Advance, 5 + u.Id % 9);
            }
        }

        bool EliteCommander(Unit leader, StrategyBrain brain, Player player, Vector2 home, Vector2 enemy)
        {
            var plan = brain.Elite;
            var local = LocalFront(plan, leader.Pos);
            Unit target = null;
            float priority = 0;
            foreach (var contact in brain.Contacts)
            {
                if ((CombatCategory(contact) & Targets.Surface) == 0) continue;
                float d = Vector2.Distance(leader.Pos, contact.Pos);
                if (d > 78) continue;
                float score = (contact.Role == Role.Commander ? 135 : contact.Def.Tier * 26 + 50) - d;
                if (leader.Cooldown <= 0 && player.Energy >= 650 && CombatCanAttack(leader, combatOvercharge, contact))
                    score += 200;
                if (score > priority) { priority = score; target = contact; }
            }
            if (target != null && priority > 170)
                StrategySend(leader, ActionKind.Overcharge, target.Pos, target.Id);
            bool away = (leader.Pos - home).sqrMagnitude > 46 * 46;
            if (leader.HP < leader.MaxHP * .55f && (away || target != null) ||
                local.Hostile > local.Friendly * 1.25f && away)
                plan.RetreatUntil = Tick + 120;
            if (Tick < plan.RetreatUntil)
            {
                if (away) EliteTravel(leader, home, ActionKind.Move);
                else if (target != null && leader.First?.Kind != ActionKind.Move)
                    StrategyWithdraw(leader, brain, home, target, 15);
                return away || target != null;
            }
            if (target != null && (leader.LastHit > Tick - 35 || away || brain.Threat == target) &&
                local.Friendly >= local.Hostile * .85f && StrategyAttack(leader, target)) return true;
            if (leader.First?.Kind == ActionKind.Attack && target == null)
                StrategySend(leader, ActionKind.Stop);
            if (leader.First != null && leader.First.Kind != ActionKind.Assist) return false;
            if (away && (plan.Defending || plan.Line.Count < 3 || leader.HP < leader.MaxHP * .75f))
            {
                EliteTravel(leader, home, ActionKind.Move);
                return true;
            }
            if (Tick < plan.NextPush || !brain.Economy.LandRoute || brain.Factories.Count < 3 ||
                plan.Line.Count < 4 || brain.Threat != null || leader.HP < leader.MaxHP * .85f ||
                !leader.Has(Enhancement.Resource) && Tick < 2200) return false;
            plan.NextPush = Tick + 85;
            Vector2 point = Vector2.MoveTowards(home, enemy, Mathf.Min(180, Vector2.Distance(home, enemy) * .36f));
            if ((point - leader.Pos).sqrMagnitude < 22 * 22 || LocalFront(plan, point).Hostile > local.Friendly) return false;
            Map.Path(leader.Pos, point, leader.Layer, leader.Def.Radius, brain.Path);
            if (brain.Path.Count == 0 || !EliteRoadClear(plan, leader.Pos, brain.Path)) return false;
            EliteTravel(leader, point, ActionKind.Advance);
            return true;
        }
    }
}
