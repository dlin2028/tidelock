using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        internal const int LeftWelder = -2, RightWelder = -3, WeldPoint = -4;

        // A moving factory draws before its products. Only use decks visible to this camera.
        readonly Dictionary<int, UnityEngine.Pose> deckPoses = new();

        readonly struct FactoryCycle
        {
            public readonly Spec Product;
            public readonly float Open, Assembly, Work, Release;

            public FactoryCycle(Spec product, float progress, float hold)
            {
                Product = product;
                float doors = Mathf.SmoothStep(0, 1, progress / .14f);
                Open = Mathf.Max(hold, doors);
                Assembly = Mathf.InverseLerp(.08f, .9f, progress);
                Work = doors * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.90f, .99f, progress));
                Release = Mathf.Max(hold, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, .98f, progress)));
            }
        }

        FactoryCycle ProductionCycle(Unit factory)
        {
            // A new queue item can start while the previous load is still on the ramp.
            float remaining = (factory.DoorOpenUntil - world.Tick + 1 - PoseAlpha) * World.Dt;
            float hold = factory.DoorOpenUntil > 0 ? Mathf.SmoothStep(0, 1, remaining / .38f) : 0;
            if (factory.Project > 0 && factory.Upgrade.Length == 0 && factory.Enhancing == Enhancement.None &&
                factory.Queue.Count > 0 && world.Specs.TryGetValue(factory.Queue[0], out var product) &&
                product.MadeAt == factory.Def.Factory)
            {
                float start = Mathf.Min(factory.PrevProject, factory.Project);
                return new FactoryCycle(product, Mathf.Lerp(start, factory.Project, PoseAlpha), hold);
            }
            return new FactoryCycle(null, 0, hold);
        }

        static bool PoseFactory(Part part, FactoryCycle cycle, ref Vector3 pivot, ref Quaternion local)
        {
            switch (part.Motion)
            {
                case Motion.Door:
                    pivot.x += part.Index * cycle.Open * .32f;
                    return true;
                case Motion.Fabricator:
                    pivot += part.Axis * (cycle.Assembly * cycle.Work);
                    local = Quaternion.AngleAxis(part.Index * Mathf.Lerp(-73, 12, cycle.Work), Vector3.forward);
                    return true;
                case Motion.Tool: // The shipyard cranes slew over the slip, then park alongside it.
                    float sweep = 48 - 22 * cycle.Assembly + 6 * Mathf.Sin(22 * cycle.Assembly);
                    local = Quaternion.Euler(8 + cycle.Work * 13, -Mathf.Sign(pivot.x) * sweep * cycle.Work, 0);
                    return true;
                case Motion.Ramp:
                    // The deck extension slides out of a pocket before its outer edge drops.
                    pivot.z += part.Axis.z * cycle.Release;
                    pivot.y -= .045f * (1 - cycle.Release);
                    local = Quaternion.AngleAxis(part.Axis.x * Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(.55f, 1, cycle.Release)), Vector3.right);
                    return true;
                case Motion.DockGate:
                    pivot.x += part.Index * .414f * cycle.Open;
                    return true;
                case Motion.Deflector:
                    local = Quaternion.AngleAxis(part.Index * cycle.Release * 69, Vector3.right);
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
            Design design = GetDesign(product, 0);
            Bounds bounds = design.SelectionBounds;
            if (product.Layer == Layer.Air) bounds.Encapsulate(V(0, -.32f, 0));

            // A tilted cutting plane exposes the chassis first, then sweeps toward the nose.
            // Share one world plane across the body, articulated parts, landing gear and shadows.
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
            DrawConstruction(camera, design, Matrix4x4.TRS(pose.position, pose.rotation, size), tint, state, small, plane);
            if (!small && product.Layer == Layer.Air)
                DrawGear(camera, pose.position, pose.rotation, size, tint, state, 1, plane);
            if (assembling && factory.Power > 0 && !factory.Paused)
                outlets[(factory.Id, WeldPoint)] = new Outlet(WeldPoint, seam, pose.rotation * Vector3.right);
        }

        static void DepartureAttitude(Unit unit, float t, ref float y, ref float pitch, ref float roll, ref float gear)
        {
            // Begin hover lift and wave motion as the completed unit starts moving.
            float free = Mathf.SmoothStep(0, 1, t / .34f);
            y = Mathf.Lerp(unit.Launch.Deck, y, free);
            pitch *= free;
            roll *= free;
            if (unit.Layer == Layer.Air)
            {
                float rotate = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .67f, t));
                gear = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.57f, .94f, t));
                pitch = Mathf.Lerp(-12 * rotate, pitch, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.69f, 1, t)));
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
            // Follow the moving deck at release. Blend out its contribution as the unit gains speed.
            float contact = Mathf.SmoothStep(1, 0, t / .65f);
            Vector3 travel = V(position.x - launch.Start.x, position.y - launch.Deck, position.z - launch.Start.y);
            if (world.Tick - 1 == unit.Birth) travel = Vector3.zero;
            position = Vector3.Lerp(position, cradle.position + travel, contact);
            orientation = Quaternion.Slerp(orientation, cradle.rotation, contact);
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
                head.Tube(V(0, 0, -.073f), V(0, 0, .073f), .043f, .043f, Joint, 8, f.Edge);
                head.Box(0, 0, .029f, .044f, 0, arm, f.Plate);
                head.Box(0, 0, .034f, .047f, arm * .42f, arm * .62f, Warning);
                head.Hull(Chamfer, 0, 0, .051f, .069f, arm - .014f, arm + .043f, Steel, f.Stripe);
                var tip = V(-side * .072f, arm + .014f, 0);
                head.Tube(V(0, tip.y, 0), tip, .033f, .025f, Joint, 8, f.Core);
                design.Hull.Box(x, (start + end) * .5f, .032f, Mathf.Abs(end - start) * .5f + .052f, level - .055f, level, Steel);
                Articulate(design, head, V(x, level + .024f, start), Motion.Fabricator, side, Vector3.forward * (end - start), tip);
                if (!dock) continue;
                var gate = new Forge();
                gate.Box(0, 0, .214f, .043f, -.12f, .161f, f.Plate);
                gate.Box(0, 0, .216f, .047f, .15f, .176f, Steel);
                for (int j = -2; j <= 2; ++j)
                {
                    gate.Box(.081f * j, .046f, .024f, .011f, .006f, .146f, Joint);
                    gate.Box(.081f * j, 0, .021f, .039f, .176f, .181f, Warning, 28);
                }
                gate.Box(-side * .189f, 0, .021f, .052f, .07f, .19f, f.Core);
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
                float y = carrier ? World.AircraftDeckLevel(d) : .222f;
                Articulate(design, plate, V(lane, y + .018f, carrier ? -.66f : -.106f), Motion.Deflector, sign);
                return;
            }

            float span = rear ? .259f : .391f;
            float length = rear ? -.87f : .49f;
            plate.Box(0, length * .5f, span, Mathf.Abs(length) * .5f, -.043f, -.012f, Joint);
            for (int i = 0; i < 8; ++i)
            {
                float z = length * ((i + .5f) / 8);
                plate.Box(0, z, span * .92f, Mathf.Abs(length) * .051f, -.013f, 0, Steel);
                for (int side = -1; side <= 1; side += 2)
                    plate.Box(side * span * .935f, z, .021f, Mathf.Abs(length) * .06f, -.01f, .008f, i % 2 == 0 ? Warning : Joint);
            }
            float hinge = rear ? -1.33f : .918f;
            Articulate(design, plate, V(0, rear ? .588f : .202f, hinge - length), Motion.Ramp,
                axis: V(rear ? -39 : 25, 0, length));
        }
    }
}
