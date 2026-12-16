using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        internal enum FlightMode { Cruise, Pursue, Extend, Search, Approach, Parked, Launch }

        private const int WholeDeck = 4;

        private sealed class FlightState
        {
            public FlightState Copy() => (FlightState)MemberwiseClone();
            public FlightMode Mode;
            public int Enemy, Until, NextSearch, Berth, Turning, RememberUntil;
            public int BerthMask => Berth == WholeDeck ? 0b1110 : 1 << Berth;
            public Vector2 Exit, Site, LastContact;
            public float GroundY, Bank;
        }

        private readonly Dictionary<int, int> aircraftBerths = new Dictionary<int, int>();

        private bool UsesFlightState(Unit u) => u.Role == Role.Fighter || landIdleAircraft && u.Layer == Layer.Air;
        internal bool UsesBankedFlight(Unit u) => bankedFlight && u.Def.FixedWing;
        internal float PlaneBank(Unit u) => motionStates.TryGetValue(u.Id, out var state) ? state.Flight?.Bank ?? 0 : 0;

        internal FlightMode FlightPhase(Unit u) => UsesFlightState(u) &&
            motionStates.TryGetValue(u.Id, out var state) && state.Flight != null ? state.Flight.Mode : FlightMode.Cruise;

        internal bool AircraftGrounded(Unit u) => FlightPhase(u) == FlightMode.Parked;

        internal bool AircraftLanding(Unit u) => motionStates.TryGetValue(u.Id, out var state) && state.Landing.HasValue &&
            (state.Flight?.Mode == FlightMode.Approach || UsesBankedFlight(u) && state.Flight?.Mode == FlightMode.Cruise);

        private void PlaneStep(Unit u, Vector2 delta, float cruise, bool landing)
        {
            FlightState flight = motionStates[u.Id].Flight;
            float speed = u.Velocity.magnitude;
            float distance = delta.magnitude;
            float turn = Mathf.Max(1, u.Def.Turn);
            float radius = u.Def.Speed / (turn * Mathf.Deg2Rad);
            float accel = Mathf.Max(2, u.Def.Accel);
            Vector2 forward = MotionDirection(u.Facing);
            float alignment = Vector2.Dot(forward, delta) / distance;
            float rollTime = u.Role == Role.Fighter ? .3f : .45f;

            // Leave space for the bank to build before reaching the map edge. An
            // order aimed at the edge can still fly straight in and slow down.
            float turnRate = turn * Mathf.Min(1, .86f * u.Def.Speed / Mathf.Max(1, speed));
            float margin = speed / (turnRate * Mathf.Deg2Rad) + speed * rollTime;
            if (!landing && !CombatOnMap(u.Pos + forward * margin))
            {
                if (alignment < .7f)
                    delta = Vector2.one * (Size * .5f) - u.Pos;
                else
                    cruise = Mathf.Min(cruise, Mathf.Sqrt(2 * accel * distance));
            }

            float error = Mathf.DeltaAngle(u.Facing, MotionHeading(delta));
            // Bank is the signed fraction of available lateral acceleration.
            // Roll on and off over several ticks, then turn at a rate set by airspeed.
            float demand = Mathf.Clamp(error / (turnRate * rollTime), -1, 1);
            flight.Bank = Mathf.MoveTowards(flight.Bank, demand, Dt / rollTime);
            float yaw = flight.Bank * turnRate * Dt;
            if (yaw * error >= 0 && Mathf.Abs(yaw) > Mathf.Abs(error)) yaw = error;
            u.Facing = Mathf.Repeat(u.Facing + yaw, 360);

            // Trade speed for a tighter turn, especially if a new waypoint lies
            // inside the normal turning circle. Keep moving through the reversal.
            float load = Mathf.Abs(flight.Bank);
            float tight = Mathf.Clamp01(1.5f - distance / radius);
            cruise = Mathf.Min(cruise, u.Def.Speed * (1 - load * (.07f + .5f * tight)));
            if (landing)
            {
                // Allow for one step of travel before the next braking decision.
                float halfStep = .5f * accel * Dt;
                float stop = Mathf.Sqrt(2 * accel * distance + halfStep * halfStep) - halfStep;
                float approach = Mathf.Min(cruise * .7f, stop);
                cruise = approach * Mathf.Lerp(.3f, 1, Mathf.Clamp01(alignment));
            }
            MotionAirAdvance(u, cruise);
        }

        // Service, landing and takeoff take precedence over navigation for every aircraft.
        private bool PrepareFlight(Unit u, MotionState state, bool idle)
        {
            var flight = state.Flight;
            if (MotionServiceAir(u, state, idle))
            {
                flight.Enemy = 0;
                if (idle) state.Origin = u.Pos;
                return true;
            }

            if (idle)
            {
                if (flight.Mode != FlightMode.Approach && flight.Mode != FlightMode.Parked)
                    flight.Mode = FlightMode.Cruise;
                flight.Enemy = 0;
                AircraftLand(u, state);
                if (flight.Mode == FlightMode.Parked) state.Origin = u.Pos;
                return true;
            }

            flight.NextSearch = 0;
            if (flight.Mode == FlightMode.Parked || flight.Mode == FlightMode.Approach)
                flight.Mode = FlightMode.Launch;
            if (flight.Mode == FlightMode.Launch)
            {
                flight.Bank = 0;
                if (u.Y < Mathf.Max(0, Map.Height(u.Pos)) + 2)
                {
                    // Accelerate down the departure heading before banking.
                    if (UsesBankedFlight(u)) MotionAirAdvance(u, MotionCruise(u));
                    else MotionBrake(u);
                    return true;
                }
                flight.Mode = FlightMode.Cruise;
            }
            return false;
        }

        private void FighterStep(Unit u, MotionState state)
        {
            var flight = state.Flight;
            Unit enemy = FighterEnemy(u, state);
            bool search = enemy == null && FighterSearch(u, flight);
            if (PrepareFlight(u, state, enemy == null && !search && u.First == null)) return;
            if (enemy != null)
            {
                if (u.First?.Target == enemy.Id) u.First.Pos = enemy.Pos;
                FighterPursue(u, state, enemy);
                return;
            }

            if (search)
            {
                flight.Mode = FlightMode.Search;
                u.Goal = flight.LastContact;
                MotionAirStep(u, u.Goal, false, .56f);
                return;
            }

            flight.Mode = FlightMode.Cruise;
            flight.Enemy = 0;
            if (!u.Paused && MotionOrder(u, state, u.First)) return;
            if (u.First == null) MotionBrake(u);
            else MotionOrbit(u, state);
        }

        private int AircraftBerth(Unit u, Unit dock)
        {
            aircraftBerths.TryGetValue(dock.Id, out int occupied);
            int slots = dock.Role == Role.Carrier || dock.Role == Role.FlyingCarrier ? 3 : 1;
            if (landIdleAircraft)
            {
                if (u.Def.Radius > dock.Def.Radius) return 0;
                // Large airframes need the center berth and both adjacent spaces.
                if (slots == 3 && MotionRadius(u) * 2 > dock.Def.Radius * .94f)
                    return occupied == 0 ? WholeDeck : 0;
            }
            for (int slot = 1; slot <= slots; ++slot)
                if ((occupied & (1 << slot)) == 0) return slot;
            return 0;
        }

        private static float AircraftDeckHeight(Unit u, Unit dock) => AircraftDeckHeight(u.Def, dock);

        private static float AircraftDeckHeight(Spec aircraft, Unit dock)
        {
            return dock.Y + dock.Def.Radius * AircraftDeckLevel(dock.Def) + aircraft.Radius * .32f;
        }

        internal static float AircraftDeckLevel(Spec dock) => dock.Role switch
        {
            Role.Carrier => dock.Tier == 4 ? .298f : .305f,
            Role.FlyingCarrier => .261f,
            _ => dock.Tier == 1 ? .213f : .248f
        };

        internal static float AircraftDeckSide(Spec dock) =>
            dock.Role != Role.Carrier ? 0 : dock.Tier == 4 ? -.32f : -.08f;

        private Vector2 AircraftDeckPoint(Unit dock, int berth)
        {
            if (dock.Role == Role.Staging) return dock.Pos;
            float along = berth == 2 ? -.94f : berth == 3 ? .94f : 0;
            return Map.Clamp(dock.Pos + dock.Def.Radius *
                (MotionDirection(dock.Facing) * along + MotionDirection(dock.Facing + 90) * AircraftDeckSide(dock.Def)));
        }
    }
}
