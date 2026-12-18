using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private int firingSearchesRemaining;

        private bool MotionCanSeekShot(Unit u)
        {
            if (!seekFiringPositions || !u.Powered || u.Paused || !CommandMobile(u) ||
                u.Layer == Layer.Air || u.Owner < 0 || u.First == null) return false;
            return u.First.Kind switch
            {
                ActionKind.Attack or ActionKind.Coordinate => u.First.Target != 0,
                ActionKind.Advance or ActionKind.Patrol => u.Stance == 0,
                _ => false
            };
        }

        // Only look for obscured contacts when no mount already has a usable target.
        private Unit MotionSeekContact(Unit u, MotionState state)
        {
            if (Tick < state.NextFiringSearch || Tick % 6 != u.Id % 6) return null;
            for (int slot = 0; slot < u.Mounts.Length; slot++)
            {
                Gun gun = CombatGunAt(u, slot);
                if (gun == null || CombatManual(gun) || CombatIntercepts(gun) || !CombatCanUseGun(u, gun)) continue;
                Unit target = CombatAcquire(u, gun, ignoreArc: true, ignoreTerrain: true);
                if (target != null) return target;
            }
            return null;
        }

        // Ignore hull bearing here. The unit can turn in place once it has a clear shot.
        private ShotPath MotionShotPathAt(Unit u, Unit target, Vector2 position, float height)
        {
            ShotPath result = ShotPath.Unavailable;
            float distance = (target.Pos - position).sqrMagnitude;
            Targets category = CombatCategory(u, height);
            Targets mask = CombatCategory(target);
            Visibility contact = Seen(u.Owner, target);
            int slots = u.Def.Guns.Length + (u.Role == Role.Commander ? 3 : 0);
            for (int slot = 0; slot < slots; slot++)
            {
                Gun gun = CombatGunAt(u, slot);
                if (gun == null || CombatManual(gun) || CombatIntercepts(gun) || (gun.Hits & mask) == 0 ||
                    !CombatCanUseGun(category, gun) || !CombatHasContact(gun, contact)) continue;
                float range = Doctrines ? IskurRange(u, gun, target, target.Pos, at: position) : CombatRange(u, gun);
                if (distance < gun.Min * gun.Min || distance > range * range) continue;
                ShotPath path = CombatShotPath(CombatMuzzle(u, gun, position, height), gun, target);
                if (path == ShotPath.Clear) return path;
                if (path == ShotPath.Obstructed) result = path;
            }
            return result;
        }

        private bool MotionSeekShot(Unit u, MotionState state, Unit target, bool automatic)
        {
            if (target == null || target.Owner < 0 || Allies(u.Owner, target.Owner) || !MotionTrackable(u, target))
            {
                if (state.FiringTarget != 0) MotionResetRoute(u, state);
                return false;
            }

            // Keep the detour while it works, even if a bend takes us briefly outside weapon range.
            ShotPath current = MotionShotPathAt(u, target, u.Pos, u.Y);
            if (state.FiringTarget != 0)
            {
                Vector2 goal = state.RequestedGoal;
                if (current != ShotPath.Clear && state.FiringTarget == target.Id && state.HasGoal &&
                    MotionShotPathAt(u, target, goal, MotionSurfaceHeight(u, goal)) == ShotPath.Clear &&
                    MotionTravel(u, state, goal, .15f)) return true;
                MotionResetRoute(u, state);
            }
            if (current != ShotPath.Obstructed || Tick < state.NextFiringSearch || firingSearchesRemaining <= 0) return false;

            firingSearchesRemaining--;
            state.NextFiringSearch = Tick + 12 + u.Id % 7;
            motionDetourGrid ??= new LocalRoute();
            detourPath.Clear();
            if (!motionDetourGrid.FindFiringPosition(this, u, target, automatic, detourPath)) return false;

            // Install the verified path without changing the order or its queued successors.
            MotionResetRoute(u, state);
            u.Route.AddRange(detourPath);
            MotionStartRoute(u, state, u.Route[u.Route.Count - 1]);
            state.FiringTarget = target.Id;
            return MotionTravel(u, state, state.RequestedGoal, .15f);
        }
    }
}
