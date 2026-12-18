using UnityEngine;

namespace Tide
{
    internal static class BuildingGrid
    {
        internal const int Version = 43;
        internal const float Cell = 2f;

        internal static int Cells(float radius) => Mathf.Max(1, Mathf.RoundToInt(2 * radius / Cell));

        internal static float DepositRadius(DepositKind kind) => kind == DepositKind.Mass ? Cell : 1.5f * Cell;

        // Physical half-width used by foundations, models and collision.
        internal static void SizeBuildings(System.Collections.Generic.IEnumerable<Spec> specs)
        {
            foreach (var spec in specs)
            {
                if (!spec.Building) continue;
                spec.Radius = spec.Role switch
                {
                    Role.Extractor => DepositRadius(DepositKind.Mass),
                    Role.Hydro => DepositRadius(DepositKind.Hydro),
                    Role.Factory => 2 * Cell,
                    _ => Cells(spec.Radius) * (.5f * Cell)
                };
            }
        }

        // Snap the lower corner so odd and even widths share cell boundaries.
        // Break ties consistently to keep translated rows and templates intact.
        internal static Vector2 Center(Vector2 p, float radius, float mapSize = float.PositiveInfinity)
        {
            float Axis(float value)
            {
                float snapped = Mathf.Floor((value - radius) / Cell + .5f) * Cell + radius;
                // On the far map edge, keep the pivot inside on a whole cell.
                return value <= mapSize && snapped > mapSize ? snapped - Cell : snapped;
            }
            return new Vector2(Axis(p.x), Axis(p.y));
        }
    }

    public partial class World
    {
        readonly bool reserveLanes;

        // Each site contributes two cells to the lane, leaving room for a heavy tank.
        // Fixed deposits contribute one cell. Walls still form a continuous barrier.
        internal float SiteRadius(Spec spec)
        {
            if (!reserveLanes || !spec.Building || spec.Role == Role.Wall) return spec.Radius;
            return spec.Radius + (IndustryDeposit(spec).HasValue ? 1 : 2) * BuildingGrid.Cell;
        }

        internal float SiteSpacing(Spec a, Spec b)
        {
            // A passing unit only needs to clear the physical foundation. Two resource
            // sites may also be closer than usual on a map with fixed deposits.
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
