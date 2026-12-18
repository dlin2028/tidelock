using UnityEngine;
using System.Collections.Generic;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color Fire = new Color(1, .46f, .145f);
        static readonly Color Vapor = new Color(.63f, .605f, .56f);
        static readonly Color Soot = new Color(.28f, .264f, .241f);

        static Vector3 WakeNormal(Vector3 direction) =>
            Vector3.Cross(direction, Mathf.Abs(direction.y) > .96f ? Vector3.right : Vector3.up).normalized;

        const int WakeLimit = 4096;
        readonly List<Wake> wakes = new List<Wake>(256);

        readonly struct Wake
        {
            public readonly Vector3 A, B;
            public readonly float Start, End, Width, Life, Delay;
            public readonly TrailStyle Style;
            public readonly Color Tint;
            public readonly int Owner;

            public Wake(Vector3 a, Vector3 b, float start, float end, ProjectileLook look, int owner)
            {
                A = a;
                B = b;
                Start = start;
                End = end;
                Width = look.Width * look.Scale;
                Life = look.Reach;
                // Samples follow the nose. Release bubbles once the stern has passed.
                Delay = Mathf.Min(.16f, look.Length * (end - start) / (Vector3.Distance(a, b) * Life));
                Style = look.Trail;
                Tint = Color.Lerp(Spindrift, look.Tint, .14f);
                Owner = owner;
            }

            public Color Bubbles(float age, float detail)
            {
                float release = Mathf.SmoothStep(0, 1, (age - Delay) * 34);
                return Opacity(Tint, detail * release * (1 - age) * (1 - age));
            }
        }

        void DrawWakes(Camera camera, CameraFrame frame, float clock, int viewer, float detail)
        {
            int kept = 0;
            int drawn = 0;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(1, camera.pixelHeight);
            for (int i = 0; i < wakes.Count; i++)
            {
                var span = wakes[i];
                float age = (clock - span.End) / span.Life;
                if (age >= 1) continue;
                if (kept != i) wakes[kept] = span;
                kept++;
                if (age < 0 || drawn >= 2048 || detail <= .03f || !frame.Canvas.InView(span.B, 5) ||
                    !Friendly(viewer, span.Owner) && (!world.Lit(viewer, Xz(span.A)) || !world.Lit(viewer, Xz(span.B)))) continue;
                float old = Mathf.Clamp01((clock - span.Start) / span.Life);
                float width = Mathf.Max(span.Width, pixel * 1.65f);
                float spread = span.Style == TrailStyle.Foam ? 2.6f : span.Style == TrailStyle.Bubbles ? .9f : 1.6f;
                float a = width * (.8f + spread * old);
                float b = width * (.8f + spread * age);
                Color tail = span.Bubbles(old, detail);
                Color nose = span.Bubbles(age, detail);
                Vector3 start = span.A, end = span.B;
                start.y += Mathf.Min(-start.y, .85f) * old;
                end.y += Mathf.Min(-end.y, .85f) * age;
                var fx = frame.Submerged;
                if (span.Style == TrailStyle.Vee && pixel < .19f && drawn < 2047)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, end - start).normalized * .62f;
                    fx.Wake(start - side * a, end - side * b, a * .78f, b * .78f, tail, nose);
                    fx.Wake(start + side * a, end + side * b, a * .78f, b * .78f, tail, nose);
                    drawn++;
                }
                else
                {
                    fx.Wake(start, end, a, b, tail, nose);
                    if (pixel < .12f && drawn < 2047)
                    {
                        float drift = Hash01(span.Owner, Mathf.RoundToInt(span.End * 100));
                        Vector3 bubble = end + WakeNormal((end - start).normalized) * (b * (drift - .5f));
                        bubble.y += Mathf.Min(-bubble.y, age * drift);
                        fx.Puff(bubble, b * (.39f + .55f * drift), nose, span.End * 47, age);
                        drawn++;
                    }
                }
                drawn++;

                // Only a faint, delayed disturbance reaches the surface on shallow runs.
                float strength = .19f * Mathf.Clamp01(1 + .52f * span.B.y);
                if (strength > 0 && drawn < 2048)
                {
                    start.y = end.y = .025f;
                    frame.Flight.Wake(start, end, a * 1.3f, b * 1.3f,
                        Opacity(tail, strength * Mathf.Clamp01(old * 7)),
                        Opacity(nose, strength * Mathf.Clamp01(age * 7)));
                    drawn++;
                }
            }
            if (kept < wakes.Count) wakes.RemoveRange(kept, wakes.Count - kept);
        }

        readonly struct Exhaust
        {
            public readonly Vector3 Point;
            public readonly float Time, Scale, Life;
            public readonly Color Tint;
            public readonly int Owner, Seed;

            public Exhaust(Vector3 point, float time, int owner, ProjectileLook look, int seed)
            {
                Point = point;
                Time = time;
                Scale = look.Scale * look.Width;
                Life = look.Trail switch
                {
                    TrailStyle.HeavyJet => .68f,
                    TrailStyle.VaporJet => .32f,
                    TrailStyle.SplitJet => .54f,
                    _ => .46f
                };
                Tint = look.Trail switch
                {
                    TrailStyle.HeavyJet => Color.Lerp(Soot, Vapor, .42f),
                    TrailStyle.VaporJet => Opacity(Ivory, .62f),
                    TrailStyle.PulseJet => Opacity(Vapor, .75f + .2f * Mathf.Sin(time * 31)),
                    _ => Vapor
                };
                Owner = owner;
                Seed = seed;
            }
        }

        readonly List<Exhaust> exhaust = new List<Exhaust>(512);

        void DrawExhaust(Camera camera, CameraFrame frame, float clock, int viewer)
        {
            int kept = 0;
            int drawn = 0;
            for (int i = 0; i < exhaust.Count; i++)
            {
                var puff = exhaust[i];
                float t = (clock - puff.Time) / puff.Life;
                if (t >= 1) continue;
                if (kept != i) exhaust[kept] = puff;
                kept++;
                if (t < 0 || drawn >= 1250 || !frame.Canvas.InView(puff.Point, 2)) continue;
                float spread = Mathf.Sqrt(t);
                float offset = Hash01(puff.Seed, 0) - .5f;
                Vector3 point = puff.Point + new Vector3(.31f * t, .54f * t + offset * spread * .19f, -.18f * t);
                if (!Friendly(viewer, puff.Owner) && !world.Lit(viewer, Xz(point))) continue;
                float size = (.18f + spread * .48f) * puff.Scale * (1 + .24f * offset);
                float opacity = Mathf.Min(1, t * 22) * .29f * (1 - t) * (1 - t);
                frame.Flight.Puff(point, size, Opacity(puff.Tint, opacity), puff.Seed, t);
                drawn++;
            }
            if (kept < exhaust.Count) exhaust.RemoveRange(kept, exhaust.Count - kept);
        }

        Fleet.Outlet LiveMuzzle(FlightPath launch)
        {
            int slot = launch.Port.Slot;
            var mounts = world.Get(launch.Source)?.Mounts;
            if (mounts != null && (uint)slot < (uint)mounts.Length && mounts[slot]?.Fired == launch.Fired &&
                fleet.TryOutlet(launch.Source, slot, out var current)) return current;
            return launch.Port;
        }

        void DrawDepartures(Camera camera, CameraFrame frame, float clock, float detail, int viewer)
        {
            DrawExhaust(camera, frame, clock, viewer);
            bool close = detail > .2f && camera.orthographicSize < 60;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(1, camera.pixelHeight);
            int count = 0, lingering = 0, kept = 0;
            for (int i = 0; i < smoke.Count; i++)
            {
                var launch = smoke[i];
                bool gun = launch.Blast.Life > 0;
                float age = clock - launch.Born;
                // A direct round may spend part of its first tick inside the barrel.
                if (gun) age -= Mathf.Max(0, launch.MuzzleTime);
                if (age >= (gun ? launch.Blast.Life : PlumeLife)) continue;
                smoke[kept++] = launch;
                Vector3 origin = launch.Port.Point;
                if (age < 0 || !frame.Canvas.InView(origin, Mathf.Max(5, 2 * launch.Blast.Length)) ||
                    !Friendly(viewer, launch.Owner) && !world.Lit(viewer, Xz(origin))) continue;
                // Long-lived clouds have a separate budget so they cannot starve new flashes.
                bool cloud = gun && age >= launch.Blast.Flash;
                if (cloud ? ++lingering > 96 : ++count > 170) continue;
                if (gun)
                {
                    DrawGunfire(frame, launch, age, pixel, close, (cloud ? lingering : count) <= 48);
                    continue;
                }

                // Rocket ignition and exhaust.
                float force = launch.Force;
                bool heavy = launch.Heavy;
                float scale = launch.Scale * .77f * (1 + force * .25f);
                const float duration = .065f;
                float pulse = age / duration * (heavy ? .68f : 1);
                if (!close && pulse >= 1) continue;
                float heat = 1 - Mathf.SmoothStep(0, 1, pulse);
                Color tint = Color.Lerp(new Color(1, .593f, .25f), launch.Tint, .37f);
                Vector3 axis = launch.Port.Direction;
                if (close)
                {
                    Vector3 side = WakeNormal(axis);
                    Vector3 up = Vector3.Cross(side, axis);
                    float t = age / PlumeLife;
                    float expansion = Mathf.Sqrt(t);
                    float opacity = Mathf.Min(1, age * 30) * (1 - t) * (1 - t) *
                        .32f * (1 + force * .48f);
                    int plumes = count <= 48 ? 5 : 2;
                    for (int j = 0; j < plumes; j++)
                    {
                        float angle = j * 2.4f + Hash01(launch.Seed, j);
                        float distance = (j + 1) / (float)plumes;
                        Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                        Vector3 shift = axis * (distance * (.29f + expansion * 1.7f)) +
                            radial * (expansion * (.16f + .39f * distance)) + Vector3.up * (t * t * .94f);
                        Color tone = Color.Lerp(Vapor, Soot, distance * .67f);
                        float radius = scale * (.13f + expansion * (.54f + distance * .48f));
                        frame.Flight.Puff(origin + shift * scale, radius, Opacity(tone, opacity), launch.Seed + j, t);
                    }
                }
                if (pulse >= 1) continue;
                Fleet.Outlet muzzle = LiveMuzzle(launch);
                origin = muzzle.Point;
                axis = muzzle.Direction;
                var fx = frame.Flight;
                Vector3 flare = origin + axis * (.20f * scale);
                float extent = scale * (.46f + .68f * heat) * (.94f + .12f * Hash01(launch.Seed, 7));
                fx.Flame(origin, origin + axis * extent, scale * .39f,
                    Opacity(tint, .77f * heat), launch.Seed, pulse);
                if (heavy && detail > .2f)
                {
                    fx.Glow(flare, scale * (1.24f + .44f * force), Opacity(launch.Tint, heat * .86f));
                    fx.Flame(origin, origin + axis * (extent * 1.63f), scale * .26f,
                        Opacity(Ivory, heat), launch.Seed + 1, pulse);
                }
                if (!close) continue;
                fx.Glow(flare, scale * .44f, Opacity(tint, heat * .43f));
                frame.Lights.Add(flare + Vector3.up * (.15f * scale), tint, (3.12f + 1.95f * force) * scale,
                    (.93f + .97f * force) * heat);

                if (count > 48 || scale < pixel * 7) continue;
                if (heavy)
                {
                    Vector3 side = WakeNormal(axis) * extent * (.62f + .68f * pulse);
                    for (int sign = -1; sign <= 1; sign += 2)
                        fx.Flame(flare, flare + side * sign + axis * (extent * .32f),
                            scale * .23f, Opacity(launch.Tint, heat * .84f), launch.Seed + sign, pulse);
                }
            }
            if (kept < smoke.Count) smoke.RemoveRange(kept, smoke.Count - kept);
        }
    }
}
