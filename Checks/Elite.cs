using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Elite
    {
        public static void Run()
        {
            OpeningAndReplay();
            Reconnaissance();
            Groups();
            Engagement();
            Commander();
            VictoryTargets();
            Restrictions();
            IskurProduction();
            Allies();
            ExpansionRoute();
            NuclearDefense();
        }

        static World Field(Rule mode = Rule.Assassination, bool fog = true, bool team = false)
        {
            var map = new CustomMap
            {
                Size = 512, Resolution = 33, Heights = Enumerable.Repeat(2f, 33 * 33).ToArray(),
                Starts = new[] { new Vector2(40, 40), new Vector2(465, 465), new Vector2(40, 425) },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>(),
                Deposits = Array.Empty<Deposit>()
            };
            var setup = new Setup { Difficulty = 3, Fog = fog, Mode = mode, Map = MapKind.Custom,
                Custom = JsonUtility.ToJson(map) };
            setup.Seats[0].AI = true;
            setup.Seats[1].AI = false;
            if (team) setup.Seats = new[] { setup.Seats[0], setup.Seats[1], new Seat { Spawn = 2 } };
            return new World(setup);
        }

        static void Decide(World w, int tick)
        {
            w.Tick = tick;
            w.UpdateIntel();
            w.Think();
        }

        static void OpeningAndReplay()
        {
            var setup = new Setup { Map = MapKind.Highlands, Difficulty = 3, StartMass = 600, StartEnergy = 3000 };
            setup.Seats[0].AI = true;
            setup.Seats[1].Faction = 0;
            using (var legacy = new World(setup, 58))
            {
                for (int i = 0; i < 1800; i++) legacy.Step(null);
                // Recorded in the unmodified two-Elite control before the AI upgrade.
                int digest = legacy.Checksum();
                Test.Check("Elite.01", digest == 951833744, $"v58 Highlands tick 1800 checksum {digest}");
            }
            setup.StartMass = Setup.InitialMass;
            setup.StartEnergy = Setup.InitialEnergy;
            using var a = new World(setup);
            using var b = new World(JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup)));
            int advance = -1, tanks = 0, scout = -1;
            for (int i = 0; i < 3600; i++)
            {
                a.Step(null);
                b.Step(null);
                if (advance < 0 && a.Units.Exists(u => u.Owner == 0 && u.Role == Role.Tank && u.First?.Kind == ActionKind.Advance))
                {
                    advance = a.Tick;
                    tanks = a.Units.Count(u => u.Owner == 0 && u.Ready && u.Role == Role.Tank);
                }
                if (scout < 0 && a.Units.Exists(u => u.Owner == 0 && u.Role == Role.Scout && u.Ready)) scout = a.Tick;
            }
            Test.Check("Elite.02", advance > scout && scout > 0 && tanks >= 2 && advance < 3600,
                $"First scout {scout}, first armored advance {advance}, tanks {tanks}");
            Test.Check("Elite.03", a.Checksum() == b.Checksum(), $"Fresh Elite worlds at tick {a.Tick} {a.Checksum()} / {b.Checksum()}");
        }

        static void Reconnaissance()
        {
            using var w = Field();
            var bomber = w.Add(w.Specs["0.bomber1"], 0, new Vector2(80, 75));
            var contact = w.Add(w.Specs["1.engineer1"], 1, new Vector2(345, 280));
            var old = contact.Pos;
            Decide(w, 1800);
            Test.Check("Elite.04", w.Seen(0, contact) == Visibility.Hidden && bomber.First?.Target == 0 &&
                Vector2.Distance(bomber.First.Pos, old) > 100, "A hidden engineer did not divert the bomber");
            var scout = w.Add(w.Specs["0.scout1"], 0, old + Vector2.right * 10);
            Decide(w, 1810);
            bool acquired = bomber.First?.Target == contact.Id;
            w.Remove(scout);
            contact.Pos = new Vector2(395, 165);
            Decide(w, 1820);
            Test.Check("Elite.05", acquired && bomber.First?.Target == 0 && Vector2.Distance(bomber.First.Pos, old) <= 8,
                $"Lost sight at {old}, search waypoint {bomber.First?.Pos}, hidden location {contact.Pos}");
            Decide(w, 2020);
            Test.Check("Elite.06", bomber.First?.Target == 0 && Vector2.Distance(bomber.First.Pos, old) > 100,
                "An expired report released the strike wing");
        }

        static void Groups()
        {
            using var w = Field(fog: false);
            for (int i = 0; i < 12; i++)
                w.Add(w.Specs["0.tank1"], 0, new Vector2(51 + i * 4, 50));
            var expansion = w.Add(w.Specs["1.mex1"], 1, new Vector2(290, 165));
            var silo = w.Add(w.Specs["1.silo3"], 1, new Vector2(340, 425));
            Decide(w, 2000);
            var tanks = w.Units.Where(u => u.Owner == 0 && u.Role == Role.Tank).ToArray();
            int raiders = tanks.Count(u => u.First != null && Vector2.Distance(u.First.Pos, expansion.Pos) < 20);
            int reserve = tanks.Count(u => u.First?.Kind == ActionKind.Move);
            int main = tanks.Count(u => u.First?.Kind == ActionKind.Advance && Vector2.Distance(u.First.Pos, silo.Pos) < 20);
            Test.Check("Elite.07", raiders == 3 && reserve == 2 && main == 7,
                $"Simultaneous groups, {raiders} raiding, {reserve} in reserve, {main} advancing");
            var outpost = w.Add(w.Specs["0.mex1"], 0, new Vector2(160, 200));
            var intruder = w.Add(w.Specs["1.tank1"], 1, outpost.Pos + Vector2.right * 5);
            Decide(w, 2010);
            int defending = tanks.Count(u => u.First != null && Vector2.Distance(u.First.Pos, intruder.Pos) < 20);
            Test.Check("Elite.08", defending > 0 && defending < tanks.Length, $"Diverted {defending} tanks to the outpost");
        }

        static void Engagement()
        {
            using var w = Field();
            var tank = w.Add(w.Specs["0.tank1"], 0, new Vector2(210, 210));
            var heavy = w.Add(w.Specs["1.heavy3"], 1, new Vector2(232, 210));
            Decide(w, 2150);
            bool withdrew = tank.First?.Kind == ActionKind.Move &&
                Vector2.Distance(tank.First.Pos, heavy.Pos) > Vector2.Distance(tank.Pos, heavy.Pos);
            w.Remove(heavy);
            var lighter = w.Add(w.Specs["1.tank1"], 1, new Vector2(232, 210));
            for (int i = 0; i < 4; i++) w.Add(w.Specs["0.heavy2"], 0, new Vector2(200, 212 + i * 4));
            Decide(w, 2180);
            Test.Check("Elite.13", withdrew && tank.First?.Target == lighter.Id,
                $"Outmatched tank withdrew {withdrew}, reinforced tank ordered to {tank.First?.Kind}");
        }

        static void Commander()
        {
            using var w = Field();
            var leader = w.Get(w.Players[0].Commander);
            leader.Pos = new Vector2(200, 210);
            var enemy = w.Add(w.Specs["1.tank1"], 1, leader.Pos + Vector2.up * 22);
            w.Add(w.Specs["0.energystore1"], 0, new Vector2(90, 90));
            float energy = w.Players[0].Energy = 7500;
            Decide(w, 1250);
            Test.Check("Elite.09", leader.Cooldown > 0 && w.Players[0].Energy < energy &&
                leader.First?.Target == enemy.Id, $"Overcharge cost {energy - w.Players[0].Energy}, order {leader.First?.Kind}");
            leader.HP = leader.MaxHP * .4f;
            Decide(w, 1260);
            Test.Check("Elite.10", leader.First?.Kind == ActionKind.Move &&
                Vector2.Distance(leader.First.Pos, w.Map.Starts[0]) < 10, $"Wounded commander retreats toward {leader.First?.Pos}");
        }

        static void VictoryTargets()
        {
            foreach (Rule rule in new[] { Rule.Assassination, Rule.Supremacy, Rule.Annihilation })
            {
                using var w = Field(rule, false);
                var leader = w.Get(w.Players[1].Commander);
                leader.HP = 100;
                if (rule == Rule.Supremacy) w.Remove(leader);
                // Put every candidate outside the battery's 293-unit minimum range.
                var engineer = w.Add(w.Specs["1.engineer1"], 1, new Vector2(345, 295));
                var battery = w.Add(w.Specs["0.howitzer3"], 0, new Vector2(62, 54));
                var silo = w.Add(w.Specs["1.silo3"], 1, new Vector2(335, 380));
                w.Add(w.Specs["0.bomber3"], 0, new Vector2(76, 76));
                Decide(w, 3200);
                var expected = rule == Rule.Assassination ? leader : rule == Rule.Supremacy ? engineer : silo;
                Test.Check("Elite.11", battery.First?.Target == expected.Id,
                    $"{rule} battery selected {w.Get(battery.First?.Target ?? 0)?.Role}");
            }
        }

        static void Allies()
        {
            using var w = Field(team: true);
            for (int i = 0; i < 9; i++) w.Add(w.Specs["0.tank1"], 0, new Vector2(51 + i * 4, 50));
            var ally = w.Get(w.Players[2].Commander);
            var enemy = w.Add(w.Specs["1.tank1"], 1, ally.Pos + Vector2.right * 25);
            Decide(w, 2200);
            int help = w.Units.Count(u => u.Owner == 0 && u.Role == Role.Tank &&
                u.First != null && Vector2.Distance(u.First.Pos, enemy.Pos) < 20);
            Test.Check("Elite.14", help > 0 && ally.First == null && !ally.AutoCharge,
                $"Sent {help} tanks in response to allied vision, allied commander kept its orders");
        }

        static void IskurProduction()
        {
            var setup = new Setup { Map = MapKind.Highlands, Difficulty = 3, MaxTier = 1, Army = 1 };
            setup.Seats[0].AI = true;
            setup.Seats[0].Faction = 2;
            setup.Seats[1].AI = false;
            using var w = new World(setup);
            for (int i = 0; i < 1500; i++) w.Step(null);
            int tanks = w.Units.Count(u => u.Owner == 0 && u.Role == Role.Tank);
            int designators = w.Units.Count(u => u.Owner == 0 && u.Def.Id == "2.arty1");
            Test.Check("Elite.15", tanks > 5 && designators <= Mathf.Max(1, tanks / 8 + 1),
                $"Iskur T1 tanks {tanks}, designators {designators}");
        }

        static void ExpansionRoute()
        {
            foreach (bool scout in new[] { false, true })
            {
                using var w = Field();
                w.Map.Deposits.Clear();
                w.Map.Deposits.Add(new Deposit { Pos = new Vector2(350, 95), Kind = DepositKind.Mass });
                var worker = w.Add(w.Specs["0.engineer1"], 0, new Vector2(120, 95));
                var turret = w.Add(w.Specs["1.turret1"], 1, new Vector2(245, 105));
                if (scout) w.Add(w.Specs["0.scout1"], 0, new Vector2(245, 90));
                Decide(w, 2200);
                bool building = worker.First?.Kind == ActionKind.Build && worker.First.Text == "0.mex1";
                Test.Check("Elite.16", (w.Seen(0, turret) == Visibility.Visible) == scout && building != scout,
                    $"Turret observed {scout}, engineer order {worker.First?.Kind} {worker.First?.Text}");
            }
        }

        static void NuclearDefense()
        {
            using var w = Field(fog: false);
            var silo = w.Add(w.Specs["0.silo3"], 0, new Vector2(74, 68));
            var defense = w.Add(w.Specs["1.antinuke3"], 1, new Vector2(450, 428));
            silo.Ammo = 1;
            Decide(w, 3200);
            bool held = silo.Ammo == 1;
            w.Remove(defense);
            Decide(w, 3210);
            Test.Check("Elite.17", held && silo.Ammo == 0 && w.NextNukeLaunch(silo) > w.Tick,
                $"Saved warhead under coverage {held}, launch scheduled at tick {w.NextNukeLaunch(silo)} after clearance");
        }

        static void Restrictions()
        {
            var setup = new Setup { Difficulty = 3, Cap = 30, MaxTier = 1, Banned = new[] { "0.tank1", "0.scout1" } };
            setup.Seats[0].AI = true;
            using var w = new World(setup);
            for (int i = 0; i < 1200; i++) w.Step(null);
            Test.Check("Elite.12", w.Players[0].Count > 1 && w.Players[0].Count <= setup.Cap &&
                w.Units.Where(u => u.Owner == 0).All(u => w.Allowed(u.Def)), $"Restricted Elite built to {w.Players[0].Count} units");
        }
    }
}
