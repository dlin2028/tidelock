using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // The target sample belongs to a specific simulation tick. Reuse it during
        // the final part of the reload without consuming any gameplay randomness.
        internal Vector3 PreviewSight(Unit unit, int slot, Unit target, int tick)
        {
            Gun gun = unit.Def.Guns[slot];
            Vector3 origin = CombatMuzzle(unit, gun), point = CombatTargetPoint(gun, target);
            if (gun.Barrels > 1 && !gun.Deck.Active)
            {
                int index = gun.Linked ? 0 : unit.Mounts[slot].Sequence % gun.Barrels;
                origin += Vector3.Cross(Vector3.up, point - origin).normalized *
                    (unit.Def.Radius * .48f * (index / (gun.Barrels - 1f) - .5f));
            }
            if (!UseCenterAim) point += CombatAimOffset(tick, unit.Id, slot, gun, target, origin, point);
            if (CombatRay(gun)) return point;
            Vector3 velocity = CombatVelocity(gun, origin, point, target, false, out float duration);
            return origin + velocity * duration;
        }
    }

    public sealed partial class Fleet
    {
        private int poseViewer;

        // Keep the simulated slew between shots. At release, use the actual sight
        // for this discharge, even if the target has already gone away.
        void AimMount(Unit unit, int slot, Quaternion orientation, Vector3 position, Vector3 basePivot,
            Vector3 hinge, Gimbal joint, out float yaw, out float pitch)
        {
            Mount m = unit.Mounts[slot];
            Gun gun = unit.Def.Guns[slot];
            Vector3 tip = joint.Sight(m, gun);
            float scale = ScaleOf(unit);
            Quaternion inverse = Quaternion.Inverse(orientation);
            float weight = BeamWeight(m);
            Vector3 sight = default;
            if (weight > 0)
            {
                Unit victim = m.LastGun?.TracksBeam != true && m.BeamVictim > 0 ? world.Get(m.BeamVictim) : null;
                sight = victim != null && world.Seen(poseViewer, victim) == Visibility.Visible
                    ? FiringPose.BeamContact(m, victim, PoseAlpha) : m.BeamPoint(PoseAlpha);
            }
            else if (m.FiredSight.HasValue && m.Fired >= 0)
            {
                float age = (world.Tick - 1 + PoseAlpha - m.Fired) * World.Dt;
                weight = 1 - Mathf.SmoothStep(0, 1, (age - World.Dt) / .18f);
                sight = m.FiredSight.Value;
            }

            // Get onto the next opening before its flash. For rapid bursts leave
            // a short hold at release, then spend the remaining interval slewing.
            int ticks = Mathf.CeilToInt((m.Cooldown - .001f) / World.Dt);
            float until = (ticks - PoseAlpha) * World.Dt;
            float ageSinceShot = (world.Tick - 1 + PoseAlpha - m.Fired) * World.Dt;
            float hold = m.BeamEnd.HasValue ? FiringPose.Sustain(m.LastGun) : .04f;
            float window = m.Fired < 0 ? .25f : Mathf.Clamp(ageSinceShot + until - hold, .01f, .25f);
            float prepare = ticks > 0 && m.Target > 0 && until < window && !gun.TracksBeam &&
                (m.Fired < 0 || ageSinceShot >= hold) && (!gun.Stationary || unit.Velocity.sqrMagnitude <= .25f)
                ? Mathf.SmoothStep(1, 0, until / window) : 0;
            if (weight >= 1 && prepare <= 0)
            {
                SolvePivot(inverse * (sight - position) / scale - basePivot, hinge, tip, out yaw, out pitch);
                return;
            }

            Vector3 axis = Quaternion.Euler(-AimPitch(m), AimYaw(m), 0) * Vector3.forward;
            Unit target = m.Target > 0 ? world.Get(m.Target) : null;
            bool visible = target != null && world.Seen(poseViewer, target) == Visibility.Visible;
            bool ground = unit.First?.Kind is ActionKind.Ground or ActionKind.Coordinate;
            if ((visible || ground) && !gun.Deck.Active)
            {
                // Transfer the simulation's hull-center direction to the model at
                // target depth. This preserves lead and the loft of arcing shots.
                Vector2 point = visible ? Vector2.Lerp(target.Prev, target.Pos, PoseAlpha) : unit.First.Pos;
                Vector2 p = Vector2.Lerp(unit.Prev, unit.Pos, PoseAlpha);
                float span = Mathf.Sqrt(axis.x * axis.x + axis.z * axis.z);
                float depth = Vector2.Distance(p, point) / Mathf.Max(.01f, span);
                float height = World.CombatMuzzle(unit, unit.Def.Guns[slot]).y - unit.Y;
                Vector3 origin = V(p.x, Mathf.Lerp(unit.PrevHeight, unit.Y, PoseAlpha) + height, p.y);
                // Horizontal range vanishes directly overhead. Keep a real sight
                // depth even while the turret is still swinging into elevation.
                if (visible && (span < .01f || depth < scale))
                    depth = Mathf.Max(depth, Mathf.Abs(Mathf.Lerp(target.PrevHeight, target.Y, PoseAlpha) - origin.y));
                SolvePivot(inverse * (origin - position + axis * depth) / scale - basePivot, hinge, tip,
                    out yaw, out pitch);
            }
            else
            {
                Vector3 local = inverse * axis;
                yaw = Bearing(local, 0);
                pitch = Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg;
            }
            if (weight > 0)
            {
                SolvePivot(inverse * (sight - position) / scale - basePivot, hinge, tip,
                    out float heldYaw, out float heldPitch);
                yaw = Mathf.LerpAngle(yaw, heldYaw, weight);
                pitch = Mathf.LerpAngle(pitch, heldPitch, weight);
            }
            if (prepare > 0 && visible)
            {
                Vector3 next = world.PreviewSight(unit, slot, target, world.Tick - 1 + ticks);
                SolvePivot(inverse * (next - position) / scale - basePivot, hinge, joint.Sight(m, gun, true),
                    out float nextYaw, out float nextPitch);
                // Do not bypass the ordinary seek when acquiring a new contact.
                float error = Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(yaw, nextYaw)), Mathf.Abs(pitch - nextPitch));
                prepare *= Mathf.InverseLerp(35, 15, error);
                yaw = Mathf.LerpAngle(yaw, nextYaw, prepare);
                pitch = Mathf.LerpAngle(pitch, nextPitch, prepare);
            }
        }

        // Both hinge and outlet can sit off-axis. Traverse carries the
        // hinge around the ring; elevation rotates the outlet around the hinge.
        static void SolvePivot(Vector3 fromBase, Vector3 hinge, Vector3 tip, out float yaw, out float pitch)
        {
            yaw = Bearing(fromBase, hinge.x + tip.x);
            Vector3 to = Quaternion.AngleAxis(-yaw, Vector3.up) * fromBase - hinge;
            float angle = Mathf.Atan2(to.y, to.z);
            if (tip.y != 0)
            {
                float distance = Mathf.Sqrt(to.y * to.y + to.z * to.z);
                if (distance > Mathf.Abs(tip.y)) angle -= Mathf.Asin(tip.y / distance);
            }
            pitch = angle * Mathf.Rad2Deg;
        }

        private void FiringImpulse(Unit unit, Quaternion frame, out Vector3 thrust, out Vector3 rock)
        {
            thrust = rock = Vector3.zero;
            if (unit.Mounts == null) return;
            for (int slot = 0; slot < unit.Mounts.Length; slot++)
            {
                Mount mount = unit.Mounts[slot];
                if (mount == null || mount.Fired < 0 || world.Tick - mount.Fired > 7 ||
                    mount.FiredDirection == Vector3.zero) continue;
                FiringPose pose = FiringPose.Sample(unit, slot, world.Tick, PoseAlpha);
                if (pose.Kick == 0 && pose.Rock == 0) continue;

                Vector3 axis = mount.FiredDirection;
                float force = Mathf.Lerp(.58f, 1, pose.Force);
                if (pose.Kind == ShotKind.Bomb || unit.Role == Role.TorpedoBomber && pose.Kind == ShotKind.Torpedo)
                    axis = Vector3.down;
                else if (pose.Kind != ShotKind.Shell && pose.Kind != ShotKind.Bolt)
                    force *= .68f;
                thrust -= axis * (force * pose.Kick);
                rock += axis * (force * pose.Rock);
            }
            if (thrust == Vector3.zero && rock == Vector3.zero) return;
            Quaternion inverse = Quaternion.Inverse(frame);
            thrust = inverse * Vector3.ClampMagnitude(thrust, 1);
            rock = inverse * Vector3.ClampMagnitude(rock, 1);
        }

        internal static bool Waterborne(Unit unit) =>
            unit.Layer == Layer.Naval || unit.Layer == Layer.Sub ||
            unit.Layer == Layer.Amphibious && unit.Y <= 0;

        private void ReactToFire(Unit unit, float scale, ref Vector3 position, ref Quaternion orientation)
        {
            if (!unit.Powered || unit.Def.Building || Waterborne(unit) ||
                unit.Role == Role.Commander || unit.Role == Role.Walker) return;
            FiringImpulse(unit, orientation, out Vector3 thrust, out Vector3 rock);
            if (thrust == Vector3.zero && rock == Vector3.zero) return;

            bool flying = unit.Layer == Layer.Air;
            float response = Mathf.Clamp(1.7f / scale, .2f, 1);
            float travel = (flying ? .049f : .031f) * response;
            float tilt = (flying ? 1.8f : 1.49f) * response;
            Vector3 delta = thrust * travel;
            float pitch = -rock.z * tilt;
            if (flying)
                pitch += rock.y * tilt * .54f;
            else if (unit.Layer != Layer.Hover)
                delta.y = .007f * response * (Mathf.Abs(rock.z) + Mathf.Abs(rock.x));
            position += orientation * (delta * scale);
            orientation *= Quaternion.Euler(pitch, 0, rock.x * tilt);
        }
    }
}
