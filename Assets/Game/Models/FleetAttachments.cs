using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        internal readonly struct Outlet
        {
            public readonly int Slot;
            public readonly Vector3 Point, Direction;

            public Outlet(int slot, Vector3 point, Vector3 direction)
            {
                Slot = slot;
                Point = point;
                Direction = direction;
            }
        }

        readonly Dictionary<(int unit, int slot), Outlet> outlets = new Dictionary<(int, int), Outlet>();
        internal readonly List<(Unit unit, Outlet port, FiringPose pose)> Responses =
            new List<(Unit, Outlet, FiringPose)>(128);
        float PoseAlpha = 1;

        Vector4 Respond(Unit unit, int slot, int barrel, Vector3 primary, Vector3[] tips, Vector3 axis,
            Vector3 position, Quaternion rotation, float scale)
        {
            if (slot < 0 || slot >= unit.Mounts.Length) return default;
            var pose = FiringPose.Sample(unit, slot, world.Tick, PoseAlpha);
            if (slot == 0 && unit.Role == Role.Commander)
            {
                for (int extra = unit.Def.Guns.Length; extra < unit.Mounts.Length; extra++)
                {
                    var other = FiringPose.Sample(unit, extra, world.Tick, PoseAlpha);
                    if (!other.Visible || pose.Visible && other.Age >= pose.Age && other.Charge <= pose.Charge) continue;
                    slot = extra;
                    pose = other;
                }
            }
            if (!pose.Visible) return default;
            var mount = unit.Mounts[slot];
            int index = pose.ChargingNext && pose.Kind == ShotKind.Bolt ? mount.Sequence : Discharge(mount);
            if (barrel >= 0 && barrel != index % 2) return default;
            var tip = tips != null && tips.Length > 1 ? tips[index % tips.Length] : primary;
            if (Responses.Count < 128)
            {
                var port = new Outlet(slot, position + rotation * (tip * scale), rotation * axis);
                Responses.Add((unit, port, pose));
            }
            return new Vector4(tip.x, tip.y, tip.z, pose.Charge > .01f ? -pose.Charge : pose.Heat);
        }

        static float ScaleOf(Unit u) =>
            u.Def.Radius * (u.Role == Role.Tree ? 1.66f : u.Role == Role.Commander ? 1.28f : 1);

        float AimYaw(Mount m) => m.Fired >= 0 && m.Fired == world.Tick - 1
            ? m.Yaw : Mathf.LerpAngle(m.PrevYaw, m.Yaw, PoseAlpha);

        float AimPitch(Mount m) => m.Fired >= 0 && m.Fired == world.Tick - 1
            ? m.Pitch : Mathf.Lerp(m.PrevPitch, m.Pitch, PoseAlpha);

        float BeamWeight(Mount mount)
        {
            if (!mount.BeamEnd.HasValue || mount.Fired < 0) return 0;
            float age = (world.Tick - 1 + PoseAlpha - mount.Fired) * World.Dt;
            return 1 - Mathf.SmoothStep(0, 1, (age - FiringPose.Sustain(mount.LastGun) + .08f) / .18f);
        }

        static float Bearing(Vector3 direction, float offset)
        {
            float distance = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
            float angle = Mathf.Atan2(direction.x, direction.z);
            if (distance > Mathf.Abs(offset)) angle -= Mathf.Asin(offset / distance);
            return angle * Mathf.Rad2Deg;
        }

        static void Socket(Design design, int slot, Vector3 point, Vector3 direction) =>
            Socket(design, slot, new[] { point }, direction);

        static void Socket(Design design, int slot, Vector3[] tips, Vector3 direction) =>
            design.Fixed.Add((slot, tips, direction.normalized));

        static int Discharge(Mount mount) =>
            mount == null || mount.Sequence <= 1 || mount.BeamEnd.HasValue ? 0 : mount.Sequence - 1;

        static bool FiredBarrel(Unit unit, Part part) => part.Barrel < 0 ||
            (part.Index < unit.Mounts.Length && part.Barrel == Discharge(unit.Mounts[part.Index]) % 2);

        static Vector3 ActiveTip(Unit unit, int slot, Vector3 primary, Vector3[] tips)
        {
            if (tips == null || tips.Length < 2 || unit.Mounts == null || slot < 0 || slot >= unit.Mounts.Length)
                return primary;
            return tips[Discharge(unit.Mounts[slot]) % tips.Length];
        }

        void Attach(int unit, int slot, Vector3 position, Quaternion rotation, float scale, Vector3 tip, Vector3 direction)
        {
            outlets[(unit, slot)] = new Outlet(slot, position + rotation * (tip * scale), rotation * direction);
        }

        internal bool TryOutlet(int unit, int slot, out Outlet outlet) =>
            outlets.TryGetValue((unit, slot), out outlet) ||
            slot > 0 && world.Get(unit)?.Role == Role.Commander && outlets.TryGetValue((unit, 0), out outlet);
    }
}
