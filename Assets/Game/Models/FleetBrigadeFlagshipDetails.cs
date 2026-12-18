using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BelowTheWakeIsland(Design design, Spec d, Finish f)
        {
            // Port sponson opposite the rack. Keep the central strip clear for both lanes.
            Forge b = design.Hull;
            const float x = -.81f;
            float deck = World.AircraftDeckLevel(d);
            float metre = .1f / ScaleOf(d);
            Alloy plate = f.Plate.Shade(1.43f);
            b.Hull(Chamfer, x, .732f, .2f, .386f, .063f, deck, f.Carbon, Steel, .08f);
            b.Hull(Chamfer, x, .705f, .148f, .314f, deck, .414f, f.Plate, plate, .23f);
            b.Hull(Chamfer, x, .711f, .112f, .246f, .414f, .489f, plate, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                // Flood ports in the skirt and a sealed equipment door on the weather deck.
                for (int i = 0; i < 6; ++i)
                    b.Box(x + side * .2f, .49f + i * .096f, .002f, .033f, .176f, .207f, Dark);
                b.Box(x + side * .148f, .524f, .003f, .046f, deck + .007f, .381f, Joint);
                b.Box(x + side * .151f, .524f, .002f, .039f, deck + .012f, .377f, Steel);
            }

            // Forward navigation bridge with a continuous visor over the pressure windows.
            const float sill = .489f;
            float roof = sill + 1.85f * metre;
            b.Hull(Chamfer, x, .814f, .132f, .159f, .461f, sill, f.Plate, f.Edge, .04f);
            b.Hull(Chamfer, x, .814f, .122f, .149f, sill, roof, Glass, Joint, 0);
            b.Hull(Chamfer, x, .814f, .133f, .161f, roof, roof + .017f, Steel, plate);
            for (int i = -2; i <= 2; ++i)
            {
                b.Box(x + i * .043f, .963f, .003f, .003f, sill, roof, Steel);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(x + side * .122f, .814f + .05f * i, .003f, .003f, sill, roof, Steel);
            }

            // Enclosed sensor trunk aft, with a separate telescoping optical head.
            b.Hull(Chamfer, x, .568f, .084f, .102f, .485f, .567f, f.Plate, Steel, .28f);
            b.Hull(Chamfer, x, .546f, .057f, .062f, .567f, .646f, plate, Joint, .37f);
            b.Hull(Chamfer, x, .546f, .059f, .064f, .602f, .615f, f.Stripe, f.Edge, 0);
            b.Post(x, .742f, roof + .014f, .608f, .016f, Joint);
            b.Post(x, .742f, .608f, .689f, .009f, Steel);
            b.Box(x, .75f, .014f, .022f, .68f, .701f, f.Carbon);
            b.Box(x, .772f, .01f, .002f, .686f, .695f, f.Core);

            var radar = new Forge();
            radar.Post(0, 0, -.004f, .026f, .019f, Steel);
            radar.Hull(Chamfer, 0, 0, .107f, .019f, .022f, .049f, f.Carbon, plate);
            radar.Box(0, .019f, .092f, .002f, .028f, .041f, Steel);
            Articulate(design, radar, V(x, .646f, .546f), Motion.Sweep);
        }

        static void BrigadeBelowTheWakeDetails(Spec d, Forge b, Finish f)
        {
            Alloy shell = f.Plate.Shade(1.43f);
            Alloy bronze = f.Edge.Shade(1.13f);

            // Seven flood shutters per pontoon. Low saddle beams transfer the load
            // to the existing keels below the gallery ladders.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .84f;
                for (int i = 0; i < 2; ++i)
                    b.Hull(Chamfer, .698f * s, -1.55f + i * .57f, .123f, .127f,
                        .032f, .226f, Joint, f.Plate);
                b.Loft(x, f.Carbon, f.Plate, .62f,
                    (-1.873f, .073f, .072f, .093f), (-1.663f, .092f, .153f, .168f),
                    (-1.232f, .095f, .174f, .18f), (-.916f, .083f, .158f, .167f),
                    (-.551f, .088f, .129f, .129f), (-.184f, .123f, .036f, .052f));
                b.Shell(x, f.Plate, shell, .72f,
                    (.141f, -1.123f, .153f, .706f), (.212f, -1.141f, .176f, .721f),
                    (.29f, -1.219f, .161f, .608f), (.344f, -1.273f, .128f, .481f));
                b.Hull(Wedge, x, -1.238f, .121f, .422f, .333f, .356f, bronze, f.Stripe, .054f);
                b.Hull(Chamfer, x, -1.341f, .092f, .259f, .352f, .367f, Joint, f.Carbon);
                for (int i = 0; i < 7; ++i)
                {
                    float z = -1.536f + .065f * i;
                    b.Box(x, z, .076f, .018f, .365f, .382f, i == 6 ? bronze : Steel);
                    b.Box(x, z - .016f, .073f, .003f, .379f, .385f, i == 6 ? f.Badge : shell);
                }
                b.Chevrons(x, -.987f, .358f, .051f, f.Badge);
                float rudder = x + s * .123f;
                b.Shell(rudder, f.Plate, shell, .53f,
                    (.199f, -1.402f, .044f, .314f), (.35f, -1.425f, .033f, .247f),
                    (.459f, -1.593f, .022f, .137f), (.485f, -1.641f, .018f, .105f));
                b.Shell(rudder, f.Stripe, bronze, .55f,
                    (.445f, -1.572f, .026f, .156f), (.461f, -1.597f, .025f, .14f));
                b.Box(rudder, -1.649f, .01f, .066f, .483f, .489f, bronze);
                b.Box(rudder, -1.692f, .008f, .019f, .489f, .497f, f.Core);

                // Streamlined bow shoulders start below the mount's full sweep.
                float bow = .692f * s;
                b.Loft(bow, f.Carbon, f.Plate, .62f,
                    (.798f, .133f, .052f, .062f), (.996f, .115f, .128f, .14f),
                    (1.184f, .12f, .127f, .15f), (1.592f, .143f, .077f, .114f),
                    (1.919f, .139f, .019f, .043f));
                b.Hull(Wedge, bow, 1.349f, .091f, .349f, .166f, .287f, shell, bronze);
                b.Hull(Wedge, bow, 1.335f, .071f, .305f, .28f, .299f, Joint, f.Plate);
                b.Box(bow, 1.178f, .054f, .036f, .298f, .302f, f.Stripe);
                b.Box(bow, 1.226f, .052f, .006f, .298f, .303f, f.Badge);
                b.Box(bow, 1.457f, .016f, .062f, .298f, .307f, Joint);
                b.Box(bow, 1.476f, .009f, .031f, .307f, .311f, Hot);
            }

            // A low rib separates the runways without crossing either launch rail.
            b.Hull(Chamfer, 0, .67f, .065f, .884f, .264f, .297f, Joint, f.Carbon);
            for (int i = 0; i < 3; ++i)
            {
                float z = .096f + .523f * i;
                b.Hull(Wedge, 0, z, .056f, .251f, .293f, .308f, f.Edge, shell);
                b.Box(0, z - .057f, .013f, .121f, .307f, .311f, f.Stripe);
            }
            b.Chevrons(0, 1.496f, .299f, .05f, f.Badge);
        }

        // Veil Marshal
        static void BrigadeVeilMarshalDetails(Forge b, Finish f)
        {
            // A stayed radio mast on the left shoulder, a short optical post on the right.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .587f;
                EquipmentRack(b, f, x, -.078f, 2.181f, .127f, .161f);
                b.Hull(Chamfer, x, -.279f, .101f, .073f, 2.107f, 2.246f, f.Plate, Steel);
                if (s > 0)
                {
                    SightHead(b, f, V(x, 2.237f, -.279f), .212f);
                    continue;
                }
                b.Post(x, -.279f, 2.221f, 2.567f, .024f, Joint);
                for (int k = -1; k <= 1; k += 2)
                    b.Tube(V(x + k * .079f, 2.209f, -.245f), V(x, 2.512f, -.279f), .009f, .006f, Steel, 6);
                b.Box(x, -.279f, .145f, .018f, 2.542f, 2.581f, f.Plate);
                RadioWhip(b, V(x, 2.561f, -.279f), .402f);
            }
            VisionBlocks(b, f, V(0, 2.198f, .246f), .146f);
        }

        // Cross Current
        static void BrigadeCrossCurrentDetails(Forge b, Finish f)
        {
            // Cross Current's two receiver wings curl up around the rotating comb.
            var stations = new (float angle, float inner, float span, float height)[]
            {
                (-36f, .927f, .158f, 2.352f),
                (-16f, .769f, .389f, 2.202f),
                (  6f, .722f, .504f, 2.145f),
                ( 29f, .751f, .463f, 2.187f),
                ( 51f, .834f, .346f, 2.325f),
                ( 70f, .978f, .152f, 2.494f)
            };
            var section = new (float reach, float rise)[]
            {
                (0, -.055f), (.015f, .034f), (.123f, .064f), (.568f, .113f),
                (.656f, .178f), (.869f, .188f), (1, .088f), (.938f, -.056f)
            };
            b.Hull(Circle12, 0, 0, .345f, .345f, 1.523f, 1.657f, f.Plate.Shade(1.5f), f.Edge, .12f);
            for (int s = -1; s <= 1; s += 2)
            {
                // A central journal carries the wing. The two struts spread the load
                // to either side of the hinge, leaving the tower lattice open.
                Vector3 axle = V(s * .644f, 2.126f, 0);
                b.Tube(V(s * .224f, 2.206f, 0), axle, .098f, .076f, Steel, 8);
                b.Tube(V(s * .503f, 2.153f, 0), V(s * .854f, 2.094f, 0), .107f, .071f, f.Plate.Shade(1.55f), 8);
                b.Tube(axle, axle + Vector3.right * (s * .058f), .118f, .117f, f.Edge, 10);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 heel = V(.272f * s, 1.591f, k * .118f);
                    Vector3 pin = k < 0 ? V(s * .851f, 2.196f, -.243f) : V(s * .755f, 2.178f, .419f);
                    b.Tube(heel, pin, .032f, .027f, Piston, 6);
                    b.Tube(heel, Vector3.Lerp(heel, pin, .59f), .062f, .049f, f.Edge, 7, Dark);
                }

                Vector3 Radial(int i)
                {
                    float a = stations[i].angle * Mathf.Deg2Rad;
                    return V(s * Mathf.Cos(a), 0, Mathf.Sin(a));
                }
                Vector3 Rim(int i, int k)
                {
                    var st = stations[i];
                    var p = section[k];
                    return Radial(i) * (st.inner + p.reach * st.span)
                        + Vector3.up * (st.height + p.rise * (.36f + 1.36f * st.span));
                }

                // A bronze inner lip, a dark receiving surface, then a high chitin ridge.
                for (int i = 0; i < stations.Length - 1; i++)
                {
                    Vector3 outward = (Radial(i) + Radial(i + 1)).normalized;
                    Vector3 up = Vector3.up;
                    Vector3 Along(int k, float t) => Vector3.Lerp(Rim(i, k), Rim(i + 1, k), t);
                    void Skin(int a, int c, Alloy coat, Vector3 normal) =>
                        b.Quad(Rim(i, a), Rim(i + 1, a), Rim(i + 1, c), Rim(i, c), coat, normal);
                    Alloy shell = i == 3 ? f.Stripe : f.Plate.Shade(i == 0 ? 1.43f : 1.77f);
                    Skin(0, 1, f.Edge, -outward);
                    Skin(1, 2, f.Badge, up);
                    Skin(2, 3, Glass.Shade(1.62f), up);
                    Skin(3, 4, Steel, up - outward);
                    Skin(4, 5, shell.Shade(1.24f), up);
                    Skin(5, 6, i == 4 ? f.Edge : shell, up + outward);
                    Skin(6, 7, i == 3 ? f.Stripe : f.Plate.Shade(1.41f), outward);
                    Skin(7, 0, f.Carbon, -up);

                    // Paired pickup bars span the recessed glass between the rails.
                    for (int j = 0; j < 2; j++)
                    {
                        float t = .325f + .35f * j;
                        Vector3 a = Along(2, t), c = Along(3, t);
                        b.Tube(a, c, .014f, .017f, j == 0 ? f.Edge : Steel, 5);
                        if (j == 0 && i % 2 == 0)
                            b.Tube(Vector3.Lerp(a, c, .31f), Vector3.Lerp(a, c, .70f), .02f, .02f, f.Core, 6);
                    }
                    if (i == 2)
                        for (int j = 0; j < 2; j++)
                        {
                            float t = .62f + .143f * j;
                            Vector3 lift = up * .004f;
                            b.Quad(Along(4, t) + lift, Along(4, t + .063f) + lift,
                                Along(5, t + .138f) + lift, Along(5, t + .075f) + lift, f.Badge, up);
                        }
                }
                for (int i = 0; i < stations.Length; i += stations.Length - 1)
                {
                    Vector3 r = Radial(i);
                    Vector3 facing = V(-s * r.z, 0, s * r.x) * (i == 0 ? -1 : 1);
                    b.Quad(Rim(i, 7), Rim(i, 0), Rim(i, 1), Rim(i, 2), f.Edge, facing);
                    b.Face(Rim(i, 7), Rim(i, 2), Rim(i, 3), f.Edge, facing);
                    b.Face(Rim(i, 7), Rim(i, 3), Rim(i, 4), Steel, facing);
                    b.Quad(Rim(i, 7), Rim(i, 4), Rim(i, 5), Rim(i, 6), Steel, facing);
                }
            }
        }

        // Unmasking
        static void BrigadeUnmaskingDetails(Forge b, Finish f)
        {
            // The two fixed receiver crescents rise outside the rotating vanes.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outboard = Vector3.right * side;
                Vector3 axis = (outboard + Vector3.up * .39f).normalized;
                Vector3 vertical = Vector3.up * axis.x * side - outboard * axis.y;
                Vector3 pivot = V(side * 1.13f, 1.635f, 0);
                Vector3 Hub(float t) => pivot + t * axis;
                b.Tube(Hub(0), Hub(.364f), .164f, .237f, f.Plate.Shade(1.4f), 16, f.Edge);
                b.Tube(Hub(.347f), Hub(.413f), .245f, .219f, f.Edge, 16, f.Badge);
                b.Tube(Hub(.412f), Hub(.435f), .184f, .177f, f.Carbon, 16, Glass);
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 eye = Hub(.432f) + vertical * (i == 1 ? .078f : -.049f)
                        + Vector3.forward * ((i - 1) * .078f);
                    b.Tube(eye, eye + axis * .025f, .071f, .064f, Steel, 8, Joint);
                    b.Tube(eye + axis * .024f, eye + axis * .049f, .051f, .037f,
                        f.Conduit, 8, i == 1 ? Hot : f.Core);
                }

                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 At(float x, float y, float z) => V(side * x, y, end * z);
                    var knee = At(.697f, 1.47f, .49f);
                    var socket = At(1.177f, 1.934f, .739f);
                    b.Tube(knee, socket, .061f, .049f, Piston, 8);
                    b.Tube(knee, Vector3.Lerp(knee, socket, .63f), .102f, .083f, f.Plate.Shade(1.5f), 8, f.Edge);
                    b.Tube(Vector3.Lerp(knee, socket, .83f), socket, .076f, .106f, f.Edge, 8);

                    // A folded brass lip, chitin face and dark keel share each station.
                    (Vector3 keel, Vector3 lip, Vector3 ridge, Vector3 crown, Vector3 edge)
                        Rib(float x, float y, float z, float dx, float dz, float height)
                    {
                        Vector3 p = At(x, y, z), across = At(dx, 0, dz), up = Vector3.up * height;
                        return (p + .08f * across - .79f * up, p, p + .29f * across + up,
                            p + .89f * across + .64f * up, p + across - .31f * up);
                    }
                    var root = Rib(1.067f, 1.65f, 0, .393f, 0, .117f);
                    var elbow = Rib(1.193f, 1.735f, .342f, .321f, .105f, .132f);
                    var hinge = Rib(1.097f, 1.942f, .687f, .27f, .171f, .124f);
                    var bend = Rib(.861f, 2.133f, .969f, .146f, .194f, .097f);
                    var tip = Rib(.537f, 2.277f, 1.157f, .051f, .098f, .057f);
                    var ribs = new[] { root, elbow, hinge, bend, tip };
                    for (int j = 0; j < ribs.Length - 1; ++j)
                    {
                        var p = ribs[j];
                        var q = ribs[j + 1];
                        Vector3 outward = (p.edge - p.lip + q.edge - q.lip).normalized;
                        b.Quad(p.keel, q.keel, q.lip, p.lip, Joint, -outward);
                        b.Quad(p.lip, q.lip, q.ridge, p.ridge, j == 3 ? f.Badge : f.Edge, Vector3.up - outward);
                        b.Quad(p.crown, q.crown, q.edge, p.edge, j == 1 ? f.Stripe : f.Edge, outward);
                        b.Quad(p.edge, q.edge, q.keel, p.keel, f.Carbon, Vector3.down);
                        Alloy shell = f.Plate.Shade(1.59f);
                        if (j != 2)
                        {
                            b.Quad(p.ridge, q.ridge, q.crown, p.crown, shell, Vector3.up);
                            continue;
                        }
                        // Inlaid identification bands follow the fold without floating decals.
                        Vector3 r = p.ridge, c = p.crown;
                        void Band(float t, float skew, Alloy color)
                        {
                            Vector3 nextR = Vector3.Lerp(p.ridge, q.ridge, t);
                            Vector3 nextC = Vector3.Lerp(p.crown, q.crown, t + skew);
                            b.Quad(r, nextR, nextC, c, color, Vector3.up);
                            r = nextR;
                            c = nextC;
                        }
                        Band(.11f, .17f, shell);
                        Band(.36f, .17f, f.Stripe);
                        Band(.45f, .17f, f.Carbon);
                        Band(.52f, .17f, f.Badge);
                        Band(1, 0, shell);
                    }
                    Vector3 facing = At(-.89f, .36f, .4f);
                    b.Quad(tip.keel, tip.lip, tip.ridge, tip.crown, f.Core, facing);
                    b.Face(tip.keel, tip.crown, tip.edge, f.Edge, facing);
                }
            }
        }

        // Night Estuary
        static void BrigadeNightEstuaryDetails(Forge b, Finish f)
        {
            // The queen's radar screen rides on paired wing cases. Leave the cooler
            // intakes open between their roots and the pressure hull.
            var wing = new[]
            {
                P(-.211f, -.379f), P(.076f, -.404f), P(.286f, -.22f),
                P(.329f, .08f), P(.31f, .461f), P(.17f, .879f),
                P(.021f, .848f), P(-.215f, .319f), P(-.248f, .021f)
            };
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 center = V(s * 1.07f, 2.015f, -.458f);
                Vector3 normal = V(s * .29f, .82f, .58f).normalized;
                Vector3 across = V(s * .82f, -.29f, 0).normalized;
                Vector3 aft = Vector3.Cross(normal, across) * s;
                Vector3 At(float x, float z, float h) =>
                    center + .697f * x * across + z * aft + .706f * h * normal;
                Vector3 Rim(Vector2 p, float scale, float h) => At(p.x * scale, p.y * scale, h);

                // Two collared spars brace each panel against the outer cooler wall.
                void Spar(Vector3 socket, Vector3 seat)
                {
                    Vector3 along = seat - socket;
                    b.Tube(socket, seat, .098f, .063f, Steel, 10);
                    b.Tube(socket, socket + .48f * along, .107f, .099f, f.Plate, 10, Joint);
                    b.Tube(socket + .35f * along, socket + .44f * along, .105f, .104f, f.Edge, 10);
                    b.Tube(socket + .72f * along, seat, .079f, .094f, Joint, 10);
                }
                Spar(V(s * .652f, 1.695f, -.215f), At(-.075f, -.214f, -.093f));
                Spar(V(s * .792f, 1.875f, -.738f), At(-.065f, .268f, -.093f));

                for (int i = 0; i < wing.Length; ++i)
                {
                    Vector2 p = wing[i], q = wing[(i + 1) % wing.Length];
                    Vector3 outward = across * (q.y - p.y) - aft * (q.x - p.x);
                    Vector3 a = Rim(p, .87f, -.148f), c = Rim(q, .87f, -.148f);
                    Vector3 e = Rim(p, 1, -.076f), g = Rim(q, 1, -.076f);
                    Vector3 j = Rim(p, .963f, -.043f), k = Rim(q, .963f, -.043f);
                    Vector3 u = Rim(p, .845f, 0), v = Rim(q, .845f, 0);
                    b.Face(At(0, 0, -.148f), a, c, Joint, -normal);
                    b.Quad(a, c, g, e, f.Carbon, outward);
                    b.Quad(e, g, k, j, i == 4 || i == 5 ? f.Stripe : Joint, outward);
                    b.Quad(j, k, v, u, i == 0 || i == 5 ? f.Edge : f.Plate.Shade(1.25f), normal);
                    b.Face(center, u, v, EstuarySkin, normal);
                }

                // Broken ochre bands follow the rake of the pointed aft quarter.
                for (int i = 0; i < 2; ++i)
                {
                    float z = .37f + .099f * i;
                    float x = .064f + .01f * i;
                    float span = .128f - .033f * i;
                    float band = i == 0 ? .045f : .016f;
                    for (int edge = -1; edge <= 1; edge += 2)
                    {
                        float end = x + span * edge;
                        b.Quad(At(x, z, .002f), At(end, z + .096f, .002f),
                            At(end, z + .096f + band, .002f), At(x, z + band, .002f),
                            i == 0 ? f.Edge : f.Edge.Shade(.87f), normal);
                    }
                }

                // The outer tip carries a short baseline probe.
                b.Tube(At(.096f, .776f, -.061f), At(.124f, .919f, -.061f), .019f, .012f, Steel, 6);
                b.Tube(At(.124f, .918f, -.061f), At(.146f, 1.185f, -.061f), .009f, .004f, Joint, 5);
                // Flush radar tiles have a single dark silhouette at tactical zoom.
                void Patch(float x, float z, float w, float l, float h, Alloy metal)
                {
                    // Keep the tile slots parallel across the mirrored wings.
                    if (s < 0) { x += w; w = -w; }
                    b.Quad(At(x, z, h), At(x + w, z, h), At(x + w, z + l, h), At(x, z + l, h), metal, normal);
                }
                Patch(-.151f, -.193f, .339f, .487f, .003f, Dark);
                var tile = new Alloy(.26f, .275f, .292f, emissive: -4, metal: .33f, roughness: .58f);
                for (int row = 0; row < 7; row++)
                for (int col = 0; col < 5; col++)
                {
                    float value = .79f + .021f * ((row * 3 + col * 5) % 7);
                    Patch(-.14f + col * .064f, -.181f + row * .067f, .061f, .064f, .005f, tile.Shade(value));
                }
                Patch(-.132f, -.273f, .165f, .055f, .003f, new Alloy(.173f, .184f, .193f, emissive: -12));
            }
        }
    }
}
