using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Night Estuary moves one diagonal at a time. A pair shares a world-space
        // center and heading, so even a turn in place leaves its supports planted.
        sealed class EstuaryGait
        {
            struct Stance
            {
                public Vector2 Center;
                public float Yaw;

                public static Stance Lerp(Stance a, Stance b, float t) => new Stance
                {
                    Center = Vector2.Lerp(a.Center, b.Center, t),
                    Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t)
                };

                public float Gap(Stance other, float scale) => Vector2.Distance(Center, other.Center) / scale
                    + Mathf.Abs(Mathf.DeltaAngle(Yaw, other.Yaw)) * Mathf.Deg2Rad * Radius;
            }

            static readonly float Radius = new Vector2(EstuaryFoot.x, EstuaryFoot.z).magnitude;
            public readonly Leg[] Pads = new Leg[4];
            readonly Stance[] planted = new Stance[2];
            Stance previous, target;
            float last = float.NegativeInfinity, phase, effort;
            bool opening;
            int swing;

            public void Advance(Odometer track, float scale, float clock, bool swimming)
            {
                Stance current = new Stance { Center = track.Position, Yaw = track.Heading };
                float dt = track.Last - last;
                if (swimming || dt < 0 || dt > .4f || previous.Gap(current, scale) > 1 + 3 * dt)
                {
                    planted[0] = planted[1] = current;
                    phase = effort = 0;
                    for (int i = 0; i < Pads.Length; i++) Pads[i].Touch = -1;
                }
                else if (dt > 0)
                {
                    Vector2 velocity = (current.Center - previous.Center) / dt;
                    float turn = Mathf.DeltaAngle(previous.Yaw, current.Yaw) / dt;
                    // Substeps preserve alternating contacts at high simulation speed.
                    int pieces = Mathf.CeilToInt(dt * 60);
                    for (int i = 1; i <= pieces; i++)
                        Step(Stance.Lerp(previous, current, (float)i / pieces), velocity, turn, scale, dt / pieces, clock);
                }
                last = track.Last;
                previous = current;
            }

            void Step(Stance current, Vector2 velocity, float turn, float scale, float dt, float clock)
            {
                float speed = velocity.magnitude / scale + Mathf.Abs(turn) * Mathf.Deg2Rad * Radius;
                float gap = planted[swing].Gap(current, scale);
                if (phase == 0 && speed < .025f)
                {
                    // Complete the step and set down the trailing pair after braking.
                    float other = planted[1 - swing].Gap(current, scale);
                    if (Mathf.Max(gap, other) < .075f) return;
                    if (gap < .075f) swing = 1 - swing;
                }
                float rate = speed < .025f ? 1.85f :
                    Mathf.Max(1.05f + .65f * Mathf.Clamp01(speed), speed / (2 * EstuaryStride));
                // On the first step neither pair is ahead of the hull yet.
                if (phase == 0) opening = gap < .08f && speed > .4f;
                if (opening) rate *= 1.7f;
                float next = phase + dt * rate;
                float ahead = (1.5f - next) / rate;
                var landing = new Stance { Center = current.Center + velocity * ahead, Yaw = current.Yaw + turn * ahead };
                if (phase == 0)
                {
                    target = landing;
                    effort = Mathf.Clamp(planted[swing].Gap(target, scale) / (3 * EstuaryStride), .3f, 1);
                }
                else
                {
                    float follow = Mathf.SmoothStep(1, 0, (phase - .55f) / .4f);
                    target = Stance.Lerp(target, landing, follow * (1 - Mathf.Exp(-18 * dt)));
                }
                if (next < 1)
                {
                    phase = next;
                    return;
                }
                planted[swing] = target;
                Pads[2 * swing].Touch = Pads[2 * swing + 1].Touch = clock;
                swing = 1 - swing;
                phase = 0;
            }

            public void Solve(Game game, float scale, Quaternion body, ref Vector3 root, ref float movement, float tuck)
            {
                // Seat the new diagonal before releasing its opposite. Phase
                // includes the load transfer so stride length remains unchanged.
                float swingPhase = Mathf.InverseLerp(.18f, 1, phase);
                float arc = Mathf.Sin(swingPhase * Mathf.PI);
                float lift = EstuaryLift * arc * arc * effort * (1 - tuck);
                if (phase > 0 || Pads[0].Touch == game.VisualTime || Pads[2].Touch == game.VisualTime)
                    movement = Mathf.Max(movement, effort * .6f);
                float plant = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .25f));
                root.y -= (lift * .12f + plant * .036f * effort * (1 - tuck)) * scale;
                Vector2 support = planted[1 - swing].Center - previous.Center;
                Vector2 shift = Vector2.ClampMagnitude(support, .38f * scale) * (arc * effort * .19f * (1 - tuck));
                root += V(shift.x, 0, shift.y);
                Quaternion inverse = Quaternion.Inverse(body);
                for (int i = 0; i < Pads.Length; i++)
                {
                    int pair = i / 2;
                    int side = i % 2 == 0 ? -1 : 1;
                    Vector3 corner = V(side, 1, pair == 0 ? side : -side);
                    Vector3 rest = Vector3.Scale(EstuaryFoot, corner);
                    ref Leg pad = ref Pads[i];
                    var pose = pair == swing ? Stance.Lerp(planted[pair], target, Mathf.SmoothStep(0, 1, swingPhase)) : planted[pair];
                    Vector3 offset = Quaternion.AngleAxis(pose.Yaw, Vector3.up) * rest;
                    pad.Print = pose.Center + P(offset.x, offset.z) * scale;
                    pad.Yaw = pose.Yaw;
                    Quaternion sole = PrintSlope(game, pad.Print, EstuaryPadLength * scale) * Quaternion.Euler(0, pose.Yaw, 0);
                    Vector3 foot = V(pad.Print.x, game.SurfaceHeight(pad.Print), pad.Print.y)
                        + (sole * Vector3.up * EstuaryFoot.y + Vector3.up * (pair == swing ? lift : 0)) * scale;
                    pad.Sole = inverse * sole;
                    pad.Foot = inverse * (foot - root) / scale;
                    if (tuck > 0)
                    {
                        pad.Foot = Vector3.Lerp(pad.Foot, rest + V(-side * .12f, EstuaryLift, -.16f), tuck);
                        pad.Sole = Quaternion.Slerp(pad.Sole, Quaternion.identity, tuck);
                    }
                    BendEstuaryLeg(corner, ref pad);
                }
            }
        }

        void PoseEstuary(Game game, Unit u, float scale, Quaternion body, ref Vector3 root, ref float movement)
        {
            if (!tracks.TryGetValue(u, out var track)) return;
            if (!u.Ready || u.Launch != null)
            {
                track.Estuary = null;
                return;
            }
            float tuck = u.Diving ? Mathf.InverseLerp(.05f, .28f, (root.y - game.SurfaceHeight(track.Position)) / scale) : 0;
            var gait = track.Estuary ??= new EstuaryGait();
            gait.Advance(track, scale, trailClock, tuck >= 1);
            gait.Solve(game, scale, body, ref root, ref movement, tuck);
        }
    }
}
