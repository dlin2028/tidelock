using UnityEngine;

namespace Tide
{
    public sealed class Ruin
    {
        const float Gravity = 20;
        readonly Field map;
        readonly float coast;
        public readonly Spec Def;
        public readonly int Id, Owner, Tick;
        public readonly float Facing, Y, Progress, VerticalSpeed, Drop, SinkStart, Settle;
        public readonly Vector2 Velocity;
        public readonly Vector3 Start, Impact, Land;
        public readonly bool Sinks;
        internal readonly Vector2[] MountAngles;
        internal float IntegrityAtBreak = 1;
        public int ImpactTick => Tick + Mathf.CeilToInt(Drop / World.Dt);
        public Vector3 Marker => new Vector3(Land.x, Mathf.Max(0, Land.y) + .2f, Land.z);
        public float Radius => Def.Radius;
        public float Reach => Mathf.Max(1.3f, Radius * .88f);
        public float Weight => Mathf.Clamp(.075f * Radius + .0065f * Mathf.Sqrt(Def.Mass * Progress), .1f, 1);

        public Ruin(Unit unit, int tick, Field field, bool parked)
        {
            map = field;
            Def = unit.Def;
            Id = unit.Id;
            Owner = unit.Owner;
            Tick = tick;
            Facing = unit.Facing;
            Vector2 point = unit.Pos;
            float ground = map.Height(point);
            bool ship = unit.Layer == Layer.Naval || unit.Role == Role.Destroyer && !unit.Diving;
            // Surface ships aim from above the water, but the hull floats at the waterline.
            Y = ship && !Def.Building ? Mathf.Max(0, ground) : unit.Y;
            Progress = unit.Progress;
            Velocity = unit.Velocity;

            // Offscreen kills have no rendered pose. Keep each gun's aim relative to the hull.
            int mounts = Mathf.Min(unit.Mounts?.Length ?? 0, Def.Guns.Length);
            MountAngles = mounts == 0 ? System.Array.Empty<Vector2>() : new Vector2[mounts];
            for (int i = 0; i < MountAngles.Length; i++)
            {
                Mount mount = unit.Mounts[i];
                MountAngles[i] = new Vector2(mount.Yaw - Facing, mount.Pitch);
            }

            Start = new Vector3(point.x, Y, point.y);
            Impact = Start;
            if (unit.Layer == Layer.Air && !parked && Y > Mathf.Max(0, ground) + .04f)
            {
                float climb = Mathf.Max(4, Def.Speed * .36f);
                VerticalSpeed = Mathf.Clamp((Y - unit.PrevHeight) / World.Dt, -climb, climb);
                Drop = FirstContact();
                point = FlightPoint(Drop);
                ground = map.Height(point);
                Impact = new Vector3(point.x, Mathf.Max(0, ground), point.y);
            }

            Sinks = ground < -.01f && Impact.y > ground + .01f;
            SinkStart = Drop;
            if (Sinks)
            {
                if (ship) SinkStart += .65f + .8f * Weight;
                float depthTime = Mathf.Min(2.4f, .42f * Mathf.Sqrt(Impact.y - ground));
                Settle = SinkStart + (ship ? 2.1f : 1.15f) + 1.45f * Weight + depthTime;
            }
            else Settle = Drop + (Drop > 0 ? .64f + .16f * Weight : .85f + .80f * Weight);

            if (!Def.Building && !parked && unit.Role != Role.Walker && unit.Role != Role.Commander && Velocity.sqrMagnitude > .001f)
                coast = Drop > 0 ? .46f : Sinks ? 1.65f + .8f * Weight : .4f + .18f * Weight;
            Land = CoastEnd(point, ground);
        }

        Vector3 CoastEnd(Vector2 origin, float ground)
        {
            float distance = Mathf.Min(Radius * 2.5f, Velocity.magnitude * coast * (Drop > 0 ? .21f : .5f));
            Vector2 destination = map.Clamp(origin + Velocity.normalized * distance);
            Vector2 point = origin;
            int samples = Mathf.CeilToInt(distance / .5f);
            for (int i = 1; i <= samples; i++)
            {
                Vector2 next = Vector2.Lerp(origin, destination, (float)i / samples);
                float floor = map.Height(next);
                if (Sinks && floor >= Mathf.Min(0, Impact.y)) break;
                if (!Sinks && (Mathf.Abs(floor - ground) > .5f || floor < -.01f && ground >= -.01f)) break;
                point = next;
                ground = floor;
            }
            return new Vector3(point.x, ground, point.y);
        }

        Vector2 FlightPoint(float t) => map.Clamp(new Vector2(Start.x, Start.z) + Velocity * t);
        float Altitude(float t) => Y + (VerticalSpeed - .5f * Gravity * t) * t;

        float FirstContact()
        {
            float end = (VerticalSpeed + Mathf.Sqrt(VerticalSpeed * VerticalSpeed + 2 * Gravity * Y)) / Gravity;
            float stride = Mathf.Max(.1f, .25f * map.HeightSampleSpacing);
            int steps = Mathf.Clamp(Mathf.CeilToInt(end * Velocity.magnitude / stride), 1, 512);
            float low = 0;
            for (int i = 1; i <= steps; i++)
            {
                float high = end * i / steps;
                if (Altitude(high) > map.Height(FlightPoint(high)))
                {
                    low = high;
                    continue;
                }
                for (int j = 0; j < 12; j++)
                {
                    float middle = (low + high) * .5f;
                    if (Altitude(middle) > map.Height(FlightPoint(middle))) low = middle;
                    else high = middle;
                }
                return high;
            }
            return end;
        }

        public float SinkFraction(float age)
        {
            if (!Sinks) return 0;
            float flood = Mathf.Clamp01((age - SinkStart) / (Settle - SinkStart));
            if (SinkStart > Drop) flood *= flood;
            return Mathf.SmoothStep(0, 1, flood);
        }

        public Vector3 Center(float age)
        {
            if (age <= 0) return Start;
            if (age >= Settle) return Land;
            if (age < Drop)
            {
                Vector2 p = FlightPoint(age);
                return new Vector3(p.x, Altitude(age), p.y);
            }
            float t = coast > 0 ? Mathf.Clamp01((age - Drop) / coast) : 0;
            Vector3 center = Vector3.Lerp(Impact, Land, t * (2 - t));
            float floor = map.Height(new Vector2(center.x, center.z));
            center.y = Sinks ? Mathf.Lerp(Impact.y, Land.y, SinkFraction(age))
                : Mathf.Lerp(Impact.y, floor, (age - Drop) / .25f);
            center.y = Mathf.Max(floor, center.y);
            return center;
        }
    }

    public static class Spectacle
    {
        public const float NukeDuration = 24f;
        public const float CommanderDuration = 18f;

        public static float LargeBlastDuration(in Flash flash)
        {
            if (flash.Kind == "nuke")
                return flash.Emitter?.Role == Role.Commander ? CommanderDuration : NukeDuration;
            if (flash.Kind != "blast" || flash.Radius < 8) return 0;
            return Mathf.Lerp(3.5f, 7, Mathf.InverseLerp(8, 28, flash.Radius));
        }

        public static float Force(Gun gun, Spec emitter)
        {
            if (gun == null) return 0;
            if (gun.Hits == Targets.None) return gun.Kind == ShotKind.AntiNuke ? .49f : .15f;
            if (gun.Kind == ShotKind.Nuke) return 1;
            float strength = Mathf.InverseLerp(80, 500, gun.Damage);
            if (emitter?.Tier >= 4)
            {
                bool primary = emitter.Guns.Length > 0 && emitter.Guns[0] == gun;
                return Mathf.Min(1, (primary ? .69f : .34f) + strength * .54f);
            }
            if (emitter?.Tier == 3 && gun.Damage >= 90)
                return Mathf.Min(.82f, .24f + strength * .7f);
            float flash = emitter?.Tier >= 2 ? .15f : .08f;
            return Mathf.Max(flash + Mathf.Min(.08f, gun.Damage * .00065f),
                Mathf.InverseLerp(155, 650, gun.Damage) * .86f);
        }
    }
}
