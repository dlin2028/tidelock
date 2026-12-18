using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    [Serializable]
    public sealed class CustomMap
    {
        public float Size;
        public bool Alpine;
        public int Resolution;
        public float[] Heights;
        public Vector2[] Starts, Rocks, Trees, Ruins;
        public Deposit[] Deposits;
    }

    public sealed partial class Field
    {
        public float Size { get; }
        public bool Alpine { get; }
        internal MapKind Kind => kind;
        public float PeakHeight => highest;
        public float HeightSampleSpacing => spacing;
        public List<Deposit> Deposits { get; } = new List<Deposit>();
        public Vector2[] Starts { get; }
        public List<Vector2> Rocks { get; } = new List<Vector2>();
        public List<Vector2> Trees { get; } = new List<Vector2>();
        public List<Vector2> Ruins { get; } = new List<Vector2>();

        readonly int samples;
        readonly float spacing;
        readonly float[] heights;
        readonly MapKind kind;
        readonly int seed;
        readonly bool symmetric;
        readonly bool groundAircraftConstruction, strategicEstuary;
        internal bool StrategicFords { get; }
        readonly bool[] occupiedStarts;
        readonly float highest;

        internal bool GridPlacement { get; }

        public Field(Setup config, bool groundAircraftConstruction = true, bool strategic = true,
            bool gridPlacement = true)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            this.groundAircraftConstruction = groundAircraftConstruction;
            GridPlacement = gridPlacement;
            CustomMap custom = ParseCustom(config);
            Size = custom != null && Finite(custom.Size) && custom.Size > 0
                ? Mathf.Clamp(custom.Size, 100, 8100) : Mathf.Clamp(config.Km, 1, 81) * 100;
            seed = config.Seed;
            bool authored = ValidHeights(custom);
            kind = config.Map == MapKind.Custom ? MapKind.Estuary : config.Map;
            if (kind == MapKind.Procedural)
                kind = ProceduralKinds[(int)(Hash(seed, 314, 87) % ProceduralKinds.Length)];
            if (kind == MapKind.RandomPlanet)
                kind = Planets[Hash(seed, 773, 89) % Planets.Length];
            StrategicFords = strategic && custom == null && Size >= 1000 &&
                !config.Guided && config.Mode is not (Rule.Scenario or Rule.Survival);
            strategicEstuary = StrategicFords && kind == MapKind.Estuary;
            Alpine = custom != null && custom.Alpine || kind == MapKind.Viridia;
            symmetric = !authored && (config.Ranked || kind == MapKind.Team || Planet);
            rotatePlanet = Planet && (Hash(seed, 316, 72) & 1) != 0;

            samples = authored ? custom.Resolution : Mathf.Clamp(Mathf.CeilToInt(Size / 1.9f) + 1, 129, 513);
            spacing = Size / (samples - 1);
            heights = new float[samples * samples];
            if (authored)
            {
                for (int i = 0; i < heights.Length; i++) heights[i] = Mathf.Clamp(custom.Heights[i], -400, 1000);
            }
            else
            {
                for (int z = 0; z < samples; z++)
                for (int x = 0; x < samples; x++)
                {
                    float u = (float)x / (samples - 1), v = (float)z / (samples - 1);
                    float h = Terrain(u, v);
                    if (symmetric) h = (h + Terrain(1 - u, 1 - v)) * .5f;
                    heights[z * samples + x] = h;
                }
            }

            occupiedStarts = new bool[16];
            int teams = 0;
            bool allies = false;
            foreach (Seat seat in config.Seats ?? Array.Empty<Seat>())
            {
                if (seat == null || (uint)seat.Spawn >= 16u) continue;
                occupiedStarts[seat.Spawn] = true;
                allies |= (teams & (1 << seat.Team)) != 0;
                teams |= 1 << seat.Team;
            }
            Clustered = Planet && allies && (config.Formation == StartFormation.Clustered ||
                config.Formation == StartFormation.Automatic &&
                (NavalChart || kind is MapKind.Ares or MapKind.Pelagos or MapKind.Viridia));
            if (Array.IndexOf(occupiedStarts, true) < 0) occupiedStarts[0] = occupiedStarts[1] = true;
            int[] spawnOrder = ArrangeSpawns(config.Seats);
            Starts = Planet ? PlanetStarts(spawnOrder) : MakeStarts(custom?.Starts, spawnOrder);
            if (!authored) GradeStartingAreas();
            float max = 0;
            foreach (float h in heights) max = Mathf.Max(max, h);
            highest = max;

            if (custom?.Deposits != null)
            {
                foreach (Deposit d in custom.Deposits)
                    if (d != null && OnMap(d.Pos) && (d.Kind == DepositKind.Mass || d.Kind == DepositKind.Hydro))
                        Deposits.Add(new Deposit { Pos = DepositCenter(d.Pos, d.Kind), Kind = d.Kind });
            }
            else GenerateDeposits(spawnOrder);

            MakeScenery(custom, spawnOrder);
        }

        Vector2 DepositCenter(Vector2 p, DepositKind kind) =>
            GridPlacement ? BuildingGrid.Center(p, BuildingGrid.DepositRadius(kind), Size) : p;

        public Vector2 Clamp(Vector2 p) => new Vector2(ClampAxis(p.x), ClampAxis(p.y));

        public float Height(Vector2 p)
        {
            // Keep the common interior sample free of edge handling. The negated
            // comparison also routes NaN coordinates through ClampAxis.
            if (!(p.x >= 0 && p.x <= Size && p.y >= 0 && p.y <= Size)) p = Clamp(p);
            float x = p.x / spacing, z = p.y / spacing;
            int ix = Mathf.Min((int)x, samples - 2), iz = Mathf.Min((int)z, samples - 2);
            int i = iz * samples + ix;
            float u = x - ix, v = z - iz;
            float lo = heights[i], hi = heights[i + samples];
            float lower = lo + (heights[i + 1] - lo) * u;
            float upper = hi + (heights[i + samples + 1] - hi) * u;
            return lower + (upper - lower) * v;
        }

        public bool Pass(Vector2 p, Layer layer, float radius = 1) => FootprintPass(p, layer, radius, 0);

        bool FootprintPass(Vector2 p, Layer layer, float radius, float clearance) =>
            FootprintIssue(p, layer, radius, clearance) == PlacementIssue.None;

        PlacementIssue FootprintIssue(Vector2 p, Layer layer, float radius, float clearance, bool square = false)
        {
            if (!Fits(p, radius)) return PlacementIssue.MapEdge;
            if (layer == Layer.Air) return PlacementIssue.None;
            float probe = ProbeRadius(layer, radius);
            SampleFootprint(p, probe, out float low, out float high, square);
            return SurfaceIssue(layer, probe, clearance, low, high);
        }

        static float ProbeRadius(Layer layer, float radius) =>
            layer is Layer.Naval or Layer.Sub ? radius : Mathf.Max(radius, .75f);

        static PlacementIssue SurfaceIssue(Layer layer, float probe, float clearance, float low, float high)
        {
            if (layer == Layer.Naval || layer == Layer.Sub)
            {
                float bedLimit = (layer == Layer.Naval ? -.92f : -2.5f) - probe * .10f;
                return high <= bedLimit - clearance ? PlacementIssue.None : PlacementIssue.NeedsDeepWater;
            }

            if (layer == Layer.Land && low < -.70f + clearance) return PlacementIssue.Water;
            if (layer == Layer.Amphibious && low < -42 + clearance) return PlacementIssue.TooDeep;
            if (layer == Layer.Hover) low = Mathf.Max(0, low);
            float grade = layer == Layer.Hover ? 1.14f : layer == Layer.Amphibious ? 1.05f : .89f;
            return Mathf.Max(low, high) - low <= 2 * probe * grade + .26f - clearance
                ? PlacementIssue.None : PlacementIssue.Slope;
        }

        public bool Site(Vector2 p, Spec d) => SiteIssue(p, d) == PlacementIssue.None;

        internal bool BuildsAircraftOnGround(Spec d) => groundAircraftConstruction && d.Layer == Layer.Air && d.Tier == 4;

        internal float AircraftBuildHeight(Vector2 p, Spec d)
        {
            SampleFootprint(p, d.Radius, out _, out float high);
            // Aircraft pivots sit above the ground, as they do when parked.
            return Mathf.Max(0, high) + .32f * d.Radius;
        }

        internal static bool NeedsDeepWater(Spec d) =>
            d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Building && d.Factory == Branch.Naval;

        internal static bool ShoreStructure(Spec d) =>
            d.Role == Role.Sonar || d.Role == Role.Torpedo || d.Layer == Layer.Amphibious;

        internal PlacementIssue SiteIssue(Vector2 p, Spec d)
        {
            if (d == null) return PlacementIssue.MissingPlan;
            bool square = GridPlacement && d.Building;
            if (!UsesFoundation(d)) return FootprintIssue(p, SiteLayer(d), d.Radius, 0, square);
            if (!Fits(p, d.Radius)) return PlacementIssue.MapEdge;
            SampleFootprint(p, d.Radius, out float lowest, out float highestPoint, square);
            return FoundationIssue(d, lowest, highestPoint);
        }

        bool UsesFoundation(Spec d) => (d.Building || BuildsAircraftOnGround(d)) && !NeedsDeepWater(d);

        static Layer SiteLayer(Spec d) => d.Building && d.Factory == Branch.Naval && d.Layer != Layer.Sub
            ? Layer.Naval : d.Layer;

        static PlacementIssue FoundationIssue(Spec d, float lowest, float highestPoint)
        {
            bool shoreStructure = ShoreStructure(d);
            if (shoreStructure && highestPoint < -.9f)
            {
                if (lowest <= -22) return PlacementIssue.TooDeep;
                return highestPoint - lowest <= 1.9f + d.Radius * .14f ? PlacementIssue.None : PlacementIssue.Slope;
            }
            if (lowest < (shoreStructure ? -1.25f : .10f))
                return shoreStructure ? PlacementIssue.Shoreline : PlacementIssue.Water;
            return highestPoint - lowest <= .88f + d.Radius * .11f ? PlacementIssue.None : PlacementIssue.Slope;
        }

        // The preview divides the footprint into nine cells, one per placement probe.
        // For slopes and shorelines, show which side disagrees with the center.
        // If the center fits either side alone, mark both incompatible extremes.
        internal int BlockedTerrainCells(Vector2 p, Spec d, PlacementIssue issue)
        {
            if (issue is not (PlacementIssue.MapEdge or PlacementIssue.Water or PlacementIssue.NeedsDeepWater
                or PlacementIssue.TooDeep or PlacementIssue.Shoreline or PlacementIssue.Slope)) return 0;
            bool foundation = UsesFoundation(d);
            Layer layer = SiteLayer(d);
            float probe = foundation ? d.Radius : ProbeRadius(layer, d.Radius);
            bool square = GridPlacement && d.Building;
            SampleFootprint(p, probe, out float low, out float high, square);
            PlacementIssue Check(float min, float max) => foundation
                ? FoundationIssue(d, min, max) : SurfaceIssue(layer, probe, 0, min, max);

            int mask = 0, acrossCenter = 0;
            float center = Height(p);
            var rim = square ? SquareRim : Rim;
            for (int i = 0; i <= rim.Length; i++)
            {
                Vector2 offset = i == rim.Length ? Vector2.zero : rim[i];
                int x = Mathf.RoundToInt(offset.x), y = Mathf.RoundToInt(offset.y);
                int cell = 1 << (4 + x + 3 * y);
                float h = Height(p + offset * probe);
                if (issue == PlacementIssue.MapEdge)
                {
                    if (!Fits(p + new Vector2(x, y) * d.Radius, 0)) mask |= cell;
                }
                else if (issue is PlacementIssue.Slope or PlacementIssue.Shoreline)
                {
                    if (Check(Mathf.Min(center, h), Mathf.Max(center, h)) == issue) acrossCenter |= cell;
                    if (Check(low, h) == issue || Check(h, high) == issue) mask |= cell;
                }
                else if (Check(h, h) == issue) mask |= cell;
            }
            return acrossCenter != 0 ? acrossCenter : mask;
        }

        public bool Sight(Vector2 a, Vector2 b, float lift = 2) => SightKernel(a, b, lift);

        static readonly Vector2[] Rim =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(.707107f, .707107f), new Vector2(-.707107f, .707107f),
            new Vector2(-.707107f, -.707107f), new Vector2(.707107f, -.707107f)
        };

        // A building occupies all four corners of its grid square.
        static readonly Vector2[] SquareRim =
        {
            Vector2.right, Vector2.left, Vector2.up, Vector2.down,
            new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1)
        };

        void SampleFootprint(Vector2 p, float r, out float low, out float high, bool square = false)
        {
            low = high = Height(p);
            var rim = square ? SquareRim : Rim;
            for (int i = 0; i < rim.Length; i++)
            {
                float h = Height(p + rim[i] * r);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }

        float ClampAxis(float x) => float.IsNaN(x) ? Size * .5f : Mathf.Clamp(x, 0, Size);

        bool OnMap(Vector2 p) => p.x >= 0 && p.y >= 0 && p.x <= Size && p.y <= Size;

        bool Fits(Vector2 p, float r)
        {
            const float tolerance = .0001f;
            return r >= 0 && p.x >= r - tolerance && p.y >= r - tolerance
                && p.x <= Size - r + tolerance && p.y <= Size - r + tolerance;
        }

        static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        static CustomMap ParseCustom(Setup config)
        {
            if (config.Map != MapKind.Custom || string.IsNullOrWhiteSpace(config.Custom)) return null;
            try { return JsonUtility.FromJson<CustomMap>(config.Custom); }
            catch (ArgumentException) { return null; }
        }

        static bool ValidHeights(CustomMap map)
        {
            if (map == null || map.Resolution < 2 || map.Resolution > 1025 || map.Heights == null
                || map.Heights.Length != map.Resolution * map.Resolution) return false;
            foreach (float height in map.Heights)
                if (!Finite(height)) return false;
            return true;
        }
    }
}
