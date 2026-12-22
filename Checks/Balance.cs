using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Balance
    {
        public static void Run()
        {
            var setup = new Setup { Mode = Rule.Sandbox };
            setup.Seats[1].AI = false;
            using var world = new World(setup);
            var player = world.Players[0];
            var specs = world.Specs;
            var rig = world.Get(player.Commander);
            world.Step(null);
            Test.Check("Balance.01", player.Mass == 650 && player.Energy == 3900 && player.MassCap == 650 &&
                player.EnergyCap == 3900 && player.MassRate == 1 && player.EnergyRate == 20 && rig.Def.Power == 10,
                $"Opening reserves {player.Mass}/{player.Energy}, rates {player.MassRate}/{player.EnergyRate}, power {rig.Def.Power}");

            var units = specs.Values.Where(s => !s.Debris).ToList();
            Test.Check("Balance.02", units.Count >= 421 && units.All(s => s.Mass > 0 && s.Energy > 0 && s.Work > 0),
                $"{units.Count} designs have construction profiles");
            for (int f = 0; f < 4; f++)
            {
                var basic = specs[$"{f}.mex1"];
                var advanced = specs[$"{f}.mex2"];
                var elite = specs[$"{f}.mex3"];
                Test.Check("Balance.03", basic.Mass == 36 && basic.Energy == 360 && basic.Work == 60 &&
                    basic.MassIn == 2 && advanced.MassIn == 6 && elite.MassIn == 18 &&
                    basic.Drain == 2 && advanced.Drain == 9 && elite.Drain == 54 &&
                    specs[$"{f}.gen1"].EnergyIn == 20 && specs[$"{f}.gen2"].EnergyIn == 500 &&
                    specs[$"{f}.gen3"].EnergyIn == 2500, $"Faction {f} income and upkeep across all tech levels");
                Price(basic, advanced, 900, 5400, 900);
                Price(advanced, elite, 4600, 31625, 2875);
                Price(specs[$"{f}.land1"], specs[$"{f}.land2hq"], 1170, 9100, 2300);
                Price(specs[$"{f}.land2hq"], specs[$"{f}.land3hq"], 3810, 36200, 12000);
                Price(specs[$"{f}.land2hq"], specs[$"{f}.land3support"], 860, 6800, 3200);
            }

            void Price(Spec from, Spec to, float cost, float drain, float time)
            {
                world.RefitCost(from, to, out float mass, out float energy, out float work);
                Test.Check("Balance.04", mass == cost && energy == drain && work == time,
                    $"{from.Id} to {to.Id} costs {mass} mass, {energy} energy and {work} work");
            }

            var yard = world.Add(specs["0.land1"], 0, rig.Pos + Vector2.right * 20);
            var tank = specs["0.tank1"];
            world.Issue(new Command { Player = 0, Kind = ActionKind.Train, Ids = new[] { yard.Id }, Text = tank.Id });
            int ticks = 0;
            while (ticks < 160 && !world.Units.Any(u => u.Def == tank && u.Ready))
            {
                world.Step(null);
                ticks++;
            }
            Test.Check("Balance.05", tank.Mass == 56 && tank.Energy == 266 && yard.Def.Power == 20 &&
                ticks >= 150 && ticks <= 151 && Mathf.Abs(tank.Speed - 3.4f * Catalog.MapScale) < .001f,
                $"Basic tank took {ticks} ticks on an unassisted land line and moves at {tank.Speed} world units/s");
            foreach (var (key, expectedMass, expectedEnergy, seconds) in new[] {
                ("missile2", 250, 3600, 30), ("silo3", 12000, 1500000, 300),
                ("missilesub3", 12000, 1500000, 300), ("antinuke3", 3600, 360000, 240) })
            {
                var launcher = world.Add(specs["0." + key], 0, rig.Pos);
                world.IndustryAmmoPrice(launcher, out float work, out float mass, out float energy);
                Test.Check("Balance.06", mass == expectedMass && energy == expectedEnergy && work == seconds * launcher.Def.Power,
                    $"{key} ammunition costs {mass} mass, {energy} energy and {work / launcher.Def.Power}s");
            }

            var builder = world.Add(specs["1.engineer3"], 0, rig.Pos + Vector2.up * 15);
            var dome = world.Add(specs["1.shield2"], 0, rig.Pos + Vector2.up * 25);
            var prices = new[] { 300, 800, 1200, 1800 };
            int step = 0;
            foreach (var capacity in new[] { 7000, 10000, 13000, 16500 })
            {
                var stage = specs[dome.Def.Upgrade];
                world.UpgradeCost(dome, stage, out float cost, out _, out _);
                bool offered = world.CanUpgrade(dome, stage.Id) && world.CanMake(builder, stage) == (capacity == 13000);
                world.Issue(new Command { Player = 0, Kind = ActionKind.Upgrade, Ids = new[] { dome.Id }, Text = stage.Id });
                for (int tick = 0; tick < 1600 && dome.Def != stage; tick++)
                {
                    player.Mass = 10000;
                    player.Energy = 100000;
                    world.Industry();
                }
                Test.Check("Balance.08", offered && cost == prices[step++] && dome.Def == stage && dome.Shield == capacity,
                    $"{stage.Name} costs {cost} mass to upgrade and provides {dome.Shield} shield points");
            }

            using var legacy = new World(new Setup(), 68);
            var burst = legacy.Specs["2.flyingcarrier4"].Guns[0];
            var beam = specs["2.flyingcarrier4"].Guns[0];
            Test.Check("Balance.10", !burst.ContinuousBeam && burst.Salvo == 8 &&
                legacy.Specs["2.tank1"].Guns[0].Range == 26 * Catalog.MapScale &&
                legacy.Specs["2.ark4"].Guns[0].Range == 150 * Catalog.MapScale &&
                legacy.Specs["0.bastion4"].HP == 12500,
                "v68 retains the original skimmer, carrier burst, naval range and foundry hull");
            Test.Check("Balance.11", beam.ContinuousBeam && beam.Salvo == 1 &&
                Mathf.Approximately(beam.Damage / World.Dt, 3330) && beam.Splash == 2 * Catalog.MapScale &&
                specs["2.ark4"].Guns[0].Range == 75 * Catalog.MapScale &&
                specs["2.ark4"].Guns[0].ContinuousBeam,
                $"Sunline delivers {beam.Damage} per tick. Floating Meridian keeps its sustained close-range beam.");

            using var previous = new World(new Setup(), 66);
            Test.Check("Balance.09", previous.Specs["3.reactor4"].MassIn == 1000 && previous.Specs["3.reactor4"].EnergyIn == 100000
                && previous.Specs["1.shield2"].Upgrade == "1.shield3" && previous.Specs["2.supergun4"].Guns[0].ChargeCost == 0,
                "v66 retains its reactor, shield and artillery profiles");

            using var old = new World(new Setup { StartMass = 600, StartEnergy = 3000 }, 63);
            var factory = old.Specs["0.land1"];
            old.RefitCost(factory, old.Specs["0.land2hq"], out float m, out float e, out float w);
            Test.Check("Balance.07", factory.Work == 660 && factory.Power == 14 && old.Specs["0.mex1"].MassIn == 3 &&
                m == 580 && e == 4300 && Mathf.Abs(w - 1513.6f) < .001f, $"v63 land HQ costs {m}/{e}/{w}");
        }
    }
}
