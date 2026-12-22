using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            bool Route(Vector2 a, Vector2 b, Layer layer, float radius)
            {
                if (!map.Pass(a, layer, radius) || !map.Pass(b, layer, radius)) return false;
                if ((a - b).sqrMagnitude < .01f) return true;
                map.Path(a, b, layer, radius, path);
                return path.Count > 0 && (path[path.Count - 1] - b).sqrMagnitude < .01f;
            }

            bool CheckRoutes()
            {
                // Use the same clearance, connectivity and partial-path rules as moving units.
                if (!map.OceanMap)
                {
                    float shortest = float.MaxValue, longest = 0;
                    foreach (var p in bases)
                    {
                        if (!Route(p, objective, Layer.Land, 2)) return false;
                        if (!geological || size < 300) continue;
                        if (!Route(p, objective, Layer.Land, 6.8f)) return false;
                        if (Paired || bases.Count != 2 || attempt == 3) continue;
                        float distance = 0;
                        Vector2 previous = p;
                        foreach (var point in path)
                        {
                            distance += Vector2.Distance(previous, point);
                            previous = point;
                        }
                        shortest = Mathf.Min(shortest, distance);
                        longest = Mathf.Max(longest, distance);
                    }
                    // Equally fast heavies should contest the same mine within
                    // a quarter of one another's travel time on asymmetric duels.
                    if (longest > shortest * 1.25f) return false;
                }
                else
                {
                    if (!map.Pass(center, Layer.Naval, 3)) return false;
                    foreach (var p in homes)
                    {
                        if (!FindHarbor(p, out var dock)) return false;
                        if (Paired && (!map.Site(Twin(dock), Yard) || !Route(Twin(dock), center, Layer.Naval, 3))) return false;
                        map.Harbors.Add(dock);
                        if (Paired) map.Harbors.Add(Twin(dock));
                    }
                }
                if (expansionRange == 0) return true;
                for (int i = 0; i < homes.Count; i++)
                {
                    Vector2 p = homes[i], q = nearby[i];
                    if (Mathf.Abs(Vector2.Distance(p, q) - expansionRange) > 1.5f ||
                        !map.SegmentPass(p, q, Layer.Land, 2)) return false;
                }
                return true;
            }

            bool FindHarbor(Vector2 p, out Vector2 dock)
            {
                if (attempt == 3 && size <= 200)
                {
                    // Two berths per row on each bank of the central channel.
                    bool outer = Mathf.Abs(p.x - center.x) > size * .3f;
                    if (Symmetry == MapSymmetry.Rotational && p.x > center.x) outer = !outer;
                    dock = Grid(new Vector2(center.x + Mathf.Sign(p.x - center.x) * size * .04f,
                        p.y + (outer ? -1 : 1) * size * .06f));
                    return map.Site(dock, Yard) && !map.DepositWithin(dock, 10) &&
                        Route(dock, center, Layer.Naval, 3);
                }
                float stride = Mathf.Max(6, step * 2);
                Vector2 axis = (center - p).normalized;
                Vector2 side = new Vector2(-axis.y, axis.x);
                for (float distance = pad + 6; distance < size * .78f; distance += stride)
                    for (int j = 0; j < 16; j++)
                    {
                        Vector2 d = Direction(j * .0625f);
                        dock = Grid(p + (axis * d.x + side * d.y) * distance);
                        if (!map.Site(dock, Yard) || map.DepositWithin(dock, 10)) continue;
                        if (NearHarbor(dock) || Paired && (dock - Twin(dock)).sqrMagnitude < 100) continue;
                        if (Route(dock, center, Layer.Naval, 3)) return true;
                    }
                dock = default;
                return false;
            }

            bool CheckStarts()
            {
                int cache = -1;
                foreach (var p in bases)
                {
                    if (!map.Site(p, Factory)) return false;
                    int mass = 0, hydro = 0;
                    foreach (var d in map.Deposits)
                    {
                        Vector2 delta = p - d.Pos;
                        if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) <
                            Factory.Radius + BuildingGrid.DepositRadius(d.Kind)) return false;
                        if (delta.sqrMagnitude > Mathf.Max(90, pad * pad + 4)) continue;
                        if (d.Kind == DepositKind.Mass) mass++;
                        else hydro++;
                    }
                    if (mass < OpeningCount || hydro < 1) return false;
                    if (pad < 22 || settings.Reclaim == ReclaimDensity.None) continue;
                    int salvage = 0;
                    foreach (var rock in map.Rocks)
                        if ((rock - p).sqrMagnitude < pad * pad && map.SegmentPass(p, rock, Layer.Land, 1.3f)) salvage++;
                    if (salvage == 0 || cache >= 0 && cache != salvage) return false;
                    cache = salvage;
                }
                return true;
            }
        }
    }
}
