using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Contacts
    {
        static readonly Vector2 Base = new Vector2(382.5f, 358.5f);
        static readonly Vector2 Pond = new Vector2(592.5f, 358.5f);

        sealed class IntelCards : IDisposable
        {
            readonly GameObject node = new GameObject("Intel contact cards");
            readonly Game game;

            public IntelCards(World world)
            {
                node.SetActive(false);
                game = node.AddComponent<Game>();
                game.W = world;
            }

            public bool Describe(Unit unit, out string identity, out string work)
                => game.CheckIntelCard(unit, out identity, out work);

            public string ProductionTitle(Spec spec) => "Producing " + game.RoleTitle(spec);

            public void Dispose()
            {
                game.W = null;
                UnityEngine.Object.DestroyImmediate(node);
            }
        }

        public static void Run()
        {
            Knowledge();
            MassedVision();
            RadarPlatforms();
            SonarPlatforms();
            Concealment();
            PowerFailure();
            Reconnaissance();
        }

        static World Fixture(params Deposit[] deposits) => FixtureAt(Tape.CurrentVersion, deposits);

        static World FixtureAt(int version, params Deposit[] deposits)
        {
            const int resolution = 145;
            var map = new CustomMap
            {
                Size = 720, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(54, 54), new Vector2(480, 54), new Vector2(54, 666), new Vector2(480, 666) },
                Deposits = deposits, Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
                map.Heights[z * resolution + x] = x >= 110 ? -12 : (x >= 36 && x <= 38 ? 48 : 2);

            var world = new World(new Setup
            {
                Km = 7, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0, Fog = false,
                StartEnergy = 6000, StartMass = 1000, Share = false,
                Seats = new[] { new Seat { Spawn = 0 }, new Seat { Spawn = 1, Team = 1, Faction = 1 },
                    new Seat { Spawn = 2 }, new Seat { Spawn = 3, Team = 2, Faction = 2 } }
            }, version);
            foreach (Unit unit in world.Units) world.Remove(unit);
            // Start with blank exploration, independent of the opening commanders' sight ranges.
            world.Config.Fog = true;
            // Dynamic probe assemblies can omit nested JSON entries. Use the same authored sites in either runner.
            if (world.Map.Deposits.Count != deposits.Length)
            {
                world.Map.Deposits.Clear();
                world.Map.Deposits.AddRange(deposits);
            }
            return world;
        }

        static Unit Spawn(World world, int owner, string id, Vector2 pos)
        {
            int before = world.Units.Count;
            world.Issue(new Command { Player = owner, Kind = ActionKind.Spawn, Text = id, Pos = pos });
            if (world.Units.Count != before + 1) throw new InvalidOperationException("Could not spawn " + id);
            Unit unit = world.Units[before];
            world.Issue(Order(unit, ActionKind.Stance, value: 2));
            return unit;
        }

        static Command Order(Unit unit, ActionKind action, Vector2 pos = default, string text = "", int value = 0)
            => new Command { Player = unit.Owner, Ids = new[] { unit.Id }, Kind = action, Pos = pos, Text = text, Value = value };

        static void Step(World world, int count = 1)
        {
            for (int i = 0; i < count; i++) world.Step(Array.Empty<Command>());
        }

        static bool Until(World world, Func<bool> condition, int limit)
        {
            for (int i = 0; i < limit && !condition(); i++) Step(world);
            return condition();
        }

        static string States(World world, int viewer, params Unit[] units)
            => string.Join(", ", units.Select(unit => unit.Def.Name + " " + world.Seen(viewer, unit)));

        static void Knowledge()
        {
            using World world = Fixture();
            Vector2 hidden = new Vector2(214.5f, 358.5f);
            Unit radar = Spawn(world, 2, "0.radar2", new Vector2(139.5f, hidden.y));
            Unit blockedScout = Spawn(world, 0, "0.scout1", new Vector2(172.5f, hidden.y));
            Unit factory = Spawn(world, 1, "1.land1", hidden);
            Unit tank = Spawn(world, 1, "1.tank1", hidden + Vector2.up * 15);
            Step(world);
            float length = Vector2.Distance(blockedScout.Pos, hidden);
            Test.Check("15.01", length < blockedScout.Def.Vision && !world.Map.Sight(blockedScout.Pos, hidden)
                && !world.Lit(0, hidden) && world.Seen(0, factory) == Visibility.Unknown,
                $"{length:0} units within the scout's {blockedScout.Def.Vision:0} visual range, ridge blocks sight, radar sees {world.Seen(0, factory)}");
            Test.Check("15.02 15.13", world.Seen(0, factory) == Visibility.Unknown && world.Seen(0, tank) == Visibility.Unknown
                && world.Seen(0, radar) == Visibility.Visible,
                $"Allied {radar.Def.Name} at {Vector2.Distance(radar.Pos, hidden):0} units sees {States(world, 0, factory, tank)}");
            Test.Check("15.10", !world.Lit(0, hidden) && !world.Explored(0, hidden) && !world.Explored(2, hidden),
                $"Radar contact position lit {world.Lit(0, hidden)}, explored {world.Explored(0, hidden)}, ally explored {world.Explored(2, hidden)}");

            Unit plane = Spawn(world, 0, "0.airscout1", new Vector2(364.5f, hidden.y));
            world.Issue(Order(plane, ActionKind.Move, hidden + Vector2.right * 15));
            bool revealed = Until(world, () => world.Seen(0, factory) == Visibility.Visible && world.Seen(0, tank) == Visibility.Visible, 100);
            Test.Check("15.15 15.16", revealed && world.Seen(2, factory) == Visibility.Visible && world.Lit(2, hidden)
                && !world.Config.Share && world.Seen(3, factory) == Visibility.Hidden,
                $"Scout arrived at x {plane.Pos.x:0}, ally sees {States(world, 2, factory, tank)}, unrelated seat sees {world.Seen(3, factory)}");

            world.Issue(Order(plane, ActionKind.Move, new Vector2(364.5f, hidden.y)));
            bool left = Until(world, () => world.Seen(0, tank) == Visibility.Tracked && !world.Lit(0, hidden), 110);
            Test.Check("15.11 15.14", left && world.Explored(0, hidden) && world.Explored(2, hidden)
                && world.Seen(2, tank) == Visibility.Tracked,
                $"After the scout leaves x {plane.Pos.x:0}, site lit {world.Lit(0, hidden)} and explored {world.Explored(0, hidden)}, tank {world.Seen(2, tank)}");
            Step(world, 312);
            Test.Check("15.17", world.Seen(0, tank) == Visibility.Unknown && world.Seen(0, factory) == Visibility.Tracked,
                $"After 31.2 seconds beyond direct sight, {States(world, 0, tank, factory)}");

            world.Remove(blockedScout);
            world.Issue(Order(radar, ActionKind.Toggle));
            Step(world);
            Contact remembered = world.Contacts(0).FirstOrDefault(c => c.Id == factory.Id);
            Visibility memory = world.Seen(0, factory);
            world.Remove(factory);
            Step(world);
            bool retained = world.Contacts(0).Any(c => c.Id == factory.Id);
            world.Issue(Order(plane, ActionKind.Move, hidden));
            bool cleared = Until(world, () => world.Lit(0, hidden) && !world.Contacts(0).Any(c => c.Id == factory.Id), 115);
            Test.Check("15.12", memory == Visibility.Memory && remembered.Def == factory.Def && remembered.Pos == hidden && retained && cleared,
                $"Factory {memory} at {remembered.Pos}, ghost survived loss in fog {retained}, rescouting cleared it {cleared}");
        }

        static void MassedVision()
        {
            using World all = Fixture();
            // Compare the tiled result with the direct sight kernel on the same terrain.
            using World first = FixtureAt(30);
            using World second = FixtureAt(30);
            var scout = new Spec { Role = Role.Scout, Vision = 58 };
            for (int i = 0; i < 130; i++)
            {
                int column = i % 13;
                var point = new Vector2(column == 3 ? 166.5f : column * 60, i / 13 * 80);
                all.Add(scout, i % 2, point);
                (i % 4 < 2 ? first : second).Add(scout, i % 2, point);
            }

            const int size = 240;
            var pixels = new byte[size * size];
            for (int pass = 0; pass < 2; pass++)
            {
                int errors = 0;
                foreach (World world in new[] { all, first, second })
                {
                    if (pass == 1)
                        foreach (Unit unit in world.Units)
                            if (!unit.Dead) unit.Pos = world.Map.Clamp(unit.Pos + Vector2.up * 63);
                    world.UpdateIntel();
                }
                for (int side = 0; side < 2; side++)
                {
                    all.FillVisibility(side, pixels, size);
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var p = new Vector2(i % size + .5f, i / size + .5f) * (all.Size / size);
                        bool lit = first.Lit(side, p) || second.Lit(side, p);
                        bool known = first.Explored(side, p) || second.Explored(side, p);
                        if (all.Lit(side, p) != lit || all.Explored(side, p) != known ||
                            pixels[i] != (lit ? 255 : known ? 137 : 0)) errors++;
                    }
                }
                Test.Check("15.01 15.11", errors == 0 && all.Explored(0, Vector2.zero) &&
                    all.Lit(0, Vector2.zero) == (pass == 0) && !all.Lit(0, new Vector2(214.5f, 400.5f + pass * 63)),
                    $"130 scouts on two sides, pass {pass + 1}. Across {2 * pixels.Length} cells, {errors} mismatches with split scouting groups and fog pixels.");
            }
        }

        static void RadarPlatforms()
        {
            using World world = Fixture();
            Vector2 pad = Base - Vector2.right * 150;
            Unit target = Spawn(world, 1, "1.tank1", pad + Vector2.right * 126);
            Unit far = Spawn(world, 1, "1.tank1", pad + Vector2.right * 186);
            Unit mobile = Spawn(world, 0, "0.mobileradar2", pad);
            Step(world);
            Visibility nearAtStart = world.Seen(0, target), farAtStart = world.Seen(0, far);
            world.Issue(Order(mobile, ActionKind.Move, pad + Vector2.right * 45));
            bool acquired = Until(world, () => world.Seen(0, far) == Visibility.Unknown, 130);
            Test.Check("15.06", nearAtStart == Visibility.Unknown && farAtStart == Visibility.Hidden && acquired && mobile.Pos.x > pad.x + 23,
                $"{mobile.Def.Name} moved {mobile.Pos.x - pad.x:0} units with range {mobile.Def.Radar:0}, far contact {farAtStart} then {world.Seen(0, far)}");
            world.Remove(mobile);
            far = Spawn(world, 1, "1.tank1", pad + Vector2.right * 282);
            Unit plane = Spawn(world, 0, "0.airradar2", pad);
            Step(world);
            Test.Check("15.05", plane.Layer == Layer.Air && plane.Y > world.Map.Height(plane.Pos) + 1
                && world.Seen(0, far) == Visibility.Unknown && !world.Lit(0, far.Pos),
                $"{plane.Def.Name} at elevation {plane.Y:0} sees unlit {far.Def.Name} from {Vector2.Distance(plane.Pos, far.Pos):0} units as {world.Seen(0, far)}");
            world.Remove(plane);
            Unit mast = Spawn(world, 0, "0.radar1", pad);
            Step(world);
            Visibility shortRange = world.Seen(0, far);
            world.Remove(mast);
            Unit array = Spawn(world, 0, "0.radar2", pad);
            Step(world);
            Test.Check("15.08", shortRange == Visibility.Hidden && array.Def.Building && world.Seen(0, far) == Visibility.Unknown,
                $"At 282 units, {mast.Def.Name} range {mast.Def.Radar:0} saw {shortRange} and {array.Def.Name} range {array.Def.Radar:0} saw {world.Seen(0, far)}");
        }

        static void SonarPlatforms()
        {
            using World world = Fixture();
            Unit normal = Spawn(world, 3, "2.submarine1", Pond + Vector2.up * 15);
            Unit distant = Spawn(world, 3, "2.submarine1", Pond + Vector2.up * 57);
            Unit stealth = Spawn(world, 1, "1.submarine1", Pond + Vector2.down * 24);
            Unit frigate = Spawn(world, 0, "0.frigate1", Pond);
            Step(world);
            Visibility near = world.Seen(0, normal), far = world.Seen(0, distant);
            world.Issue(Order(frigate, ActionKind.Move, Pond + Vector2.up * 36));
            bool advanced = Until(world, () => world.Seen(0, distant) == Visibility.Visible, 120);
            float advancedRange = Vector2.Distance(frigate.Pos, distant.Pos);
            Test.Check("15.07", near == Visibility.Visible && far == Visibility.Hidden && advanced && frigate.Pos.y > Pond.y + 20,
                $"{frigate.Def.Name} water vision initially saw near {near} and far {far}, then detected the far submarine at {advancedRange:0} units");
            world.Remove(frigate);
            Unit sonar = Spawn(world, 0, "0.sonar1", Pond);
            Unit radar = Spawn(world, 0, "0.radar2", Pond - Vector2.right * 52);
            Step(world);
            Visibility ordinary = world.Seen(0, normal), masked = world.Seen(0, stealth);
            Test.Check("15.03 15.19", ordinary >= Visibility.Unknown && world.Seen(0, distant) >= Visibility.Unknown
                && masked == Visibility.Hidden && normal.Layer == Layer.Sub && stealth.Layer == Layer.Sub,
                $"{sonar.Def.Name} range {sonar.Def.Sonar:0} detects {States(world, 0, normal, distant, stealth)}");
            world.Issue(Order(sonar, ActionKind.Toggle));
            Step(world);
            Visibility radarAlone = world.Seen(0, normal);
            Unit omni = Spawn(world, 0, "0.omni3", Pond - Vector2.right * 105);
            Step(world);
            Test.Check("15.04 15.09", radarAlone == Visibility.Hidden && world.Seen(0, normal) == Visibility.Visible
                && world.Seen(0, stealth) == Visibility.Visible && world.Seen(0, distant) == Visibility.Visible,
                $"Radar alone {radarAlone}, {radar.Def.Name} range {radar.Def.Radar:0}, {omni.Def.Name} sonar {omni.Def.Sonar:0} and Omni {omni.Def.Omni:0} see {States(world, 0, normal, distant, stealth)}");
        }

        static void Concealment()
        {
            using World world = Fixture();
            Unit radar = Spawn(world, 0, "0.radar2", Base - Vector2.right * 90);
            Unit tank = Spawn(world, 1, "1.tank1", Base);
            Unit heavy = Spawn(world, 1, "1.heavy3", Base + Vector2.up * 12);
            Unit outside = Spawn(world, 1, "1.tank1", Base + Vector2.down * 96);
            Step(world);
            Test.Check("15.18 15.20", world.Seen(0, tank) == Visibility.Unknown && world.Seen(0, heavy) == Visibility.Hidden
                && world.Seen(0, outside) == Visibility.Unknown && heavy.Powered,
                $"Under {radar.Def.Name}, {States(world, 0, tank, heavy, outside)}");
            Unit field = Spawn(world, 1, "1.stealth3", Base + Vector2.right * 6);
            Step(world);
            Test.Check("15.21", world.Seen(0, tank) == Visibility.Hidden && world.Seen(0, outside) == Visibility.Unknown,
                $"{field.Def.Name} veil {field.Def.Veil:0} covers its neighbor at {Vector2.Distance(field.Pos, tank.Pos):0} units while the distant unit remains {world.Seen(0, outside)}");
            world.Issue(Order(field, ActionKind.Toggle));
            Unit jammer = Spawn(world, 1, "1.jammer2", Base + Vector2.down * 48);
            Step(world);
            Contact[] echoes = world.Contacts(0).Where(c => c.Def == null && c.Id < 0).ToArray();
            Test.Check("15.23", world.Seen(0, tank) == Visibility.Hidden && world.Seen(0, outside) == Visibility.Hidden
                && jammer.Powered && !field.Powered,
                $"{jammer.Def.Name} masks both tanks with the separate veil switched off: {States(world, 0, tank, outside)}");
            Test.Check("15.24", echoes.Length == 2 && echoes.Select(c => c.Id).Distinct().Count() == 2
                && world.Contacts(1).All(c => c.Def != null) && echoes.All(c => !world.Lit(0, c.Pos)),
                $"Hostile radar displays {echoes.Length} anonymous false echoes, jammer owner sees {world.Contacts(1).Count(c => c.Def == null)} false echoes");

            Unit omni = Spawn(world, 0, "0.omni3", Base + Vector2.left * 18);
            Step(world);
            bool countered = world.Seen(0, heavy) == Visibility.Visible && world.Seen(0, tank) == Visibility.Visible
                && world.Contacts(0).All(c => c.Def != null);
            world.Remove(omni);
            world.Issue(Order(jammer, ActionKind.Toggle));
            Unit walker = Spawn(world, 1, "1.walker4", Base + Vector2.right * 78);
            Step(world);
            Visibility before = world.Seen(0, tank);
            world.Issue(Order(walker, ActionKind.Move, Base + Vector2.right * 9));
            bool moved = Until(world, () => world.Seen(0, tank) == Visibility.Hidden, 125);
            Test.Check("15.25", before >= Visibility.Unknown && moved && walker.Powered && walker.Pos.x <= Base.x + walker.Def.Veil + 1,
                $"{walker.Def.Name} moved to {Vector2.Distance(walker.Pos, tank.Pos):0} units, veil {walker.Def.Veil:0}, escort changed from {before} to {world.Seen(0, tank)}");
            world.Issue(Order(walker, ActionKind.Stop));

            Unit scout = Spawn(world, 0, "0.airscout1", walker.Pos + Vector2.right * 25);
            Step(world);
            world.Issue(Order(walker, ActionKind.Cloak));
            Step(world);
            bool identified = world.Seen(0, walker) == Visibility.Visible;
            Test.Check("15.22", identified && !walker.Cloaked && walker.Def.Stealth,
                "Stealth conceals radar returns but cannot hide Night Estuary from an overhead scout.");
            Test.Check("15.27", countered && identified, "Omni and direct observation both identify masked units.");
        }

        static void PowerFailure()
        {
            using World world = Fixture();
            world.Players[0].Energy = 0;
            Unit radar = Spawn(world, 0, "0.radar2", Base - Vector2.right * 90);
            Unit target = Spawn(world, 1, "1.tank1", Base);
            Unit generator = Spawn(world, 0, "0.gen2", radar.Pos - Vector2.up * 80);
            Step(world, 2);
            Visibility powered = world.Seen(0, target);
            world.Issue(Order(generator, ActionKind.SelfDestruct));
            bool denied = Until(world, () => !radar.Powered && world.Seen(0, target) == Visibility.Hidden, 90);
            float empty = world.Players[0].Energy;
            Spawn(world, 0, "0.gen2", radar.Pos - Vector2.up * 100);
            bool restored = Until(world, () => radar.Powered && world.Seen(0, target) == Visibility.Unknown, 20);
            Test.Check("15.26", powered == Visibility.Unknown && generator.Dead && denied && restored,
                $"Real {radar.Def.Drain:0}/s radar goes {powered} to Hidden after generator destruction and energy {empty:0.0}, restored {restored}");
        }

        static void Reconnaissance()
        {
            Vector2 deposit = new Vector2(446.5f, 376.5f);
            using World world = Fixture(new Deposit { Pos = deposit, Kind = DepositKind.Mass });
            Spawn(world, 0, "0.radar2", Base - Vector2.right * 90);
            Unit factory = Spawn(world, 1, "1.land1", Base);
            Unit engineer = Spawn(world, 1, "1.engineer3", Base + Vector2.right * 20);
            Unit expansionEngineer = Spawn(world, 1, "1.engineer1", deposit + Vector2.up * 7);
            Spawn(world, 1, "1.gen2", new Vector2(470, 700));
            Unit silo = Spawn(world, 1, "1.silo3", Base + Vector2.up * 28);
            Unit turret = Spawn(world, 1, "1.turret1", Base + Vector2.down * 26);
            Unit[] army = Enumerable.Range(0, 3).Select(i => Spawn(world, 1, "1.tank1", Base + new Vector2(16 + i * 5, -14))).ToArray();
            world.Issue(Order(factory, ActionKind.Train, text: "1.tank1"));
            world.Issue(Order(engineer, ActionKind.Build, Base + Vector2.right * 32, "1.walker4"));
            world.Issue(Order(expansionEngineer, ActionKind.Build, deposit, "1.mex1"));
            Step(world, 4);
            Unit walker = world.Units.FirstOrDefault(u => u.Def.Id == "1.walker4");
            Unit expansion = world.Units.FirstOrDefault(u => u.Def.Id == "1.mex1" && u.Owner == 1);
            float queuedWork = factory.Project;
            bool factoryUnknown = world.Seen(0, factory) == Visibility.Unknown;
            bool siloUnknown = world.Seen(0, silo) == Visibility.Unknown;
            bool expansionUnknown = world.Seen(0, expansion) == Visibility.Unknown && !world.Explored(0, deposit);
            using var cards = new IntelCards(world);
            bool cardInFog = cards.Describe(factory, out _, out _);
            bool groupUnknown = army.All(u => world.Seen(0, u) == Visibility.Unknown);
            Unit scout = Spawn(world, 0, "0.airscout1", Base + new Vector2(27, 0));
            Step(world, 2);
            bool factorySeen = cards.Describe(factory, out string name, out string production);
            bool expansionSeen = world.Seen(0, expansion) == Visibility.Visible && world.Explored(0, deposit);
            bool armySeen = army.All(u => world.Seen(0, u) == Visibility.Visible);
            Test.Check("15.28", factoryUnknown && !cardInFog && factorySeen && queuedWork > 0 && factory.Def.Factory == Branch.Land
                && name.Contains(factory.Def.Name) && production.Contains(cards.ProductionTitle(world.Specs["1.tank1"])),
                $"Hover card in fog {cardInFog}, on sight {name} and {production}, queue progress {queuedWork:P1}");
            Test.Check("15.30", walker != null && walker.Def.Tier == 4 && walker.Progress > 0 && walker.Progress < 1
                && cards.Describe(walker, out _, out string construction) && construction.StartsWith("Under construction", StringComparison.Ordinal),
                $"Actual experimental foundation {walker?.Def.Name} at {walker?.Progress:P1} is {world.Seen(0, walker)}");
            Test.Check("15.31", siloUnknown && cards.Describe(silo, out string siloName, out _)
                && siloName.Contains(silo.Def.Name) && silo.Def.Guns.Any(g => g.Kind == ShotKind.Nuke),
                $"{silo.Def.Name} changes from sensor-only {siloUnknown} to {world.Seen(0, silo)} and has a strategic launcher");
            Test.Check("15.33", expansionUnknown && expansionSeen && expansion != null && Vector2.Distance(expansion.Pos, deposit) < .1f,
                $"Scouted extractor at {expansion?.Pos}, initially unknown {expansionUnknown}, site lit {world.Lit(0, deposit)}");

            world.Issue(Order(scout, ActionKind.Move, Base + Vector2.up * 174));
            bool tracking = Until(world, () => army.All(u => world.Seen(0, u) == Visibility.Tracked)
                && world.Seen(0, factory) == Visibility.Tracked, 100);
            Vector2 target = Base - Vector2.right * 28;
            Vector2 first = army[0].Pos;
            foreach (Unit tank in army) world.Issue(Order(tank, ActionKind.Move, target));
            Step(world, 12);
            float advance = first.x - army[0].Pos.x;
            Test.Check("15.32", groupUnknown && armySeen && tracking && army.All(u => world.Seen(0, u) == Visibility.Tracked) && advance > 1,
                $"{army.Length} returns went Unknown to Visible to Tracked, first tank moved {advance:0.0} units while tracked");

            world.Issue(Order(engineer, ActionKind.Stop));
            world.Issue(Order(expansionEngineer, ActionKind.Stop));
            world.Issue(Order(factory, ActionKind.Upgrade, text: factory.Def.Upgrade));
            bool refitStarted = factory.Upgrade == "1.land2hq";
            bool refitFinished = Until(world, () => factory.Def.Tier == 2, 660);
            Visibility upgrading = world.Seen(0, factory);
            world.Issue(Order(scout, ActionKind.Move, Base + new Vector2(18, 8)));
            bool refitSeen = Until(world, () => cards.Describe(factory, out _, out _), 110);
            cards.Describe(factory, out string revealedTier, out _);
            Test.Check("15.29", refitStarted && refitFinished && upgrading == Visibility.Unknown && refitSeen && factory.Def.HQ
                && revealedTier.Contains("T2"),
                $"Out-of-sight refit started {refitStarted}, completed {refitFinished}, contact {upgrading}, re-scout reveals {revealedTier}, income {world.Players[1].EnergyRate:0}");

            Unit attacked = Spawn(world, 0, "0.tank1", turret.Pos + Vector2.right * 44);
            Unit flank = Spawn(world, 0, "0.tank1", turret.Pos + Vector2.right * 86);
            world.Issue(Order(turret, ActionKind.Stance));
            bool exposedFlank = Until(world, () => attacked.HP < attacked.MaxHP, 60);
            Test.Check("15.34", world.Seen(0, turret) == Visibility.Visible && turret.Def.Guns[0].Range < Vector2.Distance(turret.Pos, flank.Pos)
                && exposedFlank && flank.HP == flank.MaxHP,
                $"Visible {turret.Def.Name} range {turret.Def.Guns[0].Range:0} hit the 44-unit approach ({attacked.HP:0}/{attacked.MaxHP:0}) while the 86-unit flank stayed at {flank.HP:0}/{flank.MaxHP:0}");
        }
    }

    public partial class Game
    {
        internal bool CheckIntelCard(Unit unit, out string identity, out string work)
            => TryDescribeVisibleUnit(unit, out identity, out work);
    }
}
