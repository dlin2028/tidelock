using System;
using UnityEngine;

namespace Tide
{
    public static class XebyllDoctrine
    {
        public static void Run()
        {
            NoDamageSharing();
            LocalStores();
            NoBroodSpawns();
        }

        static World Match()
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
                Fog = false, Share = false, StartMass = 0, StartEnergy = 6000,
                Seats = new[] { new Seat { Name = "Herd", Faction = 3 },
                    new Seat { Name = "Opponent", Team = 1, Spawn = 1 } }
            });
            foreach (Unit unit in world.Units) world.Remove(unit);
            return world;
        }

        static Unit Add(World w, string key, float x, float y = 100) =>
            w.Add(w.Specs["3." + key], 0, new Vector2(x, y));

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

        static void NoDamageSharing()
        {
            using var w = Match();
            Unit ox = Add(w, "heavy2", 60);
            Unit spare = Add(w, "heavy2", 72);
            Unit tank = Add(w, "tank1", 65);
            Unit other = Add(w, "tank1", 98);
            Unit enemy = w.Add(w.Specs["0.scout1"], 1, new Vector2(145, 100));
            w.Hit(tank, 100, enemy.Id);
            w.Hit(other, 100, enemy.Id);
            Test.Check("08.23", ox.HP == ox.MaxHP && tank.MaxHP - tank.HP == 100 && spare.HP == spare.MaxHP &&
                other.MaxHP - other.HP == 100 && w.Players[1].Damage == 200,
                $"Tank took {tank.MaxHP - tank.HP}. Nearest Ox took {ox.MaxHP - ox.HP}, second took {spare.MaxHP - spare.HP}. Total damage {w.Players[1].Damage}.");
        }

        static void NoBroodSpawns()
        {
            using var w = Match();
            var bastion = Add(w, "heavy3", 70);
            var grazer = Add(w, "mobilejammer2", 120);
            grazer.Biomass = 126;
            w.Hit(bastion, bastion.MaxHP * .6f);
            Step(w, 160);
            Test.Check("08.23", w.Units.Count == 2 && grazer.Biomass == 126 &&
                Array.Exists(bastion.Def.Guns, g => g.Kind == ShotKind.AntiMissile),
                "A damaged bastion and stocked grazer retain their support roles without spawning guards.");
        }

        static void LocalStores()
        {
            using var w = Match();
            Unit carrier = Add(w, "tank2", 65);
            Unit wreck = Wreck(w, 68);
            Unit remote = Add(w, "mobileshield2", 140);
            Unit patient = Add(w, "tank1", 144);
            w.Hit(patient, 100);
            Step(w, 10);
            Test.Check("08.23", Mathf.Abs(carrier.Biomass - 16) < .01f &&
                Mathf.Abs(wreck.Salvage + carrier.Biomass - 80) < .01f && remote.Biomass == 0 &&
                patient.MaxHP - patient.HP == 100, "Wreck salvage stays with the collector until delivery.");
        }
    }
}
