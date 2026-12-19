using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class BrigadeDoctrine
    {
        public static void Run()
        {
            Cell();
            Escort();
            Raker();
        }

        static World Fixture()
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
                map.Heights[i] = 2;
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox,
                Army = 0, Fog = false, StartMass = 1200, StartEnergy = 6000,
                Seats = new[] { new Seat { Name = "Colony", Faction = 1, Team = 0 },
                    new Seat { Name = "Opponent", Faction = 0, Team = 1, Spawn = 1 } }
            });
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
            using var w = Fixture();
            var cell = Add(w, "cell", 150);
            var commander = Add(w, "commander", 60);
            bool builders = w.CanMake(Add(w, "engineer1", 70), cell.Def)
                && w.CanMake(Add(w, "engineer2", 80), cell.Def)
                && !w.CanMake(commander, cell.Def);
            w.Remove(commander);
            bool menu = !cell.Def.HQ && !w.CanUpgrade(cell, "") && w.CanMake(cell, w.Specs["1.scout1"])
                && w.CanMake(cell, w.Specs["1.tank1"]) && !w.CanMake(cell, w.Specs["1.engineer1"])
                && !w.CanMake(cell, w.Specs["1.arty1"]);
            Send(w, cell, ActionKind.Train, text: "1.tank1");
            Step(w, 3);
            bool producing = cell.Project > 0;
            for (int i = 0; i < 300 && cell.Queue.Count > 0; i++) w.Step(null);
            Step(w, 30);
            float cost = 1200 - w.Players[0].Mass;
            Test.Check("08.23", builders && menu && producing && cell.Queue.Count == 0
                && w.Units.Count(u => u.Ready && u.Def.Id == "1.tank1") == 1
                && Mathf.Abs(cost - w.Specs["1.tank1"].Mass) < .1f,
                $"Cell builders {builders}, menu {menu}, autonomous production {producing}, cost {cost}");
        }

        static void Escort()
        {
            using var w = Fixture();
            var escort = Add(w, "heavy2", 100);
            var pack = Trio(w, 100);
            var enemy = w.Add(w.Specs["0.scout1"], 1, new Vector2(270, 100));
            foreach (var tank in pack) Send(w, tank, ActionKind.Move, 175);
            Step(w, 1);
            w.Hit(pack[1], 100, enemy.Id);
            Test.Check("08.23", escort.HP == escort.MaxHP && pack[1].MaxHP - pack[1].HP == 100 &&
                escort.Def.Guns.Any(g => g.Kind == ShotKind.AntiMissile),
                "The escort intercepts missiles and takes no portion of a moving tank's damage.");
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
            bool full = carrier.Cargo.Count == 3 && pack.All(u => u.Carrier == carrier.Id)
                && !w.CanCarry(carrier, extra);
            Send(w, carrier, ActionKind.Unload, 124);
            Step(w, 120);
            Test.Check("08.23 14.16", filter && full && carrier.Cargo.Count == 0 && pack.All(u => u.Ready)
                && w.Units.Count(u => u.Ready && u.Def.Id == "1.tank1") == 4,
                $"Raker filter {filter}, three aboard {full}, cargo after unload {carrier.Cargo.Count}");
        }
    }
}
