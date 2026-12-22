using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private readonly Dictionary<int, Unit> motionLoadRequests = new Dictionary<int, Unit>();
        private readonly List<Unit> motionLandings = new List<Unit>();

        private void MotionCollectPads()
        {
            aircraftBerths.Clear();
            motionPadList.Clear();
            motionPadUse.Clear();
            motionLoadRequests.Clear();
            motionLandings.Clear();
            foreach (Unit u in Units)
            {
                if (u.Hoist?.Lowering == true) motionLandings.Add(u);
                if (u.Def.Staging > 0 && u.Powered && u.Layer != Layer.Sub)
                    motionPadList.Add(u);
                if (u.Ready && u.Layer == Layer.Air && motionStates.TryGetValue(u.Id, out MotionState state) && state.Dock != 0)
                {
                    motionPadUse.TryGetValue(state.Dock, out int count);
                    motionPadUse[state.Dock] = count + 1;
                    if (state.Flight != null && state.Flight.Berth != 0)
                    {
                        aircraftBerths.TryGetValue(state.Dock, out int occupied);
                        aircraftBerths[state.Dock] = occupied | state.Flight.BerthMask;
                    }
                }
                if (u.First?.Kind != ActionKind.Load || u.Paused)
                    continue;
                Unit transport = Get(u.First.Target);
                if (transport == null || transport.First != null || !Allies(u.Owner, transport.Owner)
                    || !MotionCanCarry(transport, u) || MotionFreeSlots(transport) < Mathf.Max(1, u.Def.Slots)
                    || u.Def.Capacity > 0 && MotionCanCarry(u, transport))
                    continue;
                if (!motionLoadRequests.TryGetValue(transport.Id, out Unit previous)
                    || (u.Pos - transport.Pos).sqrMagnitude < (previous.Pos - transport.Pos).sqrMagnitude)
                    motionLoadRequests[transport.Id] = u;
            }
        }

        private bool MotionServiceAir(Unit u, MotionState state, bool idleAircraft = false)
        {
            var flight = state.Flight;
            bool needsFuel = u.Def.Fuel > 0 && u.Fuel < u.Def.Fuel * .24f;
            bool needsRepair = u.First == null && (flight == null || idleAircraft) && u.HP < u.MaxHP * .65f;
            Unit dock = Get(state.Dock);
            if (dock == null || !dock.Powered || dock.Def.Staging <= 0 || dock.Layer == Layer.Sub
                || !Allies(u.Owner, dock.Owner) || u.Cargo.Count > 0)
            {
                MotionReleasePad(state);
                dock = null;
            }
            bool parked = idleAircraft && flight.Berth != 0;
            bool scramble = flight != null && !idleAircraft && u.First == null && !needsFuel;
            if (dock != null && !parked && (scramble || MotionFuelFull(u) && u.HP >= u.MaxHP - .1f))
            {
                MotionReleasePad(state);
                dock = null;
                state.Orbit = u.Pos;
            }

            bool requestService = (needsFuel || needsRepair) && Tick % 13 == u.Id % 13;
            bool seekDeck = idleAircraft && flight.Mode == FlightMode.Cruise && Tick >= flight.NextSearch;
            if (dock == null && (requestService || seekDeck) && u.Cargo.Count == 0)
            {
                bool overWater = seekDeck && Map.Height(u.Pos) < .1f;
                float nearest = float.PositiveInfinity;
                foreach (Unit pad in motionPadList)
                {
                    motionPadUse.TryGetValue(pad.Id, out int used);
                    if (pad == u || used >= pad.Def.Staging || !Allies(u.Owner, pad.Owner) ||
                        u.Def.Staging > 0 && pad.Layer == Layer.Air)
                        continue;
                    float distance = (pad.Pos - u.Pos).sqrMagnitude;
                    if (!requestService && (AircraftBerth(u, pad) == 0 ||
                        distance > u.Def.Speed * u.Def.Speed && !(overWater && pad.Role == Role.Carrier))) continue;
                    if (distance < nearest)
                    {
                        dock = pad;
                        nearest = distance;
                    }
                }
                if (dock != null)
                {
                    state.Dock = dock.Id;
                    if (flight != null)
                    {
                        flight.Berth = AircraftBerth(u, dock);
                        if (flight.Berth != 0)
                        {
                            aircraftBerths.TryGetValue(dock.Id, out int occupied);
                            aircraftBerths[dock.Id] = occupied | flight.BerthMask;
                        }
                        flight.Enemy = 0;
                        flight.Mode = FlightMode.Approach;
                        flight.NextSearch = 0;
                    }
                    motionPadUse.TryGetValue(dock.Id, out int used);
                    motionPadUse[dock.Id] = used + 1;
                    MotionResetRoute(u, state);
                }
            }

            if (dock == null)
            {
                if (flight?.Mode != FlightMode.Parked || !idleAircraft) MotionBurnFuel(u);
                return false;
            }

            float deck = flight == null ? dock.Y + .8f : AircraftDeckHeight(u, dock);
            Vector2 parking = flight != null && flight.Berth != 0 ? AircraftDeckPoint(dock, flight.Berth) :
                Map.Clamp(dock.Pos + MotionDirection(u.Id * 137.508f) * dock.Def.Radius * .46f);
            float distanceToPad = Vector2.Distance(u.Pos, parking);
            bool plane = UsesBankedFlight(u);
            if (plane && distanceToPad <= PlaneGlideDistance(u))
                state.Landing = PlaneGlideHeight(u, deck, distanceToPad);
            else if (!plane && distanceToPad <= Mathf.Max(8, u.Def.Speed * .9f))
                state.Landing = deck;
            float capture = flight == null ? Mathf.Max(1.1f, u.Def.Radius) : .42f + dock.Velocity.magnitude * Dt;
            if (!state.Docked && distanceToPad > capture)
            {
                MotionBurnFuel(u);
                Vector2 aim = flight == null ? parking : parking + dock.Velocity * Mathf.Min(.75f, distanceToPad / Mathf.Max(1, u.Def.Speed) + Dt);
                MotionAirStep(u, aim, plane ? distanceToPad <= u.Def.Speed : state.Landing.HasValue);
                return true;
            }

            u.Pos = parking;
            u.Velocity = dock.Velocity;
            state.Docked = true;
            state.Landing = deck;
            if (flight != null)
            {
                flight.Bank = 0;
                u.Goal = parking;
                MotionTurn(u, MotionDirection(dock.Facing));
                if (Mathf.Abs(u.Y - deck) <= .1f) flight.Mode = FlightMode.Parked;
            }
            if (Mathf.Abs(u.Y - deck) < 1.1f)
            {
                u.Fuel = Mathf.Min(u.Def.Fuel, u.Fuel + Mathf.Max(8, u.Def.Fuel * .28f) * Dt);
                u.HP = Mathf.Min(u.MaxHP, u.HP + u.MaxHP * .09f * Dt);
            }
            return true;
        }

        private static bool MotionFuelFull(Unit u) => u.Def.Fuel <= 0 || u.Fuel >= u.Def.Fuel - .05f;

        private static void MotionBurnFuel(Unit u)
        {
            if (u.Def.Fuel > 0)
                u.Fuel = Mathf.Max(0, u.Fuel - Dt);
        }

        private void MotionReleasePad(MotionState state)
        {
            if (state.Dock == 0)
                return;
            if (motionPadUse.TryGetValue(state.Dock, out int used))
                motionPadUse[state.Dock] = Mathf.Max(0, used - 1);
            if (state.Flight != null)
            {
                var flight = state.Flight;
                if (flight.Berth != 0 && aircraftBerths.TryGetValue(state.Dock, out int occupied))
                    aircraftBerths[state.Dock] = occupied & ~flight.BerthMask;
                flight.Berth = 0;
                flight.Mode = FlightMode.Launch;
                flight.NextSearch = 0;
            }
            state.Dock = 0;
            state.Docked = false;
        }

        private void MotionOrbit(Unit u, MotionState state)
        {
            Vector2 radial = u.Pos - state.Orbit;
            float radius = Mathf.Max(4, u.Def.Speed / Mathf.Max(.45f, u.Def.Turn * Mathf.Deg2Rad) * 1.5f);
            Vector2 target;
            if (radial.sqrMagnitude < 1)
                target = u.Pos + MotionDirection(u.Facing) * radius;
            else
            {
                Vector2 unitNormal = radial.normalized;
                Vector2 tangent = new Vector2(unitNormal.y, -unitNormal.x);
                target = state.Orbit + (unitNormal * .62f + tangent * .78f) * radius;
            }
            MotionAirStep(u, target, false);
        }

        private float MotionCruise(Unit u, float throttle = 1) =>
            TravelSpeed(u) * (u.Def.Fuel > 0 && u.Fuel <= 0 ? Mathf.Min(.48f, throttle) : throttle);

        private static float MotionCruiseHeight(Unit u) => u.Def.Fuel > 0 && u.Fuel <= 0
            ? Mathf.Max(2.5f, u.Def.Altitude * .42f) : Mathf.Max(3, u.Def.Altitude);

        private void MotionAirStep(Unit u, Vector2 target, bool landing, float throttle = 1)
        {
            target = Map.Clamp(target);
            Vector2 delta = target - u.Pos;
            if (delta.sqrMagnitude < .0001f)
            {
                if (landing)
                    u.Velocity = Vector2.zero;
                else
                    delta = MotionDirection(u.Facing);
            }
            if (delta.sqrMagnitude < .0001f)
                return;

            float cruise = MotionCruise(u, throttle);
            if (UsesBankedFlight(u))
            {
                float settle = u.Def.Speed * .1f;
                if (!landing || delta.sqrMagnitude > settle * settle || u.Velocity.magnitude > u.Def.Speed * .35f)
                {
                    PlaneStep(u, delta, cruise, landing);
                    return;
                }
                motionStates[u.Id].Flight.Bank = 0;
            }
            if (landing)
            {
                float limit = Mathf.Sqrt(2 * Mathf.Max(1, u.Def.Accel) * delta.magnitude);
                cruise = Mathf.Min(cruise * .7f, limit);
                MotionTurn(u, delta);
                Vector2 desired = delta.normalized * cruise;
                u.Velocity = Vector2.MoveTowards(u.Velocity, desired, Mathf.Max(1, u.Def.Accel) * Dt);
                if (u.Velocity.magnitude * Dt > delta.magnitude)
                    u.Velocity = delta / Dt;
                u.Pos = Map.Clamp(u.Pos + u.Velocity * Dt);
                return;
            }

            float boundaryMargin = cruise / Mathf.Max(.45f, u.Def.Turn * Mathf.Deg2Rad);
            if (u.Pos.x < boundaryMargin || u.Pos.y < boundaryMargin
                || u.Pos.x > Size - boundaryMargin || u.Pos.y > Size - boundaryMargin)
            {
                Vector2 inward = new Vector2(Size * .5f, Size * .5f) - u.Pos;
                Vector2 heading = MotionDirection(u.Facing);
                if (Vector2.Dot(inward.normalized, heading) < .12f)
                    delta = inward;
            }
            MotionTurn(u, delta);
            MotionAirAdvance(u, cruise);
        }

        private void MotionAirAdvance(Unit u, float cruise)
        {
            float speed = Mathf.MoveTowards(u.Velocity.magnitude, cruise, Mathf.Max(2, u.Def.Accel) * Dt);
            Vector2 next = Map.Clamp(u.Pos + MotionDirection(u.Facing) * speed * Dt);
            u.Velocity = (next - u.Pos) / Dt;
            u.Pos = next;
        }

        private static float MotionSubDepth(float terrain) =>
            Mathf.Min(-.35f, Mathf.Max(terrain + .35f, -3.4f));

        private float MotionSurfaceHeight(Unit u, Vector2 position) =>
            u.Layer == Layer.Sub ? MotionSubDepth(Map.Height(position)) : CombatAltitude(u, position);

        private void MotionHeight(Unit u, MotionState state)
        {
            float terrain = Map.Height(u.Pos);
            switch (u.Layer)
            {
                case Layer.Air:
                    float height = MotionCruiseHeight(u);
                    float cruise = Mathf.Max(0, terrain) + height;
                    if (UsesBankedFlight(u) && !state.Landing.HasValue)
                    {
                        float ahead = Map.Height(u.Pos + u.Velocity * .75f);
                        cruise = Mathf.Max(cruise, ahead + height * .8f);
                    }
                    if (u.Def.Id == "3.strike2" && state?.Run != null && state.Run.Course != Vector2.zero)
                    {
                        float ahead = Vector2.Dot(state.Run.Crossing - u.Pos, state.Run.Course);
                        float dive = 1 - Mathf.Clamp01(Mathf.Abs(ahead) / (1.8f * u.Def.Speed));
                        cruise -= dive * Mathf.Max(0, height - 4);
                    }
                    float altitude = state?.Landing ?? cruise;
                    float clearance = state?.Landing != null ? Mathf.Min(.3f, .32f * u.Def.Radius) : .3f;
                    float verticalSpeed = Mathf.Max(4, u.Def.Speed * .36f);
                    if (UsesCargoHoist(u) && (u.Cargo.Count > 0 || state?.Landing != null && state.Dock == 0))
                    {
                        if (u.Cargo.Count > 0) altitude = Mathf.Max(altitude, HoverHeight(u));
                        verticalSpeed = Mathf.Min(verticalSpeed, Mathf.Sqrt(12 * Mathf.Abs(altitude - u.Y)));
                    }
                    u.Y = Mathf.Max(terrain + clearance, Mathf.MoveTowards(u.Y, altitude, verticalSpeed * Dt));
                    break;
                case Layer.Naval:
                    u.Y = Mathf.MoveTowards(u.Y, .4f, 1.7f * Dt);
                    break;
                case Layer.Sub:
                    u.Y = Mathf.MoveTowards(u.Y, MotionSubDepth(terrain), 1.7f * Dt);
                    break;
                case Layer.Hover:
                    u.Y = Mathf.Max(0, terrain) + u.Def.HoverClearance;
                    break;
                default:
                    u.Y = terrain;
                    break;
            }
        }

        public bool CanCarry(Unit transport, Unit passenger) =>
            transport != null && passenger != null && Allies(transport.Owner, passenger.Owner)
            && MotionCanCarry(transport, passenger) && MotionFreeSlots(transport) >= Mathf.Max(1, passenger.Def.Slots);

        private bool MotionCanCarry(Unit transport, Unit passenger)
        {
            if (transport == passenger || !transport.Ready || !passenger.Ready || transport.Def.Capacity <= 0
                || passenger.Def.Building || passenger.Def.Speed <= 0 || passenger.Cargo.Count != 0
                || passenger.Layer == Layer.Air || passenger.Layer == Layer.Naval || passenger.Layer == Layer.Sub)
                return false;
            if (passenger.Role == Role.Commander
                && (transport.Role != Role.Transport || transport.Layer != Layer.Air || transport.Def.Tier < 2))
                return false;
            int size = Mathf.Max(1, passenger.Def.Slots);
            if (size > transport.Def.Capacity ||
                transport.Def.MaxPassengerSlots > 0 && size > transport.Def.MaxPassengerSlots) return false;
            return transport.Def.Id switch
            {
                "0.frigate1" => passenger.Role == Role.Engineer && passenger.Def.Tier == 1,
                "0.tank2" => passenger.Def.Tier == 1 && passenger.Def.Slots == 1,
                "1.heavy3" => passenger.Def.Id == "1.tank1",
                _ => true
            };
        }

        private static float MotionBoardingRange(Unit transport, Unit passenger) =>
            transport.Layer == Layer.Naval ? 10 : transport.Def.Radius + passenger.Def.Radius + 2.2f;

        private int MotionFreeSlots(Unit transport)
        {
            int free = transport.Def.Capacity;
            foreach (int id in transport.Cargo)
            {
                Unit passenger = Get(id);
                if (passenger != null && passenger.Carrier == transport.Id)
                    free -= Mathf.Max(1, passenger.Def.Slots);
            }
            return free;
        }

        private bool MotionLoad(Unit actor, MotionState state, Order order)
        {
            Unit target = Get(order.Target);
            if (target == null || !Allies(actor.Owner, target.Owner))
                return MotionPop(actor);
            Unit transport = actor.Def.Capacity > 0 ? actor : target;
            if (transport == actor && target.Def.Capacity > 0 && !MotionCanCarry(actor, target))
                transport = target;
            Unit passenger = transport == actor ? target : actor;
            if (!MotionCanCarry(transport, passenger) || MotionFreeSlots(transport) < Mathf.Max(1, passenger.Def.Slots))
                return MotionPop(actor);

            if (transport == actor && UsesCargoHoist(transport))
            {
                if (ApproachLift(transport, state, passenger.Pos, passenger)) return true;
            }
            else
            {
                float distance = Vector2.Distance(transport.Pos, passenger.Pos);
                float boarding = MotionBoardingRange(transport, passenger);
                if (transport == actor && transport.Layer == Layer.Air && distance <= boarding + 4)
                    state.Landing = MotionDropHeight(transport.Pos);
                if (distance > boarding)
                    return MotionTravel(actor, state, target.Pos, boarding - .2f);
                // MotionMeetPassenger lets the pilot line up before hooking the requesting unit.
                if (UsesCargoHoist(transport)) return false;
            }
            if (!MotionGroundAccess(transport, passenger))
                return false;

            MotionBoard(transport, passenger);
            if (transport == actor)
                return MotionPop(actor);
            return false;
        }

        private bool MotionMeetPassenger(Unit transport, MotionState state, Unit passenger)
        {
            if (!MotionCanCarry(transport, passenger) || passenger.First?.Kind != ActionKind.Load
                || passenger.First.Target != transport.Id || MotionFreeSlots(transport) < Mathf.Max(1, passenger.Def.Slots))
                return false;

            if (UsesCargoHoist(transport))
            {
                if (ApproachLift(transport, state, passenger.Pos, passenger)) return true;
            }
            else
            {
                float boarding = MotionBoardingRange(transport, passenger);
                if (transport.Layer == Layer.Air && (transport.Pos - passenger.Pos).sqrMagnitude < (boarding + 4) * (boarding + 4))
                    state.Landing = MotionDropHeight(transport.Pos);
                if (MotionTravel(transport, state, passenger.Pos, boarding))
                    return true;
            }
            if (MotionGroundAccess(transport, passenger))
                MotionBoard(transport, passenger);
            return false;
        }

        private void MotionBoard(Unit transport, Unit passenger)
        {
            passenger.Launch = null;
            if (passenger.First?.Kind == ActionKind.Load && passenger.First.Target == transport.Id)
                passenger.Orders.RemoveAt(0);
            else if (transport.Def.Id == "0.mobileshield2" && passenger.Owner == transport.Owner)
                passenger.Orders.Clear();
            if (UsesCargoHoist(transport))
            {
                int delay = 0;
                foreach (int id in transport.Cargo)
                    if (Get(id)?.Hoist != null) delay += 2;
                passenger.Hoist = new CargoHoist(Tick + delay, passenger.Pos, passenger.Facing, false);
            }
            transport.Cargo.Add(passenger.Id);
            passenger.Carrier = transport.Id;
            passenger.Velocity = Vector2.zero;
            passenger.Pos = transport.Pos;
            passenger.Y = transport.Y;
            passenger.Route.Clear();
        }

        private bool MotionUnloadOrder(Unit transport, MotionState state, Order order)
        {
            if (transport.Def.Capacity <= 0 || transport.Cargo.Count == 0)
                return MotionPop(transport);
            if (MotionTouchdownTravel(transport, state, order.Pos))
                return true;
            if (MotionGroundAccess(transport) && Tick >= state.ArrivalRetry)
            {
                bool unloaded = MotionDeployCargo(transport, state, order.Pos, false);
                if (unloaded && transport.Cargo.Count == 0)
                    return MotionPop(transport);
                state.ArrivalRetry = Tick + 10;
            }
            return false;
        }

        private bool MotionFerry(Unit transport, MotionState state, Order order)
        {
            if (transport.Def.Capacity <= 0)
                return MotionPop(transport);
            Vector2 pickup = order.Origin == Vector2.zero ? state.Origin : Map.Clamp(order.Origin);

            if (state.Ferry == FerryLeg.Deliver)
            {
                if (MotionTouchdownTravel(transport, state, order.Pos))
                    return true;
                if (MotionGroundAccess(transport) && Tick >= state.ArrivalRetry)
                {
                    MotionDeployCargo(transport, state, order.Pos, true);
                    state.ArrivalRetry = Tick + 10;
                }
                if (transport.Cargo.Count == 0)
                    state.Ferry = FerryLeg.Collect;
                return false;
            }

            bool precise = transport.Layer != Layer.Air && Map.Pass(pickup, transport.Layer, transport.Def.Radius);
            if (precise ? MotionTravel(transport, state, pickup, 1) : MotionTouchdownTravel(transport, state, pickup))
                return true;
            if (!MotionGroundAccess(transport) || Tick < state.ArrivalRetry)
                return false;
            state.ArrivalRetry = Tick + 5;
            int free = MotionFreeSlots(transport);
            while (free > 0)
            {
                Unit best = null;
                float nearest = float.PositiveInfinity;
                foreach (Unit passenger in Near(pickup, Mathf.Max(10, transport.Def.Radius + 4)))
                {
                    bool requested = passenger.First?.Kind == ActionKind.Load && passenger.First.Target == transport.Id;
                    if (state.Delivered.Contains(passenger.Id) || !MotionCanCarry(transport, passenger)
                        || passenger.Owner != transport.Owner || Mathf.Max(1, passenger.Def.Slots) > free
                        || (!requested && (passenger.First != null || passenger.Role == Role.Commander)))
                        continue;
                    float d = (transport.Pos - passenger.Pos).sqrMagnitude;
                    if (transport.Layer != Layer.Air && d > 100) continue;
                    if (d < nearest || (d == nearest && best != null && passenger.Id < best.Id))
                    {
                        best = passenger;
                        nearest = d;
                    }
                }
                if (best == null)
                    break;
                MotionBoard(transport, best);
                free -= Mathf.Max(1, best.Def.Slots);
            }
            if (transport.Cargo.Count > 0)
                state.Ferry = FerryLeg.Deliver;
            return false;
        }

        private float MotionDropHeight(Vector2 position) => Mathf.Max(0, Map.Height(position)) + 1.4f;

        private bool MotionGroundAccess(Unit transport, Unit pickup = null) => UsesCargoHoist(transport)
            ? Mathf.Abs(transport.Y - HoverHeight(transport, pickup)) < .12f && transport.Velocity.sqrMagnitude < .16f
            : transport.Layer != Layer.Air || transport.Y < MotionDropHeight(transport.Pos) + 1.8f;

        private bool MotionTouchdownTravel(Unit transport, MotionState state, Vector2 point)
        {
            if (transport.Layer != Layer.Air)
                return MotionTravel(transport, state, point, transport.Layer == Layer.Naval ? 9 : 4);
            if (UsesCargoHoist(transport)) return ApproachLift(transport, state, point);
            float approach = Mathf.Max(10, transport.Def.Speed);
            if (transport.Layer == Layer.Air && (transport.Pos - point).sqrMagnitude <= approach * approach)
                state.Landing = MotionDropHeight(transport.Pos);
            return MotionTravel(transport, state, point, Mathf.Max(2, transport.Def.Radius * .7f));
        }

        private bool MotionDeployCargo(Unit transport, MotionState state, Vector2 goal, bool ferry)
        {
            bool placed = false;
            bool hoist = UsesCargoHoist(transport);
            var layout = hoist ? new SlingLayout(this, transport) : default;
            for (int i = 0; i < transport.Cargo.Count;)
            {
                Unit passenger = Get(transport.Cargo[i]);
                if (passenger == null || passenger.Carrier != transport.Id)
                {
                    transport.Cargo.RemoveAt(i);
                    continue;
                }

                Vector2 aim = goal;
                if (hoist)
                {
                    Vector2 offset = layout.Station(i);
                    aim += MotionDirection(transport.Facing) * offset.y + MotionDirection(transport.Facing + 90) * offset.x;
                }
                if (!MotionFindDrop(passenger, transport, aim, out Vector2 point))
                {
                    i++;
                    continue;
                }

                if (hoist)
                {
                    passenger.Hoist = new CargoHoist(Tick + i * 2, point, transport.Facing, true);
                    motionLandings.Add(passenger);
                    i++;
                }
                else ReleasePassenger(transport, state, passenger, i, point, ferry);
                placed = true;
            }
            return placed;
        }

        private void ReleasePassenger(Unit transport, MotionState state, Unit passenger, int i, Vector2 point, bool ferry)
        {
            transport.Cargo.RemoveAt(i);
            passenger.Carrier = 0;
            passenger.Pos = point;
            passenger.Prev = point;
            passenger.Y = passenger.Layer == Layer.Hover ? Mathf.Max(0, Map.Height(point)) + passenger.Def.HoverClearance : Map.Height(point);
            passenger.PrevHeight = passenger.Y;
            passenger.PrevVelocity = passenger.Velocity;
            passenger.Facing = passenger.PrevFacing = transport.Facing;
            passenger.Route.Clear();
            passenger.NextPath = 0;
            motionLandings.Add(passenger);
            if (motionStates.TryGetValue(passenger.Id, out MotionState passengerState))
                MotionResetRoute(passenger, passengerState);
            if (ferry)
                state.Delivered.Add(passenger.Id);
        }

        private bool MotionFindDrop(Unit passenger, Unit transport, Vector2 goal, out Vector2 point, bool exact = false)
        {
            Vector2 center = Map.Clamp(goal);
            float step = Mathf.Max(2.2f, passenger.Def.Radius * 1.6f);
            float span = Mathf.Max(12, transport.Def.Radius + 7);
            motionObstacles.Clear();
            foreach (Unit other in Near(center, span + 18))
            {
                if (other != passenger && other != transport && other.Carrier == 0 && other.Layer != Layer.Air
                    && !other.Dead && (!other.Def.Debris || other.Role == Role.Rock))
                    motionObstacles.Add(other);
            }
            foreach (Unit other in motionLandings)
                if (other != passenger && ((other.Hoist?.Site ?? other.Pos) - center).sqrMagnitude <= (span + 18) * (span + 18))
                    motionObstacles.Add(other);
            for (float radius = 0; radius <= (exact ? 0 : span); radius += step)
            {
                int samples = radius <= 0 ? 1 : Mathf.CeilToInt(radius * 5 / step);
                for (int i = 0; i < samples; i++)
                {
                    Vector2 probe = center + MotionDirection(i * 360f / samples + transport.Facing) * radius;
                    if (!Map.Pass(probe, passenger.Layer, passenger.Def.Radius))
                        continue;
                    if (transport.Layer != Layer.Air)
                    {
                        float separation = transport.Def.Radius + passenger.Def.Radius + .15f;
                        float distance = (probe - transport.Pos).sqrMagnitude;
                        if (distance < separation * separation || distance > 100) continue;
                        if (transport.Layer == Layer.Land && !MotionTerrainClear(transport, transport.Pos, probe))
                            continue;
                    }
                    bool clear = true;
                    foreach (Unit other in motionObstacles)
                    {
                        float radii = passenger.Def.Radius + other.Def.Radius + .15f;
                        if ((probe - (other.Hoist?.Site ?? other.Pos)).sqrMagnitude < radii * radii)
                        {
                            clear = false;
                            break;
                        }
                    }
                    if (clear)
                    {
                        point = probe;
                        motionObstacles.Clear();
                        return true;
                    }
                }
            }

            point = center;
            motionObstacles.Clear();
            return false;
        }

        private void MotionSyncCargo()
        {
            for (int unitIndex = 0, count = Units.Count; unitIndex < count; unitIndex++)
            {
                Unit transport = Units[unitIndex];
                if (transport.Dead)
                    continue;
                if (transport.Carrier != 0 && Get(transport.Carrier) == null)
                {
                    Kill(transport);
                    continue;
                }
                for (int i = transport.Cargo.Count - 1; i >= 0; i--)
                {
                    Unit passenger = Get(transport.Cargo[i]);
                    if (passenger == null || passenger.Carrier != transport.Id)
                        transport.Cargo.RemoveAt(i);
                    else
                    {
                        passenger.Pos = transport.Pos;
                        passenger.Y = transport.Y;
                        passenger.Velocity = transport.Velocity;
                    }
                }
            }
        }
    }
}
