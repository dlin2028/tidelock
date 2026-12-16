using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        internal enum FighterMode { Cruise, Pursue, Extend, Search, Approach, Parked, Launch }

        private sealed class FighterState
        {
            public FighterMode Mode;
            public int Enemy, Until, NextSearch, Berth, Turning, RememberUntil;
            public Vector2 Exit, Site, LastContact;
            public float GroundY;
        }

        private readonly Dictionary<int, int> fighterBerths = new Dictionary<int, int>();

        internal FighterMode FighterPhase(Unit u) => u.Role == Role.Fighter &&
            motionStates.TryGetValue(u.Id, out var state) && state.Flight != null ? state.Flight.Mode : FighterMode.Cruise;

        internal bool FighterGrounded(Unit u) => FighterPhase(u) == FighterMode.Parked;

        internal bool FighterLanding(Unit u) => motionStates.TryGetValue(u.Id, out var state) &&
            state.Flight?.Mode == FighterMode.Approach && state.Landing.HasValue;

        private void FighterStep(Unit u, MotionState state)
        {
            var flight = state.Flight;
            Unit enemy = FighterEnemy(u, state);
            bool search = enemy == null && FighterSearch(u, flight);
            bool idle = enemy == null && !search && u.First == null;
            if (MotionServiceAir(u, state, idle))
            {
                flight.Enemy = 0;
                if (idle) state.Origin = u.Pos;
                return;
            }

            if (idle)
            {
                if (flight.Mode != FighterMode.Approach && flight.Mode != FighterMode.Parked)
                    flight.Mode = FighterMode.Cruise;
                flight.Enemy = 0;
                FighterLand(u, state);
                if (flight.Mode == FighterMode.Parked) state.Origin = u.Pos;
                return;
            }

            flight.NextSearch = 0;
            if (flight.Mode == FighterMode.Parked || flight.Mode == FighterMode.Approach)
                flight.Mode = FighterMode.Launch;
            if (flight.Mode == FighterMode.Launch)
            {
                if (u.Y < Mathf.Max(0, Map.Height(u.Pos)) + 2)
                {
                    MotionBrake(u);
                    return;
                }
                flight.Mode = FighterMode.Cruise;
            }
            if (enemy != null)
            {
                if (u.First?.Target == enemy.Id) u.First.Pos = enemy.Pos;
                FighterPursue(u, state, enemy);
                return;
            }

            if (search)
            {
                flight.Mode = FighterMode.Search;
                u.Goal = flight.LastContact;
                MotionAirStep(u, u.Goal, false, .56f);
                return;
            }

            flight.Mode = FighterMode.Cruise;
            flight.Enemy = 0;
            if (!u.Paused && MotionOrder(u, state, u.First)) return;
            if (u.First == null) MotionBrake(u);
            else MotionOrbit(u, state);
        }

        private int FighterBerth(Unit dock)
        {
            fighterBerths.TryGetValue(dock.Id, out int occupied);
            int slots = dock.Role == Role.Carrier || dock.Role == Role.FlyingCarrier ? 3 : 1;
            for (int slot = 1; slot <= slots; ++slot)
                if ((occupied & (1 << slot)) == 0) return slot;
            return 0;
        }

        private static float FighterDeckHeight(Unit u, Unit dock)
        {
            float deck = dock.Role switch
            {
                Role.Carrier => dock.Def.Tier == 4 ? .298f : .305f,
                Role.FlyingCarrier => .261f,
                _ => dock.Def.Tier == 1 ? .213f : .248f
            };
            return dock.Y + dock.Def.Radius * deck + u.Def.Radius * .32f;
        }

        private Vector2 FighterDeckPoint(Unit dock, int berth)
        {
            if (dock.Role == Role.Staging) return dock.Pos;
            float along = berth == 2 ? -.94f : berth == 3 ? .94f : 0;
            float side = dock.Role != Role.Carrier ? 0 : dock.Def.Tier == 4 ? -.32f : -.08f;
            return Map.Clamp(dock.Pos + dock.Def.Radius *
                (MotionDirection(dock.Facing) * along + MotionDirection(dock.Facing + 90) * side));
        }
    }
}
