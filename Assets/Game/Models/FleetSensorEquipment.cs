using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void OmniOutfit(Spec d, Forge b, Finish f)
        {
            // A fixed direction-finding array rides above the scanner. Only the
            // central shaft passes through the rotating head's bearing.
            float pivot = 1.03f + .21f * d.Tier;
            float feed = pivot + .588f;
            var (count, radius, cant) = f.Faction switch
            {
                1 when d.Tier == 4 => (8, .474f, .037f),
                1 => (4, .381f, .037f),
                2 => (3, .438f, -.056f),
                3 => (7, .359f, .073f),
                _ => (6, .395f, 0f)
            };
            b.Post(0, 0, pivot + .25f, feed, .042f, Steel);
            b.Post(0, 0, pivot + .29f, pivot + .343f, .065f, Joint);
            b.Post(0, 0, feed - .069f, feed + .045f, .117f, f.Plate);
            b.Post(0, 0, feed + .043f, feed + .061f, .094f, f.Stripe);
            b.Post(0, 0, feed + .06f, feed + .096f, .051f, f.Core);

            for (int i = 0; i < count; i++)
            {
                Vector3 radial = Quaternion.Euler(0, (i + .5f) * 360f / count, 0) * Vector3.forward;
                Vector3 hub = Vector3.up * feed;
                Vector3 socket = hub + radial * radius;
                b.Tube(hub, socket, .036f, .021f, f.Edge, 6);
                b.Tube(hub - Vector3.up * .12f, socket - radial * .072f, .014f, .013f, Dark, 6);
                b.Post(socket.x, socket.z, feed - .043f, feed + .043f, .046f, Joint);
                // Insulated, centre-fed dipoles with a clear gap above the blades.
                Vector3 axis = Vector3.up * .151f + radial * cant;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 tip = socket + axis * side;
                    b.Tube(socket, tip, .023f, .014f, Steel, 6, f.Edge);
                    b.Tube(socket + axis * (.27f * side), socket + axis * (.45f * side),
                        .031f, .026f, f.Stripe, 6);
                }
            }
        }

        static void RadarOutfit(Spec d, Forge b, Finish f)
        {
            if (d.Building)
            {
                // A fixed microwave link carries tracks back to the command network.
                // Keep its drum and cable run below the rotating search antenna.
                float height = d.Tier == 1 ? .74f : d.Tier == 2 ? 1.06f : 1.48f;
                float radius = d.Tier == 1 ? .147f : .196f;
                const float rear = -.906f;
                b.Hull(Chamfer, 0, -.782f, .213f, .258f, .073f, .261f, Steel, f.Plate);
                b.Post(0, rear, .247f, height, .047f, Steel);
                b.Tube(V(0, .226f, -.563f), V(0, height - .095f, rear), .039f, .026f, f.Edge, 6);
                b.Post(0, rear, height - .085f, height + .057f, .074f, Joint);
                Vector3 Axis(float z) => V(0, height, rear - z);
                b.Tube(Axis(.02f), Axis(.115f), .065f, radius, f.Plate, 16);
                b.Tube(Axis(.115f), Axis(.224f), radius, radius, Steel, 16);
                b.Tube(Axis(.187f), Axis(.214f), radius + .009f, radius + .009f, f.Stripe, 16);
                b.Tube(Axis(.222f), Axis(.237f), radius * .91f, radius * .89f, Joint, 16, f.Edge);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .109f;
                    b.Post(x, rear, .254f, .312f, .029f, Joint);
                    b.Post(x, rear, .309f, height - .102f, .013f, Dark);
                    b.Tube(V(x, height - .102f, rear), Axis(.108f) + Vector3.right * x,
                        .013f, .013f, Dark, 6);
                    for (int i = 1; i <= d.Tier; i++)
                    {
                        float y = Mathf.Lerp(.31f, height - .108f, i / (d.Tier + 1f));
                        b.Box(x * .5f, rear, .072f, .021f, y, y + .024f, f.Edge);
                    }
                }
                return;
            }

            if (d.Layer == Layer.Air)
            {
                // Side-looking receiver fairings taper into the forward fuselage.
                var (beam, station) = f.Faction switch
                {
                    0 => (.161f, .59f),
                    1 => (.147f, .674f),
                    2 => (.144f, .543f),
                    _ => (.189f, .615f)
                };
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (beam - .026f);
                    b.Loft(x, Joint, f.Plate, .54f,
                        (station - .259f, -.043f, .019f, .021f),
                        (station - .166f, -.044f, .058f, .064f),
                        (station + .142f, -.044f, .058f, .064f),
                        (station + .239f, -.04f, .035f, .022f));
                    b.Box(x + s * .053f, station, .009f, .143f, -.083f, -.012f, f.Carbon);
                    for (int i = -2; i <= 2; i++)
                        b.Box(x + s * .063f, station + i * .054f, .004f, .023f, -.073f, -.022f, Steel);
                    b.Box(x, station + .092f, .033f, .016f, .016f, .023f, f.Stripe);
                }
                return;
            }

            // Bolt a finned preamplifier to the back of each fixed receiver.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck;
            var (span, yoke, back) = f.Faction switch
            {
                0 => (.891f, .835f, -.685f),
                1 => (.503f, deck + .616f, -.521f),
                2 when d.Tier == 1 => (.924f, .462f, -.404f),
                2 => (.49f, deck + .389f, -.105f),
                _ => (.212f, .683f, .072f)
            };
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                b.Hull(Chamfer, x, back, .078f, .083f, yoke - .062f, yoke + .061f, Joint, f.Edge);
                for (int i = -2; i <= 2; i++)
                    b.Box(x + i * .029f, back - .078f, .007f, .035f, yoke - .054f, yoke + .046f, Steel);
                b.Box(x, back, .042f, .022f, yoke + .059f, yoke + .066f, f.Stripe);
                Vector3 lead = V(x - s * .045f, yoke - .042f, back);
                Vector3 bend = lead + V(-s * .073f, -.083f, -.047f);
                b.Tube(lead, bend, .018f, .014f, Dark, 6);
                b.Tube(bend, V(x, yoke - .034f, back + .127f), .014f, .015f, Dark, 6);
            }
        }

        static void StealthOutfit(Forge b, Finish f)
        {
            // Fixed reference antennas sample the signal outside the rotating crown.
            // Clamp them to the side pylons, crossed braces, fork tips or vane heels.
            if (f.Faction == 3)
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = 2 * Mathf.PI * i / 7;
                    Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Vector3 heel = ray * .834f + V(ray.z, 0, -ray.x) * .358f + Vector3.up * 1.241f;
                    Receiver(heel, V(heel.x, 0, heel.z).normalized, .72f);
                }
                return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 bracket = f.Faction switch
                {
                    0 => V(s * .719f, 1.182f, -.169f),
                    1 => V(s * .969f, 1.532f, -.693f),
                    _ => V(s * 1.039f, 2.127f, -.641f)
                };
                Receiver(bracket, Vector3.right * s, 1);
            }

            void Receiver(Vector3 mount, Vector3 outward, float scale)
            {
                Vector3 up = Vector3.up * scale;
                Vector3 arm = outward * scale;
                Vector3 cross = Vector3.Cross(Vector3.up, arm);
                Vector3 hub = mount + arm * .247f;
                b.Tube(mount, hub, .056f * scale, .036f * scale, Steel, 6);
                b.Tube(hub - up * .106f, hub + up * .106f, .068f * scale, .068f * scale, Joint, 8, f.Edge);
                b.Tube(hub - up * .024f, hub + up * .024f, .073f * scale, .073f * scale, f.Stripe, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 feed = hub + up * (.147f * side);
                    b.Tube(hub + up * (.095f * side), feed, .032f * scale, .022f * scale, f.Edge, 6);
                    b.Tube(feed - cross * .136f, feed + cross * .136f, .017f * scale, .017f * scale, Steel, 6);
                    b.Tube(feed - cross * .037f, feed + cross * .037f, .031f * scale, .031f * scale, f.Plate, 6);
                }
                Vector3 bend = hub - up * .192f - arm * .066f;
                b.Tube(hub - up * .071f, bend, .015f * scale, .015f * scale, Dark, 6);
                b.Tube(bend, mount, .015f * scale, .015f * scale, Dark, 6);
            }
        }

        static void JammerOutfit(Spec d, Forge b, Finish f)
        {
            // A sleeve dipole with a central insulator and a short coax feed.
            void Dipole(Vector3 root, Vector3 offset)
            {
                Vector3 hub = root + offset;
                b.Tube(root, hub, .034f, .022f, Steel, 6);
                b.Tube(root, hub + Vector3.down * .116f, .013f, .013f, Dark, 6);
                b.Post(hub.x, hub.z, hub.y - .046f, hub.y + .046f, .044f, Joint);
                b.Post(hub.x, hub.z, hub.y - .012f, hub.y + .012f, .048f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 axis = Vector3.up * end;
                    b.Tube(hub + axis * .043f, hub + axis * .179f, .025f, .022f, f.Edge, 8);
                    b.Tube(hub + axis * .178f, hub + axis * .271f, .014f, .012f, Steel, 6);
                }
            }

            if (d.Building)
            {
                if (d.Faction == 2)
                {
                    // Follow the three twisted spars below the prism lenses.
                    for (int i = 0; i < 3; i++)
                    {
                        var turn = Quaternion.Euler(0, 60 + i * 120, 0);
                        Dipole(turn * V(-.386f, 1.198f, .898f), turn * V(-.105f, 0, .216f));
                    }
                    return;
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    if (d.Faction == 0)
                        Dipole(V(s * .696f, .691f, -.244f), V(s * .318f, 0, 0));
                    else if (d.Faction == 1)
                        Dipole(V(s * 1.049f, 1.046f, 0), V(s * .311f, 0, 0));
                    else
                        Dipole(V(s * .989f, .718f, -.567f), V(s * .332f, 0, -.106f));
                }
                return;
            }

            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck;
            for (int s = -1; s <= 1; s += 2)
            {
                if (d.Faction == 0)
                {
                    // Heat sinks on the rear face of Crosswire's tracking bar.
                    float x = s * .552f;
                    b.Box(x, .242f, .192f, .022f, .692f, .814f, Joint);
                    for (int i = -3; i <= 3; i++)
                        b.Box(x + i * .054f, .194f, .009f, .041f, .701f, .805f, Steel);
                }
                else if (d.Faction == 1)
                {
                    // Coil spring bases and feed loops on the four reflector masts.
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float x = s * .459f, z = end * .462f;
                        for (int i = 0; i < 3; i++)
                        {
                            float y = deck + .263f + .034f * i;
                            b.Post(x, z, y, y + .019f, .049f, Steel);
                        }
                        Vector3 elbow = V(x, deck + .209f, z + end * .099f);
                        b.Tube(V(s * .241f, deck + .088f, z), elbow, .015f, .015f, Dark, 6);
                        b.Tube(elbow, V(x, deck + .378f, z + end * .068f), .015f, .015f, Dark, 6);
                    }
                }
                else if (d.Faction == 2)
                {
                    // Hydraulic tilt cylinders on the outer reflector hinges.
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Vector3 foot = V(.456f * s, .478f, end > 0 ? .45f : -.818f);
                        Vector3 pin = V(.833f * s, .655f, -.139f + end * .331f);
                        b.Tube(foot, pin, .018f, .018f, Piston, 8);
                        b.Tube(foot, Vector3.Lerp(foot, pin, .62f), .035f, .033f, Joint, 8, f.Edge);
                    }
                }
                else
                {
                    // Replaceable filters on the grazer's stationary rear shoulders.
                    float x = .483f * s, y = deck + .33f;
                    b.Post(x, -.966f, y - .015f, y + .182f, .089f, Steel);
                    b.Post(x, -.966f, y + .097f, y + .131f, .096f, f.Stripe);
                    b.Post(x, -.966f, y + .18f, y + .211f, .097f, Joint);
                    Vector3 elbow = V(x, y + .197f, -.677f);
                    b.Tube(V(x, y + .197f, -.966f), elbow, .025f, .025f, FieldRubber, 8);
                    b.Tube(elbow, V(x, y - .018f, -.485f), .025f, .025f, FieldRubber, 8);
                }
            }
        }
    }
}
