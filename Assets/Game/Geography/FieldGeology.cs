using System;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            // Work in elevation units until the coastline has been selected. No bases,
            // roads or player positions participate in uplift or drainage.
            void FormLandscape()
            {
                Vector2 axis = Direction(Draw(0, 611));
                Vector2 strike = new Vector2(-axis.y, axis.x);
                float span = Style == TerrainStyle.Islands ? 6.4f :
                    Style == TerrainStyle.Continents ? 2.65f : 3.65f;
                float intensity = settings.Mountains switch
                {
                    MountainDensity.Low => .46f,
                    MountainDensity.High => 1.36f,
                    MountainDensity.Extreme => 1.82f,
                    _ => 1
                };
                float peak = intensity * (Style == TerrainStyle.Mountains ? 65 :
                    Style == TerrainStyle.Rivers ? 24 : 36);
                float offset = .08f + Draw(1, 611) * .25f;
                float scale = Mathf.Min(1, size / 550);
                float Elevation(float u, float v)
                {
                    // A whole range shares a strike, with smaller spurs breaking off it.
                    float a = Noise(u * 3, v * 3, 621);
                    float b = Noise(u * 3, v * 3, 631);
                    float crag = Noise(u * 23, v * 23, 641);
                    float grit = Noise(u * 58, v * 58, 711);
                    Vector2 p = new Vector2(u - .5f + .19f * a, v - .5f + .19f * b);
                    float along = Vector2.Dot(p, strike), across = Vector2.Dot(p, axis);
                    float shelf = Noise(p.x * span, p.y * span, 812);
                    float hills = Noise(p.x * 10, p.y * 10, 834);
                    float spur = Noise(along * 17, across * 7, 856);
                    float range = Mathf.Abs(across + .082f * hills + .028f * crag);
                    float fault = Mathf.Abs(range - offset);
                    float width = Style == TerrainStyle.Mountains ? .24f : .15f;
                    float foot = 1 - Smooth(0, width, fault);
                    float crest = 1 - Smooth(0, width * .32f, fault);
                    float exposure = Smooth(-.39f, .36f, shelf + spur * .78f + hills * .6f);
                    float ridge = foot * (.32f + .27f * spur) + .63f * crest;
                    float elevation = 31 * shelf + 9 * hills + 2.5f * crag + .85f * grit;
                    if (Style == TerrainStyle.Rivers)
                        elevation += range * 32 - 11;
                    if (Style == TerrainStyle.Islands)
                        elevation += 10 * hills - 12 * Mathf.Abs(along);
                    if (Climate == Biome.Frozen)
                    {
                        // Broad glacial troughs with steep sides parallel to the range.
                        ridge *= Smooth(.025f, .095f, range);
                        elevation += 10 * Smooth(.025f, .115f, range);
                    }
                    if (Style == TerrainStyle.Plateaus || Climate == Biome.Desert)
                    {
                        float bed = shelf + .45f * hills + .09f * crag;
                        float ramp = .026f + .12f * Smooth(-.12f, .27f, a);
                        float mesa = Smooth(.08f - ramp, .08f + ramp, bed);
                        elevation += (Style == TerrainStyle.Plateaus ? 22 : 12) * mesa;
                        ridge *= .62f;
                    }
                    if (Climate == Biome.Tropical)
                        elevation += 5 * Smooth(-.15f, .28f, hills) + 3 * crag;
                    return (elevation + peak * ridge * (.1f + exposure + .18f * crag)) * scale;
                }

                for (int y = 0; y < n; y++)
                for (int x = 0; x <= (Paired ? n / 2 : n - 1); x++)
                {
                    int i = y * n + x, j = Paired ? TwinIndex(x, y) : i;
                    if (x == n / 2 && j < i) continue;
                    float u = x / (n - 1f), v = y / (n - 1f);
                    float h = Elevation(u, v);
                    if (Symmetry == MapSymmetry.Rotational && u > .37f)
                        h = Mathf.Lerp(h, Elevation(1 - u, 1 - v), .5f * Smooth(.37f, .5f, u));
                    shape[i] = shape[j] = h;
                }
                if (Climate == Biome.Volcanic || Climate == Biome.Lunar)
                    Craters(scale, Climate == Biome.Volcanic);
                WeatherRock();
                DrainBasins(scale);
                // Displace floodplains and their channels together to preserve the
                // drainage network while rounding grid-aligned bends in filled basins.
                Warp(shape);
                Warp(relief);
                SetSeaLevel(scale);
                Array.Clear(relief, 0, relief.Length);
                Array.Clear(shape, 0, shape.Length);
            }

            void Craters(float scale, bool volcanic)
            {
                int count = (volcanic ? 6 : 27) / (Paired ? 2 : 1);
                for (int k = 0; k < count; k++)
                {
                    Vector2 p = Scatter(k, 880) * (1 / step);
                    float r = n * (volcanic ? .105f + Draw(k, 882) * .12f : .027f + Draw(k, 882) * .08f);
                    int reach = Mathf.CeilToInt(r * 1.4f);
                    for (int y = Mathf.Max(0, (int)p.y - reach); y <= Mathf.Min(n - 1, (int)p.y + reach); y++)
                    for (int x = Mathf.Max(0, (int)p.x - reach); x <= Mathf.Min(n - 1, (int)p.x + reach); x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), p) / r;
                        if (d > 1.3f) continue;
                        d *= 1 + .16f * Noise(x * 6 / r, y * 6 / r, 893);
                        float bowl = volcanic ? 1 - Smooth(0, .23f, d) : 1 - Smooth(.44f, .89f, d);
                        float rim = volcanic ? 1 - Smooth(0, 1, d) :
                            1 - Smooth(0, .36f, Mathf.Abs(d - .88f));
                        float h = (volcanic ? 48 * rim * rim - 36 * bowl : 8 * rim - 14 * bowl) * scale;
                        int i = y * n + x;
                        shape[i] += h;
                        if (Paired && TwinIndex(x, y) != i) shape[TwinIndex(x, y)] += h;
                    }
                }
            }

            // Move loose rock downhill, conserving the material at the toe of the slope.
            void WeatherRock()
            {
                float limit = step * (Climate == Biome.Desert ? .94f : .54f);
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < shape.Length; i++)
                    {
                        float Move(int j)
                        {
                            float excess = shape[i] - shape[j] - limit;
                            if (excess <= 0) return 0;
                            float amount = excess * .17f;
                            relief[j] += amount;
                            return amount;
                        }
                        int x = i % n;
                        float loss = 0;
                        if (x > 0) loss += Move(i - 1);
                        if (x < n - 1) loss += Move(i + 1);
                        if (i >= n) loss += Move(i - n);
                        if (i < shape.Length - n) loss += Move(i + n);
                        relief[i] -= loss;
                    }
                    for (int i = 0; i < shape.Length; i++)
                    {
                        shape[i] = Mathf.Round((shape[i] + relief[i]) * 128) / 128;
                        relief[i] = 0;
                    }
                }
            }

            void SetSeaLevel(float scale)
            {
                float strength = Mathf.Min(1, water * .125f);
                float Bed(int i)
                {
                    float cut = relief[i] * strength;
                    return shape[i] - cut * (6 + Mathf.Max(0, shape[i]) + 18 * cut);
                }

                Array.Clear(levels, 0, levels.Length);
                for (int i = 0; i < shape.Length; i++)
                {
                    // Account for submerged channels in the water budget. On dry
                    // charts only the deepest reaches of the river will be wet.
                    int bin = Mathf.Clamp(Mathf.RoundToInt(Bed(i) * 16) + 1024, 0, levels.Length - 1);
                    levels[bin]++;
                }
                int target = Mathf.Max(1, Mathf.RoundToInt(water * .01f * shape.Length));
                int threshold = 0;
                while (threshold < levels.Length - 1 && target > levels[threshold])
                    target -= levels[threshold++];
                float seaLevel = (threshold - 1024) / 16f;
                for (int i = 0; i < shape.Length; i++)
                {
                    float d = Bed(i) - seaLevel;
                    // An inland stream can't raise an already deeper sea floor.
                    if (d < 0 && relief[i] > 0)
                    {
                        float stream = d * 2.55f * scale / (5 - d);
                        d = Mathf.Min(shape[i] - seaLevel, stream);
                    }
                    // A gently graded continental shelf and wider plains at low elevation.
                    float h = d < 0 ? 19 * d / (7 * scale - d) :
                        d * (.46f + .54f * Smooth(6 * scale, 31 * scale, d));
                    if (water == 0) h += 1;
                    map.heights[i] = Mathf.Round(h * 128) / 128;
                }
            }
        }
    }
}
