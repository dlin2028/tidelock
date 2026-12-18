using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private LocalRoute motionDetourGrid;

        private bool MotionDetour(Unit u, Vector2 next, bool includeParked, List<Vector2> path)
        {
            path.Clear();
            if (u.Layer == Layer.Air || (u.Pos - next).sqrMagnitude < .01f) return false;
            motionDetourGrid ??= new LocalRoute();
            return motionDetourGrid.Find(this, u, next, includeParked, path);
        }

        private sealed class LocalRoute
        {
            const int Half = 36, Width = 2 * Half + 1, Center = Half * Width + Half;
            const int Limit = 1200;
            static readonly int[] Steps = { 1, Width, -1, -Width, Width + 1, Width - 1, -Width - 1, 1 - Width };
            readonly int[] costs = new int[Width * Width];
            readonly int[] parents = new int[Width * Width];
            readonly List<(MotionBody Body, float Margin)> obstacles = new List<(MotionBody, float)>(32);
            readonly List<Entry> queue = new List<Entry>(96);
            readonly List<Vector2> trace = new List<Vector2>(48);
            Field terrain;
            Layer layer;
            MotionBody body;
            Vector2 start, gridOrigin;
            float radius, stride;

            public static float Horizon(float radius) => (Half - 4) * Mathf.Clamp(radius, 1.5f, 3.5f);

            void Prepare(World world, Unit u, bool includeParked)
            {
                body = MotionReadBody(u);
                terrain = world.Map;
                layer = u.Layer;
                radius = u.Def.Radius;
                gridOrigin = start = u.Pos;
                stride = Mathf.Clamp(radius, 1.5f, 3.5f);
                Gather(world, u, includeParked);
            }

            public bool Find(World world, Unit u, Vector2 next, bool includeParked, List<Vector2> path)
            {
                Prepare(world, u, includeParked);
                if (obstacles.Count == 0) return false;

                Vector2 goal = start + Vector2.ClampMagnitude(next - start, Horizon(radius));
                if (Clear(start, goal)) return false;
                float boundary = 0;
                foreach (var (obstacle, margin) in obstacles)
                {
                    var delta = goal - new Vector2(obstacle.Position.x, obstacle.Position.y);
                    boundary = Mathf.Max(boundary, MotionClearance(body, obstacle, MotionXY(delta)) + margin - delta.magnitude);
                }

                Begin();
                int best = Center;
                float closest = (start - goal).magnitude;
                for (int count = 0; queue.Count != 0 && count < Limit; count++)
                {
                    Entry entry = Pop();
                    int index = entry.Index;
                    if (costs[index] != entry.Cost) continue;
                    Vector2 p = Point(index);
                    float gap = (p - goal).magnitude;
                    if (gap < closest)
                    {
                        closest = gap;
                        best = index;
                    }
                    if (boundary > 0 && gap <= boundary + stride) break;
                    if (boundary <= 0 && index != Center && Clear(p, goal))
                    {
                        best = index;
                        break;
                    }
                    Expand(entry, p, goal, 11 / stride);
                }

                Vector2 end = Point(best);
                if (Clear(end, goal)) end = goal;
                else if (boundary > 0 && closest <= boundary + stride * 2)
                {
                    Vector2 blocked = goal;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 mid = (end + blocked) * .5f;
                        if (Clear(end, mid)) end = mid;
                        else blocked = mid;
                    }
                }
                else return false;
                if ((end - start).sqrMagnitude < .04f) return false;
                WritePath(best, end, path);
                return true;
            }

            public bool FindFiringPosition(World world, Unit u, Unit enemy, bool automatic, List<Vector2> path)
            {
                Prepare(world, u, true);
                Begin();
                // Prefer short detours, with a slight bias toward the enemy. Automatic
                // engagements stay within eight grid steps of the route.
                int limit = automatic ? 96 : Limit;
                const int automaticCost = 1 + 8 * 10;
                for (int count = 0; queue.Count != 0 && count < limit; count++)
                {
                    Entry entry = Pop();
                    if (costs[entry.Index] != entry.Cost || automatic && entry.Cost > automaticCost) continue;
                    Vector2 p = Point(entry.Index);
                    if (entry.Index != Center &&
                        world.MotionShotPathAt(u, enemy, p, world.MotionSurfaceHeight(u, p)) == ShotPath.Clear)
                    {
                        WritePath(entry.Index, p, path);
                        return true;
                    }
                    Expand(entry, p, enemy.Pos, 4 / stride);
                }
                return false;
            }

            void Begin()
            {
                System.Array.Clear(costs, 0, costs.Length);
                queue.Clear();
                Push(Center, 1, 0, 0);
            }

            void Expand(Entry entry, Vector2 p, Vector2 goal, float bias)
            {
                int index = entry.Index, x = index % Width;
                for (int d = 0; d < Steps.Length; d++)
                {
                    int node = index + Steps[d];
                    if ((uint)node >= costs.Length || Mathf.Abs(node % Width - x) > 1) continue;
                    int cost = entry.Cost + (d < 4 ? 10 : 14);
                    if (costs[node] != 0 && costs[node] <= cost) continue;
                    Vector2 q = Point(node);
                    if (!Clear(p, q)) continue;
                    int remaining = Mathf.RoundToInt((q - goal).magnitude * bias);
                    Push(node, cost, index, cost + remaining);
                }
            }

            void WritePath(int best, Vector2 end, List<Vector2> path)
            {
                trace.Clear();
                trace.Add(end);
                for (int i = best; i != Center; i = parents[i])
                    if (Point(i) != end) trace.Add(Point(i));
                Vector2 current = start;
                for (int i = trace.Count - 1; i >= 0; i--)
                {
                    while (i > 0 && Clear(current, trace[i - 1])) i--;
                    current = trace[i];
                    path.Add(current);
                }
            }

            void Gather(World world, Unit u, bool includeParked)
            {
                obstacles.Clear();
                float margin = Mathf.Clamp(radius * .37f, .45f, 1.3f);
                bool nearBuildings = false;
                float range = Half * stride + body.Radius + 18;
                int lowX = world.Bin(start.x - range), highX = world.Bin(start.x + range);
                int lowY = world.Bin(start.y - range), highY = world.Bin(start.y + range);
                for (int y = lowY; y <= highY; y++)
                for (int x = lowX; x <= highX; x++)
                {
                    var cell = world.cells[y * world.across + x];
                    if (cell == null) continue;
                    foreach (Unit other in cell)
                    {
                        if (other == u || !MotionSolid(other) || other.Layer == Layer.Air) continue;
                        if (CommandMobile(other) && other.Ready &&
                            (!includeParked || other.Velocity.sqrMagnitude > .09f ||
                                world.Allies(u.Owner, other.Owner) && MotionYieldable(other) &&
                                (other.Pos - start).sqrMagnitude > 9 * body.Radius * body.Radius)) continue;
                        if ((layer == Layer.Sub || other.Layer == Layer.Sub) &&
                            Mathf.Abs(other.Y - u.Y) > Mathf.Max(1.6f, Mathf.Min(radius, other.Def.Radius))) continue;
                        bool lane = world.reserveLanes && other.Def.Building && other.Role != Role.Wall;
                        nearBuildings |= lane;
                        obstacles.Add((MotionReadBody(other), lane ? .1f : margin));
                    }
                }
                // The shared edge of adjacent sites is the lane center. A detour grid
                // offset from that edge can miss the only clear line for a heavy tank.
                if (nearBuildings && radius >= BuildingGrid.Cell && body.Radius <= 2 * BuildingGrid.Cell &&
                    layer is Layer.Land or Layer.Amphibious or Layer.Hover)
                {
                    stride = BuildingGrid.Cell;
                    gridOrigin = BuildingGrid.Center(start, 0);
                }
            }

            bool Clear(Vector2 a, Vector2 b)
            {
                Vector2 step = b - a;
                float lengthSquared = step.sqrMagnitude;
                if (lengthSquared < .00001f) return true;
                float inverse = 1 / lengthSquared;
                foreach (var (obstacle, margin) in obstacles)
                {
                    var offset = new Vector2(obstacle.Position.x, obstacle.Position.y) - a;
                    float t = Vector2.Dot(offset, step) * inverse;
                    if (t <= 0) continue;
                    Vector2 nearest = offset - step * Mathf.Min(t, 1);
                    float distance = nearest.sqrMagnitude;
                    float limit = body.Radius + obstacle.Radius + margin;
                    if (distance >= limit * limit) continue;
                    if (body.HalfWidth < body.Radius || obstacle.HalfWidth < obstacle.Radius)
                        limit = MotionClearance(body, obstacle, MotionXY(nearest)) + margin;
                    if (distance < limit * limit) return false;
                }

                int parts = Mathf.Max(2, Mathf.CeilToInt(Mathf.Sqrt(lengthSquared) / Mathf.Min(stride, 1.5f)));
                for (int i = 1; i <= parts; i++)
                    if (!terrain.Pass(a + step * (i / (float)parts), layer, radius)) return false;
                return true;
            }

            Vector2 Point(int node) => node == Center ? start :
                gridOrigin + new Vector2(node % Width - Half, node / Width - Half) * stride;

            readonly struct Entry
            {
                public readonly int Index, Cost, Rank;
                public Entry(int index, int cost, int rank)
                {
                    Index = index;
                    Cost = cost;
                    Rank = rank;
                }

                public bool Before(Entry other) => Rank < other.Rank || (Rank == other.Rank && Cost > other.Cost);
            }

            void Push(int index, int cost, int from, int rank)
            {
                costs[index] = cost;
                parents[index] = from;
                var item = new Entry(index, cost, rank);
                int i = queue.Count;
                queue.Add(item);
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (!item.Before(queue[parent])) break;
                    queue[i] = queue[parent];
                    i = parent;
                }
                queue[i] = item;
            }

            Entry Pop()
            {
                Entry first = queue[0];
                int count = queue.Count - 1;
                Entry last = queue[count];
                queue.RemoveAt(count);
                if (count == 0) return first;
                int i = 0;
                while (i * 2 + 1 < count)
                {
                    int child = i * 2 + 1;
                    if (child + 1 < count && queue[child + 1].Before(queue[child])) child++;
                    if (!queue[child].Before(last)) break;
                    queue[i] = queue[child];
                    i = child;
                }
                queue[i] = last;
                return first;
            }
        }
    }
}
