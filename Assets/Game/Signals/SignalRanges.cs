using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        const float FullTurn = 2 * Mathf.PI;
        static Vector2 RangeDirection(float angle) => new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));

        enum RangeEdge { Outer, Inner, Start, End }

        struct RangeArea
        {
            public Vector2 Center;
            public float Radius, Minimum, Body, Start, Sweep;
            public float Alpha, Width;
            public bool Dashed;
            public bool Sector => Sweep < FullTurn;
        }

        // Each color in the Layers key represents an independent kind of coverage.
        readonly Dictionary<Color, List<RangeArea>> rangeGroups = new();
        readonly RangeClipper rangeClipper = new();

        void AddRange(Vector2 center, float radius, Color ink, float alpha, float width, bool dashed,
            float minimum = 0, float bearing = 0, float arc = 360, float body = 0)
        {
            if (radius <= .5f || radius <= minimum || arc <= 0) return;
            if (!rangeGroups.TryGetValue(ink, out var group))
                rangeGroups.Add(ink, group = new List<RangeArea>());
            group.Add(new RangeArea
            {
                Center = center, Radius = radius, Minimum = minimum, Body = body,
                Start = (bearing - arc * .5f) * Mathf.Deg2Rad, Sweep = arc >= 360 ? FullTurn : arc * Mathf.Deg2Rad,
                Alpha = alpha, Width = width, Dashed = dashed
            });
        }

        void DrawCombinedRanges(CameraFrame frame)
        {
            SignalCanvas canvas = frame.Canvas;
            float height = Mathf.Max(0, world.Map.PeakHeight) + 1;
            foreach (var pair in rangeGroups)
            {
                var group = pair.Value;
                if (group.Count == 0) continue;
                rangeClipper.Prepare(group);
                for (int i = 0; i < group.Count; i++)
                {
                    var area = group[i];
                    // Keep offscreen sources when their range reaches the view.
                    var bounds = new Bounds(new Vector3(area.Center.x, height * .5f, area.Center.y),
                        new Vector3(2 * area.Radius, height, 2 * area.Radius));
                    if (!GeometryUtility.TestPlanesAABB(frame.Frustum, bounds)) continue;

                    void Edge(RangeEdge edge)
                    {
                        bool side = edge == RangeEdge.Start || edge == RangeEdge.End;
                        bool inner = edge == RangeEdge.Inner;
                        float radius = side ? 0 : inner ? area.Minimum : area.Radius;
                        float start = side ? Mathf.Max(area.Body, area.Minimum) : area.Start;
                        float end = side ? area.Radius : area.Start + area.Sweep;
                        if (start >= end) return;
                        Vector2 ray = side ? RangeDirection(edge == RangeEdge.Start ? area.Start : area.Start + area.Sweep) : default;
                        rangeClipper.Expose(i, edge, radius, start, end, ray);
                        Color tint = Opacity(pair.Key, side ? .48f : inner ? .76f : area.Alpha);
                        foreach (var span in rangeClipper.Visible)
                        {
                            if (side)
                                canvas.Line(canvas.Project(Surface(area.Center + ray * span.from, .35f)),
                                    canvas.Project(Surface(area.Center + ray * span.to, .35f)), tint, 1.2f);
                            else
                                DrawCoverage(canvas, area.Center, radius, tint, inner ? 1.35f : area.Width,
                                    inner || area.Dashed, start, end, span.from, span.to);
                        }
                    }

                    Edge(RangeEdge.Outer);
                    if (area.Minimum > 0) Edge(RangeEdge.Inner);
                    if (area.Sector)
                    {
                        Edge(RangeEdge.Start);
                        Edge(RangeEdge.End);
                    }
                }
                group.Clear();
            }
        }

        void DrawCoverage(SignalCanvas canvas, Vector2 center, float radius, Color color, float width, bool dashed,
            float start = -Mathf.PI, float end = Mathf.PI, float from = -Mathf.PI, float to = Mathf.PI)
        {
            if (radius <= .5f) return;
            // Keep the original dash phase and insert exact intersections between samples.
            float step = (end - start) / 64;
            Vector2 Point(float angle) => canvas.Project(Surface(center + RangeDirection(angle) * radius, .35f));
            Vector2 a = Point(from);
            for (int i = Mathf.FloorToInt((from - start) / step); i < 64; i++)
            {
                float next = i == 63 ? to : Mathf.Min(to, start + (i + 1) * step);
                Vector2 b = Point(next);
                if (!dashed || (i & 1) != 0) canvas.Line(a, b, color, width);
                if (next >= to) break;
                a = b;
            }
        }

        // Parameterize one edge at a time, in radians for arcs or distance for sector sides.
        // Work in coordinates relative to the source, before terrain or camera projection.
        sealed class RangeClipper
        {
            public readonly List<(float from, float to)> Visible = new();
            readonly float[] cuts = new float[10]; // Two endpoints and up to two crossings per boundary.
            int count;
            float radius, start, end;
            Vector2 ray;
            RangeEdge edge;

            // Partition nearby sources together. Each branch bounds all coverage below it,
            // so a short exposed arc can skip whole parts of a large formation.
            struct Node
            {
                public Vector2 Min, Max;
                public float Radius;
                public int First, Last, Split, Right;
            }

            List<RangeArea> areas;
            Node[] nodes = System.Array.Empty<Node>();
            int nodeCount;

            public void Prepare(List<RangeArea> group)
            {
                areas = group;
                if (nodes.Length < 2 * group.Count) nodes = new Node[4 * group.Count];
                nodeCount = 0;
                Partition(0, group.Count);
            }

            int Partition(int first, int last)
            {
                int index = nodeCount++;
                Vector2 min = areas[first].Center, max = min;
                float largest = 0;
                for (int i = first; i < last; i++)
                {
                    var area = areas[i];
                    min = Vector2.Min(min, area.Center);
                    max = Vector2.Max(max, area.Center);
                    largest = Mathf.Max(largest, area.Radius);
                }
                ref Node node = ref nodes[index];
                node = new Node { First = first, Last = last, Min = min, Max = max, Radius = largest };
                if (last - first <= 8) return index;
                int axis = max.x - min.x >= max.y - min.y ? 0 : 1;
                float mid = (min[axis] + max[axis]) * .5f;
                int split = first;
                for (int i = first; i < last; i++)
                {
                    if (areas[i].Center[axis] >= mid) continue;
                    (areas[i], areas[split]) = (areas[split], areas[i]);
                    split++;
                }
                // Also bound the depth when many units coincide.
                if (split == first || split == last) split = (first + last) / 2;
                node.Split = split;
                Partition(first, split);
                node.Right = Partition(split, last);
                return index;
            }

            Vector2 arcCenter;
            float arcRadius;

            public void Expose(int source, RangeEdge edge, float radius, float start, float end, Vector2 ray)
            {
                this.edge = edge;
                this.radius = radius;
                this.start = start;
                this.end = end;
                this.ray = ray;
                Visible.Clear();
                Visible.Add((start, end));
                arcCenter = default;
                arcRadius = radius > 0 ? radius : end;
                if (areas.Count > 1) Visit(0, source, areas[source]);
            }

            void Visit(int index, int source, in RangeArea area)
            {
                ref Node node = ref nodes[index];
                Vector2 center = area.Center + arcCenter;
                float x = center.x - Mathf.Clamp(center.x, node.Min.x, node.Max.x);
                float y = center.y - Mathf.Clamp(center.y, node.Min.y, node.Max.y);
                float extent = arcRadius + node.Radius;
                if (x * x + y * y > extent * extent) return;
                if (node.Right != 0)
                {
                    bool left = source < node.Split;
                    Visit(left ? index + 1 : node.Right, source, area);
                    if (Visible.Count > 0) Visit(left ? node.Right : index + 1, source, area);
                    return;
                }
                for (int j = node.First; j < node.Last; j++)
                {
                    if (j == source) continue;
                    var other = areas[j];
                    Vector2 offset = other.Center - area.Center;
                    float reach = other.Radius + arcRadius;
                    if ((offset - arcCenter).sqrMagnitude > reach * reach) continue;
                    bool priority = other.Alpha > area.Alpha || other.Alpha == area.Alpha && j < source;
                    Clip(other, offset, priority);
                    if (Visible.Count == 0) return;
                }
            }

            void Clip(in RangeArea other, Vector2 offset, bool priority)
            {
                float distance2 = offset.sqrMagnitude;
                if (radius > 0 && distance2 == 0)
                {
                    // Coincident edges belong to one source. Opposite edges cancel completely.
                    if (radius < other.Minimum || radius > other.Radius) return;
                    if (!priority && radius == (edge == RangeEdge.Outer ? other.Radius : other.Minimum)) return;
                    if (!other.Sector)
                    {
                        Visible.Clear();
                        return;
                    }
                }

                // The common case is a disk clipping an arc. Remove its angular interval directly.
                float gap = radius - other.Minimum;
                if (radius > 0 && !other.Sector && (other.Minimum == 0 || gap >= 0 && distance2 <= gap * gap))
                {
                    float difference = other.Radius - radius;
                    if (distance2 <= difference * difference)
                    {
                        if (difference > 0) Visible.Clear();
                        return;
                    }
                    float sum = radius + other.Radius;
                    if (distance2 >= sum * sum) return;
                    float bearing = Mathf.Atan2(offset.x, offset.y);
                    float half = Mathf.Acos(Mathf.Clamp((distance2 - difference * sum) / (2 * radius * Mathf.Sqrt(distance2)), -1, 1));
                    float from = start + Mathf.Repeat(bearing - half - start, FullTurn);
                    float to = from + 2 * half;
                    Hide(from, to);
                    if (to > start + FullTurn) Hide(start, to - FullTurn);
                    return;
                }

                count = 2;
                cuts[0] = start;
                cuts[1] = end;
                Circle(offset, distance2, other.Radius);
                if (other.Minimum > 0) Circle(offset, distance2, other.Minimum);
                if (other.Sector)
                {
                    Side(offset, other.Start);
                    Side(offset, other.Start + other.Sweep);
                }

                // Membership is constant between successive crossings, even around blind spots.
                for (int k = 1; k < count; k++)
                {
                    float a = cuts[k - 1], b = cuts[k];
                    if (a >= b) continue;
                    float t = (a + b) * .5f;
                    Vector2 delta = (radius > 0 ? RangeDirection(t) * radius : ray * t) - offset;
                    float r2 = distance2 == 0 && radius > 0 ? radius * radius : delta.sqrMagnitude;
                    if (r2 < other.Minimum * other.Minimum || r2 > other.Radius * other.Radius) continue;
                    if (other.Sector)
                    {
                        float angle = Mathf.Repeat(Mathf.Atan2(delta.x, delta.y) - other.Start, FullTurn);
                        bool atStart = angle < .00001f || FullTurn - angle < .00001f;
                        if (radius == 0 && (atStart || Mathf.Abs(angle - other.Sweep) < .00001f))
                        {
                            // Collinear sides cancel if their sectors lie on opposite sides.
                            bool sameDirection = Vector2.Dot(delta, ray) >= 0;
                            if (!priority && (atStart == (edge == RangeEdge.Start)) == sameDirection) continue;
                        }
                        else if (angle > other.Sweep) continue;
                    }
                    Hide(a, b);
                }
            }

            void Circle(Vector2 offset, float distance2, float r)
            {
                if (radius > 0)
                {
                    // Subtract the two circle equations to get their common chord.
                    Line(offset, (distance2 + radius * radius - r * r) * .5f);
                }
                else
                {
                    float along = Vector2.Dot(offset, ray);
                    float h2 = r * r - distance2 + along * along;
                    if (h2 < 0) return;
                    float h = Mathf.Sqrt(h2);
                    Cut(along - h);
                    Cut(along + h);
                }
            }

            void Side(Vector2 offset, float angle)
            {
                Vector2 normal = Vector2.Perpendicular(RangeDirection(angle));
                Line(normal, Vector2.Dot(normal, offset));
            }

            void Line(Vector2 normal, float projection)
            {
                if (radius > 0)
                {
                    float length = radius * normal.magnitude;
                    if (length == 0 || Mathf.Abs(projection) > length) return;
                    float bearing = Mathf.Atan2(normal.x, normal.y);
                    float half = Mathf.Acos(projection / length);
                    Cut(start + Mathf.Repeat(bearing - half - start, FullTurn));
                    Cut(start + Mathf.Repeat(bearing + half - start, FullTurn));
                }
                else
                {
                    float slope = Vector2.Dot(ray, normal);
                    if (Mathf.Abs(slope) > .000001f) Cut(projection / slope);
                }
            }

            void Cut(float t)
            {
                if (t <= start || t >= end) return;
                int i = count++;
                while (cuts[i - 1] > t)
                {
                    cuts[i] = cuts[i - 1];
                    i--;
                }
                cuts[i] = t;
            }

            void Hide(float a, float b)
            {
                for (int i = Visible.Count - 1; i >= 0; i--)
                {
                    var (from, to) = Visible[i];
                    if (to <= a) break;
                    if (from >= b) continue;
                    if (from < a)
                    {
                        Visible[i] = (from, a);
                        if (to > b) Visible.Insert(i + 1, (b, to));
                    }
                    else if (to > b) Visible[i] = (b, to);
                    else Visible.RemoveAt(i);
                }
                if (radius == 0 || Visible.Count == 0 || Visible.Count > 2) return;
                var (lo, hi) = Visible[0];
                if (Visible.Count == 2)
                {
                    // A short exposed arc can straddle the angle seam.
                    if (lo != start || Visible[1].to != end || end - start < FullTurn) return;
                    lo = Visible[1].from - FullTurn;
                }
                float halfLength = radius * (hi - lo) * .5f;
                if (halfLength >= arcRadius) return;
                arcCenter = RangeDirection((lo + hi) * .5f) * radius;
                arcRadius = halfLength + .001f;
            }
        }
    }
}
