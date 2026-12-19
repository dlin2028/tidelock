using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class IskurDoctrine
    {
        public static void Run()
        {
            Decoys();
            NewMounts();
        }

        static World Fixture(bool fog = true)
        {
            const int resolution = 145;
            var map = new CustomMap
            {
                Size = 720, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(54, 54), new Vector2(480, 54) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = i / resolution > 100 ? -12 : i % resolution == 73 ? 38 : 2;
            var w = new World(new Setup
            {
                Km = 7, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0,
                StartEnergy = 6000, Share = false, Fog = fog,
                Seats = new[] { new Seat { Faction = 2 }, new Seat { Team = 1, Spawn = 1 } }
            });
            foreach (var u in w.Units) w.Remove(u);
            Add(w, "2.gen3", 61, 61);
            return w;
        }

        static Unit Add(World w, string key, float x, float z, int owner = 0)
            => w.Add(w.Specs[key], owner, new Vector2(x, z));

        static void Wait(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        static bool Fired(World w, Unit u)
        {
            int before = u.Mounts[0].Fired;
            for (int i = 0; i < 18 && before == u.Mounts[0].Fired; i++) w.Step(null);
            return before != u.Mounts[0].Fired;
        }

        static void Decoys()
        {
            using var w = Fixture();
            w.Add(new Spec { Role = Role.Radar, Vision = 0, Radar = 140 }, 1, new Vector2(210, 166));
            Unit drone = Add(w, "2.fighter2", 150, 166);
            Unit ally = Add(w, "2.tank1", 154, 170);
            w.UpdateIntel();
            var echoes = w.Contacts(1).Where(c => c.Id < 0).ToArray();
            bool masked = w.Seen(1, ally) == Visibility.Hidden;
            w.Tick += 30;
            w.UpdateIntel();
            bool moved = echoes.All(c => w.Contacts(1).Any(next => next.Id == c.Id && next.Pos != c.Pos));
            drone.Off = true;
            w.UpdateIntel();
            Test.Check("08.23 15.13", masked && echoes.Length == 2 && moved &&
                w.Seen(1, ally) >= Visibility.Unknown && !w.Contacts(1).Any(c => c.Id < 0),
                $"Isofoil masked an ally and projected {echoes.Length} moving returns. Disabling it restored the real contact.");
        }

        static void NewMounts()
        {
            using var w = Fixture(fog: false);
            Unit prism = Add(w, "2.arty1", 134, 130), depot = Add(w, "0.gen3", 134, 168, 1);
            Wait(w, 17);
            Test.Check("08.23 10.10", prism.Layer == Layer.Hover && depot.HP < depot.MaxHP,
                $"Prism dealt {depot.MaxHP - depot.HP} damage");
            Unit hunter = Add(w, "2.submarine1", 190, 564);
            Unit target = Add(w, "0.battleship3", 190, 603, 1);
            target.Stance = 2;
            bool fired = Fired(w, hunter);
            var linked = w.Shots.Where(s => s.Source == hunter.Id).ToArray();
            Test.Check("08.23 10.11", fired && linked.Length == 2 && hunter.Mounts[0].Sequence == 1 &&
                Mathf.Approximately(linked.Sum(shot => shot.Damage), hunter.Def.Guns[0].Damage),
                $"One Blind Angle discharge launched {linked.Length} torpedoes sharing {hunter.Def.Guns[0].Damage} damage");
        }
    }
}
