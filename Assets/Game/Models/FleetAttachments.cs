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
        internal Dictionary<(int unit, int slot), Outlet>.KeyCollection WeaponOutlets => outlets.Keys;
        readonly Dictionary<(int unit, int slot, int barrel), Outlet> linkedOutlets = new();
        readonly Dictionary<(int unit, int slot, int barrel), Outlet> alternatingOutlets = new();
        internal readonly List<(Unit unit, Outlet port, FiringPose pose)> Responses =
            new List<(Unit, Outlet, FiringPose)>(128);
        float PoseAlpha = 1;

        Vector4 Respond(Unit unit, int slot, int barrel, Vector3 primary, Vector3[] tips, Vector3 axis,
            Vector3 position, Quaternion rotation, float scale)
        {
            if (slot < 0 || slot >= unit.Mounts.Length) return default;
            var pose = FiringPose.Sample(unit, slot, world.Tick, PoseAlpha, barrel);
            if (!pose.Visible) return default;
            var tip = tips != null && tips.Length > 1 ? tips[pose.OutletIndex % tips.Length] : primary;
            if (Responses.Count < 128)
            {
                if (tips != null && tips.Length > 1 && unit.Mounts[slot].LastGun?.Linked == true)
                {
                    foreach (var linkedTip in tips)
                        Responses.Add((unit, new Outlet(slot, position + rotation * (linkedTip * scale), rotation * axis), pose));
                }
                else Responses.Add((unit, new Outlet(slot, position + rotation * (tip * scale), rotation * axis), pose));
            }
            return pose.Heat > 0 ? new Vector4(tip.x, tip.y, tip.z, pose.Heat) : default;
        }

        static float ScaleOf(Unit u) => ScaleOf(u.Def);
        static float ScaleOf(Spec spec) =>
            spec.Radius * (spec.Role == Role.Tree ? .71f : spec.Role == Role.Commander ? Fleet.CommanderScale : 1);

        float AimYaw(Mount m) => m.Fired >= 0 && m.Fired == world.Tick - 1
            ? m.Yaw : Mathf.LerpAngle(m.PrevYaw, m.Yaw, PoseAlpha);

        float AimPitch(Mount m) => m.Fired >= 0 && m.Fired == world.Tick - 1
            ? m.Pitch : Mathf.Lerp(m.PrevPitch, m.Pitch, PoseAlpha);

        float BeamWeight(Mount mount)
        {
            if (!mount.BeamEnd.HasValue || mount.Fired < 0) return 0;
            if (mount.Sweep != null) return 1;
            float age = (world.Tick - 1 + PoseAlpha - mount.Fired) * World.Dt;
            return 1 - Mathf.SmoothStep(0, 1, (age - FiringPose.Sustain(mount.LastGun)) / .18f);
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

        static bool FiredBarrel(Unit unit, Part part) => part.Barrel < 0 ||
            (part.Index < unit.Mounts.Length && FiringPose.FiredBarrel(unit.Mounts[part.Index], part.Barrel));

        static Vector3 ActiveTip(Unit unit, int slot, Vector3 primary, Vector3[] tips)
        {
            if (tips == null || tips.Length < 2 || unit.Mounts == null || slot < 0 || slot >= unit.Mounts.Length)
                return primary;
            return tips[FiringPose.Discharge(unit.Mounts[slot]) % tips.Length];
        }

        void Attach(int unit, int slot, Vector3 position, Quaternion rotation, float scale, Vector3 tip, Vector3 direction)
        {
            outlets[(unit, slot)] = new Outlet(slot, position + rotation * (tip * scale), rotation * direction);
        }

        void AttachCommanderUpgrades(Unit unit, Part part, Vector3 position, Quaternion rotation, float scale, bool close)
        {
            if (part.Tips == null) return;
            for (int i = 0; i < part.Tips.Length; i++)
            {
                Enhancement upgrade = i == 0 ? Enhancement.Torpedo : i == 1 ? Enhancement.Missile : Enhancement.Special;
                if (!unit.Has(upgrade)) continue;
                int slot = unit.Def.Guns.Length + i;
                Vector3 axis = i == 1 ? Vector3.up : Vector3.forward;
                Attach(unit.Id, slot, position, rotation, scale, part.Tips[i], axis);
                if (close) Respond(unit, slot, -1, part.Tips[i], null, axis, position, rotation, scale);
            }
        }

        void AttachWeapon(Unit unit, int slot, Vector3 position, Quaternion rotation, float scale,
            Vector3 tip, Vector3[] tips, Vector3 direction, int barrel = -1)
        {
            Attach(unit.Id, slot, position, rotation, scale, ActiveTip(unit, slot, tip, tips), direction);
            if (slot < 0 || slot >= unit.Def.Guns.Length) return;
            var ports = unit.Def.Guns[slot].Linked ? linkedOutlets : alternatingOutlets;
            if (tips != null && tips.Length > 1)
            {
                for (int i = 0; i < tips.Length; i++)
                    ports[(unit.Id, slot, i)] = new Outlet(slot, position + rotation * (tips[i] * scale), rotation * direction);
            }
            else if (barrel >= 0) ports[(unit.Id, slot, barrel)] = outlets[(unit.Id, slot)];
        }

        internal bool TryEffectOutlet(int unit, int slot, int barrel, out Outlet outlet) =>
            alternatingOutlets.TryGetValue((unit, slot, barrel), out outlet) || TryOutlet(unit, slot, barrel, out outlet);

        internal bool TryOutlet(int unit, int slot, int barrel, out Outlet outlet) =>
            linkedOutlets.TryGetValue((unit, slot, barrel), out outlet) || TryOutlet(unit, slot, out outlet);

        internal bool TryOutlet(int unit, int slot, out Outlet outlet) =>
            outlets.TryGetValue((unit, slot), out outlet);
    }
}
