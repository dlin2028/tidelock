using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class BrigadeDoctrine
    {
        public static void Run()
        {
            Classes();
            Automatic();
            Cell();
            Shore();
            Escort();
            PackDamage();
            Feint();
            Raker();
            AirRelay();
            Coordination();
            Legacy();
        }

        static void Classes()
        {
            using var w = Fixture();
            using var old = Fixture(version: 24);
            Spec[] roster = w.Specs.Values.Where(u => u.Faction == 1 && !u.Building).ToArray();
            float Rate(Gun g) => g.Damage * g.Salvo / (Mathf.Ceil(g.Reload / World.Dt) +
                (g.Salvo - 1) * Mathf.Ceil(g.SalvoDelay / World.Dt));
            float Output(Spec u) => u.Guns.Where(g => g.Hits != Targets.None && g.Kind != ShotKind.Nuke).Sum(Rate);
            var changed = roster.Where(u =>
            {
                var before = old.Specs[u.Id];
                return string.IsNullOrWhiteSpace(u.ClassName) || !string.IsNullOrEmpty(before.ClassName) ||
                    before.Description == u.Description || before.Mass != u.Mass || before.Work != u.Work ||
                    before.Energy != u.Energy || before.MadeAt != u.MadeAt || before.Tier != u.Tier ||
                    Output(u) < Output(before) * .84f || Output(u) > Output(before) * 1.01f;
            }).Select(u => u.Id).ToArray();
            var trap = w.Specs["1.fighter2"];
            var escort = w.Specs["1.fighter3"];
            var blockade = w.Specs["1.battleship3"];
            bool doctrine = !trap.FixedWing && trap.Guns[1].Kind == ShotKind.AntiMissile &&
                !escort.FixedWing && escort.Veil > 0 && escort.Sonar > 0 && escort.Guns[1].Kind == ShotKind.Torpedo &&
                blockade.Layer == Layer.Amphibious && blockade.Guns.Length == 4 &&
                blockade.Guns[0].Barrels == 6 && !blockade.Guns[0].Linked && blockade.Guns[3].Linked &&
                old.Specs["1.fighter3"].FixedWing && old.Specs["1.battleship3"].Role == Role.Battleship;
            Test.Check("08.23", doctrine && changed.Length == 0 && roster.Length == 48,
                $"Brigade classes {roster.Length}, revised flight and naval roles {doctrine}, mismatches {string.Join(", ", changed)}");
        }

        static void Automatic()
        {
            using var w = Fixture(fog: true);
            var nest = Add(w, "cell", 100);
            var far = Add(w, "cell", 160);
            Send(w, nest, ActionKind.Train, text: "1.tank1");
            w.Industry();
            float baseRate = nest.Project;
            var relay = Add(w, "scout1", 110);
            Send(w, relay, ActionKind.Move, 208);
            w.Industry();
            bool moving = baseRate > 0 && nest.BrigadeRelay == 2 && far.BrigadeRelay == 1 &&
                Mathf.Abs(nest.Project - 2.5f * baseRate) < .00001f && w.VisualRange(relay) == relay.Def.Vision;
            w.Remove(relay);
            var command = Add(w, "missile4", 260);
            w.Industry();
            bool global = far.BrigadeRelay == 2 && nest.BrigadeRelay == 2 && command.BrigadeRelay == 2;
            w.Remove(command);
            var air = Add(w, "airscout3", 48);
            Send(w, air, ActionKind.Move, 206);
            Step(w, 3);
            bool cruise = nest.BrigadeRelay == 2;
            air.Fuel = 0;
            w.Industry();
            Test.Check("08.23", moving && global && cruise && nest.BrigadeRelay == 1,
                $"Autonomous progress {baseRate}, moving Latch {moving}, command {global}, cruising relay {cruise}, fallback {nest.BrigadeRelay}");

            var pack = Trio(w, 210);
            var guard = Add(w, "heavy2", 210);
            var jammer = Add(w, "mobilejammer2", 215);
            Send(w, jammer, ActionKind.Move, 280);
            w.Add(w.Specs["0.radar2"], 1, new Vector2(135, 100));
            w.Industry();
            w.UpdateIntel();
            int echoes = w.Contacts(1).Count(c => c.Id < 0);
            Test.Check("08.23 15.24", pack.All(u => u.First == null && u.BrigadeGuard == guard.Id)
                && jammer.BrigadeAnchored && echoes == 4,
                $"Idle guard {pack[0].BrigadeGuard}, moving decoys {echoes}");
        }

        static World Fixture(bool fog = false, bool coast = false, int version = 25)
        {
            const int side = 21;
            var map = new CustomMap
            {
                Size = 400, Resolution = side, Heights = new float[side * side],
                Starts = new[] { new Vector2(25, 25), new Vector2(25, 375) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = coast && i % side >= 10 ? -8 : 2;
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox,
                Army = 0, Fog = fog, StartMass = 1200, StartEnergy = 6000,
                Seats = new[] { new Seat { Name = "Colony", Faction = 1, Team = 0 },
                    new Seat { Name = "Opponent", Faction = 0, Team = 1, Spawn = 1 } }
            }, version);
            foreach (var u in w.Units) w.Remove(u);
            return w;
        }

        static Unit Add(World w, string key, float x, float y = 100) =>
            w.Add(w.Specs["1." + key], 0, new Vector2(x, y));

        static void Send(World w, Unit u, ActionKind action, float x = 0, float y = 100,
            string text = "", Unit target = null, bool append = false) =>
            w.Issue(new Command { Player = 0, Ids = new[] {u.Id}, Kind = action, Pos = new Vector2(x, y),
                Text = text, Target = target?.Id ?? 0, Append = append });

        static void Step(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }

        static Unit[] Trio(World w, float x) => new[]
        {
            Add(w, "tank1", x - 4, 93), Add(w, "tank1", x, 93), Add(w, "tank1", x + 4, 93)
        };

        static void Cell()
        {
            using var w = Fixture(version: 24);
            var cell = Add(w, "cell", 150);
            var commander = Add(w, "commander", 60);
            bool builders = w.CanMake(Add(w, "engineer1", 70), cell.Def)
                && w.CanMake(Add(w, "navalengineer1", 80), cell.Def)
                && !w.CanMake(commander, cell.Def);
            w.Remove(commander);
            bool menu = !cell.Def.HQ && !w.CanUpgrade(cell, "") && w.CanMake(cell, w.Specs["1.scout1"])
                && w.CanMake(cell, w.Specs["1.tank1"]) && !w.CanMake(cell, w.Specs["1.engineer1"])
                && !w.CanMake(cell, w.Specs["1.arty1"]);
            Send(w, cell, ActionKind.Train, text: "1.tank1");
            Step(w, 3);
            bool waiting = cell.Queue.Count == 1 && cell.Project == 0;
            var relay = Add(w, "scout1", 170);
            Step(w, 3);
            float progress = cell.Project;
            bool linked = relay.BrigadeAnchored && w.VisualRange(relay) < relay.Def.Vision && progress > 0;
            Send(w, relay, ActionKind.Move, 230);
            Step(w, 3);
            bool cut = !relay.BrigadeAnchored && cell.Project == progress && w.VisualRange(relay) == relay.Def.Vision;
            Add(w, "scout1", 130);
            Step(w, 95);
            float cost = 1200 - w.Players[0].Mass;
            Test.Check("08.23", builders && menu && waiting && linked && cut && cell.Queue.Count == 0
                && w.Units.Count(u => u.Ready && u.Def.Id == "1.tank1") == 1
                && Mathf.Abs(cost - w.Specs["1.tank1"].Mass) < .1f,
                $"Cell builders {builders}, menu {menu}, held {waiting}, linked {linked}, stopped {cut}, cost {cost}");
        }

        static void Shore()
        {
            using var w = Fixture(coast: true);
            var ship = Add(w, "destroyer2", 195);
            var a = Add(w, "navalengineer1", 164);
            var b = Add(w, "navalengineer1", 164, 200);
            Send(w, a, ActionKind.Build, 174, text: "1.cell");
            Send(w, b, ActionKind.Build, 174, 200, "1.cell");
            w.Industry();
            var shore = w.Get(a.First?.Target ?? 0);
            var inland = w.Get(b.First?.Target ?? 0);
            float first = shore?.Progress ?? 0, second = inland?.Progress ?? 0;
            w.Industry();
            float boosted = (shore?.Progress ?? 0) - first, normal = (inland?.Progress ?? 0) - second;
            w.Remove(ship);
            w.Industry();
            Test.Check("08.23", ship.Def.Layer == Layer.Amphibious && shore != null && normal > 0 &&
                Mathf.Abs(boosted - normal * 1.5f) < .00001f &&
                Mathf.Abs(shore.Progress - first - boosted - normal) < .00001f,
                $"Cutwater assisted Threader Littoral {boosted}, unassisted {normal}, after departure {shore?.Progress}");
        }

        static void Escort()
        {
            using var w = Fixture(version: 24);
            Unit[] pack = Trio(w, 100);
            var ram = Add(w, "heavy2", 100);
            var reserve = Add(w, "heavy2", 100, 104);
            var enemy = w.Add(w.Specs["0.tank1"], 1, new Vector2(350, 320));
            Send(w, pack[1], ActionKind.Move, 100, 55);
            Step(w, 2);
            bool grouped = pack.All(u => u.BrigadePack);
            w.Hit(pack[1], 100, enemy.Id);
            float saved = ram.MaxHP - ram.HP;
            float loss = pack[1].MaxHP - pack[1].HP;
            Send(w, pack[1], ActionKind.Advance, 100, 55);
            w.Industry();
            bool advancing = pack[1].BrigadeGuard == ram.Id;
            w.Remove(pack[0]);
            Send(w, pack[1], ActionKind.Stop);
            w.Industry();
            w.Hit(pack[1], 10, enemy.Id);
            Test.Check("08.23", grouped && advancing && !pack[1].BrigadePack && loss == 60 && saved == 40
                && reserve.MaxHP == reserve.HP && ram.MaxHP - ram.HP == saved && pack[1].BrigadeGuard == 0,
                $"Trio {grouped}, advance {advancing}, separated {pack[1].BrigadePack}, damage {loss}, Ghost Ram absorbed {saved}");
        }

        static void PackDamage()
        {
            using var w = Fixture();
            var pack = Trio(w, 100);
            var lone = Add(w, "tank1", 210, 93);
            w.Add(w.Specs["0.radar2"], 1, new Vector2(100, 115));
            w.Add(w.Specs["0.radar2"], 1, new Vector2(210, 115));
            float group = 0, solo = 0;
            for (int tick = 0; tick < 40 && (group == 0 || solo == 0); ++tick)
            {
                w.Step(null);
                foreach (Shot shot in w.Shots)
                {
                    if (shot.Source == pack[1].Id) group = shot.Damage;
                    if (shot.Source == lone.Id) solo = shot.Damage;
                }
            }
            Test.Check("08.23", solo > 0 && Mathf.Abs(group - solo * 1.2f) < .001f,
                $"Needleback projectile damage in trio {group}, alone {solo}");
        }

        static void Feint()
        {
            using var w = Fixture(fog: true, version: 24);
            var flag = Add(w, "mobilejammer2", 160);
            Unit[] pack = Trio(w, 160);
            w.Add(w.Specs["0.radar2"], 1, new Vector2(85, 100));
            w.Industry();
            w.UpdateIntel();
            var ghosts = w.Contacts(1).Where(c => c.Id < 0).ToArray();
            bool mirrored = ghosts.Length == 3 && !w.Contacts(0).Any(c => c.Id < 0) &&
                pack.All(u => ghosts.Any(c => c.Def == null && c.Pos == u.Pos + new Vector2(36, 0)));
            var scout = w.Add(w.Specs["0.scout1"], 1, new Vector2(145, 100));
            w.UpdateIntel();
            bool exposed = !w.Contacts(1).Any(c => c.Id < 0);
            w.Remove(scout);
            w.Players[0].Energy = 0;
            w.Industry();
            w.UpdateIntel();
            bool dark = !flag.Powered && !w.Contacts(1).Any(c => c.Id < 0);
            w.Players[0].Energy = 100;
            Send(w, flag, ActionKind.Move, 220);
            w.Industry();
            w.UpdateIntel();
            Test.Check("08.23 15.24", mirrored && exposed && dark && flag.Powered && !w.Contacts(1).Any(c => c.Id < 0),
                $"False Flag echoes {ghosts.Length}, matched {mirrored}, spotted {exposed}, power cut {dark}");
        }

        static void Raker()
        {
            using var w = Fixture();
            var carrier = Add(w, "heavy3", 100, 97);
            Unit[] pack = Trio(w, 100);
            var extra = Add(w, "tank1", 140);
            bool filter = pack.All(u => w.CanCarry(carrier, u)) && !w.CanCarry(carrier, Add(w, "scout1", 130));
            foreach (Unit unit in pack) Send(w, carrier, ActionKind.Load, target: unit, append: true);
            Step(w, 70);
            bool full = carrier.Cargo.Count == 3 && pack.All(u => u.Carrier == carrier.Id && !u.BrigadePack)
                && !w.CanCarry(carrier, extra);
            Send(w, carrier, ActionKind.Unload, 124);
            Step(w, 120);
            Test.Check("08.23 14.16", filter && full && carrier.Cargo.Count == 0 && pack.All(u => u.Ready)
                && w.Units.Count(u => u.Ready && u.Def.Id == "1.tank1") == 4,
                $"Raker filter {filter}, three aboard {full}, cargo after unload {carrier.Cargo.Count}");
        }

        static void AirRelay()
        {
            using var w = Fixture(version: 24);
            var nest = Add(w, "cell", 180);
            var aircraft = Add(w, "airscout3", 117);
            Send(w, aircraft, ActionKind.Patrol, 205);
            Step(w, 3);
            bool linked = nest.BrigadeRelay == 1;
            aircraft.Fuel = 0;
            w.Industry();
            bool gap = nest.BrigadeRelay == 0;
            Add(w, "scout1", 170);
            w.Industry();
            Test.Check("08.23", linked && gap && nest.BrigadeRelay == 1,
                $"Night Braid patrol {linked}, fuel interruption {gap}, Latch backup {nest.BrigadeRelay}");
        }

        static void Coordination()
        {
            using var w = Fixture(version: 24);
            var command = Add(w, "missile4", 275);
            var left = Add(w, "cell", 100);
            var right = Add(w, "cell", 215);
            Add(w, "scout1", 110);
            Add(w, "scout1", 225);
            Trio(w, 100);
            var pack = Trio(w, 215);
            Send(w, left, ActionKind.Train, text: "1.scout1");
            w.Industry();
            bool linked = command.BrigadeRelay == 2 && left.BrigadeRelay == 2 && right.BrigadeRelay == 2;
            float fast = left.Project;
            w.Remove(pack[0]);
            w.Industry();
            float normal = left.Project - fast;
            Test.Check("08.23 17.14", command.Def.AmmoMax == 0 && command.Def.Guns.Length == 0 && linked
                && normal > 0 && Mathf.Abs(fast - normal * 1.5f) < .00001f && command.BrigadeRelay == 0
                && left.BrigadeRelay == 1 && right.BrigadeRelay == 1,
                $"Cross Current coordinated {linked}, full strength {fast}, lost one pack member {normal}");
        }

        static void Legacy()
        {
            using var w = Fixture(version: 23);
            Spec magazine = w.Specs["1.missile4"];
            Test.Check("08.23", !w.Specs.ContainsKey("1.cell") && magazine.Role == Role.Missile
                && magazine.AmmoMax == 9 && w.Specs["1.heavy3"].Capacity == 0,
                $"Version 23 Cross Current {magazine.Role}, {magazine.AmmoMax} rounds, no Brood Cells.");
        }
    }
}
