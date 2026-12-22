using System;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            float GroundCost(Vector2 p, float radius)
            {
                float lo = map.Height(p), hi = lo;
                foreach (Vector2 d in Rim)
                {
                    float h = map.Height(p + radius * d);
                    lo = Mathf.Min(lo, h);
                    hi = Mathf.Max(hi, h);
                }
                return hi - lo + Mathf.Max(0, 1 - lo) * 4 + Mathf.Max(0, hi - 16) * .25f;
            }

            Vector2 FindStart(Vector2 anchor)
            {
                Vector2 best = anchor;
                float score = float.MaxValue;
                float search = size * (slots.Count <= 4 ? .175f : .068f);
                for (int i = 0; i < 56; i++)
                {
                    Vector2 p = Grid(anchor + Direction(Draw(i, 912)) * (search * i / 56));
                    if (!map.Fits(p, Mathf.Min(54, size * .115f)) || NearBase(p, Mathf.Min(110, size * .18f))) continue;
                    if (Paired && NearBase(Twin(p), Mathf.Min(110, size * .18f))) continue;
                    float separation = Vector2.Distance(p, Twin(p));
                    if (slots.Count <= 2 && (separation < size * .56f || size <= 200 && separation > size * .78f)) continue;
                    if (Paired && separation < Mathf.Min(105, size * .18f)) continue;
                    float cost = GroundCost(p, Mathf.Min(34, size * .075f)) + i * .075f;
                    if (map.OceanMap)
                    {
                        float coast = 20;
                        foreach (var d in Rim)
                            coast = Mathf.Min(coast, map.Height(p + d * Mathf.Min(85, size * .17f)));
                        cost += Mathf.Max(0, coast + 3);
                    }
                    if (cost >= score) continue;
                    best = p;
                    score = cost;
                }
                return best;
            }

            Vector2 FindTerrace(Vector2 anchor, float range, int salt, bool contested = false)
            {
                float best = float.MaxValue;
                Vector2 result = anchor;
                for (int i = 0; i < 54; i++)
                {
                    Vector2 p = Grid(anchor + Direction(Draw(i, salt)) * (range * i / 54));
                    if (!map.Fits(p, 18) || NearBase(p, pad + 21) ||
                        Paired && Vector2.Distance(p, Twin(p)) < 26) continue;
                    float cost = GroundCost(p, 12) + i * .092f;
                    if (contested && !Paired && bases.Count == 2)
                        cost += .21f * Mathf.Abs(Vector2.Distance(p, bases[0]) - Vector2.Distance(p, bases[1]));
                    if (cost >= best) continue;
                    result = p;
                    best = cost;
                }
                return result;
            }

            Vector2 FirstExpansion(Vector2 p)
            {
                Vector2 axis = (center - p).normalized;
                Vector2 side = new Vector2(-axis.y, axis.x);
                Vector2 best = Grid(p + axis * expansionRange);
                float score = float.MaxValue;
                for (int i = -8; i <= 8; i++)
                {
                    Vector2 q = Grid(p + (axis + side * (i * .2f)).normalized * expansionRange);
                    if (!map.Fits(q, 15) || NearBase(q, pad + 10) ||
                        Paired && Vector2.Distance(q, Twin(q)) < 28) continue;
                    float cost = GroundCost(q, 11) + Mathf.Abs(i) * .34f;
                    for (int j = 1; j < 6; j++)
                    {
                        float h = map.Height(Vector2.Lerp(p, q, j / 6f));
                        cost += Mathf.Max(0, -h) + Mathf.Abs(h - map.Height(p)) * .17f;
                    }
                    if (cost >= score) continue;
                    best = q;
                    score = cost;
                }
                return best;
            }

            void FitBattlefield()
            {
                var passes = new PassPlanner(this);
                float main = Mathf.Max(14, Mathf.Max(4 * step, Mathf.Min(lane, 26)));
                float channel = Mathf.Max(9, step * 4, size * .012f);
                if (map.OceanMap) Stroke(sea, center, center, channel * 1.3f, channel);
                else if (size >= 300)
                {
                    objective = FindTerrace(Paired ? center - Vector2.right * 18 : center, size * .195f, 914, true);
                    if (Paired) passes.Connect(objective, Twin(objective), main);
                }

                for (int i = 0; i < homes.Count; i++)
                {
                    Vector2 p = homes[i];
                    Vector2 first = expansionRange == 0 ? p : FirstExpansion(p);
                    nearby.Add(first);
                    if (expansionRange > 0) Stroke(land, p, first, Mathf.Max(7, 3 * step), 11);
                    if (map.OceanMap)
                    {
                        Vector2 berth = p + (center - p).normalized * (pad + channel * 2);
                        float best = float.MaxValue;
                        for (int j = 0; j < 24; j++)
                        {
                            Vector2 q = p + Direction(j / 24f) * (pad + channel * 2 + 12);
                            if (!map.Fits(q, 8) || NearBase(q, pad + channel) || Vector2.Distance(first, q) < 26) continue;
                            float cost = Mathf.Max(0, map.Height(q) + 6) + Vector2.Distance(q, center) * .023f;
                            if (cost < best) { best = cost; berth = q; }
                        }
                        passes.Connect(berth, center, channel);
                    }
                    else
                    {
                        passes.Connect(p, objective, main);
                        if (size < 300 || settings.Chokes == Chokepoints.Restricted) continue;
                        Vector2 delta = (objective - p).normalized;
                        Vector2 side = new Vector2(-delta.y, delta.x) * (Draw(i, 920) < .5f ? -1 : 1);
                        Vector2 anchor = Vector2.Lerp(p, objective, .58f) + side * (size * .135f);
                        Vector2 flank = FindTerrace(anchor, size * .09f, 921 + i);
                        fronts.Add(flank);
                        float width = Mathf.Max(7, Mathf.Min(lane * .72f, 19));
                        passes.Connect(p, flank, width, true);
                        passes.Connect(flank, objective, width, true);
                    }
                }
                if (map.OceanMap && size >= 300) FindShoal(channel);
                PrepareGrades();
                foreach (Vector2 p in homes) Terrace(p, Mathf.Max(12, pad + step * 1.5f));
                if (expansionRange > 0) foreach (Vector2 p in nearby) Terrace(p, 12 + step);
                if (size >= 300 && !map.OceanMap)
                {
                    Terrace(objective, Paired && objective == center ? 24 + step : 12 + step);
                    foreach (Vector2 p in fronts) Terrace(p, 12 + step);
                }
                if (offshore.HasValue) Terrace(offshore.Value, 13 + step);
                ApplyGrades();
            }

            void FindShoal(float channel)
            {
                float best = float.MaxValue;
                for (int i = 0; i < 128; i++)
                {
                    Vector2 p = Grid(center + Direction(Draw(i, 955)) * size * (.14f + .24f * Draw(i, 956)));
                    if (!map.Fits(p, 25) || NearBase(p, expansionRange + pad + channel + 25) ||
                        Paired && Vector2.Distance(p, Twin(p)) < 54) continue;
                    int x = Mathf.RoundToInt(p.x / step), y = Mathf.RoundToInt(p.y / step);
                    if (sea[y * n + x] > 0) continue;
                    float cost = Mathf.Abs(map.Height(p) - 2);
                    foreach (var d in Rim)
                        cost += Mathf.Max(0, map.Height(p + d * (24 + channel)) + 3);
                    if (cost >= best) continue;
                    best = cost;
                    offshore = p;
                }
                if (!offshore.HasValue) return;
                Vector2 site = offshore.Value;
                // Extend the high side of the shoal rather than dredging a circular moat.
                for (int i = 0; i < 6; i++)
                {
                    Vector2 tip = site + Direction(Draw(i, 958)) * (10 + Draw(i, 959) * 17);
                    Stroke(land, site, tip, 5, 11);
                }
            }

            void GradeFallback()
            {
                for (int i = 0; i < shape.Length; i++)
                {
                    float h = Mathf.Lerp(map.heights[i], -14, sea[i]);
                    map.heights[i] = Mathf.Round(Mathf.Lerp(h, 2.4f, land[i]) * 128) / 128;
                }
            }

            // Lower only grades that would block movement. Two sweeps form the
            // steepest allowed envelope above the valley floor. Water stays wet
            // at a ford, within the wading depth of ground units.
            void LimitSlope(float grade = .33f)
            {
                float rise = step * grade;
                for (int i = 0; i < shape.Length; i++)
                {
                    if (i >= n) shape[i] = Mathf.Min(shape[i], shape[i - n] + rise);
                    if (i % n != 0) shape[i] = Mathf.Min(shape[i], shape[i - 1] + rise);
                }
                for (int i = shape.Length - 1; i >= 0; i--)
                {
                    if (i < shape.Length - n) shape[i] = Mathf.Min(shape[i], shape[i + n] + rise);
                    if (i % n != n - 1) shape[i] = Mathf.Min(shape[i], shape[i + 1] + rise);
                }
            }

            void PrepareGrades()
            {
                for (int i = 0; i < shape.Length; i++)
                {
                    float h = map.heights[i];
                    if (sea[i] > 0) h = Mathf.Lerp(h, Mathf.Min(h, -5.5f), sea[i]);
                    map.heights[i] = h;
                    // Gravel bars vary in depth but stay below the waterline and
                    // above the -0.55 clearance used by ground pathfinding.
                    float bed = -.28f;
                    if (h < 0 && land[i] > 0)
                        bed += .38f * Noise(i % n * step * .049f, i / n * step * .049f, 969);
                    shape[i] = Mathf.Max(h, bed);
                }
                LimitSlope();
            }

            void Terrace(Vector2 p, float radius)
            {
                float apron = Mathf.Max(step * 5, radius * .86f);
                Stroke(land, p, p, radius, apron);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - radius - apron) / step));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((p.y - radius - apron) / step));
                int x1 = Mathf.Min(n - 1, Mathf.CeilToInt((p.x + radius + apron) / step));
                int y1 = Mathf.Min(n - 1, Mathf.CeilToInt((p.y + radius + apron) / step));
                float floor = Mathf.Max(1.35f, map.Height(p));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y) * step, p);
                    if (dist <= radius) floor = Mathf.Min(floor, Mathf.Max(1.35f, shape[y * n + x]));
                }
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * n + x;
                    float dist = Vector2.Distance(new Vector2(x, y) * step, p);
                    if (dist >= radius + apron) continue;
                    float target = Mathf.Clamp(shape[i], floor - .21f, floor + .21f);
                    shape[i] = Mathf.Lerp(target, shape[i], Smooth(radius, radius + apron, dist));
                    if (Paired) shape[TwinIndex(x, y)] = shape[i];
                }
            }

            void ApplyGrades()
            {
                LimitSlope();
                for (int i = 0; i < shape.Length; i++)
                {
                    int other = Paired ? TwinIndex(i % n, i / n) : i;
                    if (other < i) continue;
                    float cover = land[i];
                    if (cover > 0 && cover < 1)
                    {
                        float x = (i % n) * step, y = (i / n) * step;
                        float edge = Noise(x * .054f, y * .054f, 965);
                        if (map.heights[i] < 0)
                        {
                            float bar = Noise(x * .021f, y * .021f, 966);
                            cover += cover * (1 - cover) * (1.4f * edge + 2.5f * bar + .78f);
                            cover = Mathf.Clamp01(cover);
                        }
                        else cover += cover * (1 - cover) * edge * 1.65f;
                    }
                    float h = Mathf.Lerp(map.heights[i], shape[i], cover);
                    map.heights[i] = map.heights[other] = h;
                    // High cut banks settle into talus beyond the road shoulder.
                    // Seed this envelope only from the graded part of a slope.
                    float bank = cover > .8f && h > 0 ? h : 1000;
                    shape[i] = shape[other] = bank;
                }
                LimitSlope(1.03f);
                for (int i = 0; i < shape.Length; i++)
                {
                    int other = Paired ? TwinIndex(i % n, i / n) : i;
                    if (other < i) continue;
                    float h = map.heights[i];
                    if (shape[i] < h && land[i] < .8f)
                    {
                        float rubble = Noise(i % n * step * .046f, i / n * step * .046f, 968);
                        h = Mathf.Lerp(shape[i], h, .19f + .27f * rubble);
                    }
                    map.heights[i] = map.heights[other] = Mathf.Round(h * 128) / 128;
                }
            }
        }
    }
}
