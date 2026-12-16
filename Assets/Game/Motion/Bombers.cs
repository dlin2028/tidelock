using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Keep two seconds of straight flight on each side of the crossing.
        private const float BomberLegSeconds = 2f;

        private sealed class BomberRun
        {
            public BomberRun Copy() => (BomberRun)MemberwiseClone();
            public int Enemy;
            public Vector2 Course, Crossing;
        }

        private bool UsesBomberRuns(Unit u) => bomberRuns && u.Layer == Layer.Air &&
            (u.Role == Role.Bomber || u.Role == Role.TorpedoBomber);

        // A faster transit must still leave room for the drop within the existing
        // release range. Use the same speed to plan and fly both legs of the pass.
        private float BomberPassThrottle(Unit u) => bankedFlight && u.Role == Role.Bomber ? .84f : 1;

        private bool BomberKeepRun(Unit u, MotionState state)
        {
            // The computer refreshes its orders more often than a pass takes.
            Order next = u.First;
            if (next == null) return false;
            if (state.Run.Course != Vector2.zero && u.Owner >= 0 && Players[u.Owner].Seat.AI &&
                next.Kind is ActionKind.Attack or ActionKind.Advance or ActionKind.Patrol) return true;
            return state.Order != null && next.Kind == state.Order.Kind && next.Target == state.Order.Target &&
                (next.Target != 0 || next.Pos == state.Order.Pos);
        }

        private bool BomberStep(Unit u, MotionState state)
        {
            BomberRun run = state.Run;
            if (run != null && run.Course != Vector2.zero)
            {
                // Finish the pass even if the target disappears on impact.
                float cruise = MotionCruise(u, BomberPassThrottle(u));
                float past = Vector2.Dot(u.Pos - run.Crossing, run.Course);
                if (past < BomberLegSeconds * cruise && (past < 0 || CombatOnMap(u.Pos + run.Course * cruise * Dt)))
                {
                    MotionAirAdvance(u, cruise);
                    return true;
                }
                run.Course = Vector2.zero;
                state.Orbit = u.Pos;
            }

            // Explicit attacks use MotionAttack's visibility and target checks.
            if (u.First != null && u.First.Kind != ActionKind.Advance && u.First.Kind != ActionKind.Patrol &&
                u.First.Kind != ActionKind.Guard) return false;

            Unit enemy = Get(run?.Enemy ?? u.Target);
            if (enemy != null && u.Powered && enemy.Owner >= 0 && !Allies(u.Owner, enemy.Owner) &&
                CombatAllowsAuto(u, enemy) && MotionTrackable(u, enemy))
            {
                float distance = Vector2.Distance(u.Pos, enemy.Pos);
                MotionFiringDistance(u, enemy, enemy.Pos, distance, out _, out float range);
                if (range > 0 && distance <= range + (BomberLegSeconds + .5f) * MotionCruise(u))
                    return BomberApproach(u, state, enemy, enemy.Pos);
            }
            state.Run = null;
            return false;
        }

        private bool BomberApproach(Unit u, MotionState state, Unit enemy, Vector2 point)
        {
            var run = state.Run ??= new BomberRun();
            run.Enemy = enemy?.Id ?? 0;
            float throttle = BomberPassThrottle(u);
            float speed = MotionCruise(u, throttle);
            if (enemy != null)
            {
                Vector2 delta = enemy.Prev - u.Pos;
                float lead = CombatLeadTime(new Vector3(delta.x, 0, delta.y),
                    new Vector3(enemy.PrevVelocity.x, 0, enemy.PrevVelocity.y), speed);
                point = Map.Clamp(enemy.Prev + enemy.PrevVelocity * Mathf.Min(3f, lead));
            }

            Vector2 offset = point - u.Pos;
            float distance = offset.magnitude;
            float turn = Mathf.Abs(Mathf.DeltaAngle(u.Facing, MotionHeading(offset)));
            if (distance > .01f && distance <= speed * BomberLegSeconds && turn <= u.Def.Turn * Dt)
            {
                // Lock both the crossing point and the heading before releasing.
                run.Crossing = point;
                run.Course = offset / distance;
                u.Facing = MotionHeading(run.Course);
            }
            else if (distance < speed * 1.3f && (turn > 35f || distance <= .01f))
            {
                // Too close to line up. Fly clear before trying another approach.
                Vector2 forward = MotionDirection(u.Facing);
                if (!CombatOnMap(u.Pos + forward * speed))
                {
                    u.Goal = Vector2.one * (Size * .5f);
                    MotionAirStep(u, u.Goal, false);
                    return true;
                }
                run.Crossing = u.Pos;
                run.Course = forward;
            }
            else
            {
                u.Goal = point;
                // Bleed off transit speed ahead of the straight leg.
                MotionAirStep(u, point, false, distance <= speed * (BomberLegSeconds + .5f) ? throttle : 1);
                return true;
            }

            u.Goal = Map.Clamp(run.Crossing + run.Course * (speed * BomberLegSeconds));
            if (bankedFlight) state.Flight.Bank = 0;
            MotionAirAdvance(u, speed);
            return true;
        }
    }
}
