using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void FieldHowitzer(Design design, Vector3 root, Finish f, bool kiln = false)
        {
            // Mounts scale uniformly in plan, while the chassis stretches along its own Z axis.
            float reach = f.Faction switch { 1 => 2.44f, 3 when !kiln => 2.68f, _ => 2.5f };
            float length = reach * design.Length * design.Profile.z / design.Profile.x;
            float r = length * .018f;
            var mount = new Forge();
            Vector3 hinge = V(0, .338f, .032f);
            Vector3 pin = Vector3.right * .216f;
            mount.Hull(Circle12, 0, 0, .31f, .31f, -.042f, .044f, Joint, Steel, .09f);
            mount.Hull(Circle12, 0, 0, .288f, .288f, .036f, .079f, f.Plate, f.Edge, .065f);
            mount.Tube(hinge - pin, hinge + pin, .056f, .056f, Joint, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .176f;
                Vector3 axle = hinge + pin * side;
                mount.Loft(x, f.Plate.Shade(.72f), f.Plate, f.Faction == 3 ? .76f : .32f,
                    (-.271f, .108f, .037f, .049f), (-.116f, .173f, .063f, .115f),
                    (.024f, .232f, .057f, .179f), (.123f, .209f, .054f, .132f),
                    (.253f, .121f, .039f, .047f));
                mount.Tube(axle - pin * (.36f * side), axle + pin * (.08f * side),
                    .097f, .084f, f.Plate, 16, Joint);
                mount.Tube(axle + pin * (.067f * side), axle + pin * (.115f * side),
                    .058f, .046f, Steel, 12, f.Edge);
                Vector3 heel = V(.238f * side, .082f, -.125f);
                if (f.Faction == 3)
                    XebyllBundle(mount, heel, axle, .026f);
                else
                    mount.Tube(heel, axle, .034f, .022f, f.Faction == 1 ? Warning : Steel, 8);
            }
            FieldGunCheeks(mount, f, kiln);
            mount.BeginCloseUp();
            SightHead(mount, f, V(-.18f, .28f, -.113f), .132f);
            if (f.Faction < 2) RadioWhip(mount, V(.174f, .154f, -.239f), .437f);

            // The cradle and the two side cylinders elevate together, independently of recoil.
            var cradle = new Forge();
            Vector3 At(float z) => Vector3.forward * (length * z);
            cradle.Tube(At(-.041f), At(.135f), r * 1.48f, r * 1.34f, f.Plate, 16, Joint);
            cradle.Tube(At(.128f), At(.183f), r * 1.38f, r * 1.22f, Steel, 16);
            cradle.Tube(At(.178f), At(.194f), r * 1.31f, r * 1.28f, Joint, 16, Steel);
            cradle.Loft(0, Joint, f.Plate, .38f,
                (-.167f, -.041f, .087f, .073f), (.102f, -.057f, .113f, .084f),
                (.134f * length, -.089f, .095f, .064f), (.181f * length, -.071f, .065f, .038f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 rear = V(.153f * side, 0, 0);
                Vector3 front = At(.16f) + V(side * r * 1.31f, -.044f, 0);
                cradle.Tube(rear, front, .027f, .021f, Piston, 10);
                cradle.Tube(Vector3.Lerp(rear, front, .59f), front, .036f, .032f, f.Carbon, 10, Steel);
                cradle.Tube(front, front - Vector3.right * (.071f * side), .043f, .043f, f.Plate, 10, Joint);
            }

            var barrel = new Forge();
            barrel.Tube(At(.105f), At(.279f), r * 1.08f, r, Piston, 16);
            switch (f.Faction)
            {
                case 0:
                    BarrowTube(barrel, f, length, r);
                    BarrowDetail(design.Hull, mount, cradle, barrel, f, length, r);
                    break;
                case 1:
                    ShrapnelKiteTube(barrel, f, length, r);
                    KiteDetail(design.Hull, mount, cradle, barrel, f, length, r);
                    break;
                case 3 when kiln:
                    CloudKilnTube(barrel, f, length, r);
                    KilnDetail(design.Hull, mount, cradle, barrel, f, length, r);
                    break;
                case 3:
                    SporeSeederTube(barrel, f, length, r);
                    SeederDetail(design.Hull, mount, cradle, barrel, f, length, r);
                    break;
            }
            Articulate(design, mount, root, Motion.Traverse);
            Articulate(design, cradle, root + hinge, Motion.Housing, axis: hinge);
            Articulate(design, barrel, root + hinge, Motion.Gun, axis: hinge, tip: At(1));
        }

        static void FieldMuzzleBrake(Forge b, Finish f, Vector3 tip, float r)
        {
            Vector3 Back(float n) => tip - Vector3.forward * (r * n);
            b.Tube(Back(5.2f), Back(4.05f), .89f * r, 1.06f * r, Steel, 16, Joint, structural: true);
            // The muzzle crown forms the third baffle, leaving two open side ports.
            for (int i = 1; i < 3; i++)
            {
                float z = .04f + 1.84f * i;
                b.Tube(Back(z + .52f), Back(z), 1.17f * r, 1.16f * r, f.Carbon, 12, Steel, structural: true);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float y = side * .88f * r;
                b.Box(0, Back(2.14f).z, .747f * r, 2.05f * r, y - .23f * r, y + .23f * r, f.Carbon, structural: true);
            }
            MuzzleCrown(b, tip, 1.16f * r, .69f * r, .55f * r, f.Carbon, Steel);
        }

        // A recessed end cap defines the projectile opening. The beveled lip reaches the muzzle socket.
        static void MuzzleCrown(Forge b, Vector3 tip, float outer, float bore, float depth,
            Alloy jacket, Alloy rim, int sides = 16)
        {
            Vector3 Back(float t) => tip - Vector3.forward * (depth * t);
            b.Tube(Back(1.08f), Back(.94f), outer, outer, jacket, sides, Joint, structural: true);
            // At game zoom the outer flange closes the profile. Only draw the inner bevel up close.
            b.BeginCloseUp();
            b.Tube(Back(.96f), Back(.87f), bore, bore, Joint, sides, Dark);
            float bevel = (outer - bore) * .21f;
            Vector3 u = Vector3.right;
            for (int i = 1; i <= sides; i++)
            {
                float a = 2 * Mathf.PI * i / sides;
                Vector3 v = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                Vector3 outward = (u + v).normalized;
                void Band(float t0, float r0, float t1, float r1, Alloy finish, Vector3 normal)
                {
                    b.Quad(Back(t0) + u * r0, Back(t0) + v * r0,
                        Back(t1) + v * r1, Back(t1) + u * r1, finish, normal);
                }
                Band(1, outer, .19f, outer, jacket, outward);
                Band(.19f, outer, 0, outer - bevel, rim, outward);
                Band(0, outer - bevel, 0, bore + bevel, rim, Vector3.forward);
                Band(0, bore + bevel, .16f, bore, Steel, -outward);
                Band(.16f, bore, .89f, bore, i % 2 == 0 ? Joint : Dark, -outward);
                u = v;
            }
        }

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
            float reload = age + Mathf.Max(0, mount.Cooldown - PoseAlpha * World.Dt);
            float progress = age / Mathf.Max(.01f, Mathf.Min(reload, gun.Reload));
            return Mathf.SmoothStep(1, -1, (age - .35f) / .63f)
                + 2 * Mathf.SmoothStep(0, 1, (progress - .3f) / .24f)
                - Mathf.SmoothStep(0, 1, (progress - .61f) / .15f);
        }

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

        void PoseInterceptor(Unit unit, Part part, Mount mount, Gun gun, Quaternion orientation,
            Vector3 position, out float yaw, out float pitch)
        {
            int tick = world.Tick - 1;
            float rest = Mount.RestPitch(unit.Def, part.Index);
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
            ref Vector3 pivot, out Quaternion local, PoseHistory history)
        {
            float yaw = part.Index < spec.Guns.Length ? spec.Guns[part.Index].Bearing : 0;
            float pitch = 0;
            float recoil = 0;
            var saved = history?.Sight(part.Index);
            if (unit == null)
            {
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
                float rest = Mount.RestPitch(spec, part.Index);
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
                if (saved.HasValue)
                {
                    yaw = saved.Value.x;
                    pitch = saved.Value.y;
                }
                else if (unit.Enabled && interceptor && mount.InterceptPose.Tick >= 0)
                {
                    PoseInterceptor(unit, part, mount, gun, orientation, position, out yaw, out pitch);
                }
                else if (unit.Enabled && tracking)
                {
                    Gimbal joint = part.Gimbal;
                    AimMount(unit, part.Index, orientation, position, joint.Root, joint.Hinge, joint,
                        out yaw, out pitch);
                }
                else if (spec.Layer != Layer.Air || !world.AircraftGrounded(unit))
                    pitch = Mount.RestPitch(spec, part.Index);

                if (part.Motion == Motion.Rammer)
                {
                    float stroke = LoaderStroke(mount, gun);
                    recoil = -part.Tip.z * (history?.Loader(part.Index, stroke) ?? stroke);
                }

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
            if (history != null && !saved.HasValue && part.Index < spec.Guns.Length)
                history.Aim(part.Index, spec.Guns[part.Index], ref yaw, ref pitch);
            AimCarriage(part, yaw, pitch, ref pivot, out local);
            if (recoil != 0) pivot -= local * Vector3.forward * recoil;
        }

        static void AimCarriage(Part part, float yaw, float pitch, ref Vector3 pivot, out Quaternion local)
        {
            local = Quaternion.AngleAxis(yaw, Vector3.up);
            if (part.Motion == Motion.Traverse)
            {
                // The guide can re-aim a posed model. Always start from the fixed bearing.
                pivot = part.Gimbal.Root + local * part.Axis;
                return;
            }

            if (part.Motion is Motion.Equilibrator or Motion.EquilibratorRod)
            {
                PoseEquilibrator(part, pitch, ref pivot, ref local);
                return;
            }
            pivot = part.Gimbal.Root + local * part.Gimbal.Hinge;
            local *= Quaternion.AngleAxis(-pitch, Vector3.right);
        }
    }
}
