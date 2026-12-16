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
            public readonly float Start, End, Width, Life;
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
                Style = look.Trail;
                Tint = Color.Lerp(Spindrift, look.Tint, .27f);
                Owner = owner;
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
                float spread = span.Style == TrailStyle.Foam ? 4.3f : span.Style == TrailStyle.Bubbles ? 1.65f : 3;
                float a = width * (1 + spread * old);
                float b = width * (1 + spread * age);
                Color tail = Opacity(span.Tint, detail * .92f * (1 - old) * (1 - old));
                Color nose = Opacity(span.Tint, detail * .92f * (1 - age) * (1 - age));
                if (span.Style == TrailStyle.Vee && pixel < .19f && drawn < 2047)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, span.B - span.A).normalized * .69f;
                    frame.Flight.Wake(span.A - side * a, span.B - side * b, a * .71f, b * .71f, tail, nose);
                    frame.Flight.Wake(span.A + side * a, span.B + side * b, a * .71f, b * .71f, tail, nose);
                    drawn++;
                }
                else
                {
                    bool bubbles = span.Style == TrailStyle.Bubbles;
                    frame.Flight.Wake(span.A, span.B, a, b, bubbles ? Opacity(tail, .47f) : tail, nose);
                    if (bubbles && pixel < .12f && drawn < 2047)
                    {
                        frame.Flight.Puff(span.B + Vector3.up * (.08f * age), b * .94f,
                            Opacity(nose, .39f), span.End * 47, age);
                        drawn++;
                    }
                }
                drawn++;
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

        void DrawDepartures(Camera camera, CameraFrame frame, float clock, float detail, int viewer)
        {
            DrawExhaust(camera, frame, clock, viewer);
            int count = 0;
            int kept = 0;
            for (int i = 0; i < smoke.Count; i++)
            {
                var launch = smoke[i];
                float age = clock - launch.Born;
                if (age >= PlumeLife) continue;
                smoke[kept++] = launch;
                Vector3 origin = launch.Port.Point;
                if (count >= 170 || age < 0 || !frame.Canvas.InView(origin, 5) ||
                    !Friendly(viewer, launch.Owner) && !world.Lit(viewer, Xz(origin))) continue;
                count++;
                bool close = detail > .2f && camera.orthographicSize < 60;
                bool rocket = Motor(launch.Kind);
                bool bolt = launch.Kind == ShotKind.Bolt;
                float force = 0;
                if (close && world.Get(launch.Source) is Unit unit && unit.Mounts != null &&
                    (uint)launch.Port.Slot < (uint)unit.Mounts.Length)
                    force = Spectacle.Force(unit.Mounts[launch.Port.Slot]?.LastGun, unit.Def);
                float scale = launch.Scale * (bolt ? .76f : rocket ? .77f : 1) * (1 + force * .25f);
                Vector3 axis = launch.Port.Direction;
                if (close)
                {
                    Vector3 side = WakeNormal(axis);
                    Vector3 up = Vector3.Cross(side, axis);
                    float t = age / PlumeLife;
                    float expansion = Mathf.Sqrt(t);
                    float opacity = Mathf.Min(1, age * 30) * (1 - t) * (1 - t) *
                        (bolt ? .19f : .32f) * (1 + force * .48f);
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
                    if (!rocket && !bolt && age < .32f && count <= 48)
                    {
                        float burst = age / .32f;
                        float spread = Mathf.Sqrt(burst);
                        Color haze = Opacity(Vapor, opacity * (1 - burst));
                        Vector3 throat = origin + (axis * .14f + Vector3.up * burst * .37f) * scale;
                        Vector3 roll = side * (scale * spread * (.69f + .44f * force));
                        float width = (.13f + .58f * spread) * scale;
                        frame.Flight.Puff(throat + roll, width, haze, launch.Seed + 5, burst);
                        frame.Flight.Puff(throat - roll, width, haze, launch.Seed + 6, burst);
                    }
                }
                float pulse = age / (bolt ? .071f : rocket ? .065f : .092f + .027f * force);
                if (launch.Heavy) pulse *= .68f;
                if (pulse >= 1) continue;
                if (launch.Fired == world.Tick - 1 && fleet.TryOutlet(launch.Source, launch.Port.Slot, out var current))
                {
                    origin = current.Point;
                    axis = current.Direction;
                }
                float heat = 1 - Mathf.SmoothStep(0, 1, pulse);
                Color tint = bolt ? launch.Tint : Color.Lerp(new Color(1, .593f, .25f), launch.Tint, .37f);
                float extent = scale * (.46f + .68f * heat) * (.94f + .12f * Hash01(launch.Seed, 7));
                frame.Flight.Flame(origin, origin + axis * extent, scale * .39f, Opacity(tint, .77f * heat), launch.Seed, pulse);
                if (launch.Heavy && detail > .2f)
                {
                    Vector3 flare = origin + axis * (.20f * scale);
                    frame.Flight.Glow(flare, scale * 1.24f, Opacity(launch.Tint, heat * .86f));
                    frame.Flight.Flame(origin, origin + axis * (extent * 1.63f), scale * .26f,
                        Opacity(Ivory, heat), launch.Seed + 1, pulse);
                    if (close && count <= 48)
                    {
                        Vector3 side = WakeNormal(axis) * extent * (.62f + .68f * pulse);
                        for (int sign = -1; sign <= 1; sign += 2)
                            frame.Flight.Flame(flare, flare + side * sign + axis * (extent * .32f),
                                scale * .23f, Opacity(launch.Tint, heat * .84f), launch.Seed + sign, pulse);
                    }
                }
                if (close)
                {
                    Vector3 flare = origin + axis * (.163f * scale);
                    frame.Flight.Glow(flare, scale * .44f, Opacity(tint, heat * .43f));
                    frame.Lights.Add(flare + Vector3.up * (.15f * scale), tint, (3.12f + 1.95f * force) * scale,
                        (.93f + .97f * force) * heat);
                }
            }
            if (kept < smoke.Count) smoke.RemoveRange(kept, smoke.Count - kept);
        }
    }
}
