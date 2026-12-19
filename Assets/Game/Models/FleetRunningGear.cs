using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void MountWheel(Design design, Forge tire, Vector3 hub, float cap, Finish f)
        {
            float radius = hub.y - .012f;
            tire.Tube(V(cap, radius * .06f, 0), V(cap, radius * .41f, 0),
                radius * .077f, radius * .097f, f.Badge, 6);
            design.Hubs ??= new List<Vector3>(8);
            Articulate(design, tire, hub, Motion.Wheel, design.Hubs.Count);
            design.Hubs.Add(design.Parts[^1].Pivot);
        }

        void EngineerFloats(Design design, Spec spec, Finish f)
        {
            // The runners fold up beside the chassis, leaving the tools and running gear free.
            float span = f.Faction == 0 ? .71f : design.Width + .055f;
            float length = .64f + .06f * spec.Tier;
            design.Draft = Spec.PontoonDraft / design.Profile.y;
            design.TwinKeels = P(0, span + .24f);
            design.Width = span + .38f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hinge = V(side * span, .445f, -.085f);
                var pod = new Forge();
                float x = side * .12f;
                pod.Loft(x, Joint, f.Plate, .57f,
                    (-length, .304f, .103f, .083f), (-.82f * length, .30f, .143f, .142f),
                    (.63f * length, .30f, .143f, .142f), (.91f * length, .27f, .108f, .106f),
                    (1.08f * length, .217f, .051f, .042f));
                pod.Tube(V(x, .30f, -length), V(x, .30f, -length - .04f), .083f, .069f, Steel, 10, Dark);
                pod.Box(x, 0, .067f, length * .62f, .435f, .45f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * length * .52f;
                    var joint = V(0, 0, z);
                    design.Hull.Tube(hinge + joint - V(side * .38f, 0, 0), hinge + joint, .066f, .051f, Steel, 8);
                    pod.Tube(joint - Vector3.forward * .069f, joint + Vector3.forward * .069f, .072f, .072f, Joint, 10, f.Edge);
                    pod.Tube(joint, V(x, .26f, z), .052f, .042f, f.Edge, 8);
                    pod.Tube(V(x, .30f, z - .041f), V(x, .30f, z + .041f), .153f, .153f,
                        end > 0 ? Warning : f.Edge, 10);
                    pod.Box(x + side * .14f, z, .018f, .041f, .271f, .331f, end > 0 ? Lamp : Hot);
                }
                Articulate(design, pod, hinge, Motion.Pontoon, side);
            }
        }

        static Quaternion FloatRotation(Part part, float extension) =>
            Quaternion.AngleAxis(-part.Index * 110 * extension, Vector3.forward);

        // Use the local grade so the hinges have room to swing on both steep and shallow banks.
        float FloatExtension(Vector2 p, float bed, float scale)
        {
            if (bed >= 2 * scale) return 0;
            if (bed <= -.15f * scale) return 1;
            float relief = Mathf.Max(Mathf.Abs(world.Map.Height(p + Vector2.right * scale) - world.Map.Height(p - Vector2.right * scale)),
                Mathf.Abs(world.Map.Height(p + Vector2.up * scale) - world.Map.Height(p - Vector2.up * scale)));
            float start = Mathf.Max(.24f * scale, relief * .95f);
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, -.15f * scale, bed));
        }

        static void FloatAttitude(float bed, float draft, float time, float movement,
            ref float y, ref float pitch, ref float roll)
        {
            float buoyancy = Mathf.SmoothStep(0, 1, -bed / draft);
            y = Mathf.Max(-draft, bed) + buoyancy * draft * .14f * Mathf.Sin(time * 2.1f);
            pitch = Mathf.Lerp(pitch, Mathf.Sin(time * 1.9f) * 1.45f - movement * 3, buoyancy);
            roll = Mathf.Lerp(roll, Mathf.Cos(time * 2.35f) * 1.8f, buoyancy);
        }

        struct TirePose
        {
            public float Steer, Distance;

            public void Advance(Vector3 hub, float forward, float lateral, float turn, float elapsed)
            {
                float along = forward - hub.x * turn;
                float across = lateral + hub.z * turn;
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
                hub.y += drive.Compression + (hub.z * drive.Pitch - hub.x * drive.Roll) * Mathf.Deg2Rad;
            }
            return Quaternion.Euler(travel * Mathf.Rad2Deg / radius, steer, 0);
        }
    }
}
