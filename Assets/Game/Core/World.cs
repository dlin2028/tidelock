using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World : IDisposable
    {
        public const float Dt = .1f;
        public int Tick, Winner = -1;
        public bool Coaching { get; private set; }
        const int SandboxSidesVersion = 27;
        readonly bool sandboxSides;
        internal bool Doctrines { get; }
        internal bool FieldSupport { get; }
        readonly bool mobileRepairs;
        internal bool SiegeRules { get; }
        internal bool TieredRanges { get; }
        internal bool UnitClasses { get; }
        internal bool UseCenterAim { get; }
        readonly bool directTier2HQsAndExtractors;
        readonly bool bomberRuns;
        readonly bool allTier2Structures;
        readonly bool splitGunTargets;
        readonly bool turnForGuns;
        readonly bool wrecksTakeSplashOnly;
        readonly bool seekFiringPositions;
        readonly bool landIdleAircraft;
        readonly bool recenterIdleMounts;
        readonly bool bankedFlight;
        readonly bool scaledProjectiles;
        readonly bool freeProjectiles;
        readonly bool adaptiveStrategy;
        readonly bool tutorialOpponent;
        internal bool FactoryLaunches { get; }
        public float Size => Map.Size;
        public readonly Setup Config;
        public readonly Player[] Players;
        public readonly Field Map;
        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Flash> Flashes = new List<Flash>();
        public readonly List<Notice> Notices = new List<Notice>();
        public readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>();
        public readonly List<string> Factions = new List<string>();
        readonly Dictionary<int, Unit> byId = new Dictionary<int, Unit>();
        const float Cell = 32;
        int nextId = 1;
        uint randomState;
        readonly List<Unit>[] cells;
        readonly List<int> occupied = new List<int>();
        readonly int across;

        public World(Setup config, int replayVersion = Tape.CurrentVersion)
        {
            UseCenterAim = replayVersion < 3;
            directTier2HQsAndExtractors = replayVersion >= 5;
            bomberRuns = replayVersion >= 7;
            allTier2Structures = replayVersion >= 8;
            splitGunTargets = replayVersion >= 9;
            turnForGuns = replayVersion >= 10;
            wrecksTakeSplashOnly = replayVersion >= 11;
            seekFiringPositions = replayVersion >= 14;
            landIdleAircraft = replayVersion >= 16;
            recenterIdleMounts = replayVersion >= 17;
            bankedFlight = replayVersion >= 18;
            scaledProjectiles = replayVersion >= 19;
            freeProjectiles = replayVersion >= 20;
            FactoryLaunches = replayVersion >= 21;
            reserveLanes = replayVersion >= 45;
            adaptiveStrategy = replayVersion >= 23;
            tutorialOpponent = replayVersion >= 46 && config.Guided;
            Doctrines = replayVersion >= 24;
            UnitClasses = replayVersion >= 25;
            FieldSupport = replayVersion >= 26;
            mobileRepairs = replayVersion >= 44;
            SiegeRules = replayVersion >= 28;
            TieredRanges = replayVersion >= 32;
            // Even one extended sight disc can require thousands of terrain rays.
            // Preserve the original switch to tiled sight for recorded matches.
            intelTileThreshold = replayVersion >= 31 ? 1 : 100;
            sandboxSides = replayVersion >= SandboxSidesVersion;
            Config = config;
            Coaching = config.Guided;
            ValidateSetup(config);
            randomState = ((uint)config.Seed ^ 0x9e3779b9u) | 1;
            Catalog.Fill(Specs, Factions, replayVersion);
            Catalog.ConfigureGunMotion(combatCommanderTorpedo, Role.Commander, replayVersion);
            Catalog.ConfigureGunMotion(combatCommanderMissile, Role.Commander, replayVersion);
            if (FieldSupport) Catalog.PulsePair(combatCommanderDisruptor);
            Catalog.ConfigureGunMotion(combatCommanderDisruptor, Role.Commander, replayVersion);
            Catalog.ConfigureGunMotion(combatOvercharge, Role.Commander, replayVersion);
            if (TieredRanges)
            {
                combatCommanderTorpedo.SetRange(60 * Catalog.MapScale);
                combatCommanderMissile.SetRange(256 * Catalog.MapScale, 20 * Catalog.MapScale);
                combatCommanderDisruptor.SetRange(35 * Catalog.MapScale);
                combatOvercharge.SetRange(22 * Catalog.MapScale);
                combatOvercharge.UpgradedRange = 30 * Catalog.MapScale;
                combatCommanderTorpedo.UpgradedRange = combatCommanderTorpedo.Range;
                combatCommanderMissile.UpgradedRange = combatCommanderMissile.Range;
                combatCommanderDisruptor.UpgradedRange = combatCommanderDisruptor.Range;
            }
            else if (replayVersion == 31)
            {
                combatCommanderTorpedo.ExtendRange();
                combatCommanderMissile.ExtendRange();
                combatCommanderDisruptor.ExtendRange();
                combatOvercharge.ExtendRange();
            }
            Mods.Apply(this);
            if (mobileRepairs)
                foreach (var d in Specs.Values)
                    if (!d.Building && !d.Debris) largestRepairRadius = Mathf.Max(largestRepairRadius, MotionRadius(d));
            if (replayVersion >= 12) ConfigureTrajectories(replayVersion);
            bool gridPlacement = replayVersion >= BuildingGrid.Version;
            if (gridPlacement && !string.IsNullOrEmpty(config.Mods)) BuildingGrid.SizeBuildings(Specs.Values);
            Map = new Field(config, groundAircraftConstruction: replayVersion >= 6, strategic: SiegeRules,
                gridPlacement: gridPlacement);
            across = Mathf.CeilToInt(Size / Cell) + 1;
            cells = new List<Unit>[across * across];
            Players = new Player[PlayerCount(config, replayVersion)];
            for (int i = 0; i < Players.Length; i++)
            {
                // A solo sandbox needs a hostile owner, but no extra base, AI or lobby slot.
                Seat s = i < config.Seats.Length ? config.Seats[i] : new Seat
                {
                    Name = "Sandbox enemy", Team = config.Seats[0].Team == 0 ? 1 : 0,
                    Faction = config.Seats[0].Faction
                };
                if (s.Faction < 0 || s.Faction >= Factions.Count) throw new ArgumentException("Unknown faction.");
                if (Catalog.FactionBanned(config, Factions, s.Faction)) throw new ArgumentException("Faction restricted by match settings.");
                Players[i] = new Player { Id = i, Seat = s, Mass = config.StartMass, Energy = config.StartEnergy };
            }
            AddScenery(Map.Trees, Role.Tree, 3, 45);
            AddScenery(Map.Rocks, Role.Rock, 24, 0);
            AddScenery(Map.Ruins, Role.Wreck, 180, 60);
            Deploy();
            Rebuild();
            UpdateIntel();
        }

        internal static int PlayerCount(Setup config, int replayVersion)
        {
            var seats = config.Seats;
            bool solo = replayVersion >= SandboxSidesVersion && config.Mode == Rule.Sandbox && seats.Length < 16 &&
                Array.TrueForAll(seats, seat => seat.Team == seats[0].Team);
            return solo ? seats.Length + 1 : seats.Length;
        }

        public static void ValidateSetup(Setup config)
        {
            if (config == null || config.Seats == null || config.Seats.Length < 1 || config.Seats.Length > 16 ||
                config.Km < 1 || config.Km > 81 || config.Cap < 1 || config.Cap > 50000 ||
                config.MaxTier < 1 || config.MaxTier > 4 || !(config.Income >= 0 && config.Income <= 100) ||
                !(config.StartMass >= 0 && config.StartMass <= 1e9f && config.StartEnergy >= 0 && config.StartEnergy <= 1e9f))
                throw new ArgumentException("Invalid match settings.");
            if (!Enum.IsDefined(typeof(Rule), config.Mode))
                throw new ArgumentException("Unsupported match mode.");
            foreach (var s in config.Seats)
                if (s == null || s.Team < 0 || s.Team > 15 || s.Spawn < 0 || s.Spawn >= 16)
                    throw new ArgumentException("Invalid player seat.");
            config.Banned ??= Array.Empty<string>();
            config.BannedFactions ??= Array.Empty<string>();
        }

        void AddScenery(List<Vector2> sites, Role role, float mass, float energy)
        {
            Spec spec = Find(-1, role);
            if (spec == null) throw new InvalidOperationException("Missing " + role);
            foreach (Vector2 p in sites)
            {
                Unit u = Add(spec, -1, p);
                u.Salvage = mass;
                u.SalvageEnergy = energy;
            }
        }

        public float Rand()
        {
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            return (randomState >> 8) / 16777216f;
        }

        public Unit Get(int id) => byId.TryGetValue(id, out var u) && !u.Dead ? u : null;
        public bool Allies(int a, int b) => a >= 0 && b >= 0 && a < Players.Length && b < Players.Length && Players[a].Seat.Team == Players[b].Seat.Team;
        public bool Allowed(Spec d) => d != null && d.Tier <= Config.MaxTier && Array.IndexOf(Config.Banned, d.Id) < 0 &&
            (d.Faction < 0 || d.Faction < Factions.Count && !Catalog.FactionBanned(Config, Factions, d.Faction));

        public Spec Find(int faction, Role role, int tier = 1, Branch branch = Branch.None)
        {
            foreach (var d in Specs.Values)
                if (d.Faction == faction && d.Role == role && (d.Tier == tier || d.Debris) &&
                    !(Doctrines && branch == Branch.None && role == Role.Radar && d.Id == "2.arty1") &&
                    (branch == Branch.None || d.Factory == branch || d.MadeAt == branch)) return d;
            return null;
        }

        int Bin(float x) => Mathf.Clamp((int)(x / Cell), 0, across - 1);
        void Insert(Unit u)
        {
            int index = Bin(u.Pos.y) * across + Bin(u.Pos.x);
            var cell = cells[index] ??= new List<Unit>(8);
            if (cell.Count == 0) occupied.Add(index);
            cell.Add(u);
        }

        void Rebuild()
        {
            for (int i = 0; i < occupied.Count; i++) cells[occupied[i]].Clear();
            occupied.Clear();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Dead && u.Carrier == 0) Insert(u);
            }
        }

        public IEnumerable<Unit> Near(Vector2 p, float radius)
        {
            foreach (var u in Nearby(p, radius)) yield return u;
        }

        // The combat and movement loops make thousands of queries per tick. Use a
        // value iterator there, keeping Near's public enumerable API for callers.
        NearbyUnits Nearby(Vector2 p, float radius) => new NearbyUnits(this, p, radius);

        struct NearbyUnits
        {
            readonly World world;
            readonly Vector2 center;
            readonly float radiusSquared;
            readonly int x0, x1, y1;
            int x, y, index, count;
            List<Unit> cell;
            public Unit Current { get; private set; }

            public NearbyUnits(World world, Vector2 p, float radius) : this()
            {
                this.world = world;
                center = p;
                radiusSquared = radius * radius;
                x = x0 = world.Bin(p.x - radius);
                x1 = world.Bin(p.x + radius);
                y = world.Bin(p.y - radius);
                y1 = world.Bin(p.y + radius);
            }

            public NearbyUnits GetEnumerator() => this;

            public bool MoveNext()
            {
                while (true)
                {
                    while (index < count)
                    {
                        Unit u = cell[index++];
                        float dx = u.Pos.x - center.x, dy = u.Pos.y - center.y;
                        if (dx * dx + dy * dy <= radiusSquared && !u.Dead && u.Carrier == 0 &&
                            !(u.Ruin?.ImpactTick > world.Tick))
                        {
                            Current = u;
                            return true;
                        }
                    }
                    if (x > x1) { x = x0; y++; }
                    if (y > y1 || x0 > x1) return false;
                    cell = world.cells[y * world.across + x++];
                    // Damage may insert wrecks. Snapshot each bin's count when entered.
                    index = 0;
                    count = cell?.Count ?? 0;
                }
            }
        }

        public Unit Add(Spec d, int owner, Vector2 pos, float progress = 1)
        {
            CancelPreparation();
            if (d == null) throw new ArgumentNullException(nameof(d));
            pos = Map.Clamp(pos);
            if (d.Building && Map.GridPlacement) pos = Snap(d, pos);
            Unit u = new Unit
            {
                Id = nextId++, Owner = owner, OriginalOwner = owner, Birth = Tick,
                Pos = pos, Prev = pos, Goal = pos, Progress = progress, Active = true,
                MaxHP = 1, HP = Mathf.Clamp(progress, .01f, 1), Cloaked = d.Cloak, Diving = d.Layer == Layer.Sub
            };
            if (d.Role == Role.Factory) u.PrevFacing = u.Facing = FactoryFacing(d, pos);
            Refit(u, d);
            float h = Map.Height(pos);
            u.Y = progress < 1 && Map.BuildsAircraftOnGround(d) ? Map.AircraftBuildHeight(pos, d) :
                d.Layer == Layer.Air ? Mathf.Max(h, 0) + d.Altitude :
                d.Layer == Layer.Sub ? Mathf.Max(h + .25f, -2f) :
                d.Layer == Layer.Naval || d.Layer == Layer.Hover ? Mathf.Max(h, 0) : h;
            u.PrevHeight = u.Y;
            Units.Add(u);
            byId.Add(u.Id, u);
            Insert(u);
            if (owner >= 0)
            {
                Players[owner].Count++;
                if (u.Role == Role.Commander) Players[owner].Commander = u.Id;
            }
            return u;
        }

        public void Refit(Unit u, Spec d)
        {
            CancelPreparation();
            float fraction = u.HP / u.MaxHP;
            u.Def = d;
            u.MaxHP = d.HP * (1 + u.Level * .1f);
            u.HP = Mathf.Max(.01f, fraction * u.MaxHP);
            if (u.Enhancements.Count > 0) Mods.RecalculateHull(this, u);
            u.Shield = d.Shield;
            u.Fuel = d.Fuel;
            u.Mounts = new Mount[d.Guns.Length];
            for (int i = 0; i < u.Mounts.Length; i++) u.Mounts[i] = NewMount(u, i);
        }

        public void Remove(Unit u)
        {
            CancelPreparation();
            if (u == null || u.Dead) return;
            u.Dead = true;
            byId.Remove(u.Id);
            if (u.Owner >= 0) Players[u.Owner].Count--;
            Get(u.Carrier)?.Cargo.Remove(u.Id);
        }

        public void Transfer(Unit u, int owner)
        {
            CancelPreparation();
            if (u == null || u.Dead || u.Owner == owner || owner < 0 || owner >= Players.Length) return;
            if (u.Owner >= 0) Players[u.Owner].Count--;
            u.Owner = owner;
            Players[owner].Count++;
            u.Orders.Clear();
            u.Route.Clear();
            u.Rally.Clear();
            u.Target = 0;
            u.Capture = 0;
            foreach (var m in u.Mounts) m.Target = 0;
        }

        internal int LastLargeFlash { get; private set; } = -1;

        public void Fx(string kind, Vector3 pos, float radius, int owner = -1, Vector3 end = default, int source = 0, int slot = 0, Shot flight = null, Gun gun = null,
            Spec emitter = null, Ruin ruin = null, Unit[] arcTargets = null, Vector3? terrainImpact = null, int barrel = 0)
        {
            if (kind == "nuke" || kind == "blast" && radius >= 8) LastLargeFlash = Flashes.Count;
            Flashes.Add(new Flash
            {
                Ruin = ruin, Emitter = flight?.Emitter ?? emitter, Flight = flight, Gun = gun, Tick = Tick,
                Kind = kind, Pos = pos, End = end, Radius = radius, Owner = owner, Source = source, Slot = slot,
                ArcTargets = arcTargets, TerrainImpact = terrainImpact, Barrel = barrel
            });
        }

        public void Notify(int player, string text, Vector2 pos, bool ping = false, bool annotation = false)
        {
            if (Notices.Count >= 80) Notices.RemoveAt(0);
            Notices.Add(new Notice { Owner = player, Text = text, Pos = pos, Ping = ping, Annotation = annotation, Tick = Tick });
        }

        public void Step(Command[] commands)
        {
            FinishPreparation();
            if (Winner != -1) return;
            // Keep the older, still-visible explosions in tick order without extending every tracer.
            int old = 0, kept = 0;
            while (old < Flashes.Count && Flashes[old].Tick + 20 < Tick)
            {
                Flash flash = Flashes[old++];
                if ((Tick - flash.Tick - 1) * Dt <= Spectacle.LargeBlastDuration(flash))
                    Flashes[kept++] = flash;
            }
            if (old > kept)
            {
                Flashes.RemoveRange(kept, old - kept);
                if (LastLargeFlash >= old) LastLargeFlash -= old - kept;
                else LastLargeFlash = kept - 1;
            }
            foreach (Unit u in Units)
            {
                u.Prev = u.Pos;
                if (u.Def.Debris) continue;
                u.PrevHealthFraction = u.HP / Mathf.Max(1, u.MaxHP);
                u.PrevHeight = u.Y;
                u.PrevFacing = u.Facing;
                u.PrevVelocity = u.Velocity;
                foreach (Mount m in u.Mounts)
                {
                    m.PrevYaw = m.Yaw;
                    m.PrevPitch = m.Pitch;
                    if (m.Sweep != null)
                    {
                        m.Sweep.Previous = m.BeamEnd;
                        // A live beam must trace a new contact each step, including during traverse.
                        m.BeamEnd = null;
                    }
                }
            }
            if (!Coaching) Think();
            if (commands != null)
                for (int i = 0; i < commands.Length; i++) Issue(commands[i]);
            if (!AcceptMovement())
            {
                UpdateIntel();
                Movement();
            }
            Rebuild();
            Industry();
            if (FieldSupport) ServiceStep();
            else if (Doctrines)
            {
                GeuStep();
                IskurStep();
                XebyllStep();
            }
            Combat();
            Victory();
            Units.RemoveAll(u => u.Dead);
            Tick++;
        }

        public void Dispose()
        {
            FinishPreparation();
            preview?.Dispose();
            if (intelSightTerrain.Heights.IsCreated) intelSightTerrain.Heights.Dispose();
            intelSightTerrain = default;
        }

        public int Checksum() => ReplayChecksum();

        internal int LegacyReplayChecksum()
        {
            unchecked
            {
                int h = Tick ^ (int)randomState;
                foreach (Player p in Players)
                    h = ((h * 31 + (int)(p.Mass * 100)) * 31 + (int)(p.Energy * 100)) * 31 + p.Count;
                foreach (Unit u in Units)
                {
                    h = (h * 31 + u.Id) * 31 + u.Owner;
                    h = (h * 31 + (int)(u.Pos.x * 100)) * 31 + (int)(u.Pos.y * 100);
                    h = ((h * 31 + (int)(u.HP * 10)) * 31 + (int)(u.Progress * 1000)) * 31 + u.Orders.Count;
                    h = (h * 31 + u.Queue.Count) * 31 + u.Ammo;
                    foreach (char c in u.Def.Id) h = h * 31 + c;
                }
                return h * 31 + Shots.Count;
            }
        }
    }
}
