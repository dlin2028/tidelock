using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private const float Hip = 1.32f, Ankle = .14f, LegHalf = (Hip - Ankle) * .5f;
        private const float ElbowHeight = 1.449f, ElbowReach = .188f;
        private static float KneeOffset(int faction) => faction == 1 ? -.32f : faction == 2 ? -.235f : .29f;

        private const float WaistLimit = 44;

        private float ArmRelease(Mount arm)
        {
            if (arm.Fired < 0 || arm.BeamEnd.HasValue || arm.FiredDirection == Vector3.zero) return 0;
            float age = (world.Tick - 1 + PoseAlpha - arm.Fired) * World.Dt;
            return 1 - Mathf.SmoothStep(0, 1, (age - .1f) / .24f);
        }

        private Mount TrackingArm(Unit u)
        {
            if (u.Def.Guns.Length == 0 || u.Mounts == null || u.Mounts.Length == 0 || u.Mounts[0] == null)
                return null;
            Mount arm = u.Mounts[0];
            return arm.Target != 0 || arm.Cooldown > 0 || u.First?.Kind == ActionKind.Ground ||
                u.First?.Kind == ActionKind.Coordinate || ArmRelease(arm) > 0 ? arm : null;
        }

        private float StriderBearing(Unit u)
        {
            Mount arm = TrackingArm(u);
            if (arm != null)
            {
                float yaw = AimYaw(arm);
                float release = ArmRelease(arm);
                return release > 0 ? Mathf.LerpAngle(yaw, Bearing(arm.FiredDirection, 0), release) : yaw;
            }
            if (u.Power > .01f && u.First != null)
            {
                Vector2 offset = (world.Get(u.First.Target)?.Pos ?? u.First.Pos) - u.Pos;
                if (offset.sqrMagnitude > .01f) return Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
            }
            return Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha);
        }

        private float StriderFacing(Unit u, float facing)
        {
            if ((u.Role != Role.Commander && u.Role != Role.Walker) || !u.Powered) return facing;
            float bearing = StriderBearing(u);
            return bearing - WaistLimit * Mathf.Sin((bearing - facing) * Mathf.Deg2Rad);
        }

        private Quaternion WaistRotation(Unit u, Quaternion hips, float time, float phase, float movement)
        {
            if (u == null) return Quaternion.AngleAxis(15 * Mathf.Sin(time * 1.12f), Vector3.up);
            Vector3 forward = hips * Vector3.forward;
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float turn = Mathf.DeltaAngle(heading, StriderBearing(u));
            if (u.Power <= .01f && TrackingArm(u) == null)
                turn += 4 * movement * Mathf.Sin(phase * StriderGait(u.Def.Faction).Cadence);
            Quaternion yaw = Quaternion.AngleAxis(Mathf.Clamp(turn, -WaistLimit, WaistLimit), Vector3.up);
            FiringImpulse(u, hips, out _, out Vector3 rock);
            if (rock == Vector3.zero) return yaw;
            return Quaternion.Euler(-rock.z * 2.4f, 0, rock.x * 2.4f) * yaw;
        }

        private Quaternion ForearmRotation(Unit u, Quaternion torso, Vector3 elbow, float time, float phase, float movement,
            Vector3 position, float offset)
        {
            if (u == null) return Quaternion.Euler(7 + 13 * Mathf.Sin(time), 7 * Mathf.Sin(time * 1.3f), 0);
            Mount arm = TrackingArm(u);
            if (arm == null)
            {
                float swing = movement * Mathf.Sin(phase * StriderGait(u.Def.Faction).Cadence);
                return Quaternion.Euler(13 + 7 * swing, 4, 0);
            }

            Gun gun = u.Def.Guns[0];
            Vector3 aim = Quaternion.Euler(-AimPitch(arm), AimYaw(arm), 0) * Vector3.forward;
            float release = ArmRelease(arm);
            if (release > 0) aim = Vector3.Slerp(aim, arm.FiredDirection, release);
            Vector3 direction = Quaternion.Inverse(torso) * aim;
            Unit target = world.Get(arm.Target);
            bool ground = u.First?.Kind == ActionKind.Ground || u.First?.Kind == ActionKind.Coordinate;
            if (target != null || ground)
            {
                float range = Vector2.Distance(u.Pos, target?.Pos ?? u.First.Pos);
                float span = Mathf.Max(.1f, Mathf.Sqrt(aim.x * aim.x + aim.z * aim.z));
                float height = World.CombatMuzzle(u, gun).y - u.Y;
                direction = Quaternion.Inverse(torso) * (aim * (range / span) + Vector3.up * height) - elbow * ScaleOf(u);
            }
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            float weight = BeamWeight(arm);
            if (weight > 0)
            {
                Vector3 toHit = Quaternion.Inverse(torso) * (arm.BeamEnd.Value - position) / ScaleOf(u) - elbow;
                float bearing = Bearing(toHit, offset);
                float forward = (Quaternion.AngleAxis(-bearing, Vector3.up) * toHit).z;
                yaw = Mathf.LerpAngle(yaw, bearing, weight);
                pitch = Mathf.LerpAngle(pitch, Mathf.Atan2(toHit.y, forward) * Mathf.Rad2Deg, weight);
            }
            pitch += 5.5f * FiringPose.Barrel(u, 0, -1, world.Tick, PoseAlpha) * (1 - weight);
            return Quaternion.Euler(-Mathf.Clamp(pitch, -43, 39), Mathf.Clamp(yaw, -17, 46), 0);
        }

        private Quaternion ToolRotation(Part part, Unit u, Quaternion frame, float time, bool strider)
        {
            float cycle = time * 2.9f;
            float yaw = 0;
            float down = strider ? 20 : 8;
            if (u == null || u.Power > .01f)
            {
                yaw = Mathf.Sin(time * 1.4f) * 18;
                down = strider ? 20 + 10 * Mathf.Sin(cycle) : -6 + 8 * Mathf.Sin(cycle);
                if (u != null && u.First != null)
                {
                    Unit target = world.Get(u.First.Target);
                    Vector2 offset = (target?.Pos ?? u.First.Pos) - u.Pos;
                    float height = target == null ? world.Map.Height(u.First.Pos) : target.Y + target.Def.Radius * (.33f + .34f * target.Progress);
                    Vector3 to = Quaternion.Inverse(frame) * V(offset.x, height - u.Y, offset.y) - part.Pivot * ScaleOf(u);
                    yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    down = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg
                        + Mathf.Atan2(part.Tip.y, part.Tip.z) * Mathf.Rad2Deg + 2 * Mathf.Sin(cycle);
                }
            }
            float side = Mathf.Sign(part.Pivot.x);
            float inward = strider ? 16 : Mathf.Abs(part.Pivot.x) < .01f ? 50 : 10;
            yaw = side * Mathf.Clamp(yaw * side, -inward, 50);
            down = strider ? Mathf.Clamp(down, 7, 51) : Mathf.Clamp(down, -18, 9);
            return Quaternion.Euler(down, yaw, 0);
        }

        static float LegRail(Role role) => role == Role.Walker ? .417f : .329f;

        struct Leg
        {
            public Vector2 Print;
            public float Yaw, Touch;
            public Vector3 Foot, Knee;
            public Quaternion Sole, Thigh, Shin;

            public void Plant(Vector2 center, float heading, float rail, float reach, float scale, float clock)
            {
                float angle = heading * Mathf.Deg2Rad;
                Vector2 forward = P(Mathf.Sin(angle), Mathf.Cos(angle));
                Print = center + (P(forward.y, -forward.x) * rail + forward * (reach + .06f)) * scale;
                Yaw = heading;
                Touch = clock;
            }

            public void Bend(float rail, float bend)
            {
                Vector3 hip = V(rail, Hip, 0);
                Vector3 line = Foot - hip;
                Vector3 pole = Vector3.ProjectOnPlane(Vector3.forward, line).normalized;
                float flex = Mathf.Sqrt(Mathf.Max(0, LegHalf * LegHalf + bend * bend - .25f * line.sqrMagnitude));
                Knee = hip + line * .5f + pole * (Mathf.Sign(bend) * flex);
                Thigh = Quaternion.FromToRotation(V(0, -LegHalf, bend), Knee - hip);
                Shin = Quaternion.FromToRotation(V(0, -LegHalf, -bend), Foot - Knee);
            }
        }

        sealed class Stride
        {
            public Leg Left, Right;
            public float Step, Weight;
            float lead, standingYaw;
            bool standing, opening;

            public void Reset(Unit unit, Vector2 center, float yaw, float scale)
            {
                standing = true;
                standingYaw = yaw;
                Step = Weight = lead = 0;
                float rail = LegRail(unit.Role);
                Left.Plant(center, yaw, -rail, 0, scale, -1);
                Right.Plant(center, yaw, rail, 0, scale, -1);
            }

            public void Advance(Unit unit, Odometer previous, Vector2 center, float yaw, float scale,
                float elapsed, float distance, float clock)
            {
                float turn = Mathf.Abs(Mathf.DeltaAngle(previous.Heading, yaw)) * Mathf.Deg2Rad;
                float travel = distance / scale + .64f * turn;
                bool walking = travel > .02f * elapsed;
                if (standing && distance < .0002f * scale && Mathf.Abs(Mathf.DeltaAngle(standingYaw, yaw)) < 8)
                    walking = false;
                float effort = walking ? Mathf.Clamp01(2 * travel / elapsed) : 0;
                if (!standing) effort = Mathf.Max(.42f, effort);
                Weight = Mathf.MoveTowards(Weight, effort, elapsed * 5);
                if (standing && !walking)
                {
                    lead = 0;
                    return;
                }
                if (standing) opening = true;
                float length = StriderGait(unit.Def.Faction).Length;
                float increment = travel / (2 * length);
                if (opening) increment += Mathf.Min(increment, .5f * (Mathf.Floor(Step) + 1 - Step));
                float next = walking ? Step + increment : Mathf.MoveTowards(Step, Mathf.Ceil(Step), elapsed * 4);
                float angle = yaw * Mathf.Deg2Rad;
                float advance = Vector2.Dot(center - previous.Position, P(Mathf.Sin(angle), Mathf.Cos(angle)));
                float target = walking ? length * advance / (scale * travel)
                    : lead * Mathf.SmoothStep(0, 1, Mathf.Repeat(Step, 1) * 1.25f);
                lead = Mathf.MoveTowards(lead, target, elapsed * 3.5f);
                for (int landing = Mathf.FloorToInt(Step) + 1; landing <= next; landing++)
                {
                    opening = false;
                    float f = (landing - Step) / (next - Step);
                    float heading = Mathf.LerpAngle(previous.Heading, yaw, f);
                    Vector2 point = Vector2.Lerp(previous.Position, center, f);
                    float rail = LegRail(unit.Role);
                    if ((landing & 1) == 1) Left.Plant(point, heading, -rail, lead, scale, clock);
                    else Right.Plant(point, heading, rail, lead, scale, clock);
                }
                Step = Mathf.Repeat(next, 2);
                standing = !walking && Step == Mathf.Floor(Step);
                if (standing) standingYaw = yaw;
            }

            public void Solve(Game game, Unit unit, float yaw, float phase, float scale, Quaternion body, ref Vector3 root)
            {
                float rail = LegRail(unit.Role);
                float bend = KneeOffset(unit.Def.Faction);
                float span2 = 4 * (LegHalf * LegHalf + bend * bend);
                Gait gait = StriderGait(unit.Def.Faction);
                Vector2 center = P(root.x, root.z);

                float Place(ref Leg leg, int foot, float lateral)
                {
                    float t = Mathf.Clamp01(Mathf.Repeat(Step + foot, 2));
                    float lift = StrideLeg(gait, phase, Weight, foot, out float pitch).y;
                    Vector2 at = leg.Print;
                    float heading = leg.Yaw;
                    if (t > 0 && t < 1)
                    {
                        Leg next = default;
                        next.Plant(center, yaw, lateral, lead * (opening ? 2 - t : 3 - 2 * t), scale, -1);
                        float swing = Mathf.SmoothStep(0, 1, t);
                        at = Vector2.Lerp(at, next.Print, swing);
                        heading = Mathf.LerpAngle(heading, yaw, swing);
                    }
                    float span = unit.Def.Faction == 1 ? .37f : .33f;
                    leg.Sole = PrintSlope(game, at, span * scale) * Quaternion.Euler(pitch, heading, 0);
                    leg.Foot = V(at.x, game.SurfaceHeight(at) + lift * scale, at.y)
                        + leg.Sole * (V(0, Ankle, -.06f) * scale);
                    Vector3 offset = body * V(lateral, Hip, 0);
                    Vector2 gap = (P(leg.Foot.x, leg.Foot.z) - center) / scale - P(offset.x, offset.z);
                    float down = Mathf.Sqrt(Mathf.Max(.49f, span2 - .018f - gap.sqrMagnitude));
                    return leg.Foot.y + (down - offset.y) * scale;
                }

                float left = Place(ref Left, 0, -rail);
                float right = Place(ref Right, 1, rail);
                root.y = Mathf.Min(root.y, Mathf.Min(left, right));
                Quaternion inverse = Quaternion.Inverse(body);
                Left.Foot = inverse * (Left.Foot - root) / scale;
                Right.Foot = inverse * (Right.Foot - root) / scale;
                Left.Sole = inverse * Left.Sole;
                Right.Sole = inverse * Right.Sole;
                Left.Bend(-rail, bend);
                Right.Bend(rail, bend);
            }
        }

        private static void PoseStrider(Part part, Stride stride, float phase, float movement, int faction,
            ref Vector3 pivot, out Quaternion local)
        {
            Leg leg;
            if (stride != null) leg = part.Index == 0 ? stride.Left : stride.Right;
            else
            {
                Gait gait = StriderGait(faction);
                Vector3 step = StrideLeg(gait, phase, movement, part.Index, out float pitch);
                leg = new Leg { Foot = V(pivot.x, Ankle, 0) + step, Sole = Quaternion.Euler(pitch, 0, 0) };
                leg.Bend(pivot.x, KneeOffset(faction));
            }
            if (part.Motion == Motion.Foot)
            {
                pivot = leg.Foot;
                local = leg.Sole;
            }
            else if (part.Motion == Motion.Shin)
            {
                pivot = leg.Knee;
                local = leg.Shin;
            }
            else local = leg.Thigh;
        }

        private static void StriderChannel(Forge b, Vector3 root, Vector3 end, Vector3 outward, float width, Finish f)
        {
            Vector3 axis = (end - root).normalized;
            Vector3 flank = Vector3.Cross(axis, outward).normalized * width;
            Vector3 normal = Vector3.Cross(flank, axis);
            Vector3 baseA = root - normal;
            Vector3 baseB = end - normal;
            Vector3 a = root + normal * .15f;
            Vector3 c = end + normal * .15f;
            b.Quad(a - flank, a + flank, c + flank * .69f, c - flank * .69f, f.Carbon, normal);
            b.Quad(baseA - flank, baseA + flank, baseB + flank * .69f, baseB - flank * .69f, f.Carbon, -normal);
            b.Quad(baseA - flank, baseA + flank, a + flank, a - flank, Joint, -axis);
            b.Quad(baseB - flank * .69f, baseB + flank * .69f, c + flank * .69f, c - flank * .69f, Joint, axis);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 edge = side * flank;
                b.Quad(baseA + edge, a + edge, c + edge * .69f, baseB + edge * .69f, f.Edge, edge);
            }
            bool vented = (end - root).sqrMagnitude > .18f * .18f;
            if (vented)
                CoolingSlots(b, a, Vector3.Lerp(a, c, .71f), flank * .93f, flank * .71f, normal * .31f);
            Vector3 u = Vector3.Lerp(a, c, vented ? .76f : .09f) + normal * .056f;
            Vector3 v = Vector3.Lerp(a, c, .94f) + normal * .056f;
            b.Quad(u - flank * .56f, u + flank * .56f, v + flank * .39f, v - flank * .39f,
                vented ? f.Stripe : f.Core, normal);
        }

        private static void StriderPiston(Forge b, Vector3 a, Vector3 end, float radius)
        {
            b.Tube(a, Vector3.Lerp(a, end, .58f), radius, radius * .95f, Steel);
            b.Tube(Vector3.Lerp(a, end, .52f), Vector3.Lerp(a, end, .62f),
                radius * 1.12f, radius * 1.12f, Joint);
            b.Tube(Vector3.Lerp(a, end, .6f), end, radius * .64f, radius * .64f, Steel.Shade(1.74f));
        }

        private void StriderLeg(Design design, int side, int faction, bool walker, Finish f)
        {
            int index = side < 0 ? 0 : 1;
            float x = side * LegRail(walker ? Role.Walker : Role.Commander);
            float bend = KneeOffset(faction);
            float r = walker ? .186f : faction == 1 ? .127f : .151f;
            float power = faction == 0 ? .49f : faction == 1 ? .62f : .87f;
            var thigh = new Forge();
            thigh.Tube(V(-r, 0, 0), V(r, 0, 0), r, r, Dark, 12, Steel);
            thigh.Tube(Vector3.zero, V(0, -LegHalf, bend), .77f * r, .52f * r, Joint, 10);
            thigh.Shell(0, f.Plate, f.Plate.Shade(1.11f), power,
                (-.505f, bend * .855f, .46f * r, .076f),
                (-.431f, bend * .73f, .81f * r, .129f),
                (-.258f, bend * .48f, 1.02f * r, .177f),
                (-.131f, bend * .24f, 1.07f * r, .167f),
                (-.042f, bend * .112f, .79f * r, .097f));
            for (int i = -1; i <= 1; i += 2)
            {
                float pin = i * r * .74f;
                StriderPiston(thigh, V(pin, -.041f, -bend * .41f), V(pin, -LegHalf, bend * .92f), .033f);
                thigh.Tube(V(pin, -.045f, -bend * .37f), V(pin, -.052f, .004f), .042f, .048f, Joint, 7);
            }
            thigh.Tube(V(side * r * .94f, -.174f, bend * .24f), V(side * r * 1.01f, -.317f, bend * .6f), .023f, .022f, f.Stripe, 6);
            Articulate(design, thigh, V(x, Hip, 0), Motion.Stride, index);

            var shin = new Forge();
            float cap = side * (r + .011f);
            shin.Tube(V(-cap, 0, 0), V(cap, 0, 0), .117f, .117f, Joint, 12, Dark);
            shin.Tube(V(cap, 0, 0), V(cap + side * .022f, 0, 0), .096f, .085f, f.Plate, 12, Steel);
            shin.Tube(V(cap, 0, 0), V(cap + side * .029f, 0, 0), .051f, .044f, f.Carbon, 8, f.Conduit);
            shin.Tube(Vector3.zero, V(0, -LegHalf, -bend), .78f * r, .49f * r, Dark, 10);
            shin.Shell(0, f.Plate, f.Plate.Shade(1.14f), power,
                (-.529f, -bend * .9f + .024f, .55f * r, .093f),
                (-.429f, -bend * .73f + .041f, .78f * r, .125f),
                (-.223f, -bend * .38f + .038f, 1.01f * r, .169f),
                (-.119f, -bend * .2f + .011f, .929f * r, .15f),
                (-.082f, -bend * .14f, .69f * r, .101f));
            shin.Shell(0, f.Plate, f.Stripe, power,
                (-.154f, .114f - bend * .227f, .46f * r, .071f),
                (-.013f, .108f, .837f * r, .111f),
                (.087f, .093f, .712f * r, .089f),
                (.135f, .062f, .464f * r, .061f));
            for (int i = -1; i <= 1; i += 2)
            {
                float pin = r * i * .71f;
                StriderPiston(shin, V(pin, -.014f, -.089f), V(pin, -LegHalf, -bend - .047f), .036f);
                shin.Tube(V(pin, -LegHalf, -bend - .052f), V(pin, -LegHalf, -bend), .04f, .046f, Joint);
            }
            StriderChannel(shin, V(side * r * .983f, -.209f, -bend * .353f + .084f),
                V(side * r * .715f, -.447f, -bend * .76f + .078f), side * Vector3.right, .044f, f);
            Articulate(design, shin, V(x, Hip - LegHalf, bend), Motion.Shin, index);

            var foot = new Forge();
            foot.Tube(V(-r, 0, 0), V(r, 0, 0), .095f, .095f, Joint, 12, f.Plate);
            foot.Hull(Chamfer, 0, -.05f, r * 1.08f, .204f, -Ankle, -.074f, Dark, Steel, .08f);
            foot.Loft(0, Joint, f.Plate, power,
                (-.259f, -.078f, .67f * r, .047f), (-.174f, -.04f, r, .082f), (-.059f, -.037f, r, .084f),
                (.094f, -.042f, .837f * r, .068f), (.17f, -.084f, .721f * r, .04f));
            for (int i = -1; i <= 1; i += 2)
            {
                float toe = i * r * .534f;
                float length = faction == 1 ? .44f : .36f;
                foot.Hull(Chamfer, toe, .223f, r * .48f, length * .39f, -Ankle, -.083f, Dark, Joint, .087f);
                foot.Loft(toe, Steel, f.Plate, power,
                    (.081f, -.032f, r * .39f, .045f), (.161f, -.041f, r * .519f, .069f),
                    (length * .77f, -.067f, r * .444f, .057f), (length, -.095f, r * .33f, .028f));
                foot.Box(toe, .225f, r * .29f, .013f, -.007f, .011f, Warning);
            }
            Articulate(design, foot, V(x, Ankle, 0), Motion.Foot, index);
        }

        private static void StriderVane(Forge b, Vector3 baseA, Vector3 baseB, Vector3 tip, float width, Alloy body, Alloy edge)
        {
            Vector3 offset = Vector3.Cross(baseB - baseA, tip - baseA).normalized * width;
            b.Face(baseA + offset, baseB + offset, tip, body, offset);
            b.Face(baseA - offset, baseB - offset, tip, body, -offset);
            b.Face(baseA + offset, baseA - offset, tip, edge, baseA - baseB);
            b.Face(baseB + offset, baseB - offset, tip, body.Shade(.65f), baseB - baseA);
            b.Face(baseA + offset, baseA - offset, baseB + offset, Joint, baseA - tip);
            b.Face(baseB - offset, baseA - offset, baseB + offset, Joint, baseA - tip);
        }

        private void Strider(Design design, bool walker, int faction, Finish f)
        {
            Forge b = design.Hull;
            float shoulder = walker ? .812f : faction == 1 ? .587f : .654f;
            float bulk = walker ? .566f : faction == 1 ? .362f : .416f;
            float depth = walker ? .383f : .297f;
            float power = faction == 0 ? .31f : faction == 3 ? .684f : .51f;
            design.Width = shoulder + .156f;
            design.Length = walker ? .822f : .587f;

            b.Shell(0, Joint, Steel, power,
                (1.174f, .02f, .164f, .138f), (1.244f, .012f, .312f, .229f),
                (Hip, 0, .343f, .254f), (1.404f, -.027f, .241f, .183f));
            b.Hull(Pierced, 0, .157f, .155f, .159f, 1.215f, 1.389f, f.Plate, f.Edge, .274f);
            b = new Forge();
            b.Tube(V(0, 1.34f, 0), V(0, 1.72f, .037f), .167f, .209f, Dark, 12);
            for (int i = 0; i < 4; i++)
            {
                float y = 1.397f + i * .066f;
                float width = .207f + i * .017f;
                b.Hull(Circle12, 0, i * .007f, width, width * .974f, y, y + .045f, Steel, Joint, .075f);
            }
            b.Shell(0, Joint, f.Plate, power,
                (1.556f, .031f, .218f, .18f), (1.697f, .075f, bulk * .82f, depth * .81f),
                (1.931f, .089f, bulk, depth), (2.062f, .069f, bulk * .957f, depth * .97f),
                (2.155f, .038f, bulk * .743f, depth * .747f));
            b.Loft(0, f.Carbon, f.Edge, power,
                (.113f, 1.883f, .148f, .208f), (.232f, 1.886f, .147f, .249f),
                (.363f, 1.902f, .124f, .197f), (.471f, 1.931f, .082f, .08f));
            b.Loft(0, f.Carbon, Steel, .42f, (.419f, 1.909f, .102f, .119f),
                (.48f, 1.921f, .087f, .103f), (.503f, 1.932f, .066f, .061f));
            b.Loft(0, Joint, Glass, .35f, (.499f, 1.932f, .046f, .054f), (.513f, 1.935f, .036f, .046f));
            b.Box(0, .513f, .026f, .003f, 1.939f, 1.954f, Lamp);
            b.Shell(0, Dark, Steel, .52f,
                (1.483f, -.198f, .146f, .13f), (1.659f, -.259f, .309f, .218f),
                (2.01f, -.309f, .305f, .219f), (2.146f, -.291f, .223f, .157f));
            for (int i = 0; i < 5; i++)
                b.Box(0, -.523f + i * .008f, .183f - i * .017f, .014f, 1.965f - i * .052f,
                    1.993f - i * .052f, i % 2 == 0 ? Steel : Joint);

            for (int side = -1; side <= 1; side += 2)
            {
                StriderLeg(design, side, faction, walker, f);
                StriderPiston(b, V(side * .196f, Hip, .109f), V(side * bulk * .81f, 1.857f, .127f), .05f);
                b.Tube(V(side * .269f, Hip, -.061f), V(side * .233f, 1.67f, -.249f), .033f, .038f, Dark);
                b.Tube(V(side * .127f, 1.37f, .212f), V(side * .25f, 1.724f, .165f), .022f, .024f, Joint);
                float x = side * bulk * .557f;
                b.Shell(x, f.Plate, f.Plate.Shade(1.14f), power,
                    (1.714f, .235f, bulk * .154f, .064f),
                    (1.881f, .269f, bulk * .428f, .129f),
                    (2.017f, .256f, bulk * .471f, .158f),
                    (2.105f, .174f, bulk * .403f, .138f),
                    (2.152f, .107f, bulk * .295f, .099f));
                StriderChannel(b, V(side * .079f, 1.89f, .452f), V(x, 2.016f, .419f),
                    Vector3.forward, walker ? .066f : .05f, f);
                b.Tube(V(side * .126f, 1.844f, .397f), V(x * 1.401f, 1.988f, .352f), .019f, .03f, f.Stripe, 6);
                float vent = x * 1.16f;
                b.Hull(Chamfer, vent, .378f, bulk * .173f, .071f, 1.829f, 1.951f, Joint, f.Plate, .15f);
                for (int slat = 0; slat < 3; slat++)
                    b.Box(vent, .445f, bulk * .119f, .01f, 1.862f + slat * .025f,
                        1.874f + slat * .025f, slat == 2 ? Steel : Dark);
                b.Tube(V(side * .266f, 1.951f, .023f), V(side * shoulder, 2.024f, 0), .143f, .153f, Joint, 12);
                b.Tube(V(side * bulk, 2.038f, .072f), V(side * shoulder, 1.904f, .078f), .042f, .051f, Steel);
                float arm = side * shoulder;
                float width = walker ? .161f : .124f;
                b.Shell(arm, Joint, Steel, .69f,
                    (ElbowHeight, ElbowReach, .79f * width, .092f), (1.688f, -.016f, width, .124f),
                    (1.918f, -.048f, 1.12f * width, .147f), (2.056f, .017f, 1.17f * width, .15f));
                b.Shell(arm, f.Plate, f.Plate.Shade(1.14f), power,
                    (1.644f, -.023f, width * .739f, .111f), (1.77f, -.013f, width * 1.14f, .17f),
                    (1.936f, -.04f, width * 1.27f, .19f), (1.989f, -.019f, width * .974f, .142f));
                StriderPiston(b, V(arm + side * width, 1.914f, .087f),
                    V(arm + side * width, ElbowHeight, ElbowReach), .037f);
                b.Tube(V(arm, 1.872f, -.21f), V(arm, 1.559f, -.152f), .032f, .028f, Dark);
                b.Tube(V(arm, 1.559f, -.152f), V(arm, ElbowHeight, ElbowReach), .028f, .022f, Dark);
                Vector3 elbow = V(arm, ElbowHeight, ElbowReach);
                Vector3 axle = Vector3.right * (side * width * 1.19f);
                b.Tube(elbow - axle, elbow + axle, .123f, .123f, Joint, 12, Steel);
                b.Tube(elbow + axle, elbow + axle * 1.12f, .084f, .071f, Dark, 10, f.Plate);
                b.Tube(elbow + axle, elbow + axle * 1.163f, .031f, .024f, Steel, 6, Warning);
                if (walker)
                {
                    b.Loft(side * .52f, Joint, Steel, .54f,
                        (-.752f, 1.523f, .107f, .064f), (-.52f, 1.564f, .204f, .107f),
                        (-.226f, 1.627f, .14f, .078f), (-.017f, 1.705f, .078f, .051f));
                    StriderPiston(b, V(side * .53f, 1.579f, -.462f), V(side * .251f, 1.996f, -.27f), .073f);
                }
                StriderMantle(b, faction, side, shoulder, walker, f);
            }
            if (walker)
            {
                if (faction == 1)
                    b.Tube(V(-.812f, 1.971f, .007f), V(-.726f, 2.206f, .307f), .116f, .14f, Steel, 10);
                StriderCrown(design, b, faction, f);
            }
            else StriderHelmet(design, b, faction, f);
            Articulate(design, b, Vector3.zero, Motion.Torso);
            StriderGauntlet(design, shoulder, faction, walker, f);
            if (!walker) EngineerArm(design, V(-shoulder, ElbowHeight, ElbowReach), .698f, f);
        }

        private void StriderHelmet(Design design, Forge b, int faction, Finish f)
        {
            bool visor = faction == 1 || faction == 2;
            float end = visor ? .549f : .488f;
            float power = faction == 0 ? .465f : .755f;
            b.Tube(V(0, 2.051f, .171f), V(0, 2.226f, .226f), .141f, .123f, Joint, 12);
            b.Loft(0, Dark, Glass, power,
                (.112f, 2.216f, .114f, .086f), (.263f, 2.196f, .157f, .116f),
                (.394f, 2.178f, .142f, .095f), (end, 2.154f, visor ? .051f : .106f, .048f));
            b.Loft(0, f.Plate, f.Plate.Shade(1.12f), power,
                (.052f, 2.237f, .087f, .066f), (.187f, 2.279f, .153f, .098f),
                (.289f, 2.284f, .176f, .098f), (.418f, 2.251f, .153f, .064f),
                (end + .017f, 2.211f, visor ? .047f : .131f, .019f));
            for (int s = -1; s <= 1; s += 2)
            {
                StriderChannel(b, V(s * .127f, 2.18f, .435f), V(s * .006f, 2.155f, end + .014f),
                    Vector3.forward, .042f, f);
                b.Tube(V(s * .117f, 2.217f, .259f), V(s * .176f, 2.217f, .259f), .082f, .063f, Steel, 10, Joint);
                b.Tube(V(s * .147f, 2.213f, .287f), V(s * .108f, 2.117f, .449f), .032f, .024f, f.Plate, 6);
            }
            if (faction == 0)
            {
                b.Tube(V(.066f, 2.269f, .399f), V(.066f, 2.267f, .47f), .034f, .029f, Joint, 8, Glass);
                for (int side = -1; side <= 1; side += 2)
                    b.Loft(side * .079f, f.Carbon, f.Edge, .47f,
                        (.034f, 2.305f, .031f, .026f), (.219f, 2.375f, .038f, .037f), (.364f, 2.334f, .029f, .016f));
            }
            else if (faction == 1)
                StriderVane(b, V(0, 2.24f, .449f), V(0, 2.123f, .412f), V(0, 2.095f, .617f), .034f, f.Plate, f.Stripe);
            else if (faction == 2)
                b.Loft(0, Steel, f.Stripe, .61f, (.051f, 2.322f, .03f, .017f), (.242f, 2.383f, .041f, .036f),
                    (.427f, 2.304f, .031f, .018f));
            else
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(V(s * .104f, 2.126f, .366f), V(s * .136f, 2.079f, .572f), .038f, .007f, f.Edge, 7);

            var scanner = new Forge();
            scanner.Tube(V(0, -.072f, 0), V(0, .069f, 0), .083f, .065f, Joint, 10);
            scanner.Loft(0, Joint, f.Plate, .51f, (-.072f, .077f, .107f, .037f),
                (.005f, .079f, .156f, .051f), (.065f, .074f, .147f, .037f));
            scanner.Box(0, .066f, .107f, .008f, .058f, .092f, f.Core);
            scanner.Hull(Pierced, 0, .004f, .081f, .045f, .113f, .138f, f.Carbon, f.Conduit);
            Articulate(design, scanner, V(0, 2.159f, -.326f), Motion.Beacon);
        }

        private void StriderCrown(Design design, Forge b, int faction, Finish f)
        {
            bool caldera = faction == 3;
            float tip = caldera ? .647f : .788f;
            b.Loft(0, Joint, f.Plate, .657f,
                (.072f, 2.123f, .207f, .153f), (.281f, 2.198f, .25f, .183f),
                (.497f, 2.147f, .225f, .124f), (tip, 2.031f, .084f, .043f));
            for (int side = -1; side <= 1; side += 2)
            {
                StriderChannel(b, V(side * .222f, 2.132f, .455f), V(side * .067f, 2.041f, tip),
                    V(side, 0, 1), .047f, f);
                StriderChannel(b, V(side * .096f, 2.361f, .288f), V(side * .084f, 2.264f, .497f),
                    Vector3.up, .047f, f);
                if (caldera)
                {
                    b.Tube(V(side * .171f, 2.205f, .335f), V(side * .274f, 2.336f, .519f), .086f, .056f, f.Plate);
                    b.Tube(V(side * .274f, 2.336f, .519f), V(side * .177f, 2.362f, .727f), .057f, .006f, f.Edge);
                }
                else
                    StriderVane(b, V(side * .095f, 2.185f, .521f), V(side * .186f, 2.212f, .217f),
                        V(side * .416f, 2.482f, -.422f), .042f, f.Plate, f.Stripe);
            }
            b.Shell(0, Joint, f.Plate, .94f, (1.675f, -.305f, .259f, .223f),
                (2.072f, -.325f, .361f, .383f), (2.297f, -.308f, .307f, .31f));
            b.Hull(Circle12, 0, -.308f, .263f, .263f, 2.289f, 2.328f, Steel, Dark, .071f);
            var rotor = new Forge();
            int petals = caldera ? 8 : 3;
            for (int i = 0; i < petals; i++)
            {
                float a = 360f * i / petals;
                float x = Mathf.Sin(a * Mathf.Deg2Rad) * .188f;
                float z = Mathf.Cos(a * Mathf.Deg2Rad) * .188f;
                if (caldera)
                {
                    var top = V(x * 1.25f, .121f + .028f * (i % 3), z * 1.25f);
                    rotor.Tube(V(x, -.039f, z), top, .061f, .05f, Steel, 8, Dark);
                    rotor.Tube(top, top + Vector3.up * .006f, .041f, .04f, f.Carbon, 8, f.Core);
                }
                else rotor.Hull(Pierced, x, z, .07f, .143f, -.048f, .078f, f.Carbon, f.Conduit, .24f, a + 41);
            }
            rotor.Hull(Circle8, 0, 0, .122f, .122f, -.081f, .107f, f.Carbon, f.Core);
            Articulate(design, rotor, V(0, 2.339f, -.308f), Motion.Beacon);
        }

        private static void StriderArch(Forge b, Vector3 front, Vector3 back, Vector3 crest, Vector3 tail,
            float width, Finish f)
        {
            Vector3 across = Vector3.right * width;
            Vector3 outer = crest - back;
            Vector3 inner = tail - front;
            Vector3 rim = Vector3.Lerp(crest, tail, .27f);
            Vector3 seat = Vector3.Lerp(front, back, .24f);
            Vector3 brace = Vector3.Lerp(crest, tail, .74f);
            Vector3 anchor = Vector3.Lerp(front, back, .77f);
            b.Quad(front - across, front + across, crest + across * .58f, crest - across * .58f, f.Edge, outer);
            b.Quad(back - across, back + across, tail + across * .58f, tail - across * .58f, f.Carbon, inner);
            b.Quad(crest - across * .58f, crest + across * .58f, tail + across * .58f, tail - across * .58f, f.Stripe, Vector3.up);
            b.Quad(seat - across, seat + across, rim + across * .58f, rim - across * .58f, f.Carbon, inner);
            b.Quad(anchor - across, anchor + across, brace + across * .58f, brace - across * .58f, f.Conduit, outer);
            Vector3 u = Vector3.Lerp(seat, rim, .86f);
            Vector3 v = Vector3.Lerp(anchor, brace, .86f);
            b.Quad(u - across * .64f, u + across * .64f, v + across * .64f, v - across * .64f, f.Carbon, Vector3.down);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 low = across * side;
                Vector3 high = low * .58f;
                b.Quad(front + low, seat + low, rim + high, crest + high, f.Plate, low);
                b.Quad(back + low, anchor + low, brace + high, tail + high, f.Plate, low);
                b.Quad(u + low * .64f, v + low * .64f, brace + high, rim + high, f.Edge, low);
            }
            StriderChannel(b, front, crest, Vector3.up, width * .54f, f);
        }

        private static void StriderMantle(Forge b, int faction, int side, float shoulder, bool walker, Finish f)
        {
            float x = side * shoulder;
            float r = walker ? .291f : .226f;
            float power = faction == 0 ? .29f : faction == 1 ? .41f : .68f;
            float rise = walker ? .069f : 0;
            b.Loft(x, f.Plate, f.Plate.Shade(1.14f), power,
                (-.433f, 1.977f, .57f * r, .116f), (-.254f, 2.023f, .951f * r, .182f + rise),
                (-.025f, 2.029f, 1.049f * r, .191f + rise), (.141f, 2.014f, .987f * r, .158f + rise),
                (.316f, 1.963f, .753f * r, .094f), (.39f, 1.937f, r * .488f, .053f));
            b.Tube(V(x - side * r * .63f, 2.026f, .083f), V(x + side * r * .945f, 2.014f, .093f),
                .129f, .121f, Joint, 12, Steel);
            b.Tube(V(x + side * r * .887f, 2.014f, .093f), V(x + side * r * 1.076f, 2.014f, .093f),
                .091f, .067f, f.Plate, 12, Dark);
            b.Tube(V(x + side * r * .948f, 2.014f, .093f), V(x + side * r * 1.097f, 2.014f, .093f),
                .033f, .027f, Joint, 8, Steel);
            float plate = x + side * r * .943f;
            b.Hull(Chamfer, plate, -.148f, .055f, .14f, 1.969f, 2.154f + rise, Joint, f.Edge, .16f);
            float outer = plate + side * .055f;
            b.Box(outer, -.148f, .009f, .091f, 2.018f, 2.107f + rise, f.Plate);
            for (int pin = -1; pin <= 1; pin += 2)
            {
                float z = -.148f + pin * .065f;
                b.Tube(V(outer, 2.043f, z), V(outer + side * .022f, 2.043f, z), .013f, .011f, Dark, 6, Steel);
                b.Box(outer, z, .012f, .014f, 2.076f + rise, 2.099f + rise, Warning);
            }
            b.Hull(Chamfer, x, .328f, r * .65f, .063f, 1.903f, 2.066f, f.Plate, f.Edge, .22f);
            b.Box(x, .388f, r * .37f, .012f, 1.967f, 2.015f, Dark);
            b.Box(x, .399f, r * .319f, .006f, 1.973f, 1.991f, f.Stripe);
            b.Quad(V(x - .026f, 2.218f + rise, .004f), V(x + .026f, 2.218f + rise, .004f),
                V(x + .026f, 2.175f + rise, .145f), V(x - .026f, 2.175f + rise, .145f), f.Stripe, Vector3.up);
            b.Quad(V(x - .026f, 2.175f + rise, .145f), V(x + .026f, 2.175f + rise, .145f),
                V(x + .026f, 2.059f, .316f), V(x - .026f, 2.059f, .316f), f.Stripe, Vector3.up);
            switch (faction)
            {
                case 0:
                    b.Loft(x, f.Carbon, f.Carbon, .47f,
                        (-.473f, 2.149f, .128f, .03f), (-.25f, 2.182f, .166f, .056f), (.041f, 2.191f, .118f, .037f));
                    for (int rail = -1; rail <= 1; rail += 2)
                    {
                        float dx = x + rail * .104f;
                        b.Loft(dx, Steel, f.Plate, .38f, (-.522f, 2.214f, .042f, .052f),
                            (-.251f, 2.225f, .067f, .074f), (.081f, 2.202f, .053f, .036f), (.213f, 2.121f, .043f, .021f));
                    }
                    StriderChannel(b, V(x, 2.237f, -.315f), V(x, 2.227f, .021f), Vector3.up, .053f, f);
                    b.Box(x, .39f, .089f, .011f, 1.921f, 1.954f, f.Carbon);
                    b.Box(x, .402f, .037f, .004f, 1.926f, 1.949f, Lamp);
                    b.Shell(side * .352f, f.Plate, Steel, .578f,
                        (1.63f, -.351f, .094f, .156f), (2.094f, -.389f, .157f, .192f),
                        (2.249f, -.413f, .116f, .135f));
                    float pod = side * .352f;
                    b.Shell(pod, f.Carbon, f.Plate, .38f,
                        (2.156f, -.395f, .124f, .142f), (2.287f, -.468f, .107f, .146f),
                        (2.475f, -.604f, .078f, .11f), (2.503f, -.632f, .069f, .074f));
                    StriderChannel(b, V(pod, 2.269f, -.307f), V(pod, 2.484f, -.5f), Vector3.up, .059f, f);
                    b.Hull(Chamfer, pod, -.632f, .05f, .061f, 2.495f, 2.515f, f.Carbon, Dark);
                    b.Post(pod, -.632f, 2.512f, 2.555f, .026f, Steel);
                    b.Tube(V(pod, 2.55f, -.632f), V(pod, 2.786f, -.681f), .009f, .004f, Joint, 5);
                    break;
                case 1:
                    float sweep = walker ? .698f : .317f;
                    float span = walker ? -1.247f : -.773f;
                    float tip = x + side * sweep;
                    StriderArch(b, V(x + side * .067f, 2.098f, .177f), V(x + side * .12f, 2.027f, -.263f),
                        V(tip, 2.254f + rise, span + .103f), V(tip, 2.17f + rise, span), r * .368f, f);
                    StriderArch(b, V(x - side * .083f, 2.158f, .118f), V(x - side * .104f, 2.089f, -.341f),
                        V(tip - side * .247f, 2.487f + rise, span + .117f),
                        V(tip - side * .247f, 2.397f + rise, span - .061f), r * .279f, f);
                    if (walker)
                        StriderVane(b, V(x, 2.24f, -.12f), V(tip - side * .247f, 2.48f, span),
                            V(tip - side * .31f, 2.971f, -.988f), .085f, f.Plate, f.Conduit);
                    StriderChannel(b, V(x, 2.161f + rise, .151f), V(x, 2.039f, .339f), Vector3.forward, .073f, f);
                    break;
                case 2:
                    b.Loft(x, Steel, f.Edge, .744f, (-.428f, 2.079f, .079f, .07f),
                        (-.185f, 2.192f, .132f, .079f), (.049f, 2.189f, .094f, .046f),
                        (.104f, 2.161f, .055f, .023f));
                    float fin = side * .419f;
                    StriderArch(b, V(fin, 2.066f, -.077f), V(fin, 1.971f, -.421f),
                        V(side * .555f, 2.704f, -.586f), V(side * .555f, 2.684f, -.746f), .086f, f);
                    StriderArch(b, V(x + side * .069f, 2.11f, .097f), V(x, 1.978f, -.404f),
                        V(x + side * .236f, 2.43f, -.449f), V(x + side * .236f, 2.384f, -.577f), .077f, f);
                    StriderChannel(b, V(x, 2.266f, -.19f), V(x, 2.231f, .061f), Vector3.up, .064f, f);
                    break;
                default:
                    for (int i = 0; i < (walker ? 4 : 3); i++)
                    {
                        float z = .167f - i * .157f;
                        float end = 2.192f + i * .073f + rise;
                        b.Shell(x, f.Carbon, i == 1 ? f.Stripe : f.Plate, .544f,
                            (1.967f, z, .966f * r, .132f), (2.087f + rise, z - .039f, r, .134f),
                            (end - .028f, z - .11f, .883f * r, .099f), (end, z - .128f, .726f * r, .082f));
                        b.Hull(Chamfer, x, z - .132f, .621f * r, .055f, end - .008f, end + .013f,
                            f.Carbon, f.Carbon, .105f);
                        b.Box(x, z - .131f, .468f * r, .028f, end + .011f, end + .017f, i == 1 ? f.Core : f.Conduit);
                        if (walker)
                            StriderVane(b, V(x + side * .186f, end - .024f, z - .115f),
                                V(x + side * .198f, end - .208f, z),
                                V(x + side * (.39f + i * .061f), end + .169f + i * .074f, z - .386f),
                                .085f, f.Plate, f.Conduit);
                    }
                    break;
            }
        }

        private void StriderGauntlet(Design design, float shoulder, int faction, bool walker, Finish f)
        {
            var arm = new Forge();
            int count = faction == 1 ? 3 : faction == 3 && walker ? 2 : 1;
            float width = walker ? .228f : .164f;
            float reach = walker ? 1.084f : .866f;
            arm.Loft(0, Joint, f.Plate, .532f,
                (-.15f, -.023f, .73f * width, .107f), (.069f, -.021f, width, .156f),
                (.286f, -.007f, .936f * width, .139f), (.435f, .004f, .68f * width, .085f));
            float crest = width * (walker ? .903f : .916f);
            arm.Loft(0, Joint, f.Plate, .31f,
                (.107f, .006f, width * .784f, crest * .713f),
                (.297f, .014f, width * 1.031f, crest),
                (reach * .543f, .013f, width, crest * .914f),
                (reach * .774f, .002f, width * .812f, crest * .54f));
            arm.Hull(Chamfer, 0, .326f, width * .739f, .099f, crest - .03f, crest + .031f, Joint, f.Stripe);
            for (int row = -1; row <= 1; row++)
                arm.Box(0, .324f + .04f * row, width * .48f, .011f, crest + .029f, crest + .047f, Steel);
            if (walker)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float edge = s * width * .934f;
                    arm.Loft(edge, Steel, f.Plate, .395f,
                        (.081f, .008f, .039f, .044f), (.28f, .013f, .053f, .145f),
                        (.609f, .011f, .058f, .124f), (.818f, 0, .041f, .065f));
                    FlightRail(arm, V(edge, .086f, .397f), V(edge * 1.48f, .132f, .894f),
                        V(edge * 1.17f, .034f, 1.604f), .087f, .125f, faction, f);
                    StriderVane(arm, V(edge, .117f, .424f), V(edge, .049f, .927f),
                        V(edge * 1.75f, .335f, .17f), .084f, f.Plate, f.Conduit);
                    for (int layer = 0; layer < 3; layer++)
                        arm.Box(edge + s * .047f, .321f + layer * .103f, .019f, .031f,
                            -.056f, .093f, layer == 2 ? Warning : Joint);
                }
                arm.Loft(0, f.Carbon, Steel, .307f,
                    (.658f, 0, width * .86f, .117f), (.727f, 0, width * .913f, .159f),
                    (.854f, 0, width * .926f, .154f), (.889f, 0, width * .89f, .107f));
            }
            var tips = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * width * (count == 2 ? .699f : .533f);
                float radius = width * (count == 1 ? .492f : count == 2 ? .297f : .254f);
                tips[i] = V(x, 0, reach * (walker ? 1.483f : 1) + .009f);
                arm.Tube(V(x, 0, .343f), tips[i] - Vector3.forward * .071f, radius, radius * .94f, Steel, 10, Dark);
                if (walker)
                {
                    arm.Loft(x, Joint, f.Plate, .31f,
                        (.811f, 0, radius, radius * 1.36f), (.913f, 0, radius, radius * 1.998f),
                        (1.083f, 0, radius, radius * 1.84f), (1.16f, 0, radius * .951f, radius * 1.04f));
                    arm.Box(x, 1.01f, radius * .723f, .043f, radius * 1.746f, radius * 2.056f, f.Stripe);
                    arm.Tube(V(x, 0, 1.29f), V(x, 0, 1.36f), radius * 1.04f, radius * 1.04f, Joint, 10);
                }
                EmitterCollar(arm, tips[i], reach * (walker ? .207f : .148f), radius, radius * (walker ? 1.824f : 1),
                    f.Plate, walker ? Dark : f.Core);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                StriderChannel(arm, V(s * width * .806f, crest * .961f, .301f),
                    V(s * width * .694f, crest * .689f, reach * .708f), Vector3.up, .033f, f);
                if (faction == 2)
                    StriderVane(arm, V(0, s * .084f, .352f), V(0, s * .143f, .21f),
                        V(0, s * .091f, reach * 1.08f), .061f, f.Edge, f.Stripe);
            }
            if (count > 1) (tips[0], tips[count / 2]) = (tips[count / 2], tips[0]);
            Articulate(design, arm, V(shoulder, ElbowHeight, ElbowReach), Motion.Gun, tips: tips);
            if (!walker) return;
            var claw = new Forge();
            claw.Loft(0, Steel, f.Plate, .774f, (-.135f, 0, .122f, .079f), (.119f, -.022f, .194f, .144f),
                (.314f, -.075f, .167f, .123f), (.453f, -.084f, .141f, .078f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wrist = V(s * .113f, -.084f, .391f);
                Vector3 knuckle = V(s * .184f, -.122f, .681f);
                Vector3 tip = V(s * .066f, -.335f, .976f);
                claw.Tube(wrist, knuckle, .084f, .067f, Steel);
                claw.Tube(knuckle - Vector3.right * .065f, knuckle + Vector3.right * .065f, .074f, .074f, Joint, 10, Steel);
                StriderVane(claw, knuckle + Vector3.up * .079f, knuckle - Vector3.up * .084f, tip, .053f, f.Plate, f.Conduit);
                StriderPiston(claw, wrist + Vector3.up * .053f, knuckle + Vector3.up * .054f, .027f);
            }
            Articulate(design, claw, V(-shoulder, ElbowHeight, ElbowReach), Motion.Flap);
        }

        private void Crawler(Design design, Spec d, int faction, Finish f)
        {
            design.Width = faction == 3 ? 1.08f : .942f;
            design.Length = 1.409f;
            Forge b = design.Hull;
            bool amphibious = d.Role == Role.Ark;
            float power = faction == 0 ? .414f : .783f;
            b.Loft(0, Joint, Steel, power,
                (-1.364f, .359f, .409f, .131f), (-1.146f, .341f, .594f, .187f),
                (-.386f, .341f, .646f, .207f), (.328f, .326f, .645f, .213f),
                (.937f, .319f, .554f, .157f), (1.387f, .337f, .342f, .062f));
            b.Loft(0, f.Plate, f.Plate.Shade(1.14f), power,
                (-.427f, .46f, .393f, .122f), (-.102f, .501f, .591f, .188f),
                (.437f, .501f, .605f, .177f), (.833f, .486f, .498f, .131f),
                (1.149f, .427f, .463f, .094f), (1.421f, .387f, .338f, .038f));
            b.Hull(Circle12, 0, .472f, .344f, .343f, .598f, .729f, Joint, Steel, .11f);
            b.Loft(0, Joint, f.Plate, .309f,
                (.839f, .598f, .227f, .045f), (.982f, .561f, .256f, .042f),
                (1.239f, .481f, .216f, .034f), (1.337f, .448f, .169f, .023f));
            CoolingSlots(b, V(0, .603f, .982f), V(0, .514f, 1.239f),
                Vector3.right * .162f, Vector3.right * .138f, Vector3.up * .022f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .52f;
                b.Shell(x, f.Plate, Steel, power,
                    (.399f, -.572f, .224f, .553f), (.59f, -.632f, .253f, .538f),
                    (.777f, -.578f, .207f, .364f), (.859f, -.54f, .163f, .243f));
                b.Hull(Circle12, x, -.54f, .183f, .183f, .849f, .918f, Joint, f.Plate);
                b.Loft(x * .869f, f.Plate, f.Plate.Shade(1.13f), .578f,
                    (-.19f, .516f, .121f, .105f), (.137f, .562f, .138f, .142f),
                    (.676f, .541f, .113f, .116f), (1.231f, .44f, .067f, .061f));
                b.Tube(V(x * .861f, .471f, 1.16f), V(x * .861f, .462f, 1.253f), .045f, .038f, f.Carbon, 10, f.Core);
                StriderChannel(b, V(x * .865f, .665f, .613f), V(x * .865f, .516f, 1.186f), Vector3.up, .065f, f);
                b.Panel(x, .181f, .062f, .161f, .693f, f);
                float rail = side * .199f;
                b.Tube(V(rail, .623f, .943f), V(rail, .525f, 1.234f), .015f, .014f, Steel, 6);
                b.Box(rail, .95f, .023f, .032f, .582f, .636f, Joint);
                b.Box(rail, 1.223f, .021f, .024f, .476f, .538f, Warning);
            }
            switch (faction)
            {
                case 2:
                    MeridianFloats(design, f);
                    break;
                case 3:
                    FurnaceSpine(design, f);
                    return;
                default:
                    FoundryPods(design, amphibious, f);
                    Cannon(design, V(0, .744f, .487f), 0, amphibious ? .303f : .392f,
                        amphibious ? 1.151f : 1.464f, amphibious ? .053f : .068f, f, 4, !amphibious);
                    break;
            }

            b.Hull(Chamfer, 0, -.867f, .332f, .51f, .39f, .581f, Steel, Dark, .068f);
            b.Chevrons(0, -1.106f, .587f, .076f, Warning, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .294f;
                b.Box(x, -.917f, .027f, .429f, .472f, .623f, Steel);
                for (int i = 0; i < 5; i++)
                    b.Box(x, -.577f - i * .176f, .019f, .057f, .62f, .632f, i == 4 ? f.Core : f.Conduit);
                var panel = new Forge();
                panel.Hull(Chamfer, 0, 0, .129f, .318f, -.048f, .053f, Joint, f.Plate, .062f);
                panel.Panel(0, .11f, .086f, .118f, .062f, f);
                panel.Hull(Pierced, 0, -.159f, .081f, .126f, .046f, .068f, f.Carbon, f.Core, .25f, 180);
                Articulate(design, panel, V(side * .13f, .632f, -.862f), Motion.Door, side);
            }
        }

        private static void FoundryTracks(Forge b, Forge belt, float x, float z, int side, Finish f)
        {
            b.Loft(x, Dark, Joint, .326f,
                (z - .665f, .192f, .154f, .045f), (z - .598f, .167f, .186f, .133f),
                (z - .494f, .166f, .186f, .148f), (z + .484f, .166f, .186f, .148f),
                (z + .621f, .176f, .179f, .098f), (z + .666f, .198f, .147f, .039f));
            for (int wheel = -2; wheel <= 2; wheel++)
            {
                float at = z + wheel * .224f;
                b.Tube(V(x, .139f, at), V(x + side * .198f, .139f, at), .109f, .109f, Dark, 12, Steel);
                b.Tube(V(x + side * .198f, .139f, at), V(x + side * .209f, .139f, at), .071f, .068f, Joint, 10, f.Plate);
            }
            for (int link = -5; link <= 5; link++)
                belt.Box(x, z + link * .10f, .204f, .036f, .002f, .038f, Steel);
            for (int end = -1; end <= 1; end += 2)
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * .41f;
                float y = .169f + Mathf.Sin(a) * .143f;
                float ring = z + end * (.511f + Mathf.Cos(a) * .156f);
                b.Box(x, ring, .195f, .018f, y - .021f, y + .021f, Joint);
                b.Box(x, ring + end * .019f, .121f, .011f, y - .007f, y + .007f, Steel);
            }
            b.Loft(x, Joint, f.Plate, .465f,
                (z - .657f, .333f, .164f, .045f), (z - .462f, .376f, .221f, .114f),
                (z - .073f, .405f, .231f, .149f), (z + .277f, .413f, .227f, .137f),
                (z + .537f, .384f, .215f, .115f), (z + .693f, .363f, .153f, .044f));
            for (int i = -2; i <= 2; i++)
            {
                float at = z + i * .236f;
                float upper = .497f - .034f * Mathf.Abs(i);
                b.Hull(Chamfer, x + side * .211f, at, .038f, .113f, .202f, upper,
                    i == 1 ? f.Stripe : f.Plate, Steel, .095f);
                b.Box(x + side * .243f, at, .008f, .039f, .259f, .273f, Dark);
            }
            float rail = x + side * .082f;
            b.Loft(rail, f.Carbon, f.Edge, .443f, (z - .536f, .454f, .078f, .064f),
                (z - .174f, .532f, .123f, .094f), (z + .337f, .513f, .107f, .066f),
                (z + .715f, .391f, .061f, .034f));
            StriderChannel(b, V(rail, .628f, z - .162f), V(rail, .583f, z + .34f), Vector3.up, .066f, f);
            StriderChannel(b, V(rail, .583f, z + .34f), V(rail, .432f, z + .698f), Vector3.up, .046f, f);
        }

        private void FoundryPods(Design design, bool amphibious, Finish f)
        {
            var b = design.Hull;
            var belt = new Forge();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .744f;
                if (amphibious)
                {
                    b.Loft(x, Joint, f.Plate, .537f,
                        (-1.382f, .215f, .164f, .122f), (-1.12f, .23f, .226f, .23f),
                        (-.51f, .255f, .239f, .255f), (.6f, .231f, .224f, .221f),
                        (1.141f, .282f, .174f, .193f), (1.573f, .369f, .047f, .062f));
                    b.Loft(x, f.Plate, Steel, .544f,
                        (-1.209f, .402f, .149f, .062f), (-.871f, .483f, .221f, .172f),
                        (-.19f, .471f, .212f, .164f), (.612f, .434f, .181f, .141f),
                        (1.409f, .393f, .067f, .066f));
                    b.Tube(V(x, .218f, -1.174f), V(x, .218f, -1.452f), .166f, .12f, Steel, 12, Joint);
                    b.Tube(V(x, .218f, -1.439f), V(x, .218f, -1.467f), .086f, .071f, Dark, 12, Steel);
                    b.Hull(Circle12, x, -.876f, .156f, .156f, .583f, .666f, Steel, Dark);
                    var impeller = new Forge();
                    for (int i = 0; i < 4; i++)
                        impeller.Box(0, 0, .126f, .013f, .001f, .017f, Steel, i * 45);
                    impeller.Post(0, 0, -.034f, .027f, .052f, f.Core);
                    Articulate(design, impeller, V(x, .668f, -.876f), Motion.Fan, side);
                    b.Loft(x, f.Carbon, f.Plate, .54f, (.169f, .523f, .144f, .076f),
                        (.473f, .57f, .168f, .075f), (1.132f, .472f, .126f, .087f),
                        (1.675f, .433f, .057f, .044f));
                    StriderChannel(b, V(x, .647f, .458f), V(x, .481f, 1.651f), Vector3.up, .078f, f);
                }
                else
                {
                    FoundryTracks(b, belt, x, -.742f, side, f);
                    FoundryTracks(b, belt, x, .742f, side, f);
                    b.Hull(Chamfer, x, 0, .173f, .144f, .184f, .411f, Steel, f.Plate);
                }
                float stack = amphibious ? .847f : .938f;
                float exhaust = side * .69f;
                b.Shell(exhaust, Steel, f.Plate, .54f,
                    (.391f, -.082f, .115f, .183f), (.627f, -.096f, .125f, .178f),
                    (.756f, -.134f, .087f, .137f));
                b.Shell(exhaust, f.Carbon, f.Plate, .36f, (.689f, -.113f, .087f, .152f),
                    (stack - .031f, -.163f, .123f, .149f), (stack, -.184f, .104f, .121f));
                b.Hull(Chamfer, exhaust, -.184f, .086f, .094f, stack - .016f, stack + .01f, Joint, f.Carbon);
                for (int i = -1; i <= 1; i++)
                    b.Box(exhaust, -.184f + i * .053f, .059f, .015f, stack + .004f, stack + .025f, Steel);
                float front = amphibious ? 1.237f : 1.327f;
                b.Box(x, front, .074f, .041f, .408f, .449f, Joint);
                b.Box(x, front + .041f, .043f, .007f, .418f, .439f, f.Core);
            }
            if (!amphibious) Articulate(design, belt, Vector3.zero, Motion.Drive);
            b.Shell(0, f.Plate, Steel, .39f,
                (.527f, -.114f, .263f, .195f), (.802f, -.153f, .226f, .169f),
                (.919f, -.19f, .168f, .121f));
            b.Hull(Chamfer, 0, -.153f, .247f, .149f, .876f, .979f, Glass, f.Plate, .141f);
            b.Hull(Chamfer, 0, -.151f, .262f, .153f, .965f, 1.012f, Steel, f.Plate, .092f);
            for (int i = -3; i <= 3; i++)
                b.Box(i * .053f, -.015f, .006f, .017f, .883f, .964f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float tower = side * .195f;
                b.Shell(tower, f.Carbon, f.Edge, .411f, (.988f, -.174f, .054f, .105f),
                    (1.142f, -.295f, .061f, .09f), (1.246f, -.424f, .036f, .05f));
                StriderChannel(b, V(tower, 1.041f, -.099f), V(tower, 1.238f, -.362f), Vector3.up, .043f, f);
            }
            var aerial = new Forge();
            aerial.Post(0, 0, -.098f, .017f, .032f, Steel);
            aerial.Hull(Chamfer, 0, 0, .129f, .041f, -.013f, .051f, f.Plate, f.Edge);
            aerial.Box(0, .039f, .091f, .007f, .002f, .033f, f.Core);
            Articulate(design, aerial, V(0, 1.097f, -.15f), Motion.Beacon);
        }

        private void MeridianFloats(Design design, Finish f)
        {
            var b = design.Hull;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .768f;
                b.Loft(x, Joint, f.Plate, .767f,
                    (-1.519f, .288f, .078f, .067f), (-1.253f, .314f, .164f, .174f),
                    (-.808f, .377f, .222f, .223f), (-.119f, .366f, .186f, .188f),
                    (.683f, .348f, .214f, .209f), (1.225f, .292f, .143f, .132f), (1.715f, .296f, .032f, .039f));
                for (int lift = -1; lift <= 1; lift += 2)
                {
                    float z = lift == 1 ? .763f : -.988f;
                    b.Shell(x, Steel, f.Plate, .91f,
                        (.106f, z, .183f, .205f), (.159f, z, .237f, .314f),
                        (.321f, z, .29f, .371f), (.49f, z, .273f, .351f), (.639f, z - .03f, .196f, .222f));
                    b.Hull(Circle12, x, z, .231f, .276f, .098f, .133f, f.Stripe, Steel);
                    b.Hull(Circle12, x, z - .027f, .163f, .163f, .631f, .666f, Steel, Joint, .084f);
                    b.Hull(Circle12, x, z - .027f, .124f, .124f, .663f, .681f, f.Carbon, f.Core, .089f);
                    b.Tube(V(x, .66f, z - .03f), V(x, .694f, z - .03f), .081f, .064f, f.Plate, 10, f.Carbon);
                }
                StriderArch(b, V(x, .511f, .229f), V(x, .472f, -.697f),
                    V(side * .991f, 1.413f, -.959f), V(side * .991f, 1.355f, -1.303f), .119f, f);
                StriderArch(b, V(x + side * .12f, .409f, .524f), V(x + side * .103f, .464f, .02f),
                    V(side * 1.162f, .962f, -.113f), V(side * 1.162f, .922f, -.352f), .074f, f);
                StriderChannel(b, V(x, .5f, 1.081f), V(x, .374f, 1.489f), Vector3.up, .067f, f);
            }
            b.Hull(Circle12, 0, -.214f, .182f, .182f, .603f, .811f, Steel, f.Plate);
            ScannerHead(design, V(0, .789f, -.214f), .331f, f, true);
            Cannon(design, V(0, .747f, .484f), 0, .338f, 1.492f, .062f, f, 4);
        }

        private void FurnaceSpine(Design design, Finish f)
        {
            var b = design.Hull;
            var pads = new Forge();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .717f;
                b.Loft(x, Dark, Joint, .737f,
                    (-1.405f, .237f, .082f, .135f), (-1.057f, .247f, .196f, .23f),
                    (-.36f, .267f, .217f, .26f), (.716f, .269f, .227f, .241f),
                    (1.187f, .304f, .123f, .169f), (1.333f, .34f, .046f, .067f));
                for (int i = -2; i <= 2; i++)
                {
                    float z = i * .474f;
                    float ridge = .931f - Mathf.Abs(i) * .109f;
                    float dx = x - side * i * i * .026f;
                    b.Shell(dx, f.Plate, i == 0 ? f.Stripe : f.Plate.Shade(1.12f), .827f,
                        (.207f, z, .169f, .167f), (.39f, z + .051f, .27f, .291f),
                        (ridge - .159f, z, .309f, .237f), (ridge - .058f, z - .096f, .207f, .199f),
                        (ridge, z - .209f, .074f, .126f));
                    b.Shell(dx, f.Carbon, f.Plate, .562f, (ridge - .105f, z - .093f, .166f, .136f),
                        (ridge + .02f, z - .149f, .141f, .133f), (ridge + .063f, z - .215f, .102f, .085f));
                    b.Hull(Chamfer, dx, z - .216f, .089f, .071f, ridge + .051f, ridge + .079f, f.Carbon, f.Core);
                    b.Box(dx, z - .216f, .09f, .009f, ridge + .072f, ridge + .084f, f.Carbon);
                    StriderPiston(b, V(dx + side * .139f, ridge - .119f, z), V(dx + side * .316f, .308f, z + .055f), .07f);
                    b.Shell(dx + side * .296f, Joint, f.Plate, .678f,
                        (.113f, z, .089f, .136f), (.198f, z + .025f, .145f, .204f),
                        (.367f, z, .116f, .16f), (.486f, z - .063f, .071f, .107f));
                    pads.Hull(Wedge, dx + side * .293f, z, .148f, .218f, .004f, .161f, Joint, Steel, .23f);
                }
                b.Tube(V(side * .312f, .387f, .83f), V(side * .426f, .31f, 1.224f), .122f, .093f, f.Plate, 10);
                b.Tube(V(side * .426f, .31f, 1.224f), V(side * .252f, .484f, 1.689f), .094f, .006f, f.Edge, 10);
                b.Tube(V(side * .194f, .512f, 1.061f), V(side * .212f, .494f, 1.21f), .047f, .041f, f.Carbon, 8, f.Core);
            }
            Articulate(design, pads, Vector3.zero, Motion.Drive);
            b.Shell(0, f.Plate, Steel, .855f,
                (.424f, -.412f, .371f, .881f), (.691f, -.461f, .469f, .819f),
                (.929f, -.426f, .438f, .619f), (1.122f, -.404f, .33f, .376f));
            b.Hull(Circle12, 0, -.404f, .301f, .301f, 1.067f, 1.149f, Joint, Dark);
            var ring = new Forge();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * .25f;
                ring.Hull(Carapace, Mathf.Sin(a) * .214f, Mathf.Cos(a) * .214f, .069f, .081f,
                    -.027f, .059f, f.Carbon, i % 2 == 0 ? f.Conduit : f.Edge, .18f, i * 45 + 31);
            }
            ring.Post(0, 0, -.052f, .109f, .121f, Joint);
            ring.Post(0, 0, .093f, .118f, .084f, f.Core);
            Articulate(design, ring, V(0, 1.162f, -.404f), Motion.Sweep);

            var coil = new Forge();
            coil.Loft(0, Steel, f.Plate, .853f,
                (-.366f, .043f, .14f, .137f), (-.171f, .068f, .322f, .208f),
                (.094f, .054f, .323f, .183f), (.331f, .053f, .21f, .119f));
            Vector3 outlet = V(0, .057f, 1.111f);
            coil.Tube(V(0, .057f, .139f), V(0, .057f, .616f), .176f, .146f, Joint, 12, Dark);
            coil.Tube(V(0, .057f, .543f), outlet - Vector3.forward * .072f, .146f, .118f, Steel, 12);
            coil.Tube(V(0, .057f, .692f), V(0, .057f, .788f), .156f, .146f, f.Conduit, 12);
            coil.Tube(V(0, .057f, .783f), V(0, .057f, .83f), .17f, .169f, Joint, 12);
            EmitterCollar(coil, outlet, .173f, .173f, .187f, f.Edge, f.Core);
            for (int i = 0; i < 6; i++)
            {
                float z = .243f + i * .057f;
                float r = .247f - i * .012f;
                coil.Tube(V(0, .057f, z), V(0, .057f, z + .031f), r, r, i % 2 == 0 ? f.Conduit : f.Carbon, 12);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                coil.Loft(side * .266f, f.Carbon, f.Plate, .514f,
                    (-.19f, .086f, .086f, .126f), (.093f, .091f, .113f, .199f),
                    (.408f, .084f, .088f, .172f), (.661f, .071f, .053f, .063f));
                FlightRail(coil, V(side * .264f, .075f, .238f), V(side * .396f, .116f, .71f),
                    V(side * .235f, .057f, 1.217f), .111f, .158f, 3, f);
                StriderVane(coil, V(side * .266f, .184f, .457f), V(side * .324f, .076f, .63f),
                    V(side * .487f, .44f, .047f), .108f, f.Plate, f.Conduit);
                StriderChannel(coil, V(side * .267f, .286f, .092f),
                    V(side * .266f, .253f, .417f), Vector3.up, .051f, f);
            }
            Articulate(design, coil, V(0, .794f, .472f), Motion.Gun, tip: outlet);
        }
    }
}
