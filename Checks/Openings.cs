using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Openings
    {
        public static void Run()
        {
            foreach (int km in new[] { 5, 10 })
            for (int faction = 0; faction < 4; faction++)
            {
                Play(km, faction, false);
                Play(km, faction, true);
            }
        }

        static void Play(int km, int faction, bool hydro)
        {
            var setup = new Setup { Map = MapKind.Estuary, Seed = 144, Km = km };
            setup.Seats[0].Faction = faction;
            setup.Seats[1].AI = false;
            using var w = new World(setup);
            var player = w.Players[0];
            var acu = w.Get(player.Commander);
            var start = acu.Pos;
            var nearby = w.Map.Deposits.OrderBy(d => (d.Pos - start).sqrMagnitude);
            var mass = nearby.Where(d => d.Kind == DepositKind.Mass).Take(4).ToArray();
            var site = nearby.First(d => d.Kind == DepositKind.Hydro);
            string name = $"{km} km {w.Factions[faction]} {(hydro ? "hydro rush" : "triple land")}";
            void Order(Unit unit, ActionKind kind, Vector2 pos = default, string key = "", int target = 0) =>
                w.Issue(new Command { Player = 0, Ids = new[] { unit.Id }, Kind = kind, Append = true,
                    Pos = pos, Text = key == "" ? "" : $"{faction}.{key}", Target = target });
            void Build(string key, int x, int y) => Order(acu, ActionKind.Build, start + new Vector2(x, y), key);
            void Mex(int index) => Order(acu, ActionKind.Build, mass[index].Pos, "mex1");

            float minMass = player.Mass, minEnergy = player.Energy, distance = 0;
            int stalls = 0;
            void Advance(int until, Unit project = null)
            {
                for (int i = w.Tick; i < until && project?.Ready != true; i++)
                {
                    w.Step(null);
                    if (player.Efficiency < .999f) stalls++;
                    minMass = Mathf.Min(minMass, player.Mass);
                    minEnergy = Mathf.Min(minEnergy, player.Energy);
                    distance = Mathf.Max(distance, (acu.Pos - start).magnitude);
                }
            }

            // On Kingfisher Run, put the hydro opener's first factory beside the plant.
            if (hydro) Build("land1", -10, -16);
            else Build("land1", -8, 0);
            Advance(1);
            var factory = w.Units.Single(u => u.Owner == 0 && u.Role == Role.Factory);
            for (int i = 0; i < 3; i++) Order(factory, ActionKind.Train, key: "engineer1");
            Advance(300);
            Test.Check("Openings.01", factory.Ready && Mathf.Abs(player.Mass - 440) < .1f &&
                Mathf.Abs(player.Energy - 2400) < .1f, $"{name} at 30s, {player.Mass:F1} mass and {player.Energy:F1} energy");

            if (hydro)
            {
                for (int i = 0; i < 4; i++) Mex(i);
                Advance(430);
                var engineer = w.Units.First(u => u.Owner == 0 && u.Role == Role.Engineer);
                // Move off the ramp before building so the factory can keep producing.
                Order(engineer, ActionKind.Move, start + new Vector2(-6, -10));
                Order(engineer, ActionKind.Build, site.Pos, "hydro1");
                Advance(540);
                var plant = w.Units.FirstOrDefault(u => u.Owner == 0 && u.Role == Role.Hydro);
                Test.Check("Openings.02", plant != null && plant.Progress > 0 && acu.First == null,
                    $"{name} at 54s, first engineer has built {plant?.Progress:P0} of the plant while the commander builds four extractors");
                if (plant == null) return;
                Order(acu, ActionKind.Repair, target: plant.Id);
                Build("land1", 8, 0);
                Advance(560);
                var second = w.Units.Single(u => u.Owner == 0 && u.Role == Role.Engineer && u != engineer);
                Order(second, ActionKind.Move, start + new Vector2(-8, -8));
                Order(second, ActionKind.Repair, target: plant.Id);
                Advance(750, plant);
                Test.Check("Openings.03", plant.Ready, $"{name} at {w.Tick * World.Dt:F1}s, plant {plant.Progress:P0} complete");
                Advance(1050);
            }
            else
            {
                Build("gen1", -10, -6);
                Build("gen1", -6, -6);
                Mex(0);
                Mex(1);
                Build("gen1", -2, -6);
                Mex(2);
                Mex(3);
                Build("gen1", 2, -6);
                Build("gen1", 6, -6);
                Build("land1", 8, 0);
                Build("gen1", 10, -6);
                Build("land1", 0, -12);
                Advance(1890);
            }
            int Count(Role role) => w.Units.Count(u => u.Owner == 0 && u.Role == role && u.Ready);
            Test.Check("Openings.04", stalls == 0 && distance < .1f && player.Reclaimed == 0 &&
                Count(Role.Engineer) == 3 && Count(Role.Extractor) == 4 && Count(Role.Factory) == (hydro ? 2 : 3) &&
                Count(Role.Generator) == (hydro ? 0 : 6) && acu.First == null,
                $"{name} at {w.Tick * World.Dt}s, {stalls} stalled ticks, {distance:F1} travel, " +
                $"minimum reserves {minMass:F1} mass and {minEnergy:F1} energy, {Count(Role.Engineer)} engineers, " +
                $"{Count(Role.Extractor)} extractors, {Count(Role.Factory)} factories, {Count(Role.Generator)} generators");
        }
    }
}
