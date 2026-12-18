using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Steering and roll act around the hub, never the midpoint of a shared axle.
        void MountWheel(Design design, Forge tire, Vector3 hub, float cap, Finish f)
        {
            float radius = hub.y - .012f;
            // One painted lug stays readable when the repeated tread pattern aliases at speed.
            tire.Tube(V(cap, radius * .06f, 0), V(cap, radius * .41f, 0),
                radius * .077f, radius * .097f, f.Badge, 6);
            design.Hubs ??= new List<Vector3>(8);
            Articulate(design, tire, hub, Motion.Wheel, design.Hubs.Count);
            design.Hubs.Add(design.Parts[^1].Pivot);
        }

        struct TirePose
        {
            public float Steer, Distance;

            public void Advance(Vector3 hub, float forward, float lateral, float turn, float elapsed)
            {
                float along = forward - hub.x * turn;
                float across = lateral + hub.z * turn;
                // Straighten for a skid turn. A sliding chassis must not snap its wheels
                // around each time an inside tire crosses through zero speed.
                float speed = Mathf.Abs(forward);
                float angle = Mathf.Atan2(across * Mathf.Sign(forward), Mathf.Max(Mathf.Abs(along), elapsed * .15f));
                float target = Mathf.Clamp(angle * Mathf.Rad2Deg, -18, 18) * Mathf.Clamp01(speed / (elapsed * .5f));
                Steer = Mathf.MoveTowards(Steer, target, elapsed * 115);
                float yaw = Steer * Mathf.Deg2Rad;
                Distance += along * Mathf.Cos(yaw) + across * Mathf.Sin(yaw);
            }
        }

        static void RollChassis(Design design, Odometer drive, Vector2 delta, float heading, float elapsed)
        {
            float turn = Mathf.DeltaAngle(drive.Heading, heading) * Mathf.Deg2Rad;
            float mid = drive.Heading * Mathf.Deg2Rad + turn * .5f;
            Vector2 nose = P(Mathf.Sin(mid), Mathf.Cos(mid));
            float forward = Vector2.Dot(delta, nose);
            drive.Distance += forward;
            drive.Turn += turn;
            if (design.Hubs == null) return;
            drive.Tires ??= new TirePose[design.Hubs.Count];
            float lateral = Vector2.Dot(delta, P(nose.y, -nose.x));
            for (int i = 0; i < design.Hubs.Count; i++)
                drive.Tires[i].Advance(design.Hubs[i], forward, lateral, turn, elapsed);
        }

        // Spring travel is measured in model space. Normalize acceleration by the
        // available drive force so a slow crawler still settles on its rear bogies.
        static void SpringChassis(Odometer wheel, Spec spec, Design design, float scale, float heading,
            float movement, float elapsed)
        {
            float acceleration = (movement - wheel.Speed) * spec.Speed / elapsed;
            float load = Mathf.Clamp(acceleration / Mathf.Max(.1f, spec.Accel), -1, 1);
            float turn = Mathf.DeltaAngle(wheel.Heading, heading) / elapsed;
            float lateral = Mathf.Clamp(turn / Mathf.Max(1, spec.Turn), -1, 1) * movement;
            bool rolling = design.Contact.Kind is Plume.Tread or Plume.Tire;
            float compression = rolling ? .012f * Mathf.Abs(load) + .008f * Mathf.Abs(lateral) : 0;
            Vector3 target = V(-load * (scale > 3 ? .97f : 1.65f), lateral * 1.72f, compression);
            Vector3 state = V(wheel.Pitch, wheel.Roll, wheel.Compression);
            float frequency = Mathf.Lerp(14, 6, Mathf.InverseLerp(.85f, 4.5f, scale));
            // Integrate only once per distinct visual time, including split cameras.
            int steps = Mathf.CeilToInt(elapsed * 60);
            float dt = elapsed / steps;
            for (int i = 0; i < steps; i++)
            {
                wheel.SpringVelocity += ((target - state) * frequency - wheel.SpringVelocity * 1.16f) * (dt * frequency);
                state += wheel.SpringVelocity * dt;
            }
            wheel.Pitch = state.x;
            wheel.Roll = state.y;
            wheel.Compression = state.z;
        }

        static Quaternion WheelPose(Part part, Odometer drive, float travel, ref Vector3 hub)
        {
            float radius = hub.y - .012f * part.TravelScale;
            float steer = 0;
            if (drive?.Tires != null)
            {
                TirePose wheel = drive.Tires[part.Index];
                steer = wheel.Steer;
                travel = wheel.Distance;
                // Let the suspension take up the body lean instead of lifting a row of wheels.
                hub.y += drive.Compression + (hub.z * drive.Pitch - hub.x * drive.Roll) * Mathf.Deg2Rad;
            }
            return Quaternion.Euler(travel * Mathf.Rad2Deg / radius, steer, 0);
        }
    }
}
