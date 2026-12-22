using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Experimentals
    {
        static World Arena(bool sea = false)
        {
            const int n = 33;
            var heights = new float[n * n];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++) heights[z*n+x] = sea && x > 6 ? -12 : 2;
            var map = new CustomMap {
                Size = 560, Resolution = n, Heights = heights,
                Starts = new[] { new Vector2(50, 50), new Vector2(50, 510) },
                Deposits = Array.Empty<Deposit>(), Trees = Array.Empty<Vector2>(),
                Ruins = Array.Empty<Vector2>(), Rocks = Array.Empty<Vector2>()
            };
            var w = new World(new Setup {
                Army = 0, Fog = false, Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Seats = new[] { new Seat(), new Seat { Faction = 1, Team = 1, Spawn = 1 } }
            });
            w.Add(w.Specs["0.gen3"], 0, new Vector2(50, 70));
            return w;
        }

        static void Clash(string design, string opponent, int size, bool sea = false)
        {
            using var w = Arena(sea);
            var solo = w.Add(w.Specs[design], 0, new Vector2(280, 205));
            var force = new Unit[size];
            for (int i = 0; i < size; i++)
                force[i] = w.Add(w.Specs[opponent], 1, new Vector2(262 + 12*(i%4), 330 + 14*(i/4)));
            w.Issue(new Command { Kind = ActionKind.Advance, Ids = new[] { solo.Id }, Pos = new Vector2(280, 355) });
            w.Issue(new Command { Kind = ActionKind.Advance, Ids = force.Select(u => u.Id).ToArray(),
                Player = 1, Pos = new Vector2(280, 190) });
            while (w.Tick < 900 && !solo.Dead && force.Any(u => !u.Dead)) w.Step(null);
            int kills = force.Count(u => u.Dead);
            Test.Check("Experimental.Battle", !solo.Dead && kills == size,
                $"{solo.Def.Name} destroyed {kills}/{size} {opponent} in {w.Tick * World.Dt:F1}s. Hull {solo.HP:F0}/{solo.MaxHP:F0}, shield {solo.Shield:F0}.");
        }

        static void Intercept(string design, int count, bool expectKill = true)
        {
            using var w = Arena();
            var solo = w.Add(w.Specs[design], 0, new Vector2(280, 205));
            var wing = new int[count];
            for (int i = 0; i < wing.Length; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                var start = new Vector2(280 + side * (180 + 15 * (i / 16)), 149 + 16 * ((i / 2) % 8));
                wing[i] = w.Add(w.Specs["0.fighter3"], 1, start).Id;
            }
            w.Issue(new Command { Kind = ActionKind.Advance, Ids = new[] { solo.Id }, Pos = new Vector2(280, 390) });
            w.Issue(new Command { Kind = ActionKind.Attack, Ids = wing, Player = 1, Target = solo.Id, Pos = solo.Pos });
            while (w.Tick < 900 && !solo.Dead && wing.Any(id => w.Get(id) != null)) w.Step(null);
            // A smaller wing should be able to strip the shield and inflict serious damage.
            bool crippled = !solo.Dead && solo.Shield == 0 && solo.HP < solo.MaxHP * .25f && wing.All(id => w.Get(id) == null);
            Test.Check("Experimental.Interception", expectKill ? solo.Dead : crippled,
                $"{count} T3 fighters against {solo.Def.Name} in {w.Tick * World.Dt:F1}s. Hull {solo.HP:F0}, shield {solo.Shield:F0}, fighters left {wing.Count(id => w.Get(id) != null)}.");
        }

        static void SiegePower()
        {
            using var w = Arena();
            var battery = w.Add(w.Specs["2.supergun4"], 0, new Vector2(280, 100));
            var plant = w.Units.Single(u => u.Def.Id == "0.gen3");
            plant.Off = true;
            w.Get(w.Players[0].Commander).Off = true;
            w.Players[0].Energy = 0;
            w.Issue(new Command { Kind = ActionKind.Ground, Ids = new[] { battery.Id }, Pos = new Vector2(280, 510) });
            var mount = battery.Mounts[0];
            for (int i = 0; i < 120; i++) w.Step(null);
            bool stalled = mount.Charged == 0 && mount.Fired < 0;
            w.Add(w.Specs["3.reactor4"], 0, new Vector2(100, 100));
            for (int i = 0; i < 39; i++) w.Step(null);
            float partial = mount.Charged;
            w.Step(null);
            Test.Check("Experimental.Charge", stalled && partial == 29250 && mount.Fired == w.Tick - 1 && mount.Charged == 0,
                $"Meridian Driver held without power {stalled}, stored {partial} after 3.9 s and fired on tick {mount.Fired}.");
        }

        public static void Run()
        {
            foreach (var id in new[] { "0.bastion4", "1.walker4", "3.walker4", "3.behemoth4" })
            {
                Clash(id, "1.heavy2", 12);
                Clash(id, "0.heavy3", 8);
            }
            foreach (var id in new[] { "2.flyingcarrier4", "3.gunship4" })
                Clash(id, "1.aa2", 8);
            foreach (var id in new[] { "0.breakwater4", "2.ark4", "1.carrier4" })
                Clash(id, "1.frigate1", 8, true);

            Intercept("2.flyingcarrier4", 24, expectKill: false);
            Intercept("2.flyingcarrier4", 40);
            Intercept("3.gunship4", 24);
            SiegePower();

            using var w = Arena();
            var p = w.Players[0];
            w.Step(null);
            float mass = p.MassRate, energy = p.EnergyRate;
            var reactor = w.Add(w.Specs["3.reactor4"], 0, new Vector2(100, 70));
            w.Step(null);
            bool Fixed() => p.MassRate - mass == 10000 && p.EnergyRate - energy == 1000000;
            bool idle = Fixed();
            w.Add(w.Specs["2.supergun4"], 0, new Vector2(150, 90));
            w.Step(null);
            bool loaded = Fixed() && p.EnergySpend > 0;
            w.Issue(new Command { Kind = ActionKind.Toggle, Ids = new[] { reactor.Id } });
            w.Step(null);
            Test.Check("Experimental.Economy", idle && loaded && p.MassRate == mass && p.EnergyRate == energy,
                $"Fixed +10,000 mass and +1,000,000 energy per second while idle {idle}, under load {loaded}. Switched off at {p.MassRate}/{p.EnergyRate}.");
        }
    }
}
