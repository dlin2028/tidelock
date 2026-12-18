using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private enum FerryLeg { Collect, Deliver }

        private sealed class MotionState
        {
            public Order Order;
            public Layer Layer;
            public Vector2 Origin, Orbit, ProgressTarget;
            public float Closest;
            public int NextDetour, NextParking, ShiftTick = -1;
            public bool Crowded, Shifting;
            public Vector2 Stand;
            public int ResumeUntil;
            public Vector2 RequestedGoal, FreePosition;
            public int Dock, LastProgressTick, Waypoint, ArrivalRetry;
            public int FiringTarget, NextFiringSearch;
            public bool Returning, HasGoal, Docked;
            public float? Landing;
            public FlightState Flight;
            public BomberRun Run;
            public FerryLeg Ferry;
            public readonly HashSet<int> Delivered = new HashSet<int>();
        }

        private Dictionary<int, MotionState> motionStates = new Dictionary<int, MotionState>();
        private readonly List<int> motionRetired = new List<int>();
        private readonly List<Unit> motionObstacles = new List<Unit>();
        private readonly List<Unit> motionPadList = new List<Unit>();
        private readonly Dictionary<int, int> motionPadUse = new Dictionary<int, int>();
        private static readonly float[] motionSteeringAngles = { 0, 25, -25, 50, -50, 75, -75, 105, -105, 145, -145 };

        public void Movement()
        {
            PlanMovement();
            MotionCommitSteering();
            FinishMovement();
            MotionSyncCargo();
            RetireMovement();
        }

        void PlanMovement()
        {
            if (Doctrines) IskurStep();
            MotionCollectPads();
            motionIntents.Clear();
            detoursRemaining = 4;
            firingSearchesRemaining = 4;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!u.Ready || u.Def.Speed <= 0 || u.Def.Debris)
                {
                    u.Velocity = Vector2.zero;
                    continue;
                }

                if (u.Launch != null && AdvanceLaunch(u)) continue;
                if (!motionStates.TryGetValue(u.Id, out MotionState state))
                {
                    state = new MotionState { Layer = u.Layer, Origin = u.Pos, Orbit = u.Pos };
                    motionStates.Add(u.Id, state);
                }
                if (state.Order != u.First || state.Layer != u.Layer)
                {
                    if (state.Flight != null && state.Dock != 0 && u.First != null &&
                        (u.Def.Fuel <= 0 || u.Fuel >= u.Def.Fuel * .24f)) MotionReleasePad(state);
                    if (state.Flight != null) state.Flight.Enemy = 0;
                    if (state.Run != null && !BomberKeepRun(u, state)) state.Run = null;
                    state.Order = u.First;
                    state.Layer = u.Layer;
                    state.Origin = u.Pos;
                    state.Orbit = u.Pos;
                    state.Returning = false;
                    state.Ferry = FerryLeg.Collect;
                    state.ArrivalRetry = 0;
                    state.NextFiringSearch = 0;
                    state.Delivered.Clear();
                    MotionResetRoute(u, state);
                }
                else if (state.FiringTarget != 0 && !MotionCanSeekShot(u))
                    MotionResetRoute(u, state);

                state.Landing = null;
                if (UsesFlightState(u))
                    state.Flight ??= new FlightState();
                if (u.Role == Role.Fighter)
                {
                    FighterStep(u, state);
                    continue;
                }
                bool moving = u.Layer == Layer.Air && (state.Flight == null
                    ? MotionServiceAir(u, state)
                    : PrepareFlight(u, state, AircraftIdle(u, state)));
                if (UsesBomberRuns(u))
                {
                    if (moving || u.Paused) state.Run = null;
                    else moving = BomberStep(u, state);
                }
                if (!moving && !u.Paused && u.First != null)
                    moving = MotionOrder(u, state, u.First);
                else if (!moving && !u.Paused && motionLoadRequests.TryGetValue(u.Id, out Unit passenger))
                    moving = MotionMeetPassenger(u, state, passenger);
                if (!moving)
                {
                    if (u.Layer == Layer.Air && !state.Landing.HasValue &&
                        (state.Flight == null || !AircraftIdle(u, state)))
                        MotionOrbit(u, state);
                    else
                    {
                        MotionBrake(u);
                        if ((u.First == null || u.First.Kind == ActionKind.Guard) && u.Velocity.sqrMagnitude < .0001f &&
                            MotionTurnTarget(u) is Unit enemy)
                            MotionTurn(u, EngagementHeading(u, enemy.Pos, enemy, out _));
                    }
                }
            }
        }

        void FinishMovement()
        {
            MotionReturnToStation();
            ResolveContacts();
            foreach (Unit u in Units)
                if (u.Ready && u.Launch == null && u.Def.Speed > 0 && !u.Def.Debris)
                {
                    motionStates.TryGetValue(u.Id, out MotionState state);
                    if (state != null)
                    {
                        float limit = u.Def.Radius * .45f;
                        Vector2 correction = u.Pos - state.FreePosition;
                        if (correction.sqrMagnitude > limit * limit)
                        {
                            Vector2 bounded = state.FreePosition + correction.normalized * limit;
                            u.Pos = u.Layer == Layer.Air || MotionTerrainClear(u, state.FreePosition, bounded) ?
                                bounded : state.FreePosition;
                        }
                    }
                    if (state?.Docked == true && state.Flight != null && state.Flight.Berth != 0)
                    {
                        Unit dock = Get(state.Dock);
                        u.Pos = u.Goal = AircraftDeckPoint(dock, state.Flight.Berth);
                        u.Velocity = dock.Velocity;
                        state.Landing = AircraftDeckHeight(u, dock);
                        if (u.First == null) state.Origin = u.Pos;
                    }
                    MotionHeight(u, state);
                }
        }

        void RetireMovement()
        {
            if (Tick % 100 == 0)
            {
                motionRetired.Clear();
                foreach (var pair in motionStates)
                    if (Get(pair.Key) == null)
                        motionRetired.Add(pair.Key);
                foreach (int id in motionRetired)
                    motionStates.Remove(id);
            }
        }

        // A bomber can still be completing a pass and a passenger can request a pickup
        // without adding anything to the aircraft's own order queue.
        private bool AircraftIdle(Unit u, MotionState state) => u.First == null &&
            (u.Paused || u.Target == 0 && state.Run == null && u.Queue.Count == 0 && !motionLoadRequests.ContainsKey(u.Id));

        private bool MotionOrder(Unit u, MotionState state, Order order)
        {
            switch (order.Kind)
            {
                case ActionKind.Move:
                case ActionKind.Formation:
                    return MotionPositionOrder(u, state, order.Pos);
                case ActionKind.Advance:
                    return MotionAdvance(u, state, order);
                case ActionKind.Patrol:
                    return MotionPatrol(u, state, order);
                case ActionKind.Guard:
                {
                    Unit target = Get(order.Target);
                    if (target == null || !Allies(u.Owner, target.Owner))
                        return order.Target == 0 ? MotionPositionOrder(u, state, order.Pos) : MotionPop(u);
                    // Follow inside service reach so an escort can keep up while treating its ally.
                    float distance = mobileRepairs && RepairProvider(u) && RepairCompatible(u, target)
                        ? RepairReach(u, target) - RepairGap * .5f : u.Def.Radius + target.Def.Radius + 5;
                    return MotionTravel(u, state, target.Pos, distance);
                }
                case ActionKind.Assist:
                case ActionKind.Repair:
                case ActionKind.Capture:
                case ActionKind.Reclaim:
                {
                    Unit target = Get(order.Target);
                    if (target == null || target.Carrier != 0)
                        return MotionPop(u);
                    return MotionTravel(u, state, target.Pos, u.Def.Reach + target.Def.Radius - .2f);
                }
                case ActionKind.Build:
                {
                    Unit target = Get(order.Target);
                    if (target != null)
                        return MotionTravel(u, state, target.Pos, u.Def.Reach + target.Def.Radius - .2f);
                    if (!Specs.TryGetValue(order.Text, out Spec spec))
                        return MotionPop(u);
                    return MotionTravel(u, state, order.Pos, u.Def.Reach + spec.Radius - .2f);
                }
                case ActionKind.AreaReclaim:
                    return MotionReclaimArea(u, state, order);
                case ActionKind.Attack:
                case ActionKind.Ground:
                case ActionKind.Coordinate:
                    return MotionAttack(u, state, order);
                case ActionKind.Load:
                    return MotionLoad(u, state, order);
                case ActionKind.Unload:
                    return MotionUnloadOrder(u, state, order);
                case ActionKind.Ferry:
                    return MotionFerry(u, state, order);
                default:
                    return false;
            }
        }

        private bool MotionPositionOrder(Unit u, MotionState state, Vector2 goal)
        {
            bool moving = MotionTravel(u, state, goal, MotionArrival(u), true);
            if (state.Flight == null || u.Orders.Count != 1)
                return moving || MotionPop(u);

            // Descend while still moving on the last leg to clear ground. Fly
            // through intermediate waypoints and keep altitude over unsafe sites.
            bool plane = UsesBankedFlight(u);
            float distance = plane ? Vector2.Distance(u.Pos, goal) : 0;
            if (moving && (!plane || distance > PlaneGlideDistance(u) || Vector2.Dot(u.Velocity, goal - u.Pos) <= 0))
                return true;
            if (Map.AircraftFooting(goal, u.Def.Radius, out float height) && AircraftSiteClear(u, goal))
            {
                if (plane) state.Landing = PlaneGlideHeight(u, height, distance);
                if (moving) return true;
                state.Flight.Mode = FlightMode.Approach;
                state.Flight.Site = goal;
                state.Flight.GroundY = height;
            }
            return moving || MotionPop(u);
        }

        private bool MotionPatrol(Unit u, MotionState state, Order order)
        {
            Vector2 destination = state.Returning ? state.Origin : order.Pos;
            if (MotionAdvanceEngage(u, state))
                return true;
            if (MotionTravel(u, state, destination, MotionArrival(u), true))
                return true;

            if (u.Orders.Count == 1)
                state.Returning = !state.Returning;
            else
            {
                u.Orders.RemoveAt(0);
                bool allPatrol = true;
                foreach (Order next in u.Orders)
                    allPatrol &= next.Kind == ActionKind.Patrol;
                if (allPatrol)
                    u.Orders.Add(order);
            }
            return false;
        }

        private bool MotionAdvance(Unit u, MotionState state, Order order)
        {
            if (u.Def.Builder && Tick % 7 == u.Id % 7)
            {
                Unit wreck = MotionNearestDebris(u.Pos, u.Pos, Mathf.Max(18, u.Def.Reach + 5));
                if (wreck != null)
                {
                    u.Orders.Insert(0, new Order { Kind = ActionKind.Reclaim, Target = wreck.Id, Pos = wreck.Pos, Stamp = NextOrderStamp() });
                    return false;
                }
            }

            return MotionAdvanceEngage(u, state) || MotionPositionOrder(u, state, order.Pos);
        }

        private bool MotionAdvanceEngage(Unit u, MotionState state)
        {
            if (u.Stance != 0 || u.Role == Role.Fighter || UsesBomberRuns(u)) return false;
            Unit enemy = u.Def.MainBattery != null ? MotionTurnTarget(u) ?? Get(u.Target) : Get(u.Target) ?? MotionTurnTarget(u);
            if (enemy == null && MotionCanSeekShot(u))
            {
                Unit contact = Get(state.FiringTarget) ?? MotionSeekContact(u, state);
                return MotionSeekShot(u, state, contact, automatic: true);
            }
            if (state.FiringTarget != 0) MotionResetRoute(u, state);
            if (enemy == null || enemy.Owner < 0 || Allies(u.Owner, enemy.Owner)
                || !MotionTrackable(u, enemy))
                return false;

            float distance = Vector2.Distance(u.Pos, enemy.Pos);
            if (!MotionFiringDistance(u, enemy, enemy.Pos, distance, out float near, out float far)
                && (far <= 0 || distance > far + 7))
                return false;
            MotionEngage(u, state, enemy.Pos, distance, near, far, enemy);
            return true;
        }

        private Unit MotionTurnTarget(Unit u)
        {
            if (!turnForGuns || u.Paused || !u.Powered || u.Owner < 0 || u.Stance == 2 ||
                !CommandMobile(u) || u.Layer == Layer.Air || u.Def.Turn <= 0) return null;

            Unit primary = Get(u.Target);
            if (u.Def.MainBattery is Gun battery && CombatCanUseGun(u, battery))
            {
                // A stern contact may be invisible to every forward mount until
                // the hull comes around. Keep following a valid battery target.
                if (primary != null && CombatAllowsAuto(u, primary) &&
                    CombatCanAttack(u, battery, primary, ignoreArc: true)) return primary;
                Unit contact = CombatAcquire(u, battery, ignoreArc: true);
                if (contact != null) return contact;
            }
            Unit fallback = null;
            bool holding = false;
            for (int slot = 0; slot < u.Mounts.Length; slot++)
            {
                Gun gun = CombatGunAt(u, slot);
                if (gun == null || gun.Deck.Main || gun.Arc >= 360 || CombatManual(gun) ||
                    CombatIntercepts(gun) || !CombatCanUseGun(u, gun))
                    continue;
                bool deckDirector = gun == u.Def.DeckAirDefense ||
                    gun == u.Def.SternSecondary && (gun.Hits & ~u.Def.MainBattery.Hits) != 0;
                if (gun.Bearing != 0 && !deckDirector) continue;

                // Preserve split assignments and let an unassigned gun join the primary.
                Unit enemy = Get(u.Mounts[slot].Target) ?? primary;
                bool engaged = enemy != null && CombatAllowsAuto(u, enemy) && CombatCanAttack(u, gun, enemy, ignoreArc: true);
                if (!engaged)
                {
                    if (holding || fallback != null) continue;
                    enemy = CombatAcquire(u, gun, ignoreArc: true);
                }
                if (enemy == null || (enemy.Pos - u.Pos).sqrMagnitude < .001f) continue;

                bool aligned = CombatInArc(u, gun, MotionHeading(enemy.Pos - u.Pos));
                // Deck mounts can be outside their stops even on stationary
                // contacts when measured from the pivot instead of midships.
                if (aligned && (deckDirector || enemy.Velocity != Vector2.zero && !CombatRay(gun)))
                {
                    Vector3 aim = CombatVelocity(gun, CombatMuzzle(u, gun), CombatTargetPoint(gun, enemy), enemy, false);
                    aligned = CombatInArc(u, gun, Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg);
                }
                if (aligned) holding = true;
                else if (engaged) return enemy;
                else fallback = enemy;
            }
            // Don't alternate between unrelated contacts on opposite sides of the hull.
            return holding ? null : fallback;
        }

        private bool MotionReclaimArea(Unit u, MotionState state, Order order)
        {
            Unit debris = Get(order.Target);
            if (debris == null || !debris.Def.Debris || debris.Salvage + debris.SalvageEnergy <= 0)
            {
                debris = MotionNearestDebris(u.Pos, order.Pos, order.Value > 0 ? order.Value : 25);
                order.Target = debris == null ? 0 : debris.Id;
            }
            if (debris == null)
                return MotionPop(u);
            return MotionTravel(u, state, debris.Pos, u.Def.Reach + debris.Def.Radius - .2f);
        }

        private Unit MotionNearestDebris(Vector2 from, Vector2 area, float radius)
        {
            Unit best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (Unit u in Nearby(area, radius))
            {
                if (!u.Def.Debris || u.Salvage + u.SalvageEnergy <= 0)
                    continue;
                float d = (u.Pos - from).sqrMagnitude;
                if (d < bestDistance || (d == bestDistance && best != null && u.Id < best.Id))
                {
                    best = u;
                    bestDistance = d;
                }
            }
            return best;
        }

        private bool MotionAttack(Unit u, MotionState state, Order order)
        {
            Unit target = Get(order.Target);
            if (order.Target != 0 && (target == null || Allies(u.Owner, target.Owner)))
                return MotionPop(u);
            if (target != null)
            {
                if (!MotionTrackable(u, target))
                {
                    if (state.FiringTarget != 0) MotionResetRoute(u, state);
                    return MotionPositionOrder(u, state, order.Pos);
                }
                order.Pos = target.Pos;
            }
            else if (order.Kind == ActionKind.Attack)
                return MotionPop(u);

            float distance = Vector2.Distance(u.Pos, order.Pos);
            float near = 0, far = 0;
            if (order.Kind == ActionKind.Coordinate && u.Ammo > 0)
                MotionFiringDistance(u, target, order.Pos, distance, out near, out far, manual: true);
            if (far > 0 && state.FiringTarget != 0) MotionResetRoute(u, state);
            if (far <= 0 && target != null && MotionCanSeekShot(u) && MotionSeekShot(u, state, target, automatic: false))
                return true;
            if (far <= 0)
                MotionFiringDistance(u, target, order.Pos, distance, out near, out far);
            if (far > 0 && UsesBomberRuns(u))
                return BomberApproach(u, state, target, order.Pos);
            return far > 0 ? MotionEngage(u, state, order.Pos, distance, near, far, target) : MotionPop(u);
        }

        private bool MotionTrackable(Unit u, Unit target)
        {
            if (target.Carrier != 0)
                return false;
            Visibility visibility = Seen(u.Owner, target);
            return visibility >= Visibility.Unknown;
        }

        private bool MotionFiringDistance(Unit u, Unit target, Vector2 point, float distance, out float near, out float far,
            bool manual = false)
        {
            float height = target == null ? Map.Height(point) : 0;
            Targets mask = target != null ? CombatCategory(target) : height < 0 ? Targets.Sea : Targets.Ground;
            if (target == null && height < -.65f)
                mask |= Targets.Sub;
            near = float.PositiveInfinity;
            far = 0;
            int slots = u.Def.Guns.Length + (u.Role == Role.Commander ? 3 : 0);
            for (int slot = 0; slot < slots; slot++)
            {
                Gun gun = CombatGunAt(u, slot);
                if (gun == null || (gun.Hits & mask) == 0 || CombatManual(gun) != manual || CombatIntercepts(gun) || !CombatCanUseGun(u, gun)
                    || (target == null && gun.Kind == ShotKind.Torpedo && height >= -.35f))
                    continue;
                if (SiegeRules && target == null && !manual && !BombardMount(u, gun, slot, mask)) continue;
                float range = Doctrines ? IskurRange(u, gun, target, point) : CombatRange(u, gun);
                if (range > far)
                {
                    near = gun.Min;
                    far = range;
                }
                if (distance >= gun.Min && distance <= range)
                {
                    near = gun.Min;
                    far = range;
                    return true;
                }
            }

            return distance >= near && distance <= far;
        }

        private Vector2 EngagementHeading(Unit u, Vector2 point, Unit target, out float standoff)
        {
            standoff = 0;
            Vector2 toward = point - u.Pos;
            Gun main = u.Def.MainBattery;
            if (main == null || !CombatCanUseGun(u, main)) return toward;
            Targets mask = target != null ? CombatCategory(target) : Map.Height(point) < 0 ? Targets.Sea : Targets.Ground;
            if (mask == Targets.Air && u.Def.DeckAirDefense is Gun rack)
            {
                if (rack.Bearing == 180) return -toward; // Frigate stern rack.
                // Leave room for the forward rack to elevate without
                // having to fire back across the bridge at an overhead target.
                float drop = CombatMuzzle(u, rack).y - CombatTargetPoint(rack, target).y;
                standoff = rack.Deck.Standoff(u.Def.Radius, drop, rack.Arc, false);
                return toward;
            }
            // The Reef Guardian can only attack shore targets with its aft jets.
            Gun secondary = u.Def.SternSecondary;
            if ((mask & main.Hits) == 0 && secondary != null) main = secondary;
            if ((mask & main.Hits) == 0 || !CombatInRange(u, main, point, ignoreArc: true, target: target)) return toward;

            bool broadside = main.Deck.Main && u.Def.Tier >= 2;
            float arc = main.Arc;
            float height = target != null ? CombatTargetPoint(main, target).y : Mathf.Max(0, Map.Height(point)) + GroundAimOffset;
            foreach (Gun gun in u.Def.Guns)
            {
                if ((gun.Hits & mask) == 0) continue;
                if (!gun.Deck.Main && (gun != secondary || !CombatInRange(u, gun, point, ignoreArc: true))) continue;
                arc = Mathf.Min(arc, gun.Arc);
                float drop = CombatMuzzle(u, gun).y - height;
                standoff = Mathf.Max(standoff, gun.Deck.Standoff(u.Def.Radius, drop, gun.Arc, broadside));
            }

            // Keep the nearer side facing the predicted contact. A moving ship
            // can cross out of a turret's arc before its rounds arrive.
            float flight = 1;
            if (target != null && !CombatRay(main) && target.Velocity != Vector2.zero)
            {
                Vector3 lead = CombatVelocity(main, CombatCenter(u), CombatTargetPoint(main, target), target, false, out flight);
                toward = new Vector2(lead.x, lead.z);
            }
            if (!broadside) return main.Bearing == 180 ? -toward : toward;
            Vector2 beam = Vector2.Perpendicular(toward);
            if (Vector2.Dot(beam, MotionDirection(u.Facing)) < 0) beam = -beam;
            if (u.Def.BowTorpedo is Gun tube && mask == Targets.Sea && CombatCategory(u) == Targets.Sea &&
                CombatInRange(u, tube, point, ignoreArc: true))
            {
                // An exact broadside puts the bow tubes on their traverse stop.
                // Split the spare arc with the tightest aft gun, tapering the turn to
                // zero as the target closes to the minimum broadside distance.
                float range = Mathf.Min(Vector2.Distance(point, u.Pos), toward.magnitude * flight);
                if (range > standoff)
                {
                    float spare = (arc * .5f - 90) * (1 - standoff / range);
                    beam += toward * Mathf.Tan(spare * .5f * Mathf.Deg2Rad);
                }
            }
            return beam;
        }

        private bool MotionEngage(Unit u, MotionState state, Vector2 point, float distance, float near, float far, Unit target)
        {
            if (distance > far)
                return MotionTravel(u, state, point, Mathf.Max(.25f, far - .5f));
            Vector2 heading = EngagementHeading(u, point, target, out float standoff);
            near = Mathf.Max(near, Mathf.Min(far - .5f, standoff));
            if (distance < near)
            {
                Vector2 away = distance > .01f ? (u.Pos - point) / distance : -MotionDirection(u.Facing);
                Vector2 retreat = Map.Clamp(u.Pos + away * (near - distance + 3));
                if (standoff == 0 || Map.Pass(retreat, u.Layer, u.Def.Radius))
                    return MotionTravel(u, state, retreat, .5f);
            }
            if (u.Layer != Layer.Air && distance > .01f)
            {
                // Legacy siege barges only turned broadside on attack orders.
                if (SiegeRules && u.Def.MainBattery == null && u.Def.Guns.Length > 3 && u.Def.Guns[3].Bearing == 180 &&
                    distance >= u.Def.Guns[3].Min && distance <= CombatRange(u, u.Def.Guns[3]))
                {
                    heading = Vector2.Perpendicular(heading);
                    if (Vector2.Dot(heading, MotionDirection(u.Facing)) < 0) heading = -heading;
                }
                MotionTurn(u, heading);
            }
            if (u.Layer == Layer.Air)
                MotionOrbit(u, state);
            else
                MotionBrake(u);
            return true;
        }

        private static bool MotionPop(Unit u)
        {
            u.Orders.RemoveAt(0);
            return false;
        }

        private float MotionArrival(Unit u)
        {
            if (u.Layer != Layer.Air)
                return Mathf.Max(.65f, u.Def.Radius * .65f);
            float turning = u.Def.Speed / Mathf.Max(1f, u.Def.Turn * Mathf.Deg2Rad);
            return Mathf.Max(2f, turning * (UsesBankedFlight(u) ? .55f : .78f));
        }

        private static void MotionResetRoute(Unit u, MotionState state)
        {
            u.Route.Clear();
            u.NextPath = 0;
            state.HasGoal = false;
            state.Crowded = false;
            state.NextDetour = state.NextParking = 0;
            state.Waypoint = 0;
            state.FiringTarget = 0;
        }

        private void MotionStartRoute(Unit u, MotionState state, Vector2 goal)
        {
            u.Goal = goal;
            state.RequestedGoal = goal;
            state.HasGoal = true;
            state.Waypoint = 0;
            u.NextPath = Tick + 20 + u.Id % 9;
            state.Crowded = false;
            state.LastProgressTick = Tick;
            state.Closest = float.PositiveInfinity;
        }

        private bool MotionTravel(Unit u, MotionState state, Vector2 goal, float arrival, bool acceptNearest = false)
        {
            goal = Map.Clamp(goal);
            Vector2 toGoal = goal - u.Pos;
            if (toGoal.sqrMagnitude <= arrival * arrival)
            {
                state.Orbit = u.Pos;
                return false;
            }

            if (u.Layer == Layer.Air)
            {
                state.Orbit = u.Pos;
                u.Goal = goal;
                bool braking = state.Flight != null && u.Orders.Count == 1 &&
                    (u.First?.Kind == ActionKind.Move || UsesBankedFlight(u) && u.First?.Kind is (ActionKind.Formation or ActionKind.Advance))
                    && toGoal.sqrMagnitude < u.Def.Speed * u.Def.Speed;
                MotionAirStep(u, goal, braking || state.Landing.HasValue);
                return true;
            }

            float targetShift = Mathf.Max(2.5f, u.Def.Radius);
            bool goalMoved = !state.HasGoal || (state.RequestedGoal - goal).sqrMagnitude > targetShift * targetShift;
            bool exhausted = state.Waypoint >= u.Route.Count;
            if ((goalMoved && (u.Route.Count == 0 || Tick + 18 >= u.NextPath))
                || (exhausted && Tick >= u.NextPath))
            {
                MotionStartRoute(u, state, goal);
                Map.Path(u.Pos, goal, u.Layer, u.Def.Radius, u.Route);
            }

            float waypointRadius = Mathf.Max(.5f, Mathf.Min(1.4f, u.Def.Radius * .55f));
            while (state.Waypoint < u.Route.Count
                && (u.Route[state.Waypoint] - u.Pos).sqrMagnitude <= waypointRadius * waypointRadius)
                state.Waypoint++;
            if (acceptNearest && state.Waypoint >= u.Route.Count && state.HasGoal && !goalMoved
                && (u.Route.Count > 0 || !Map.Pass(goal, u.Layer, u.Def.Radius)))
                return false;
            if (acceptNearest && Tick >= state.NextParking && toGoal.sqrMagnitude < 100 * u.Def.Radius * u.Def.Radius)
            {
                state.NextParking = Tick + 10;
                if (MotionParkingSlot(u, goal, out var slot))
                {
                    if ((u.Pos - slot).sqrMagnitude <= arrival * arrival) return false;
                    u.Route.Clear();
                    state.Waypoint = 0;
                    u.Route.Add(slot);
                }
            }
            Vector2 next = state.Waypoint < u.Route.Count ? u.Route[state.Waypoint] : goal;
            float stopping = state.Waypoint + 1 < u.Route.Count ? 0 : Mathf.Max(.25f, arrival);
            float distance = Vector2.Distance(u.Pos, next);
            float stepRemaining = distance;
            if (stopping > 0)
                stepRemaining = Mathf.Max(.08f, Mathf.Min(stepRemaining, toGoal.magnitude - stopping));
            if (state.ProgressTarget != next || distance < state.Closest - .32f)
            {
                state.Crowded = false;
                state.Closest = distance;
                state.ProgressTarget = next;
                state.LastProgressTick = Tick;
            }
            if (Tick - state.LastProgressTick >= 15 && Tick >= state.NextDetour)
            {
                if (acceptNearest && state.Waypoint + 1 >= u.Route.Count &&
                    MotionPackedDestination(u, goal, toGoal.magnitude)) return false;
                state.Crowded = true;
            }
            MotionSurfaceStep(u, next - u.Pos, stepRemaining);
            return true;
        }

        private void MotionSurfaceStep(Unit u, Vector2 offset, float remaining)
        {
            if (offset.sqrMagnitude < .0001f)
            {
                MotionBrake(u);
                return;
            }
            float look = Mathf.Min(Mathf.Max(.75f, remaining), Mathf.Max(u.Def.Radius + 1, u.Velocity.magnitude * .65f));
            motionIntents.Add(new MotionIntent(u, offset.normalized, remaining, look));
        }

        private void MotionApplySteering(MotionIntent intent, int blocked)
        {
            Unit u = intent.Unit;
            if (!u.Ready)
                return;
            var state = motionStates[u.Id];
            float heading = MotionHeading(intent.Direction);
            float choice = heading;
            bool free = !state.Crowded && (blocked & MotionPossibleContact) == 0 &&
                Map.MotionOpenGround(u.Pos, Mathf.Max(intent.Look, MotionMaxStep(u)), u.Layer, u.Def.Radius);
            if (!free)
            {
                MotionFindObstacles(u, MotionRadius(u) + 18 + intent.Look);
                if (((blocked & 1) != 0 || state.Crowded) && MotionMakeRoom(intent, state, ref blocked))
                {
                    u.Velocity = Vector2.zero;
                    return;
                }
            }
            for (int i = 0; i < motionSteeringAngles.Length; i++)
            {
                if ((blocked & (1 << i)) != 0)
                    continue;
                float candidate = heading + motionSteeringAngles[i];
                if (free || MotionTerrainClear(u, u.Pos, u.Pos + MotionDirection(candidate) * intent.Look))
                {
                    choice = candidate;
                    break;
                }
            }

            float accel = MotionAcceleration(u);
            float speed = Mathf.Min(TravelSpeed(u), Mathf.Sqrt(2 * accel * intent.Remaining));
            float oldFacing = u.Facing;
            u.Facing = Mathf.MoveTowardsAngle(oldFacing, choice, Mathf.Max(1, u.Def.Turn) * Dt);
            float alignment = Mathf.Clamp01(1 - Mathf.Abs(Mathf.DeltaAngle(u.Facing, choice)) / 90f);
            float step = Mathf.Min(intent.Remaining, Mathf.MoveTowards(u.Velocity.magnitude, speed * alignment, accel * Dt) * Dt);
            Vector2 displacement = MotionDirection(u.Facing) * step;
            if (free || MotionSurfaceClear(u, u.Pos, u.Pos + displacement))
                u.Pos += displacement;
            else
            {
                displacement = Vector2.zero;
                if (alignment > .25f)
                {
                    var slide = MotionDirection(choice) * (step * .75f);
                    if (MotionSurfaceClear(u, u.Pos, u.Pos + slide))
                    {
                        displacement = slide;
                        u.Pos += displacement;
                    }
                }
            }
            u.Velocity = displacement / Dt;
        }

        private static float MotionRadius(Unit u) => MotionRadius(u.Def);

        private static float MotionRadius(Spec d)
        {
            if (d.Building || d.Debris || d.Speed <= 0) return d.Radius;
            if (d.HullLength > 0) return d.HullLength * .51f;
            float scale = d.Role switch
            {
                Role.Commander => 1.28f,
                Role.Ark or Role.Behemoth => 1.45f,
                Role.Walker => 1.1f,
                Role.Carrier or Role.Battleship or Role.Battlecruiser => 1.8f,
                Role.Destroyer or Role.Cruiser or Role.MissileSub => 1.7f,
                Role.Frigate or Role.Submarine => 1.55f,
                Role.Heavy => 1.35f,
                Role.Tank or Role.Artillery when d.Tier > 1 => 1.3f,
                Role.Scout when d.Layer != Layer.Air => 1.06f,
                Role.Bomber when d.Tier >= 3 => 1.8f,
                _ => d.Layer == Layer.Air ? 1.5f : 1.18f
            };
            return d.Radius * scale;
        }

        private static bool MotionSolid(Unit u) =>
            !u.Dead && u.Launch == null && u.Carrier == 0 && (!u.Def.Debris || u.Role == Role.Rock);

        private bool MotionCanShift(Unit u) => u.Ready && u.Launch == null && CommandMobile(u) &&
            !(u.Layer == Layer.Air && motionStates.TryGetValue(u.Id, out var state) && (state.Docked || state.Flight?.Mode == FlightMode.Parked));

        private void ResolveContacts()
        {
            Rebuild();
            float largest = 0;
            foreach (Unit u in Units)
            {
                if (!MotionSolid(u)) continue;
                largest = Mathf.Max(largest, MotionRadius(u));
                if (motionStates.TryGetValue(u.Id, out var state)) state.FreePosition = u.Pos;
            }

            foreach (Unit u in Units)
            {
                if (!MotionCanShift(u)) continue;
                float radius = MotionRadius(u);
                float range = radius + largest;
                float rangeSquared = range * range;
                int x0 = Bin(u.Pos.x - range), x1 = Bin(u.Pos.x + range);
                int y0 = Bin(u.Pos.y - range), y1 = Bin(u.Pos.y + range);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var cell = cells[y * across + x];
                    if (cell == null) continue;
                    for (int i = 0; i < cell.Count; i++)
                    {
                        Unit other = cell[i];
                        // A shift can move u between candidates. Always read its current position.
                        float dx = u.Pos.x - other.Pos.x;
                        float dy = u.Pos.y - other.Pos.y;
                        float distanceSquared = dx * dx + dy * dy;
                        if (distanceSquared >= rangeSquared || u == other || !MotionSolid(other) ||
                            (u.Layer == Layer.Air) != (other.Layer == Layer.Air)) continue;
                        float otherRadius = MotionRadius(other);
                        float required = radius + otherRadius;
                        if (distanceSquared >= required * required ||
                            Mathf.Abs(other.Y - u.Y) > Mathf.Max(1.6f, Mathf.Min(u.Def.Radius, other.Def.Radius)))
                            continue;
                        // A flying carrier and an aircraft using its deck share the air layer.
                        if (landIdleAircraft && u.Layer == Layer.Air &&
                            (motionStates.TryGetValue(u.Id, out var own) && own.Dock == other.Id ||
                             motionStates.TryGetValue(other.Id, out var guest) && guest.Dock == u.Id)) continue;
                        bool shared = MotionCanShift(other);
                        if (shared && other.Id < u.Id) continue;
                        var delta = new Vector2(dx, dy);
                        required = MotionClearance(MotionReadBody(u), MotionReadBody(other), MotionXY(delta));
                        if (distanceSquared >= required * required) continue;
                        float gap = Mathf.Sqrt(distanceSquared);
                        Vector2 normal = gap > .0001f ? delta / gap :
                            MotionDirection((u.Id * 137 + other.Id * 47) % 360);
                        float overlap = required - gap + .003f;
                        float share = shared ? otherRadius * otherRadius / (radius * radius + otherRadius * otherRadius) : 1;
                        bool shifted = MotionShift(u, normal, overlap * share);
                        if (shared && !MotionShift(other, -normal, shifted ? overlap * (1 - share) : overlap))
                            MotionShift(u, normal, overlap * (1 - share));
                    }
                }
            }
        }

        private bool MotionShift(Unit u, Vector2 normal, float distance)
        {
            Vector2 next = u.Pos + normal * Mathf.Min(distance, u.Def.Radius * .45f);
            if (u.Layer == Layer.Air) next = Map.Clamp(next);
            else if (!MotionTerrainClear(u, u.Pos, next)) return false;
            if (next == u.Pos) return false;
            u.Pos = next;
            return true;
        }

        private void MotionFindObstacles(Unit u, float distance)
        {
            motionObstacles.Clear();
            foreach (Unit other in Nearby(u.Pos, distance))
            {
                if (other != u && MotionSolid(other) && other.Layer != Layer.Air
                    && Mathf.Abs(other.Y - u.Y) <= Mathf.Max(1.6f, Mathf.Min(other.Def.Radius, u.Def.Radius)))
                    motionObstacles.Add(other);
            }
        }

        private bool MotionSurfaceClear(Unit u, Vector2 origin, Vector2 point)
        {
            if (!MotionTerrainClear(u, origin, point))
                return false;
            Vector2 segment = point - origin;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < .0001f)
                return true;
            var body = MotionReadBody(u);
            // The hull radius encloses every bearing. Only obstacles within one
            // step of that bound need a directional clearance calculation.
            float reach = body.Radius + Mathf.Sqrt(lengthSquared) + .01f;
            foreach (Unit other in motionObstacles)
            {
                Vector2 relative = other.Pos - origin;
                float range = reach + MotionRadius(other);
                if (relative.sqrMagnitude > range * range) continue;
                float radii = MotionClearance(body, MotionReadBody(other), MotionXY(relative));
                float projection = Mathf.Clamp01(Vector2.Dot(relative, segment) / lengthSquared);
                float clearance = (relative - projection * segment).sqrMagnitude;
                if (clearance < radii * radii && clearance + .001f < relative.sqrMagnitude)
                    return false;
            }
            return true;
        }

        private bool MotionTerrainClear(Unit u, Vector2 origin, Vector2 point) => Map.Pass(point, u.Layer, u.Def.Radius)
            && Map.Pass(Vector2.Lerp(origin, point, .5f), u.Layer, u.Def.Radius);

        float MotionAcceleration(Unit u) =>
            Mathf.Max(SiegeRules && u.Def.Tier == 4 ? .1f : 1f, u.Def.Accel);

        private void MotionBrake(Unit u)
        {
            if (u.Velocity.sqrMagnitude < .0001f)
                return;
            u.Velocity = Vector2.MoveTowards(u.Velocity, Vector2.zero, MotionAcceleration(u) * Dt);
            if (u.Layer == Layer.Air)
            {
                u.Pos = Map.Clamp(u.Pos + u.Velocity * Dt);
                return;
            }

            Vector2 end = u.Pos + u.Velocity * Dt;
            MotionFindObstacles(u, u.Def.Radius + 18);
            if (MotionSurfaceClear(u, u.Pos, end))
                u.Pos = end;
            else
                u.Velocity = Vector2.zero;
        }

        private static Vector2 MotionDirection(float heading)
        {
            float angle = heading * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }

        private static float MotionHeading(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        private static void MotionTurn(Unit u, Vector2 direction)
        {
            u.Facing = Mathf.MoveTowardsAngle(u.Facing, MotionHeading(direction), Mathf.Max(1, u.Def.Turn) * Dt);
        }
    }

    public sealed partial class Field
    {
        internal bool MotionOpenGround(Vector2 center, float reach, Layer layer, float radius)
        {
            if (layer != Layer.Land && layer != Layer.Amphibious && layer != Layer.Hover) return false;
            float probe = Mathf.Max(radius, .75f);
            float span = reach + probe + .01f;
            if (!Fits(center, span) || span > spacing * 3) return false;
            int x0 = (int)((center.x - span) / spacing), x1 = (int)((center.x + span) / spacing) + 1;
            int z0 = (int)((center.y - span) / spacing), z1 = (int)((center.y + span) / spacing) + 1;
            if (x0 < 0 || z0 < 0 || x1 >= samples || z1 >= samples) return false;
            float low = heights[z0 * samples + x0], high = low;
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float h = heights[z * samples + x];
                if (h < low) low = h;
                if (h > high) high = h;
            }
            return low >= -.68f && high - low <= 1.78f * probe + .24f;
        }
    }
}
