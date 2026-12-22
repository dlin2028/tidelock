using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            // Search a coarse copy of the ungraded terrain. A dry saddle is cheap,
            // deep water or cutting across steep contours is expensive. The regular
            // navigation grid still decides whether the finished pass is traversable.
            sealed class PassPlanner
            {
                readonly Generator g;
                readonly int width;
                readonly float spacing;
                readonly int[] cost, parent, effort;
                readonly float[] heights;
                readonly SortedSet<(int Estimate, int Cell)> open = new();

                public PassPlanner(Generator generator)
                {
                    g = generator;
                    width = Mathf.Clamp(Mathf.RoundToInt(g.size / 7), 25, 151);
                    spacing = g.size / width;
                    int count = width * width;
                    parent = new int[count];
                    cost = new int[count];
                    effort = new int[count];
                    heights = new float[count];
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 p = Point(i);
                        float h = heights[i] = g.map.Height(p);
                        int penalty = g.map.OceanMap
                            ? Mathf.RoundToInt(Mathf.Clamp(h + 4, 0, 18) * 7)
                            : Mathf.RoundToInt(Mathf.Clamp(-h * 6 + 4, 0, 85) + Mathf.Max(0, h - 12) * .34f);
                        effort[i] = 10 + penalty;
                    }
                }

                int Cell(Vector2 p) => Mathf.Clamp((int)(p.y / spacing), 0, width - 1) * width +
                    Mathf.Clamp((int)(p.x / spacing), 0, width - 1);
                Vector2 Point(int i) => new Vector2(i % width + .5f, i / width + .5f) * spacing;

                public void Connect(Vector2 a, Vector2 b, float radius, bool flank = false)
                {
                    int start = Cell(a), goal = Cell(b);
                    Array.Fill(cost, int.MaxValue);
                    open.Clear();
                    cost[start] = 0;
                    open.Add((0, start));
                    while (open.Count != 0)
                    {
                        var entry = open.Min;
                        open.Remove(entry);
                        int i = entry.Cell;
                        if (i == goal) break;
                        int x = i % width, y = i / width;
                        for (int z = Mathf.Max(0, y - 1); z <= Mathf.Min(width - 1, y + 1); z++)
                        for (int u = Mathf.Max(0, x - 1); u <= Mathf.Min(width - 1, x + 1); u++)
                        {
                            int j = z * width + u;
                            if (cost[i] >= cost[j]) continue;
                            float grade = Mathf.Abs(heights[i] - heights[j]) / spacing;
                            int price = effort[j] + Mathf.RoundToInt(Mathf.Max(0, grade - .22f) * 30);
                            if (flank)
                            {
                                Vector2 p = Point(j);
                                int q = Mathf.RoundToInt(p.y / g.step) * g.n + Mathf.RoundToInt(p.x / g.step);
                                if (g.land[q] > .15f) price += 29;
                            }
                            int travel = cost[i] + (x == u || y == z ? price : price * 14 / 10);
                            if (travel >= cost[j]) continue;
                            int dx = Mathf.Abs(goal % width - u), dy = Mathf.Abs(goal / width - z);
                            int estimate = 10 * Mathf.Max(dx, dy) + 4 * Mathf.Min(dx, dy);
                            if (cost[j] != int.MaxValue) open.Remove((cost[j] + estimate, j));
                            parent[j] = i;
                            cost[j] = travel;
                            open.Add((travel + estimate, j));
                        }
                    }

                    float[] mask = g.map.OceanMap ? g.sea : g.land;
                    Vector2 last = b;
                    for (int i = goal; i != start; i = parent[i])
                    {
                        Vector2 p = (Point(i) + Point(parent[i])) * .5f;
                        float variation = 1 + .34f * g.Noise(p.x / radius * .25f, p.y / radius * .25f, 938);
                        g.Stroke(mask, last, p, radius * variation, radius * 1.38f);
                        last = p;
                    }
                    g.Stroke(mask, last, a, radius, radius * 1.38f);
                }
            }
        }
    }
}
