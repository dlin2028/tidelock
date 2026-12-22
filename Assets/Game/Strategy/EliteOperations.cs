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

        static bool EliteIntercepted(OperationsPlan plan, Vector2 point)
        {
            foreach (var r in plan.Reports.Values)
                if (r.Spec.Role == Role.AntiNuke)
                    foreach (var gun in r.Spec.Guns)
                        if (gun.Kind == ShotKind.AntiNuke && (point - r.Point).sqrMagnitude < gun.Range * gun.Range)
                            return true;
            return false;
        }

        void EliteDefense(OperationsPlan plan, Vector2 home)
        {
            float danger = 0, opposition = 0;
            plan.Defenders.Clear();
            plan.Defending = false;
            plan.Defense = home;
            foreach (var r in plan.Reports.Values)
            {
                if (Tick - r.Tick >= 65 || r.Surface <= 0) continue;
                if (plan.DefendByDefault && (r.Category & Targets.Ground) == 0) continue;
                var f = LocalFront(plan, r.Point);
                float distance = Vector2.Distance(home, r.Point);
                float urgency = (f.Assets + (distance < 105 ? 10 : 0)) * r.Surface / (100 + f.Friendly);
                if (urgency > danger)
                {
                    plan.Defending = true;
                    plan.Defense = r.Point;
                    danger = urgency;
                    opposition = Mathf.Max(r.Surface, f.Hostile);
                }
            }
            if (!plan.DefendByDefault || !plan.Defending) return;

            // Cover the threatened sector first. Distance ties follow stable army order.
            plan.ByDistance.Clear();
            for (int i = 0; i < plan.Line.Count; i++)
                plan.ByDistance.Add(((plan.Line[i].Pos - plan.Defense).sqrMagnitude, i));
            plan.ByDistance.Sort();
            float needed = 1.5f * opposition;
            foreach (var entry in plan.ByDistance)
            {
                var unit = plan.Line[entry.Index];
                plan.Defenders.Add(unit.Id);
                float strength = FightingPower(unit.Def, unit.HP + unit.Shield, Targets.Surface);
                plan.Force = Mathf.Max(0, plan.Force - strength);
                needed -= strength;
                if (needed <= 0) break;
            }
        }

        void EliteObjectives(StrategyBrain brain, Vector2 home)
        {
            var plan = brain.Operations;
            var skill = brain.Skill;
            EliteDefense(plan, home);
            int main = 0, raid = 0, strike = 0;
            float priority = 0, soft = 0, air = 0, finish = 0;
            plan.Finish = 0;
            foreach (var item in plan.Reports)
            {
                int id = item.Key;
                var r = item.Value;
                if ((r.Category & Targets.Surface) == 0) continue;
                var f = LocalFront(plan, r.Point);
                float distance = Vector2.Distance(home, r.Point);
                bool commander = plan.Rule == Rule.Assassination && r.Spec.Role == Role.Commander;
                bool objective = strategyScenario?.Goal == ScenarioGoal.Destroy && strategyObjective == id &&
                    r.Tick == Tick;
                if (plan.DefendByDefault && !objective && plan.Rule != Rule.Annihilation &&
                    r.Spec.Role is Role.Scout or Role.Wall) continue;
                float value = EliteObjectiveValue(r.Spec, plan.Rule) / (1 + (Tick - r.Tick) * .002f);
                // Commit a snipe only on current intel, when a strike or nearby army can finish.
                if (objective || skill.Snipe && commander && r.Tick == Tick &&
                    (plan.StrikeDamage > r.Hull * .85f && plan.StrikeDamage > f.Flak * 4 ||
                     f.Friendly > f.Hostile * .8f || r.Hull < r.Spec.HP * .28f && plan.Force > 300))
                {
                    value += 900;
                    float urgencyToFinish = value / Mathf.Max(1, r.Hull);
                    if (urgencyToFinish > finish) { finish = urgencyToFinish; plan.Finish = id; }
                }
                float resistance = Mathf.Max(0, f.Hostile - f.Friendly);
                float weight = value / (1 + distance / Size + resistance / (300 + plan.Force));
                if (plan.Main == id) weight *= 1.35f;
                // A known building can still be there under fog. A moving army needs
                // fresh contact, and a threat already covered is not a second mission.
                bool ground = !plan.DefendByDefault || (r.Category & Targets.Ground) != 0 &&
                    (r.Spec.Building || r.Tick == Tick) && (!plan.Defending || (r.Point - plan.Defense).sqrMagnitude > 70 * 70) &&
                    (plan.Force >= 1.15f * Mathf.Max(r.Surface, f.Hostile) || brain.Tuning?.AssaultAt > 0);
                if (ground && weight > priority) { priority = weight; main = id; }
                if (ground && (!plan.DefendByDefault || resistance <= 0) &&
                    r.Spec.Role is Role.Extractor or Role.Engineer or Role.Fabricator or Role.Generator)
                {
                    float exposed = value * (id == plan.Raid ? 1.35f : 1) / (1 + resistance / 95 + distance / Size);
                    if (exposed > soft) { soft = exposed; raid = id; }
                }
                float opportunity = value * (id == plan.Strike ? 1.25f : 1) /
                    (1 + f.Flak / (130 + plan.Bombers.Count * 35) + Mathf.Min(2, r.Hull / 4500));
                if ((!plan.DefendByDefault || plan.StrikeDamage >= 4 * f.Flak) && opportunity > air)
                { air = opportunity; strike = id; }
            }
            plan.Main = main;
            plan.Raid = raid;
            plan.Strike = strike;
            if (plan.Line.Count == 0) { plan.Rally = home; plan.HoldUntil = 0; return; }

            // A retreating front gets time to reform. Fresh reinforcements join
            // the same approach instead of trickling through a defended choke.
            var lead = plan.Line[0];
            foreach (var member in plan.Line)
                if (!plan.Assignments.ContainsKey(member.Id)) { lead = member; break; }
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
            if (id == 0 || !brain.Operations.Reports.TryGetValue(id, out var report) || report.Tick != Tick) return null;
            foreach (var contact in brain.Contacts)
                if (contact.Id == id) return contact;
            return null;
        }

        void EliteFleetStation(Unit ship, StrategyBrain brain, bool ready)
        {
            // Approach a known shore installation only with a gun that can hit it.
            var plan = brain.Operations;
            if (ready && plan.Reports.TryGetValue(plan.Main, out var target) && target.Spec.Building)
            {
                float range = 0;
                foreach (var gun in ship.Def.Guns)
                    if ((gun.Hits & target.Category) != 0 && CombatCanUseGun(ship, gun) &&
                        !CombatManual(gun) && !CombatIntercepts(gun)) range = Mathf.Max(range, gun.Range);
                if (range > 0 && StrategyWaterPoint(ship.Pos, target.Point, range, ship.Def.Radius, ship.Layer, out var coast))
                {
                    EliteTravel(ship, coast, ActionKind.Advance);
                    return;
                }
            }
            // Guard the closest naval yard. Without a port, hold the current waters.
            Vector2 station = ship.Pos;
            float best = float.PositiveInfinity;
            foreach (var yard in brain.Factories)
            {
                if (yard.Def.Factory != Branch.Naval) continue;
                float distance = (yard.Pos - ship.Pos).sqrMagnitude;
                if (distance >= best) continue;
                station = yard.Pos;
                best = distance;
            }
            if (best < float.PositiveInfinity) EliteTravel(ship, station, ActionKind.Move, 18);
            else if (ship.First?.Kind is ActionKind.Attack or ActionKind.Advance)
                StrategySend(ship, ActionKind.Stop);
        }

        void StrategyOrders(StrategyBrain brain, Vector2 home, Vector2 enemy, bool wave)
        {
            var plan = brain.Operations;
            float aggression = Mathf.Clamp(brain.Tuning?.Aggression ?? 1, .2f, 3);
            int opening = brain.Tuning?.AssaultAt ?? 0;
            bool ready = Tick >= (opening > 0 ? opening * 10 : brain.Skill.OpeningTicks / aggression);
            int minimum = Mathf.Max(2, Mathf.CeilToInt(brain.Skill.MinimumLine / aggression));
            int count = plan.Line.Count;
            bool groupReady = ready && count - plan.Defenders.Count >= minimum;
            bool mainAttack = plan.MainAttack;
            bool blocked = plan.DefendByDefault && plan.Approach == home;
            Vector2 station = Vector2.MoveTowards(home, enemy, 33);
            EliteBatteries(brain);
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
                if (AdaptiveStrategy && StrategySpecialOrders(u,brain,home)) continue;
                // Survival waves have no base to rally at. Keep the approach
                // issued by the scenario until the wave finds a local target.
                if (wave)
                {
                    if (StrategyEngage(u, brain, home, true)) continue;
                    if (u.First?.Kind != ActionKind.Advance && (!ship || brain.Coastal))
                        EliteTravel(u, ship ? brain.Coast : enemy, ActionKind.Advance, 5);
                    continue;
                }
                if (u.Role is Role.Scout or Role.Radar)
                {
                    if (u.Role == Role.Radar && StrategySupport(u, brain)) continue;
                    if (u.First == null || Tick - u.First.Started >= 110)
                        EliteTravel(u, EliteScout(plan, u, enemy), ActionKind.Move, 5);
                    continue;
                }
                if (air && u.Role == Role.Fighter)
                {
                    if (intercept != null && StrategyAttack(u, intercept)) continue;
                    Vector2 screen = plan.Defending ? plan.Defense : plan.Bombers.Count > 0 ?
                        plan.Bombers[0].Pos : plan.DefendByDefault ? station : Vector2.Lerp(home, enemy, .3f);
                    EliteTravel(u, screen, plan.DefendByDefault ? ActionKind.Move : ActionKind.Patrol, 15);
                    continue;
                }
                if (air && u.Role != Role.TorpedoBomber)
                {
                    if (brain.Threat != null && finish == null && StrategyAttack(u, brain.Threat)) continue;
                    if (ready && (plan.Bombers.Count >= 2 || Tick > 1600 || finish != null))
                    {
                        if (strike != null && StrategyAttack(u, strike)) continue;
                        if (!plan.DefendByDefault || plan.Strike != 0)
                        {
                            EliteTravel(u, bombing, ActionKind.Advance, 6);
                            continue;
                        }
                    }
                    if (plan.DefendByDefault) EliteTravel(u, station, ActionKind.Move, 15);
                    continue;
                }
                if (StrategySupport(u, brain)) continue;
                plan.Assignments.TryGetValue(u.Id, out var duty);
                bool respond = plan.Defenders.Contains(u.Id) || plan.Defending && duty == Duty.Reserve;
                if (!plan.DefendByDefault && !respond && u.First?.Kind == ActionKind.Move && Tick - u.First.Started < 16) continue;
                if (ship || u.Role == Role.TorpedoBomber)
                {
                    if (StrategyEngage(u, brain, home, false)) continue;
                    if (brain.Battle.Ship != null && StrategyAttack(u, brain.Battle.Ship)) continue;
                    if (!plan.DefendByDefault)
                    {
                        if (ready && brain.Coastal) EliteTravel(u, brain.Coast, ActionKind.Advance, 8);
                    }
                    else if (air) EliteTravel(u, station, ActionKind.Move, 15);
                    else EliteFleetStation(u, brain, ready);
                    continue;
                }
                if (index < 0)
                {
                    if (u.Role == Role.AA && intercept != null && (u.Pos - intercept.Pos).sqrMagnitude < 55 * 55 &&
                        StrategyAttack(u, intercept)) continue;
                    if (!StrategyEscort(u, brain.Battle))
                    {
                        if (count > 0) EliteTravel(u, plan.Line[count - 1].Pos, ActionKind.Move, 6);
                        else if (plan.DefendByDefault) EliteTravel(u, station, ActionKind.Move, 12);
                    }
                    continue;
                }

                bool defend = respond || !plan.DefendByDefault && plan.Defending &&
                    ((u.Pos - plan.Defense).sqrMagnitude < 105 * 105 || brain.Threat != null && index >= count / 2);
                bool raid = !defend && duty == Duty.Raid && finish == null;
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
                else if (!groupReady || !brain.Economy.LandRoute && u.Layer == Layer.Land ||
                         !raid && finish == null && (!mainAttack || blocked && u.Layer == Layer.Land || duty == Duty.Reserve))
                {
                    EliteTravel(u, station, ActionKind.Move, 12);
                    continue;
                }
                else if (raid) destination = flank;
                else if (plan.HoldUntil > Tick && finish == null) destination = plan.Rally;
                else if (finish == null && u.Layer == Layer.Land &&
                    Vector2.Distance(u.Pos, main) > Vector2.Distance(plan.Approach, main) + 40)
                    destination = plan.Approach;
                else destination = finish?.Pos ?? main;
                if (AdaptiveStrategy && StrategyLongRange(u)) destination = StrategyFiringLine(u, destination, home);
                else if (u.Role == Role.Artillery) destination = Vector2.MoveTowards(destination, home, 26);
                EliteTravel(u, destination, ActionKind.Advance, 5 + u.Id % 9);
            }
        }

        bool EliteCommander(Unit leader, StrategyBrain brain, Player player, Vector2 home, Vector2 enemy)
        {
            var plan = brain.Operations;
            var local = LocalFront(plan, leader.Pos);
            Unit target = null;
            float priority = 0;
            foreach (var contact in brain.Contacts)
            {
                if ((CombatCategory(contact) & Targets.Surface) == 0) continue;
                float d = Vector2.Distance(leader.Pos, contact.Pos);
                if (d > 78) continue;
                float score = (contact.Role == Role.Commander ? 135 : contact.Def.Tier * 26 + 50) - d;
                if (leader.Cooldown <= 0 && player.Energy >= MinimumChargeEnergy(leader) && CombatCanAttack(leader, combatOvercharge, contact))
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
            if (plan.DefendByDefault && (!plan.MainAttack || plan.Defending || plan.Approach == home))
            {
                if (leader.First?.Kind == ActionKind.Advance) StrategySend(leader, ActionKind.Stop);
                if (away && (leader.First == null || leader.First.Kind == ActionKind.Assist))
                {
                    EliteTravel(leader, home, ActionKind.Move);
                    return true;
                }
                return false;
            }
            if (leader.First != null && leader.First.Kind != ActionKind.Assist) return false;
            if (away && (plan.Defending || plan.Line.Count < 3 || leader.HP < leader.MaxHP * .75f))
            {
                EliteTravel(leader, home, ActionKind.Move);
                return true;
            }
            if (!brain.Skill.CommanderPush || Tick < plan.NextPush || !brain.Economy.LandRoute || brain.Factories.Count < 3 ||
                plan.Line.Count < 4 || brain.Threat != null || leader.HP < leader.MaxHP * .85f ||
                !leader.Has(Enhancement.Resource) && Tick < 2200) return false;
            plan.NextPush = Tick + 85;
            if (plan.DefendByDefault) enemy = plan.Reports[plan.Main].Point;
            Vector2 point = Vector2.MoveTowards(home, enemy, Mathf.Min(180, Vector2.Distance(home, enemy) * .36f));
            if ((point - leader.Pos).sqrMagnitude < 22 * 22 || LocalFront(plan, point).Hostile > local.Friendly) return false;
            Map.Path(leader.Pos, point, leader.Layer, leader.Def.Radius, brain.Path);
            if (brain.Path.Count == 0 || !EliteRoadClear(plan, leader.Pos, brain.Path)) return false;
            EliteTravel(leader, point, ActionKind.Advance);
            return true;
        }
    }
}
