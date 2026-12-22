using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private Unit FighterEnemy(Unit u, MotionState state)
        {
            if (u.Owner < 0 || !CanTrack(u) || u.Paused) return null;
            Order order = u.First;
            bool directed = order?.Kind == ActionKind.Attack || order?.Kind == ActionKind.Coordinate;
            if (!directed && (u.Stance == 2 || order != null && order.Kind != ActionKind.Patrol &&
                order.Kind != ActionKind.Advance && order.Kind != ActionKind.Guard)) return null;

            float range = 0;
            foreach (Gun gun in u.Def.Guns)
                if ((gun.Hits & Targets.Air) != 0 && !CombatManual(gun) && !CombatIntercepts(gun))
                    range = Mathf.Max(range, CombatRange(u, gun));
            if (range <= 0) return null;

            bool Track(Unit other) => other != null && other.Layer == Layer.Air && other.Owner >= 0 &&
                !Allies(u.Owner, other.Owner) && MotionTrackable(u, other);

            if (directed)
            {
                Unit assigned = Get(order.Target);
                return Track(assigned) ? assigned : null;
            }

            float reach = Mathf.Max(u.Def.Vision, range + 6);
            Vector2 center = order == null ? state.Origin : state.Orbit;
            float leash = reach * 1.65f;
            if (order?.Kind == ActionKind.Guard)
            {
                Unit escort = Get(order.Target);
                if (escort == null || !Allies(u.Owner, escort.Owner)) return null;
                center = escort.Prev;
                leash = reach;
            }

            bool Local(Unit other) => other != null && other.Layer == Layer.Air &&
                ((other.Prev - center).sqrMagnitude <= leash * leash ||
                 order == null && other.Role == Role.Fighter && (other.Prev - u.Pos).sqrMagnitude <= reach * reach) &&
                CombatAllowsAuto(u, other) && Track(other);

            Unit best = Get(state.Flight.Enemy);
            float hold = reach + .75f * u.Def.Speed;
            if (!Local(best) || (best.Prev - u.Pos).sqrMagnitude > hold * hold) best = null;
            if (best != null && (u.Priority == 0 || Tick % 6 != u.Id % 6)) return best;

            float priority = best == null ? float.PositiveInfinity : CombatPriority(u, best);
            float distance = best == null ? float.PositiveInfinity : 0;
            foreach (Unit other in Near(u.Pos, reach))
            {
                if (!Local(other)) continue;
                float score = CombatPriority(u, other);
                float gap = (other.Prev - u.Pos).sqrMagnitude;
                if (score > priority || score == priority && (gap > distance ||
                    gap == distance && best != null && other.Id >= best.Id)) continue;
                best = other;
                priority = score;
                distance = gap;
            }
            return best;
        }

        private bool FighterSearch(Unit u, FlightState flight)
        {
            if (flight.Enemy == 0 || Tick >= flight.RememberUntil || u.Paused || !CanTrack(u) ||
                (flight.LastContact - u.Pos).sqrMagnitude < 9) return false;
            Unit contact = Get(flight.Enemy);
            return contact != null && contact.Carrier == 0 && !Allies(u.Owner, contact.Owner) &&
                (u.First?.Target == contact.Id || CombatAllowsAuto(u, contact)) && !MotionTrackable(u, contact);
        }

        private void FighterPursue(Unit u, MotionState state, Unit target)
        {
            var flight = state.Flight;
            if (flight.Enemy != target.Id) flight.Turning = 0;
            if (flight.Enemy != target.Id || flight.Mode != FlightMode.Extend || Tick >= flight.Until)
                flight.Mode = FlightMode.Pursue;
            flight.Enemy = target.Id;
            flight.LastContact = target.Prev;
            flight.RememberUntil = Tick + Mathf.CeilToInt(270 / (Mathf.Max(1, u.Def.Turn) * Dt));
            Vector2 delta = target.Prev - u.Pos;
            float distance = delta.magnitude;
            Vector2 forward = MotionDirection(u.Facing);
            float alignment = Vector2.Dot(forward, delta) / Mathf.Max(.01f, distance);
            float speed = u.Def.Speed;
            bool high = u.Id < target.Id;

            bool closing = distance < speed * .42f && alignment > -.28f;
            if (flight.Mode == FlightMode.Pursue && alignment < .42f && distance < speed * 1.5f)
                flight.Turning++;
            else flight.Turning = 0;
            bool circling = flight.Turning * World.Dt * u.Def.Turn > (high ? 205 : 255);
            if (flight.Mode == FlightMode.Pursue && (closing || circling))
            {
                flight.Mode = FlightMode.Extend;
                int ticks = u.Def.BreakOff > 0 ? Mathf.CeilToInt(u.Def.BreakOff / (speed * Dt)) : circling ? 11 : 7;
                flight.Until = Tick + ticks;
                Vector2 right = new Vector2(forward.y, -forward.x);
                flight.Exit = u.Pos + speed * (forward * (ticks * Dt + .2f) + right * .11f);
            }

            float throttle;
            if (flight.Mode == FlightMode.Extend)
            {
                u.Goal = Map.Clamp(flight.Exit);
                throttle = .72f;
            }
            else
            {
                float lead = Mathf.Max(0, alignment) * Mathf.Min(.65f, .44f * distance / speed);
                u.Goal = Map.Clamp(target.Prev + target.PrevVelocity * lead);
                throttle = alignment < .45f ? .48f : distance < speed * 1.48f ? .69f : 1;
            }
            MotionAirStep(u, u.Goal, false, throttle);

            if (target.Role != Role.Fighter || u.Def.Fuel > 0 && u.Fuel <= 0) return;
            float crossing = Mathf.Clamp01(1.7f - distance / speed);
            float middle = .5f * (u.Def.Altitude + target.Def.Altitude);
            float lane = middle + (high ? 2.4f : -2.4f);
            state.Landing = Mathf.Max(0, Map.Height(u.Pos)) + Mathf.Max(3, Mathf.Lerp(u.Def.Altitude, lane, crossing));
        }
    }
}
