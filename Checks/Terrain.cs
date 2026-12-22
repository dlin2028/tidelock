using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Terrain
    {
        public static void Run()
        {
            MountainPass();
            HillFire();
            WaterMovement();
            IslandLogistics();
            MapPresets();
            ChartCatalog();
            ReliefLighting();
            CompetitiveStarts();
            GeneratedMaps();
            MissionMaps();
            AuthoredMaps();
            CommunityCharts();
        }

        static void MountainPass()
        {
            var map = Author(300, 61, (x, z) => x >= 135 && x <= 165 && (z < 138 || z > 162) ? 38 : 2);
            var field = new Field(CustomSetup(map));
            var from = new Vector2(75, 80);
            var to = new Vector2(230, 80);
            var route = new List<Vector2>();
            field.Path(from, to, Layer.Land, 1.3f, route);
            float crossing = Crossing(from, route, 150);
            float peak = field.Height(new Vector2(150, 80));
            float floor = field.Height(new Vector2(150, crossing));
            Test.Check("11.01", peak == 38 && Mathf.Abs(floor - 2) < .01f,
                $"Heightfield rises from the {floor:F1} valley floor to a {peak:F1} summit");
            Test.Check("11.04 11.05", !field.Pass(new Vector2(133, 80), Layer.Land, 1.3f)
                && Reaches(route, to) && crossing >= 138 && crossing <= 162,
                $"Mountain face blocks armor and the {route.Count}-waypoint route crosses the valley at northing {crossing:F1}");

            // Historical recordings rely on the precise shape of this ford.
            var strait = new Field(new Setup { Map = MapKind.Strait, Km = 5 }, 59);
            strait.Path(strait.Starts[0], strait.Starts[1], Layer.Land, 1.3f, route);
            int groundCrossings = 0;
            for (int i = -42; i <= 42; i++)
            {
                float b = i / 100f;
                var center = new Vector2(.5f + b * .707107f, .5f + b * .707107f) * strait.Size;
                bool traversable = true;
                for (int ix = -30; ix <= 30; ix++)
                {
                    var point = center + new Vector2(ix, -ix) * 2.2f;
                    if (strait.Pass(point, Layer.Land, 1.3f)) continue;
                    traversable = false;
                    break;
                }
                if (traversable) groundCrossings++;
            }
            bool reaches = Reaches(route, strait.Starts[1]);
            Test.Check("11.12 26.11", reaches && groundCrossings >= 1 && groundCrossings <= 8,
                $"Bracken Strait funnels land units through {groundCrossings} of 85 cross-sections, with a {route.Count}-waypoint route between banks");
        }

        static void HillFire()
        {
            var low = FireFromHill(false);
            var high = FireFromHill(true);
            Test.Check("11.02 11.03 11.15", low.Bolts == 0 && low.Shells > 0 && low.Peak > 9 && Mathf.Abs(low.Hull - 80) < .1f,
                $"The direct gun fires {low.Bolts} rounds against the 9-unit ridge while artillery flies at {low.Peak:F1} and leaves {low.Hull:F0} target hull");
            Test.Check("11.16", high.Bolts > 0 && high.Hull <= 45 && high.Pitch < -6,
                $"Moving the battery to a terrace exposes a downhill angle of {high.Pitch:F1} degrees, letting direct fire reduce target hull to {high.Hull:F0}");
        }

        static (int Bolts, int Shells, float Peak, float Hull, float Pitch) FireFromHill(bool high)
        {
            var map = Author(140, 11, (x, z) => x == 70 ? 9 : high && x <= 42 ? 18 : 2);
            using var world = EmptyWorld(map);
            var guns = new List<Gun>
            {
                new Gun { Kind=ShotKind.Bolt, Range=75, Damage=55, Speed=70, Reload=999, Traverse=1500 }
            };
            if (!high) guns.Add(new Gun { Kind=ShotKind.Shell, Range=75, Damage=20, Speed=27, Reload=999, Traverse=1500 });
            var battery = world.Add(new Spec
            {
                Id="terrain-battery", Name="Battery", Role=Role.Turret, Radius=1.2f, Speed=0, HP=100, Guns=guns.ToArray()
            }, 0, new Vector2(42, 68));
            var target = world.Add(new Spec { Id="terrain-target", Name="Target", Role=Role.Tank, Radius=1.2f, Speed=0, HP=100 },
                1, new Vector2(98, 68));
            int bolts = 0, shells = 0;
            float peak = float.NegativeInfinity, pitch = 0;
            for (int i = 0; i < 32; i++)
            {
                world.Step(i == 0 ? new[] { new Command { Kind=ActionKind.Attack, Ids=new[] { battery.Id }, Target=target.Id } } : null);
                bolts = Mathf.Max(bolts, world.Shots.Count(s => s.Gun.Kind == ShotKind.Bolt));
                shells = Mathf.Max(shells, world.Shots.Count(s => s.Gun.Kind == ShotKind.Shell));
                foreach (Shot shot in world.Shots)
                    if (shot.Gun.Kind == ShotKind.Shell) peak = Mathf.Max(peak, shot.Pos.y);
                if (bolts > 0 && pitch == 0) pitch = battery.Mounts[0].Pitch;
            }
            return (bolts, shells, peak, target.HP, pitch);
        }

        static void WaterMovement()
        {
            var water = Author(200, 81, (x, z) =>
            {
                float edge = Mathf.Min(x - 55, 137 - x);
                float bed = z < 18 ? -1.7f : -9;
                return Mathf.Lerp(2, bed, Mathf.Clamp01(edge / 20));
            });
            using var world = EmptyWorld(water);
            Field field = world.Map;
            var shallow = new Vector2(94, 13);
            var deep = new Vector2(94, 53);
            Test.Check("11.06", field.Pass(shallow, Layer.Naval, 2) && !field.Pass(shallow, Layer.Sub, 2)
                && field.Pass(deep, Layer.Naval, 2) && field.Pass(deep, Layer.Sub, 2),
                $"At bed height {field.Height(shallow):F1} a 2-unit ship can enter while its submarine counterpart needs the {field.Height(deep):F1} channel");

            Spec landFactory = world.Find(0, Role.Factory, 1, Branch.Land);
            Spec navalFactory = world.Find(0, Role.Factory, 1, Branch.Naval);
            var dryLot = new Vector2(35, 178);
            var wetLot = new Vector2(94, 178);
            Test.Check("11.11", world.CanPlace(landFactory, dryLot) && !world.CanPlace(landFactory, wetLot)
                && !world.CanPlace(navalFactory, dryLot) && world.CanPlace(navalFactory, wetLot),
                $"Land and naval factories accept opposite lots on the {field.Height(dryLot):F1} terrace and {field.Height(wetLot):F1} seabed");

            Unit tank = world.Add(world.Find(0, Role.Tank, 1, Branch.Land), 0, new Vector2(36, 45));
            Unit amphibian = world.Add(world.Find(1, Role.Tank, 2, Branch.Land), 0, new Vector2(36, 78));
            Unit hover = world.Add(world.Find(2, Role.Tank, 2, Branch.Land), 0, new Vector2(36, 115));
            Unit submarine = world.Add(world.Find(0, Role.Submarine), 0, new Vector2(94, 132));
            SetHold(tank, amphibian, hover, submarine);
            world.Step(new[] { Move(tank, 163, 45), Move(amphibian, 163, 78), Move(hover, 163, 115), Move(submarine, 94, 178) });
            float amphibLow = amphibian.Y, hoverLow = hover.Y, subHigh = submarine.Y;
            for (int i = 0; i < 530; i++)
            {
                world.Step(null);
                amphibLow = Mathf.Min(amphibLow, amphibian.Y);
                hoverLow = Mathf.Min(hoverLow, hover.Y);
                subHigh = Mathf.Max(subHigh, submarine.Y);
                if (amphibian.Pos.x > 157 && hover.Pos.x > 157 && submarine.Pos.y > 173) break;
            }
            Test.Check("11.08", amphibian.Layer == Layer.Amphibious && amphibian.Pos.x > 157 && amphibLow < -5,
                $"An amphibious tank reaches the opposite bank at x {amphibian.Pos.x:F1}, descending to {amphibLow:F1}");
            Test.Check("11.09", hover.Layer == Layer.Hover && hover.Pos.x > 157 && hoverLow >= 0,
                $"A hover tank crosses to x {hover.Pos.x:F1} while staying at or above {hoverLow:F1} over the water");
            Test.Check("11.10", submarine.Layer == Layer.Sub && submarine.Pos.y > 173 && subHigh < -1,
                $"A submarine reaches northing {submarine.Pos.y:F1} and stays below {subHigh:F1} throughout its move");
            Test.Check("11.17", tank.Pos.x < 73 && amphibian.Pos.x > 157 && hover.Pos.x > 157 && submarine.Pos.y > 173,
                $"The deep channel stops land armor at x {tank.Pos.x:F1}; amphibious, hover and submarine orders all reach their assigned side");

            var estuary = new Field(new Setup { Km = 5 }, 59);
            var route = new List<Vector2>();
            estuary.Path(estuary.Starts[0], estuary.Starts[1], Layer.Land, 1.3f, route);
            float ford = MinHeight(estuary, estuary.Starts[0], route);
            Test.Check("11.07", Reaches(route, estuary.Starts[1]) && ford < -.08f && ford > -.70f,
                $"Land armor connects the two estuary bases along a ford reaching {ford:F2} below the waterline");
        }

        static void IslandLogistics()
        {
            var islands = new Field(new Setup { Map = MapKind.Islands });
            var route = new List<Vector2>();
            islands.Path(islands.Starts[0], islands.Starts[1], Layer.Land, 1.3f, route);
            float shortfall = route.Count == 0 ? Vector2.Distance(islands.Starts[0], islands.Starts[1])
                : Vector2.Distance(route[route.Count - 1], islands.Starts[1]);
            islands.Path(islands.Starts[0], islands.Starts[1], Layer.Air, 3, route);
            Test.Check("11.14 26.04", shortfall > 100 && route.Count == 1 && Reaches(route, islands.Starts[1]),
                $"Land armor stops {shortfall:F0} units short of the other island; aircraft cross in a single leg");
        }

        static void MapPresets()
        {
            var tiny = new Field(new Setup { Map = MapKind.Desert, Km = 1, Seed = -256 });
            var huge = new Field(new Setup { Map = MapKind.Highlands, Km = 81 });
            float duelGap = Vector2.Distance(tiny.Starts[0], tiny.Starts[1]);
            float macroGap = Vector2.Distance(huge.Starts[0], huge.Starts[1]);
            int quadrants = huge.Deposits.Select(d => (d.Pos.x > huge.Size / 2 ? 1 : 0) + (d.Pos.y > huge.Size / 2 ? 2 : 0)).Distinct().Count();
            Test.Check("26.01", tiny.Size == 100 && duelGap < 80 && tiny.Pass((tiny.Starts[0] + tiny.Starts[1]) * .5f, Layer.Land),
                $"The one-kilometer desert duel puts commanders {duelGap:F1} units apart on traversable terrain");
            Test.Check("26.02", huge.Size == 8100 && macroGap > 4200 && quadrants == 4 && huge.Deposits.Count > 90,
                $"The 81-kilometer game separates starts by {macroGap:F0} units and spreads {huge.Deposits.Count} deposits across {quadrants} quadrants");

            var ocean = new Setup { Km = 5 };
            ChartPreset.Find(MapKind.Islands).Select(ocean);
            var islands = new Field(ocean);
            var route = new List<Vector2>();
            var seaFrom = islands.Harbors[0];
            var seaTo = islands.Harbors[1];
            islands.Path(seaFrom, seaTo, Layer.Naval, 3, route);
            float seaLength = Length(seaFrom, route);
            Test.Check("26.03", islands.Pass(seaFrom, Layer.Naval, 3) && Reaches(route, seaTo) && seaLength > 120,
                $"A naval unit can sail {seaLength:F0} units between the harbors of Sunbreak Keys");

            var coast = new Setup();
            ChartPreset.Find(MapKind.Bastion).Select(coast);
            var saltCrown = new Field(coast);
            Vector2 west = saltCrown.Starts[0], east = saltCrown.Starts[1];
            saltCrown.Path(west, east, Layer.Land, 1.3f, route);
            float landLength = Length(west, route);
            bool landConnected = Reaches(route, east);
            saltCrown.Path(west, east, Layer.Amphibious, 1.3f, route);
            float amphibLength = Length(west, route);
            Test.Check("26.05", landConnected && Reaches(route, east) && landLength > amphibLength * 1.15f
                && MinHeight(saltCrown, west, route) < -2,
                $"In Salt Crown, a route through deep channels takes amphibious armor {amphibLength:F0} units versus {landLength:F0} by land");

            var mountain = new Field(new Setup { Map = MapKind.Highlands });
            var desert = new Field(new Setup { Map = MapKind.Desert });
            var high = Measure(mountain);
            var dry = Measure(desert);
            Test.Check("26.06", high.Max > dry.Max + 13 && high.SlopeCount > dry.SlopeCount,
                $"The highlands reach {high.Max:F0} elevation with {high.SlopeCount} steep sampled sites versus {dry.SlopeCount} in the desert");
            Test.Check("26.07", dry.PassCount >= 360 && desert.Trees.Count * 6 < mountain.Trees.Count,
                $"Desert armor can cross {dry.PassCount} of 400 sampled sites among {desert.Trees.Count} trees");

            var scarcity = new Field(new Setup { Map = MapKind.Scarcity, Km = 5 });
            var bounty = new Field(new Setup { Map = MapKind.Bounty, Km = 5 });
            int scarceMass = MassCount(scarcity);
            int richMass = MassCount(bounty);
            Test.Check("26.09 26.10", scarcity.Starts.Take(2).All(p => scarcity.Deposits.Count(d =>
                    d.Kind == DepositKind.Mass && (d.Pos - p).sqrMagnitude < 33 * 33) == 4) &&
                bounty.Starts.Take(2).All(p => bounty.Deposits.Count(d =>
                    d.Kind == DepositKind.Mass && (d.Pos - p).sqrMagnitude < 33 * 33) == 6) &&
                richMass > scarceMass * 2.5f,
                $"Ashfall contains {scarceMass} mass deposits while Jade Steps has {richMass}");

            var asymmetric = new Field(new Setup { Map = MapKind.Asymmetric });
            int asymmetry = 0;
            for (int z = 1; z <= 10; z++)
            for (int x = 1; x <= 10; x++)
            {
                Vector2 p = new Vector2(x, z) * (asymmetric.Size / 11);
                if (Mathf.Abs(asymmetric.Height(p) - asymmetric.Height(new Vector2(asymmetric.Size, asymmetric.Size) - p)) > 6)
                    asymmetry++;
            }
            Test.Check("26.12", asymmetry >= 35,
                $"Crooked Moon's opposing sites differ by more than six elevation units in {asymmetry} of 100 sampled positions");

            var a = new Field(new Setup { Map = MapKind.Procedural, Seed = 733 });
            var b = new Field(new Setup { Map = MapKind.Procedural, Seed = 733 });
            var c = new Field(new Setup { Map = MapKind.Procedural, Seed = 1079 });
            int changes = 0, repeatErrors = 0;
            for (int i = 0; i < 64; i++)
            {
                Vector2 p = new Vector2((i % 8 + .5f) * a.Size / 8, (i / 8 + .5f) * a.Size / 8);
                if (a.Height(p) != b.Height(p)) repeatErrors++;
                if (Mathf.Abs(a.Height(p) - c.Height(p)) > 1) changes++;
            }
            bool repeats = a.Deposits.Count == b.Deposits.Count
                && a.Deposits.Zip(b.Deposits, (p, q) => p.Kind == q.Kind && p.Pos == q.Pos).All(x => x);
            Test.Check("26.17 26.22", repeats && repeatErrors == 0 && changes >= 30,
                $"The same procedural seed reproduces terrain and all {a.Deposits.Count} deposits, and another seed changes {changes} of 64 locations");

            using var debris = new World(new Setup { Map = MapKind.Frontier, Mode = Rule.Sandbox, Army = 0, Seats = QuietSeats() });
            using var baseline = new World(new Setup { Map = MapKind.Estuary, Mode = Rule.Sandbox, Army = 0, Seats = QuietSeats() });
            float baselineSalvage = baseline.Units.Where(u => u.Owner == -1).Sum(u => u.Salvage);
            float frontierSalvage = debris.Units.Where(u => u.Owner == -1).Sum(u => u.Salvage);
            float reclaimed = ReclaimWreck(debris);
            Test.Check("11.13 26.08", frontierSalvage > baselineSalvage * 1.6f && reclaimed > 0,
                $"Ghost Division has {frontierSalvage:F0} neutral reclaim mass against {baselineSalvage:F0} on Kingfisher Run, with {reclaimed:F1} collected from a wreck");
        }

        static void ChartCatalog()
        {
            var charts = ChartPreset.Coasts.Concat(ChartPreset.Inland).Concat(ChartPreset.Oceans).ToArray();
            Test.Check("26.17", charts.Select(c => c.Id).Distinct().Count() == Enum.GetValues(typeof(MapKind)).Length - 3 &&
                charts.Select(c => c.Seed).Distinct().Count() == charts.Length,
                $"{charts.Length} distinct named seeds plus random terrain, generator and custom imports");
            var route = new List<Vector2>();
            foreach (var chart in charts)
            {
                var setup = new Setup();
                chart.Select(setup);
                using var world = new World(setup);
                var map = world.Map;
                foreach (var player in world.Players)
                {
                    var rig = world.Get(player.Commander);
                    int WithinReach(DepositKind kind, Role role)
                    {
                        var plan = world.Find(rig.Def.Faction, role);
                        return map.Deposits.Count(d => d.Kind == kind &&
                            Vector2.Distance(d.Pos, rig.Pos) <= rig.Def.Reach + plan.Radius - .2f &&
                            world.CanPlace(plan, d.Pos));
                    }
                    int mass = WithinReach(DepositKind.Mass, Role.Extractor);
                    int hydro = WithinReach(DepositKind.Hydro, Role.Hydro);
                    Test.Check("26.09 26.10", mass >= 4 && hydro == 1 &&
                        (chart.Settings.Resources != ResourceDensity.Normal || mass == 4),
                        $"{chart.Name} seat {player.Id} can build {mass} extractors and {hydro} hydro plant from spawn");
                }
                bool sea = ChartPreset.Oceans.Contains(chart);
                var endpoints = sea ? map.Harbors.ToArray() : map.Starts;
                map.Path(endpoints[0], endpoints[1], sea ? Layer.Naval : Layer.Land, sea ? 3 : 2, route);
                bool connected = Reaches(route, endpoints[1]);
                if (!sea)
                {
                    var goals = map.Expansions.Where(e => e.Kind == Field.ExpansionKind.Contested).ToArray();
                    bool accessible = goals.Length > 0;
                    float shortest = float.MaxValue, longest = 0;
                    foreach (var start in map.Starts.Take(2))
                    {
                        float nearest = float.MaxValue;
                        foreach (var goal in goals)
                        {
                            map.Path(start, goal.Center, Layer.Land, 6.8f, route);
                            accessible &= Reaches(route, goal.Center);
                            nearest = Mathf.Min(nearest, Length(start, route));
                        }
                        shortest = Mathf.Min(shortest, nearest);
                        longest = Mathf.Max(longest, nearest);
                    }
                    Test.Check("26.13", accessible && longest <= 1.25f * shortest,
                        $"{chart.Name} heavy routes to nearest contested mines measure {shortest:F0} and {longest:F0}");
                }
                if (chart.Id == MapKind.Estuary) RiverAndForest(map);
                setup.Generation = chart.Settings;
                setup.Map = MapKind.Procedural;
                var edited = new Field(setup);
                bool same = edited.Starts.SequenceEqual(map.Starts) && edited.Trees.SequenceEqual(map.Trees) &&
                    edited.Rocks.SequenceEqual(map.Rocks) && edited.Ruins.SequenceEqual(map.Ruins) &&
                    edited.Deposits.Select(d => (d.Pos, d.Kind)).SequenceEqual(map.Deposits.Select(d => (d.Pos, d.Kind)));
                for (int i = 0; i < 100; i++)
                {
                    Vector2 p = new Vector2(i % 10 + .5f, i / 10 + .5f) * (map.Size / 10);
                    same &= edited.Height(p) == map.Height(p);
                }
                var chartPixels = LobbyChart.SampleRelief(map, 96, out int water);
                var generatedPixels = LobbyChart.SampleRelief(edited, 96, out int generatedWater);
                same &= water == generatedWater && chartPixels.SequenceEqual(generatedPixels);
                float coverage = 100f * water / chartPixels.Length;
                Test.Check("26.17", Mathf.Abs(coverage - chart.Settings.WaterPercent) < 4,
                    $"{chart.Name} water {coverage:F1}% against {chart.Settings.WaterPercent}% requested");
                Test.Check("26.17 26.22", map.Kind == MapKind.Procedural && map.OceanMap == sea && same && connected &&
                    map.TerrainType == chart.Settings.Terrain && map.Climate == chart.Settings.Biome &&
                    map.Expansions.Count(x => x.Kind == Field.ExpansionKind.Safe) == 2,
                    $"{chart.Name} seed {chart.Seed}, connected={connected}, matches free generator={same}");
            }
        }

        static void RiverAndForest(Field map)
        {
            // A traversable ford must leave the two reaches of the river connected.
            const int width = 201;
            var wet = new bool[width * width];
            var pending = new Queue<int>();
            for (int i = 0; i < wet.Length; i++)
            {
                Vector2 p = new Vector2(i % width, i / width) * (map.Size / (width - 1));
                wet[i] = map.Height(p) < 0;
                if (i < width && wet[i]) pending.Enqueue(i);
            }
            bool outlet = false;
            while (pending.Count > 0)
            {
                int i = pending.Dequeue();
                if (i >= wet.Length - width) { outlet = true; break; }
                void Visit(int j)
                {
                    if (!wet[j]) return;
                    wet[j] = false;
                    pending.Enqueue(j);
                }
                if (i >= width) Visit(i - width);
                Visit(i + width);
                if (i % width > 0) Visit(i - 1);
                if (i % width < width - 1) Visit(i + 1);
            }
            var route = new List<Vector2>();
            map.Path(map.Starts[0], map.Starts[1], Layer.Land, 6.8f, route);
            float ford = MinHeight(map, map.Starts[0], route);
            Test.Check("26.13", outlet && Reaches(route, map.Starts[1]) && ford < 0 && ford >= -.7f,
                $"Kingfisher Run remains wet from bank to bank across the heavy ford at {ford:F2}");

            int clustered = 0;
            foreach (Vector2 p in map.Trees)
            {
                int neighbors = 0;
                foreach (Vector2 q in map.Trees)
                    if (p != q && (q - p).sqrMagnitude < 36 && ++neighbors == 3) { clustered++; break; }
            }
            Test.Check("26.08", map.Trees.Count > 1000 && clustered > map.Trees.Count * .7f &&
                map.Trees.All(p => map.Deposits.All(d => (p - d.Pos).sqrMagnitude > 36) && map.Starts.Take(2).All(q => (q - p).sqrMagnitude > 40 * 40)),
                $"{clustered}/{map.Trees.Count} trees have three neighbors within six units, with bases and deposits clear");
        }

        static void ReliefLighting()
        {
            var ridge = new float[41, 41];
            for (int x = 0; x < 41; x++)
            for (int z = 0; z < 41; z++)
                ridge[x, z] = x == 21 ? 15 : 2.4f;

            var light = TerrainRelief.Bake(ridge, 0, 1, 144);
            bool stable = true;
            foreach (Vector2 value in light)
                stable &= value.x >= 0 && value.x <= 1 && value.y >= 0 && value.y <= 1;
            Test.Check("26.17", stable && light[16, 20].x < .05f && light[26, 20].x > .99f &&
                light[18, 20].y < light[4, 20].y && ridge[16, 20] == 2.4f && ridge[26, 20] == 2.4f,
                "Ridges shade the sheltered side and leave level deployment ground intact");
        }

        static void GeneratedMaps()
        {
            var route = new List<Vector2>();
            bool Crosses(Field field, Vector2 a, Vector2 b, Layer layer, float radius)
            {
                field.Path(a, b, layer, radius, route);
                return Reaches(route, b);
            }

            int crossings = 0;
            foreach (int km in new[] { 5, 10 })
            foreach (int seed in new[] { 144, 147, 207 })
            {
                var estuary = new Field(new Setup { Ranked = true, Km = km, Seed = seed });
                if (Crosses(estuary, estuary.Starts[0], estuary.Starts[1], Layer.Land, 1.3f)) crossings++;
            }
            Test.Check("26.13", crossings == 6, $"Armor can cross {crossings}/6 ranked Kingfisher Run charts at 5 and 10 km");

            var setup = new Setup { Map = MapKind.Procedural, Seats = QuietSeats(), Ranked = true };
            int connected = 0;
            foreach (TerrainStyle style in Enum.GetValues(typeof(TerrainStyle)))
            {
                if (style == TerrainStyle.Random || style == TerrainStyle.Islands) continue;
                setup.Generation.Terrain = style;
                var field = new Field(setup);
                var extent = Vector2.one * field.Size;
                if (field.TerrainType == style && field.Kind == MapKind.Procedural &&
                    field.Starts[0] + field.Starts[1] == extent &&
                    field.Expansions.Count(x => x.Kind == Field.ExpansionKind.Safe) == 2 &&
                    field.Expansions.Any(x => x.Kind == Field.ExpansionKind.Contested) &&
                    field.Deposits.All(d => field.Deposits.Any(q => d.Pos + q.Pos == extent && d.Kind == q.Kind)) &&
                    Crosses(field, field.Starts[0], field.Starts[1], Layer.Land, 2)) connected++;
            }
            Test.Check("26.13 26.17", connected == 5,
                $"{connected}/5 mainland styles connect opposite bases with paired deposits, safe and contested expansions");

            setup.Generation.Terrain = TerrainStyle.Islands;
            setup.Generation.WaterPercent = 72;
            setup.Generation.MassSites = OpeningMass.Six;
            setup.Generation.Seabed = SeabedResources.Enabled;
            setup.Generation.Biome = Biome.Frozen;
            using var islands = new World(setup);
            Field map = islands.Map;
            Spec yard = islands.Find(0, Role.Factory, 1, Branch.Naval);
            Spec factory = islands.Find(0, Role.Factory, 1, Branch.Land);
            Spec extractor = islands.Find(0, Role.Extractor);
            var submerged = map.Deposits.Where(d => map.Height(d.Pos) < 0).ToArray();
            Test.Check("11.11 26.04", map.Harbors.Count == 2 && map.Harbors.All(p => islands.CanPlace(yard, p)) &&
                Crosses(map, map.Harbors[0], map.Harbors[1], Layer.Naval, 3) &&
                !Crosses(map, map.Starts[0], map.Starts[1], Layer.Land, 1.3f) &&
                map.Expansions.Any(x => x.Kind == Field.ExpansionKind.Offshore) &&
                submerged.Length > 0 && submerged.All(d => islands.CanPlace(extractor, d.Pos)),
                $"Island homes have {map.Harbors.Count} linked shipyard sites and {submerged.Length} underwater extraction sites");

            var offsets = new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
            Test.Check("26.13", map.Starts.Take(2).All(p =>
                offsets.Any(v => islands.CanPlace(factory, p + v * 8)) &&
                map.Deposits.Count(d => d.Kind == DepositKind.Mass && Vector2.Distance(d.Pos, p) < 33) == 6 &&
                map.Deposits.Any(d => d.Kind == DepositKind.Hydro && Vector2.Distance(d.Pos, p) < 33)),
                "Both deployed commanders have a free factory lot, six mass sites and hydro");

            var alternate = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup));
            alternate.Generation.Biome = Biome.Desert;
            var desert = new Field(alternate);
            alternate.Generation.Reclaim = ReclaimDensity.None;
            alternate.Generation.Seabed = SeabedResources.Disabled;
            var dry = System.Threading.Tasks.Task.Run(() => new Field(alternate)).GetAwaiter().GetResult();
            bool unchanged = dry.Starts.SequenceEqual(desert.Starts);
            int changed = 0;
            for (int i = 0; i < 256; i++)
            {
                var p = new Vector2(i % 16, i / 16) * (map.Size / 16);
                unchanged &= dry.Height(p) == desert.Height(p);
                if (Mathf.Abs(map.Height(p) - dry.Height(p)) > .25f) changed++;
            }
            Test.Check("26.17 26.22", unchanged && changed > 40 && map.Alpine && dry.Climate == Biome.Desert &&
                dry.Deposits.All(d => dry.Height(d.Pos) > 0) && dry.Trees.Count + dry.Rocks.Count + dry.Ruins.Count == 0,
                $"Biome changes relief at {changed}/256 sites. Reclaim and seabed settings leave preview elevations and starts unchanged");

            alternate.Ranked = false;
            alternate.Km = 2;
            alternate.Formation = StartFormation.Custom;
            alternate.Generation.Symmetry = MapSymmetry.Mirrored;
            alternate.Generation.WaterPercent = 95;
            alternate.Seats = Enumerable.Range(0, 16).Select(i => new Seat { Team = i % 2, Spawn = i }).ToArray();
            var crowded = new Field(alternate);
            Test.Check("26.14", crowded.Starts.Distinct().Count() == 16 && crowded.Harbors.Distinct().Count() == 16 &&
                crowded.Starts.All(p => crowded.Pass(p, Layer.Land, 2)) && crowded.Starts[0].y == crowded.Starts[1].y,
                "Sixteen custom deployment markers remain usable on a small mirrored ocean chart");
        }

        static void CompetitiveStarts()
        {
            var ranked = new Field(new Setup { Ranked = true });
            var across = new Vector2(ranked.Size, ranked.Size);
            int paired = ranked.Deposits.Count(d => ranked.Deposits.Any(q => q.Kind == d.Kind && (q.Pos + d.Pos - across).sqrMagnitude < .0001f));
            int hydro = ranked.Deposits.Count(d => d.Kind == DepositKind.Hydro);
            float reflectedError = 0;
            for (int i = 0; i < 100; i++)
            {
                var p = new Vector2((i % 10 + .5f) * ranked.Size / 10, (i / 10 + .5f) * ranked.Size / 10);
                reflectedError = Mathf.Max(reflectedError, Mathf.Abs(ranked.Height(p) - ranked.Height(across - p)));
            }
            bool opposite = (ranked.Starts[0] + ranked.Starts[1] - across).sqrMagnitude < .0001f;
            Test.Check("26.13", opposite && paired == ranked.Deposits.Count && hydro >= 4 && reflectedError < .001f,
                $"The ranked chart mirrors both starts, {paired} deposits including {hydro} hydro sites, and terrain within {reflectedError:F4} units");

            var seats = new[]
            {
                new Seat { Team = 3, Spawn = 0 }, new Seat { Team = 7, Spawn = 2 },
                new Seat { Team = 7, Spawn = 4 }, new Seat { Team = 3, Spawn = 6 }
            };
            var teams = new Field(new Setup { Map = MapKind.Team, Seats = seats });
            float a = BankOffset(teams.Starts[0]), b = BankOffset(teams.Starts[6]);
            float c = BankOffset(teams.Starts[2]), d = BankOffset(teams.Starts[4]);
            Test.Check("26.14", Mathf.Sign(a) == Mathf.Sign(b) && Mathf.Sign(c) == Mathf.Sign(d)
                && Mathf.Sign(a) != Mathf.Sign(c) && Mathf.Abs(a) > 25 && Mathf.Abs(b) > 25 && Mathf.Abs(c) > 25 && Mathf.Abs(d) > 25,
                $"Interleaved team assignments produce allied same-bank starts at offsets {a:F0} and {b:F0} versus {c:F0} and {d:F0}");
        }

        static void MissionMaps()
        {
            Seat[] seats = QuietSeats();
            seats[1].AI = true;
            using var survival = new World(new Setup { Map = MapKind.Survival, Mode = Rule.Survival, Army = 0, Seats = seats });
            int before = survival.Players[1].Count;
            for (int i = 0; i < 252; i++) survival.Step(null);
            int after = survival.Players[1].Count;
            Test.Check("26.15", before == 0 && after >= 5 && survival.ObjectiveSeconds == 215
                && survival.Notices.Any(n => n.Text.Contains("Incoming wave 1")),
                $"Winterhold spawns {after} first-wave raiders from {before} at rest with {survival.ObjectiveSeconds} seconds remaining");

            var scenario = new ScenarioDefinition
            {
                Title = "Wharf watch", Brief = "Hold the wharf during the tide change", Goal = ScenarioGoal.Hold, Seconds = 2,
                Units = new[] { new ScenarioUnit { Seat = 0, Spec = "0.tank1", Position = new Vector2(94, 124) } }
            };
            Setup config = CustomSetup(Author(180, 5, (x, z) => 3));
            config.Mode = Rule.Scenario;
            config.Scenario = "{\"Title\":\"Wharf watch\",\"Brief\":\"Hold the wharf during the tide change\"," +
                "\"Goal\":1,\"Seconds\":2,\"Units\":[{\"Seat\":0,\"Spec\":\"0.tank1\",\"Position\":{\"x\":94,\"y\":124}}]}";
            using var mission = new World(config);
            int placed = mission.Units.Count(u => u.Owner == 0 && u.Def.Id == "0.tank1" && Vector2.Distance(u.Pos, new Vector2(94, 124)) < .1f);
            for (int i = 0; i < 22; i++) mission.Step(null);
            Test.Check("26.16", mission.ObjectiveText == scenario.Brief && placed == 1 && mission.Winner == 0,
                $"The custom scenario deploys {placed} named reinforcement at its map marker and awards team {mission.Winner} the timed objective");
        }

        static void AuthoredMaps()
        {
            var map = Author(260, 27, (x, z) => x >= 190 ? -11 : z >= 170 ? 7 : 2);
            map.Starts = new[] { new Vector2(42, 69), new Vector2(140, 84) };
            Vector2 mass = new Vector2(71, 50), hydro = new Vector2(100, 117);
            map.Deposits = new[] { new Deposit { Pos = mass, Kind = DepositKind.Mass }, new Deposit { Pos = hydro, Kind = DepositKind.Hydro } };
            map.Trees = new[] { new Vector2(50, 100), new Vector2(51, 104) };
            map.Rocks = new[] { new Vector2(84, 62) };
            map.Ruins = new[] { new Vector2(100, 138), new Vector2(104, 147) };
            using var game = new World(CustomSetup(map));
            float bed = game.Map.Height(new Vector2(210, 90));
            float terrace = game.Map.Height(new Vector2(115, 200));
            Test.Check("26.18", game.Size == 260 && bed == -11 && terrace == 7 && game.Map.Starts.Take(map.Starts.Length).SequenceEqual(map.Starts),
                $"An imported 260-unit chart preserves both authored starts, the {bed:F0} channel and the {terrace:F0} terrace");
            Spec extractor = game.Find(0, Role.Extractor);
            Spec power = game.Find(0, Role.Hydro);
            Vector2 massSite = new Vector2(72, 50), hydroSite = new Vector2(101, 117);
            Test.Check("26.19", game.Map.Deposits.Count == 2 && game.Snap(extractor, mass) == massSite &&
                game.Snap(power, hydro) == hydroSite && game.CanPlace(extractor, massSite) && game.CanPlace(power, hydroSite)
                && !game.CanPlace(extractor, hydroSite) && !game.CanPlace(power, massSite)
                && !game.CanPlace(extractor, massSite + new Vector2(4, 0)),
                $"Imported deposits snap to the mass site at {massSite} and hydro site at {hydroSite}");

            var neutral = game.Units.Where(u => u.Owner == -1).ToList();
            bool exact = AuthoredDebris(neutral, Role.Tree, map.Trees) && AuthoredDebris(neutral, Role.Rock, map.Rocks)
                && AuthoredDebris(neutral, Role.Wreck, map.Ruins);
            float salvage = neutral.Sum(u => u.Salvage);
            Test.Check("26.20", exact && neutral.Count == 5 && salvage > 380,
                $"Five authored scenery markers spawn {neutral.Count} reclaimable entities with {salvage:F0} mass");
        }

        static void CommunityCharts()
        {
            var low = Author(180, 5, (x, z) => 3);
            var high = Author(300, 5, (x, z) => 9);
            var pack = new ModPack
            {
                Id = "community-chart-exchange", Name = "Chart Exchange", Version = "1.4.0", Author = "Nacre Survey",
                Presets = new[]
                {
                    new ModPreset { Name = "Outer Shoal", Km = 2, Map = JsonUtility.ToJson(low) },
                    new ModPreset { Name = "Cloud Ridge", Km = 3, Map = JsonUtility.ToJson(high) }
                }
            };
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tide-chart-pool-" + Guid.NewGuid().ToString("N"));
            try
            {
                string entries = string.Join(",", pack.Presets.Select(p => JsonUtility.ToJson(p)));
                string payload = "{\"Format\":1,\"Id\":\"community-chart-exchange\",\"Name\":\"Chart Exchange\"," +
                    "\"Version\":\"1.4.0\",\"Author\":\"Nacre Survey\",\"Presets\":[" + entries + "]}";
                byte[] bytes = System.Text.Encoding.UTF8.GetBytes(payload);
                string installed = Mods.Install(bytes, folder);
                string path = System.IO.Path.Combine(folder, installed);
                ModPack imported = Mods.Read(System.IO.File.ReadAllBytes(path));
                ModPreset[] charts = Mods.Presets(imported);
                var lobby = new Setup();
                int applied = 0;
                foreach (ModPreset preset in charts)
                {
                    if (!Mods.UsePreset(lobby, preset, out _)) continue;
                    var field = new Field(lobby);
                    if (preset.Name == "Outer Shoal" && field.Size == 180 && field.Height(new Vector2(70, 65)) == 3
                        || preset.Name == "Cloud Ridge" && field.Size == 300 && field.Height(new Vector2(120, 115)) == 9) applied++;
                }
                Test.Check("26.21", charts.Length == 2 && applied == 2,
                    $"The installed community chart pack offers {charts.Length} named maps and stages {applied} distinct playable heightfields");
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        static float ReclaimWreck(World world)
        {
            Spec engineer = world.Find(0, Role.Engineer, 1, Branch.Land);
            Unit wreck = world.Units.FirstOrDefault(u => u.Owner == -1 && u.Role == Role.Wreck && world.Map.Pass(u.Pos, engineer.Layer, engineer.Radius));
            if (wreck == null) return 0;
            var worker = world.Add(engineer, 0, wreck.Pos);
            world.Step(new[] { new Command { Kind = ActionKind.Reclaim, Ids = new[] { worker.Id }, Target = wreck.Id } });
            for (int i = 0; i < 12; i++) world.Step(null);
            return world.Players[0].Reclaimed;
        }

        static bool AuthoredDebris(List<Unit> pieces, Role role, Vector2[] positions)
            => positions.All(p => pieces.Any(u => u.Role == role && u.Pos == p && u.Salvage > 0));

        static (float Max, int PassCount, int SlopeCount) Measure(Field map)
        {
            int pass = 0, steep = 0;
            float peak = float.NegativeInfinity;
            for (int z = 0; z < 20; z++)
            for (int x = 0; x < 20; x++)
            {
                var p = new Vector2((x + .5f) * map.Size / 20, (z + .5f) * map.Size / 20);
                float h = map.Height(p);
                if (map.Pass(p, Layer.Land, 1.3f)) pass++;
                else if (h >= 1) steep++;
                peak = Mathf.Max(peak, h);
            }
            return (peak, pass, steep);
        }

        static Seat[] QuietSeats() => new[] { new Seat { Spawn = 0 }, new Seat { Team = 1, Faction = 1, Spawn = 1 } };

        static CustomMap Author(float size, int resolution, Func<float, float, float> height)
        {
            var map = new CustomMap
            {
                Size = size, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(size * .18f, size * .16f), new Vector2(size * .81f, size * .85f) },
                Deposits = Array.Empty<Deposit>(), Trees = Array.Empty<Vector2>(),
                Rocks = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
                map.Heights[z * resolution + x] = height(x * size / (resolution - 1), z * size / (resolution - 1));
            return map;
        }

        static Setup CustomSetup(CustomMap map) => new Setup
        {
            Map = MapKind.Custom, Custom = MapJson(map), Mode = Rule.Sandbox, Army = 0,
            Fog = false, Seats = QuietSeats()
        };

        static string MapJson(CustomMap map)
        {
            string json = JsonUtility.ToJson(new CustomMap
            {
                Size = map.Size, Resolution = map.Resolution, Heights = map.Heights, Starts = map.Starts,
                Trees = map.Trees, Rocks = map.Rocks, Ruins = map.Ruins
            });
            string prefix = json.Substring(0, json.Length - 1);
            if (prefix.EndsWith(",\"Deposits\":[]", StringComparison.Ordinal))
                prefix = prefix.Substring(0, prefix.Length - ",\"Deposits\":[]".Length);
            return prefix + ",\"Deposits\":[" + string.Join(",", map.Deposits.Select(d => JsonUtility.ToJson(d))) + "]}";
        }

        static World EmptyWorld(CustomMap map)
        {
            var world = new World(CustomSetup(map));
            foreach (Unit unit in world.Units) world.Remove(unit);
            return world;
        }

        static Command Move(Unit unit, float x, float z)
            => new Command { Kind = ActionKind.Move, Ids = new[] { unit.Id }, Pos = new Vector2(x, z) };

        static void SetHold(params Unit[] units)
        {
            foreach (Unit unit in units) unit.Stance = 2;
        }

        static bool Reaches(List<Vector2> route, Vector2 goal)
            => route.Count > 0 && (route[route.Count - 1] - goal).sqrMagnitude < .01f;

        static float Crossing(Vector2 from, List<Vector2> route, float x)
        {
            Vector2 last = from;
            foreach (Vector2 next in route)
            {
                if (last.x < x && next.x >= x) return Mathf.Lerp(last.y, next.y, (x - last.x) / (next.x - last.x));
                last = next;
            }
            return float.NegativeInfinity;
        }

        static float Length(Vector2 from, List<Vector2> route)
        {
            float total = 0;
            foreach (Vector2 next in route)
            {
                total += Vector2.Distance(from, next);
                from = next;
            }
            return total;
        }

        static float MinHeight(Field field, Vector2 from, List<Vector2> route)
        {
            float lowest = field.Height(from);
            foreach (Vector2 next in route)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, next)));
                for (int i = 1; i <= steps; i++) lowest = Mathf.Min(lowest, field.Height(Vector2.Lerp(from, next, i / (float)steps)));
                from = next;
            }
            return lowest;
        }

        static int MassCount(Field field) => field.Deposits.Count(d => d.Kind == DepositKind.Mass);
        static float BankOffset(Vector2 p) => (p.x - p.y) * .707107f;
    }
}
