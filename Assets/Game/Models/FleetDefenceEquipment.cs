using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void WallOutfit(Forge b, Finish f)
        {
            // Recess the inspection steps between the rear conduit runs.
            // The upper rung follows the taper below the sliding beacon.
            for (int i = 0; i < 3; i++)
            {
                float y = .246f + i * .214f;
                float rear = -.405f + i * .052f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = .166f + side * .072f;
                    b.Box(x, rear + .097f, .016f, .103f, y - .019f, y + .019f, Steel);
                    b.Tube(V(x, y, rear - .009f), V(x, y - .083f, rear + .167f), .012f, .019f, Joint, 5);
                }
                b.Box(.166f, rear, .092f, .025f, y - .018f, y + .016f, f.Edge);
                b.Box(.166f, rear - .026f, .064f, .004f, y - .012f, y + .012f, Warning);
            }
        }

        static void TurretOutfit(Spec d, Forge b, Finish f)
        {
            // Horizontal hydraulic accumulators occupy the aft bay below the traverse ring.
            float z = f.Faction switch { 1 => -.94f, 2 => -.98f, 3 => -1.018f, _ => -.892f };
            float span = f.Faction switch { 1 => .246f, 2 => .225f, 3 => .213f, _ => .27f };
            b.Hull(Armor(f.Faction), 0, z + .108f, span + .049f, .226f, -.038f, .159f, Joint, f.Plate);
            for (int side = -1; side <= 1; side += 2)
                b.Box(side * span * .62f, z + .077f, .031f, .164f, .15f, .19f + .143f * (d.Tier - 1), Steel);

            for (int i = 0; i < d.Tier; i++)
            {
                float y = .233f + .143f * i;
                Vector3 At(float x) => V(x, y, z);
                b.Tube(At(-span), At(span), .065f, .065f, f.Edge, 10);
                for (int side = -1; side <= 1; side += 2)
                {
                    float end = side * span;
                    b.Tube(At(end * .53f), At(end * .71f), .074f, .074f, f.Carbon, 10);
                    b.Tube(At(end), At(end + side * .042f), .065f, .032f, Steel, 10);
                    Vector3 valve = At(end + side * .059f);
                    b.Tube(At(end + side * .039f), valve, .036f, .036f, Warning, 6, Joint);
                    if (side != (i == 0 ? 1 : -1)) continue;

                    Vector3 bend = valve + V(side * .026f, .031f, .121f);
                    b.Tube(valve, bend, .021f, .021f, Dark, 7);
                    b.Tube(bend, V(end * .65f, y - .042f, -.532f), .022f, .024f, Dark, 7);
                }
            }
        }

        static void TorpedoOutfit(Spec d, Forge b, Finish f)
        {
            // Aft launch-air rack, below the scanner sweep. The interceptor has
            // its own bottle and shutoff so it can fire during a recharge.
            bool paired = d.Tier == 2;
            float width = paired ? .324f : .192f;
            float y = paired ? .347f : .298f;
            b.Hull(Armor(f.Faction), 0, -.834f, width, .356f, .047f, y - .073f, Joint, f.Plate);
            for (int i = 0; i < d.Tier; i++)
            {
                float x = paired ? (i == 0 ? -.143f : .143f) : 0;
                float side = i == 0 ? -1 : 1;
                Vector3 Axis(float z) => V(x, y, z);
                b.Tube(Axis(-.604f), Axis(-.663f), .062f, .112f, Steel, 12);
                b.Tube(Axis(-.663f), Axis(-1.026f), .112f, .112f, f.Edge, 12);
                b.Tube(Axis(-1.026f), Axis(-1.092f), .112f, .051f, Steel, 12);
                for (int j = 0; j < 2; j++)
                {
                    float z = -.736f - j * .219f;
                    b.Box(x, z, .127f, .026f, y - .106f, y - .027f, Joint);
                    b.Tube(Axis(z - .022f), Axis(z + .022f), .123f, .123f, f.Stripe, 12);
                }

                Vector3 valve = Axis(-1.134f);
                b.Tube(Axis(-1.084f), valve, .041f, .041f, Joint);
                b.Post(x, valve.z, y - .036f, y + .083f, .031f, Steel);
                b.Box(x, valve.z, .069f, .018f, y + .072f, y + .096f, i == 0 ? Warning : f.Conduit);
                Vector3 bend = V(side * (width + .047f), y, valve.z);
                Vector3 elbow = V(bend.x, y, -.806f);
                b.Tube(valve, bend, .023f, .023f, Steel);
                b.Tube(bend, elbow, .023f, .023f, Steel);
                b.Tube(elbow, V(side * .54f, .174f, -.49f), .023f, .023f, Steel);
            }
        }

        static void InterceptorOutfit(Spec d, Forge b, Finish f)
        {
            // Route the scanner feeds up the aft face of the fixed mast, clear
            // of the launcher in front and the rotating scanner bearing above.
            float foot = .316f + d.Tier * .117f;
            const float rear = -1.205f;
            var (span, facets) = f.Faction switch
            {
                0 => (.084f, 8),
                1 => (.071f, 6),
                2 => (.057f, 10),
                _ => (.066f, 6)
            };
            b.Hull(Chamfer, 0, rear, .159f, .083f, foot - .064f, foot + .163f, Joint, f.Edge);
            b.Box(0, rear - .083f, .119f, .014f, foot - .031f, foot + .124f, f.Plate);
            b.Box(0, rear - .098f, .074f, .005f, foot + .06f, foot + .095f, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                Vector3 socket = V(x, foot + .154f, rear - .034f);
                Vector3 bend = V(x, foot + .656f, socket.z);
                Vector3 inlet = V(x, foot + .736f, rear + .093f);
                b.Tube(socket, bend, .021f, .021f, Dark, facets);
                b.Tube(bend, inlet, .022f, .022f, Dark, facets);
                b.Tube(socket, socket + Vector3.up * .064f, .038f, .032f, Steel, facets);
                b.Tube(Vector3.Lerp(bend, inlet, .27f), inlet, .033f, .039f, f.Edge, facets);
                b.Post(x, socket.z, bend.y - .032f, bend.y + .016f, .027f, Joint);
            }
            for (int i = 0; i < 2; i++)
            {
                float y = foot + .308f + i * .239f;
                b.Box(0, rear + .009f, span + .038f, .069f, y, y + .028f, Steel);
                b.Box(0, rear - .063f, span + .044f, .012f, y - .004f, y + .032f, f.Stripe);
            }
        }

        static void SiloOutfit(Spec d, Forge b, Finish f)
        {
            if (d.Tier == 4)
            {
                // A parallel finder scope on the upper right facet of each relay collector.
                for (int i = 0; i < 3; i++)
                {
                    Quaternion turn = Quaternion.Euler(0, 120 * i, 0);
                    Vector3 axis = turn * V(0, .292f, .956f).normalized;
                    Vector3 right = turn * Vector3.right;
                    Vector3 normal = .8660254f * right + .5f * Vector3.Cross(axis, right);
                    Vector3 At(float t, float offset = .402f) =>
                        turn * V(0, 2.042f, 1.018f) + axis * t + normal * offset;
                    b.Tube(At(.025f), At(.31f), .054f, .065f, f.Carbon, 10);
                    foreach (float t in new[] { .173f, .271f })
                    {
                        b.Tube(At(t, .286f), At(t), .042f, .03f, Steel, 6);
                        b.Tube(At(t - .016f), At(t + .016f), .073f, .073f, f.Edge, 10);
                    }
                    b.Tube(At(.309f), At(.364f), .08f, .085f, f.Stripe, 10, Joint);
                    b.Tube(At(.363f), At(.375f), .066f, .059f, Steel, 10, Glass);
                }
                return;
            }

            // Hooded inspection lights aim down into the well from the fixed structure.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = f.Faction switch
                {
                    0 => V(side * .597f, 1.166f, -.619f), // service bridge
                    1 => V(side * 1.081f, 1.317f, -.669f), // swept pylons
                    2 => V(side * .314f, 1.297f, -.762f), // optical gantry
                    _ => Quaternion.Euler(0, 5 + side * 120, 0) * V(0, .89f, .952f)
                };
                Vector3 pivot = foot + Vector3.up * .165f;
                Vector3 aim = (Vector3.up * .54f - pivot).normalized;
                Vector3 axle = Vector3.Cross(Vector3.up, aim).normalized;
                b.Post(foot.x, foot.z, foot.y - .026f, foot.y + .056f, .074f, Joint);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 lug = pivot + axle * (s * .092f);
                    b.Tube(foot + Vector3.up * .034f, lug, .032f, .022f, f.Edge, 6);
                    b.Tube(lug - axle * (s * .025f), lug + axle * (s * .018f), .033f, .033f, Steel, 8, Warning);
                }
                b.Tube(pivot - aim * .08f, pivot + aim * .027f, .058f, .093f, f.Plate, 8);
                b.Tube(pivot + aim * .026f, pivot + aim * .091f, .099f, .106f, f.Stripe, 8, Joint);
                b.Tube(pivot + aim * .09f, pivot + aim * .099f, .081f, .073f, Steel, 8, Lamp);
            }
        }

        static void MissileOutfit(Spec d, Forge b, Finish f)
        {
            // Rear magazine inspection covers sit below the traversing launcher.
            // Cross Current has three banks of three under a single coaming.
            bool deep = d.Tier == 4;
            float pitch = deep ? .146f : .231f;
            float radius = pitch * .417f;
            float depth = deep ? .256f : .166f;
            float width = pitch * 1.5f + (f.Faction == 3 ? .113f : .048f);
            float center = -.592f - depth;
            Vector2[] shape = f.Faction == 3 ? Circle12 : Chamfer;
            b.Hull(shape, 0, center, width, depth, .09f, .421f, Joint, f.Plate, .06f);
            b.Hull(shape, 0, center, width - .018f, depth - .011f, .414f, .444f, Steel, f.Carbon);

            for (int row = 0; row < (deep ? 3 : 1); row++)
            for (int col = -1; col <= 1; col++)
            {
                float x = col * pitch;
                float z = center + (deep ? (1 - row) * pitch : col * col * .027f);
                int facets = f.Faction == 1 ? 6 : 12;
                b.Tube(V(x, .439f, z), V(x, .468f, z), radius, radius * .94f, Steel, facets, Joint);
                b.Tube(V(x, .467f, z), V(x, .487f, z), radius * .81f, radius * .73f, f.Edge, facets, f.Plate);
                float hinge = z + radius * .78f;
                b.Tube(V(x - radius * .51f, .477f, hinge), V(x + radius * .51f, .477f, hinge),
                    .014f, .014f, Steel, 8);
                b.Box(x, z - radius * .47f, radius * .18f, radius * .39f, .466f, .498f,
                    f.Faction == 3 ? f.Core : Warning);
            }
        }

        static void AntiNukeOutfit(Forge b, Finish f)
        {
            // The split doors travel sideways. Keep the drive and its inspection
            // covers forward of the door edges and clear of the aft scanner.
            b.Box(0, .466f, .542f, .049f, .376f, .515f, Joint);
            b.Box(0, .449f, .542f, .022f, .512f, .546f, Steel);
            b.Box(0, .45f, .534f, .009f, .544f, .552f, Dark);
            b.Hull(Chamfer, 0, .548f, .105f, .088f, .368f, .566f, Steel, f.Plate);
            b.Post(0, .548f, .563f, .592f, .072f, Joint);
            b.Post(0, .548f, .59f, .605f, .055f, f.Stripe);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hub = V(0, .509f, .552f);
                Vector3 end = hub + Vector3.right * (side * .442f);
                b.Tube(hub, end, .031f, .031f, Steel, 8);
                b.Hull(Chamfer, end.x, end.z, .077f, .084f, .354f, .571f, Joint, f.Edge);
                b.Box(end.x, end.z, .052f, .049f, .569f, .589f, f.Carbon);
                b.Box(end.x, end.z, .037f, .013f, .587f, .596f, Warning);

                int guards = f.Faction switch { 1 => 2, 2 => 4, 3 => 5, _ => 3 };
                for (int i = 0; i < guards; i++)
                {
                    float x = side * (.135f + i * .196f / (guards - 1));
                    b.Box(x, hub.z, .015f, .053f, .362f, .555f, f.Plate);
                    b.Box(x, hub.z, .016f, .033f, .553f, .564f, f.Stripe);
                }
            }
        }
    }
}
