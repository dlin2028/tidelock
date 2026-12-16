using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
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
