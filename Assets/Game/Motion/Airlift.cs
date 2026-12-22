using UnityEngine;

namespace Tide
{
    // Immutable so a prepared movement tick can safely share the current stroke.
    internal sealed class CargoHoist
    {
        internal const int Ticks = 14;
        internal readonly int Start;
        internal readonly Vector2 Site;
        internal readonly float Facing;
        internal readonly bool Lowering;

        internal CargoHoist(int start, Vector2 site, float facing, bool lowering)
        {
            Start = start;
            Site = site;
            Facing = facing;
            Lowering = lowering;
        }

        // Run the same cable and load motion backwards for delivery and interrupted drops.
        internal float Stroke(float tick) => Mathf.Clamp01(Lowering ? 1 - (tick - Start) / Ticks : (tick - Start) / Ticks);
    }

    // The pilot aims each drop under its sling, then searches nearby if that spot is occupied.
    internal readonly struct SlingLayout
    {
        readonly int count, columns, rows;
        readonly float spacing;

        internal SlingLayout(World world, Unit lift)
        {
            count = lift.Cargo.Count;
            columns = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(count)));
            rows = (count + columns - 1) / columns;
            spacing = 0;
            foreach (int id in lift.Cargo)
                if (world.Get(id) is Unit passenger)
                    spacing = Mathf.Max(spacing, passenger.Def.Radius * (passenger.Role == Role.Commander ? 2.85f : 2.35f));
        }

        internal Vector2 Station(int index)
        {
            int row = index / columns;
            int across = Mathf.Min(columns, count - row * columns);
            return new Vector2(index % columns - (across - 1) * .5f, (rows - 1) * .5f - row) * spacing;
        }
    }

    public partial class World
    {
        private bool UsesCargoHoist(Unit lift) => lift.Layer == Layer.Air && lift.Def.Capacity > 0;

        // Conservative hull envelopes in simulation units. Headless replays have no meshes.
        private static float CargoHeight(Unit passenger) => passenger.Def.Radius * (passenger.Role switch
        {
            Role.Commander => 3.65f,
            Role.Walker => 2.95f,
            _ => 1.35f
        });

        private float HoverHeight(Unit lift, Unit pickup = null)
        {
            float tallest = pickup == null ? 0 : CargoHeight(pickup);
            foreach (int id in lift.Cargo)
                if (Get(id) is Unit load) tallest = Mathf.Max(tallest, CargoHeight(load));
            float clearance = Mathf.Max(2.5f + 1.45f * lift.Def.Radius, tallest + 1.8f + .72f * lift.Def.Radius);
            return Mathf.Max(0, Map.Height(lift.Pos)) + clearance;
        }

        private bool ApproachLift(Unit lift, MotionState state, Vector2 point, Unit pickup = null)
        {
            float approach = Mathf.Max(10, lift.Def.Speed * 1.45f);
            // Slow heavy carriers early enough to hover over the drop point.
            if (Simulation67)
                approach = Mathf.Max(approach, lift.Velocity.sqrMagnitude / (2 * Mathf.Max(1, lift.Def.Accel)) + lift.Def.Radius);
            if ((point - lift.Pos).sqrMagnitude <= approach * approach)
                state.Landing = HoverHeight(lift, pickup);
            return MotionTravel(lift, state, point, Mathf.Max(.65f, lift.Def.Radius * .45f));
        }

        // Keep the load attached until its feet are down and the cables have cleared.
        private bool UpdateHoists(Unit lift, MotionState state, bool orderChanged)
        {
            bool busy = false;
            for (int i = lift.Cargo.Count - 1; i >= 0; i--)
            {
                Unit passenger = Get(lift.Cargo[i]);
                if (passenger?.Hoist is not CargoHoist hoist) continue;
                int elapsed = Tick - hoist.Start;
                if (hoist.Lowering && (orderChanged || lift.Paused))
                {
                    // Reverse at the current cable length. Later stations may not have started yet.
                    passenger.Hoist = elapsed <= 0 ? null : new CargoHoist(Tick - CargoHoist.Ticks + elapsed,
                        hoist.Site, hoist.Facing, false);
                    busy |= elapsed > 0;
                    continue;
                }
                if (elapsed < CargoHoist.Ticks)
                {
                    busy = true;
                    continue;
                }
                passenger.Hoist = null;
                if (!hoist.Lowering) continue;
                // A unit may have driven into the landing zone while the line paid out.
                if (!MotionFindDrop(passenger, lift, hoist.Site, out _, exact: true))
                {
                    passenger.Hoist = new CargoHoist(Tick, hoist.Site, hoist.Facing, false);
                    busy = true;
                    continue;
                }
                ReleasePassenger(lift, state, passenger, i, hoist.Site, lift.First.Kind == ActionKind.Ferry);
            }
            if (!busy && (lift.Cargo.Count == 0 || !AircraftIdle(lift, state))) return false;
            state.Landing = HoverHeight(lift);
            MotionBrake(lift);
            return true;
        }
    }
}
