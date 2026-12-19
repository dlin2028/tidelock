using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawIskurBlast(CameraFrame frame, Vector3 pos, float radius, float age, float t, float front,
            int seed, bool water, bool surface, bool close, bool commander, in ProjectileLook warhead)
        {
            var fx = frame.Flight;
            var blue = new Color(.075f, .34f, 1);
            var cyan = new Color(.12f, .91f, 1);
            var white = new Color(.74f, .97f, 1);
            // The field first pulls the ionized air inward, then releases it in two pulses.
            float pinch = commander ? .11f : .16f;
            float charge = Mathf.Clamp01(front / pinch);
            float release = Mathf.Clamp01((front - pinch) / (1 - pinch));
            float surge = 1 - Mathf.Pow(1 - release, 5);
            float fade = 1 - Mathf.SmoothStep(0, 1, (release - .4f) / .6f);
            float flash = Mathf.Exp(-Mathf.Abs(front - pinch) * 19);
            float rise = .14f + .21f * charge + .25f * surge + .44f * release;
            Vector3 center = pos + Vector3.up * (radius * rise);
            float field = .12f + .76f * (1 - charge * charge) + .6f * surge;
            float height = commander ? 1.41f : 1.18f;
            float spin = Hash01(seed, 3) * 6.283f;

            if (surface && t > .3f * pinch && t < .5f)
                DisplacedSurface(fx, pos, radius * 1.48f, (t - .3f * pinch) / (.5f - .3f * pinch),
                    seed + 107, close ? 32 : 16, water ? .85f : .47f);

            if (front < pinch)
            {
                int count = close ? 62 : 21;
                for (int i = 0; i < count; i++)
                {
                    float u = Mathf.Clamp01((charge - .22f * Hash01(seed, i)) * 1.29f);
                    float length = radius * (1 - u * u) * (.76f + .73f * Hash01(seed + 5, i));
                    Vector3 dir = Radial(spin + i * 2.4f + u * .53f);
                    dir.y = .73f * Hash01(seed + 3, i) - .12f;
                    Vector3 tip = center + length * dir;
                    fx.Streak(tip + dir * (radius * .34f), tip, 0, radius * .014f,
                        Opacity(blue, 0), Opacity(cyan, 4 * u * (1 - u)));
                }
            }

            if (release > 0)
                IskurVortex(frame, pos, radius, age, t, surge, spin, seed, close, water, commander);

            if (front < 1)
            {
                float core = .067f + .38f * surge * (1 - .44f * release * release);
                fx.Volume(FlightMesh.Shell.Core, center, radius * core, Opacity(cyan, fade), seed, front, height);
                fx.Volume(FlightMesh.Shell.Fire, center, radius * field, Opacity(blue, fade), seed + 13, front, height);
                if (surface && release > 0)
                {
                    float wave = 1 - Mathf.Pow(1 - release, 3);
                    float force = Mathf.Clamp01(release * 16) * (1 - release * release);
                    fx.Volume(FlightMesh.Shell.Pressure, pos, radius * (.1f + 1.52f * wave),
                        Opacity(cyan, force), seed, release, .71f);
                    fx.Volume(FlightMesh.Shell.Pressure, pos, radius * (.08f + 1.24f * wave * wave),
                        Opacity(blue, force), seed + 23, release, .96f);
                }

                float pulse = fade * (.84f + .16f * Mathf.Sin(front * 31));
                frame.Lights.Add(center, Color.Lerp(blue, white, flash), radius * (2.74f + 2 * flash),
                    4.2f * pulse + 16 * flash);
                fx.Glow(center, radius * 1.5f, Opacity(white, .32f * pulse + .38f * flash), lens: true);
                fx.BlastBloom(center, radius * 3.2f, blue, Mathf.Abs(front - pinch) * 8, front);
            }

            // A short-lived polar discharge rises through the suspended field.
            float vent = surge * (1 - Mathf.SmoothStep(0, 1, (t - .18f) / .32f));
            if (vent > 0)
            {
                Vector3 top = pos + Vector3.up * (radius * (1.4f + .52f * surge));
                fx.Streak(pos, top, radius * .21f, radius * .049f, Opacity(blue, vent * .72f), Opacity(cyan, 0));
                fx.Streak(pos, top, radius * .038f, 0, Opacity(white, vent), Opacity(cyan, .32f * vent));
                fx.Glow(pos, radius * .64f, Opacity(cyan, vent), lens: true);
            }
            if (t < .48f)
                IskurDischarge(fx, center, pos, radius, field, t, spin, seed, close, surface, cyan, white);
        }

        // Vortices rise independently. Their axes tip over and their cores unroll into wisps.
        static void IskurVortex(CameraFrame frame, Vector3 pos, float radius, float age, float t, float surge,
            float spin, int seed, bool close, bool water, bool commander)
        {
            var fx = frame.Flight;
            int count = close ? 22 : 13;
            float fade = surge * (1 - Mathf.SmoothStep(0, 1, (t - .42f) / .58f));
            Vector3 hub = pos + Vector3.up * (radius * (.21f * surge + .99f * t)) + SmokeWind * age;
            float distance = radius * (.64f * surge + .38f * t);
            frame.Lights.Cloud(hub, distance * 1.32f, .42f * fade);
            for (int i = 0; i < count; i++)
            {
                float variance = Hash01(seed + 6, i);
                float turn = spin + i * 2.4f + t * (2.17f + 1.55f * variance);
                float roll = 6.283f * Hash01(seed + 20, i) + 7 * t;
                float tilt = .18f * Mathf.Cos(turn) + .21f * Mathf.Sin(roll) + .19f * variance;
                Vector3 side = Radial(turn);
                var point = hub + distance * ((.96f + .19f * Mathf.Cos(roll)) * side + Vector3.up * tilt);
                float width = radius * (.19f + .18f * variance + .16f * t) * surge;
                var ion = Color.Lerp(new Color(.042f, .067f, .65f), new Color(.16f, .65f, .78f), variance);
                if (water) ion = Color.Lerp(ion, Spindrift, .37f);
                fx.Volume(FlightMesh.Shell.Smoke, point, width, Opacity(ion, fade * .8f), seed + i, t,
                    commander ? 1.51f : 1.19f);
                if (!close) continue;
                // Updraft entrains pale vertical filaments inside the slowly widening vortex.
                float life = Mathf.Repeat(t * 2.15f + variance, 1);
                float wisp = fade * 4 * life * (1 - life);
                Vector3 drift = Vector3.up * (radius * (.15f + .49f * life)) - side * (.25f * distance);
                fx.Streak(point, point + drift, width * .13f, width * .015f, Opacity(ion, .5f * wisp), Opacity(ion, 0));
                fx.Puff(point + drift * .7f, width * .8f, Opacity(ion, .24f * wisp), seed + 51 + i, life);
            }
        }

        void IskurDischarge(FlightMesh fx, Vector3 center, Vector3 pos, float radius, float field, float t,
            float spin, int seed, bool close, bool surface, Color cyan, Color white)
        {
            int count = close ? 7 : 4;
            float fade = 1 - Mathf.SmoothStep(0, 1, (t - .24f) / .24f);
            for (int i = 0; i < count; i++)
            {
                // Each fork keeps its endpoints and topology for the life of the pulse.
                float cycle = t * 43 + Hash01(seed, i);
                float u = cycle - Mathf.Floor(cycle);
                int stamp = seed + 83 * Mathf.FloorToInt(cycle) + 47 * i;
                float power = fade * Mathf.Clamp01(13 * u) * (1 - u * u);
                float angle = spin + 2.4f * i + Hash01(stamp, 1) * 1.2f;
                Vector3 dir = Radial(angle);
                Vector3 side = new Vector3(-dir.z, 0, dir.x);
                Vector3 end = pos + dir * (radius * (.85f + .65f * Hash01(stamp, 2)));
                if (surface && (i & 1) == 0)
                {
                    float floor = fx == guideFrame?.Flight ? 0 : world.Map.Height(Xz(end));
                    end.y = Mathf.Max(0, floor) + .15f;
                    fx.Glow(end, radius * .18f, Opacity(cyan, power), lens: true);
                }
                else end.y += radius * (.54f + .8f * Hash01(stamp, 4));
                Vector3 start = center + dir * (field * radius * .54f);
                Vector3 last = start;
                int steps = close ? 17 : 9;
                for (int j = 1; j <= steps; j++)
                {
                    float v = (float)j / steps;
                    float jitter = radius * 4 * v * (1 - v);
                    Vector3 next = Vector3.Lerp(start, end, v) + jitter *
                        (side * (.21f * (Hash01(stamp + 6, j) - .5f) + .061f * Mathf.Sin(v * 11 + u))
                        + Vector3.up * (.16f * Hash01(stamp + 10, j) - .037f));
                    float width = radius * (.012f - .007f * v);
                    fx.Streak(last, next, 4 * width, 4 * width, Opacity(cyan, .39f * power), Opacity(cyan, .39f * power));
                    fx.Streak(last, next, width, width, Opacity(white, power), Opacity(white, power));
                    if (close && (j == 5 || j == 11))
                    {
                        Vector3 branch = next;
                        Vector3 fork = radius * (.18f * dir + side * (j == 5 ? .19f : -.19f) - Vector3.up * .14f);
                        for (int k = 1; k <= 5; k++)
                        {
                            Vector3 tip = next + fork * (.2f * k)
                                + side * (radius * .078f * (Hash01(stamp + j, k) - .5f));
                            fx.Streak(branch, tip, width * .72f, width * .58f, Opacity(cyan, power), Opacity(cyan, power));
                            branch = tip;
                        }
                    }
                    last = next;
                }
            }
        }
    }
}
