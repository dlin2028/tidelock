using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class XebyllDoctrine
    {
        public static void Run()
        {
            Legacy();
            Castes();
            Scavengers();
            Anemone();
            Lookout();
            Spores();
            Shore();
            Herd();
            Recovery();
            Reef();
            Screen();
            Nursery();
            Limits();
            FireDiscipline();
        }

        static World Match(int version = 25, bool fog = false)
        {
            const int side = 31;
            var map = new CustomMap
            {
                Size = 300, Resolution = side, Heights = new float[side * side],
                Starts = new[] { new Vector2(30, 30), new Vector2(30, 260) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++) map.Heights[i] = i % side >= 18 ? -8 : 2;
            var world = new World(new Setup
            {
                Army = 0, Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Fog = fog, Share = false, StartMass = 0, StartEnergy = 6000,
                Seats = new[] { new Seat { Name = "Herd", Faction = 3 },
                    new Seat { Name = "Opponent", Team = 1, Spawn = 1 } }
            }, version);
            foreach (Unit unit in world.Units) world.Remove(unit);
            return world;
        }

        static Unit Add(World w, string key, float x, float y = 100) =>
            w.Add(w.Specs["3." + key], 0, new Vector2(x, y));

        static void Issue(World w, Unit u, ActionKind action, Vector2 p, Unit target = null) =>
            w.Issue(new Command { Kind = action, Player = u.Owner, Ids = new[] { u.Id }, Target = target?.Id ?? 0, Pos = p });

        static void Step(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        static Unit Wreck(World w, float x)
        {
            Unit wreck = w.Add(w.Find(-1, Role.Wreck), -1, new Vector2(x, 100));
            wreck.Salvage = 80;
            wreck.SalvageEnergy = 40;
            return wreck;
        }

        static void Legacy()
        {
            using var old = Match(23);
            using var w = Match(24);
            Unit hush = Add(old, "scout1", 90);
            Unit fen = Add(old, "tank2", 76);
            var wreck = Wreck(old, 80);
            Step(old, 11);
            var changed = w.Specs.Values.Where(s => s.Faction == 3 && old.Specs[s.Id].Description != s.Description).ToArray();
            Test.Check("08.23", !hush.Burrowed && fen.Biomass == 0 && wreck.Salvage == 80 &&
                old.Specs["3.arty1"].Name == "Ashbell" && w.Specs["3.arty1"].Name == "Spore Seeder" &&
                old.Specs["3.mobileshield2"].Shield > 0 && w.Specs["3.mobileshield2"].Shield == 0 &&
                old.Specs["3.mobilejammer2"].Jamming > 0 && w.Specs["3.mobilejammer2"].Jamming == 0 &&
                w.Specs["3.tank2"].Guns[0].Damage < fen.Def.Guns[0].Damage &&
                w.Specs["3.heavy2"].Speed < old.Specs["3.heavy2"].Speed &&
                w.Specs["3.destroyer2"].Guns[0].Damage < old.Specs["3.destroyer2"].Guns[0].Damage &&
                w.Specs["3.gunship4"].Guns[0].Damage < old.Specs["3.gunship4"].Guns[0].Damage &&
                changed.Length == 9 && changed.All(s => s.Mass == old.Specs[s.Id].Mass),
                $"Compared {changed.Length} changed Xebyll slots with v23. Legacy wreck held {wreck.Salvage} mass.");
        }

        static void Castes()
        {
            using var old = Match(24);
            using var w = Match();
            var castes = w.Specs.Values.Where(d => d.Faction == 3 && !d.Building).ToArray();
            bool stable = castes.All(d =>
            {
                var prior = old.Specs[d.Id];
                return string.IsNullOrEmpty(prior.ClassName) && !string.IsNullOrEmpty(d.ClassName) &&
                    prior.Description != d.Description && prior.MadeAt == d.MadeAt &&
                    prior.Work == d.Work && prior.Mass == d.Mass && prior.Energy == d.Energy;
            });
            var saliva = w.Specs["3.tank1"].Guns.Single();
            var acid = w.Specs["3.heavy3"].Guns[0];
            Test.Check("08.23", stable && old.Specs["3.fighter2"].FixedWing &&
                !w.Specs["3.fighter2"].FixedWing && w.Specs["3.fighter2"].Guns[0].Hits == Targets.Surface &&
                w.Specs["3.heavy2"].Guns.Length == 2 && !saliva.Linked && saliva.Barrels == 2 && saliva.Salvo == 2 &&
                acid.Linked && acid.Barrels == 3 && acid.Debuff == Debuff.Corrode,
                $"Checked {castes.Length} mobile castes against v24 costs and factory access. All stable = {stable}.");
        }

        static void Scavengers()
        {
            using var w = Match();
            var maw = Add(w, "tank1", 40);
            maw.HP -= 49;
            var scrap = Wreck(w, 44);
            var moth = Add(w, "fighter2", 77);
            var wreck = Wreck(w, 84);
            var nurse = Add(w, "mobileshield2", 143);
            var patient = Add(w, "aa1", 148);
            patient.HP -= 45;
            Step(w, 1);
            bool fed = maw.HP >= maw.MaxHP - 33 && scrap.Salvage == 76 && maw.Biomass == 0;
            bool shared = wreck.Salvage == 72 && moth.Biomass == 4 && nurse.Biomass == 0 &&
                patient.HP == patient.MaxHP - 13 && w.Players[0].Reclaimed == 0;
            Test.Check("08.23", fed && shared, $"Wounded Cindermaw ate {80 - scrap.Salvage} mass. " +
                $"Winged scavenger retained {moth.Biomass} after remote nursing. Patient lost {patient.MaxHP - patient.HP} HP.");
        }

        static void Anemone()
        {
            using var w = Match();
            var nest = Add(w, "battleship3", 223);
            var fen = Add(w, "tank2", 80);
            w.Add(w.Specs["0.submarine1"], 1, new Vector2(223, 146));
            Step(w, 1);
            var eels = w.Units.Where(u => u.BroodExpiry != 0).ToArray();
            bool guarded = eels.Length == 2 && eels.All(u => u.Def.Id == "3.submarine1" &&
                u.First?.Target == nest.Id && u.BroodExpiry == 280);
            foreach (var eel in eels) w.Remove(eel);
            nest.BroodNext = 1;
            fen.Biomass = 37;
            Step(w, 5);
            bool held = fen.Biomass == 37 && !w.Units.Any(u => u.BroodExpiry != 0);
            fen.Biomass = 38;
            Step(w, 5);
            int paid = w.Units.Count(u => u.BroodExpiry != 0);
            Test.Check("08.23", guarded && held && paid == 2 && fen.Biomass == 0,
                $"First eel clutch guarded = {guarded}. Waited at 37 salvage = {held}. Next clutch size = {paid}.");
        }

        static void Lookout()
        {
            using var w = Match(fog: true);
            Unit hush = Add(w, "scout1", 60);
            Vector2 point = hush.Pos + Vector2.right * 60;
            Step(w, 3);
            bool settled = hush.Burrowed && w.Lit(0, point);
            Issue(w, hush, ActionKind.Move, new Vector2(60, 180));
            Step(w, 10);
            Test.Check("08.23", settled && !hush.Burrowed && !w.Lit(0, point) && hush.Pos.y > 101,
                $"Hushling saw the distant landmark while settled = {settled}. Sight after moving = {w.Lit(0, point)}.");
        }

        static void Spores()
        {
            using var w = Match();
            Unit seeder = Add(w, "arty1", 65);
            Issue(w, seeder, ActionKind.Ground, new Vector2(96, 100));
            for (int i = 0; i < 90 && w.SporePatches.Count == 0; i++) w.Step(null);
            bool seeded = w.SporePatches.Count == 1;
            Vector2 center = seeded ? w.SporePatches[0].Pos : new Vector2(96, 100);
            w.Remove(seeder);
            Unit victim = w.Add(w.Specs["0.engineer1"], 1, center);
            Unit ally = w.Add(w.Specs["3.engineer1"], 0, center + Vector2.up * 3);
            Unit wall = w.Add(w.Find(0, Role.Wall), 1, center - Vector2.up * 3);
            Step(w, 51);
            float remaining = victim.HP;
            Step(w, 20);
            Test.Check("08.23", seeded && w.SporePatches.Count == 0 && remaining < victim.MaxHP &&
                victim.HP == remaining && ally.HP == ally.MaxHP && wall.HP == wall.MaxHP,
                $"Field from ground fire dealt {victim.MaxHP - remaining} to an enemy, {ally.MaxHP - ally.HP} to a friendly and {wall.MaxHP - wall.HP} to a wall. Remaining fields {w.SporePatches.Count}.");
        }

        static void Shore()
        {
            using var w = Match();
            Unit carrier = Add(w, "tank2", 80);
            Unit wreck = Wreck(w, 84);
            Step(w, 1);
            bool partial = carrier.Biomass == 8 && wreck.Salvage == 72 && wreck.SalvageEnergy == 36 && w.Players[0].Reclaimed == 0;
            Issue(w, carrier, ActionKind.Toggle, carrier.Pos);
            Unit worker = Add(w, "engineer3", 90);
            Issue(w, worker, ActionKind.Reclaim, wreck.Pos, wreck);
            Step(w, 150);
            Test.Check("08.23", partial && wreck.Dead && Mathf.Abs(carrier.Biomass + w.Players[0].Reclaimed - 80) < .01f,
                $"One wreck yielded {carrier.Biomass:F1} local salvage and {w.Players[0].Reclaimed:F1} ordinary mass.");
        }

        static void Herd()
        {
            using var w = Match();
            Unit ox = Add(w, "heavy2", 60);
            Unit spare = Add(w, "heavy2", 72);
            Unit tank = Add(w, "tank1", 65);
            Unit other = Add(w, "tank1", 98);
            Unit enemy = w.Add(w.Specs["0.scout1"], 1, new Vector2(145, 100));
            w.Hit(tank, 100, enemy.Id);
            w.Hit(other, 100, enemy.Id);
            Test.Check("08.23", ox.MaxHP - ox.HP == 35 && tank.MaxHP - tank.HP == 65 && spare.HP == spare.MaxHP &&
                other.MaxHP - other.HP == 100 && w.Players[1].Damage == 200,
                $"Nearest Ox took {ox.MaxHP - ox.HP}, second took {spare.MaxHP - spare.HP}. Total damage {w.Players[1].Damage}.");
        }

        static void Recovery()
        {
            using var w = Match(24);
            Unit carrier = Add(w, "tank2", 65);
            Unit nurse = Add(w, "mobileshield2", 70);
            Unit eye = Add(w, "mobilejammer2", 76);
            Unit patient = Add(w, "aa1", 70, 106);
            carrier.Biomass = 65;
            eye.Off = true;
            w.Hit(patient, 40);
            Step(w, 30);
            bool waited = carrier.Biomass == 0 && nurse.Biomass == 65 && patient.MaxHP - patient.HP == 40;
            eye.Off = false;
            Step(w, 1);
            bool priority = nurse.Biomass == 61 && patient.MaxHP - patient.HP == 8 && w.Players[0].Built == 0;
            carrier.Biomass = 3;
            Step(w, 160);
            int young = w.Units.Count(u => u.Def.Id == "3.tank1" && u.BroodExpiry == 0);
            Test.Check("08.23", waited && priority && young == 1 && patient.HP == patient.MaxHP &&
                nurse.Biomass + eye.Biomass + carrier.Biomass == 0 && w.Players[0].Reclaimed == 0,
                $"Nurse waited for contact to end = {waited}. Healing had priority = {priority}. Spent 68 salvage for 40 HP. Permanent replacements deployed = {young}.");
        }

        static void Reef()
        {
            using var w = Match();
            Unit reef = Add(w, "destroyer2", 220);
            Unit ship = Add(w, "frigate1", 230);
            Unit wreck = Wreck(w, 214);
            ship.HP -= 90;
            Step(w, 1);
            Test.Check("08.23", wreck.Salvage == 72 && reef.Biomass == 2 && ship.HP >= ship.MaxHP - 42 && w.Players[0].Reclaimed == 0,
                $"Black Spume collected {80 - wreck.Salvage}, retained {reef.Biomass} and restored {ship.HP + 90 - ship.MaxHP:F1} HP afloat.");
        }

        static void Screen()
        {
            using var w = Match();
            Unit parent = Add(w, "heavy3", 80);
            w.Hit(parent, parent.MaxHP * .6f);
            Step(w, 1);
            var screen = w.Units.Where(u => u.BroodExpiry > 0).ToArray();
            bool guards = screen.Length == 2 && screen.All(u => u.First?.Target == parent.Id);
            if (guards)
            {
                w.Kill(screen[0]);
                Unit engineer = Add(w, "engineer3", 88);
                Issue(w, engineer, ActionKind.Reclaim, screen[1].Pos, screen[1]);
                Step(w, 100);
            }
            bool reclaimed = guards && screen[1].Dead && w.Players[0].Reclaimed == 0 && w.Players[0].Mass == 0;
            Step(w, 200);
            Test.Check("08.23", guards && reclaimed && w.Units.All(u => u.BroodExpiry == 0 && u.Role != Role.Wreck),
                $"Red Caldera shed {screen.Length} guards. Removal returned {w.Players[0].Reclaimed} mass and left {w.Units.Count(u => u.Role == Role.Wreck)} wrecks.");
        }

        static void Nursery()
        {
            using var w = Match();
            Unit crown = Add(w, "gunship4", 220);
            Unit Contact() => w.Add(w.Specs["0.scout1"], 1, crown.Pos + Vector2.right * 40);
            Unit scout = Contact();
            Step(w, 1);
            int count = w.Units.Count(u => u.BroodExpiry > 0 && u.Role == Role.Fighter && u.First?.Target == crown.Id);
            w.Remove(scout);
            Step(w, 344);
            Contact();
            Step(w, 1);
            bool empty = !w.Units.Any(u => u.BroodExpiry > 0);
            Unit reef = w.Add(w.Specs["3.destroyer2"], 0, crown.Pos + Vector2.up * 7);
            reef.Biomass = 30;
            Step(w, 5);
            int next = w.Units.Count(u => u.BroodExpiry > 0 && u.Role == Role.Fighter);
            Test.Check("08.23", count == 3 && empty && reef.Biomass == 0 && next == 3,
                $"Scoriac Crown launched {count} escorts, went without escorts while unfed = {empty}, then launched {next} after returning to the reef.");
        }

        static void Limits()
        {
            using var w = Match();
            Unit eye = Add(w, "mobilejammer2", 75);
            eye.Biomass = 100;
            int before = w.Checksum();
            eye.Biomass = 110;
            bool hashed = before != w.Checksum();
            w.Config.Cap = 1;
            Step(w, 6);
            w.Config.Cap = 100;
            w.Config.Banned = new[] { "3.tank1" };
            Step(w, 6);
            Test.Check("08.23", hashed && eye.Biomass == 110 && w.Players[0].Count == 1,
                $"Stock changed checksum = {hashed}. Cap and roster ban left {eye.Biomass} salvage and {w.Players[0].Count} unit.");
        }

        static void FireDiscipline()
        {
            using var w = Match();
            Unit seeder = Add(w, "arty1", 65);
            Unit wall = w.Add(w.Find(0, Role.Wall), 1, new Vector2(95, 100));
            Step(w, 60);
            bool held = seeder.Mounts[0].Fired < 0;
            Unit victim = w.Add(w.Specs["0.engineer1"], 1, new Vector2(96, 106));
            for (int i = 0; i < 90 && w.SporePatches.Count == 0; i++) w.Step(null);
            bool fired = w.SporePatches.Count == 1;
            int before = w.Checksum();
            if (fired) w.SporePatches.Add(w.SporePatches[0]);
            bool hashed = before != w.Checksum();
            w.Remove(seeder);
            Step(w, 55);
            float damage = victim.MaxHP - victim.HP;
            Test.Check("08.23", held && fired && hashed && damage == 10 * seeder.Def.Guns[0].Damage &&
                wall.HP == wall.MaxHP && w.SporePatches.Count == 0,
                $"Ignored the wall = {held}. Acquired the engineer = {fired}. Hash included the second field = {hashed}. Total damage across both fields was {damage}.");
        }
    }
}
