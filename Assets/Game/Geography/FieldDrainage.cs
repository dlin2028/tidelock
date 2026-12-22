using System;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            // A priority flood gives every basin an outlet at its lowest spill point.
            // Resolve flats in flood order, then route rain and silt in reverse order.
            void DrainBasins(float scale)
            {
                int stride = n > 257 ? 2 : 1;
                int m = (n - 1) / stride + 1, count = m * m;
                var outlet = new int[count];
                var order = new int[count];
                var next = new int[count];
                var tail = new int[levels.Length];
                var flow = new int[count];
                var sediment = new float[count];
                var change = new float[count];
                var channel = new float[count];
                Array.Fill(levels, -1);
                Array.Fill(outlet, -1);
                float Height(int i) => shape[(i / m * n + i % m) * stride];
                void Enqueue(int i, int to, int spill)
                {
                    int bin = Mathf.Clamp(1024 + Mathf.RoundToInt(Height(i) * 16), spill, levels.Length - 1);
                    outlet[i] = to;
                    next[i] = -1;
                    if (levels[bin] < 0) levels[bin] = i;
                    else next[tail[bin]] = i;
                    tail[bin] = i;
                }
                int TwinCell(int i) => Symmetry == MapSymmetry.Mirrored
                    ? i / m * m + m - 1 - i % m : count - 1 - i;
                void Visit(int i, int to, int spill)
                {
                    if (outlet[i] >= 0) return;
                    Enqueue(i, to, spill);
                    if (Paired && TwinCell(i) != i) Enqueue(TwinCell(i), TwinCell(to), spill);
                }
                for (int i = 0; i < count; i++)
                    if (i < m || i >= count - m || i % m == 0 || i % m == m - 1)
                        Visit(i, i, 0);

                int visited = 0;
                for (int bin = 0; bin < levels.Length; bin++)
                while (levels[bin] >= 0)
                {
                    int p = levels[bin];
                    levels[bin] = next[p];
                    order[visited++] = p;
                    int x = p % m, y = p / m;
                    for (int z = Mathf.Max(1, y - 1); z <= Mathf.Min(m - 2, y + 1); z++)
                    for (int u = Mathf.Max(1, x - 1); u <= Mathf.Min(m - 2, x + 1); u++)
                    {
                        int i = z * m + u;
                        Visit(i, p, bin);
                    }
                }

                float rain = Climate switch
                {
                    Biome.Tropical => 1.35f, Biome.Desert => .37f, Biome.Lunar => .08f,
                    Biome.Volcanic => .52f, _ => 1
                };
                float threshold = count * (Style == TerrainStyle.Rivers ? .006f :
                    Climate == Biome.Tropical ? .019f : .036f);
                bool rivers = water > 0 && (Style == TerrainStyle.Rivers || !map.OceanMap &&
                    water >= 6 && Climate is Biome.Tropical or Biome.Temperate or Biome.Frozen);
                float width = Mathf.Min(1, water / 16f) * (Style == TerrainStyle.Rivers ? .009f : .004f);
                for (int k = count - 1; k >= 0; k--)
                {
                    int i = order[k], j = outlet[i];
                    float runoff = ++flow[i] / (float)count;
                    float slope = Mathf.Max(0, Height(i) - Height(j)) / (stride * step);
                    float load = sediment[i];
                    float capacity = Mathf.Min(8 * scale, Mathf.Sqrt(runoff) * 125 * scale)
                        * rain * Smooth(0, .48f, slope);
                    float exchange = Mathf.Clamp((capacity - load) * .65f, -1.6f * scale, 3.5f * scale);
                    change[i] = -exchange;
                    if (i != j)
                    {
                        flow[j] += flow[i];
                        sediment[j] += load + exchange;
                    }
                    if (!rivers || flow[i] < threshold * .36f) continue;

                    // Widen downstream. Average successive bends so a winding channel
                    // follows the catchment without reproducing grid diagonals.
                    int end = outlet[j];
                    float cx = (i % m + 2 * (j % m) + end % m) * .25f;
                    float cy = (i / m + 2 * (j / m) + end / m) * .25f;
                    float strength = Smooth(.36f, 1.35f, flow[i] / threshold);
                    float r = .78f + m * width * Mathf.Min(1.6f, Mathf.Sqrt(runoff * 15)) * (.46f + .54f * strength);
                    int reach = Mathf.CeilToInt(r * 2.3f);
                    for (int y = Mathf.Max(0, (int)cy - reach); y <= Mathf.Min(m - 1, (int)cy + reach); y++)
                    for (int x = Mathf.Max(0, (int)cx - reach); x <= Mathf.Min(m - 1, (int)cx + reach); x++)
                    {
                        float distance = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        int q = y * m + x;
                        channel[q] = Mathf.Max(channel[q], (.55f + .45f * strength) * (1 - Smooth(r * .3f, r * 2.2f, distance)));
                    }
                }

                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    int other = Paired ? TwinIndex(x, y) : i;
                    if (i > other) continue;
                    float Read(float[] values, int at)
                    {
                        int u = at % n, v = at / n;
                        int q = v / stride * m + u / stride;
                        float row = u % stride == 0 ? values[q] : (values[q] + values[q + 1]) * .5f;
                        if (v % stride == 0) return row;
                        return (row + (u % stride == 0 ? values[q + m] :
                            (values[q + m] + values[q + m + 1]) * .5f)) * .5f;
                    }
                    float cut = Mathf.Max(Read(channel, i), Read(channel, other));
                    float deposit = .5f * (Read(change, i) + Read(change, other));
                    float h = shape[i] + deposit;
                    // Lower the floodplain as well as the bed, leaving the upstream
                    // catchment intact. Preserve a continuous thalweg at sea level.
                    shape[i] = shape[other] = h - cut * (5 * scale + Mathf.Max(0, h) * .68f);
                    relief[i] = relief[other] = Smooth(.69f, .94f, cut);
                }
            }
        }
    }
}
