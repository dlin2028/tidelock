using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        internal bool AircraftFooting(Vector2 point, float radius, out float height)
        {
            height = 0;
            float footprint = radius * 1.5f;
            if (!Fits(point, footprint) || Height(point) < .1f) return false;
            SampleFootprint(point, footprint, out float low, out float high);
            if (low < .1f || high - low > .32f * radius) return false;
            height = high + .32f * radius;
            return true;
        }
    }

    public partial class World
    {
        private bool AircraftSiteClear(Unit u, Vector2 site, bool parked = false)
        {
            float radius = MotionRadius(u) + .2f;
            float range = Cell + radius + 4;
            int x0 = Bin(site.x - range), x1 = Bin(site.x + range);
            int y0 = Bin(site.y - range), y1 = Bin(site.y + range);
            for (int y = y0; y <= y1; ++y)
            for (int x = x0; x <= x1; ++x)
            {
                var cell = cells[y * across + x];
                if (cell == null) continue;
                foreach (Unit other in cell)
                {
                    if (other == u || other.Dead || other.Carrier != 0) continue;
                    Vector2 obstacle = other.Pos;
                    if (other.Layer == Layer.Air &&
                        !(landIdleAircraft && other.Progress < 1 && Map.BuildsAircraftOnGround(other.Def)))
                    {
                        if (!motionStates.TryGetValue(other.Id, out var state) || state.Dock != 0 || state.Flight == null)
                            continue;
                        var flight = state.Flight;
                        if (flight.Mode != FlightMode.Parked && (parked || flight.Mode != FlightMode.Approach)) continue;
                        if ((flight.Site - other.Pos).sqrMagnitude > Cell * Cell) continue;
                        obstacle = flight.Site;
                    }
                    float clearance = radius + MotionRadius(other);
                    if ((obstacle - site).sqrMagnitude < clearance * clearance) return false;
                }
            }
            return true;
        }

        private bool AircraftFindGround(Unit u, FlightState flight)
        {
            if (Map.PeakHeight < .1f) return false;
            float brake = Mathf.Max(0, u.Velocity.magnitude / Mathf.Max(1, u.Def.Accel) - Dt);
            Vector2 stop = Map.Clamp(u.Pos + u.Velocity * (.5f * brake));
            float phase = (u.Id * 137 + Tick * 13) % 360;
            float step = MotionRadius(u) * 2 + .4f;
            float distance = 0;
            while (distance < Size * 1.5f)
            {
                int count = distance == 0 ? 1 : 8;
                for (int i = 0; i < count; i++)
                {
                    Vector2 site = stop + MotionDirection(phase + i * 45) * distance;
                    if (!Map.AircraftFooting(site, u.Def.Radius, out float ground)) continue;
                    if ((site - u.Pos).sqrMagnitude <= Cell * Cell && !AircraftSiteClear(u, site)) continue;
                    flight.Site = site;
                    flight.GroundY = ground;
                    return true;
                }
                distance = Mathf.Max(distance + step, distance * 1.7f);
                phase += 22.5f;
            }
            return false;
        }

        private void AircraftLand(Unit u, MotionState state)
        {
            var flight = state.Flight;
            bool parked = flight.Mode == FlightMode.Parked;
            if ((parked || flight.Mode == FlightMode.Approach) && Tick >= flight.NextSearch
                && (flight.Site - u.Pos).sqrMagnitude <= Cell * Cell)
            {
                flight.NextSearch = Tick + (parked ? 9 : 4);
                if (!AircraftSiteClear(u, flight.Site, parked))
                {
                    flight.Mode = FlightMode.Cruise;
                    flight.NextSearch = Tick;
                }
            }
            if (flight.Mode == FlightMode.Cruise)
            {
                if (Tick < flight.NextSearch || !AircraftFindGround(u, flight))
                {
                    if (Tick >= flight.NextSearch) flight.NextSearch = Tick + 11 + u.Id % 7;
                    MotionBrake(u);
                    return;
                }
                flight.Mode = FlightMode.Approach;
                flight.NextSearch = Tick + 1 + u.Id % 4;
            }

            u.Goal = flight.Site;
            float distance = Vector2.Distance(u.Pos, flight.Site);
            if (distance < .06f)
            {
                u.Pos = flight.Site;
                u.Velocity = Vector2.zero;
                state.Landing = flight.GroundY;
                if (Mathf.Abs(u.Y - flight.GroundY) < .04f) flight.Mode = FlightMode.Parked;
                return;
            }

            if (distance > 3 && u.Y < Map.Height(u.Pos) + 1.5f)
            {
                MotionBrake(u);
                return;
            }
            MotionAirStep(u, flight.Site, distance <= Cell);
            if (distance <= Cell)
                state.Landing = Mathf.Max(flight.GroundY, Map.Height(u.Pos) + Mathf.Min(.6f * distance, u.Def.Altitude));
        }
    }
}
