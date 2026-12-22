using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        sealed partial class Generator
        {
            static readonly Spec Extractor = new Spec { Building = true, Role = Role.Extractor, Radius = BuildingGrid.DepositRadius(DepositKind.Mass) };
            static readonly Spec Hydro = new Spec { Building = true, Role = Role.Hydro, Radius = BuildingGrid.DepositRadius(DepositKind.Hydro) };
            static readonly Spec Factory = new Spec { Building = true, Role = Role.Factory, Factory = Branch.Land, Radius = 4 };
            static readonly Spec Yard = new Spec { Building = true, Role = Role.Factory, Factory = Branch.Naval, Radius = 4 };

            static Vector2 Direction(float turns)
            {
                // A normalized point on a diamond avoids platform-specific trig in the seed stream.
                float t = (turns - Mathf.Floor(turns)) * 4;
                return new Vector2(Mathf.Abs(t - 2) - 1, 1 - Mathf.Abs(t <= 3 ? t - 1 : t - 5)).normalized;
            }

            bool NearBase(Vector2 p, float radius)
            {
                foreach (var q in bases)
                    if ((p - q).sqrMagnitude < radius * radius) return true;
                return false;
            }

            bool NearHarbor(Vector2 p)
            {
                foreach (var dock in map.Harbors)
                    if ((p - dock).sqrMagnitude < 100) return true;
                return false;
            }

            bool DepositAt(Vector2 p, DepositKind kind, float spacing, bool underwater = false)
            {
                p = map.DepositCenter(p, kind);
                Spec spec = kind == DepositKind.Mass ? Extractor : Hydro;
                bool Valid(Vector2 q) => (!underwater || (q - center).sqrMagnitude > 144) && map.Site(q, spec) && (map.Height(q) < 0) == underwater &&
                    !NearHarbor(q) && !map.DepositWithin(q, spacing);
                if (!Valid(p)) return false;
                Vector2 twin = Twin(p);
                if (Paired && ((p - twin).sqrMagnitude < spacing * spacing || !Valid(twin))) return false;
                map.Deposits.Add(new Deposit { Kind = kind, Pos = p });
                if (Paired) map.Deposits.Add(new Deposit { Kind = kind, Pos = twin });
                return true;
            }

            int OpeningCount => settings.MassSites switch
            {
                OpeningMass.Four => 4,
                OpeningMass.Five => 5,
                OpeningMass.Six => 6,
                _ when pad < 19 || settings.Resources == ResourceDensity.Scarce => 4,
                _ when settings.Resources == ResourceDensity.Abundant => 6,
                _ when nearbyResources && settings.Resources == ResourceDensity.Normal => 4,
                _ => 4 + Pick(0, 201, 2)
            };

            bool Opening(int i)
            {
                Vector2 p = homes[i];
                int count = OpeningCount;
                float rotation = Draw(0, 200);
                if (pad < 19)
                {
                    for (int j = 0; j < 4; j++)
                        if (!DepositAt(p + new Vector2((j & 1) == 0 ? -6 : 6, j < 2 ? -6 : 6), DepositKind.Mass, 5)) return false;
                    if (count >= 5 && !DepositAt(p + Vector2.left * 6, DepositKind.Mass, 5)) return false;
                    if (count >= 6 && !DepositAt(p + Vector2.right * 6, DepositKind.Mass, 5)) return false;
                    return DepositAt(p + new Vector2(0, 7), DepositKind.Hydro, 5);
                }
                // Keep the commander in place through the opening. The foundation radius
                // covers the extra distance introduced by snapping to the two-unit grid.
                float reach = nearbyResources ? Catalog.CommanderReach : pad;
                for (int j = 0; j < count; j++)
                {
                    float r = Mathf.Min(reach, pad * (.56f + .11f * Draw(j, 202)));
                    Vector2 offset = Direction(rotation + (float)j / count) * r;
                    if (!DepositAt(p + offset, DepositKind.Mass, 6)) return false;
                }
                float hydro = Mathf.Min(reach, pad - 3);
                return DepositAt(p + Direction(rotation + .5f / count) * hydro, DepositKind.Hydro, 6);
            }

            void Mark(ExpansionKind kind, Vector2 p)
            {
                map.Expansions.Add((kind, p));
                if (Paired) map.Expansions.Add((kind, Twin(p)));
            }

            bool Cluster(Vector2 p, ExpansionKind kind, int count, int salt)
            {
                int original = map.Deposits.Count;
                bool submerged = kind == ExpansionKind.Seabed;
                p = Grid(p);
                if (NearBase(p, Mathf.Min(45, pad + 14))) return false;
                float angle = Draw(salt, 204);
                for (int j = 0; j < count; j++)
                {
                    Vector2 q = count == 1 ? p : p + Direction(angle + j / (float)count) * 7;
                    if (DepositAt(q, DepositKind.Mass, 7, submerged)) continue;
                    map.Deposits.RemoveRange(original, map.Deposits.Count - original);
                    return false;
                }
                Mark(kind, p);
                return true;
            }

            int GroupSize => settings.Resources == ResourceDensity.Scarce ? 2 :
                settings.Resources == ResourceDensity.Abundant ? 4 : 3;

            bool PlaceOpenings()
            {
                for (int i = 0; i < homes.Count; i++)
                    if (!Opening(i)) return false;
                if (expansionRange > 0)
                    foreach (var p in nearby)
                        if (!Cluster(p, ExpansionKind.Safe, GroupSize, 0)) return false;
                return true;
            }

            void PlaceEconomy()
            {
                int group = GroupSize;
                if (offshore.HasValue) Cluster(offshore.Value, ExpansionKind.Offshore, group, 99);

                for (int i = 0; i < fronts.Count; i++)
                    Cluster(fronts[i], ExpansionKind.Exposed, group, i + 1);
                if (!map.OceanMap && size >= 300)
                {
                    Vector2 p = objective == center && Paired ? center + new Vector2(-12, 0) : objective;
                    Cluster(p, ExpansionKind.Contested, group, 100);
                }

                float richness = settings.Resources switch
                {
                    ResourceDensity.Scarce => .46f,
                    ResourceDensity.Rich => 1.45f,
                    ResourceDensity.Abundant => 2.1f,
                    _ => 1
                };
                int extra = Mathf.RoundToInt(Mathf.Clamp(size / 28 + 4 * bases.Count, 6, 170) * richness);
                int count = map.Deposits.Count;
                if (Seabed)
                {
                    int budget = Mathf.Max(2, extra / 6);
                    for (int i = 0; i < budget * 18 && map.Deposits.Count - count < budget; i++)
                        Cluster(Scatter(i, 210), ExpansionKind.Seabed, water > 45 ? 2 : 1, 200 + i);
                }
                for (int i = 0; i < extra * 8 && map.Deposits.Count - count < extra * .65f; i++)
                {
                    Vector2 p = Scatter(i, 212);
                    if (map.DepositWithin(p, Mathf.Min(75, size * .06f))) continue;
                    Cluster(p, ExpansionKind.Exposed, group, 300 + i);
                }
                float separation = Mathf.Clamp(size * .024f, 10, 35);
                for (int i = 0; i < extra * 30 && map.Deposits.Count - count < extra; i++)
                {
                    Vector2 p = Scatter(i, 214);
                    if (NearBase(p, pad + 13)) continue;
                    bool hydro = (map.Deposits.Count - count) / (Paired ? 2 : 1) % 10 == 9;
                    DepositAt(p, hydro ? DepositKind.Hydro : DepositKind.Mass, separation);
                }
            }

            Vector2 Scatter(int index, int stream) => new Vector2(.03f + .94f * Draw(index, stream),
                .03f + .94f * Draw(index, stream + 1)) * size;

            void PlaceReclaim()
            {
                if (settings.Reclaim == ReclaimDensity.None) return;
                float factor = settings.Reclaim switch
                {
                    ReclaimDensity.Low => .38f,
                    ReclaimDensity.High => 1.65f,
                    ReclaimDensity.Extreme => 2.6f,
                    _ => 1
                };
                SceneryStyle style = settings.Scenery;
                if (style == SceneryStyle.Automatic)
                    style = Climate switch
                    {
                        Biome.Tropical or Biome.Temperate => SceneryStyle.Forest,
                        Biome.Volcanic or Biome.Lunar => SceneryStyle.Boulders,
                        _ => Draw(0, 231) < .5f ? SceneryStyle.Ruins : SceneryStyle.Battlefield
                    };
                bool forest = style == SceneryStyle.Forest;
                // Every opening has an equal, reachable salvage cache clear of the build grid.
                if (pad >= 22)
                {
                    int pieces = Mathf.CeilToInt(factor * 2);
                    foreach (var p in homes)
                    {
                        int placed = 0;
                        for (int j = 0; j < 32 && placed < pieces; j++)
                        {
                            Vector2 q = p + Direction(j * .381966f) * (pad - 2);
                            if (map.DepositWithin(q, 6)) continue;
                            AddProp(map.Rocks, q);
                            placed++;
                        }
                    }
                }

                int budget = Mathf.RoundToInt(Mathf.Clamp(size * .65f, 60, 1400) * factor);
                int mass = 0;
                int target = budget * 15;
                // A visible salvage reward for controlling the central crossing or the remote island.
                if (size >= 300)
                {
                    Vector2? cache = map.OceanMap ? offshore : objective;
                    if (cache.HasValue && !NearBase(cache.Value, pad + 12))
                    {
                        Vector2 q = cache.Value;
                        if (Paired && !map.OceanMap) q += Vector2.up * 14;
                        if (map.Site(q, Factory) && !map.DepositWithin(q, 6))
                        {
                            AddProp(map.Ruins, q);
                            mass += 180 * (Paired ? 2 : 1);
                        }
                    }
                }
                bool woodland = geological && forest;
                var trunks = woodland ? new HashSet<Vector2Int>() : null;
                for (int i = 0; i < budget * 10 && mass < target; i++)
                {
                    Vector2 p = Scatter(i, 240);
                    if (style == SceneryStyle.Battlefield && i % 2 == 0 && map.Expansions.Count > 0)
                        p = map.Expansions[i / 2 % map.Expansions.Count].Center;
                    if (map.Height(p) < .2f || NearBase(p, pad + 14)) continue;
                    // Favor sheltered, damp lowlands. Spend the original reclaim budget
                    // on compact groves, leaving the passes and resource pads readable.
                    if (woodland && (map.Height(p) > 39 || Draw(i, 246) < .38f * Smooth(3, 16, map.Height(p)))) continue;
                    int cluster = woodland ? 58 : forest ? 18 : style == SceneryStyle.Boulders ? 7 : 4;
                    for (int j = 0; j < cluster && mass < target; j++)
                    {
                        int id = i * cluster + j;
                        float r = woodland ? Mathf.Sqrt(Draw(id, 242)) * (8 + 6 * Draw(i, 248))
                            : Draw(id, 242) * Mathf.Clamp(size * .035f, 12, 58);
                        Vector2 q = p + Direction(Draw(id, 243)) * r;
                        if (!map.Fits(q, 4) || map.Height(q) < .3f || NearBase(q, pad + 10) ||
                            map.DepositWithin(q, 7) || !map.Pass(q, Layer.Land, 1.3f)) continue;
                        if (woodland)
                        {
                            int cell = Mathf.RoundToInt(q.y / step) * n + Mathf.RoundToInt(q.x / step);
                            if (land[cell] > .68f || map.Height(q) > 40) continue;
                            Vector2Int key = Vector2Int.RoundToInt(q / 1.85f);
                            if (!trunks.Add(key)) continue;
                            if (Paired) trunks.Add(Vector2Int.RoundToInt(Twin(q) / 1.85f));
                        }
                        float choice = Draw(id, 244);
                        bool wreck = style switch
                        {
                            SceneryStyle.Ruins => choice < .48f,
                            SceneryStyle.Battlefield => choice < .78f,
                            _ => choice < (woodland ? .011f : .018f)
                        };
                        bool tree = forest && choice > (woodland ? .075f : .11f);
                        AddProp(wreck ? map.Ruins : tree ? map.Trees : map.Rocks, q);
                        mass += (wreck ? 180 : tree ? 3 : 24) * (Paired ? 2 : 1);
                    }
                }
            }

            void AddProp(List<Vector2> props, Vector2 p)
            {
                p = new Vector2(Mathf.Round(p.x * 16), Mathf.Round(p.y * 16)) / 16;
                props.Add(p);
                if (Paired && (p - Twin(p)).sqrMagnitude > 1) props.Add(Twin(p));
            }
        }
    }
}
