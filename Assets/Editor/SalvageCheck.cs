using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class SalvageCheck
    {
        public static void Verify()
        {
            const int resolution = 21;
            var map = new CustomMap
            {
                Size = 250,
                Resolution = resolution,
                Heights = Enumerable.Repeat(2f, resolution * resolution).ToArray(),
                Starts = new[] { new Vector2(38, 42) },
                Deposits = Array.Empty<Deposit>(),
                Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(),
                Ruins = Array.Empty<Vector2>()
            };
            using var world = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Army = 0, Mode = Rule.Sandbox,
                StartMass = 0, StartEnergy = 0, Fog = false, Seats = new[] { new Seat() }
            });
            foreach (var unit in world.Units)
                world.Remove(unit);

            var site = new Vector2(65, 65);
            var engineer = world.Add(world.Find(0, Role.Engineer), 0, site - Vector2.right * 7);
            var wall = world.Find(0, Role.Wall);
            var wreck = world.Add(world.Find(-1, Role.Wreck), -1, site);
            var tree = world.Add(world.Find(-1, Role.Tree), -1, site + Vector2.right);
            wreck.Salvage = 300;
            wreck.SalvageEnergy = 500;
            tree.Salvage = 3;
            tree.SalvageEnergy = 45;
            var player = world.Players[0];
            Unit Foundation() => world.Units.Find(unit => unit.Def == wall && unit.Pos == site);
            void Build() => world.Issue(new Command
            {
                Kind = ActionKind.Build, Ids = new[] { engineer.Id }, Text = wall.Id, Pos = site
            });

            Check(world.CanPlace(wall, site), "wrecks and trees allow a rebuild order");
            Build();
            world.Step(null);
            Check(!wreck.Dead && !tree.Dead && Foundation() == null && player.Reclaimed < 300,
                "placing the wall waits for the engineer to clear its footprint");
            for (int i = 0; i < 5; i++)
                world.Step(null);
            Check(!wreck.Dead && !tree.Dead && Foundation() == null && player.Reclaimed > 0
                && player.Reclaimed < 300 && Mathf.Abs(player.Reclaimed + wreck.Salvage - 300) < .01f
                && Mathf.Abs(player.Energy + wreck.SalvageEnergy - 500) < .01f,
                "working on the footprint credits only the mass and energy actually reclaimed");

            float recovered = player.Reclaimed;
            int buildIndex = engineer.Orders.FindIndex(order => order.Kind == ActionKind.Build);
            Check(buildIndex >= 0, "the build stays queued during clearance");
            world.Issue(new Command { Kind = ActionKind.Delete, Ids = new[] { engineer.Id }, Value = buildIndex });
            for (int i = 0; i < 5; i++)
                world.Step(null);
            Check(player.Reclaimed == recovered && !wreck.Dead && Foundation() == null,
                "deleting the build cancels its remaining clearance");

            Build();
            for (int i = 0; i < 1000 && Foundation()?.Ready != true; i++)
                world.Step(null);
            Check(wreck.Dead && tree.Dead && Foundation()?.Ready == true
                && Mathf.Abs(player.Reclaimed - 303) < .02f && Mathf.Abs(player.Energy - (545 - wall.Energy)) < .02f,
                "the wall completes after both pieces of debris are reclaimed once");
        }

        static void Check(bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException("Foundation salvage failed to verify that " + description + ".");
        }
    }
}
