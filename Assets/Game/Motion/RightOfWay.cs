using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private readonly List<Vector2> detourPath = new List<Vector2>();
        private int detoursRemaining;
        private readonly List<Unit> yieldingUnits = new List<Unit>();

        private static bool MotionYieldable(Unit u) =>
            u.Ready && CommandMobile(u) && u.Layer != Layer.Air && !u.Paused && u.Launch?.Ramp == null &&
            u.First == null && u.Enhancing == Enhancement.None && u.Cargo.Count == 0;

        private bool MotionParkingSlot(Unit u, Vector2 goal, out Vector2 slot)
        {
            slot = default;
            float width = MotionRadius(u) * 2;
            bool shared = false;
            foreach (Unit other in Near(goal, width))
            {
                if (other == u || !MotionYieldable(other) || !Allies(u.Owner, other.Owner) ||
                    (other.Goal - goal).sqrMagnitude > .16f || Mathf.Abs(u.Y - other.Y) > 1.6f) continue;
                shared = true;
                break;
            }
            if (!shared) return false;
            var source = MotionReadBody(u);
            MotionFindObstacles(u, Vector2.Distance(u.Pos, goal) + width * 3 + 18);
            float bearing = MotionHeading(u.Pos - goal);
            for (int ring = 1; ring <= 3; ring++)
            {
                int count = ring * 12;
                for (int i = 0; i < count; i++)
                {
                    int offset = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                    Vector2 point = goal + MotionDirection(bearing + offset * (360f / count)) * (width * ring * 1.16f);
                    if (!MotionTerrainClear(u, u.Pos, point)) continue;
                    bool fits = true;
                    foreach (var body in motionObstacles)
                    {
                        float gap = MotionClearance(source, MotionReadBody(body), MotionXY(body.Pos - point));
                        if ((body.Pos - point).sqrMagnitude >= gap * gap) continue;
                        fits = false;
                        break;
                    }
                    if (!fits) continue;
                    slot = point;
                    return true;
                }
            }
            return false;
        }

        private void MotionReturnToStation()
        {
            for (int i = yieldingUnits.Count - 1; i >= 0; i--)
            {
                Unit u = yieldingUnits[i];
                float limit = MotionRadius(u) * 5;
                if (!motionStates.TryGetValue(u.Id, out var state) || Tick >= state.ResumeUntil ||
                    !MotionYieldable(u) || RampInUse(u) || motionLoadRequests.ContainsKey(u.Id) ||
                    (u.Pos - state.Stand).sqrMagnitude < .01f ||
                    (u.Pos - state.Stand).sqrMagnitude > limit * limit)
                {
                    if (state != null) state.ResumeUntil = 0;
                    yieldingUnits.RemoveAt(i);
                    continue;
                }
                if (Tick - state.ShiftTick < 12 || u.Velocity.sqrMagnitude > .001f) continue;
                Vector2 offset = state.Stand - u.Pos;
                MotionFindObstacles(u, limit + 18);
                Vector2 step = Vector2.ClampMagnitude(offset, Mathf.Min(u.Def.Radius * .21f, u.Def.Speed * Dt * .64f));
                if (MotionSurfaceClear(u, u.Pos, state.Stand) && MotionTerrainClear(u, u.Pos, u.Pos + step))
                    u.Pos += step;
            }
        }

        private bool MotionPackedDestination(Unit u, Vector2 goal, float remaining)
        {
            float radius = MotionRadius(u);
            if (remaining > 4 * radius + 2) return false;
            foreach (Unit parked in Near(goal, radius + 9))
            {
                if (parked == u || !MotionYieldable(parked) || !Allies(u.Owner, parked.Owner) ||
                    Mathf.Abs(parked.Y - u.Y) > 1.6f) continue;
                float spacing = MotionClearance(MotionReadBody(u), MotionReadBody(parked), MotionXY(parked.Pos - u.Pos));
                if ((parked.Pos - goal).magnitude < spacing && (parked.Pos - u.Pos).magnitude <= spacing + 1)
                    return true;
            }
            return false;
        }

        private bool MotionMakeRoom(MotionIntent intent, MotionState state, ref int blocked)
        {
            Unit u = intent.Unit;
            bool solid = false, yielding = false, traffic = false;
            Vector2 right = new Vector2(intent.Direction.y, -intent.Direction.x);
            var source = MotionReadBody(u);
            foreach (Unit other in motionObstacles)
            {
                Vector2 delta = other.Pos - u.Pos;
                float ahead = Vector2.Dot(delta, intent.Direction);
                if (ahead <= 0) continue;
                float width = MotionClearance(source, MotionReadBody(other), MotionXY(delta));
                float side = Vector2.Dot(delta, right);
                if (Mathf.Abs(side) >= width || (delta - intent.Direction * Mathf.Min(ahead, intent.Look)).sqrMagnitude >= width * width)
                    continue;
                if (!CommandMobile(other) || !other.Ready)
                {
                    solid = true;
                    continue;
                }
                if (!MotionYieldable(other) || !Allies(u.Owner, other.Owner) || motionLoadRequests.ContainsKey(other.Id) ||
                    (other.Goal - u.Goal).sqrMagnitude < .16f && (other.Pos - u.Goal).sqrMagnitude < 9 * width * width)
                {
                    traffic = true;
                    continue;
                }
                Vector2 outward = side >= 0 ? right : -right;
                int budget = 14;
                bool moved = MotionYield(other, u, outward, intent.Direction, 0, ref budget);
                if (moved) yielding = true;
                else traffic = true;
            }

            if ((solid || state.Crowded) && Tick >= state.NextDetour && detoursRemaining > 0)
            {
                detoursRemaining--;
                bool stalled = state.Crowded;
                state.Crowded = false;
                state.NextDetour = Tick + 11 + u.Id % 6;
                Vector2 next = state.Waypoint < u.Route.Count ? u.Route[state.Waypoint] : u.Goal;
                if (MotionDetour(u, next, stalled, detourPath))
                {
                    int consumed = state.Waypoint;
                    if (consumed < u.Route.Count && (u.Pos - next).magnitude <= LocalRoute.Horizon(u.Def.Radius))
                        consumed++;
                    u.Route.RemoveRange(0, consumed);
                    u.Route.InsertRange(0, detourPath);
                    state.Waypoint = 0;
                    state.LastProgressTick = Tick;
                    state.Closest = float.PositiveInfinity;
                    return true;
                }
                if (stalled)
                {
                    state.HasGoal = false;
                    state.LastProgressTick = Tick;
                }
            }
            if (yielding && !solid && !traffic) blocked &= ~1;
            return false;
        }

        private bool MotionYield(Unit u, Unit mover, Vector2 outward, Vector2 forward, int depth, ref int budget)
        {
            if (depth >= 6 || budget <= 0 || RampInUse(u) || !motionStates.TryGetValue(u.Id, out var state)) return false;
            if (state.Shifting) return false;
            if (state.ShiftTick == Tick) return true;
            float distance = Mathf.Min(u.Def.Radius * .25f, u.Def.Speed * Dt * .76f);
            if ((u.Pos - u.Prev).sqrMagnitude > .0001f) return false;
            for (int i = 0; i < 5 && budget > 0; i++)
            {
                Vector2 heading = i switch
                {
                    0 => outward,
                    1 => (outward + forward).normalized,
                    2 => forward,
                    3 => (forward - outward).normalized,
                    _ => -outward
                };
                Vector2 dest = u.Pos + heading * distance;
                budget--;
                if (!MotionTerrainClear(u, u.Pos, dest)) continue;
                state.Shifting = true;
                bool clear = MotionYieldClear(u, mover, dest, heading, depth, ref budget);
                state.Shifting = false;
                if (!clear) continue;
                if (state.ResumeUntil == 0)
                {
                    state.Stand = u.Pos;
                    yieldingUnits.Add(u);
                }
                state.ResumeUntil = Tick + 54;
                u.Pos = dest;
                state.ShiftTick = Tick;
                return true;
            }
            return false;
        }

        private bool MotionYieldClear(Unit u, Unit mover, Vector2 dest, Vector2 heading, int depth, ref int budget)
        {
            Vector2 step = dest - u.Pos;
            float span = MotionRadius(u) + 18 + step.magnitude;
            int lowX = Bin(u.Pos.x - span), highX = Bin(u.Pos.x + span);
            int lowY = Bin(u.Pos.y - span), highY = Bin(u.Pos.y + span);
            var body = MotionReadBody(u);
            for (int y = lowY; y <= highY; y++)
            for (int x = lowX; x <= highX; x++)
            {
                var cell = cells[y * across + x];
                if (cell == null) continue;
                foreach (Unit other in cell)
                {
                    if (other == u || !MotionSolid(other) || other.Layer == Layer.Air) continue;
                    if (other.Launch?.Ramp is FactoryRamp ramp && ramp.Blocks(u.Pos, dest, body.Radius)) return false;
                    Vector2 delta = other.Pos - u.Pos;
                    float t = Vector2.Dot(delta, step);
                    if (t <= 0 || Mathf.Abs(other.Y - u.Y) > Mathf.Max(1.6f, Mathf.Min(u.Def.Radius, other.Def.Radius))) continue;
                    float width = MotionClearance(body, MotionReadBody(other), MotionXY(delta));
                    if ((delta - step * Mathf.Min(1, t / step.sqrMagnitude)).sqrMagnitude >= width * width) continue;
                    if (other == mover || !MotionYieldable(other) || !Allies(mover.Owner, other.Owner) ||
                        motionLoadRequests.ContainsKey(other.Id)) return false;
                    Vector2 side = new Vector2(heading.y, -heading.x);
                    if (!MotionYield(other, mover, heading, side, depth + 1, ref budget)) return false;
                    if ((dest - other.Pos).sqrMagnitude < width * width) return false;
                }
            }
            return true;
        }
    }
}
