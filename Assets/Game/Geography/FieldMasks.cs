using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            // The brush has a level core and a smooth apron. All distances are in simulation units.
            void Stroke(float[] mask, Vector2 a, Vector2 b, float radius, float apron)
            {
                float reach = radius + apron;
                int left = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / step));
                int right = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach) / step));
                int bottom = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / step));
                int top = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach) / step));
                Vector2 line = b - a;
                float inverse = 1 / Mathf.Max(.001f, line.sqrMagnitude);
                for (int y = bottom; y <= top; y++)
                    for (int x = left; x <= right; x++)
                    {
                        Vector2 delta = new Vector2(x * step, y * step) - a;
                        delta -= line * Mathf.Clamp01(Vector2.Dot(delta, line) * inverse);
                        float d = delta.sqrMagnitude;
                        if (d >= reach * reach) continue;
                        int i = y * n + x;
                        mask[i] = Mathf.Max(mask[i], 1 - Smooth(radius, reach, Mathf.Sqrt(d)));
                        if (Paired) mask[TwinIndex(x, y)] = mask[i];
                    }
            }

            void Trail(float[] mask, Vector2 from, Vector2 to, float radius, int salt, float bend)
            {
                Vector2 normal = new Vector2(to.y - from.y, from.x - to.x) * bend;
                Vector2 previous = from;
                for (int j = 1; j <= 24; j++)
                {
                    float t = j / 24f;
                    float drift = Noise(t * 3, .36f, salt) + .28f * Noise(t * 8, .1f, 300 + salt);
                    Vector2 p = Vector2.Lerp(from, to, t) + normal * (drift * 4 * t * (1 - t));
                    float width = radius * (1.12f + .24f * Noise(t * 5, .3f, 500 + salt));
                    Stroke(mask, previous, p, width, Mathf.Max(5 * step, radius * 1.15f));
                    previous = p;
                }
            }

            void PlanConnections()
            {
                float apron = Mathf.Max(step * 4, Mathf.Min(18, pad * .48f));
                float channel = Mathf.Max(8, size * .016f, step * 4);
                Vector2 pivot = center + new Vector2(Draw(0, 50) - .5f, Draw(1, 50) - .5f) * (size * .22f);
                if (Paired && !map.OceanMap) Stroke(land, pivot, Twin(pivot), lane, apron);
                for (int i = 0; i < homes.Count; i++)
                {
                    Vector2 p = homes[i];
                    Vector2 inward = (center - p).normalized;
                    Vector2 side = new Vector2(-inward.y, inward.x);
                    Vector2 axis = (inward + side * (Draw(i, 51) - .5f) * 1.6f).normalized;
                    Vector2 first = Grid(p + axis * expansionRange);
                    nearby.Add(first);
                    Stroke(land, p, p, Mathf.Max(11.7f, pad + step * 1.5f), apron);
                    if (expansionRange > 0)
                    {
                        Stroke(land, p, first, Mathf.Max(6, step * 3), apron);
                        Stroke(land, first, first, 12 + step * 1.5f, apron);
                    }

                    if (map.OceanMap)
                    {
                        Vector2 outer = p + inward * (pad + apron + channel * 1.5f);
                        Trail(sea, outer, center, channel, 60 + i, .16f);
                        // Separate the home shelf from the outer islands with a navigable sound.
                        float radius = Mathf.Max(pad + apron, expansionRange + 14) + channel;
                        if (radius < size * .215f)
                        {
                            Vector2 previous = p + Vector2.right * radius;
                            for (int j = 1; j <= 16; j++)
                            {
                                Vector2 next = p + Direction(j / 16f) *
                                    (radius * (1 + .26f * Draw(16 * i + j, 77)));
                                Stroke(sea, previous, next, channel, channel * .6f);
                                previous = next;
                            }
                        }
                    }
                    else
                    {
                        Vector2 flank = Grid(Vector2.Lerp(p, pivot, .55f) +
                            side * ((Draw(i, 52) - .5f) * size * .27f));
                        fronts.Add(flank);
                        if (size >= 300) Stroke(land, flank, flank, 11 + step, apron);
                        Trail(land, p, flank, lane, 80 + i, .26f);
                        Trail(land, flank, pivot, lane, 100 + i, .32f);
                        if (settings.Chokes != Chokepoints.Restricted)
                        {
                            Vector2 other = Vector2.Lerp(p, center, .55f) - side * (size * (.09f + .1f * Draw(i, 53)));
                            Trail(land, p, other, lane * .84f, 120 + i, .25f);
                            Trail(land, other, center, lane * .84f, 140 + i, .26f);
                        }
                    }
                }
                if (map.OceanMap)
                {
                    Stroke(sea, center, center, channel * 1.35f, channel);
                    if (size >= 300) PlanOffshoreIsland(channel);
                    if (attempt == 3)
                    {
                        // A common channel leaves room for shipyards even with sixteen occupied slots.
                        if (size <= 200) channel = size * .095f;
                        Stroke(sea, new Vector2(size * .5f, 0), new Vector2(size * .5f, size), channel, channel);
                    }
                }
                else
                {
                    Stroke(land, pivot, center, lane, apron);
                    if (size >= 300) Stroke(land, center, center, 22 + step, apron);
                }

                if (geological) return;
                if (Style == TerrainStyle.Mountains || settings.Chokes == Chokepoints.Restricted)
                {
                    // A divide across the line of advance. The land mask cuts traversable passes through it.
                    Vector2 normal = (center - homes[0]).normalized;
                    Vector2 across = new Vector2(-normal.y, normal.x) * (.75f * size);
                    Trail(relief, center - across, center + across, size * .013f, 160, .24f);
                    Warp(relief);
                }
                if (Style == TerrainStyle.Rivers)
                {
                    Vector2 source = new Vector2(.21f + .58f * Draw(0, 161), 0) * size;
                    Vector2 fork = new Vector2(.31f + .38f * Draw(0, 162), .23f + .18f * Draw(1, 162)) * size;
                    Vector2 mouth = Symmetry == MapSymmetry.Rotational ? center :
                        new Vector2(.21f + .58f * Draw(1, 161), 1) * size;
                    Trail(shape, source, fork, size * .013f, 163, .48f);
                    Trail(shape, fork, mouth, size * .021f, 164, .43f);
                    Trail(shape, fork, new Vector2(0, size * Draw(0, 165)), size * .008f, 166, .45f);
                    Warp(shape);
                }
                if (Style == TerrainStyle.Islands || Style == TerrainStyle.Continents)
                {
                    int patches = Style == TerrainStyle.Islands ? 13 + Pick(0, 167, 12) : 4 + Pick(0, 167, 5);
                    if (Paired) patches = (patches + 1) / 2;
                    for (int i = 0; i < patches; i++)
                    {
                        Vector2 p = new Vector2(Draw(i, 168), Draw(i, 169)) * size;
                        Vector2 q = p + new Vector2(Draw(i, 170) - .5f, Draw(i, 171) - .5f) * (size * .21f);
                        float r = size * (.035f + .065f * Draw(i, 172)) * (Style == TerrainStyle.Islands ? 1 : 2.6f);
                        Stroke(shape, p, q, 0, r * 1.7f);
                    }
                    foreach (var p in homes)
                        Stroke(shape, p, p, 0, Mathf.Max(pad * 1.9f, size * (Style == TerrainStyle.Islands ? .16f : .35f)));
                }
            }

            // Warp natural features independently of the guaranteed routes, bases and building sites.
            void Warp(float[] mask)
            {
                // Reuse the not-yet-populated heightfield for bilinear sampling of the source.
                System.Array.Copy(mask, map.heights, mask.Length);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < (Paired ? n / 2 + 1 : n); x++)
                    {
                        int i = y * n + x;
                        int other = Paired ? TwinIndex(x, y) : i;
                        if (other < i && x == n / 2) continue;
                        float u = x / (n - 1f), v = y / (n - 1f);
                        float scale = Paired ? 1 - Smooth(.44f, .5f, u) : 1;
                        float Drift(int salt) => geological
                            ? .063f * Noise(u * 8, v * 8, salt) + .019f * Noise(u * 19, v * 19, salt + 10)
                                + .005f * Noise(u * 47, v * 47, salt + 20)
                            : .048f * Noise(u * 13, v * 13, salt)
                            + .013f * Noise(u * 39, v * 39, salt + 1);
                        var p = new Vector2(u + Drift(901) * scale, v + Drift(903) * scale);
                        mask[i] = mask[other] = map.Height(p * size);
                    }
            }

            void PlanOffshoreIsland(float channel)
            {
                // Reserve a resource island away from bases, the shipping lanes and their junction.
                float radius = Mathf.Max(14 + step, size * .027f);
                for (int i = 0; i < 64; i++)
                {
                    Vector2 p = Grid(center + Direction(Draw(i, 174)) * (size * (.15f + .18f * Draw(i, 175))));
                    if (!map.Fits(p, radius + channel) || NearBase(p, expansionRange + pad + radius + channel) ||
                        Paired && Vector2.Distance(p, Twin(p)) < (radius + channel) * 2) continue;
                    int x = Mathf.RoundToInt(p.x / step), y = Mathf.RoundToInt(p.y / step);
                    if (sea[y * n + x] > 0) continue;
                    offshore = p;
                    Stroke(sea, p, p, radius + channel * 2, channel);
                    Stroke(land, p, p, Mathf.Min(radius, 13 + step), channel);
                    for (int j = 0; j < 5; j++)
                    {
                        Vector2 q = p + Direction(Draw(j, 176)) * radius;
                        Stroke(land, p, q, radius * .35f, channel * .72f);
                    }
                    return;
                }
            }

            void MakeHeightfield()
            {
                System.Array.Clear(levels, 0, levels.Length);
                float density = settings.Mountains switch
                {
                    MountainDensity.Low => .35f,
                    MountainDensity.High => 1.45f,
                    MountainDensity.Extreme => 2f,
                    _ => 1f
                };
                float frequency = Style switch
                {
                    TerrainStyle.Continents => 2.8f,
                    TerrainStyle.Islands => 7.5f,
                    TerrainStyle.Rivers => 3.5f,
                    _ => 4.6f
                };
                float peak = Mathf.Min(1, size / 480f) * (Style == TerrainStyle.Mountains ? 55 : 32);
                float broad = Style == TerrainStyle.Plateaus ? 1f : Style == TerrainStyle.Mixed ? .77f : .34f;
                float ridgeWidth = (Style == TerrainStyle.Mountains ? .14f : .078f) * density;
                float phase = Draw(0, 181) * 7;
                (float Score, float Height, float Erosion) Sample(float u, float v)
                {
                    float a = Noise(u * 4, v * 4, 10), b = Noise(u * 4, v * 4, 20);
                    float wx = u + a * .145f, wy = v + b * .145f;
                    float detail = Noise(u * 33, v * 33, 30) * .32f + Noise(u * 71, v * 71, 40) * .12f;
                    float coarse = Noise(wx * frequency + phase, wy * frequency, 50);
                    float medium = Noise(wx * 13, wy * 13, 60);
                    float score = coarse * .66f + medium * .28f + detail * .34f;
                    float ridge = Mathf.Abs(Noise(wx * 6, wy * 6, 70) + .13f * detail);
                    float width = 1 - Smooth(.006f, ridgeWidth + .006f, ridge);
                    float breaks = Smooth(-.2f, .19f, medium + a * .4f + .12f * (density - 1));
                    // Broad terraces have a sharp lip interrupted by wide, gently graded ramps.
                    float level = b + medium * .3f + .12f * detail;
                    float lip = Style == TerrainStyle.Plateaus ? .015f : .13f;
                    float ramp = .018f + .18f * Smooth(.10f, .28f, a);
                    float plateau = Smooth(lip - ramp, lip + ramp, level);
                    float h = 3.3f + a * 3 + medium * 1.3f + detail;
                    h += peak * (width * width * breaks * density * .87f + broad * plateau * .68f);
                    return (score, h, detail * 3 + medium * .6f);
                }

                for (int y = 0; y < n; y++)
                    for (int x = 0; x < (Paired ? n / 2 + 1 : n); x++)
                    {
                        int i = y * n + x;
                        int other = Paired ? TwinIndex(x, y) : i;
                        if (other < i && x == n / 2) continue;
                        float u = x / (n - 1f), v = y / (n - 1f);
                        var (score, h, erosion) = Sample(u, v);
                        // Cross-fade both sides of the rotation axis to avoid a cliff at the join.
                        if (Symmetry == MapSymmetry.Rotational && u > .42f)
                        {
                            var twin = Sample(1 - u, 1 - v);
                            float blend = Smooth(.42f, .5f, u) * .5f;
                            score = Mathf.Lerp(score, twin.Score, blend);
                            h = Mathf.Lerp(h, twin.Height, blend);
                            erosion = Mathf.Lerp(erosion, twin.Erosion, blend);
                        }
                        // Vary the edge of each shelf without encroaching on the protected core.
                        land[i] = land[other] = Mathf.Clamp01(land[i] + erosion * land[i] * (1 - land[i]) * 1.8f);
                        if (Style == TerrainStyle.Rivers) score = score * .68f - shape[i] * .46f;
                        else score += shape[i] * .46f;
                        h += relief[i] * peak * (.65f + erosion * .54f);
                        relief[i] = relief[other] = h;
                        shape[i] = shape[other] = score;

                        // Count the reserved pads and channels in the quantile without changing their raw elevations.
                        int bin = land[i] >= .55f ? levels.Length - 1 : sea[i] >= .55f && land[i] < .15f ? 0 :
                            Mathf.Clamp((int)((score + 2) * 1024), 1, levels.Length - 2);
                        levels[bin] += i == other ? 1 : 2;
                    }

                int target = Mathf.RoundToInt(water * .01f * shape.Length);
                int threshold = 0;
                for (int i = 0; i < levels.Length && target > 0; i++)
                {
                    target -= levels[i];
                    threshold = i;
                }
                threshold = Mathf.Clamp(threshold, 1024, 3072);
                for (int i = 0; i < shape.Length; i++)
                {
                    float d = shape[i] - ((threshold + .5f) / 1024 - 2);
                    float h = water == 0 ? relief[i] : d < 0
                        ? -Mathf.Lerp(.08f, 18, Smooth(0, .16f, -d))
                        : Mathf.Lerp(.12f, relief[i], Smooth(0, .10f, d));
                    h = Mathf.Lerp(h, Mathf.Min(h, -14), sea[i]);
                    float fade = 1 - land[i];
                    h = Mathf.Lerp(2.4f, h, fade * fade * fade);
                    map.heights[i] = Mathf.Round(h * 128) / 128;
                }
            }
        }
    }
}
