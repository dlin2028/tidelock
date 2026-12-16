using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawResponse(CameraFrame frame, Camera camera, Unit unit, Fleet.Outlet port, FiringPose pose, float clock, float detail)
        {
            float opacity = detail * Mathf.InverseLerp(59, 30, camera.orthographicSize);
            if (opacity < .025f) return;
            float size = .29f + unit.Def.Radius * .23f + pose.Force * .43f;
            int seed = (unit.Id * 113 + port.Slot * 37) & 16383;
            bool close = size * camera.pixelHeight > 25 * camera.orthographicSize;
            float charge = pose.Kind == ShotKind.Beam ? pose.Focus : pose.Charge;
            if (close && charge > .04f)
            {
                var mount = unit.Mounts[port.Slot];
                Gun gun = mount.Primed > mount.Fired ? mount.PrimingGun : mount.LastGun;
                Color tint = ShotTint(unit.Def, gun, port.Slot);
                float strength = charge * opacity;
                frame.Flight.Glow(port.Point, size * (.08f + .21f * charge), Opacity(tint, strength * .42f));
                frame.Lights.Add(port.Point, tint, size * 1.42f, strength * .31f);
            }
            if (pose.Heat > .035f)
                DrawVent(frame, unit, port, pose.Heat, clock, size, seed, opacity, close);
            if (pose.Age <= World.Dt && (pose.Kick > 0 || pose.Rock != 0) && !Fleet.Waterborne(unit))
                ReleaseGust(port, unit, pose, clock, size, seed);
        }

        void DrawVent(CameraFrame frame, Unit unit, Fleet.Outlet port, float heat, float clock,
            float size, int seed, float opacity, bool close)
        {
            var fx = frame.Flight;
            var vent = port.Point - port.Direction * (.24f * size);
            float strength = heat * opacity;
            Color hot = Color.Lerp(Cinder, Fire, heat * heat);
            fx.Glow(port.Point, size * .24f, Opacity(hot, strength * .28f));
            if (!close || heat < .12f) return;
            frame.Lights.Add(vent + Vector3.up * (.1f * size), hot, 1.4f * size, strength * .33f);

            int stamp = Mathf.FloorToInt(clock * 7.52f + Hash01(seed, 11));
            Vector3 lateral = WakeNormal(port.Direction) * ((stamp & 1) == 0 ? size : -size);
            Vector3 drift = new Vector3(.38f, 0, -.17f) + lateral * (.28f + .17f * Hash01(seed, stamp));
            Release(unit, port.Slot, PuffKind.Vent, stamp, vent + lateral * .12f, drift,
                Opacity(Vapor, .25f * heat), 1 / 1.88f, size);
        }

        void ReleaseGust(Fleet.Outlet port, Unit unit, FiringPose pose, float clock, float size, int seed)
        {
            bool air = unit.Layer == Layer.Air;
            float alpha = Mathf.Clamp01(clock / World.Dt - (world.Tick - 1));
            Vector2 point = Vector2.Lerp(unit.Prev, unit.Pos, alpha);
            bool water = !air && world.Map.Height(point) < -.04f;
            var facing = new Vector3(port.Direction.x, 0, port.Direction.z);
            if (facing.sqrMagnitude < .01f) facing = Quaternion.Euler(0, unit.Facing, 0) * Vector3.forward;
            else facing.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, facing);
            float reach = air ? size * .53f : unit.Def.Radius * (unit.Def.Building ? 1 : .77f);
            float pressure = (.24f + .29f * pose.Force) * (air ? .44f : 1);
            Color tint = Opacity(water || air ? Spindrift : new Color(.68f, .587f, .467f), pressure);
            int fired = unit.Mounts[port.Slot].Fired;
            for (int i = 0; i < 4; i++)
            {
                float sign = i % 2 == 0 ? 1 : -1;
                Vector3 offset = (side * (sign * .64f) - facing * (.16f - i / 2 * .55f)) * reach;
                Vector3 start = air ? port.Point + offset : Surface(point + Xz(offset), size * .08f);
                float scatter = Hash01(seed ^ fired, i);
                Vector3 drift = (side * (sign * (.57f + .34f * pose.Force)) - facing * (.47f + .24f * scatter)) * reach;
                if (!air) drift.y = Surface(Xz(start + drift), size * (water ? .63f : .35f)).y - start.y;
                float scale = size * (.92f + .37f * scatter);
                Release(unit, port.Slot, PuffKind.Gust, fired * 4 + i, start, drift, tint, .32f + .21f * pose.Force, scale);
            }
        }
    }
}
