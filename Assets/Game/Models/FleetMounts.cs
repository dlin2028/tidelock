using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Each crosshead rides on parallel rails fixed to the elevating cradle.
        // The hydraulic rods, breech locks and inner barrels travel independently.
        void BatteryLoader(Design design, Forge cradle, Finish f, Vector3 root, Vector3 hinge, int slot,
            int count, float spacing, float length, float r, float y)
        {
            var loader = new Forge();
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * spacing;
                for (int s = -1; s <= 1; s += 2)
                {
                    float rail = x + s * r * .79f;
                    Vector3 At(float z) => V(rail, y, z * length);
                    cradle.Tube(At(.08f), At(.52f), r * .18f, r * .18f, Steel, 8);
                    cradle.Tube(At(.08f), At(.19f), r * .36f, r * .36f, Joint, 8, Steel);
                    cradle.Box(rail, .105f * length, r * .31f, .046f * length, .18f * y, y, f.Plate);
                    loader.Tube(At(.31f), At(.388f), r * .37f, r * .37f, f.Plate, 8, Steel);
                }
                loader.Box(x, .35f * length, r * .92f, .032f * length, y - .21f * r, y + .45f * r, f.Edge);
                loader.Box(x, .363f * length, r * .95f, .009f * length, y + .13f * r, y + .48f * r, Warning);
                loader.Box(x, .334f * length, r * .68f, .008f * length, y + .41f * r, y + .49f * r, Joint);
            }
            Articulate(design, loader, root + hinge, Motion.Rammer, slot, axis: hinge, tip: Vector3.forward * (.13f * length));
        }

        float LoaderStroke(Mount mount, Gun gun)
        {
            float tick = world.Tick - 1 + PoseAlpha;
            if (mount.DisabledUntil > tick) return -1;
            if (mount.BraceStart >= 0)
                return Mathf.SmoothStep(0, 1, (tick - mount.BraceStart) / 5);
            if (mount.Fired < 0) return 0;
            float age = (tick - mount.Fired) * World.Dt;
            if (mount.Burst > 0 || age < .35f) return 1;
            // Withdraw, feed the next round, then return to the ready detent.
            float reload = age + Mathf.Max(0, mount.Cooldown - PoseAlpha * World.Dt);
            float progress = age / Mathf.Max(.01f, Mathf.Min(reload, gun.Reload));
            return Mathf.SmoothStep(1, -1, (age - .35f) / .63f)
                + 2 * Mathf.SmoothStep(0, 1, (progress - .3f) / .24f)
                - Mathf.SmoothStep(0, 1, (progress - .61f) / .15f);
        }

        // The swivel and every independently sliding tube must solve the same bearing.
        // Gather their shared sight line once, when the design is assembled.
        sealed class Gimbal
        {
            public readonly Vector3 Root;
            public Vector3 Hinge { get; private set; }
            Vector3 center;
            Vector3[] ports;

            Gimbal(Vector3 root) => Root = root;

            public static Gimbal For(Design design, int slot, Vector3 root)
            {
                foreach (Part part in design.Parts)
                    if (part.Index == slot && part.Gimbal != null) return part.Gimbal;
                return new Gimbal(root);
            }

            public void Add(Vector3 hinge, Vector3 tip, Vector3[] tips, int barrel)
            {
                Hinge = hinge;
                if (tips != null) ports = tips;
                else if (barrel >= 0)
                {
                    if (ports == null || barrel >= ports.Length) System.Array.Resize(ref ports, barrel + 1);
                    ports[barrel] = tip;
                }
                center = tip;
                if (ports == null) return;
                center = default;
                foreach (Vector3 opening in ports) center += opening;
                center /= ports.Length;
            }

            public Vector3 Sight(Mount mount, Gun gun, bool next = false) =>
                ports == null || gun?.Linked == true ? center :
                    ports[(next ? mount.Sequence : FiringPose.Discharge(mount)) % ports.Length];
        }

        // Interceptors can turn for several ticks without acquiring a unit target.
        // Return in hull space so a moving escort carries its idle mounts with it.
        void PoseInterceptor(Unit unit, Part part, Mount mount, Gun gun, Quaternion orientation,
            Vector3 position, out float yaw, out float pitch)
        {
            int tick = world.Tick - 1;
            float rest = Mount.RestPitch(unit.Role, part.Index);
            float step = gun.Traverse > 0 ? gun.Traverse * World.Dt : 360;
            var current = mount.InterceptPose;
            if ((tick - 1 - current.Tick) * step >= 180)
            {
                yaw = gun.Bearing;
                pitch = rest;
                return;
            }

            Vector2 At((int Tick, float Yaw, float Pitch) sample, int frame)
            {
                if (sample.Tick < 0) return new Vector2(gun.Bearing, rest);
                float travel = Mathf.Max(0, frame - sample.Tick) * step;
                float relative = Mathf.DeltaAngle(gun.Bearing, sample.Yaw);
                return new Vector2(gun.Bearing + Mathf.MoveTowards(relative, 0, travel),
                    Mathf.MoveTowards(sample.Pitch, rest, travel));
            }

            var previous = current.Tick == tick ? mount.PreviousInterceptPose : current;
            var start = At(previous, tick - 1);
            var end = At(current, tick);
            yaw = Mathf.LerpAngle(start.x, end.x, PoseAlpha);
            pitch = Mathf.Lerp(start.y, end.y, PoseAlpha);

            // Keep the actual launch point aligned through the flash.
            float age = (tick - mount.Fired + PoseAlpha) * World.Dt;
            if (mount.Fired < 0 || age >= 2 * World.Dt || !mount.FiredSight.HasValue) return;
            Gimbal joint = part.Gimbal;
            Vector3 goal = Quaternion.Inverse(orientation) * (mount.FiredSight.Value - position) / ScaleOf(unit);
            SolvePivot(goal - joint.Root, joint.Hinge, joint.Sight(mount, gun), out float firedYaw, out float firedPitch);
            float release = Mathf.SmoothStep(0, 1, age / World.Dt - 1);
            yaw = Mathf.LerpAngle(firedYaw, yaw, release);
            pitch = Mathf.LerpAngle(firedPitch, pitch, release);
        }

        void PoseMount(Part part, Spec spec, Unit unit, Quaternion orientation, float time, Vector3 position,
            ref Vector3 pivot, out Quaternion local, System.Span<Vector2?> sights)
        {
            float yaw = part.Index < spec.Guns.Length ? spec.Guns[part.Index].Bearing : 0;
            float pitch = 0;
            float recoil = 0;
            if (unit == null)
            {
                // In the guide turn onto a bearing, hold it and return to rest.
                // The turntable and every part on its hinge follow the same cue.
                float cycle = Mathf.Repeat(time + part.Index * .81f, 7);
                float reach = Mathf.SmoothStep(0, 1, cycle / 1.3f) *
                    Mathf.SmoothStep(1, 0, (cycle - 2.35f) / 1.15f);
                float opposite = Mathf.SmoothStep(0, 1, (cycle - 3.5f) / 1.3f) *
                    Mathf.SmoothStep(1, 0, (cycle - 5.85f) / 1.15f);
                yaw += 23 * (reach - opposite);
                if (part.Motion == Motion.Rammer)
                {
                    float close = Mathf.SmoothStep(0, 1, (cycle - 1.3f) / .6f);
                    float open = Mathf.SmoothStep(0, 1, (cycle - 2.35f) / .75f);
                    float feed = Mathf.SmoothStep(0, 1, (cycle - 3.62f) / 1.06f);
                    float seat = Mathf.SmoothStep(0, 1, (cycle - 5.2f) / .64f);
                    recoil = -part.Tip.z * (close - 2 * open + 2 * feed - seat);
                }
                float rest = Mount.RestPitch(spec.Role, part.Index);
                float lift = spec.Role is Role.AA or Role.Artillery ? 19 : 6;
                pitch = rest + (part.Gimbal.Hinge.y < 0 ? -lift : lift) * (reach + opposite * .55f);
            }
            else if (unit.Mounts != null && part.Index < unit.Mounts.Length && unit.Mounts[part.Index] is Mount mount)
            {
                Gun gun = spec.Guns[part.Index];
                bool firing = mount.Fired >= 0 && mount.Fired >= world.Tick - 1;
                bool interceptor = gun.Kind is ShotKind.AntiMissile or ShotKind.AntiTorpedo or ShotKind.AntiNuke;
                bool tracking = firing || mount.Tracking || BeamWeight(mount) > 0 ||
                    (!interceptor && unit.First?.Kind is (ActionKind.Ground or ActionKind.Coordinate));
                if (part.Index < sights.Length && sights[part.Index] is Vector2 saved)
                {
                    yaw = saved.x;
                    pitch = saved.y;
                }
                else if (interceptor && mount.InterceptPose.Tick >= 0)
                {
                    PoseInterceptor(unit, part, mount, gun, orientation, position, out yaw, out pitch);
                    if (part.Index < sights.Length) sights[part.Index] = new Vector2(yaw, pitch);
                }
                else if (tracking)
                {
                    Gimbal joint = part.Gimbal;
                    AimMount(unit, part.Index, orientation, position, joint.Root, joint.Hinge, joint,
                        out yaw, out pitch);
                    if (part.Index < sights.Length) sights[part.Index] = new Vector2(yaw, pitch);
                }
                else if (spec.Layer != Layer.Air || !world.AircraftGrounded(unit))
                    pitch = Mount.RestPitch(spec.Role, part.Index);

                if (part.Motion == Motion.Rammer) recoil = -part.Tip.z * LoaderStroke(mount, gun);

                // The launch rack stays attached to its cradle as each round leaves.
                if (part.Motion == Motion.Gun && mount.Fired >= 0 && gun.Kind is (ShotKind.Shell or ShotKind.Bolt))
                {
                    float slide = FiringPose.Barrel(unit, part.Index, part.Barrel, world.Tick, PoseAlpha);
                    float span = Mathf.Min(part.Batch.Bounds.size.z, Mathf.Abs(part.Tip.z));
                    float stroke = spec.Faction == 0 ? .075f : .105f;
                    recoil = slide * Mathf.Min(Waterborne(unit) ? .067f : .14f, span * stroke);
                }
            }

            if (part.Index < spec.Guns.Length && spec.Guns[part.Index].Deck.Active)
            {
                Gun deckGun = spec.Guns[part.Index];
                float limit = deckGun.Arc * .5f;
                yaw = deckGun.Bearing + Mathf.Clamp(Mathf.DeltaAngle(deckGun.Bearing, yaw), -limit, limit);
                pitch = Mathf.Max(pitch, -deckGun.Deck.Depression);
            }
            local = Quaternion.AngleAxis(yaw, Vector3.up);
            if (part.Motion == Motion.Traverse) return;

            // The hinge rides on the swivel. Its barrel can depress as well as rise,
            // even when the deck is banking or the target crosses behind the hull.
            pivot = part.Gimbal.Root + local * part.Gimbal.Hinge;
            local *= Quaternion.AngleAxis(-pitch, Vector3.right);
            pivot -= local * Vector3.forward * recoil;
        }
    }
}
