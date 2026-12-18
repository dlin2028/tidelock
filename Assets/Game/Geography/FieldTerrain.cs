using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        const float Diagonal = .70710678f;

        static readonly MapKind[] ProceduralKinds =
        {
            MapKind.Estuary, MapKind.Islands, MapKind.Strait, MapKind.Highlands,
            MapKind.Frontier, MapKind.Delta, MapKind.Archipelago, MapKind.Asymmetric
        };

        static readonly Vector2[] IslandCenters =
        {
            new Vector2(.24f, .23f), new Vector2(.76f, .77f),
            new Vector2(.25f, .73f), new Vector2(.75f, .27f),
            new Vector2(.50f, .51f), new Vector2(.50f, .19f),
            new Vector2(.50f, .81f), new Vector2(.19f, .48f), new Vector2(.81f, .52f)
        };

        static readonly Vector2[] InlandSpawns =
        {
            new Vector2(.23f, .27f), new Vector2(.77f, .73f),
            new Vector2(.25f, .75f), new Vector2(.75f, .25f),
            new Vector2(.25f, .48f), new Vector2(.75f, .52f),
            new Vector2(.47f, .2f), new Vector2(.53f, .8f),
            new Vector2(.1f, .53f), new Vector2(.9f, .47f),
            new Vector2(.48f, .43f), new Vector2(.52f, .57f),
            new Vector2(.12f, .13f), new Vector2(.88f, .87f),
            new Vector2(.12f, .89f), new Vector2(.88f, .11f)
        };

        static readonly Vector2[] BankSpawns =
        {
            new Vector2(-.174f, -.045f), new Vector2(.174f, .045f),
            new Vector2(-.165f, .213f), new Vector2(.165f, -.213f),
            new Vector2(-.161f, -.249f), new Vector2(.161f, .249f),
            new Vector2(-.371f, .015f), new Vector2(.371f, -.015f),
            new Vector2(-.336f, .209f), new Vector2(.336f, -.209f),
            new Vector2(-.331f, -.221f), new Vector2(.331f, .221f),
            new Vector2(-.137f, .397f), new Vector2(.137f, -.397f),
            new Vector2(-.137f, -.424f), new Vector2(.137f, .424f)
        };

        float Terrain(float x, float z)
        {
            if (Planet) return PlanetTerrain(x, z);
            float a = (x - z) * Diagonal, b = (x + z - 1) * Diagonal;
            float n = Fractal(x, z);
            float edge = Noise(x * 17 + 4.2f, z * 17 + 1.4f, 960) - .5f;
            float phase = Scatter(378, 22) * 2 - 1;
            switch (kind)
            {
                case MapKind.Islands:
                case MapKind.Archipelago:
                    return IslandTerrain(x, z, n, edge);
                case MapKind.Strait:
                {
                    float offset = a - .033f * Mathf.Sin(7 * b + phase) - .026f * Mathf.Sin(18 * b);
                    float bank = Mathf.Abs(offset) - (.062f + .018f * Mathf.Cos(b * 9));
                    float h = Shore(bank + edge * .012f, -19, 4 + Upland(n, bank, 36));
                    return Ford(h, b, -.37f, .018f, bank);
                }
                case MapKind.Delta:
                {
                    float center = a - .025f * Mathf.Sin(13 * b + phase);
                    float fork = Smooth(-.24f, .4f, b);
                    float channel = Mathf.Abs(center) - .031f;
                    channel = Mathf.Min(channel, Mathf.Abs(center - .13f * fork) - .021f);
                    channel = Mathf.Min(channel, Mathf.Abs(center + .20f * fork) - .024f);
                    float h = Shore(channel + edge * .011f, -11 - 4 * fork, 2.2f + Upland(n, channel, 17));
                    h = Ford(h, b, -.19f, .018f, channel);
                    return Ford(h, b, .18f, .018f, channel);
                }
                case MapKind.Team:
                {
                    float offset = a - .016f * Mathf.Sin(12 * b);
                    float bank = Mathf.Abs(offset) - .056f;
                    float h = Shore(bank + edge * .013f, -11, 3.8f + Upland(n, bank, 24));
                    h = Ford(h, b, -.265f, .026f, bank);
                    h = Ford(h, b, 0, .024f, bank);
                    return Ford(h, b, .265f, .026f, bank);
                }
                case MapKind.Highlands:
                {
                    float lake = (new Vector2(x - .46f, (z - .48f) * 1.6f)).magnitude - .12f;
                    float ridge = Mathf.Abs(Mathf.Sin((a + .064f * Mathf.Sin(14 * b)) * 14.5f));
                    float highland = 3.5f + 17 * ridge * ridge * ridge + 42 * Mathf.Max(0, n + .03f);
                    return Shore(lake + edge * .023f, -9, highland);
                }
                case MapKind.Desert:
                {
                    float oasis = (new Vector2((x - .62f) * 1.25f, z - .34f)).magnitude - .082f;
                    float mesa = Smooth(.04f, .26f, n + .15f * Mathf.Sin(9 * a + 3 * b));
                    return Shore(oasis + edge * .008f, -6, 2.5f + 14 * mesa + 2 * n + 2 * Mathf.Sin(29 * a + 2 * Mathf.Sin(15 * b)));
                }
                case MapKind.Scarcity:
                {
                    float gorge = Mathf.Abs(a + .032f * Mathf.Sin(12 * b + phase)) - .022f;
                    float h = Shore(gorge + .012f * edge, -10, 3 + Upland(n, gorge, 35));
                    return Ford(h, b, 0, .024f, gorge);
                }
                case MapKind.Frontier:
                {
                    float lake = new Vector2((x - .38f) * 1.4f, z - .70f).magnitude - .16f;
                    float valley = 1 - Smooth(.04f, .21f, Mathf.Abs(a + .15f * Mathf.Sin(9.0f * b)));
                    return Shore(lake + .025f * edge, -14, 3 + Mathf.Max(0, n + .17f - valley * .08f) * 57);
                }
                case MapKind.Bounty:
                {
                    float coast = Mathf.Min(.82f - x - .05f * Mathf.Sin(13 * z), z - .089f - .026f * Mathf.Cos(11 * x));
                    return Shore(coast + .014f * edge, -10, 2.8f + 9 * (n + .20f));
                }
                case MapKind.Survival:
                {
                    float bend = new Vector2((x - .48f) * 1.23f, (z - .91f) * .74f).magnitude;
                    float channel = Mathf.Abs(bend - .29f) - .043f;
                    float h = Shore(channel + .015f * edge, -16, 3.2f + Upland(n, channel, 29));
                    return Ford(h, x - .5f, .03f, .031f, channel);
                }
                case MapKind.Asymmetric:
                {
                    float cove = new Vector2((x - .22f) * .72f, (z - .76f) * 1.27f).magnitude - .214f;
                    float upland = 2.8f + Upland(n + .17f * Smooth(.3f, .9f, x), cove, 37);
                    return Shore(cove + .02f * edge, -17, upland);
                }
                default:
                {
                    float center = .031f * Mathf.Sin(11.2f * b + phase * .5f) + .011f * Mathf.Sin(23 * b + 1);
                    float broaden = Smooth(-.22f, .51f, b);
                    float bay = 1 - Smooth(0, .18f, Mathf.Abs(b - .047f));
                    float channel = Mathf.Abs(a - center) - (.033f + .052f * broaden + .024f * bay);
                    float reed = .010f * edge + .007f * Mathf.Cos(38 * b + 8 * a);
                    float rock = Smooth(.082f, .28f, Mathf.Abs(a)) * (6 + 8 * Mathf.Sin(7 * b + 2) * Mathf.Sin(7 * b + 2));
                    float h = Shore(channel + reed, -(8.5f + 8 * broaden), 2.75f + Upland(n, channel, 48) + rock);
                    h = Ford(h, b + .032f * a, -.205f, .019f, channel);
                    return Ford(h, b - .070f * a, .169f, .016f, channel);
                }
            }
        }

        float IslandTerrain(float x, float z, float n, float edge)
        {
            bool archipelago = kind == MapKind.Archipelago;
            float coast = float.NegativeInfinity;
            Vector2 p = new Vector2(x, z);
            for (int i = 0, count = archipelago ? IslandCenters.Length : 5; i < count; i++)
            {
                Vector2 delta = p - IslandCenters[i];
                delta.y *= i % 2 == 0 ? 1.04f : .87f;
                float radius = i < 4 ? (archipelago ? .103f : .159f) : i == 4 ? .074f : .061f;
                radius += .018f * (Scatter(i, 818) - .5f);
                coast = Mathf.Max(coast, radius - delta.magnitude);
            }
            return Shore(coast + .032f * edge, archipelago ? -18 : -20, 3.4f + Upland(n + .08f, coast, 42));
        }

        static float Shore(float bank, float bed, float land)
        {
            return bank < 0
                ? Mathf.Lerp(0, bed, Smooth(0, .042f, -bank))
                : Mathf.Lerp(0, land, Smooth(0, .031f, bank));
        }

        static float Upland(float noise, float bank, float scale)
            => noise * 2 + scale * Smooth(.027f, .17f, bank) * Mathf.Max(0, noise + .21f);

        float Ford(float h, float along, float center, float width, float bank)
        {
            float ramp = 1 - Smooth(width * .73f, width * 1.85f, Mathf.Abs(along - center));
            float shelf = -.38f + 3.1f * Smooth(-.024f, .05f, bank);
            // Only the crest needs to be dry. Keep the adjacent shallows
            // submerged and retain the full ford width for formations.
            if (StrategicFords)
                shelf += .42f * (1 - Smooth(2.55f * spacing, 4 * spacing, Mathf.Abs(along - center) * Size));
            return Mathf.Max(h, Mathf.Lerp(-28, shelf, ramp));
        }

        int[] ArrangeSpawns(Seat[] seats)
        {
            var order = new int[occupiedStarts.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            if ((!Clustered && kind != MapKind.Team) || seats == null || seats.Length < 2) return order;

            var teams = new SortedDictionary<int, List<int>>();
            var assigned = new bool[order.Length];
            foreach (Seat seat in seats)
            {
                if (seat == null || (uint)seat.Spawn >= order.Length || assigned[seat.Spawn]) continue;
                if (!teams.TryGetValue(seat.Team, out var group)) teams.Add(seat.Team, group = new List<int>());
                group.Add(seat.Spawn);
                assigned[seat.Spawn] = true;
            }

            if (Clustered) return ClusterSpawns(teams, assigned);

            var banks = new[] { new List<int>(8), new List<int>(8) };
            foreach (List<int> group in teams.Values)
            {
                group.Sort();
                int bank = banks[0].Count <= banks[1].Count ? 0 : 1;
                foreach (int spawn in group)
                {
                    if (banks[bank].Count == 8) bank ^= 1;
                    banks[bank].Add(spawn);
                }
            }

            int unused = 0;
            for (int i = 0; i < order.Length; i++)
            {
                List<int> bank = banks[i & 1];
                if (i / 2 < bank.Count) order[i] = bank[i / 2];
                else
                {
                    while (assigned[unused]) unused++;
                    order[i] = unused++;
                }
            }
            return order;
        }

        Vector2[] MakeStarts(Vector2[] authored, int[] spawnOrder)
        {
            var starts = new Vector2[16];
            float margin = Mathf.Min(55, Size * .22f), minSpacing = Mathf.Min(92, Size * .19f);
            for (int i = 0; i < starts.Length; i++)
            {
                int spawn = spawnOrder[i];
                if (authored != null && spawn < authored.Length && OnMap(authored[spawn]))
                {
                    starts[spawn] = authored[spawn];
                    continue;
                }
                Vector2 ideal = PreferredStart(i) * Size;
                bool mirrored = symmetric && occupiedStarts[spawn] && occupiedStarts[spawnOrder[i ^ 1]];
                if (mirrored && (i & 1) == 1)
                {
                    starts[spawn] = new Vector2(Size, Size) - starts[spawnOrder[i - 1]];
                    continue;
                }
                Vector2 best = Clamp(ideal);
                float score = float.PositiveInfinity;
                int density = 21;
                for (int v = -1; v < density; v++)
                for (int u = -1; u < density; u++)
                {
                    Vector2 p = u < 0 || v < 0 ? new Vector2(Mathf.Clamp(ideal.x, margin, Size - margin),
                        Mathf.Clamp(ideal.y, margin, Size - margin)) : new Vector2(
                        Mathf.Lerp(margin, Size - margin, u / (density - 1f)),
                        Mathf.Lerp(margin, Size - margin, v / (density - 1f)));
                    float h = Height(p);
                    float cost = (p - ideal).sqrMagnitude + (h < .5f ? Size * Size * .24f : 0);
                    cost += 70 * Mathf.Max(0, h - 9);
                    if (kind == MapKind.Team && Mathf.Sign(p.x - p.y) != Mathf.Sign(ideal.x - ideal.y))
                        cost += Size * Size;
                    for (int j = 0; j < i; j++)
                    {
                        int other = spawnOrder[j];
                        if (!occupiedStarts[other]) continue;
                        float shortage = Mathf.Max(0, minSpacing - Vector2.Distance(p, starts[other]));
                        cost += 25 * shortage * shortage;
                        if (mirrored)
                        {
                            float mirroredShortage = Mathf.Max(0, minSpacing - (new Vector2(Size, Size) - p - starts[other]).magnitude);
                            cost += 25 * mirroredShortage * mirroredShortage;
                        }
                    }
                    if (cost >= score) continue;
                    best = p;
                    score = cost;
                    if (cost <= 0) break;
                }
                starts[spawn] = best;
            }
            return starts;
        }

        Vector2 PreferredStart(int index)
        {
            if (kind == MapKind.Estuary || kind == MapKind.Delta || kind == MapKind.Team
                || kind == MapKind.Strait || kind == MapKind.Scarcity)
            {
                Vector2 bank = BankSpawns[index];
                // Leave the two contested riverbanks open for forward bases.
                if (strategicEstuary && index < 2) bank.x *= 1.65f;
                return new Vector2(.5f + (bank.y + bank.x) * Diagonal, .5f + (bank.y - bank.x) * Diagonal);
            }
            if ((kind == MapKind.Islands || kind == MapKind.Archipelago) && index < IslandCenters.Length)
                return IslandCenters[index];
            return InlandSpawns[index];
        }

        void GradeStartingAreas()
        {
            // Keep small planetary landing pads clear of channels and mountain paths.
            float inner = Mathf.Min(Size * (Planet ? .082f : .175f), 34) + spacing * 1.43f;
            float outer = inner + (strategicEstuary ? 38 : Mathf.Min(Size * (Planet ? .036f : .105f), 22));
            for (int i = 0; i < Starts.Length; i++)
            {
                if (!occupiedStarts[i]) continue;
                Vector2 p = Starts[i];
                // Inland starts sit well above sea level. Grade the pad to the
                // surrounding upland so the approaches do not form a circular cliff.
                float pad = strategicEstuary ? Mathf.Max(2.4f, Height(p)) : 2.4f;
                int minX = Mathf.Max(0, Mathf.FloorToInt((p.x - outer) / spacing));
                int minZ = Mathf.Max(0, Mathf.FloorToInt((p.y - outer) / spacing));
                int maxX = Mathf.Min(samples - 1, Mathf.CeilToInt((p.x + outer) / spacing));
                int maxZ = Mathf.Min(samples - 1, Mathf.CeilToInt((p.y + outer) / spacing));
                for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                {
                    float d = (p - new Vector2(x * spacing, z * spacing)).magnitude;
                    int index = z * samples + x;
                    heights[index] = Mathf.Lerp(pad, heights[index], Smooth(inner, outer, d));
                }
            }
        }

        void GenerateDeposits(int[] spawnOrder)
        {
            var extractor = new Spec { Building = true, Radius = BuildingGrid.DepositRadius(DepositKind.Mass), Role = Role.Extractor };
            var plant = new Spec { Building = true, Radius = BuildingGrid.DepositRadius(DepositKind.Hydro), Role = Role.Hydro };
            float local = Planet ? Mathf.Clamp(Size / 395f, .38f, 1) : Mathf.Min(1, Size / 265f);
            for (int i = 0; i < Starts.Length; i++)
            {
                int spawn = spawnOrder[i];
                if (!occupiedStarts[spawn]) continue;
                int opposite = spawnOrder[i ^ 1];
                bool paired = symmetric && occupiedStarts[opposite]
                    && (Starts[spawn] + Starts[opposite] - new Vector2(Size, Size)).sqrMagnitude < .01f;
                if (paired && (i & 1) == 1) continue;
                float rotation = Scatter(symmetric ? i / 2 : i, 34) * Mathf.PI * 2;
                if (symmetric && (i & 1) == 1) rotation += Mathf.PI;
                int mass = kind == MapKind.Scarcity ? 4 : 5;
                for (int j = 0; j < mass; j++)
                {
                    float angle = rotation + j * Mathf.PI * 2 / mass;
                    float range = local * (j == 0 ? 14 : 21 + (j & 1) * 4);
                    PlaceLocalDeposit(Starts[spawn], angle, range, DepositKind.Mass, extractor, paired);
                }
                PlaceLocalDeposit(Starts[spawn], rotation + .7f, 31 * local, DepositKind.Hydro, plant, paired);
            }

            if (strategicEstuary) CrossingResources(extractor);

            int extras = Mathf.Clamp(Mathf.RoundToInt(Size / 17), 14, 136);
            if (kind == MapKind.Scarcity) extras /= 3;
            if (kind == MapKind.Bounty) extras *= 2;
            if (NavalChart) NavalExpansions(extractor);
            int placed = 0;
            for (int i = 0; i < extras * 35 && placed < extras; i++)
            {
                Vector2 point = ScatteredPoint(i, 812, .047f);
                if (i % 5 == 0) point = Vector2.Lerp(point, new Vector2(Size * .5f, Size * .5f), .58f);
                bool hydro = (symmetric ? placed / 2 : placed) % 8 == 7;
                var deposit = hydro ? DepositKind.Hydro : DepositKind.Mass;
                point = DepositCenter(point, deposit);
                if (NearStart(point, 44)) continue;
                Spec spec = hydro ? plant : extractor;
                float separation = Mathf.Lerp(14, 29, Smooth(250, 800, Size));
                if (!Site(point, spec) || DepositWithin(point, separation)) continue;
                Vector2 other = DepositCenter(new Vector2(Size, Size) - point, deposit);
                if (symmetric && (NearStart(other, 44) || !Site(other, spec) || DepositWithin(other, separation)
                    || (point - other).sqrMagnitude < separation * separation)) continue;
                Deposits.Add(new Deposit { Pos = point, Kind = deposit });
                placed++;
                if (!symmetric) continue;
                Deposits.Add(new Deposit { Pos = other, Kind = deposit });
                placed++;
            }
        }

        // A pair of buildable expansion sites on either bank of each ford.
        // Preserve rotational pairs in ranked games, including the resource layout.
        internal readonly List<Vector2> Bridgeheads = new();

        void CrossingResources(Spec extractor)
        {
            var offsets = new[] { Vector2.zero, new Vector2(10, 10), new Vector2(-10, -10) };
            foreach (int sign in new[] { -1, 1 })
            {
                float along = symmetric ? sign * .187f : sign < 0 ? -.205f : .169f;
                for (int i = 0; i < 28; i++)
                {
                    float across = .15f + .009f * (i % 7);
                    float shift = (i / 7 - 1) * .014f;
                    Vector2 a = new Vector2(.5f + (along + shift + across) * Diagonal,
                        .5f + (along + shift - across) * Diagonal) * Size;
                    Vector2 b = symmetric ? Vector2.one * Size - a : a + new Vector2(-1, 1) * (2 * across * Diagonal * Size);
                    a = DepositCenter(a, DepositKind.Mass);
                    b = DepositCenter(b, DepositKind.Mass);
                    if (!Clear(a) || !Clear(b)) continue;
                    Bridgeheads.Add(a);
                    Bridgeheads.Add(b);
                    foreach (Vector2 center in new[] { a, b })
                        foreach (var offset in offsets)
                            Deposits.Add(new Deposit { Pos = center + offset, Kind = DepositKind.Mass });
                    break;
                }
            }

            bool Clear(Vector2 center)
            {
                if (NearStart(center, 60) || DepositWithin(center, 38)) return false;
                foreach (var offset in offsets)
                    if (!Site(center + offset, extractor)) return false;
                return true;
            }
        }

        void PlaceLocalDeposit(Vector2 start, float angle, float range, DepositKind kind, Spec spec, bool mirror)
        {
            for (int i = 0; i < 32; i++)
            {
                float r = range + ((i / 8 + 1) / 2) * (i / 8 % 2 == 1 ? -4 : 4);
                float a = angle + ((i + 1) / 2) * (i % 2 == 1 ? -.19f : .19f);
                Vector2 point = start + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                point = DepositCenter(point, kind);
                if (!Site(point, spec) || DepositWithin(point, 8)) continue;
                Vector2 other = DepositCenter(new Vector2(Size, Size) - point, kind);
                if (mirror && ((point - other).sqrMagnitude < 64 || !Site(other, spec) || DepositWithin(other, 8))) continue;
                Deposits.Add(new Deposit { Pos = point, Kind = kind });
                if (mirror) Deposits.Add(new Deposit { Pos = other, Kind = kind });
                return;
            }
        }

        bool DepositWithin(Vector2 point, float r)
        {
            foreach (Deposit d in Deposits)
                if ((d.Pos - point).sqrMagnitude < r * r) return true;
            return false;
        }

        bool NearStart(Vector2 point, float r)
        {
            for (int i = 0; i < occupiedStarts.Length; i++)
                if (occupiedStarts[i] && (Starts[i] - point).sqrMagnitude < r * r) return true;
            return false;
        }

        void MakeScenery(CustomMap custom, int[] spawnOrder)
        {
            int density = Mathf.Clamp(Mathf.RoundToInt(Size * .81f), 110, 1500);
            bool barren = kind is MapKind.Ares or MapKind.Nix or MapKind.Umbra;
            int trees = barren ? 0 : kind == MapKind.Desert ? density / 12 : kind == MapKind.Viridia ? density * 2 : density;
            MakeProps(custom?.Trees, Trees, trees, 438, 1, 2.8f, true);
            if (custom?.Trees == null && kind != MapKind.Desert && !barren)
            {
                for (int seat = 0; seat < Starts.Length; seat++)
                {
                    int spawn = spawnOrder[seat];
                    if (!occupiedStarts[spawn]) continue;
                    for (int grove = 0; grove < 9; grove++)
                    {
                        float a = grove * 2.4f + (seat % 2) * Mathf.PI;
                        var center = Starts[spawn] + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (34 + Scatter(grove, 721) * 6);
                        for (int tree = 0; tree < 13; tree++)
                        {
                            float angle = Scatter(tree, 471 + grove) * 6.28f + (seat % 2) * Mathf.PI;
                            Vector2 p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Scatter(tree, 871 + grove) * 7.4f);
                            if (Fits(p, 2) && Height(p) > .75f && !NearStart(p, 32) && !DepositWithin(p, 4)) Trees.Add(p);
                        }
                    }
                }
            }
            MakeProps(custom?.Rocks, Rocks, barren ? density / 2 : density / 3, 613, .3f, 3.8f, false);
            int ruins = kind == MapKind.Frontier ? density / 7 : kind == MapKind.Survival ? density / 13 : density / 24;
            MakeProps(custom?.Ruins, Ruins, ruins, 189, -1, 6, false);
        }

        void MakeProps(Vector2[] authored, List<Vector2> points, int target, int salt,
            float lowest, float clearance, bool grove)
        {
            if (authored != null)
            {
                foreach (Vector2 p in authored)
                    if (OnMap(p)) points.Add(p);
                return;
            }
            Vector2 cluster = Vector2.zero;
            for (int i = 0; i < target * 12 && points.Count < target; i++)
            {
                if (i % 14 == 0) cluster = ScatteredPoint(i, salt, .027f);
                float angle = Scatter(i, salt + 8) * Mathf.PI * 2;
                float range = Mathf.Sqrt(Scatter(i, salt + 1)) * Mathf.Clamp(Size * .071f, 18, 140);
                Vector2 p = grove ? cluster + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * range
                    : ScatteredPoint(i, salt, .023f);
                if (!Fits(p, 2) || Height(p) < lowest || NearStart(p, 36) || DepositWithin(p, clearance)) continue;
                Vector2 other = new Vector2(Size, Size) - p;
                if (symmetric && (NearStart(other, 36) || DepositWithin(other, clearance))) continue;
                points.Add(p);
                if (symmetric) points.Add(other);
            }
        }

        float Fractal(float x, float z)
        {
            return (Noise(x * 5 + 2.1f, z * 5 + 6.3f, 11) - .5f) * .64f
                 + (Noise(x * 12 + 4.3f, z * 12 + 7.1f, 29) - .5f) * .26f
                 + (Noise(x * 32 + 8.7f, z * 32 + 1.2f, 65) - .5f) * .10f;
        }

        float Noise(float x, float z, int salt)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float u = Smooth(0, 1, x - ix), v = Smooth(0, 1, z - iz);
            return Mathf.Lerp(Mathf.Lerp(Scatter(ix + salt, iz), Scatter(ix + salt + 1, iz), u),
                Mathf.Lerp(Scatter(ix + salt, iz + 1), Scatter(ix + salt + 1, iz + 1), u), v);
        }

        Vector2 ScatteredPoint(int i, int salt, float inset)
            => Size * new Vector2(Mathf.Lerp(inset, 1 - inset, Scatter(i, salt)), Mathf.Lerp(inset, 1 - inset, Scatter(i, salt + 1)));

        float Scatter(int i, int salt) => (Hash(seed, i, salt) >> 8) * (1f / 16777216f);

        static uint Hash(int seed, int a, int b)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9e3779b9u ^ (uint)a * 0x632be59bu ^ (uint)b * 0x85157af5u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }

        static float Smooth(float a, float b, float value)
        {
            float t = Mathf.Clamp01((value - a) / (b - a));
            return t * t * (3 - 2 * t);
        }
    }
}
