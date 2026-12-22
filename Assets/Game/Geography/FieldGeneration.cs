using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        internal enum ExpansionKind { Safe, Exposed, Contested, Offshore, Seabed }
        internal readonly List<(ExpansionKind Kind, Vector2 Center)> Expansions = new();
        internal readonly List<Vector2> Harbors = new();
        internal int GenerationAttempt { get; private set; }
        internal bool OceanMap { get; private set; }

        sealed partial class Generator
        {
            readonly Field map;
            readonly bool geological;
            readonly bool nearbyResources;
            Vector2 objective;
            readonly GenerationSettings settings;
            readonly StartFormation formation;
            readonly List<int> slots = new();
            readonly List<Vector2> homes = new();
            readonly List<Vector2> bases = new();
            readonly List<Vector2> nearby = new();
            readonly List<Vector2> fronts = new();
            Vector2? offshore;
            readonly int n, water;
            readonly float size, step;
            readonly Vector2 center;
            readonly float[] land, sea, shape, relief;
            readonly int[] levels = new int[4096];
            readonly List<Vector2> path = new();
            int attempt;
            float pad, lane, expansionRange;
            bool turn;
            bool Paired => Symmetry != MapSymmetry.Asymmetric;
            public TerrainStyle Style { get; }
            public Biome Climate { get; }
            public MapSymmetry Symmetry { get; }
            public bool Clustered => formation == StartFormation.Clustered;
            public bool Seabed => water > 0 && (settings.Seabed == SeabedResources.Enabled ||
                settings.Seabed == SeabedResources.Automatic && map.OceanMap);

            public Generator(Field map, Setup config, GenerationSettings settings, bool allies, int replayVersion)
            {
                this.map = map;
                geological = replayVersion >= ChartPreset.WatershedVersion;
                nearbyResources = replayVersion >= Tape.OpeningResourcesVersion;
                this.settings = settings;
                size = map.Size;
                center = Vector2.one * (.5f * size);
                n = map.samples;
                step = map.spacing;
                land = new float[n * n];
                sea = new float[n * n];
                shape = new float[n * n];
                relief = new float[n * n];

                Style = settings.Terrain != TerrainStyle.Random ? settings.Terrain :
                    (TerrainStyle)(1 + Pick(0, 31, 6));
                Climate = settings.Biome != Biome.Random ? settings.Biome : (Biome)(1 + Pick(0, 32, 6));
                water = settings.WaterPercent >= 0 ? settings.WaterPercent : Style switch
                {
                    TerrainStyle.Islands => 65 + Pick(0, 33, 18),
                    TerrainStyle.Continents => 30 + Pick(0, 33, 21),
                    TerrainStyle.Rivers => 12 + Pick(0, 33, 13),
                    TerrainStyle.Mountains => Pick(0, 33, 14),
                    TerrainStyle.Plateaus => 5 + Pick(0, 33, 16),
                    _ => 16 + Pick(0, 33, 29)
                };
                map.OceanMap = water >= 55 || Style == TerrainStyle.Islands && water >= 25;
                formation = config.Formation == StartFormation.Random
                    ? (allies && Pick(0, 34, 2) == 0 ? StartFormation.Clustered : StartFormation.Spread)
                    : config.Formation == StartFormation.Automatic
                        ? (allies ? StartFormation.Clustered : StartFormation.Spread) : config.Formation;
                OrderSlots(config.Seats);
                Symmetry = config.Ranked ? MapSymmetry.Rotational :
                    settings.Symmetry != MapSymmetry.Automatic ? settings.Symmetry :
                    slots.Count % 2 != 0 || formation == StartFormation.Custom ? MapSymmetry.Asymmetric :
                    Pick(0, 35, 3) == 0 ? MapSymmetry.Mirrored : MapSymmetry.Rotational;
            }

            float Draw(int index, int stream) => map.Scatter(index, 2000 + stream + attempt * 1000);
            int Pick(int index, int stream, int count) => (int)(Draw(index, stream) * count);
            float Noise(float x, float z, int salt) => map.Noise(x, z, salt + 5000 + attempt * 1000) - .5f;
            Vector2 Twin(Vector2 p) => Symmetry == MapSymmetry.Mirrored
                ? new Vector2(size - p.x, p.y) : 2 * center - p;
            int TwinIndex(int x, int y) => (Symmetry == MapSymmetry.Mirrored ? y : n - 1 - y) * n + n - 1 - x;
            Vector2 Grid(Vector2 p) => BuildingGrid.Center(p, BuildingGrid.Cell, size);

            void OrderSlots(Seat[] seats)
            {
                var teams = new SortedDictionary<int, List<int>>();
                for (int i = 0; i < map.occupiedStarts.Length; i++)
                {
                    if (!map.occupiedStarts[i]) continue;
                    int team = Array.Find(seats ?? Array.Empty<Seat>(), s => s != null && s.Spawn == i)?.Team ?? i;
                    if (!teams.TryGetValue(team, out var group)) teams.Add(team, group = new List<int>());
                    group.Add(i);
                    slots.Add(i);
                }
                if (!Clustered || teams.Count < 2) return;
                var groups = new List<List<int>>(teams.Values);
                groups.Sort((a, b) => a.Count == b.Count ? a[0].CompareTo(b[0]) : b.Count.CompareTo(a.Count));
                var sides = new[] { new List<int>(), new List<int>() };
                foreach (var group in groups) sides[sides[0].Count <= sides[1].Count ? 0 : 1].AddRange(group);
                slots.Clear();
                for (int i = 0; i < Mathf.Max(sides[0].Count, sides[1].Count); i++)
                    foreach (var side in sides)
                        if (i < side.Count) slots.Add(side[i]);
            }

            public void Build()
            {
                for (attempt = 0; attempt < 4; attempt++)
                {
                    map.GenerationAttempt = attempt;
                    map.navigation.Clear();
                    map.Deposits.Clear();
                    map.Expansions.Clear();
                    map.Harbors.Clear();
                    map.Trees.Clear();
                    map.Rocks.Clear();
                    map.Ruins.Clear();
                    homes.Clear();
                    bases.Clear();
                    nearby.Clear();
                    fronts.Clear();
                    offshore = null;
                    Array.Clear(land, 0, land.Length);
                    Array.Clear(sea, 0, sea.Length);
                    Array.Clear(shape, 0, shape.Length);
                    Array.Clear(relief, 0, relief.Length);
                    objective = center;
                    if (geological) FormLandscape();
                    PlanStarts();
                    if (geological && attempt < 3)
                        FitBattlefield();
                    else
                    {
                        // Preserve the exact v60 layout. On the final retry, reserve the
                        // compact fixed lanes on top of the new landscape instead.
                        PlanConnections();
                        if (geological) GradeFallback();
                        else MakeHeightfield();
                    }
                    if (!PlaceOpenings() || !CheckRoutes()) continue;
                    PlaceEconomy();
                    PlaceReclaim();
                    if (CheckStarts()) return;
                }
                throw new ArgumentException("No playable layout for these settings. Try more space or another seed.");
            }

            Vector2 Slot(int pair, int count, bool opposite)
            {
                bool fixedSlots = formation == StartFormation.Custom || attempt == 3;
                int cols = count <= 4 ? 1 : 2;
                int rows = (count + cols - 1) / cols;
                int row = pair % rows, col = pair / rows;
                int index = 2 * pair + (opposite ? 1 : 0);
                float x, z;
                if (fixedSlots)
                {
                    // Leave a central shipping lane on compact charts with every marker occupied.
                    x = size <= 200 ? (pair < 4 ? .10f : .28f) : (pair < 4 ? .11f : .33f);
                    z = .125f + (pair % 4) * .25f;
                }
                else
                {
                    float span = Clustered && rows < 4 ? .30f * (rows - 1) : .70f;
                    x = cols == 1 ? .115f + .205f * Draw(index, 41) :
                        .13f + col * .225f + .06f * (Draw(index, 41) - .5f);
                    z = rows == 1 ? .125f + .75f * Draw(index, 42) :
                        .5f + (row / (rows - 1f) - .5f) * span + .084f * (Draw(index, 42) - .5f);
                }
                Vector2 p = Grid(new Vector2(x, z) * size);
                if (turn) p = new Vector2(size - p.y, p.x);
                return opposite ? Twin(p) : p;
            }

            void PlanStarts()
            {
                turn = Symmetry != MapSymmetry.Mirrored && formation != StartFormation.Custom &&
                    attempt < 3 && Draw(0, 40) < .5f;
                int count = (slots.Count + 1) / 2;
                for (int i = 0; i < 16; i++)
                    map.Starts[i] = Slot(i / 2, 8, (i & 1) != 0);
                for (int i = 0; i < slots.Count; i++)
                {
                    int slot = slots[i];
                    if (formation != StartFormation.Custom)
                        map.Starts[slot] = Paired && (i & 1) != 0 ? Twin(map.Starts[slots[i - 1]]) :
                            Slot(i / 2, count, (i & 1) != 0);
                    if (geological && formation != StartFormation.Custom && attempt < 3 && (!Paired || i % 2 == 0))
                        map.Starts[slot] = FindStart(map.Starts[slot]);
                    Vector2 p = map.Starts[slot];
                    if (bases.Contains(p)) continue;
                    homes.Add(p);
                    bases.Add(p);
                    if (Paired) bases.Add(Twin(p));
                }

                float clearance = size;
                foreach (var p in bases)
                {
                    clearance = Mathf.Min(clearance, Mathf.Min(p.x, size - p.x), Mathf.Min(p.y, size - p.y));
                    foreach (var q in bases)
                        if (p != q) clearance = Mathf.Min(clearance, Vector2.Distance(p, q) * .5f);
                }
                pad = Mathf.Min(33, clearance * .83f);
                lane = Mathf.Max(6, step * 4, size * (settings.Chokes == Chokepoints.Open ? .038f :
                    settings.Chokes == Chokepoints.Restricted ? .008f : .019f));
                expansionRange = Mathf.Min(clearance * .92f, size * (map.OceanMap ? .084f : .12f));
                if (size >= 500 && bases.Count <= 4 && clearance >= 49)
                    expansionRange = Mathf.Max(expansionRange, 46);
                if (expansionRange < Mathf.Max(45, pad + 13) || water > 88) expansionRange = 0;
            }
        }
    }
}
