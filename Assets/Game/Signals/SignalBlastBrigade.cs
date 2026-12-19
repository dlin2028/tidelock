using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color BrigadeHeat = new Color(1, .094f, .018f);

        void DrawBrigadeBlast(CameraFrame frame, Vector3 pos, float radius, float age, float t, float front,
            int seed, bool water, bool surface, bool close, bool commander, in ProjectileLook warhead)
        {
            var fx = frame.Flight;
            float heading = Hash01(seed, 13) * 2 * Mathf.PI;
            if (surface && t < .58f)
                DisplacedSurface(fx, pos, radius * 1.57f, t / .58f, seed + 37, close ? 52 : 18);

            // Keep the fuel pockets inside the expanding fireball until they have
            // enough volume to roll outward as part of the surrounding cloud.
            int vents = commander ? 6 : 8;
            var tint = water ? Color.Lerp(BrigadeHeat, Spindrift, .24f) : BrigadeHeat;
            float active = 1 - Mathf.SmoothStep(0, 1, (t - .48f) / .52f);
            float spread = Mathf.Clamp01(t * 5);
            frame.Lights.Cloud(pos + SmokeWind * age + Vector3.up * (radius * .71f * Mathf.Sqrt(t)),
                radius * (1.08f + .26f * t), .95f * active * spread);
            for (int i = 0; i < vents; i++)
            {
                float start = BrigadeVentTime(seed, i, vents);
                float u = (t - start) / (1 - start);
                if (u <= 0) continue;
                float grow = Mathf.Sqrt(Mathf.Clamp01(u * 7));
                float emerge = Mathf.SmoothStep(0, 1, u / .045f);
                float lift = Mathf.Sqrt(u);
                Vector3 side = Radial(heading + i * 2.4f);
                float extent = i == 0 ? 0 : .34f + .51f * Hash01(seed + 9, i);
                float drift = 1 - Mathf.Pow(1 - Mathf.Clamp01(u / .26f), 3);
                Vector3 vent = pos + side * (extent * radius * Mathf.Lerp(.22f, 1, drift));
                float height = i == 0 ? 1.20f : .51f + .5f * Hash01(seed + 41, i);
                float size = radius * (.32f + .21f * Hash01(seed + 53, i)) * (.7f * grow + .67f * lift);
                int lobes = close ? 3 : 1;
                for (int j = 0; j < lobes; j++)
                {
                    float roll = heading + i + j * 2.4f + 7 * u;
                    Vector3 billow = vent + SmokeWind * (age * lift)
                        + side * (size * (.41f * Mathf.Sin(roll) + .34f * lift))
                        + Vector3.up * (radius * height * lift * (1.13f - .25f * j) + size * .24f * Mathf.Cos(roll));
                    fx.Volume(FlightMesh.Shell.Smoke, billow, size, Opacity(tint, active * emerge),
                        seed + i * 13 + j, u * (1.05f + .12f * j), aspect: 1.31f);
                }
                if (i > 0 && u < .2f)
                {
                    float burn = emerge * (1 - Mathf.SmoothStep(0, 1, u / .2f));
                    frame.Lights.Add(vent + Vector3.up * (size * .65f), BrigadeHeat, radius * .94f, burn * 4);
                }
            }

            // Composite debris against the smoke, behind the opaque fireball.
            if (t < .4f)
                BrigadeEjecta(fx, pos, radius, t, seed, heading, vents, surface, close);

            if (front < 1)
            {
                float growth = BrigadeExpansion(front);
                float size = radius * (.12f + .54f * growth);
                float burn = 1 - Mathf.SmoothStep(0, 1, (front - .24f) / .76f);
                Vector3 center = pos + Vector3.up * (radius * (.095f + .46f * growth));
                fx.Volume(FlightMesh.Shell.Core, center, size * .76f, Opacity(BrigadeHeat, burn), seed, front);
                fx.Volume(FlightMesh.Shell.Fire, center, size, Opacity(BrigadeHeat, burn), seed + 23, front);
                if (surface)
                    fx.Volume(FlightMesh.Shell.Pressure, pos, radius * (.09f + 1.48f * growth),
                        Opacity(Ember, .67f * burn), seed, front);
                float flash = 1 - Mathf.SmoothStep(0, 1, age / .73f);
                frame.Lights.Add(center, Color.Lerp(BrigadeHeat, Ivory, flash), radius * (3 + 1.5f * flash),
                    14 * flash + 6 * burn);
                fx.BlastBloom(center, radius * 3.52f, BrigadeHeat, age, front);
            }
        }

        static float BrigadeVentTime(int seed, int i, int count) =>
            i == 0 ? 0 : .014f + .167f * (i - 1 + Hash01(seed, i)) / (count - 1);

        static float BrigadeExpansion(float front) => 1 - Mathf.Pow(1 - Mathf.Clamp01(front), 5);

        void BrigadeEjecta(FlightMesh fx, Vector3 origin, float radius, float t, int seed, float heading,
            int vents, bool surface, bool close)
        {
            for (int i = 1; i < vents; i++)
            {
                // The initial pressure pulse strips several parts of the shell at once.
                int stamp = seed + i * 71;
                float angle = heading + i * 2.4f;
                float flight = .18f + .12f * Hash01(stamp, 2);
                float reach = 1.1f + .42f * Hash01(stamp, 5);
                int pieces = close ? 19 + (int)(7 * Hash01(stamp, 8)) : 5;
                for (int j = 0; j < pieces; j++)
                {
                    bool heavy = j == 0;
                    float life = flight * (heavy ? 1 : .5f + .54f * Hash01(stamp + 17, j));
                    float u = t / life;
                    if (u >= (heavy ? 1.32f : 1)) continue;
                    float scatter = heavy ? 0 : (Hash01(stamp + 9, j) - .5f) * .91f;
                    Vector3 root = origin + (Radial(angle + .6f * scatter) + Vector3.up) * (.1f * radius);
                    Vector3 travel = Radial(angle + scatter) * (radius * reach *
                        (heavy ? 1 : .71f + .53f * Hash01(stamp + 21, j)));
                    float ground = fx == guideFrame?.Flight ? 0 : world.Map.Height(Xz(root + travel));
                    float floor = surface ? Mathf.Max(0, ground) : origin.y;
                    float lift = radius * 39 * life * life;
                    // Drag shortens each successive stretch of the trail without shifting the landing point.
                    float drag = heavy ? 2.1f : 3.6f;
                    Vector3 Path(float v) => root + travel * (v * (1 + drag) / (1 + drag * v))
                        + Vector3.up * (v * (floor - root.y + lift * (1 - v)));

                    if (heavy)
                    {
                        // Leave smoke at past positions. It hangs in the air as the fragment falls.
                        int samples = close ? 36 : 14;
                        for (int k = 1; k < samples; k++)
                        {
                            float v = k / (float)samples;
                            float lag = (u - v) / .32f;
                            if (lag <= 0 || lag >= 1) continue;
                            float ash = Mathf.SmoothStep(0, 1, lag);
                            float width = radius * (.021f + .079f * lag) * (.8f + .48f * Hash01(stamp, k));
                            Vector3 drift = (SmokeWind * .035f + Vector3.up * .083f) * (lag * radius);
                            float opacity = Mathf.Min(1, lag * 9) * (1 - ash) * (1 - v * .64f)
                                * Mathf.SmoothStep(0, 1, (v - .12f) / .2f);
                            fx.Puff(Path(v) + drift, width, Opacity(Color.Lerp(BrigadeHeat, Char, lag * 3),
                                opacity * .8f), stamp + k, lag);
                        }
                    }
                    if (u >= 1) continue;
                    float heat = 1 - Mathf.SmoothStep(0, 1, heavy ? (u - .69f) / .31f : (u - .2f) / .5f);
                    if (heat <= 0) continue;
                    float w = radius * (heavy ? .019f : .0035f + .005f * Hash01(stamp + 8, j));
                    Vector3 tip = Path(u);
                    Vector3 tail = Path(Mathf.Max(0, u - (heavy ? .08f : .042f)));
                    Color metal = Color.Lerp(Ivory, Ember, u);
                    fx.Streak(tail, tip, 0, w, Opacity(BrigadeHeat, 0), Opacity(metal, heat));
                    fx.Glow(tip, w * 6, Opacity(metal, heat));
                    if (heavy)
                        fx.Streak(tail, tip, 0, w * 3.4f, Opacity(BrigadeHeat, 0), Opacity(BrigadeHeat, .55f * heat));
                }
            }
        }
    }
}
