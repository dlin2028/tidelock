using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        internal const int LeftWelder = -2, RightWelder = -3, WeldPoint = -4;

        readonly Dictionary<int, UnityEngine.Pose> deckPoses = new();

        readonly struct FactoryCycle
        {
            public readonly Spec Product;
            public readonly float Open, Assembly, Work, Carriage, Ramp, Deflector;

            public FactoryCycle(Spec product, float progress, float hold, float? ramp = null)
            {
                Product = product;
                Open = Mathf.Max(hold, Mathf.SmoothStep(0, 1, progress / .14f));
                Assembly = Mathf.InverseLerp(.08f, .84f, progress);
                Work = Mathf.SmoothStep(0, 1, progress / .08f) *
                    Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.84f, .91f, progress));
                Carriage = Assembly * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.91f, 1, progress));
                float release = Mathf.Max(hold, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, .98f, progress)));
                Ramp = ramp ?? release;
                Deflector = product != null && product.Layer != Layer.Air ? hold : release;
            }

            public static FactoryCycle Preview(float time, Branch branch)
            {
                float t = Mathf.Repeat(time, 5.6f);
                float progress = t < 4.4f ? t / 4.4f : 0;
                float hold = t < 4.4f ? 0 : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(4.85f, 5.5f, t));
                return new FactoryCycle(null, progress, hold, branch == Branch.Air ? 0 : null);
            }
        }

        FactoryCycle ProductionCycle(Unit factory)
        {
            float remaining = (factory.DoorOpenUntil - world.Tick + 1 - PoseAlpha) * World.Dt;
            float hold = factory.DoorOpenUntil > 0 ? Mathf.SmoothStep(1, 0, -remaining / .38f) : 0;
            float? ramp = factory.Def.HasGroundRamp ? 0 : null;
            if (factory.RampUnitId != 0)
            {
                // Only deploy after the exit is clear. The vehicle is still crossing the flat deck.
                ramp = hold;
                if (factory.Def.Factory == Branch.Air) hold = 0;
                if (ramp > 0 && world.Get(factory.RampUnitId) is Unit departing && departing.Launch != null)
                {
                    float age = (world.Tick - 1 - departing.Birth + PoseAlpha) * World.Dt;
                    ramp = Mathf.SmoothStep(0, 1, age / .24f);
                    if (Vector2.Distance(departing.Pos, departing.Launch.Start) < 2 * departing.Def.Radius)
                        return new FactoryCycle(null, 0, hold, ramp);
                }
            }
            if (factory.Project > 0 && factory.Upgrade.Length == 0 && factory.Enhancing == Enhancement.None &&
                factory.Queue.Count > 0 && world.Specs.TryGetValue(factory.Queue[0], out var product) &&
                product.ProducedBy(factory.Def))
            {
                float start = Mathf.Min(factory.PrevProject, factory.Project);
                return new FactoryCycle(product, Mathf.Lerp(start, factory.Project, PoseAlpha), hold, ramp);
            }
            return new FactoryCycle(null, 0, hold, ramp);
        }

        static bool PoseFactory(Part part, FactoryCycle cycle, ref Vector3 pivot, ref Quaternion local)
        {
            switch (part.Motion)
            {
                case Motion.Door:
                    pivot.x += part.Index * cycle.Open * .32f * part.TravelScale;
                    return true;
                case Motion.Hoist:
                    float across = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, .5f, cycle.Assembly));
                    float park = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.63f, .91f, cycle.Assembly));
                    pivot.x += -2 * part.Pivot.x * across * park;
                    return true;
                case Motion.Fabricator:
                    pivot += part.Axis * cycle.Carriage;
                    local = Quaternion.AngleAxis(part.Index * Mathf.Lerp(-73, 12, cycle.Work), Vector3.forward);
                    return true;
                case Motion.Tool:
                    float sweep = 48 - 22 * cycle.Assembly + 6 * Mathf.Sin(22 * cycle.Assembly);
                    local = Quaternion.Euler(8 + cycle.Work * 13, -Mathf.Sign(pivot.x) * sweep * cycle.Work, 0);
                    return true;
                case Motion.Ramp:
                    float extension = Mathf.SmoothStep(0, 1, cycle.Ramp / .55f);
                    pivot.z += part.Axis.z * extension;
                    pivot.y -= .045f * (1 - extension);
                    local = Quaternion.AngleAxis(part.Axis.x * Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(.55f, 1, cycle.Ramp)), Vector3.right);
                    return true;
                case Motion.DockGate:
                    pivot.x += part.Index * .414f * cycle.Open;
                    return true;
                case Motion.Deflector:
                    local = Quaternion.AngleAxis(part.Index * cycle.Deflector * 69, Vector3.right);
                    return true;
                default:
                    return false;
            }
        }

        UnityEngine.Pose DeckPose(Unit factory, World.FactoryBay bay, UnityEngine.Pose deck)
        {
            float yaw = Mathf.LerpAngle(factory.PrevFacing, factory.Facing, PoseAlpha);
            Quaternion tilt = deck.rotation * Quaternion.Euler(0, -yaw, 0);
            Vector2 offset = bay.Position - Vector2.Lerp(factory.Prev, factory.Pos, PoseAlpha);
            float rise = bay.Height - Mathf.Lerp(factory.PrevHeight, factory.Y, PoseAlpha);
            return new UnityEngine.Pose(deck.position + tilt * V(offset.x, rise, offset.y),
                tilt * Quaternion.Euler(0, bay.Facing, 0));
        }

        void DrawFactoryProject(Camera camera, Unit factory, UnityEngine.Pose deck, FactoryCycle cycle, Color tint, float alpha)
        {
            if (cycle.Assembly <= 0) return;
            Spec product = cycle.Product;
            var bay = new World.FactoryBay(factory, product, PoseAlpha);
            var pose = DeckPose(factory, bay, deck);
            if (product.Layer == Layer.Air)
                pose.position += pose.rotation * Vector3.up * (GearDrop(product) * bay.Scale);
            Design design = GetDesign(product, 0);
            Bounds bounds = design.SelectionBounds;
            if (product.Layer == Layer.Air) bounds.Encapsulate(V(0, -.32f - GearDrop(product), 0));

            Vector3 point = Vector3.Lerp(bounds.min, bounds.max, cycle.Assembly);
            point.x = 0;
            Vector3 seam = pose.position + pose.rotation * (point * bay.Scale);
            Vector3 normal = pose.rotation * V(0, .55f, 1).normalized;
            bool assembling = cycle.Assembly < 1;
            Vector4 plane = assembling ? new Vector4(normal.x, normal.y, normal.z, 1) : default;
            var state = new Vector4(alpha, Vector3.Dot(normal, seam), assembling ? -1 : 1, factory.Powered ? 1 : .57f);
            tint.a = factory.Power > 0 ? 1 : 0;
            bool small = bay.Scale * camera.pixelHeight < 27 * camera.orthographicSize;
            Vector3 size = Vector3.one * bay.Scale;
            DrawConstruction(camera, design, Matrix4x4.TRS(pose.position, pose.rotation, size), tint, state, small, plane,
                floats: factory.Def.Factory == Branch.Naval && factory.Def.Building ? 1 : 0);
            if (!small && product.Layer == Layer.Air && !design.Skids)
                DrawGear(camera, product, pose.position, pose.rotation, size, tint, state, 1, plane);
            if (assembling && factory.Power > 0 && !factory.Paused)
                outlets[(factory.Id, WeldPoint)] = new Outlet(WeldPoint, seam, pose.rotation * Vector3.right);
        }

        static void DepartureAttitude(Unit unit, float t, ref float y, ref float pitch, ref float roll, ref float gear)
        {
            float free = Mathf.SmoothStep(0, 1, t / .34f);
            y = Mathf.Lerp(unit.Launch.Deck, y, free);
            pitch *= free;
            roll *= free;
            if (unit.Layer == Layer.Air)
            {
                float rotate = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .67f, t));
                gear = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.57f, .94f, t));
                pitch = unit.Def.FixedWing
                    ? Mathf.Lerp(-12 * rotate, pitch, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.69f, 1, t)))
                    : pitch * rotate;
                roll *= rotate;
            }
            else
            {
                float run = Vector2.Distance(unit.Prev, unit.Pos);
                float slope = Mathf.Atan2(unit.PrevHeight - unit.Y, Mathf.Max(.01f, run)) * Mathf.Rad2Deg;
                float descend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .56f, t))
                    * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.66f, .91f, t));
                pitch += Mathf.Clamp(slope, -12, 18) * descend;
            }
        }

        void LeaveDeck(Unit unit, float t, ref Vector3 position, ref Quaternion orientation)
        {
            FactoryLaunch launch = unit.Launch;
            if (!deckPoses.TryGetValue(launch.FactoryId, out var deck)) return;
            Unit factory = world.Get(launch.FactoryId);
            var bay = new World.FactoryBay(factory, unit.Def, PoseAlpha);
            var cradle = DeckPose(factory, bay, deck);
            float contact = Mathf.SmoothStep(1, 0, t / .65f);
            Vector3 travel = V(position.x - launch.Start.x, position.y - launch.Deck, position.z - launch.Start.y);
            if (world.Tick - 1 == unit.Birth) travel = Vector3.zero;
            position = Vector3.Lerp(position, cradle.position + travel, contact);
            orientation = Quaternion.Slerp(orientation, cradle.rotation, contact);
        }

        // Keep the outer edge on the terrain even if the factory sits on a slope.
        void FitRamp(Unit factory, Part part, FactoryCycle cycle, Vector3 hinge, Quaternion deck,
            ref Quaternion rotation, ref Vector3 size)
        {
            float lowered = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, cycle.Ramp));
            if (lowered <= 0) return;
            float sign = Mathf.Sign(part.Axis.z);
            if (world.Get(factory.RampUnitId)?.Launch?.Ramp is not FactoryRamp ramp)
            {
                Vector3 axis = deck * Vector3.forward * sign;
                ramp = new FactoryRamp(factory, P(axis.x, axis.z).normalized, world.Map);
            }
            Vector3 slope = V(ramp.Foot.x, ramp.Ground, ramp.Foot.y) - hinge;
            rotation = Quaternion.Slerp(deck, Quaternion.LookRotation(slope * sign, deck * Vector3.up), lowered);
            size.z = Mathf.Lerp(size.z, slope.magnitude / Mathf.Abs(part.Axis.z), lowered);
        }

        void RideRamp(Unit unit, FactoryRamp ramp, Vector2 point, float halfLength,
            ref Vector3 position, ref Quaternion orientation)
        {
            var launch = unit.Launch;
            Vector3 hinge = V(ramp.Hinge.x, launch.Deck, ramp.Hinge.y);
            Vector3 foot = V(ramp.Foot.x, ramp.Ground, ramp.Foot.y);
            Vector3 forward = V(ramp.Forward.x, 0, ramp.Forward.y);
            Vector3 deckForward = forward, up = Vector3.up;
            if (deckPoses.TryGetValue(launch.FactoryId, out var deck))
            {
                float radius = world.Get(launch.FactoryId).Def.Radius;
                deckForward = deck.rotation * Vector3.back;
                up = deck.rotation * Vector3.up;
                hinge = deck.position + radius * (up * FactoryRamp.Level(true) -
                    deckForward * (FactoryRamp.Pivot(true) * FactoryRamp.FoundryProfile.z));
            }

            Vector3 Contact(float distance)
            {
                if (distance <= 0) return hinge + distance * deckForward;
                if (distance < ramp.Run) return Vector3.Lerp(hinge, foot, distance / ramp.Run);
                Vector3 ground = foot + forward * (distance - ramp.Run);
                ground.y = world.Map.Height(P(ground.x, ground.z));
                if (unit.Def.Pontoons) ground.y = Mathf.Max(-Spec.PontoonDraft * unit.Def.Radius, ground.y);
                return ground;
            }

            // Sample both ends of the tracks. Pivot over the crest and bridge the inside corner at the foot.
            float along = ramp.Along(point);
            float axle = halfLength * .72f;
            Vector3 front = Contact(along + axle), back = Contact(along - axle);
            position = Contact(along);
            position.y = Mathf.Max(position.y, (front.y + back.y) * .5f);
            orientation = Quaternion.LookRotation(front - back, up);
            float clear = Mathf.InverseLerp(ramp.Run, ramp.Run + axle, along);
            if (unit.Layer == Layer.Hover && !unit.Def.Pontoons)
                position.y = Mathf.Lerp(position.y, Mathf.Max(0, position.y) + .35f + unit.Def.Radius * .13f, clear);
            if (clear > 0)
            {
                Quaternion ground = SurfaceTilt(point, Mathf.Max(.42f, unit.Def.Radius * .65f), unit.Layer == Layer.Hover);
                orientation = Quaternion.Slerp(orientation, ground * Quaternion.LookRotation(forward), clear);
            }
        }

        void FoundryHoist(Design design, Finish f)
        {
            var b = new Forge();
            var enamel = f.Edge.Shade(1.16f);
            const float bridge = 0;
            const float trolley = 0;
            b.Hull(Chamfer, trolley, bridge, .167f, .112f, 1.113f, 1.184f, Joint, Steel);
            b.Hull(Chamfer, trolley, bridge, .132f, .081f, .953f, .999f, Steel, Warning);
            b.Box(trolley, bridge, .096f, .067f, .936f, .959f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float z = bridge + s * .09f;
                b.Box(trolley, z, .159f, .026f, 1.154f, 1.248f, Warning);
                b.Box(trolley, z + s * .027f, .132f, .004f, 1.179f, 1.221f, Joint);
                for (int i = -2; i <= 2; ++i)
                {
                    float x = trolley + i * .048f, face = z + s * .032f;
                    b.Quad(V(x - .022f, 1.179f, face), V(x, 1.179f, face),
                        V(x + .022f, 1.221f, face), V(x, 1.221f, face), Warning, s * Vector3.forward);
                }
                b.Tube(V(trolley - .122f, 1.12f, z), V(trolley + .122f, 1.12f, z), .041f, .041f, Steel, 10);
                for (int j = -1; j <= 1; j += 2)
                {
                    float x = trolley + j * .118f;
                    b.Tube(V(x, 1.12f, z), V(x + j * .018f, 1.12f, z), .052f, .052f, Joint, 10, enamel);
                    b.Tube(V(trolley + j * .099f, 1.119f, z), V(trolley + j * .064f, .992f, bridge + s * .042f),
                        .007f, .007f, Piston, 6);
                }
                b.Box(trolley, bridge + s * .08f, .071f, .005f, .968f, .982f, Hot);
            }
            Articulate(design, b, V(-.426f, 0, -1.218f), Motion.Hoist);
        }

        void FactoryEquipment(Design design, Spec d, Finish f)
        {
            bool rear = !d.Building && d.Factory != Branch.Air;
            bool dock = d.Building && d.Factory == Branch.Naval;
            bool carrier = !d.Building && !rear;
            float lane = World.AircraftDeckSide(d);
            float rail = rear ? .296f : carrier ? .193f : dock ? .455f : .47f;
            float level = rear ? .63f : carrier ? World.AircraftDeckLevel(d) + .014f : dock ? .24f : .255f;
            float start = rear ? -.52f : carrier ? -.44f : dock ? .32f : .12f;
            float end = rear ? -1.28f : carrier ? .44f : dock ? .994f : .81f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = lane + side * rail;
                var head = new Forge();
                float arm = carrier ? .086f : .165f;
                head.Tube(V(0, 0, -.057f), V(0, 0, .057f), .028f, .028f, Joint, 8, f.Edge);
                for (int j = -1; j <= 1; j += 2)
                {
                    head.Box(0, j * .024f, .014f, .008f, 0, arm, f.Plate);
                    head.Box(0, j * .024f, .015f, .009f, arm * .49f, arm * .58f, Warning);
                }
                head.Hull(Chamfer, 0, 0, .035f, .043f, arm - .008f, arm + .031f, Steel, f.Stripe);
                if (!d.Building)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        float z = .039f * j;
                        head.Tube(V(0, 0, z), V(0, arm, z), .009f, .009f, Piston, 8);
                        head.Tube(V(0, .013f, z), V(0, arm * .49f, z), .016f, .014f, Dark, 8, Steel);
                    }
                    head.Box(0, 0, .021f, .037f, arm + .031f, arm + .04f, Hot);
                }
                var tip = V(-side * .072f, arm + .014f, 0);
                head.Tube(V(0, tip.y, 0), tip, .017f, .009f, Joint, 8, f.Core);
                float center = (start + end) * .5f, run = Mathf.Abs(end - start) * .5f + .052f;
                design.Hull.Box(x, center, .024f, run, level - .055f, level - .005f, Joint);
                for (int j = -1; j <= 1; j += 2)
                    design.Hull.Box(x + j * .011f, center, .004f, run, level - .006f, level + .002f, Steel);
                Articulate(design, head, V(x, level + .024f, start), Motion.Fabricator, side, Vector3.forward * (end - start), tip);
                if (!dock) continue;
                var gate = new Forge();
                gate.Box(0, 0, .214f, .028f, -.12f, .156f, f.Plate);
                gate.Box(0, 0, .216f, .035f, .152f, .163f, Steel);
                for (int j = -4; j <= 4; ++j)
                {
                    gate.Box(.045f * j, .03f, .006f, .006f, -.008f, .154f, Joint);
                    gate.Box(.045f * j, 0, .009f, .028f, .163f, .165f, Warning, 28);
                }
                gate.Box(-side * .202f, 0, .008f, .018f, .161f, .178f, f.Core);
                Articulate(design, gate, V(side * .216f, 0, 1.06f), Motion.DockGate, side);
            }
            if (dock) return;

            var plate = new Forge();
            if (d.Factory == Branch.Air)
            {
                int sign = carrier ? 1 : -1;
                float width = carrier ? .18f : .36f;
                float z = -sign * .085f;
                plate.Box(0, z, width, .085f, -.014f, .006f, Steel);
                for (int j = -2; j <= 2; j++)
                {
                    plate.Box(j * width * .38f, z, width * .16f, .067f, .006f, .013f, Joint);
                    plate.Box(j * width * .38f, 1.8f * z, width * .14f, .012f, .013f, .019f, Warning);
                }
                float y = carrier ? World.AircraftDeckLevel(d) : FactoryRamp.Runway;
                Articulate(design, plate, V(lane, y + .018f, carrier ? -.66f : -.106f), Motion.Deflector, sign);
                if (carrier) return;
                plate = new Forge();
            }

            float span = FactoryRamp.Span(rear);
            float length = FactoryRamp.Length(rear);
            plate.Box(0, length * .5f, span, Mathf.Abs(length) * .5f, -.043f, -.012f, Joint);
            const int treads = 14;
            for (int i = 0; i < treads; ++i)
            {
                float z = length * ((i + .5f) / treads);
                plate.Box(0, z, span * .935f, Mathf.Abs(length) * .446f / treads, -.013f, 0, Steel);
                for (int side = -1; side <= 1; side += 2)
                    plate.Box(side * span * .963f, z, .011f, Mathf.Abs(length) * .49f / treads, -.013f, .004f, i % 2 == 0 ? Warning : Joint);
            }
            if (rear)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * .184f;
                    design.Hull.Box(x, -.909f, .014f, .427f, .579f, .591f, Warning);
                    plate.Box(x, length * .5f, .014f, Mathf.Abs(length) * .5f, 0, .002f, Warning);
                    for (int i = 0; i < 6; ++i)
                    {
                        float z = -.61f - i * .139f;
                        design.Hull.Box(x, z, .012f, .032f, .591f, .593f, Lamp);
                        plate.Box(x, z + .50f, .012f, .032f, .002f, .004f, Lamp);
                    }
                }
            }
            float hinge = FactoryRamp.Pivot(rear);
            float hingeLevel = d.Factory == Branch.Air ? FactoryRamp.Runway :
                d.Factory == Branch.Land ? FactoryRamp.Level(rear) : .588f;
            Articulate(design, plate, V(0, hingeLevel, hinge - length), Motion.Ramp,
                axis: V(FactoryRamp.Angle(rear), 0, length));
        }
    }
}
