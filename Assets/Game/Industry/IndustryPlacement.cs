using UnityEngine;

namespace Tide
{
    public partial class World
    {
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
