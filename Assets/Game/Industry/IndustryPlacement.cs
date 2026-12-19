using UnityEngine;

namespace Tide
{
    internal static class BuildingGrid
    {
        internal const int Version = 43;
        internal const int CompactVersion = 50;
        internal const float Cell = 2f;

        internal static int Cells(float radius) => Mathf.Max(1, Mathf.RoundToInt(2 * radius / Cell));

        internal static float DepositRadius(DepositKind kind) => kind == DepositKind.Mass ? Cell : 1.5f * Cell;

        internal static void SizeBuildings(System.Collections.Generic.IEnumerable<Spec> specs, int replayVersion)
        {
            bool compact = replayVersion >= CompactVersion;
            foreach (var spec in specs)
            {
                if (!spec.Building) continue;
                spec.Radius = spec.Role switch
                {
                    Role.Extractor => DepositRadius(DepositKind.Mass),
                    Role.Hydro => DepositRadius(DepositKind.Hydro),
                    Role.Factory => 2 * Cell,
                    Role.MassStorage or Role.EnergyStorage when compact => Cell,
                    Role.Generator when compact => spec.Tier == 1 ? Cell : 2 * Cell,
                    Role.Fabricator when compact && spec.Tier == 3 => 2 * Cell,
                    _ => Cells(spec.Radius) * (.5f * Cell)
                };
            }
        }

        internal static Vector2 Center(Vector2 p, float radius, float mapSize = float.PositiveInfinity)
        {
            float Axis(float value)
            {
                float snapped = Mathf.Floor((value - radius) / Cell + .5f) * Cell + radius;
                return value <= mapSize && snapped > mapSize ? snapped - Cell : snapped;
            }
            return new Vector2(Axis(p.x), Axis(p.y));
        }
    }

    public partial class World
    {
        readonly bool reserveLanes;
        readonly bool reserveBuildOrders;

        internal bool PlansOverlap(Spec a, Vector2 first, Spec b, Vector2 second)
        {
            Vector2 delta = first - second;
            float width = SiteSpacing(a, b) - .08f;
            return Mathf.Abs(delta.x) < width && Mathf.Abs(delta.y) < width
                && (a.Building || b.Building || delta.sqrMagnitude < width * width);
        }

        internal bool ConflictsWithBuild(int player, Spec spec, Vector2 point, Order editing = null)
        {
            if (!reserveBuildOrders) return false;
            foreach (var unit in Units)
            {
                if (unit.Dead || unit.Orders.Count == 0 || !Allies(player, unit.Owner)) continue;
                foreach (var order in unit.Orders)
                {
                    if (order == editing || order.Kind != ActionKind.Build ||
                        (order.Target != 0 && Get(order.Target) == null)) continue;
                    if (Specs.TryGetValue(order.Text, out var other) && PlansOverlap(spec, point, other, order.Pos))
                        return true;
                }
            }
            return false;
        }

        internal float SiteRadius(Spec spec)
        {
            if (!reserveLanes || !spec.Building || spec.Role == Role.Wall) return spec.Radius;
            return spec.Radius + (IndustryDeposit(spec).HasValue ? 1 : 2) * BuildingGrid.Cell;
        }

        internal float SiteSpacing(Spec a, Spec b)
        {
            if (!a.Building || !b.Building || IndustryDeposit(a).HasValue && IndustryDeposit(b).HasValue)
                return a.Radius + b.Radius;
            return SiteRadius(a) + SiteRadius(b);
        }

        bool TrySnapIndustryEdge(Spec spec, Vector2 point, out Vector2 edge)
        {
            edge = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
            if (!spec.Building || spec.Role == Role.Wall)
                return false;
            float best = (edge - point).sqrMagnitude;
            bool matched = false;
            float neighborhood = spec.Radius + 22;
            foreach (var deposit in Map.Deposits)
            {
                Vector2 offset = point - deposit.Pos;
                if (offset.sqrMagnitude > neighborhood * neighborhood)
                    continue;
                Vector2 candidate = deposit.Pos + new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
                float distance = (candidate - point).sqrMagnitude;
                if (distance + .00001f >= best)
                    continue;
                edge = candidate;
                best = distance;
                matched = true;
            }
            return matched;
        }
    }
}
