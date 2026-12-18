using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Rosters
    {
        public static void Run()
        {
            CoastalExperimentals();
            HeavyExperimentals();
            AirExperimentals();
            SiegeExperimentals();
            StrategicExperimentals();
            FactionEconomy();
            FactionWarfare();
            FactionAvailability();
            ForeignEngineers();
        }

        static World Fixture(int terrain = 0, float size = 400, bool fog = false, bool allies = false, int version = Tape.CurrentVersion)
        {
            const int resolution = 21;
            var heights = new float[resolution * resolution];
            for (int i = 0; i < heights.Length; i++)
                heights[i] = terrain == 1 || terrain == 2 && i % resolution >= 10 ? -8 : 2;
            var map = new CustomMap
            {
                Size = size, Resolution = resolution, Heights = heights,
                Starts = new[] { P(28, 28), P(size - 28, size - 28), P(28, size - 28), P(size - 28, 28) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            var setup = new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox,
                Army = 0, Fog = fog, Share = true,
                StartMass = 1200, StartEnergy = 6000,
                Seats = Enumerable.Range(0, 4).Select(i => new Seat
                {
                    Name = "Roster " + i, Faction = i, Team = allies ? 0 : i, Spawn = i
                }).ToArray()
            };
            var w = new World(setup, version);
            foreach (Unit unit in w.Units) w.Remove(unit);
            return w;
        }

        static Vector2 P(float x, float y) => new Vector2(x, y);

        static Unit Add(World w, string id, float x, float y, int owner = -1) =>
            w.Add(w.Specs[id], owner < 0 ? w.Specs[id].Faction : owner, P(x, y));

        static void Issue(World w, Unit unit, ActionKind action, Vector2 p = default,
            Unit target = null, string text = "", int value = 0)
        {
            w.Issue(new Command
            {
                Kind = action, Player = unit.Owner, Ids = new[] { unit.Id }, Target = target?.Id ?? 0,
                Pos = p, Text = text, Value = value
            });
        }

        static void Step(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        static bool Until(World w, int ticks, Func<bool> done)
        {
            for (int i = 0; i < ticks && !done(); i++) w.Step(null);
            return done();
        }

        static Unit Product(World w, Unit producer, string id)
        {
            int bornAt = w.Tick;
            Issue(w, producer, ActionKind.Train, text: id);
            bool Finished() => w.Units.Any(u => !u.Dead && u.Birth >= bornAt && u.Def.Id == id && u.Owner == producer.Owner);
            return Until(w, 160, Finished) ? w.Units.First(u => !u.Dead && u.Birth >= bornAt && u.Def.Id == id && u.Owner == producer.Owner) : null;
        }

        static float Hit(Unit u) => u.MaxHP - u.HP;

        static void CoastalExperimentals()
        {
            using (var w = Fixture(2))
            {
                var walker = Add(w, "1.walker4", 157, 185);
                bool cloaked = walker.Cloaked;
                Issue(w, walker, ActionKind.Move, P(222, 185));
                bool crossed = Until(w, 220, () => walker.Pos.x > 216);
                Issue(w, walker, ActionKind.Dive);
                bool submerged = walker.Layer == Layer.Sub;
                Issue(w, walker, ActionKind.Cloak);
                Test.Check("18.01", !cloaked && !walker.Cloaked && crossed && submerged && walker.Def.Stealth,
                    $"Night Estuary crossed from land to x {walker.Pos.x:0.0}, dived to {walker.Layer}, and remained uncloaked.");
            }

            using (var w = Fixture(2))
            {
                var platform = Add(w, "0.breakwater4", 158, 158);
                Issue(w, platform, ActionKind.Move, P(235, 158));
                bool crossed = Until(w, 275, () => platform.Pos.x > 227);
                Issue(w, platform, ActionKind.Stop);
                Issue(w, platform, ActionKind.Train, text: "0.tank2");
                Step(w, 90);
                bool held = platform.Queue.Count > 0 && !w.Units.Any(u => !u.Dead && u.Def.Id == "0.tank2");
                Issue(w, platform, ActionKind.Move, P(150, 158));
                bool returned = Until(w, 330, () => platform.Pos.x < 155);
                Issue(w, platform, ActionKind.Stop);
                bool deployed = Until(w, 250, () => w.Units.Any(u => !u.Dead && u.Def.Id == "0.tank2"));
                Test.Check("18.04", crossed && held && returned && deployed,
                    $"Queue held underwater {held}, reached land {returned}, deployed on land {deployed}.");
            }

            using (var w = Fixture(1))
            {
                var carrier = Add(w, "1.carrier4", 120, 110);
                Issue(w, carrier, ActionKind.Train, text: "1.fighter1");
                Step(w, 3);
                float work = carrier.Project;
                Issue(w, carrier, ActionKind.Dive);
                bool dived = carrier.Layer == Layer.Sub;
                var frigate = Add(w, "0.frigate1", 120, 149);
                bool attacked = Until(w, 35, () => w.Shots.Any(s => s.Source == carrier.Id && s.Gun.Kind == ShotKind.Torpedo));
                float submergedWork = carrier.Project;
                bool keptQueue = carrier.Queue.Count == 1;
                Issue(w, carrier, ActionKind.Dive);
                bool launched = Until(w, 100, () => w.Units.Any(u => u.Owner == 1 && u.Def.Id == "1.fighter1"));
                Test.Check("18.07", dived && attacked && work > 0 && Mathf.Approximately(work, submergedWork)
                    && keptQueue && carrier.Layer == Layer.Naval && launched,
                    $"Below the Wake fired a torpedo submerged, held production at {submergedWork:P1} from {work:P1}, then surfaced and launched a fighter: {launched}. Frigate hull {frigate.HP:0.0}.");
            }

            using (var w = Fixture(1))
            {
                var ark = Add(w, "2.ark4", 125, 110);
                var frigate = Add(w, "0.frigate1", 125, 157);
                bool beam = Until(w, 25, () => Hit(frigate) > 0 && w.Flashes.Any(f => f.Kind == "beam" && f.Owner == 2));
                float damage = Hit(frigate);
                var ship = Product(w, ark, "2.frigate1");
                Test.Check("18.08", ship != null && ship.Layer == Layer.Naval && w.Map.Height(ship.Pos) < 0
                    && beam,
                    $"Floating Meridian fought from water and dealt {damage:0.0} beam damage. Produced naval escort: {ship != null}. Shield charge {ark.Shield:0.0}.");
            }
        }

        static void HeavyExperimentals()
        {
            using (var w = Fixture())
            {
                var coil = Add(w, "3.behemoth4", 125, 90);
                var victim = Add(w, "1.heavy3", 125, 136);
                victim.Stance = 2;
                float before = Vector2.Distance(coil.Pos, victim.Pos);
                bool slowed = Until(w, 45, () => victim.SlowedUntil > w.Tick);
                Test.Check("18.02", slowed && Hit(victim) > 0 && Mathf.Abs(before-Vector2.Distance(coil.Pos,victim.Pos)) < .1f,
                    $"Furnace Coil inflicted {Hit(victim):0.0} damage and slowed its target without displacing it.");
            }

            using (var w = Fixture())
            {
                var bastion = Add(w, "0.bastion4", 125, 90);
                var victim = Add(w, "1.gen2", 125, 180);
                var scout = Product(w, bastion, "0.scout1");
                bool hit = Until(w, 90, () => Hit(victim) > 0);
                Issue(w, bastion, ActionKind.Move, P(145, 90));
                bool moved = Until(w, 130, () => bastion.Pos.x > 138);
                Test.Check("18.03", scout != null && hit && moved && bastion.Shield > 0,
                    $"Marching Foundry produced a scout, hit a generator 90 units away for {Hit(victim):0.0}, and moved to x {bastion.Pos.x:0.0} with {bastion.Shield:0.0} shield.");
            }

            using (var w = Fixture())
            {
                var walker = Add(w, "3.walker4", 155, 154);
                var close = Add(w, "0.tank1", 155, 163);
                var distant = Add(w, "0.tank1", 155, 195);
                w.Kill(walker);
                Step(w, 1);
                Test.Check("18.09", close.Dead && !distant.Dead && Hit(distant) == 0,
                    $"Walking Caldera's death killed a tank 9 units away. The tank at 41 units retained {distant.HP:0.0} hull.");
            }
        }

        static void AirExperimentals()
        {
            using (var w = Fixture())
            {
                var carrier = Add(w, "2.flyingcarrier4", 118, 115);
                var victim = Add(w, "0.gen2", 118, 131);
                bool cut = Until(w, 18, () => w.Flashes.Any(f => f.Kind == "beam" && f.Owner == 2 && f.Pos.y - f.End.y > 10));
                var wing = Product(w, carrier, "2.fighter1");
                Test.Check("18.05", cut && Hit(victim) > 0 && wing?.Layer == Layer.Air,
                    $"Sunline hit a ground generator from altitude {carrier.Y:0.0} for {Hit(victim):0.0} and launched a fighter: {wing != null}.");
            }

            using (var w = Fixture())
            {
                var gunship = Add(w, "3.gunship4", 118, 115);
                var victim = Add(w, "0.heavy3", 118, 146);
                Issue(w, victim, ActionKind.Stance, value: 2);
                gunship.HP -= 600;
                float before = gunship.HP;
                bool attacked = Until(w, 75, () => Hit(victim) >= 300);
                Test.Check("18.06", attacked && gunship.Layer == Layer.Air && gunship.HP > before,
                    $"Scoriac Crown damaged heavy armor by {Hit(victim):0.0} and regenerated {gunship.HP - before:0.0} hull in {w.Tick} ticks.");
            }

            using (var w = Fixture(version: 23))
            {
                var bomber = Add(w, "0.bomber4", 124, 105);
                var a = Add(w, "1.gen1", 124, 133);
                var b = Add(w, "1.gen1", 128, 133);
                bool released = Until(w, 30, () => w.Shots.Any(s => s.Source == bomber.Id && s.Gun.Kind == ShotKind.Bomb));
                Step(w, 55);
                Test.Check("18.10", released && a.Dead && b.Dead && bomber.Layer == Layer.Air,
                    $"Kingspan released an aerial bomb and destroyed plants four units apart: {a.Dead} and {b.Dead}.");
            }
        }

        static void SiegeExperimentals()
        {
            using (var w = Fixture(size: 800))
            {
                var battery = Add(w, "2.supergun4", 118, 80);
                var victim = Add(w, "0.gen3", 118, 675);
                Issue(w, battery, ActionKind.Ground, victim.Pos);
                bool fired = Until(w, 60, () => w.Shots.Any(s => s.Source == battery.Id));
                bool hit = Until(w, 120, () => Hit(victim) > 0);
                Test.Check("18.11", fired && hit, $"Meridian Driver fired over 595 units and hit for {Hit(victim):0.0} hull.");
            }

            using (var w = Fixture(size: 800))
            {
                var rain = Add(w, "0.supergun4", 105, 100);
                var battery = Add(w, "2.supergun4", 690, 100);
                Issue(w, rain, ActionKind.Ground, P(105, 431));
                Issue(w, battery, ActionKind.Ground, P(690, 431));
                var launched = new HashSet<Shot>();
                for (int i = 0; i < 300; i++)
                {
                    w.Step(null);
                    foreach (Shot shot in w.Shots) launched.Add(shot);
                }
                int quick = launched.Count(s => s.Source == rain.Id);
                int slow = launched.Count(s => s.Source == battery.Id);
                Test.Check("18.12", quick == 18 && slow == 4,
                    $"At 331 units, Copper Rain launched {quick} shells in 30 seconds compared with {slow} from Meridian Driver.");
            }
        }

        static void StrategicExperimentals()
        {
            using (var w = Fixture(size: 800, version: 23))
            {
                var silo = Add(w, "2.silo4", 110, 105);
                var old = Add(w, "0.silo3", 690, 105);
                var actual = Add(w, "3.gen3", 110, 710);
                Add(w, "2.gen3", 50, 50);
                Add(w, "2.mex3", 65, 50);
                Issue(w, silo, ActionKind.Ammo);
                bool loaded = Until(w, 1280, () => silo.Ammo == 1);
                Test.Check("18.15", loaded && w.AmmoCapacity(silo) == 5,
                    $"Skyline Relay completed a strategic warhead in {w.Tick * World.Dt:0.0} seconds and holds {w.AmmoCapacity(silo)}.");
                silo.Ammo = old.Ammo = 2;
                Issue(w, silo, ActionKind.Missile, actual.Pos);
                Issue(w, old, ActionKind.Missile, P(690, 710));
                bool strategic = w.Shots.Any(s => s.Source == silo.Id && s.Gun.Kind == ShotKind.Nuke);
                Step(w, 45);
                Issue(w, silo, ActionKind.Missile, actual.Pos);
                Issue(w, old, ActionKind.Missile, P(690, 710));
                int rapidAmmo = silo.Ammo, oldAmmo = old.Ammo;
                Until(w, 125, () => actual.Dead);
                Test.Check("18.13 18.15", strategic && rapidAmmo == 0 && oldAmmo == 1 && actual.Dead,
                    $"Skyline Relay fired twice in 4.5 seconds versus once for a standard silo, and destroyed a target 605 units away: {actual.Dead}.");
            }

            using (var w = Fixture())
            {
                var reactor = Add(w, "3.reactor4", 115, 115);
                Add(w, "0.gen3", 225, 225);
                Add(w, "0.mex3", 245, 225);
                Step(w, 1);
                float mass = w.Players[3].MassRate, power = w.Players[3].EnergyRate;
                float ordinaryMass = w.Players[0].MassRate, ordinaryPower = w.Players[0].EnergyRate;
                Issue(w, reactor, ActionKind.Toggle);
                Step(w, 1);
                Test.Check("18.14", mass > 4 * ordinaryMass && power > 4 * ordinaryPower &&
                    w.Players[3].MassRate == 0 && w.Players[3].EnergyRate == 0,
                    $"Living Hearth delivered {mass:0.0} mass and {power:0.0} energy per second versus {ordinaryMass:0.0} and {ordinaryPower:0.0} from top-tier standard sources.");
            }
        }

        static void FactionEconomy()
        {
            using var w = Fixture(allies: true);
            var yards = new Unit[4];
            var works = new Unit[4];
            var engineers = new Unit[4];
            for (int i = 0; i < 4; i++)
            {
                float x = 48 + i * 81;
                yards[i] = Add(w, i + ".land1", x, 65);
                works[i] = Add(w, i + ".land2hq", x, 174);
                engineers[i] = Add(w, i + ".engineer2", x, 260);
                Add(w, i + ".gen3", x - 20, 67);
                Add(w, i + ".mex3", x - 20, 77);
                Issue(w, engineers[i], ActionKind.Build, P(x, 265), text: i + ".wall1");
                Issue(w, yards[i], ActionKind.Upgrade);
                Issue(w, works[i], ActionKind.Upgrade);
            }
            Step(w, 3);
            float[] walls = engineers.Select(u => w.Get(u.First?.Target ?? 0)?.Progress ?? 0).ToArray();
            Test.Check("19.01 19.06", yards[0].MaxHP > yards[1].MaxHP && yards[0].MaxHP > yards[2].MaxHP &&
                walls[0] > walls[1] && walls[0] > walls[2] && engineers[2].Def.Reach > engineers[0].Def.Reach,
                $"Murican yard hull {yards[0].MaxHP:0} versus Cybraig {yards[1].MaxHP:0}. Wall progress Murican {walls[0]:P1}, Cybraig {walls[1]:P1}, Iskur {walls[2]:P1}. Iskur engineer reach {engineers[2].Def.Reach:0}.");
            int[] advanced = new int[4], elite = new int[4];
            for (int i = 0; i < 1250 && elite.Any(t => t == 0); i++)
            {
                w.Step(null);
                for (int f = 0; f < 4; f++)
                {
                    if (advanced[f] == 0 && yards[f].Def.Tier == 2) advanced[f] = w.Tick;
                    if (elite[f] == 0 && works[f].Def.Tier == 3) elite[f] = w.Tick;
                }
            }
            Test.Check("19.16", advanced.All(t => t > 0) && elite.All(t => t > 0) &&
                advanced[0] == advanced.Min() && elite[2] == elite.Min() && advanced.Distinct().Count() >= 3,
                $"Actual HQ II completion ticks: {string.Join(", ", advanced)}. HQ III completion ticks: {string.Join(", ", elite)}.");
            var energy = w.Players.Select(player => player.EnergyRate).ToArray();
            Test.Check("19.14", energy.Distinct().Count() >= 3,
                $"Each faction operated its own upgraded power grid. Measured energy per second: {string.Join(", ", energy.Select(e => e.ToString("0.0")))}.");
        }

        static void FactionWarfare()
        {
            using (var w = Fixture(2))
            {
                var scouts = new Unit[4];
                for (int i = 0; i < 4; i++)
                {
                    scouts[i] = Add(w, i + ".scout1", 160, 45 + i * 72);
                    Issue(w, scouts[i], ActionKind.Move, P(232, scouts[i].Pos.y));
                }
                Step(w, 190);
                Test.Check("19.02 19.03 19.08", scouts[0].Pos.x < 200 && scouts[1].Pos.x > 211 &&
                    scouts[2].Pos.x > 211 && scouts[3].Pos.x < 200 && scouts[2].Layer == Layer.Hover,
                    $"Identical coastal movement orders ended at x {string.Join(", ", scouts.Select(u => u.Pos.x.ToString("0.0")))}; Cybraig crossed amphibiously and Iskur hovered.");
            }

            using (var w = Fixture())
            {
                string[] kinds = new string[4];
                float[] damage = new float[4];
                var tanks = new Unit[4];
                for (int i = 0; i < 4; i++)
                {
                    float x = 55 + 84 * i;
                    tanks[i] = Add(w, i + ".tank1", x, 55);
                    var target = Add(w, ((i + 1) % 4) + ".engineer3", x, 77);
                    Until(w, 8, () => Hit(target) > 0 || w.Shots.Any(s => s.Source == tanks[i].Id));
                    Shot shot = w.Shots.FirstOrDefault(s => s.Source == tanks[i].Id);
                    kinds[i] = shot != null ? shot.Gun.Kind.ToString()
                        : w.Flashes.Any(f => f.Owner == i && f.Kind == "beam") && Hit(target) > 0 ? "Beam" : "none";
                    Until(w, 28, () => Hit(target) > 0);
                    damage[i] = Hit(target);
                    w.Remove(target);
                    Issue(w, tanks[i], ActionKind.Stance, value: 2);
                }
                tanks[0].HP -= 80;
                tanks[3].HP -= 80;
                float before = tanks[3].HP;
                Step(w, 25);
                Test.Check("19.03 19.09", kinds.SequenceEqual(new[] { "Bolt", "Rocket", "Beam", "Shell" }) && damage.All(d => d > 0),
                    $"Tier-one tanks actually fired {string.Join(", ", kinds)}, dealing first-hit damage {string.Join(", ", damage.Select(d => d.ToString("0.0")))}.");
                Test.Check("19.04", tanks[3].MaxHP == 280 && tanks[0].MaxHP == 300 && tanks[3].HP > before + 1 && Hit(tanks[0]) == 80,
                    $"Xebyll tank had {tanks[3].MaxHP:0} hull versus Murican {tanks[0].MaxHP:0} and regenerated {tanks[3].HP - before:0.0} in 2.5 seconds.");
            }

            using (var w = Fixture(allies: true))
            {
                var shields = Enumerable.Range(0, 4).Select(i => Add(w, i + ".shield2", 55 + i * 80, 100)).ToArray();
                foreach (var shield in shields) shield.Shield -= 300;
                float[] before = shields.Select(s => s.Shield).ToArray();
                Step(w, 10);
                float[] recharge = shields.Select((s, i) => s.Shield - before[i]).ToArray();
                var expected = new float[] { 120, 45, 138, 153 };
                bool rates = recharge.Select((amount, i) => Mathf.Abs(amount - expected[i])).All(error => error < .02f);
                Test.Check("19.10", rates && shields[0].Shield > shields[1].Shield &&
                    shields[2].Def.Bubble > shields[0].Def.Bubble,
                    $"After identical depletion, recharged {string.Join(", ", recharge.Select(v => v.ToString("0")))} in one second. Iskur dome radius {shields[2].Def.Bubble:0}, Murican {shields[0].Def.Bubble:0}.");
            }

            using (var w = Fixture(fog: true))
            {
                var advanced = Add(w, "1.radar2", 44, 65);
                var basic = Add(w, "0.radar1", 44, 265);
                var east = Add(w, "2.gen1", 275, 65);
                var west = Add(w, "2.gen1", 275, 265);
                Step(w, 32);
                Visibility covered = w.Seen(1, east), uncovered = w.Seen(0, west);
                Test.Check("19.11", advanced.Powered && basic.Powered && covered >= Visibility.Unknown && uncovered == Visibility.Hidden,
                    $"At the same 231-unit range, T2 radar reported {covered} and T1 radar reported {uncovered}.");
            }

            using (var w = Fixture(1))
            {
                var cutwater = Add(w, "1.destroyer2", 150, 150);
                var stonewake = Add(w, "0.destroyer2", 260, 150);
                Issue(w, cutwater, ActionKind.Dive);
                Issue(w, stonewake, ActionKind.Dive);
                var victim = Add(w, "2.frigate1", 150, 181);
                bool torpedo = Until(w, 32, () => w.Shots.Any(s => s.Source == cutwater.Id && s.Gun.Kind == ShotKind.Torpedo));
                Test.Check("19.12 19.18", cutwater.Layer == Layer.Sub && stonewake.Layer == Layer.Naval && torpedo,
                    $"Cybraig's destroyer became {cutwater.Layer} and fired submerged: {torpedo}. Murican destroyer remained {stonewake.Layer}. Target hull {victim.HP:0}.");
            }

            using (var w = Fixture())
            {
                var wings = Enumerable.Range(0, 4).Select(i => Add(w, i + ".fighter1", 48 + i * 82, 70)).ToArray();
                foreach (Unit wing in wings) Issue(w, wing, ActionKind.Move, wing.Pos + P(0, 155));
                Step(w, 40);
                Test.Check("19.15", wings[1].Pos.y > wings[0].Pos.y && wings[0].Pos.y > wings[3].Pos.y
                    && wings.All(u => u.Def.Guns[0].Range == 25 * 500f / 256f) && wings[3].MaxHP > wings[1].MaxHP,
                    $"Fighter travel after four seconds: {string.Join(", ", wings.Select(u => (u.Pos.y - 70).ToString("0.0")))}. Iskur range {wings[2].Def.Guns[0].Range:0}, Xebyll hull {wings[3].MaxHP:0}.");
            }

            using (var w = Fixture(allies: true))
            {
                var commanders = Enumerable.Range(0, 4).Select(i => Add(w, i + ".commander", 48 + i * 80, 70)).ToArray();
                Enhancement[] excluded = { Enhancement.Cloak, Enhancement.Teleport, Enhancement.Torpedo, Enhancement.Missile };
                bool distinct = true;
                for (int i = 0; i < commanders.Length; i++)
                {
                    var commander = commanders[i];
                    Add(w, i + ".gen2", commander.Pos.x, commander.Pos.y + 20);
                    Issue(w, commander, ActionKind.Enhance, value: (int)excluded[i]);
                    distinct &= commander.Enhancing == Enhancement.None && w.CanEnhance(commander, Enhancement.Stealth);
                    Issue(w, commander, ActionKind.Enhance, value: (int)Enhancement.Special);
                }
                bool installed = Until(w, 620, () => commanders.All(u => u.Has(Enhancement.Special)));
                commanders[1].HP -= 300;
                float before = commanders[1].HP;
                Step(w, 10);
                Test.Check("19.05", distinct && installed && commanders[1].HP - before > commanders[1].Def.Regen + 10,
                    $"Faction exclusions are {string.Join(", ", excluded)}. All four installed Special: {installed}. Cybraig regenerated {commanders[1].HP - before:0.0} in one second.");
            }
        }

        static void FactionAvailability()
        {
            using (var w = Fixture(allies: true))
            {
                int accessible = 0, rejectedForeign = 0, laid = 0, total = 0;
                string[] projects = { "0.breakwater4", "1.walker4", "2.flyingcarrier4", "3.reactor4" };
                for (int faction = 0; faction < 4; faction++)
                {
                    int f = faction;
                    float x = 55 + f * 80;
                    var builder = Add(w, f + ".engineer3", x, 75);
                    var lower = Add(w, f + ".engineer2", x, 120);
                    foreach (Spec spec in w.Specs.Values.Where(d => d.Tier == 4))
                    {
                        if (spec.Faction != f)
                        {
                            if (!w.CanMake(builder, spec)) rejectedForeign++;
                            continue;
                        }
                        total++;
                        if (w.CanMake(builder, spec) && !w.CanMake(lower, spec)) accessible++;
                    }
                    Issue(w, builder, ActionKind.Build, P(x, 87), text: projects[f]);
                    Step(w, 3);
                    if (w.Units.Any(u => !u.Dead && u.Def.Id == projects[f] && u.Owner == f && u.Progress > 0)) laid++;
                }
                Test.Check("19.07 19.13", total >= 16 && accessible == total && rejectedForeign == total * 3 && laid == 4,
                    $"Tier-three engineers could start all {accessible}/{total} own-faction experimentals, rejected {rejectedForeign} foreign designs, and started {laid} distinct field projects.");
            }

            using (var w = Fixture(allies: true))
            {
                float[] early = new float[4], elite = new float[4];
                for (int i = 0; i < 4; i++)
                {
                    float x = 45 + 85 * i;
                    Add(w, i + ".gen1", x, 125);
                    var yard = Add(w, i + ".land1", x, 105);
                    var player = w.Players[i];
                    float before = player.Mass;
                    var light = Product(w, yard, i + ".tank1");
                    early[i] = light == null ? 0 : light.MaxHP / Mathf.Max(1, before - player.Mass);
                    var hq = Add(w, i + ".land3hq", x, 255);
                    before = player.Mass;
                    Issue(w, hq, ActionKind.Train, text: i + ".heavy3");
                    bool ready = Until(w, 300, () => w.Units.Any(u => u.Def.Id == i + ".heavy3" && u.Owner == i));
                    var heavy = ready ? w.Units.First(u => u.Def.Id == i + ".heavy3" && u.Owner == i) : null;
                    elite[i] = heavy == null ? 0 : heavy.MaxHP / Mathf.Max(1, before - player.Mass);
                }
                Test.Check("19.17", early.All(e => e > 0) && elite.All(e => e > 0) &&
                    early[0] > early[1] && elite[1] > elite[0] && elite[0] > elite[3] && elite[3] > elite[2],
                    $"Measured hull per mass spent on light tanks: {string.Join(", ", early.Select(v => v.ToString("0.00")))}. Elite tanks: {string.Join(", ", elite.Select(v => v.ToString("0.00")))}.");
            }
        }

        static void ForeignEngineers()
        {
            using (var w = Fixture(allies: true))
            {
                var foreign = Add(w, "2.engineer1", 80, 85);
                Issue(w, foreign, ActionKind.Gift, value: 0);
                Issue(w, foreign, ActionKind.Build, P(80, 97), text: "2.land1");
                bool built = Until(w, 230, () => w.Units.Any(u => u.Owner == 0 && u.Def.Id == "2.land1" && u.Ready));
                Test.Check("19.18", foreign.Owner == 0 && foreign.Def.Faction == 2 && built,
                    $"A gifted Iskur engineer retained faction {foreign.Def.Faction} under Murican ownership and completed an Iskur factory: {built}.");
            }

            using (var w = Fixture())
            {
                var captor = Add(w, "0.engineer3", 80, 85);
                var foreign = Add(w, "1.engineer1", 80, 94);
                Issue(w, captor, ActionKind.Capture, target: foreign);
                bool captured = Until(w, 90, () => foreign.Owner == 0);
                Issue(w, foreign, ActionKind.Build, P(80, 106), text: "1.land1");
                bool built = Until(w, 230, () => w.Units.Any(u => u.Owner == 0 && u.Def.Id == "1.land1" && u.Ready));
                Test.Check("19.18", captured && foreign.Def.Faction == 1 && built,
                    $"A captured Cybraig engineer retained faction {foreign.Def.Faction} and completed a Cybraig factory for its new owner: {built}.");
            }
        }
    }
}
