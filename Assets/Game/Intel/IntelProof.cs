using System;
using UnityEngine;

namespace Tide
{
    public static class IntelProof
    {
        public static void Run()
        {
            using World world = CreateWorld();
            Vector2 west = new Vector2(61.5f, 151.5f);
            Vector2 east = new Vector2(151.5f, 151.5f);
            var radar = world.Add(new Spec { Vision = 120, Radar = 145 }, 1, west);
            var building = world.Add(new Spec { Building = true, Vision = 0 }, 2, east);
            east = building.Pos;
            var tank = world.Add(new Spec { Vision = 0 }, 2, east + Vector2.up * 3);
            var outposts = new Unit[112];
            var spotter = new Spec { Vision = 17 };
            for (int i = 0; i < outposts.Length; i++)
                outposts[i] = world.Add(spotter, 0, new Vector2(16.5f + i % 14 * 3, 16.5f + i / 14 * 3));

            Scan(world);
            Check(world.Lit(1, outposts[0].Pos), "large allied vision pass lights the scouts' positions");
            Check(!world.Lit(0, east) && !world.Explored(0, east), "ridge blocks allied visual scouting");
            Check(world.Seen(0, building) == Visibility.Unknown && world.Seen(1, building) == Visibility.Unknown,
                "allies share radar, including when resource sharing is disabled");
            Check(world.Seen(-1, building) == Visibility.Visible && world.Seen(2, building) == Visibility.Visible,
                "owner and spectator see live units");
            foreach (Unit outpost in outposts) world.Remove(outpost);

            Vector2 overlook = east + Vector2.left * 12;
            var scout = world.Add(new Spec { Vision = 28 }, 0, overlook);
            Scan(world);
            Check(world.Lit(1, east) && world.Explored(1, east), "allies share direct vision and explored ground");
            Check(world.Seen(1, building) == Visibility.Visible && world.Seen(1, tank) == Visibility.Visible,
                "direct sight identifies a building and a mobile unit");
            world.Remove(scout);
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Tracked && !world.Lit(0, east) && world.Explored(0, east),
                "radar tracks a recently identified unit beyond optical view");

            world.Tick += 310;
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Unknown && world.Seen(0, building) == Visibility.Tracked,
                "mobile identification expires before structure identification");
            radar.Active = false;
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Hidden && world.Seen(0, building) == Visibility.Memory,
                "power loss ends active detection and retains structure memory");
            Check(HasStructure(world, building.Id, east), "structure memory uses the last visual location");
            world.Remove(building);
            Scan(world);
            Check(HasStructure(world, building.Id, east), "death outside vision preserves structure memory");
            scout = world.Add(new Spec { Vision = 28 }, 0, overlook);
            Scan(world);
            Check(!HasStructure(world, building.Id, east), "rescouting an empty site clears structure memory");
            world.Remove(scout);

            TestDeception(world, radar, tank, east);
            TestSubmerged(world);
            world.Config.Fog = false;
            Check(world.Seen(0, tank) == Visibility.Visible && world.Lit(0, east) && world.Explored(0, east),
                "fog-disabled matches expose units and terrain");
        }

        static void TestDeception(World world, Unit radar, Unit tank, Vector2 point)
        {
            world.Refit(radar, new Spec { Vision = 0, Radar = 145 });
            radar.Active = true;
            var jammer = world.Add(new Spec { Vision = 0, Jamming = 38 }, 2, point);
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Hidden && HasDecoy(world),
                "jamming suppresses hostile radar returns and creates false contacts");

            var omni = world.Add(new Spec { Vision = 0, Omni = 45 }, 1, point);
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Visible && !HasDecoy(world), "Omni reveals jammed units and rejects decoys");
            world.Remove(omni);
            jammer.Off = true;
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Tracked && !HasDecoy(world),
                "disabled jammers stop masking and deceiving");

            var veil = world.Add(new Spec { Vision = 0, Veil = 15 }, 2, point);
            Scan(world);
            Check(world.Seen(0, tank) == Visibility.Hidden, "area stealth masks nearby friendly units");
            veil.Off = true;
            radar.Active = false;
            var cloak = world.Add(new Spec { Vision = 0, Cloak = true }, 2, point);
            var scout = world.Add(new Spec { Vision = 30 }, 0, point + Vector2.right * 15);
            Scan(world);
            Check(world.Lit(0, point) && world.Seen(0, cloak) == Visibility.Hidden, "powered cloak defeats distant visual detection");
            scout.Pos = point + Vector2.right * 3;
            Scan(world);
            Check(world.Seen(0, cloak) == Visibility.Visible, "close scouting can see a cloaked unit");
            scout.Pos = point + Vector2.right * 15;
            cloak.Active = false;
            Scan(world);
            Check(world.Seen(0, cloak) == Visibility.Visible, "cloak fails without power");
        }

        static void TestSubmerged(World world)
        {
            Vector2 water = new Vector2(238.5f, 151.5f);
            var frigate = world.Add(new Spec { Layer = Layer.Naval, Vision = 40, Radar = 80, Sonar = 60 }, 0, water);
            var submarine = world.Add(new Spec { Layer = Layer.Sub, Vision = 0, Stealth = true }, 2, water + Vector2.right * 18);
            Scan(world);
            Check(world.Seen(0, submarine) == Visibility.Hidden, "personal stealth protects against sonar");
            submarine.Active = false;
            Scan(world);
            Check(world.Seen(0, submarine) == Visibility.Unknown, "unmasked sonar return remains unidentified");
            world.Refit(frigate, new Spec { Layer = Layer.Naval, Vision = 40, Radar = 80 });
            Scan(world);
            Check(world.Seen(0, submarine) == Visibility.Hidden, "visual sight and radar alone miss submerged units");
            submarine.Active = true;
            world.Refit(frigate, new Spec { Layer = Layer.Naval, Vision = 40, Omni = 35 });
            Scan(world);
            Check(world.Seen(0, submarine) == Visibility.Visible, "Omni identifies a submerged stealth target");
        }

        static World CreateWorld()
        {
            const int resolution = 31;
            var map = new CustomMap
            {
                Size = 300, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(30, 42), new Vector2(30, 255), new Vector2(255, 42) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
                map.Heights[z * resolution + x] = x >= 21 ? -8 : (x >= 11 && x <= 12 ? 36 : 2);

            var world = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Army = 0, Mode = Rule.Sandbox, Share = false,
                Seats = new[] { new Seat { Spawn = 0 }, new Seat { Spawn = 1 }, new Seat { Spawn = 2, Team = 1 } }
            });
            foreach (Unit u in world.Units) world.Remove(u);
            return world;
        }

        static void Scan(World world)
        {
            world.Tick++;
            world.UpdateIntel();
        }

        static bool HasDecoy(World world)
        {
            foreach (Contact contact in world.Contacts(0))
                if (contact.Id < 0 && contact.Def == null) return true;
            return false;
        }

        static bool HasStructure(World world, int id, Vector2 pos)
        {
            foreach (Contact contact in world.Contacts(0))
                if (contact.Id == id && contact.Def != null && contact.Pos == pos) return true;
            return false;
        }

        static void Check(bool condition, string context)
        {
            if (!condition) throw new InvalidOperationException("Intel proof failed: " + context);
        }
    }
}
