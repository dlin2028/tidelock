using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        internal int AircraftDock(Unit aircraft) =>
            motionStates.TryGetValue(aircraft.Id, out var state) ? state.Dock : 0;
    }

    public sealed partial class Fleet
    {
        sealed class AircraftAttitude
        {
            public AircraftAttitude() { }
            public float Last = float.NegativeInfinity, Pitch, Roll, Heave, Gear, Rotor, Spin;
            public int Dock;
        }

        readonly ConditionalWeakTable<Unit, AircraftAttitude> attitudes = new ConditionalWeakTable<Unit, AircraftAttitude>();

        float PoseAircraft(Unit u, float time, float scale, ref float y, ref float movement,
            out float pitch, out float roll)
        {
            bool grounded = world.AircraftGrounded(u) || !u.Ready && world.Map.BuildsAircraftOnGround(u.Def);
            bool landing = grounded || world.AircraftLanding(u);
            if (grounded) movement = 0;
            AircraftAttitude pose = attitudes.GetOrCreateValue(u);
            float elapsed = time - pose.Last;
            pose.Last = time;
            bool reset = elapsed < 0 || elapsed > .5f;
            float bank = 0, tilt = 0, heave = 0;
            if (!grounded && u.Def.FixedWing)
            {
                float airspeed = u.Def.Speed;
                if (world.UsesBankedFlight(u))
                {
                    float maxBank = u.Role == Role.Fighter ? 56 : u.Role == Role.Scout ? 47 : 38;
                    bank = -world.PlaneBank(u) * Mathf.Clamp01(movement * 1.5f) * (landing ? 14 : maxBank);
                    airspeed *= Mathf.Max(.35f, movement);
                }
                else
                {
                    float turn = Mathf.DeltaAngle(u.PrevFacing, u.Facing) / (Mathf.Max(1, u.Def.Turn) * World.Dt);
                    bank = Mathf.Clamp(-turn, -1, 1) * movement * (landing ? 14 : 49);
                }
                float climb = (u.Y - u.PrevHeight) / World.Dt;
                tilt = -Mathf.Atan2(climb, airspeed) * Mathf.Rad2Deg;
                tilt = Mathf.Clamp(tilt, -19, landing ? 9 : 15) * Mathf.Clamp01(movement * 2);
            }
            else if (!grounded && !landing)
            {
                // Lift craft tilt into acceleration and flare when braking.
                // Resolve it in body space so a side slip isn't a nose dive.
                float yaw = Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha) * Mathf.Deg2Rad;
                Vector2 front = P(Mathf.Sin(yaw), Mathf.Cos(yaw));
                Vector2 acceleration = (u.Velocity - u.PrevVelocity) / (World.Dt * Mathf.Max(1, u.Def.Accel));
                Vector2 drift = Vector2.Lerp(u.PrevVelocity, u.Velocity, PoseAlpha) / Mathf.Max(.1f, u.Def.Speed);
                Vector2 lean = Vector2.ClampMagnitude(acceleration, 1) * 7 + drift * 4;
                float response = u.Role == Role.FlyingCarrier ? .25f : 1;
                tilt = Vector2.Dot(lean, front) * response;
                bank = (-Vector2.Dot(lean, P(front.y, -front.x)) + Mathf.Sin(time * 1.2f)) * response;
                heave = Mathf.Sin(time * 1.575f) * .034f * response;
            }
            float blend = reset || grounded ? 1 : 1 - Mathf.Exp(-7 * elapsed);
            roll = pose.Roll = Mathf.Lerp(pose.Roll, bank, blend);
            pitch = pose.Pitch = Mathf.Lerp(pose.Pitch, tilt, blend);
            pose.Heave = Mathf.Lerp(pose.Heave, heave, blend);
            y += pose.Heave * scale;
            // Keep the long carrier struts slower than the minimum climb rate
            // so that retracting them can't pull a rising hull downwards.
            float rate = Mathf.Min(1.8f, 2 / Mathf.Max(1, GearDrop(u.Def) * scale));
            pose.Gear = Mathf.MoveTowards(pose.Gear, landing ? 1 : 0, reset || grounded ? 1 : elapsed * rate);
            if (landing || pose.Gear == 0 || reset) pose.Dock = world.AircraftDock(u);

            // Integrate shaft angle once per airframe. On touchdown the rotors
            // coast to a stop where they are, then spin up from that same phase.
            if (!u.Def.FixedWing)
            {
                if (reset)
                {
                    bool stopped = grounded || u.Launch != null && world.Tick - 1 <= u.Birth;
                    pose.Spin = stopped ? 0 : 1;
                    pose.Rotor = stopped ? 0 : Mathf.Repeat(time * 465, 360);
                }
                else
                {
                    float spin = Mathf.MoveTowards(pose.Spin, grounded ? 0 : 1, elapsed * (grounded ? 1.5f : 4));
                    pose.Rotor = Mathf.Repeat(pose.Rotor + 465 * elapsed * .5f * (pose.Spin + spin), 360);
                    pose.Spin = spin;
                }
            }
            return pose.Gear;
        }

        Quaternion RotorRotation(Part part, Spec d, Unit u, float time)
        {
            float angle = u != null && d.Layer == Layer.Air && attitudes.TryGetValue(u, out var pose)
                ? pose.Rotor : time * 465;
            return Quaternion.AngleAxis(part.Index == 0 ? angle : -angle,
                part.Axis == Vector3.zero ? Vector3.up : part.Axis);
        }

        // The simulation uses a common .32-radius contact plane. Deeper
        // ventral assemblies need a longer leg on each side of the keel.
        static float GearDrop(Spec d) => string.IsNullOrEmpty(d.ClassName) ? 0 : d.Id switch
        {
            "1.gunship2" => .065f,
            "2.fighter2" => .17f,
            "2.gunship2" => .25f,
            "2.flyingcarrier4" => .54f,
            _ => 0
        };

        void SettleOnTerrain(Unit u, Vector2 p, float scale, float gear, ref Vector3 position, ref Quaternion orientation)
        {
            float ground = world.Map.Height(p);
            if (position.y - ground > 1.2f * scale) return;
            // The flight planner clears the highest point of the entire wing
            // footprint. Seat the wheels at the actual surface under the hull.
            if (!world.Map.AircraftFooting(p, scale, out float height)) return;
            float contact = Mathf.SmoothStep(1, 0, (position.y - height) / (.55f * scale)) * gear;
            float yaw = Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha);
            Quaternion slope = Quaternion.RotateTowards(Quaternion.identity, SurfaceTilt(p, scale * .65f), 12);
            orientation = Quaternion.Slerp(orientation, slope * Quaternion.Euler(0, yaw, 0), contact);
            position.y += (ground + .32f * scale - height) * contact;
        }

        void SettleAircraft(Unit u, Vector2 p, float scale, float gear, ref Vector3 position, ref Quaternion orientation)
        {
            if (u.Launch == null)
            {
                var dock = attitudes.TryGetValue(u, out var pose) ? world.Get(pose.Dock) : null;
                if (dock == null || world.Seen(poseViewer, dock) != Visibility.Visible)
                    SettleOnTerrain(u, p, scale, gear, ref position, ref orientation);
                else
                    SettleOnDeck(u, dock, p, scale, gear, ref position, ref orientation);
            }
            position += orientation * Vector3.up * (GearDrop(u.Def) * gear * scale);
        }

        void SettleOnDeck(Unit u, Unit dock, Vector2 p, float scale, float gear,
            ref Vector3 position, ref Quaternion orientation)
        {
            // Keep the deck's visual waterline and attitude through
            // touchdown, including when the pilot draws before the ship.
            float radius = ScaleOf(dock);
            float level = World.AircraftDeckLevel(dock.Def) * radius + .32f * scale;
            float baseY = Mathf.Lerp(dock.PrevHeight, dock.Y, PoseAlpha);
            float contact = gear * Mathf.SmoothStep(1, 0, (position.y - baseY - level) / scale);
            if (contact <= 0) return;
            Vector2 center = Vector2.Lerp(dock.Prev, dock.Pos, PoseAlpha);
            float heading = Mathf.LerpAngle(dock.PrevFacing, dock.Facing, PoseAlpha);
            float time = (world.Tick - 1 + PoseAlpha) * World.Dt + dock.Id * .1564f;
            float speed = Mathf.Clamp01(Vector2.Lerp(dock.PrevVelocity, dock.Velocity, PoseAlpha).magnitude /
                Mathf.Max(.1f, dock.Def.Speed));
            float y = baseY, pitch = 0, roll = 0, legs = 0;
            if (dock.Layer == Layer.Naval)
                PoseVessel(dock, GetDesign(dock.Def, dock.Id), center, radius, time, speed, 1,
                    ref y, ref pitch, ref roll);
            else if (dock.Layer == Layer.Air)
                legs = PoseAircraft(dock, time, radius, ref y, ref speed, out pitch, out roll);
            Vector3 deck = V(center.x, y, center.y);
            Quaternion facing = Quaternion.Euler(pitch, heading, roll);
            if (legs > 0)
            {
                SettleOnTerrain(dock, center, radius, legs, ref deck, ref facing);
                deck += facing * Vector3.up * (GearDrop(dock.Def) * legs * radius);
            }
            var tilt = facing * Quaternion.Euler(0, -heading, 0);
            Vector3 offset = V(p.x - center.x, level, p.y - center.y);
            if (dock.Role == Role.Staging && dock.Def.Tier == 2)
                deck += facing * Vector3.forward * (.21f * radius);
            position += (deck + tilt * offset - V(p.x, baseY + level, p.y)) * contact;
            float yaw = Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha);
            orientation = Quaternion.Slerp(orientation, tilt * Quaternion.Euler(0, yaw, 0), contact);
        }

        Batch landingGear, landingStrut;

        void DrawGear(Camera camera, Spec d, Vector3 position, Quaternion orientation, Vector3 size, Color livery,
            Vector4 state, float extension, Vector4 plane = default)
        {
            if (landingGear == null)
            {
                var leg = new Forge();
                leg.Tube(Vector3.zero, V(0, -.175f, 0), .024f, .018f, Joint);
                leg.Tube(V(0, -.16f, 0), V(0, -.25f, 0), .014f, .012f, Steel);
                Vector3 center = V(0, -.25f, 0);
                leg.Tube(center + Vector3.left * .026f, center + Vector3.right * .026f, .05f, .05f, Dark, 12);
                leg.Tube(center + Vector3.left * .029f, center + Vector3.right * .029f, .027f, .027f, Steel, 10);
                landingGear = Register(leg, "Aircraft gear");
            }
            float drop = GearDrop(d) * extension;
            if (drop > 0 && landingStrut == null)
            {
                var post = new Forge();
                post.Tube(Vector3.zero, Vector3.down, .033f, .033f, Steel, 10);
                landingStrut = Register(post, "Aircraft telescopic strut");
            }
            for (int i = 0; i < (drop > 0 ? 4 : 3); i++)
            {
                bool front = i >= 2;
                float x = i % 2 == 0 ? -1 : 1;
                Vector3 pivot = drop > 0
                    ? V(x * (d.Role == Role.FlyingCarrier ? .36f : .193f), -.02f, front ? .47f : -.41f)
                    : V(front ? 0 : x * .308f, -.02f, front ? .57f : -.34f);
                Vector3 origin = position + orientation * (pivot * size.x);
                if (drop > 0)
                {
                    landingStrut.Add(camera, Matrix4x4.TRS(origin, orientation, V(1, drop, 1) * size.x), livery, state, pulse: plane);
                    origin += orientation * Vector3.down * (drop * size.x);
                }
                float fold = front && drop > 0 ? 90 : -90;
                Quaternion tilt = orientation * Quaternion.AngleAxis(fold * (1 - extension), Vector3.right);
                landingGear.Add(camera, Matrix4x4.TRS(origin, tilt, size), livery, state, pulse: plane);
            }
        }

        private void Aircraft(Design design, Spec d, int faction, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool lifter = d.Role == Role.Transport || d.Role == Role.Gunship || d.Role == Role.FlyingCarrier;
            (float beam, float roof, float nose) = d.Role switch
            {
                Role.FlyingCarrier => (.466f, .205f, 1.38f),
                Role.Gunship => tier == 4 ? (.35f, .198f, 1.44f) : (.242f, .172f, 1.36f),
                Role.Transport => tier == 2 ? (.365f, .239f, 1.26f) : (.303f, .214f, 1.14f),
                Role.Scout => tier == 1 ? (.109f, .092f, .95f) : (.141f, .089f, 1.27f),
                Role.Fighter => (.176f + tier * .012f, .12f, 1.23f + tier * .081f),
                Role.Radar => (.161f, .154f, 1.25f),
                Role.TorpedoBomber => (.195f, .143f, 1.31f),
                _ => tier == 4 ? (.345f, .172f, 1.36f) : tier == 3 ? (.245f, .121f, 1.19f) : (.187f, .147f, 1.23f)
            };
            beam *= faction == 3 ? 1.10f : faction == 1 ? .91f : 1;
            if (faction == 1) nose += .13f;
            design.Length = (nose + 1.04f) * .5f;
            FlightBody(b, beam, roof, nose, lifter, faction, f);
            if (d.Role != Role.FlyingCarrier)
                FlightCabin(b, d.Role, tier, beam, roof, nose, f);

            if (lifter) LiftFrame(design, d.Role, faction, tier, f);
            else FixedWing(design, d.Role, faction, tier, beam, nose, f);

            if (d.Role == Role.Fighter)
            {
                Vector3 tip = V(0, -.064f, nose + .038f);
                float sleeve = .023f + tier * .009f;
                b.Tube(V(0, -.049f, nose * .79f), tip - Vector3.forward * .031f, sleeve * 1.24f, sleeve * .84f, f.Carbon, 8);
                EmitterCollar(b, tip, .081f, sleeve, sleeve * .79f, Steel, f.Core);
                Socket(design, 0, tip, Vector3.forward);
            }
            else if (d.Role == Role.Bomber || d.Role == Role.TorpedoBomber)
            {
                float bay = roof + .044f;
                b.Hull(Chamfer, 0, .093f, beam * .72f, .33f, -bay, -roof * .5f, Steel, Joint);
                b.Box(0, .093f, beam * .537f, .277f, -bay - .004f, -bay, Dark);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(side * beam * .596f, .093f, .008f, .186f, -bay - .009f, -bay, Warning);
                if (tier >= 3)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * beam * .799f;
                        float h = tier == 4 ? .104f : .068f;
                        b.Loft(x, Joint, f.Plate, .432f, (-.47f, -bay * .58f, beam * .119f, .044f),
                            (-.193f, -bay * .702f, beam * .251f, h),
                            (.354f, -bay * .702f, beam * .244f, h),
                            (.637f, -bay * .561f, beam * .097f, .033f));
                        for (int i = -1; i <= 1; i++)
                            b.Box(x, .104f + i * .162f, beam * .179f, .036f, -bay * .702f - h - .018f,
                                -bay * .702f - h + .031f, i == 1 ? Warning : Steel);
                    }
                Socket(design, 0, V(0, -bay - .005f, .093f), Vector3.down);
            }
        }

        private static void FlightBody(Forge b, float beam, float h, float nose, bool lift, int faction, Finish f)
        {
            float power = faction == 1 ? .44f : faction == 2 ? .86f : .63f;
            float chine = lift ? .90f : .69f;
            float lip = lift ? .42f : faction == 2 ? .16f : .29f;
            b.Loft(0, f.Plate.Shade(.79f), f.Plate, power,
                (-1.14f, .043f, beam * (lift ? .39f : .085f), h * .14f),
                (-.97f, .032f, beam * .54f, h * .54f),
                (-.68f, .016f, beam * .86f, h * .81f),
                (-.24f, 0, beam, h),
                (nose * .21f, 0, beam, h),
                (nose * .48f, -.004f, beam * .93f, h * .97f),
                (nose * .66f, -.011f, beam * chine, h * .82f),
                (nose * .81f, -.026f, beam * (lift ? .73f : .43f), h * .57f),
                (nose * .955f, -.045f, beam * lip, h * (lift ? .36f : .17f)),
                (nose, -.048f, beam * (lift ? .19f : .09f), h * (lift ? .15f : .087f)));

            if (lift) return;
            b.Loft(0, Steel, f.Plate, .84f,
                (-1.02f, .039f, .012f, .012f),
                (-.74f, h * .70f, beam * .31f, h * .29f),
                (-.21f, h * .89f, beam * .39f, h * .32f),
                (.31f, h * .87f, beam * .44f, h * .30f),
                (.54f, h * .73f, beam * .28f, h * .18f));
            FlightRail(b, V(0, h * .79f, -.77f), V(0, h * 1.12f, -.21f), V(0, h * 1.04f, .45f),
                beam * .39f, h * .38f, faction, f);
        }

        private static void FlightCabin(Forge b, Role role, int tier, float beam, float h, float nose, Finish f)
        {
            bool cargo = role == Role.Transport;
            bool drone = role == Role.Scout;
            float z = nose * (cargo ? .69f : role == Role.Gunship ? .64f : drone ? .54f : .53f);
            float w = Mathf.Min(beam * .46f, cargo ? .125f : tier >= 3 ? .067f : .087f);
            float l = drone ? .133f : cargo ? .192f : tier >= 3 ? .202f : .255f;
            float y = h * (cargo ? .71f : role == Role.Gunship ? .76f : .91f) - .004f;
            float cap = w * (cargo ? .52f : drone ? .75f : .89f);
            b.Loft(0, f.Carbon, f.Conduit, .56f,
                (z - l * 1.36f, y - .014f, w * .47f, cap * .50f),
                (z - l * .49f, y, w * 1.12f, cap * .47f),
                (z + l * .23f, y - .009f, w * 1.08f, cap * .37f),
                (z + l * .81f, y - .039f, w * .71f, cap * .32f),
                (z + l * 1.07f, y - .071f, w * .22f, cap * .34f));
            b.Loft(0, Glass.Shade(.62f), Glass, .58f,
                (z - l, y, w * .38f, cap * .24f),
                (z - l * .52f, y, w * .93f, cap * .93f),
                (z - l * .21f, y, w, cap),
                (z + l * .21f, y - .008f, w * .94f, cap * .89f),
                (z + l * .62f, y - .027f, w * .72f, cap * .57f),
                (z + l * .93f, y - .053f, w * .32f, cap * .22f));
            Vector3 crown = V(0, y + cap, z - l * .21f);
            b.Loft(0, f.Carbon, f.Edge, .53f,
                (z - l * .86f, y + cap * .46f, w * .21f, cap * .22f),
                (z - l * .52f, y + cap * .78f, w * .52f, cap * .23f),
                (crown.z, y + cap * .96f, w * .33f, cap * .16f));
            // Narrow framing and a dark seal give the glazing a human scale.
            float seal = w * .05f;
            b.Tube(crown, V(0, y + cap * .89f - .006f, z + l * .21f), seal, seal, Steel, 5);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 corner = crown + V(side * w * .73f, -cap * .23f, 0);
                b.Tube(crown, corner, seal, seal, f.Carbon, 5);
                b.Tube(corner, V(side * w, y, crown.z), seal, seal, f.Carbon, 5);
                if (cargo)
                    b.Tube(V(side * w * .73f, y - .027f, z + l * .62f),
                        V(0, y + cap * .57f - .027f, z + l * .62f), seal, seal, Steel, 5);
            }
        }

        private static void FlightRail(Forge b, Vector3 heel, Vector3 ridge, Vector3 nose,
            float width, float height, int faction, Finish f)
        {
            void Segment(Vector3 from, Vector3 to, float a, float c)
            {
                Vector3 Point(Vector3 center, float scale, float x, float y) =>
                    center + V(width * scale * x, height * scale * y, 0);
                void Face(float x0, float y0, float x1, float y1, Alloy alloy, Vector3 normal) =>
                    b.Quad(Point(from, a, x0, y0), Point(from, a, x1, y1),
                        Point(to, c, x1, y1), Point(to, c, x0, y0), alloy, normal);

                Face(-.28f, .67f, .28f, .67f, f.Core, Vector3.up);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 outward = Vector3.right * side;
                    Face(side * .28f, .67f, side * .47f, 1, f.Carbon, Vector3.up);
                    Face(side * .47f, 1, side * .79f, .87f, f.Edge, Vector3.up);
                    Face(side * .79f, .87f, side, 0, f.Plate, outward);
                    Face(side, 0, side * .66f, -.74f, f.Carbon, outward);
                }
                Face(-.66f, -.74f, .66f, -.74f, Joint, Vector3.down);
            }
            float fore = faction == 1 ? .17f : faction == 2 ? .30f : faction == 3 ? .66f : .49f;
            float aft = faction == 1 ? .31f : faction == 2 ? .19f : .66f;
            Segment(heel, ridge, aft, 1);
            Segment(ridge, nose, 1, fore);
            void End(Vector3 p, float size, Vector3 normal)
            {
                Vector3 across = Vector3.right * (width * size);
                Vector3 high = Vector3.up * (height * size);
                b.Quad(p - across, p - high * .74f - across * .66f, p - high * .74f + across * .66f,
                    p + across, Joint, normal);
                b.Quad(p - across, p - across * .28f + high * .67f, p + across * .28f + high * .67f,
                    p + across, f.Carbon, normal);
                for (int side = -1; side <= 1; side += 2)
                {
                    var edge = across * side;
                    b.Quad(p + edge, p + edge * .79f + high * .87f, p + edge * .47f + high,
                        p + edge * .28f + high * .67f, f.Edge, normal);
                }
            }
            End(heel, aft, Vector3.back);
            End(nose, fore, Vector3.forward);
        }

        private void FixedWing(Design design, Role role, int faction, int tier, float beam, float nose, Finish f)
        {
            if (faction == 0)
            {
                GeuWing(design, role, tier, beam, nose, f);
                return;
            }
            if (faction == 2)
            {
                IskurWing(design, role, tier, beam, nose, f);
                return;
            }
            Forge b = design.Hull;
            bool fighter = role == Role.Fighter;
            bool radar = role == Role.Radar;
            bool scout = role == Role.Scout;
            bool coastal = role == Role.Bomber && tier == 2;
            bool diver = role == Role.TorpedoBomber;
            bool wide = role == Role.Bomber && tier >= 3;
            bool giant = tier == 4;
            (float span, float root, float sweep, float chord, float trailing) = role switch
            {
                Role.Radar => (1.56f, .46f, -.09f, .17f, -.32f),
                Role.Scout => tier == 1 ? (1.16f, .27f, .084f, .13f, -.26f) : (1.55f, .66f, -.76f, .12f, -.62f),
                Role.Fighter => tier == 1 ? (.915f, .64f, -.52f, .21f, -.42f) :
                    tier == 2 ? (1.125f, .74f, -.27f, .15f, -.39f) : (1.02f, 1.015f, -.72f, .26f, -.65f),
                Role.TorpedoBomber => (1.42f, .39f, .14f, .265f, -.43f),
                _ => giant ? (1.78f, .96f, -.44f, .34f, -.83f) : wide ? (1.65f, .86f, -.82f, .195f, -.73f) :
                    coastal ? (1.53f, .52f, -.14f, .196f, -.39f) : (1.25f, .62f, -.32f, .29f, -.49f)
            };
            // The tandem insect wing and the marine wing use a shared inner
            // spar. Each has its own outer skin and load-bearing leading edge.
            bool tandem = faction == 1;
            span *= tandem ? 1.09f : .962f;
            sweep -= tandem ? .34f : .13f;
            chord = tandem ? chord * .78f : chord + .206f;
            float bend = coastal || diver ? -.078f : tandem ? .033f : .078f;
            float rise = tandem ? -.12f : -.056f;
            float mid = tandem ? .47f : .667f;
            float shoulder = Mathf.Max(trailing + .32f, Mathf.Lerp(root, sweep, mid)
                + (tandem ? .127f : .108f));
            float xJet = fighter ? .308f : scout ? .24f : .419f;
            design.Width = span;
            var flap = new Forge();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                Vector3 a = V(s * beam * .43f, .023f, root);
                Vector3 m = V(x * mid, bend, shoulder);
                Vector3 end = V(x, rise, sweep);
                Vector3 tail = end - Vector3.forward * chord;
                Vector3 corner = V(m.x, bend, trailing);
                Vector3 aft = V(a.x, bend, trailing);
                float thickness = scout ? .041f : wide ? .089f : .063f;
                Airfoil(b, a, m, corner, aft, thickness, .033f, f, false);
                float slot = tandem ? .32f : .59f;
                Airfoil(b, m, end, Vector3.Lerp(end, tail, slot), Vector3.Lerp(m, corner, slot), .033f, .018f, f, true);
                // A dark recessed membrane joins the two edges on Xebyll.
                if (!tandem)
                    Airfoil(b, Vector3.Lerp(m, corner, slot), Vector3.Lerp(end, tail, slot),
                        Vector3.Lerp(end, tail, slot + .24f), Vector3.Lerp(m, corner, slot + .24f), .016f, .009f, f, false);
                Airfoil(b, Vector3.Lerp(m, corner, slot + .24f), Vector3.Lerp(end, tail, slot + .24f),
                    tail, corner, .024f, .013f, f, false);
                var axis = V(0, bend, trailing);
                Vector3 tab = Vector3.Lerp(aft, corner, .96f);
                Vector3 inner = Vector3.Lerp(aft, corner, .19f);
                Airfoil(flap, inner - axis, tab - axis, tab - axis - V(0, 0, .117f),
                    inner - axis - V(0, 0, .158f), .021f, .012f, f, false);
                b.Tube(inner, tab, .012f, .009f, Joint, 6);
                var outer = Vector3.Lerp(corner, tail, .88f);
                var aileron = new Forge();
                Vector3 hinge = outer - corner;
                float tabLength = coastal || diver ? .204f : .145f;
                Airfoil(aileron, Vector3.zero, hinge, hinge - V(0, 0, tabLength * .49f),
                    V(0, 0, -tabLength), .017f, .009f, f, true);
                b.Tube(corner, outer, .009f, .006f, Joint, 6);
                Articulate(design, aileron, corner, Motion.Aileron, axis: hinge.normalized);

                if (!scout || tier > 1)
                {
                    float radius = scout ? .081f : fighter ? .113f : .127f;
                    FlightPod(b, s * xJet, .037f, -.85f, radius, fighter ? 1.34f : 1.12f, faction, f);
                    if (wide)
                    {
                        FlightPod(b, s * .739f, bend, -.71f, .098f, .856f, faction, f);
                        if (giant) FlightPod(b, s * .993f, bend, -.66f, .083f, .666f, faction, f);
                    }
                    if (!wide || giant)
                    {
                        float height = scout ? .17f : fighter ? .288f + tier * .041f : .323f;
                        FlightFin(b, s, xJet, .037f + radius * .48f, -.605f, height, faction, f);
                    }
                    if (!wide && !scout && !(fighter && tier == 3))
                    {
                        float reach = xJet + (fighter ? .254f : .353f);
                        Airfoil(b, V(s * xJet, .072f, -.587f), V(s * reach, .099f, -.888f),
                            V(s * reach, .099f, -.996f), V(s * xJet, .076f, -.956f), .026f, .008f, f, false);
                    }
                }
                else
                {
                    b.Loft(s * .316f, Steel, f.Plate, .78f,
                        (-.977f, .063f, .018f, .017f), (-.45f, .035f, .031f, .033f),
                        (-.12f, .016f, .054f, .051f), (.17f, .019f, .015f, .014f));
                    FlightFin(b, s, .316f, .038f, -.72f, .179f, faction, f);
                }
                if (coastal || diver)
                {
                    float pod = s * (diver ? .715f : .837f);
                    float l = diver ? .72f : .47f;
                    b.Loft(pod, Steel, f.Plate, .82f,
                        (-l, -.101f, .009f, .011f), (-l * .52f, -.092f, .078f, .087f),
                        (.05f, -.098f, .094f, .106f), (l * .76f, -.113f, .058f, .067f),
                        (l, -.132f, .012f, .021f));
                    b.Tube(V(pod, -.061f, .13f), V(pod, -.12f, l * .93f), .036f, .021f, f.Stripe, 7, Lamp);
                }
            }
            Articulate(design, flap, V(0, bend, trailing), Motion.Flap);
            if (scout)
            {
                b.Shell(0, Steel, Joint, 1, (-.153f, nose * .65f, .027f, .029f),
                    (-.118f, nose * .65f, .061f, .065f), (-.049f, nose * .65f, .051f, .064f));
                b.Tube(V(0, -.116f, nose * .65f), V(0, -.123f, nose * .65f + .064f), .037f, .029f, Joint, 10, Glass);
                if (tier == 1)
                {
                    FlightPod(b, 0, .014f, -1.166f, .093f, .816f, faction, f);
                    Airfoil(b, V(-.39f, .063f, -.758f), V(.39f, .063f, -.758f),
                        V(.39f, .063f, -.941f), V(-.39f, .063f, -.941f), .015f, .015f, f, false);
                }
            }
            if (radar)
            {
                for (int side = -1; side <= 1; side += 2)
                    b.Tube(V(side * .115f, .092f, -.28f), V(0, .351f, -.203f), .027f, .02f, Steel, 7);
                var eye = new Forge();
                eye.Hull(Chamfer, 0, 0, .367f, .132f, -.025f, .055f, f.Carbon, f.Plate);
                eye.Hull(Chamfer, 0, 0, .154f, .099f, .054f, .093f, f.Carbon, f.Stripe);
                for (int side = -1; side <= 1; side += 2)
                    FlightRail(eye, V(side * .421f, .04f, -.234f), V(side * .303f, .055f, 0),
                        V(side * .16f, .057f, .266f), .092f, .082f, faction, f);
                Articulate(design, eye, V(0, .351f, -.203f), Motion.Sweep);
            }
        }

        private static void Airfoil(Forge b, Vector3 root, Vector3 tip, Vector3 end, Vector3 aft,
            float rootDepth, float tipDepth, Finish f, bool marked)
        {
            Vector3 At(float t, float chord, float lift)
            {
                Vector3 front = Vector3.Lerp(root, tip, t);
                Vector3 back = Vector3.Lerp(aft, end, t);
                return Vector3.Lerp(front, back, chord) + Vector3.up * (Mathf.Lerp(rootDepth, tipDepth, t) * lift);
            }
            Vector3 outward = tip.x > root.x ? Vector3.right : Vector3.left;
            Vector3 leftCenter = At(0, .5f, 0);
            Vector3 rightCenter = At(1, .5f, 0);
            void Strip(float start, float stop, float y0, float y1, Alloy paint, Vector3 normal)
            {
                Vector3 a = At(0, start, y0), z = At(1, start, y0), u = At(1, stop, y1), v = At(0, stop, y1);
                if (marked && normal.y > 0)
                {
                    // The Brigade marks removable tips with a diagonal band.
                    // Ceramic skins carry a narrower line at the panel joint.
                    float width = f.Faction switch { 0 => .18f, 1 => .105f, _ => .065f };
                    float Start(float chord) => f.Faction == 1 ? .61f + .14f * chord : .78f - width * .5f;
                    Vector3 m = At(Start(start), start, y0), n = At(Start(stop), stop, y1);
                    Vector3 p = At(Start(start) + width, start, y0), q = At(Start(stop) + width, stop, y1);
                    b.Quad(a, m, n, v, paint, normal);
                    b.Quad(m, p, q, n, f.Stripe, normal);
                    b.Quad(p, z, u, q, paint, normal);
                }
                else b.Quad(a, z, u, v, paint, normal);
                b.Face(leftCenter, a, v, Steel, -outward);
                b.Face(rightCenter, z, u, Steel, outward);
            }
            bool powered = rootDepth >= .03f;
            // Leading-edge joints are narrow lap seams in the skin.
            Alloy seam = f.Plate.Shade(.83f);
            Strip(0, .053f, 0, .58f, f.Edge, Vector3.up);
            Strip(.053f, .16f, .58f, .91f, f.Plate.Shade(.93f), Vector3.up);
            Strip(.16f, .22f, .91f, .83f, seam, Vector3.up);
            Strip(.22f, .31f, .83f, .88f, powered ? f.Plate : Steel, Vector3.up);
            Strip(.31f, .37f, .88f, 1, seam, Vector3.up);
            Strip(.37f, .69f, 1, .68f, f.Plate, Vector3.up);
            Strip(.69f, .705f, .68f, .66f, Joint, Vector3.up);
            Strip(.705f, 1, .66f, 0, f.Plate.Shade(.78f), Vector3.up);
            Strip(0, .12f, 0, -.44f, Joint, Vector3.down);
            Strip(.12f, .45f, -.44f, -.63f, Steel, Vector3.down);
            Strip(.45f, 1, -.63f, 0, f.Plate.Shade(.61f), Vector3.down);
            if (!powered) return;
            for (int i = 0; i < 3; ++i)
            {
                float t = .14f + .26f * i;
                var lip = Vector3.up * .0015f;
                b.Quad(At(t, .37f, 1) + lip, At(t + .009f, .37f, 1) + lip, At(t + .166f, .69f, .68f) + lip,
                    At(t + .148f, .69f, .68f) + lip, seam, Vector3.up);
            }
        }

        private static void FlightPod(Forge b, float x, float y, float tail, float r, float length, int faction, Finish f)
        {
            b.Exhaust(V(x, y, tail - .006f), r);
            float front = tail + length;
            Vector3 At(float t) => V(x, y, tail + t * length);
            float profile = faction == 2 ? .77f : faction == 3 ? .83f : .46f;
            b.Loft(x, f.Carbon, f.Plate, profile,
                (tail, y, r * .83f, r * .54f),
                (tail + .12f * length, y, r * .91f, r * .71f),
                (tail + .32f * length, y, r * 1.12f, r),
                (tail + .68f * length, y, r * 1.17f, r * 1.04f),
                (tail + .91f * length, y, r * 1.04f, r * .85f),
                (front, y, r * .89f, r * .61f));
            b.Loft(x, Steel, Dark, profile,
                (tail - .006f, y, r * .61f, r * .282f),
                (tail + .003f, y, r * .66f, r * .321f));
            b.Loft(x, f.Carbon, f.Carbon, profile, (front - .002f, y, r * .77f, r * .53f),
                (front + r * .17f, y, r * .711f, r * .44f));
            b.Loft(x, Joint, Steel, profile, (front + r * .148f, y, r * .57f, r * .17f),
                (front + r * .182f, y, r * .61f, r * .22f));
            if (faction == 0)
            {
                // Keep the nacelle flush except for the nozzle bands and
                // access panel. The intake is recessed in the leading lip.
                b.Tube(At(.011f), At(.089f), r * .831f, r * .91f, Joint, 12, Steel);
                b.Tube(At(.086f), At(.104f), r * .919f, r * .929f, Steel, 12);
                b.Box(x, At(.586f).z, r * .569f, .119f * length, y + .81f * r, y + 1.043f * r, f.Plate.Shade(.91f));
                return;
            }
            if (faction == 3)
            {
                // Overlapping ceramic jackets attach to the dark engine casing.
                // The flex joints between jackets follow its changing radius.
                for (int i = 0; i < 3; i++)
                {
                    float t = .26f + .198f * i;
                    float height = i == 0 ? .94f : 1;
                    b.Loft(x, Joint, f.Plate, profile,
                        (At(t).z, y + .49f * r, 1.01f * r, height * .56f * r),
                        (At(t + .038f).z, y + .52f * r, 1.08f * r, height * .64f * r),
                        (At(t + .201f).z, y + .53f * r, .93f * r, (i == 2 ? .38f : .53f) * r));
                    b.Tube(At(t) + Vector3.up * r * (.49f + height * .56f),
                        At(t + .038f) + Vector3.up * r * (.52f + height * .64f),
                        r * .108f, r * .061f, BroodBronze, 6);
                }
                return;
            }
            float top = y + r * 1.035f;
            b.Hull(Chamfer, x, At(.586f).z, r * .811f, length * .306f, top - r * .321f, top + r * .042f,
                f.Edge, f.Carbon);
            int slots = faction == 1 ? 6 : 3;
            for (int i = 0; i < slots; i++)
            {
                float z = At(.587f + .425f * ((i + .5f) / slots - .5f)).z;
                b.Box(x, z, r * (.67f - .18f * i / slots), length * .102f / slots,
                    top + r * .026f, top + r * .092f, i == 0 ? f.Badge : Steel);
            }
        }

        private static void FlightFin(Forge b, int side, float x, float y, float z, float h, int faction, Finish f)
        {
            float rake = faction == 1 ? 1.61f : faction == 2 ? .64f : 1.06f;
            float cant = faction == 2 ? 1.19f : faction == 3 ? .43f : .77f;
            float height = faction == 1 ? .40f : faction == 3 ? .82f : .66f;
            Vector3 foot = V(side * x, y, z);
            Vector3 crown = foot + V(side * h * cant, h * height, -rake * h);
            Vector3 a = foot + Vector3.forward * h * .59f;
            Vector3 d = foot - Vector3.forward * h * .68f;
            Vector3 c = crown - Vector3.forward * h * .46f;
            Vector3 t = crown + Vector3.forward * h * (faction == 2 ? .49f : .063f);
            Vector3 wall = Vector3.right * h * .119f;
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 n = Vector3.right * face;
                Vector3 p = a + wall * face, q = d + wall * face;
                Vector3 m = Vector3.Lerp(p, t, .476f), k = Vector3.Lerp(q, c, .476f);
                Vector3 u = Vector3.Lerp(p, t, .65f), v = Vector3.Lerp(q, c, .65f);
                b.Quad(p, q, k, m, f.Plate, n);
                b.Quad(m, k, v, u, faction == 1 ? f.Badge : f.Edge, n);
                b.Quad(u, v, c, t, faction == 2 ? f.Plate : f.Carbon, n);
            }
            b.Face(a - wall, a + wall, t, f.Edge, Vector3.forward);
            b.Face(d - wall, d + wall, c, Joint, Vector3.back);
            b.Tube(c, t, .007f, .006f, f.Stripe, 5, f.Core);
        }

        private void LiftFrame(Design design, Role role, int faction, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool carrier = role == Role.FlyingCarrier;
            bool cargo = role == Role.Transport;
            bool paired = tier == 4 || (cargo && tier == 2);
            float span = carrier ? 1.051f : cargo ? .793f : paired ? .925f : .847f;
            float sweep = faction == 1 ? -.247f : faction == 2 ? .183f : faction == 3 ? .112f : -.035f;
            float radius = paired ? .321f : .379f;
            float rear = faction == 3 ? 1.22f : faction == 1 ? 1.12f : .921f;
            design.Width = (paired ? Mathf.Max(1, rear) : 1) * span + radius;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .39f;
                float forward = cargo ? .62f : carrier ? 1.19f : .982f;
                b.Loft(x, Steel, f.Plate, .64f, (-.92f, .027f, .078f, .096f),
                    (-.56f, .042f, .137f, .119f), (-.12f, .063f, .159f, .131f),
                    (forward * .55f, .036f, .136f, .126f), (forward * .87f, .007f, .092f, .083f),
                    (forward, -.016f, .036f, .028f));
                b.Tube(V(x, .052f, forward * .917f), V(x, -.009f, forward + .01f), .024f, .021f, Joint, 7, Lamp);
                if (!carrier && tier != 4)
                    FlightRail(b, V(x, .157f, -.374f), V(x, .19f, -.064f), V(x, .082f, forward * .88f),
                        .094f, .072f, faction, f);
                FlightFin(b, s, .39f, .108f, -.685f, carrier ? .427f : cargo ? .279f : .349f, faction, f);
                if (tier == 4 && !cargo)
                {
                    float edge = carrier ? .544f : .416f;
                    FlightRail(b, V(s * edge, .133f, .287f), V(s * edge, .208f, forward * .72f),
                        V(s * (edge + .094f), .087f, forward + .486f), .116f, .145f, faction, f);
                }
                FlightPod(b, x, .015f, -1.03f, .116f, .546f, faction, f);
                for (int j = 0; j < (paired ? 2 : 1); j++)
                {
                    float z = paired ? .482f - j * 1.02f + sweep * .64f : sweep;
                    float dx = s * span * (j == 1 ? rear : 1);
                    float root = z - sweep * .74f;
                    float join = dx - s * radius * .93f;
                    Airfoil(b, V(s * .12f, .049f, root + .307f), V(join, .038f, z + .121f),
                        V(join, .038f, z - .135f), V(s * .12f, .03f, root - .298f), .102f, .065f, f, true);
                    LiftFan(design, dx, z, radius, faction, f);
                    float edge = dx + s * radius * .952f;
                    b.Loft(edge, Joint, f.Stripe, .76f, (z - .214f, .027f, .015f, .022f),
                        (z - .044f, .034f, .046f, .076f), (z + .105f, .041f, .044f, .057f),
                        (z + .192f, .026f, .014f, .018f));
                    float reach = faction == 2 ? .45f : faction == 1 ? .13f : .28f;
                    float extension = faction == 1 ? .52f : faction == 2 ? .17f : .31f;
                    FlightRail(b, V(edge + s * extension * .57f, .074f, z - extension),
                        V(edge + s * .055f, .096f, z), V(edge + s * reach * .33f, .065f, z + reach),
                        faction == 3 ? .104f : .067f, .069f, faction, f);
                }
                if (cargo)
                {
                    for (int i = 0; i < 5; ++i)
                    {
                        float z = -.673f + i * .255f;
                        b.Tube(V(s * .383f, -.023f, z), V(s * .314f, -.327f, z + .08f), .021f, .019f, Steel, 6, Warning);
                    }
                    b.Tube(V(s * .314f, -.327f, -.594f), V(s * .314f, -.327f, .451f), .021f, .021f, Joint, 6);
                }
                if (carrier)
                {
                    b.Loft(s * .51f, Steel, f.Plate, .61f, (-1.07f, .137f, .046f, .063f),
                        (-.65f, .114f, .121f, .114f), (.51f, .119f, .161f, .123f),
                        (.893f, .12f, .123f, .083f), (1.33f, .068f, .036f, .038f));
                    b.Chevrons(s * .51f, .538f, .241f, .063f, f.Badge);
                }
                else if (tier == 4)
                {
                    for (int i = 0; i < 3; ++i)
                        FlightFin(b, s, .372f, .126f, .449f - i * .231f, .164f + i * .041f, faction, f);
                }
            }
            if (carrier)
            {
                Runway(b, 0, .025f, .351f, 1.19f, .261f, f);
                b.Loft(-.444f, Steel, f.Plate, .504f, (-.584f, .201f, .033f, .059f), (-.22f, .234f, .111f, .166f),
                    (.082f, .233f, .094f, .158f), (.318f, .191f, .045f, .069f));
                b.Shell(-.444f, Glass, Steel, .46f, (.368f, -.073f, .092f, .164f),
                    (.419f, -.073f, .119f, .185f), (.444f, -.073f, .102f, .172f));
                b.Post(-.444f, -.129f, .421f, .662f, .021f, Steel);
                var dish = new Forge();
                dish.Hull(Pierced, 0, 0, .112f, .031f, -.019f, .025f, Steel, f.Stripe);
                Articulate(design, dish, V(-.444f, .662f, -.129f), Motion.Sweep);
                b.Hull(Circle12, .499f, .255f, .097f, .097f, .21f, .271f, Steel, Joint);
                Cannon(design, V(.499f, .277f, .255f), 1, .112f, .26f, .021f, f, tier);
                VentralMount(design, V(0, -.213f, .583f), .189f, false, f, tier, faction);
            }
            else if (cargo)
            {
                b.Loft(0, Joint, Steel, .35f,
                    (-.983f, -.176f, .242f, .052f), (-.783f, -.187f, .313f, .178f),
                    (.336f, -.183f, .312f, .177f), (.66f, -.145f, .261f, .104f), (.85f, -.092f, .131f, .044f));
                b.Panel(0, -.371f, .149f, .167f, tier == 1 ? .216f : .24f, f);
                b.Chevrons(0, -.063f, tier == 1 ? .216f : .241f, .064f, f.Stripe);
            }
            else
            {
                b.Shell(0, Steel, Joint, .84f, (-.209f, .831f, .102f, .138f), (-.073f, .77f, .139f, .18f));
                VentralMount(design, V(0, -.201f, .831f), .143f, true, f, tier, faction);
                if (tier == 4)
                {
                    b.Hull(Circle12, 0, -.28f, .143f, .143f, .183f, .227f, Steel, Joint);
                    Cannon(design, V(0, .234f, -.28f), 1, .187f, .426f, .032f, f, tier, true);
                }
            }
        }

        void VentralMount(Design design, Vector3 pivot, float size, bool twin, Finish f, int tier, int faction)
        {
            var plate = new Forge();
            plate.Hull(Circle12, 0, 0, size, size, -.28f * size, .36f * size, Joint, Steel);
            var hinge = V(0, -size * .814f, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = size * .79f * side;
                plate.Hull(Chamfer, x, 0, size * .196f, size * .478f, hinge.y, -size * .117f, Steel, f.Plate);
                plate.Tube(hinge + Vector3.right * x * .615f, hinge + Vector3.right * x * 1.245f,
                    size * .36f, size * .322f, f.Plate, 12, f.Stripe);
            }
            Articulate(design, plate, pivot, Motion.Traverse, 0, tip: V(twin ? size * .287f : 0, 0, 0));
            var cradle = new Forge();
            cradle.Tube(-Vector3.right * size * .575f, Vector3.right * size * .575f,
                size * .436f, size * .436f, Steel, 12);
            if (tier == 4)
                for (int side = -1; side <= 1; side += 2)
                    FlightRail(cradle, V(side * .39f, 0, .35f) * size, V(side * .87f, -.25f, 2.28f) * size,
                        V(side * .7f, 0, 4.11f) * size, size * .29f, size * .52f, faction, f);
            var tips = new Vector3[twin ? 2 : 1];
            for (int i = 0; i < tips.Length; i++)
            {
                float x = twin ? size * .287f * (i * 2 - 1) : 0;
                float radius = (twin ? .211f : .318f) * size;
                Vector3 tip = V(x, 0, size * (tier == 4 ? 4.08f : tier == 3 ? 3.735f : 2.715f));
                tips[tips.Length - 1 - i] = tip;
                var middle = V(x, 0, size * 1.453f);
                cradle.Tube(V(x, 0, 0), middle, radius * 1.26f, radius, f.Plate, 10);
                float gauge = radius * (tier == 4 ? 1.266f : tier == 3 ? 1.128f : 1);
                cradle.Tube(middle, Vector3.Lerp(middle, tip, .851f), gauge * .951f, gauge * .863f, Steel, 10);
                cradle.Tube(Vector3.Lerp(middle, tip, .288f), Vector3.Lerp(middle, tip, .467f), gauge, gauge, f.Stripe);
                EmitterCollar(cradle, tip, size * .551f, gauge, gauge * 1.083f, f.Plate, twin ? Dark : f.Core);
                if (tier == 4)
                    cradle.Loft(x, Joint, f.Plate, .35f, (size * .18f, 0, gauge * .892f, gauge),
                        (size * .612f, 0, gauge, gauge * 1.48f), (size * 1.654f, 0, gauge, gauge * 1.36f),
                        (size * 1.92f, 0, gauge * .775f, gauge));
            }
            Articulate(design, cradle, pivot + hinge, Motion.Gun, 0, axis: hinge, tips: tips);
        }

        private void LiftFan(Design design, float x, float z, float r, int faction, Finish f)
        {
            Forge b = design.Hull;
            const int segments = 24;
            // Rotors take the beam scale on both axes. Compensate the fixed
            // shroud before the hull is stretched so blade clearance stays even.
            float aspect = design.Profile.x / design.Profile.z;
            Vector3 Point(int index, float radius, float y)
            {
                float angle = index * 2 * Mathf.PI / segments;
                return V(x + Mathf.Sin(angle) * r * radius, y, z + Mathf.Cos(angle) * r * radius * aspect);
            }
            for (int i = 0; i < segments; i++)
            {
                Vector3 outward = Point(i, 1, 0) - V(x, 0, z);
                Alloy paint = i % 12 == 0 ? f.Stripe : f.Plate;
                void Band(float from, float y0, float to, float y1, Alloy metal, Vector3 normal)
                    => b.Quad(Point(i, from, y0), Point(i + 1, from, y0), Point(i + 1, to, y1),
                        Point(i, to, y1), metal, normal);
                float baseY = faction == 0 ? -.114f : -.082f;
                Band(.865f, baseY, 1, .014f, Steel, outward);
                Band(1, .014f, .975f, .098f, faction == 1 && i % 6 == 2 ? f.Badge : paint, outward);
                Band(.975f, .098f, .925f, .12f, paint, Vector3.up);
                int period = faction == 1 ? 8 : faction == 3 ? 4 : 6;
                Band(.925f, .12f, .847f, .116f, i % period == 0 ? f.Conduit : Steel, Vector3.up);
                Band(.847f, .116f, .801f, .083f, f.Carbon, Vector3.up);
                Band(.801f, .083f, .785f, baseY, i % period < 2 ? Joint : f.Carbon, -outward);
                Band(.785f, baseY, .865f, baseY, Joint, Vector3.down);
                if (i % 6 == 0)
                    b.Tube(V(x, -.033f, z), Point(i, .812f, -.056f), .016f, .012f, Steel, 5);
            }
            b.Tube(V(x, -.088f, z), V(x, .037f, z), r * .201f, r * .144f, Joint, 10);
            int count = faction == 1 ? 7 : faction == 3 ? 11 : 9;
            // Opposite shafts counter-rotate. Mirror the blade rake as well
            // so both rows have the high edge leading and push air downward.
            float hand = x < 0 ? 1 : -1;
            var rotor = new Forge();
            for (int i = 0; i < count; ++i)
            {
                float angle = i * 2 * Mathf.PI / count;
                Vector3 Blade(float radius, float turn, float y)
                    => V(hand * Mathf.Sin(angle + turn) * radius * r, y, Mathf.Cos(angle + turn) * radius * r);
                Vector3 root = Blade(.127f, -.13f, -.013f);
                Vector3 tip = Blade(.766f, .11f, -.008f);
                Vector3 back = Blade(.751f, .354f, .013f);
                Vector3 heel = Blade(.136f, .412f, .017f);
                Vector3 a = Vector3.Lerp(root, tip, .82f);
                Vector3 c = Vector3.Lerp(heel, back, .82f);
                rotor.Quad(root, a, c, heel, i == 0 ? f.Stripe : Steel, Vector3.up);
                rotor.Quad(a, tip, back, c, i % 3 == 0 ? Warning : f.Edge, Vector3.up);
                rotor.Quad(root, tip, back, heel, Joint, Vector3.down);
            }
            rotor.Shell(0, f.Carbon, faction == 3 ? f.Core : f.Edge, .68f, (-.021f, 0, r * .177f, r * .177f),
                (.024f, 0, r * .194f, r * .194f), (.058f, 0, r * .096f, r * .096f));
            Articulate(design, rotor, V(x, .039f, z), Motion.Rotor, x < 0 ? 0 : 1);
        }
    }
}
