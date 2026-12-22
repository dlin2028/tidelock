using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        readonly Dictionary<int, NavigationGrid> navigation = new Dictionary<int, NavigationGrid>();

        public void Path(Vector2 start, Vector2 goal, Layer layer, float radius, List<Vector2> output)
        {
            output.Clear();
            if (!Finite(radius) || radius < 0 || radius * 2 >= Size) return;
            start = Clamp(start);
            goal = new Vector2(Mathf.Clamp(ClampAxis(goal.x), radius, Size - radius),
                Mathf.Clamp(ClampAxis(goal.y), radius, Size - radius));
            if ((start - goal).sqrMagnitude < .00001f) return;
            if (layer == Layer.Air || (Pass(start, layer, radius) && SegmentPass(start, goal, layer, radius)))
            {
                output.Add(goal);
                return;
            }

            int halfUnits = Mathf.CeilToInt(radius * 2);
            if (halfUnits > 12) halfUnits = (halfUnits + 1) & ~1;
            int key = halfUnits * 8 + (int)layer;
            if (!navigation.TryGetValue(key, out NavigationGrid grid))
            {
                if (navigation.Count >= 20) navigation.Clear();
                grid = new NavigationGrid(this, layer, halfUnits * .5f);
                navigation.Add(key, grid);
            }
            grid.BuildPath(start, goal, radius, output);
        }

        internal bool SegmentPass(Vector2 a, Vector2 b, Layer layer, float radius, bool endKnown = false)
        {
            float length = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Clamp(spacing * .41f, .30f, 5)));
            Vector2 delta = (b - a) / steps;
            for (int i = 1; i < steps; i++)
            {
                float clearance = i == 1 || i == steps - 1 ? .04f : .15f;
                if (!FootprintPass(a + delta * i, layer, radius, clearance)) return false;
            }
            return endKnown || Pass(b, layer, radius);
        }

        sealed class NavigationGrid
        {
            static readonly int[] Dx = { 1, 0, -1, 0, 1, -1, -1, 1 };
            static readonly int[] Dz = { 0, 1, 0, -1, 1, 1, -1, -1 };
            static readonly int[] Opposite = { 2, 3, 0, 1, 6, 7, 4, 5 };

            readonly Field field;
            readonly Layer layer;
            readonly int width;
            readonly float stride;
            readonly byte[] links;
            readonly ushort[] regions;
            readonly int[] seen, distance, parent;
            readonly List<Entry> heap = new List<Entry>();
            readonly List<int> reversed = new List<int>();
            readonly Dictionary<long, int[]> routes = new Dictionary<long, int[]>();
            int search;

            public NavigationGrid(Field field, Layer layer, float radius)
            {
                this.field = field;
                this.layer = layer;
                width = Mathf.Clamp(Mathf.CeilToInt(field.Size / 4.5f), 32, 208);
                stride = field.Size / width;
                int size = width * width;
                links = new byte[size];
                regions = new ushort[size];
                seen = new int[size];
                distance = new int[size];
                parent = new int[size];

                for (int i = 0; i < size; i++)
                    if (field.Pass(Point(i), layer, radius)) regions[i] = ushort.MaxValue;

                for (int i = 0; i < size; i++)
                {
                    if (regions[i] == 0) continue;
                    Vector2 a = Point(i);
                    for (int d = 0; d < Dx.Length; d++)
                    {
                        int next = Adjacent(i, d);
                        if (next <= i || regions[next] == 0) continue;
                        if (d >= 4)
                        {
                            int sideX = i + Dx[d], sideZ = i + Dz[d] * width;
                            if (regions[sideX] == 0 || regions[sideZ] == 0) continue;
                        }
                        if (!field.SegmentPass(a, Point(next), layer, radius, true)) continue;
                        links[i] |= (byte)(1 << d);
                        links[next] |= (byte)(1 << Opposite[d]);
                    }
                }
                LabelRegions();
            }

            public void BuildPath(Vector2 start, Vector2 goal, float radius, List<Vector2> output)
            {
                int source = FindOrigin(start, radius);
                if (source < 0) return;
                int target = FindDestination(goal, regions[source]);
                if (target < 0) return;
                int[] route = Route(source, target);
                bool originFits = field.Pass(start, layer, radius);
                Vector2 current = start;
                for (int i = 0; i < route.Length;)
                {
                    int next = i;
                    if (i > 0 || originFits)
                    {
                        if (i + 8 >= route.Length && field.Pass(goal, layer, radius)
                            && field.SegmentPass(current, goal, layer, radius, true))
                        {
                            output.Add(goal);
                            return;
                        }
                        for (int j = Mathf.Min(i + 8, route.Length - 1); j > i; j--)
                        {
                            if (!field.SegmentPass(current, Point(route[j]), layer, radius, true)) continue;
                            next = j;
                            break;
                        }
                    }
                    Vector2 p = Point(route[next]);
                    if ((p - current).sqrMagnitude > .00001f)
                    {
                        output.Add(p);
                        current = p;
                    }
                    i = next + 1;
                }

                if ((current - goal).sqrMagnitude < .00001f) return;
                if (field.Pass(goal, layer, radius) && field.SegmentPass(current, goal, layer, radius, true))
                {
                    output.Add(goal);
                    return;
                }
                ApproachObstruction(current, goal, radius, output);
            }

            void ApproachObstruction(Vector2 from, Vector2 goal, float radius, List<Vector2> output)
            {
                Vector2 heading = goal - from;
                float length = heading.magnitude;
                if (length < .35f) return;
                float stoppingDistance = Mathf.Min(length, stride * 1.65f);
                Vector2 end = from + heading * (stoppingDistance / length);
                float lower = 0, upper = 1;
                for (int i = 0; i < 6; i++)
                {
                    float mid = (lower + upper) * .5f;
                    if (field.SegmentPass(from, Vector2.Lerp(from, end, mid), layer, radius)) lower = mid;
                    else upper = mid;
                }
                if (lower * stoppingDistance > .3f) output.Add(Vector2.Lerp(from, end, lower));
            }

            int FindOrigin(Vector2 start, float radius)
            {
                int cx = Mathf.Clamp((int)(start.x / stride), 0, width - 1);
                int cz = Mathf.Clamp((int)(start.y / stride), 0, width - 1);
                bool startFits = field.Pass(start, layer, radius);
                int closest = -1;
                float best = float.PositiveInfinity;
                for (int ring = 0; ring <= 4; ring++)
                {
                    for (int z = Mathf.Max(0, cz - ring); z <= Mathf.Min(width - 1, cz + ring); z++)
                    for (int x = Mathf.Max(0, cx - ring); x <= Mathf.Min(width - 1, cx + ring); x++)
                    {
                        if (Mathf.Max(Mathf.Abs(z - cz), Mathf.Abs(x - cx)) != ring) continue;
                        int i = z * width + x;
                        if (regions[i] == 0) continue;
                        Vector2 point = Point(i);
                        float gap = (point - start).sqrMagnitude;
                        if (gap >= best || (startFits && !field.SegmentPass(start, point, layer, radius, true))) continue;
                        best = gap;
                        closest = i;
                    }
                    if (best <= ring * ring * stride * stride) break;
                }
                return closest;
            }

            int FindDestination(Vector2 goal, ushort region)
            {
                int cx = Mathf.Clamp((int)(goal.x / stride), 0, width - 1);
                int cz = Mathf.Clamp((int)(goal.y / stride), 0, width - 1);
                int closest = -1;
                float best = float.PositiveInfinity;
                for (int ring = 0; ring <= 5; ring++)
                {
                    for (int z = Mathf.Max(0, cz - ring); z <= Mathf.Min(width - 1, cz + ring); z++)
                    for (int x = Mathf.Max(0, cx - ring); x <= Mathf.Min(width - 1, cx + ring); x++)
                    {
                        if (Mathf.Max(Mathf.Abs(z - cz), Mathf.Abs(x - cx)) != ring) continue;
                        int i = z * width + x;
                        if (regions[i] != region) continue;
                        float gap = (Point(i) - goal).sqrMagnitude;
                        if (gap >= best) continue;
                        best = gap;
                        closest = i;
                    }
                    if (best <= ring * ring * stride * stride) return closest;
                }
                for (int i = 0; i < regions.Length; i++)
                {
                    if (regions[i] != region) continue;
                    float gap = (Point(i) - goal).sqrMagnitude;
                    if (gap >= best) continue;
                    best = gap;
                    closest = i;
                }
                return closest;
            }

            void LabelRegions()
            {
                ushort region = 0;
                for (int i = 0; i < regions.Length; i++)
                {
                    if (regions[i] != ushort.MaxValue) continue;
                    regions[i] = ++region;
                    parent[0] = i;
                    for (int head = 0, tail = 1; head < tail; head++)
                    {
                        int from = parent[head];
                        for (int d = 0; d < Dx.Length; d++)
                        {
                            if ((links[from] & (1 << d)) == 0) continue;
                            int next = from + Dx[d] + Dz[d] * width;
                            if (regions[next] != ushort.MaxValue) continue;
                            regions[next] = region;
                            parent[tail++] = next;
                        }
                    }
                }
            }

            int[] Route(int source, int target)
            {
                if (source == target) return new[] { source };
                long key = ((long)source << 32) | (uint)target;
                if (routes.TryGetValue(key, out int[] cached)) return cached;
                if (search == int.MaxValue)
                {
                    Array.Clear(seen, 0, seen.Length);
                    search = 0;
                }
                search++;
                heap.Clear();
                seen[source] = search;
                distance[source] = 0;
                Push(new Entry(source, 0, Estimate(source, target)));
                while (heap.Count != 0)
                {
                    Entry current = Pop();
                    int from = current.Node;
                    if (distance[from] != current.Cost) continue;
                    if (from == target)
                    {
                        cached = Trace(source, target);
                        if (routes.Count == 160) routes.Clear();
                        routes.Add(key, cached);
                        return cached;
                    }
                    for (int d = 0; d < Dx.Length; d++)
                    {
                        if ((links[from] & (1 << d)) == 0) continue;
                        int next = from + Dx[d] + Dz[d] * width;
                        int cost = current.Cost + (d < 4 ? 10 : 14);
                        if (seen[next] == search && cost >= distance[next]) continue;
                        seen[next] = search;
                        distance[next] = cost;
                        parent[next] = from;
                        Push(new Entry(next, cost, cost + Estimate(next, target)));
                    }
                }
                return Array.Empty<int>();
            }

            int[] Trace(int source, int target)
            {
                reversed.Clear();
                reversed.Add(target);
                int priorDirection = 0;
                for (int at = target; at != source; at = parent[at])
                {
                    int direction = at - parent[at];
                    if (priorDirection != 0 && direction != priorDirection) reversed.Add(at);
                    priorDirection = direction;
                }
                reversed.Add(source);
                var result = new int[reversed.Count];
                for (int i = 0; i < result.Length; i++) result[i] = reversed[result.Length - 1 - i];
                return result;
            }

            int Estimate(int from, int goal)
            {
                int dx = Mathf.Abs(from % width - goal % width), dz = Mathf.Abs(from / width - goal / width);
                return 10 * Mathf.Max(dx, dz) + 4 * Mathf.Min(dx, dz);
            }

            int Adjacent(int at, int direction)
            {
                int x = at % width + Dx[direction], z = at / width + Dz[direction];
                return (uint)x < width && (uint)z < width ? z * width + x : -1;
            }

            Vector2 Point(int node) => new Vector2((node % width + .5f) * stride, (node / width + .5f) * stride);

            readonly struct Entry
            {
                public readonly int Node, Cost, Rank;
                public Entry(int node, int cost, int rank)
                {
                    Node = node;
                    Cost = cost;
                    Rank = rank;
                }

                public bool Ahead(Entry other) => Rank < other.Rank || (Rank == other.Rank && Cost > other.Cost);
            }

            void Push(Entry entry)
            {
                int i = heap.Count;
                heap.Add(entry);
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (!entry.Ahead(heap[p])) break;
                    heap[i] = heap[p];
                    i = p;
                }
                heap[i] = entry;
            }

            Entry Pop()
            {
                Entry result = heap[0];
                int count = heap.Count - 1;
                Entry last = heap[count];
                heap.RemoveAt(count);
                if (count == 0) return result;
                int i = 0;
                while (i * 2 + 1 < count)
                {
                    int child = i * 2 + 1;
                    if (child + 1 < count && heap[child + 1].Ahead(heap[child])) child++;
                    if (!heap[child].Ahead(last)) break;
                    heap[i] = heap[child];
                    i = child;
                }
                heap[i] = last;
                return result;
            }
        }
    }
}
