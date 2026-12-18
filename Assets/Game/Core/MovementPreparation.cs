using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Work on a private copy between simulation ticks. The visible units, intel
        // and interpolation endpoints stay unchanged until Step receives its orders.
        enum Preparation { None, Positions, Vision, Orders, Steering, Ready }
        Preparation prepared;
        World preview;
        Task preparing;

        readonly HashSet<int> exploredThisTick;

        // The normal input path calls Issue from Step, after the worker has joined.
        // Direct edits between frames must also stop reading the old positions.
        void CancelPreparation()
        {
            if (prepared == Preparation.None) return;
            FinishPreparation();
            prepared = Preparation.None;
        }

        void FinishPreparation()
        {
            preparing?.GetAwaiter().GetResult();
            preparing = null;
        }

        // Only immutable definitions and terrain, and read-only player data, are
        // shared. Step joins the worker before AI, commands or combat can mutate
        // anything. Navigation scratch is used only by movement and then by AI.
        World(World source)
        {
            Config = source.Config;
            Map = source.Map;
            reserveLanes = source.reserveLanes;
            Specs = source.Specs;
            Players = source.Players;
            across = source.across;
            cells = new List<Unit>[source.cells.Length];
            Doctrines = source.Doctrines;
            FieldSupport = source.FieldSupport;
            mobileRepairs = source.mobileRepairs;
            SiegeRules = source.SiegeRules;
            TieredRanges = source.TieredRanges;
            intelTileThreshold = source.intelTileThreshold;
            // Preserve the legacy preview path for old recordings.
            UnitClasses = FieldSupport && source.UnitClasses;
            UseCenterAim = source.UseCenterAim;
            bomberRuns = source.bomberRuns;
            turnForGuns = source.turnForGuns;
            landIdleAircraft = source.landIdleAircraft;
            bankedFlight = source.bankedFlight;
            scaledProjectiles = source.scaledProjectiles;
            freeProjectiles = source.freeProjectiles;
            seekFiringPositions = source.seekFiringPositions;
            combatCommanderTorpedo = source.combatCommanderTorpedo;
            combatCommanderMissile = source.combatCommanderMissile;
            combatCommanderDisruptor = source.combatCommanderDisruptor;
            if (Config.Fog)
            {
                exploredThisTick = new HashSet<int>();
                IntelInitialize();
            }
        }

        internal void PrepareMovement()
        {
            // On small maps a second copy costs more than the work it overlaps.
            // Keep Unity job scheduling on the main thread between worker stages.
            if (Units.Count < 1000 || prepared == Preparation.Ready || preparing?.IsCompleted == false) return;
            FinishPreparation();
            switch (prepared)
            {
                case Preparation.None:
                    preview ??= new World(this);
                    preparing = Task.Run(() =>
                    {
                        preview.ReadPositions(this);
                        if (Config.Fog) preview.ReadVision(this);
                    });
                    break;
                case Preparation.Positions:
                    if (Config.Fog) preview.IntelPaintVision();
                    break;
                case Preparation.Vision:
                    preparing = Task.Run(() =>
                    {
                        if (Config.Fog) preview.IntelObserveAll();
                        preview.PlanMovement();
                    });
                    break;
                case Preparation.Orders:
                    preview.MotionProbeSteering();
                    break;
                case Preparation.Steering:
                    preparing = Task.Run(() =>
                    {
                        preview.MotionApplyMasks();
                        preview.FinishMovement();
                        preview.PredictAim();
                    });
                    break;
            }
            prepared++;
        }

        bool AcceptMovement()
        {
            bool ready = prepared >= Preparation.Positions && preview.Tick == Tick &&
                preview.Units.Count == Units.Count && preview.nextId == nextId;
            var done = prepared;
            prepared = Preparation.None;
            if (!ready) return false;
            // Fewer presentation frames than stages? Finish synchronously at the
            // exact tick boundary. Never skip a step or defer an incoming command.
            if (done == Preparation.Ready) combatAim = preview.combatAim;
            if (done < Preparation.Vision && Config.Fog) preview.IntelPaintVision();
            if (done < Preparation.Orders)
            {
                if (Config.Fog) preview.IntelObserveAll();
                preview.PlanMovement();
            }
            if (done < Preparation.Steering) preview.MotionProbeSteering();
            if (done < Preparation.Ready)
            {
                preview.MotionApplyMasks();
                preview.FinishMovement();
            }
            if (Config.Fog) AcceptVision(preview);
            commandOrderStamp = preview.commandOrderStamp;
            (motionStates, preview.motionStates) = (preview.motionStates, motionStates);
            for (int i = 0; i < Units.Count; i++) CopyMovement(preview.Units[i], Units[i]);
            yieldingUnits.Clear();
            foreach (Unit u in preview.yieldingUnits)
                if (Get(u.Id) is Unit active) yieldingUnits.Add(active);
            MotionSyncCargo();
            RetireMovement();
            preview.RetireMovement();
            return true;
        }

        void ReadVision(World source)
        {
            exploredThisTick.Clear();
            for (int i = 0; i < intelSides.Length; i++)
            {
                var known = intelSides[i].Identities;
                known.Clear();
                foreach (var pair in source.intelSides[i].Identities) known.Add(pair.Key, pair.Value);
            }
            IntelCollect();
        }

        void AcceptVision(World source)
        {
            (intelSides, source.intelSides) = (source.intelSides, intelSides);
            (intelCoverage, source.intelCoverage) = (source.intelCoverage, intelCoverage);
            (intelObservations, source.intelObservations) = (source.intelObservations, intelObservations);
            // Coverage is transient. Only the visual and omni bits add terrain
            // to the explored map, including when an earlier preview was discarded.
            foreach (int key in source.exploredThisTick)
            {
                var cells = intelCoverage[key];
                uint[] explored = IntelGetExplored(key);
                for (int i = 0; i < IntelChunkArea; i++)
                    explored[i] |= cells[i] | IntelRead(cells, i, IntelBand.Omni);
            }
        }

        static void CopyList<T>(List<T> source, List<T> target)
        {
            if (source.Count == 0 && target.Count == 0) return;
            target.Clear();
            for (int i = 0; i < source.Count; i++) target.Add(source[i]);
        }

        static void CopyMovement(Unit u, Unit to)
        {
            to.BrigadeAnchored = u.BrigadeAnchored;
            to.BroodExpiry = u.BroodExpiry;
            to.Burrowed = u.Burrowed;
            to.Launch = u.Launch;
            to.Prev = u.Prev;
            to.PrevFacing = u.PrevFacing;
            to.PrevHeight = u.PrevHeight;
            to.PrevVelocity = u.PrevVelocity;
            to.Pos = u.Pos;
            to.Y = u.Y;
            to.Velocity = u.Velocity;
            to.Facing = u.Facing;
            to.HP = u.HP;
            to.Fuel = u.Fuel;
            to.Goal = u.Goal;
            to.NextPath = u.NextPath;
            to.Carrier = u.Carrier;
            CopyList(u.Cargo, to.Cargo);
            CopyList(u.Orders, to.Orders);
            CopyList(u.Route, to.Route);
        }

        void ReadPositions(World source)
        {
            Tick = source.Tick;
            nextId = source.nextId;
            commandOrderStamp = source.commandOrderStamp;
            byId.Clear();
            while (Units.Count < source.Units.Count) Units.Add(new Unit());
            if (Units.Count > source.Units.Count) Units.RemoveRange(source.Units.Count, Units.Count - source.Units.Count);
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = source.Units[i], to = Units[i];
                to.Id = u.Id;
                to.Birth = u.Birth;
                byId.Add(u.Id, to);
                to.Def = u.Def;
                to.Owner = u.Owner;
                to.Dead = u.Dead;
                to.MaxHP = u.MaxHP;
                to.Progress = u.Progress;
                to.Diving = u.Diving;
                to.Active = u.Active;
                to.Off = u.Off;
                to.Cloaked = u.Cloaked;
                to.LastHit = u.LastHit;
                if (SiegeRules)
                {
                    to.SlowedUntil = u.SlowedUntil;
                    to.DriveOfflineUntil = u.DriveOfflineUntil;
                }
                to.Stance = u.Stance;
                to.Priority = u.Priority;
                to.Paused = u.Paused;
                to.Enhancing = u.Enhancing;
                to.Ammo = u.Ammo;
                to.Salvage = u.Salvage;
                to.SalvageEnergy = u.SalvageEnergy;
                to.Ruin = u.Ruin;
                to.Mounts = u.Mounts;
                to.Target = u.Target;
                CopyMovement(u, to);
                to.Prev = u.Pos;
                if (!u.Def.Debris)
                {
                    to.PrevVelocity = u.Velocity;
                    to.PrevFacing = u.Facing;
                    to.PrevHeight = u.Y;
                }
                CopyList(u.Queue, to.Queue);
                CopyList(u.Enhancements, to.Enhancements);
                if (u.Stance == 1)
                {
                    to.DamageBy.Clear();
                    foreach (var pair in u.DamageBy) to.DamageBy.Add(pair.Key, pair.Value);
                }

                if (source.motionStates.TryGetValue(u.Id, out var state))
                {
                    if (!motionStates.TryGetValue(u.Id, out var copy))
                        motionStates[u.Id] = copy = new MotionState();
                    CopyState(state, copy);
                }
                else motionStates.Remove(u.Id);

                // Movement may refresh a tracked destination or reclamation target.
                if (to.First != null && (to.Role == Role.Fighter ||
                    to.First.Kind is ActionKind.Attack or ActionKind.Coordinate or ActionKind.Ground or ActionKind.AreaReclaim))
                {
                    to.Orders[0] = to.First.Copy();
                    if (state != null && state.Order == u.First) motionStates[u.Id].Order = to.First;
                }
            }

            yieldingUnits.Clear();
            foreach (Unit u in source.yieldingUnits)
                if (Get(u.Id) is Unit active) yieldingUnits.Add(active);
            // A pull can have moved a unit since the last spatial rebuild.
            foreach (int key in occupied) cells[key].Clear();
            occupied.Clear();
            foreach (int key in source.occupied)
            {
                var cell = cells[key] ??= new List<Unit>();
                occupied.Add(key);
                foreach (Unit u in source.cells[key])
                    if (!u.Dead) cell.Add(byId[u.Id]);
            }
        }

        struct Aim
        {
            public Gun Gun;
            public int Target;
            public Targets Category;
            public Vector3 Origin, Point;
            public Vector2 Velocity;
            public float PrevHeight, Yaw, Pitch, InitialYaw, InitialPitch, NextYaw, NextPitch;
        }

        Aim[] combatAim;

        void PredictAim()
        {
            if (combatAim == null || combatAim.Length < Units.Count) combatAim = new Aim[Units.Count];
            var scratch = new Mount();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                ref var a = ref combatAim[i];
                a.Gun = null;
                if (!u.Ready || u.Def.Guns.Length == 0 || u.Mounts == null || u.Mounts.Length == 0) continue;
                Gun gun = u.Def.Guns[0];
                Mount mount = u.Mounts[0];
                if (mount == null || gun == null || CombatIntercepts(gun) || CombatManual(gun)) continue;
                Unit target = Get(mount.Target);
                if (target == null) continue;
                a.Gun = gun;
                a.Target = target.Id;
                a.Category = CombatCategory(target);
                a.Velocity = target.Velocity;
                a.PrevHeight = target.PrevHeight;
                a.InitialYaw = scratch.Yaw = mount.Yaw;
                a.InitialPitch = scratch.Pitch = mount.Pitch;
                a.Origin = CombatMuzzle(u, gun);
                a.Point = CombatTargetPoint(gun, target);
                SolveAngles(CombatVelocity(gun, a.Origin, a.Point, target, false), a.InitialYaw, out a.Yaw, out a.Pitch);
                CombatTraverse(scratch, gun, a.Yaw, a.Pitch);
                a.NextYaw = scratch.Yaw;
                a.NextPitch = scratch.Pitch;
            }
        }

        // Targeting and order checks remain authoritative. Reuse only the pure
        // angles and traversal when the exact inputs still match after industry
        // and earlier attacks, including changes to height and velocity.
        bool TrackDuringReload(Unit u, int index)
        {
            if (combatAim == null || index >= combatAim.Length || u.Mounts?.Length != 1 ||
                u.Def.Guns.Length != 1 || u.Role == Role.Commander || !u.Powered || u.Layer == Layer.Air ||
                u.Stance == 2 || u.First?.Kind is ActionKind.Attack or ActionKind.Ground or ActionKind.Coordinate)
                return false;
            ref var a = ref combatAim[index];
            Gun gun = u.Def.Guns[0];
            Mount m = u.Mounts[0];
            if (SiegeRules && (gun?.Battery == true || m?.DisabledUntil > Tick)) return false;
            if (gun == null || m == null || a.Gun != gun || gun.TracksBeam || gun.Stationary || m.Cooldown - Dt <= .001f ||
                a.InitialYaw != m.Yaw || a.InitialPitch != m.Pitch || a.Target != m.Target) return false;
            Unit target = Get(m.Target);
            if (!CombatCanUseGun(u, gun) || !CombatCanAttack(u, gun, target) || !CombatAllowsAuto(u, target) ||
                !a.Origin.Equals(CombatMuzzle(u, gun)) || !a.Point.Equals(CombatTargetPoint(gun, target)) ||
                !a.Velocity.Equals(target.Velocity) || a.PrevHeight != target.PrevHeight || a.Category != CombatCategory(target)) return false;

            u.Target = m.Target;
            m.Cooldown -= Dt;
            m.Returning = false;
            FiringPose.Prime(m, gun, Tick);
            m.Yaw = a.NextYaw;
            m.Pitch = a.NextPitch;
            return true;
        }

        bool AimAt(Unit u, Mount mount, Gun gun, Unit target, Vector3 origin, Vector3 point, int index)
        {
            if (combatAim != null && index >= 0 && index < combatAim.Length && target != null)
            {
                ref var a = ref combatAim[index];
                if (a.Gun == gun && a.Target == target.Id && a.InitialYaw == mount.Yaw &&
                    a.Origin.Equals(origin) && a.Point.Equals(point) && a.Velocity.Equals(target.Velocity) &&
                    a.PrevHeight == target.PrevHeight && a.Category == CombatCategory(target))
                    return AimAngles(u, mount, gun, a.Yaw, a.Pitch);
            }
            return CombatAim(u, mount, gun, CombatVelocity(gun, origin, point, target, false));
        }

        static void CopyState(MotionState s, MotionState t)
        {
            t.Order = s.Order;
            t.Layer = s.Layer;
            t.Origin = s.Origin;
            t.Orbit = s.Orbit;
            t.ProgressTarget = s.ProgressTarget;
            t.Closest = s.Closest;
            t.NextDetour = s.NextDetour;
            t.NextParking = s.NextParking;
            t.ShiftTick = s.ShiftTick;
            t.Crowded = s.Crowded;
            t.Shifting = s.Shifting;
            t.Stand = s.Stand;
            t.ResumeUntil = s.ResumeUntil;
            t.RequestedGoal = s.RequestedGoal;
            t.FreePosition = s.FreePosition;
            t.Dock = s.Dock;
            t.LastProgressTick = s.LastProgressTick;
            t.Waypoint = s.Waypoint;
            t.ArrivalRetry = s.ArrivalRetry;
            t.FiringTarget = s.FiringTarget;
            t.NextFiringSearch = s.NextFiringSearch;
            t.Returning = s.Returning;
            t.HasGoal = s.HasGoal;
            t.Docked = s.Docked;
            t.Landing = s.Landing;
            t.Ferry = s.Ferry;
            if (s.Delivered.Count > 0 || t.Delivered.Count > 0)
            {
                t.Delivered.Clear();
                t.Delivered.UnionWith(s.Delivered);
            }
            t.Flight = s.Flight?.Copy();
            t.Run = s.Run?.Copy();
        }
    }
}
