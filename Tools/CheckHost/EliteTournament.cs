using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Tide
{
    // Only compiled into the disposable tournament project.
    public partial class World
    {
        internal void UseBaseline(int seat)
        {
            strategyBrains[seat].Elite = null;
        }
    }

    public static class EliteTournament
    {
        static readonly (MapKind map, int seed, int faction)[] Cases =
        {
            (MapKind.Highlands, 144, 0), (MapKind.Islands, 265, 1),
            (MapKind.Estuary, 144, 2), (MapKind.Desert, 506, 3),
            (MapKind.Strait, 312, 0), (MapKind.Frontier, 105, 1),
            (MapKind.Archipelago, 412, 2), (MapKind.Procedural, 147, 3)
        };

        static int Setting(string key, int fallback) =>
            int.TryParse(Environment.GetEnvironmentVariable(key), out int value) ? value : fallback;

        public static void Run()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            int limit = Setting("ELITE_SECONDS", 900) * 10;
            int first = Setting("ELITE_FIRST", 0), count = Setting("ELITE_PAIRS", Cases.Length - first);
            if (first < 0 || count < 1 || first + count > Cases.Length || limit <= 0)
                throw new ArgumentException("Invalid case range or duration");
            using var output = new StreamWriter(Environment.GetEnvironmentVariable("ELITE_RESULTS")) { AutoFlush = true };
            output.WriteLine("map,seed,faction,eliteSeat,limitTicks,ticks,winner,checksum,side,scoutTick,combatTick,advanceTick,overflow,reclaimed,damage,lost,army,massRate,commanderHP");
            bool trace = Setting("ELITE_TRACE", 0) != 0;
            int wins = 0, losses = 0, draws = 0;
            for (int index = first; index < first + count; index++)
            for (int elite = 0; elite < 2; elite++)
            {
                var (map, seed, faction) = Cases[index];
                var setup = new Setup { Map = map, Seed = seed, Difficulty = 3, Km = 10, Fog = true, Income = 1 };
                setup.Seats[0].AI = true;
                setup.Seats[0].Faction = setup.Seats[1].Faction = faction;
                using var world = new World(setup);
                world.UseBaseline(1 - elite);
                var sides = new[] { new Stats(), new Stats() };
                while (world.Winner == -1 && world.Tick < limit)
                {
                    world.Step(null);
                    for (int i = 0; i < 2; i++)
                        sides[i].Overflow += world.Players[i].OverflowMass;
                    if (world.Tick % 10 == 0 || world.Winner != -1)
                    {
                        foreach (var side in sides) side.Army = 0;
                        foreach (var u in world.Units)
                            if (u.Owner >= 0 && u.Ready && !u.Def.Building && !u.Def.Builder)
                                sides[u.Owner].Observe(u, world.Tick);
                    }
                    if (trace && world.Tick % 600 == 0)
                    {
                        var p = world.Players[elite];
                        string units = string.Join(" ", world.Units.Where(u => u.Owner == elite)
                            .GroupBy(u => u.Def.Id).Select(g => g.Key + "*" + g.Count()));
                        var workers = world.Units.Where(u => u.Owner == elite && u.Def.Builder);
                        string jobs = string.Join(" ", workers.Select(u => u.First?.Kind.ToString() + u.First?.Text));
                        Debug.Log($"TIDE trace t={world.Tick} m={p.Mass:F0}+{p.MassRate:F0}-{p.MassDemand:F0} e={p.Energy:F0}+{p.EnergyRate:F0}-{p.EnergyDemand:F0} {units} jobs={jobs}");
                    }
                    if (world.Tick == 1800 || world.Tick == 4200 || world.Tick == limit || world.Winner != -1)
                    {
                        int hash = world.Checksum();
                        for (int i = 0; i < 2; i++)
                        {
                            var p = world.Players[i];
                            var s = sides[i];
                            float hp = world.Get(p.Commander)?.HP ?? 0;
                            output.WriteLine($"{map},{seed},{faction},{elite},{limit},{world.Tick},{world.Winner},{hash},{i},{s.Scout},{s.Combat},{s.Advance},{s.Overflow:F0},{p.Reclaimed:F0},{p.Damage:F0},{p.Lost},{s.Army:F0},{p.MassRate:F1},{hp:F0}");
                        }
                    }
                }
                if (world.Winner == elite) wins++;
                else if (world.Winner == 1 - elite) losses++;
                else draws++;
                Debug.Log($"TIDE {map} seed={seed} faction={faction} elite={elite} winner={world.Winner} tick={world.Tick}");
            }
            Debug.Log($"TIDE OK Elite wins={wins} losses={losses} unresolved={draws}");
        }

        sealed class Stats
        {
            public int Scout = -1, Combat = -1, Advance = -1;
            public float Overflow, Army;

            public void Observe(Unit u, int tick)
            {
                if (u.Role == Role.Scout && Scout < 0) Scout = tick;
                if (u.Def.Guns.Length > 0) Army += u.Def.Mass;
                if (u.Layer is Layer.Air or Layer.Naval or Layer.Sub) return;
                if (Combat < 0 && Array.Exists(u.Def.Guns, gun => (gun.Hits & Targets.Ground) != 0)) Combat = tick;
                if (Advance < 0 && u.First?.Kind == ActionKind.Advance) Advance = tick;
            }
        }
    }
}
