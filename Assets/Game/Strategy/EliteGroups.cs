using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Keep surviving members on their missions as new units leave factories.
        // Reassign only when the formation needs to shrink or a vacancy opens.
        void EliteGroups(OperationsPlan plan, int owner, StrategySkill skill)
        {
            int count = plan.Line.Count - plan.Defenders.Count;
            // Keep small opening groups together. Round down so fractional slots stay on offense.
            int reserve = count < 7 ? 0 : plan.Reserves switch
            {
                ReservePolicy.Percentage => count * skill.ReservePercent / 100,
                ReservePolicy.Fixed => Mathf.Min(skill.DetachmentLimit, count / 6),
                _ => 0
            };
            int raid = count >= 5 && plan.Raid != 0 ? Mathf.Min(skill.DetachmentLimit, count / 4) : 0;
            // Keep light raiders out of the reserve. When one arrives, return
            // a regular tank to the main line rather than displacing another raider.
            int light = 0;
            if (AdaptiveStrategy)
                foreach (var u in plan.Line)
                    if (StrategyRaider(u) && !plan.Defenders.Contains(u.Id)) light++;
            int regular = Mathf.Max(0, raid - light);
            plan.Expired.Clear();
            foreach (var pair in plan.Assignments)
            {
                if (Get(pair.Key) is not Unit u || u.Owner != owner || !u.Ready || u.Off || u.Paused ||
                    u.Launch != null || u.Def.Building || u.Def.Builder || plan.Defenders.Contains(u.Id))
                {
                    plan.Expired.Add(pair.Key);
                    continue;
                }
                if (pair.Value == Duty.Raid && raid > 0 && (!AdaptiveStrategy || StrategyRaider(u) || regular > 0))
                {
                    if (!StrategyRaider(u)) regular--;
                    raid--;
                }
                else if (pair.Value == Duty.Reserve && reserve > 0 && (!AdaptiveStrategy || !StrategyRaider(u))) reserve--;
                else plan.Expired.Add(pair.Key);
            }
            foreach (int id in plan.Expired) plan.Assignments.Remove(id);
            if (AdaptiveStrategy && raid > 0)
                foreach (var u in plan.Line)
                {
                    if (!StrategyRaider(u) || plan.Assignments.ContainsKey(u.Id) || plan.Defenders.Contains(u.Id)) continue;
                    plan.Assignments.Add(u.Id, Duty.Raid);
                    if (--raid == 0) break;
                }
            for (int i = count - 1; i >= 0 && reserve > 0; i--)
            {
                Unit u = plan.Line[i];
                if (plan.Assignments.ContainsKey(u.Id) || AdaptiveStrategy &&
                    (StrategyRaider(u) || u.Role == Role.Artillery || u.Def.Id == "2.assault3")) continue;
                plan.Assignments.Add(u.Id, Duty.Reserve);
                reserve--;
            }
            foreach (var u in plan.Line)
            {
                if (raid == 0) break;
                if (u.Role != Role.Tank || plan.Assignments.ContainsKey(u.Id) || plan.Defenders.Contains(u.Id) ||
                    AdaptiveStrategy && u.Def.Id == "2.specialist2") continue;
                plan.Assignments.Add(u.Id, Duty.Raid);
                raid--;
            }
        }

        void EliteApproach(StrategyBrain brain, Vector2 home, Vector2 enemy)
        {
            var plan = brain.Operations;
            Vector2 goal = plan.Reports.TryGetValue(plan.Main, out var main) ? main.Point : enemy;
            if (Tick < plan.NextRoute && (goal - plan.RouteGoal).sqrMagnitude < 36 * 36) return;
            plan.NextRoute = Tick + brain.Skill.RouteTicks;
            plan.RouteGoal = goal;
            plan.Approach = goal;
            if (plan.Line.Count == 0 || !brain.Economy.LandRoute) return;
            Map.Path(home, goal, Layer.Land, 1.3f, brain.Path);
            if (brain.Path.Count == 0)
            {
                if (plan.DefendByDefault) plan.Approach = home;
                return;
            }
            Vector2 end = brain.Path[brain.Path.Count - 1];
            if ((goal - end).sqrMagnitude > 45 * 45)
            {
                // Leave inaccessible expansions to aircraft and amphibious forces.
                plan.Approach = plan.DefendByDefault ? home : enemy;
                return;
            }
            if (!brain.Skill.Flank || EliteRoadClear(plan, home, brain.Path)) return;
            Vector2 side = (goal - home).normalized;
            side = new Vector2(-side.y, side.x);
            float best = float.PositiveInfinity;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 via = Map.Clamp(Vector2.Lerp(home, goal, .63f) + side * i * Mathf.Min(Size * .14f, 135));
                if (!Map.Pass(via, Layer.Land, 1.3f)) continue;
                Map.Path(home, via, Layer.Land, 1.3f, brain.Path);
                if (brain.Path.Count == 0 || (brain.Path[brain.Path.Count - 1] - via).sqrMagnitude > 25 * 25 ||
                    !EliteRoadClear(plan, home, brain.Path)) continue;
                float cost = Vector2.Distance(via, goal) + LocalFront(plan, via).Hostile;
                if (cost >= best) continue;
                best = cost;
                plan.Approach = via;
            }
        }

        void EliteBatteries(StrategyBrain brain)
        {
            var plan = brain.Operations;
            foreach (var battery in brain.Economy.Buildings)
            {
                if (!battery.Powered || battery.Role is not (Role.Artillery or Role.Supergun) ||
                    battery.Def.Guns.Length == 0) continue;
                var gun = battery.Def.Guns[0];
                int target = 0;
                float best = 0;
                foreach (var entry in plan.Reports)
                {
                    var r = entry.Value;
                    if ((gun.Hits & r.Category) == 0 || r.Tick < Tick && !r.Spec.Building) continue;
                    float distance = Vector2.Distance(battery.Pos, r.Point);
                    if (distance < gun.Min || distance > gun.Range) continue;
                    float score = EliteObjectiveValue(r.Spec, plan.Rule) / (1 + .005f * (Tick - r.Tick));
                    if (entry.Key == plan.Finish) score += 500;
                    if (score <= best) continue;
                    bool risk = false;
                    foreach (var ally in Nearby(r.Point, gun.Splash + gun.Spread + 3))
                        if (Allies(ally.Owner, battery.Owner)) { risk = true; break; }
                    if (risk) continue;
                    best = score;
                    target = entry.Key;
                }
                var order = battery.First;
                if (target == 0)
                {
                    if (order?.Kind is ActionKind.Ground or ActionKind.Attack) StrategySend(battery, ActionKind.Stop);
                    continue;
                }
                var report = plan.Reports[target];
                if (report.Tick == Tick)
                {
                    if (order?.Target != target) StrategySend(battery, ActionKind.Attack, report.Point, target);
                }
                else if (order?.Kind != ActionKind.Ground || order.Pos != report.Point)
                    StrategySend(battery, ActionKind.Ground, report.Point);
            }
        }
    }
}
