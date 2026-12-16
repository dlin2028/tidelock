using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void DrawBuildup(CameraFrame frame, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int count, bool heavy)
        {
            var fx = frame.Flight;
            float phase = t * look.Spin;
            if (look.Style == ImpactStyle.Singularity)
            {
                float pull = 1 - t * t;
                float core = size * (.18f + pull * (.85f + .32f * Mathf.Sin(Mathf.PI * t)));
                if (heavy) frame.Lens(pos, core * 1.25f, Opacity(tint, .48f * pull));
                for (int i = 0; i < count; i++)
                {
                    // Each arm spirals faster as the orbit decays. Draw it behind the shadow.
                    float angle = i * (2 * Mathf.PI / count) + phase * (1 + 2 * t);
                    Vector3 start = pos + Radial(angle) * (.13f * size);
                    for (int j = 1; j <= 4; j++)
                    {
                        float u = j * .25f;
                        Vector3 side = Radial(angle - look.Spin * u);
                        Vector3 end = pos + (side + Vector3.up * (look.Rise * .37f * (i % 2 == 0 ? 1 : -1)))
                            * (size * u * pull * 1.46f);
                        fx.Streak(start, end, size * .072f, size * .051f, Opacity(tint, 1.25f - u), Opacity(tint, 1 - u));
                        start = end;
                    }
                    fx.Puff(start, size * .21f, Opacity(Vapor, pull * .74f), i, t);
                }
                fx.BlackHole(pos, core, tint, phase * 9);
                return;
            }

            float charge = .2f + t * t * .8f;
            float radius = size * charge;
            fx.Glow(pos, radius * 1.85f, Opacity(tint, .42f * charge));
            fx.Orb(pos, radius, tint, phase * 11);
            frame.Lights.Add(pos, tint, size * 2, charge * .48f * tint.a);
            for (int i = 0; i < count; i++)
            {
                float beat = Mathf.Repeat(t * 2 + i / (float)count, 1);
                Vector3 axis = Radial(i * (2 * Mathf.PI / count) + phase) + Vector3.up * (.61f * look.Rise);
                Vector3 tip = pos + axis * (radius * .73f + size * (1 - beat));
                fx.Streak(tip + axis * (size * .51f), tip, 0, .092f * size,
                    Opacity(tint, 0), Opacity(Ivory, tint.a * Mathf.Sin(beat * Mathf.PI)));
            }
        }

        static void DrawRelease(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look, Color tint, int count)
        {
            float front = 1 - (1 - t) * (1 - t);
            float phase = look.Spin * t;
            float radius = size * (.18f + 1.18f * front);
            if (look.Style == ImpactStyle.Sphere)
            {
                fx.Sphere(pos, radius, Opacity(tint, 1 - t * t), phase * 9);
                for (int i = 0; i < count; i++)
                {
                    float angle = i * (2 * Mathf.PI / count) + phase;
                    float y = Mathf.Sin(2 * angle) * Mathf.Min(.82f, look.Rise * .53f);
                    var point = Radial(angle) * Mathf.Sqrt(1 - y * y) + Vector3.up * y;
                    fx.Glow(pos + point * (radius * .84f), .35f * size, Opacity(tint, 1 - t));
                }
                return;
            }

            bool collapse = look.Style == ImpactStyle.Singularity;
            fx.Glow(pos, size * (collapse ? 2.2f : 1.6f), Opacity(tint, .64f * (1 - t * 2)));
            if (collapse) fx.Sphere(pos, radius * 1.16f, Opacity(tint, 1 - t * 1.6f), -phase * 14);
            else fx.Orb(pos, size * (1 - t), Opacity(Ivory, tint.a * (1 - t)), phase * 13);
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2 * Mathf.PI / count) + phase * (collapse ? -2.8f : .34f);
                Vector3 axis = Radial(angle);
                if (collapse)
                {
                    float lift = look.Rise * Mathf.Sin(angle * 2) * .32f;
                    Vector3 tip = pos + (axis + Vector3.up * lift) * (radius * 1.27f);
                    Vector3 tail = pos + Radial(angle + .82f * look.Spin) * radius;
                    fx.Streak(tail, tip, 0, .124f * size, Opacity(tint, 0), Opacity(tint, 1 - t));
                    fx.Glow(tip, .29f * size, Opacity(Ivory, tint.a * (1 - t)));
                }
                else
                {
                    Vector3 spike = (axis + Vector3.up * ((i % 2 == 0 ? .29f : 1.12f) * look.Rise)) * radius;
                    fx.Flame(pos + spike * front * .54f, pos + spike * 1.12f, size * .39f, Opacity(tint, .62f * (1 - t)), i, t);
                }
            }
        }

        static void DrawDischarge(FlightMesh fx, Camera camera, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool close)
        {
            float fade = 1 - t;
            int stamp = seed + Mathf.FloorToInt(t * 18);
            if (look.Style == ImpactStyle.Lightning)
            {
                // Keep small discharges on the contact. Only larger hits get a descending bolt.
                float strike = fade * (.54f + .46f * Mathf.Cos(t * 18));
                if (size > 1)
                {
                    Vector3 sky = pos + Vector3.up * (size * 1.4f * look.Rise);
                    if (close) Lightning(fx, camera, sky, pos, .04f * size, tint, strike * tint.a, stamp);
                    else fx.Streak(sky, pos, 0, .1f * size, Opacity(tint, 0), Opacity(tint, strike));
                }
                fx.Glow(pos, size * 1.3f, Opacity(tint, strike));
                for (int i = 0; i < count; i++)
                {
                    Vector3 side = Radial(seed + i * (2 * Mathf.PI / count));
                    Vector3 knee = pos + (side + Vector3.up * Hash01(stamp, i)) * (size * .51f);
                    Vector3 tip = pos + side * (size * (.79f + .56f * t));
                    fx.Streak(pos, knee, .073f * size, .044f * size, Opacity(Ivory, fade * tint.a), Opacity(tint, fade));
                    fx.Streak(knee, tip, .044f * size, 0, Opacity(tint, fade), Opacity(tint, 0));
                }
                return;
            }

            // Short, intermittent red arcs cross the surface instead of striking from above.
            fx.Glow(pos, size * 1.36f, Opacity(tint, fade * (.45f + .48f * Hash01(stamp, 2))));
            for (int i = 0; i < count; i++)
            {
                float blink = Hash01(stamp, i);
                float angle = i * (2 * Mathf.PI / count) + look.Spin * t;
                Vector3 axis = Radial(angle);
                Vector3 point = pos + axis * (size * .12f);
                var arc = Opacity(tint, fade * (.43f + .57f * blink));
                for (int j = 1; j <= 3; j++)
                {
                    Vector3 bend = Radial(angle + 1.57f) * (Hash01(stamp + j, i) - .5f);
                    Vector3 next = pos + size * (axis * (j * .34f * (.49f + blink)) +
                        bend * .71f + Vector3.up * ((j & 1) * .32f * look.Rise));
                    fx.Streak(point, next, .074f * size, .048f * size, arc, arc);
                    point = next;
                }
                fx.Glow(point, .35f * size, arc);
            }
        }

        static void DrawFizz(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look, Color tint, int seed, int count)
        {
            fx.Glow(pos, size * .93f, Opacity(tint, 1 - t));
            for (int i = 0; i < count + 1; i++)
            {
                float cycle = t * 2 + Hash01(seed, i);
                float u = Mathf.Repeat(cycle, 1);
                float angle = i * 2.4f + look.Spin * u;
                Vector3 point = pos + size * (Radial(angle) * (.23f + .68f * u) + Vector3.up * (u * u * 1.63f * look.Rise));
                float pulse = Mathf.Sin(u * Mathf.PI) * (1 - t);
                float radius = size * (.09f + .22f * u);
                fx.Sphere(point, radius, Opacity(tint, pulse), cycle * 11);
                fx.Glow(point, radius * 1.7f, Opacity(tint, pulse));
            }
        }

        static void DrawFallout(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool water)
        {
            float fade = .65f * Mathf.Sin(Mathf.PI * t);
            bool ash = look.Style is ImpactStyle.Dust or ImpactStyle.Eruption or ImpactStyle.Cluster or ImpactStyle.Flak;
            for (int i = 0; i < count; i++)
            {
                float drift = (.55f + Hash01(seed, i)) * Mathf.Sqrt(t);
                float rise = look.Rise * (1 + Hash01(seed + 7, i)) * t;
                Vector3 side = Radial(seed + i * 2.4f + (ash ? 0 : look.Spin * t));
                Vector3 point = pos + (side * drift + Vector3.up * rise) * size;
                if (ash || water)
                    fx.Puff(point, size * (.43f + .62f * t), Opacity(water ? Spindrift : Soot, fade * .56f), seed + i, t);
                else
                {
                    float pulse = .6f + .39f * Mathf.Sin(i + look.Lobes * t * 4);
                    fx.Glow(point, size * .53f, Opacity(tint, pulse * fade));
                    fx.Streak(point - Vector3.up * (size * .36f), point, 0, size * .047f, Opacity(tint, 0), Opacity(tint, fade));
                }
            }
        }
    }
}
