using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Transport
    {
        public static void Run()
        {
            SurfaceMotion();
            Traversal();
            FlightAndFuel();
            IdleFighter();
            Dogfight();
            Reacquire();
            Squadron();
            Staging();
            ShipStaging();
            DeckParking();
            AircraftWeapons();
            AirIntelligence();
            AirliftLimits();
            CargoAndExpansion();
            SlingTransfers();
            CommanderLift();
            Ferry();
            Crash();
            TeamAirCover();
        }

        private static World Fixture(bool fog = false, bool channel = false, bool ocean = false, int version = Tape.CurrentVersion)
        {
            const int side = 31;
            var map = new CustomMap
            {
                Size = 300, Resolution = side, Heights = new float[side * side],
                Starts = new[] { new Vector2(35, 245), new Vector2(245, 245), new Vector2(35, 275) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                    map.Heights[y * side + x] = ocean || channel && x >= 10 && x <= 17 ? -8
                        : channel && (x == 9 || x == 18) ? -3 : 2;
            var world = new World(new Setup
            {
                Army = 0, Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Fog = fog, Seats = new[]
                {
                    new Seat { Name = "Fleet", Faction = 0, Team = 0 },
                    new Seat { Name = "Opposition", Faction = 1, Team = 1, Spawn = 1 },
                    new Seat { Name = "Team partner", Faction = 2, Team = 0, Spawn = 2 }
                }
            }, version);
            foreach (Unit unit in world.Units)
                world.Remove(unit);
            return world;
        }

        private static Unit Add(World world, string key, int owner, float x, float y) =>
            world.Add(world.Specs[key], owner, new Vector2(x, y));

        private static void Send(World world, Unit unit, ActionKind action, Vector2 point = default, int target = 0,
            bool append = false, string text = "") =>
            world.Issue(new Command { Player = unit.Owner, Ids = new[] { unit.Id }, Kind = action, Pos = point, Target = target, Append = append, Text = text });

        private static int Wait(World world, int ticks, Func<bool> done)
        {
            int i = 0;
            while (i < ticks && !done())
            {
                world.Step(null);
                i++;
            }
            return i;
        }

        private static void Step(World world, int ticks) => Wait(world, ticks, () => false);

        private static void SurfaceMotion()
        {
            using var world = Fixture();
            Unit tank = Add(world, "0.tank1", 0, 35, 45);
            Send(world, tank, ActionKind.Move, new Vector2(35, 140));
            world.Step(null);
            float first = tank.Velocity.magnitude;
            Step(world, 30);
            float cruise = tank.Velocity.magnitude;
            Test.Check("10.14", first > 0 && first < cruise && Mathf.Abs(cruise - tank.Def.Speed) < .05f,
                $"Tank speed rose from {first:0.00} on the first tick to {cruise:0.00} at cruise");

            Send(world, tank, ActionKind.Stop);
            world.Step(null);
            float coast = tank.Velocity.magnitude;
            Step(world, 15);
            Test.Check("10.15", coast > 0 && coast < cruise && tank.Velocity.magnitude < .01f,
                $"Stop reduced speed from {cruise:0.00} to {coast:0.00} on its first tick and then to {tank.Velocity.magnitude:0.00}");

            Send(world, tank, ActionKind.Move, tank.Pos + new Vector2(45, 0));
            float before = tank.Facing;
            world.Step(null);
            float turn = Mathf.Abs(Mathf.DeltaAngle(before, tank.Facing));
            Step(world, 40);
            Test.Check("10.16", turn > 1 && turn <= tank.Def.Turn * World.Dt + .01f && Mathf.Abs(Mathf.DeltaAngle(90, tank.Facing)) < 8,
                $"Tank turned {turn:0.0} degrees in one tick and ended at heading {tank.Facing:0.0} on a 90-degree order");

            Unit second = Add(world, "0.tank1", 0, 25, 205);
            Unit factory = world.Add(world.Find(0, Role.Factory, 1, Branch.Land), 0, new Vector2(40, 205));
            Vector2 goal = new Vector2(72, 205);
            Send(world, second, ActionKind.Move, goal);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < 300 && second.First != null; i++)
            {
                world.Step(null);
                nearest = Mathf.Min(nearest, Vector2.Distance(second.Pos, factory.Pos));
            }
            float radii = second.Def.Radius + factory.Def.Radius;
            Test.Check("10.17", second.First == null && Vector2.Distance(second.Pos, goal) < 2 && nearest >= radii - .03f,
                $"Tank detoured past its factory with closest approach {nearest:0.00} against combined footprints {radii:0.00} and reached X {second.Pos.x:0.0}");
        }

        private static void Traversal()
        {
            using var world = Fixture(channel: true);
            Unit land = Add(world, "0.scout1", 0, 72, 55);
            Unit amphibious = Add(world, "1.scout1", 1, 72, 105);
            Unit hover = Add(world, "2.scout1", 2, 72, 155);
            Unit frigate = world.Add(world.Find(0, Role.Frigate), 0, new Vector2(133, 35));
            foreach (Unit unit in new[] { land, amphibious, hover })
                Send(world, unit, ActionKind.Move, new Vector2(208, unit.Pos.y));
            Send(world, frigate, ActionKind.Move, new Vector2(135, 174));
            Step(world, 650);
            Test.Check("10.18", land.Pos.x < 95 && amphibious.Pos.x > 204 && hover.Pos.x > 204
                && frigate.Pos.y > 171 && world.Map.Height(frigate.Pos) < -2,
                $"Channel crossing ended at X {land.Pos.x:0.0} for land, {amphibious.Pos.x:0.0} for amphibious and {hover.Pos.x:0.0} for hover. The frigate followed the channel to Z {frigate.Pos.y:0.0}");
        }

        private static void FlightAndFuel()
        {
            using var world = Fixture();
            Unit fighter = Add(world, "0.fighter1", 0, 145, 130);
            Send(world, fighter, ActionKind.Patrol, new Vector2(145, 215));
            float fuel = fighter.Fuel;
            float path = 0, largestTurn = 0, smallestStep = float.PositiveInfinity, smallestRadius = float.PositiveInfinity;
            for (int i = 0; i < 95; i++)
            {
                Vector2 previous = fighter.Pos;
                float heading = fighter.Facing;
                world.Step(null);
                float traveled = Vector2.Distance(previous, fighter.Pos);
                float turned = Mathf.Abs(Mathf.DeltaAngle(heading, fighter.Facing));
                path += traveled;
                largestTurn = Mathf.Max(largestTurn, turned);
                if (i > 30)
                {
                    smallestStep = Mathf.Min(smallestStep, traveled);
                    if (turned > 1)
                        smallestRadius = Mathf.Min(smallestRadius, traveled / (2 * Mathf.Sin(turned * Mathf.Deg2Rad * .5f)));
                }
            }
            Test.Check("14.01", fighter.First?.Kind == ActionKind.Patrol && fighter.Y - world.Map.Height(fighter.Pos) > 8
                && path > 105 && smallestStep > 1,
                $"Patrolling interceptor flew {path:0.0} units aloft and its shortest step after takeoff was {smallestStep:0.00}");
            float expectedRadius = fighter.Def.Speed / (fighter.Def.Turn * Mathf.Deg2Rad);
            Test.Check("14.02", largestTurn > 2 && largestTurn < fighter.Def.Turn * World.Dt + .02f
                && smallestRadius > expectedRadius - .1f && smallestRadius < expectedRadius * 1.2f,
                $"At cruise the tightest turn radius was {smallestRadius:0.0} units with a peak heading change of {largestTurn:0.0} degrees per tick");
            Test.Check("14.03", Mathf.Abs(fighter.Fuel - (fuel - 9.5f)) < .03f,
                $"Over 95 flight ticks fuel fell from {fuel:0.0} to {fighter.Fuel:0.0} seconds");
            float poweredSpeed = fighter.Velocity.magnitude, poweredY = fighter.Y;
            fighter.Fuel = 0;
            Step(world, 40);
            Test.Check("14.04", fighter.Fuel == 0 && fighter.Velocity.magnitude > 0
                && fighter.Velocity.magnitude < poweredSpeed * .6f && fighter.Y < poweredY - 4,
                $"Out of fuel the interceptor still flew and slowed from {poweredSpeed:0.0} to {fighter.Velocity.magnitude:0.0} at altitude {fighter.Y:0.0} versus {poweredY:0.0}");
        }

        private static void IdleFighter()
        {
            using var world = Fixture();
            Unit fighter = Add(world, "0.fighter3", 0, 115, 95);
            float Height() => fighter.Y - world.Map.Height(fighter.Pos);
            bool Parked() => fighter.First == null && Height() >= 0 && Height() < 1 && fighter.Velocity.magnitude < .01f;
            Step(world, 100);
            Vector2 stand = fighter.Pos;
            float fuel = fighter.Fuel;
            bool landed = Parked();
            Step(world, 50);
            float drift = Vector2.Distance(stand, fighter.Pos);
            Test.Check("14.01 14.03", landed && Parked() && drift < .01f && fighter.Fuel == fuel,
                $"The idle fighter settled {Height():0.00} above the ground and drifted {drift:0.00} units in five seconds, using {fuel - fighter.Fuel:0.0} fuel");

            Vector2 destination = stand + Vector2.up * 85;
            Send(world, fighter, ActionKind.Move, destination);
            Wait(world, 60, () => Height() > 8);
            bool launched = Height() > 8 && fighter.Fuel < fuel;
            Wait(world, 180, Parked);
            Test.Check("14.01", launched && Parked() && Vector2.Distance(fighter.Pos, destination) < 20,
                $"A move order relaunched the parked fighter and it settled {Vector2.Distance(fighter.Pos, destination):0.0} units from its destination");

            fighter.Stance = 2;
            Unit contact = Add(world, "1.transport1", 1, fighter.Pos.x, fighter.Pos.y + 12);
            Step(world, 15);
            bool held = Parked() && fighter.Mounts[0].Sequence == 0;
            fighter.Stance = 0;
            Wait(world, 120, () => fighter.Mounts[0].Sequence > 0);
            float firstShot = Height();
            Wait(world, 50, () => contact.HP < contact.MaxHP);
            Test.Check("14.09", held && firstShot > 1 && contact.HP < contact.MaxHP,
                $"Hold fire kept the fighter parked ({held}). After release it first fired at height {firstShot:0.0} and dealt {contact.MaxHP - contact.HP:0.0} damage");
        }

        private static void Dogfight()
        {
            using var world = Fixture();
            Unit left = Add(world, "0.fighter3", 0, 135, 150);
            Unit right = Add(world, "0.fighter3", 1, 165, 150);
            left.Facing = -120;
            right.Facing = 120;
            float Gap() => Vector2.Distance(left.Pos, right.Pos);
            Wait(world, 90, () => Gap() < 12);
            float pass = Gap();
            Wait(world, 60, () => Gap() > 24);
            float separation = Gap();
            Wait(world, 110, () => Gap() < 15);
            Test.Check("14.02 14.09", pass < 12 && separation > 24 && Gap() < 15 && !left.Dead && !right.Dead
                && left.HP < left.MaxHP && right.HP < right.MaxHP,
                $"Two outward-facing fighters closed to {pass:0.0}, separated to {separation:0.0} and returned to {Gap():0.0} by tick {world.Tick}. Hull losses were {left.MaxHP - left.HP:0.0} and {right.MaxHP - right.HP:0.0}");
        }

        private static void Reacquire()
        {
            using var w = Fixture(fog: true);
            Unit a = Add(w, "0.fighter3", 0, 121, 148);
            Unit b = Add(w, "0.fighter3", 1, 179, 152);
            a.Facing = -90;
            b.Facing = 90;
            bool lost = false, returned = false;
            for (int i = 0; i < 150 && !a.Dead && !b.Dead; i++)
            {
                w.Step(null);
                Visibility contact = w.Seen(a.Owner, b);
                if (contact == Visibility.Hidden) lost = true;
                if (lost && contact == Visibility.Visible) returned = true;
            }
            Test.Check("14.09", lost && returned && a.HP < a.MaxHP && b.HP < b.MaxHP,
                $"Fighters lost visual contact ({lost}), saw each other again ({returned}) and exchanged {a.Mounts[0].Sequence} and {b.Mounts[0].Sequence} shots.");
        }

        private static void Squadron()
        {
            using var w = Fixture();
            Unit factory = w.Add(w.Find(0, Role.Factory, 1, Branch.Air), 0, new Vector2(150, 150));
            Unit[] wing = Enumerable.Range(0, 12).Select(i => Add(w, "0.fighter1", 0, 150, 150)).ToArray();
            Step(w, 160);
            bool clear = wing.All(u => Vector2.Distance(u.Pos, factory.Pos) > u.Def.Radius + factory.Def.Radius &&
                wing.All(v => u == v || Vector2.Distance(u.Pos, v.Pos) > u.Def.Radius + v.Def.Radius));
            int parked = wing.Count(u => u.Y < 3 && u.Velocity.magnitude < .01f);
            Test.Check("14.01", parked == wing.Length && clear,
                $"{parked} of {wing.Length} fighters landed clear of their factory and one another. Separate spaces {clear}.");
        }

        private static void Staging()
        {
            using var world = Fixture();
            Unit pad = world.Add(world.Find(0, Role.Staging), 0, new Vector2(117, 85));
            Unit plane = Add(world, "0.fighter1", 0, 72, 79);
            plane.Fuel = 0;
            plane.HP *= .45f;
            float damaged = plane.HP, closest = float.PositiveInfinity;
            int ticks = 0;
            for (; ticks < 255 && (plane.Fuel < plane.Def.Fuel * .98f || plane.HP < plane.MaxHP - 1); ticks++)
            {
                world.Step(null);
                closest = Mathf.Min(closest, Vector2.Distance(plane.Pos, pad.Pos));
            }
            Test.Check("14.05 14.06", closest < pad.Def.Radius && plane.Fuel >= plane.Def.Fuel * .98f && plane.HP >= plane.MaxHP - 1,
                $"The uncommanded aircraft approached the staging pad to {closest:0.00} and reached {plane.Fuel:0.0} fuel and {plane.HP:0.0} hull from {damaged:0.0} in {ticks} ticks");
        }

        private static void ShipStaging()
        {
            using var world = Fixture(ocean: true);
            Unit carrier = world.Add(world.Find(2, Role.Carrier, 3), 0, new Vector2(115, 125));
            Unit aircraft = Add(world, "2.fighter1", 0, 82, 114);
            aircraft.Fuel = 0;
            Send(world, carrier, ActionKind.Move, new Vector2(115, 220));
            int ticks = Wait(world, 315, () => aircraft.Fuel >= aircraft.Def.Fuel * .9f);
            Test.Check("14.07", carrier.Pos.y > 140 && aircraft.Fuel >= aircraft.Def.Fuel * .9f
                && Vector2.Distance(carrier.Pos, aircraft.Pos) <= carrier.Def.Radius,
                $"Carrier sailed to Z {carrier.Pos.y:0.0} as an aircraft on its moving deck refueled to {aircraft.Fuel:0.0} in {ticks} ticks");
        }

        private static void DeckParking()
        {
            using var world = Fixture(ocean: true);
            Unit ship = Add(world, "2.carrier3", 0, 90, 120);
            Unit fighter = Add(world, "2.fighter1", 0, 66, 120);
            fighter.Facing = ship.Facing = 90;
            Send(world, ship, ActionKind.Move, new Vector2(220, 120));
            Step(world, 75);
            Vector2 offset = fighter.Pos - ship.Pos;
            float fuel = fighter.Fuel;
            Step(world, 35);
            float slip = (fighter.Pos - ship.Pos - offset).magnitude;
            Test.Check("14.07", ship.Velocity.magnitude > 2 && offset.magnitude < ship.Def.Radius &&
                fighter.Y < 3 && fighter.Fuel >= fuel && slip < .05f,
                $"An idle fighter held its berth while the carrier sailed. Deck slip {slip:F3} with fuel {fuel:F1} to {fighter.Fuel:F1}.");
            Send(world, fighter, ActionKind.Move, new Vector2(105, 190));
            Step(world, 38);
            Test.Check("14.07", fighter.Y > 7 && Vector2.Distance(ship.Pos, fighter.Pos) > 10 && fighter.Fuel < fuel,
                $"A new order launched the fighter to altitude {fighter.Y:F1} while its carrier kept moving.");
        }

        private static void AircraftWeapons()
        {
            CheckStrike("14.08", "0.fighter1", "1.transport2", ShotKind.Rocket);
            CheckStrike("14.09", "0.fighter3", "1.transport2", ShotKind.Rocket);
            CheckStrike("14.10", "0.bomber3", "1.gen3", ShotKind.Bomb);
            CheckStrike("14.11", "0.gunship2", "1.gen3", ShotKind.Bolt);
            using var world = Fixture(ocean: true);
            Unit attacker = Add(world, "0.torpedobomber2", 0, 110, 90);
            Unit target = world.Add(world.Find(1, Role.Frigate), 1, new Vector2(110, 112));
            Send(world, attacker, ActionKind.Attack, target.Pos, target.Id);
            ObserveStrike(world, "14.12", attacker, target, ShotKind.Torpedo);
        }

        private static void CheckStrike(string id, string weapon, string victim, ShotKind kind)
        {
            using var world = Fixture();
            Unit attacker = Add(world, weapon, 0, 110, 90);
            Unit target = Add(world, victim, 1, 110, 108);
            Send(world, attacker, ActionKind.Attack, target.Pos, target.Id);
            ObserveStrike(world, id, attacker, target, kind);
        }

        private static void ObserveStrike(World world, string id, Unit attacker, Unit target, ShotKind kind)
        {
            float start = target.HP;
            bool Matches(Shot shot) => shot.Source == attacker.Id && shot.Gun.Kind == kind;
            bool fired = false;
            int ticks = 0;
            for (; ticks < 260 && (!fired || target.HP >= start); ticks++)
            {
                world.Step(null);
                fired |= world.Shots.Any(Matches) || world.Flashes.Any(f => f.Flight is { Dead: true } shot && Matches(shot));
            }
            Test.Check(id, fired && target.HP < start,
                $"{attacker.Def.Name} launched {kind} and reduced {target.Def.Name} hull from {start:0.0} to {target.HP:0.0} after {ticks} ticks");
        }

        private static void AirIntelligence()
        {
            using (var world = Fixture(fog: true))
            {
                Unit radar = Add(world, "0.airradar2", 0, 70, 125);
                Unit tank = Add(world, "1.tank1", 1, 266, 125);
                Unit normal = Add(world, "1.airscout1", 1, 269, 100);
                Unit stealth = Add(world, "1.airscout3", 1, 269, 180);
                world.Step(null);
                Visibility groundReturn = world.Seen(0, tank);
                Visibility normalReturn = world.Seen(0, normal);
                Visibility stealthReturn = world.Seen(0, stealth);
                Test.Check("14.13", radar.Layer == Layer.Air && groundReturn == Visibility.Unknown && !world.Lit(0, tank.Pos),
                    $"Airborne radar at altitude {radar.Y:0.0} returned {groundReturn} for a tank {Vector2.Distance(radar.Pos, tank.Pos):0.0} units away beyond optical range");
                Test.Check("14.14", normalReturn >= Visibility.Unknown && stealthReturn == Visibility.Hidden,
                    $"The same opposing radar saw the visual scout as {normalReturn} and its stealth counterpart as {stealthReturn}");
            }

            using var scouting = Fixture(fog: true, channel: true);
            Unit scout = Add(scouting, "0.airscout1", 0, 65, 105);
            Unit enemy = Add(scouting, "1.gen1", 1, 220, 107);
            scouting.Step(null);
            Visibility original = scouting.Seen(0, enemy);
            Send(scouting, scout, ActionKind.Move, new Vector2(228, 105));
            int ticks = Wait(scouting, 235, () => scouting.Seen(0, enemy) == Visibility.Visible && scout.Pos.x > 175);
            Visibility after = scouting.Seen(0, enemy);
            Test.Check("14.24", original == Visibility.Hidden && after == Visibility.Visible && scouting.Lit(2, enemy.Pos),
                $"An air scout crossed the channel and identified a hidden enemy generator from X {scout.Pos.x:0.0}. Its ally received shared optical vision after {ticks} ticks");
        }

        private static void AirliftLimits()
        {
            using var world = Fixture();
            using var legacy = Fixture(version: 51);
            var foundry = Add(world, "0.bastion4", 0, 80, 80);
            var sky = Add(world, "2.flyingcarrier4", 0, 80, 96);
            Test.Check("14.17", foundry.Def.Slots == 7 && world.CanCarry(sky, foundry),
                "Sunline can still carry a seven-slot Marching Foundry.");
            for (int i = 0; i < 4; i++)
            {
                float x = 40 + i * 40;
                var light = Add(world, $"{i}.transport1", 0, x, 120);
                var heavy = Add(world, $"{i}.transport2", 0, x, 132);
                var medium = Add(world, $"{i}.heavy2", 0, x, 144);
                var tank = Add(world, $"{i}.heavy3", 0, x, 156);
                Test.Check("14.16 14.17", light.Def.Capacity == 4 && heavy.Def.Capacity == 8 &&
                    medium.Def.Slots == 2 && tank.Def.Slots == 3 && world.CanCarry(light, medium) &&
                    !world.CanCarry(light, tank) && world.CanCarry(heavy, tank) && !world.CanCarry(heavy, foundry) &&
                    legacy.Specs[light.Def.Id].Capacity == 2 && legacy.Specs[heavy.Def.Id].Capacity == 5,
                    $"{light.Def.Name} accepts two-slot loads and {heavy.Def.Name} accepts three. Both reject experimentals.");
            }
        }

        private static void CargoAndExpansion()
        {
            using var world = Fixture(channel: true);
            Unit light = Add(world, "0.transport1", 0, 38, 60);
            Unit heavy = Add(world, "0.transport2", 0, 38, 118);
            Unit oversized = world.Add(world.Find(0, Role.Heavy, 3), 0, new Vector2(40, 58));
            Unit tank1 = Add(world, "0.tank1", 0, 40, 62);
            Unit tank2 = Add(world, "0.tank1", 0, 35, 62);
            Unit tank3 = Add(world, "0.tank1", 0, 37, 68);
            Unit tank4 = Add(world, "0.tank1", 0, 41, 69);
            Unit tank5 = Add(world, "0.tank1", 0, 44, 66);
            Send(world, light, ActionKind.Load, target: oversized.Id);
            Send(world, light, ActionKind.Load, target: tank1.Id, append: true);
            Send(world, light, ActionKind.Load, target: tank2.Id, append: true);
            Send(world, light, ActionKind.Load, target: tank3.Id, append: true);
            Send(world, light, ActionKind.Load, target: tank4.Id, append: true);
            Send(world, light, ActionKind.Load, target: tank5.Id, append: true);
            Wait(world, 300, () => light.First == null);
            Test.Check("14.16 14.17", oversized.Def.Slots > tank1.Def.Slots && light.Cargo.Count == 4
                && oversized.Carrier == 0 && tank5.Carrier == 0,
                $"The {light.Def.Capacity}-slot transport rejected a {oversized.Def.Slots}-slot heavy and boarded four {tank1.Def.Slots}-slot tanks");

            Unit engineer = Add(world, "0.engineer1", 0, 40, 118);
            Unit escort = Add(world, "0.tank1", 0, 45, 119);
            Unit escort2 = Add(world, "0.heavy3", 0, 50, 121);
            Unit escort3 = Add(world, "0.heavy3", 0, 56, 121);
            Unit extra = Add(world, "0.tank1", 0, 62, 121);
            Vector2 land = new Vector2(210, 117);
            foreach (Unit passenger in new[] { engineer, escort, escort2, escort3, extra })
                Send(world, heavy, ActionKind.Load, target: passenger.Id, append: true);
            Wait(world, 230, () => heavy.First == null);
            int boarded = heavy.Cargo.Count;
            Test.Check("14.16 14.17", boarded == 4 && extra.Carrier == 0 && !world.CanCarry(heavy, extra),
                "Two light units and two three-slot tanks fill the heavy lift.");
            Send(world, heavy, ActionKind.Unload, land);
            int ticks = Wait(world, 420, () => heavy.Cargo.Count == 0);
            bool delivered = boarded == 4 && heavy.Cargo.Count == 0 && engineer.Carrier == 0 && engineer.Pos.x > 195
                && escort.Carrier == 0 && escort.Pos.x > 195 && escort2.Carrier == 0 && escort2.Pos.x > 195
                && escort3.Carrier == 0 && escort3.Pos.x > 195;
            Test.Check("14.15 14.20 14.21", delivered && heavy.Layer == Layer.Air && heavy.Def.Capacity > light.Def.Capacity,
                $"Eight-slot transport delivered {boarded - heavy.Cargo.Count} units across the channel in {ticks} ticks. Engineer at X {engineer.Pos.x:0.0} and tanks at X {escort.Pos.x:0.0} and {escort2.Pos.x:0.0}");
            SpawnExpansion(world, engineer);
        }

        private static void SpawnExpansion(World world, Unit engineer)
        {
            Spec generator = world.Find(0, Role.Generator);
            Vector2 site = world.Snap(generator, new Vector2(222, 123));
            Send(world, engineer, ActionKind.Build, site, text: generator.Id);
            Unit built = null;
            int ticks = Wait(world, 360, () =>
            {
                built = world.Units.FirstOrDefault(u => u.Def == generator && u.Ready && u.Pos == site);
                return built != null;
            });
            Test.Check("14.19", built != null && built.Pos.x > 185,
                $"The dropped engineer founded an expansion with generator progress {(built?.Progress ?? 0):P0} at X {site.x:0} within {ticks} ticks");
        }

        private static void SlingTransfers()
        {
            using var world = Fixture();
            var lift = Add(world, "0.transport1", 0, 45, 50);
            var tank = Add(world, "0.tank1", 0, 53, 50);
            Vector2 pickup = tank.Pos, destination = new Vector2(98, 50);
            Send(world, lift, ActionKind.Load, target: tank.Id);
            Send(world, lift, ActionKind.Unload, destination, append: true);
            Wait(world, 100, () => tank.Carrier != 0);
            Vector2 hover = lift.Pos;
            Step(world, 7);
            Test.Check("14.16", tank.Hoist?.Site == pickup && !tank.Hoist.Lowering && lift.Pos == hover &&
                Vector2.Distance(hover, pickup) < 1 && lift.Y > world.Map.Height(hover) + 3,
                $"The pilot held over the pickup while the tank rose from {pickup}.");

            Wait(world, 160, () => tank.Hoist?.Lowering == true);
            Step(world, 6);
            Vector2 other = new Vector2(126, 55);
            Send(world, lift, ActionKind.Unload, other);
            world.Step(null);
            bool reversed = tank.Carrier == lift.Id && tank.Hoist?.Lowering == false;
            Wait(world, 160, () => tank.Hoist?.Lowering == true);
            Test.Check("14.20", reversed && tank.Hoist?.Site == other,
                $"Redirecting an active drop reeled the tank back in before lowering it at {other}.");

            var blocker = Add(world, "0.tank1", 0, other.x, other.y);
            Step(world, 16);
            bool retained = tank.Carrier == lift.Id;
            Wait(world, 100, () => tank.Ready);
            float gap = Vector2.Distance(tank.Pos, blocker.Pos);
            Test.Check("14.21", retained && tank.Ready && tank.Hoist == null && gap > tank.Def.Radius + blocker.Def.Radius && gap < 10,
                $"An occupied landing site forced a retry and the vehicles finished {gap:0.00} units apart.");

            using var legacy = Fixture(version: 48);
            var oldLift = Add(legacy, "0.transport1", 0, 45, 50);
            var oldTank = Add(legacy, "0.tank1", 0, 48, 50);
            Send(legacy, oldLift, ActionKind.Load, target: oldTank.Id);
            Wait(legacy, 80, () => oldTank.Carrier != 0);
            Test.Check("29.21", oldTank.Carrier == oldLift.Id && oldTank.Hoist == null && oldLift.Pos.x == 45,
                "Version 48 still boards at the original range without a winch delay.");
        }

        private static void CommanderLift()
        {
            using var world = Fixture();
            Unit commander = world.Add(world.Find(0, Role.Commander), 0, new Vector2(70, 70));
            Unit light = Add(world, "0.transport1", 0, 66, 69);
            Unit heavy = Add(world, "0.transport2", 0, 68, 74);
            Send(world, light, ActionKind.Load, target: commander.Id);
            Step(world, 32);
            bool deniedLight = commander.Carrier == 0 && light.Cargo.Count == 0;
            Send(world, heavy, ActionKind.Ferry, new Vector2(105, 74));
            Step(world, 40);
            bool ignoredIdle = commander.Carrier == 0 && heavy.Cargo.Count == 0;
            Send(world, heavy, ActionKind.Stop);
            Send(world, commander, ActionKind.Load, target: heavy.Id);
            Wait(world, 210, () => commander.Carrier != 0);
            bool boarded = commander.Carrier == heavy.Id && heavy.Cargo.Count == 1 && heavy.Y - world.Map.Height(heavy.Pos) > 8;
            Send(world, heavy, ActionKind.Unload, new Vector2(115, 78));
            Wait(world, 260, () => commander.Carrier == 0);
            Test.Check("14.22", deniedLight && ignoredIdle && boarded && !commander.Dead
                && commander.Carrier == 0 && commander.Pos.x > 106,
                $"Light transport rejected the commander, ferry left the idle commander at pickup, and explicit heavy lift had boarding status {boarded} and drop X {commander.Pos.x:0.0}");
        }

        private static void Ferry()
        {
            using var world = Fixture(channel: true);
            Unit transport = Add(world, "0.transport1", 0, 60, 180);
            Unit first = Add(world, "0.engineer1", 0, 63, 183);
            Vector2 drop = new Vector2(220, 183);
            Send(world, transport, ActionKind.Ferry, drop);
            int firstTicks = Wait(world, 420, () => first.Carrier == 0 && first.Pos.x > 205);
            Unit next = Add(world, "0.engineer1", 0, 62, 176);
            int secondTicks = Wait(world, 560, () => next.Carrier == 0 && next.Pos.x > 205);
            Test.Check("14.18", first.Carrier == 0 && first.Pos.x > 205 && next.Carrier == 0 && next.Pos.x > 205
                && transport.First?.Kind == ActionKind.Ferry,
                $"One ferry order delivered two waves to X {first.Pos.x:0.0} and {next.Pos.x:0.0} in {firstTicks} and {secondTicks} ticks");
        }

        private static void Crash()
        {
            using var world = Fixture();
            Unit bomber = Add(world, "0.bomber3", 0, 130, 130);
            Unit near = Add(world, "1.tank1", 1, 132, 130);
            Unit far = Add(world, "1.tank1", 1, 148, 130);
            float hull = near.HP, farHull = far.HP;
            world.Hit(bomber, bomber.MaxHP + 1);
            bool crash = world.Flashes.Any(flash => flash.Kind == "crash");
            Step(world, 4);
            bool airborne = near.HP == hull;
            Wait(world, 20, () => near.HP < hull);
            Test.Check("14.23", bomber.Dead && crash && airborne && near.HP < hull && far.HP == farHull,
                $"Downed bomber emitted a crash effect and reduced nearby hull from {hull:0.0} to {near.HP:0.0}, while distant hull stayed at {far.HP:0.0}");

            using var apron = Fixture();
            Unit parked = Add(apron, "0.fighter1", 0, 105, 130);
            Step(apron, 100);
            apron.Kill(parked);
            Ruin wreck = apron.Flashes.Last().Ruin;
            Test.Check("14.23", parked.Y < 3 && wreck.Drop == 0 && wreck.Start == wreck.Impact &&
                new Vector2(wreck.Land.x, wreck.Land.z) == parked.Pos,
                $"A parked fighter at y={parked.Y:F2} collapsed in place with {wreck.Drop:F2}s of free fall.");
        }

        private static void TeamAirCover()
        {
            float open = AirRaid(false, out int openKills);
            float defended = AirRaid(true, out int escortKills);
            Test.Check("14.25", escortKills >= 1 && openKills == 0 && defended > open,
                $"Allied fighters scored {escortKills} air-to-air kills and preserved allied yard hull at {defended:0.0}. Without allied air cover its hull was {open:0.0}");
        }

        private static float AirRaid(bool protectedAirspace, out int fighterKills)
        {
            using var world = Fixture();
            Unit yard = Add(world, "2.gen3", 2, 158, 132);
            Unit raider = Add(world, "1.bomber3", 1, 157, 73);
            Send(world, raider, ActionKind.Attack, yard.Pos, yard.Id);
            if (protectedAirspace)
            {
                Unit leader = Add(world, "0.fighter3", 0, 153, 55);
                Unit wing = Add(world, "0.fighter3", 0, 161, 55);
                Send(world, leader, ActionKind.Attack, raider.Pos, raider.Id);
                Send(world, wing, ActionKind.Attack, raider.Pos, raider.Id);
            }
            Wait(world, 190, () => yard.Dead || raider.Dead);
            Step(world, 10);
            fighterKills = world.Players[0].Kills;
            return yard.HP;
        }
    }
}
