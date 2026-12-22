using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Tapered armor with a raised face, bevel, backing and fasteners seated on the face.
        static void MantlePlate(Forge b, Vector3 root, Vector3 end, Vector3 normal,
            float baseWidth, float tipWidth, float depth, Alloy paint, Alloy edge, bool bolts = true)
        {
            var axis = (end - root).normalized;
            var across = Vector3.Cross(axis, normal).normalized;
            normal = Vector3.Cross(across, axis);
            Vector3 At(float t, float side, float h) => Vector3.Lerp(root, end, t)
                + across * (side * Mathf.Lerp(baseWidth, tipWidth, t)) + normal * (h * depth);
            b.Quad(At(.08f, -.81f, 1), At(.08f, .81f, 1), At(.92f, .81f, 1), At(.92f, -.81f, 1), paint, normal);
            b.Quad(At(0, -1, -1), At(0, 1, -1), At(1, 1, -1), At(1, -1, -1), Dark, -normal);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Quad(At(0, s, -1), At(1, s, -1), At(1, s, .48f), At(0, s, .48f), Joint, across * s);
                b.Quad(At(0, s, .48f), At(1, s, .48f), At(.92f, .81f * s, 1), At(.08f, .81f * s, 1),
                    paint.Shade(.82f), normal + across * s);
                float t = s < 0 ? 0 : 1;
                float lip = s < 0 ? .08f : .92f;
                b.Quad(At(t, -1, -1), At(t, 1, -1), At(t, 1, .48f), At(t, -1, .48f), Joint, axis * s);
                b.Quad(At(t, -1, .48f), At(t, 1, .48f), At(lip, .81f, 1), At(lip, -.81f, 1), edge, normal + axis * s);
                if (!bolts) continue;
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 p = At(.5f + .325f * i, .62f * s, 1);
                    b.Tube(p, p + normal * .006f, .011f, .01f, Dark, 8, Steel);
                    b.Tube(p + normal * .005f, p + normal * .01f, .007f, .006f, Joint, 6);
                }
            }
        }

        static void CommanderLens(Forge b, Vector3 p, Vector3 facing, float r, Alloy housing, Alloy glass)
        {
            Vector3 At(float t) => p + facing.normalized * (r * t);
            b.Tube(At(-1.36f), At(-.22f), r * 1.18f, r * 1.16f, housing, 16, Dark);
            b.Tube(At(-.25f), At(-.067f), r, r * .94f, Steel, 16, Joint);
            b.Tube(At(-.08f), p, r * .81f, r * .74f, Dark, 16, glass);
        }

        // Grant: armored observation cab, spaced applique plates and a field-service ladder.
        static void GrantArmor(Forge b, Finish f, float shoulder)
        {
            b.Shell(0, Joint, f.Plate, .42f, (1.753f, .162f, .176f, .173f),
                (1.958f, .214f, .382f, .272f), (2.142f, .182f, .363f, .263f), (2.24f, .146f, .243f, .211f));
            b.Loft(0, Joint, f.Plate, .39f, (-.113f, 2.242f, .187f, .092f),
                (.063f, 2.276f, .246f, .13f), (.34f, 2.254f, .253f, .156f),
                (.505f, 2.209f, .212f, .113f), (.572f, 2.17f, .143f, .076f));
            b.Loft(0, Dark, f.Edge, .37f, (.316f, 2.117f, .281f, .092f),
                (.546f, 2.082f, .257f, .071f), (.663f, 2.061f, .184f, .038f));
            var blue = new Alloy(.095f, .477f, .625f, emissive: .65f, roughness: .14f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                float x = shoulder * s;
                var n = V(s * .26f, .38f, 1);
                var a = At(.009f, 2.13f, .63f);
                var c = At(.233f, 2.165f, .548f);
                var d = At(.214f, 2.308f, .461f);
                var e = At(.009f, 2.281f, .538f);
                b.Quad(a, c, d, e, Glass, n);
                b.Quad(c, d, At(.266f, 2.321f, .327f), At(.298f, 2.143f, .379f), Glass, Vector3.right * s);
                b.Quad(e, d, At(.227f, 2.344f, .478f), At(0, 2.328f, .572f), f.Plate, n);
                b.Quad(At(0, 2.328f, .572f), At(.227f, 2.344f, .478f), At(.217f, 2.408f, .34f),
                    At(0, 2.408f, .34f), f.Plate, Vector3.up);
                b.Tube(a, e, .013f, .011f, Joint, 8);
                b.Tube(c, d, .027f, .025f, f.Plate);
                b.Tube(c, a, .019f, .022f, Steel);
                b.Tube(Vector3.Lerp(a, c, .31f), Vector3.Lerp(e, d, .31f), .012f, .011f, Joint);
                b.Tube(Vector3.Lerp(a, e, .67f) + n * .009f, Vector3.Lerp(c, d, .7f) + n * .008f, .009f, .005f, blue);
                b.Loft(x, Joint, f.Plate, .42f, (-.492f, 2.011f, .151f, .11f), (-.2f, 2.08f, .218f, .176f),
                    (.11f, 2.041f, .219f, .19f), (.359f, 1.996f, .162f, .119f), (.402f, 1.985f, .111f, .097f));
                GeuShoulder(b, f, x, s);
                MantlePlate(b, At(.102f, 1.761f, .348f), At(.424f, 1.998f, .357f), V(s * .21f, 0, 1),
                    .105f, .159f, .093f, f.Plate, f.Edge);
                MantlePlate(b, At(shoulder + .177f, 2.15f, -.19f), At(shoulder + .286f, 1.852f, -.041f),
                    V(s, .36f, .15f), .247f, .151f, .053f, f.Plate, f.Edge);
                MantlePlate(b, At(shoulder, 2.19f, .093f), At(shoulder, 2.077f, .37f),
                    Vector3.up, .198f, .143f, .034f, f.Plate, f.Edge);
                for (int j = 0; j < 3; j++)
                {
                    float z = .189f + .041f * j;
                    float y = 2.231f - (z - .093f) * .408f;
                    b.Box(x, z, .105f, .007f, y - .012f, y, j == 2 ? f.Badge : Joint);
                    var rail = At(.503f, 1.902f + .064f * j, -.048f);
                    b.Tube(rail, rail + V(0, 0, .234f), .024f, .021f, Steel);
                }
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 p = At(shoulder + .083f * j, 1.941f, .411f);
                    CommanderLens(b, p, Vector3.forward, .028f, Joint, j == 0 ? Lamp : Glass);
                }
                var strut = At(shoulder + .136f, 2.217f, -.303f);
                b.Tube(strut, strut + V(0, .088f, .007f), .012f, .012f, Steel);
                b.Tube(strut + V(0, .088f, .007f), strut + V(0, .088f, .224f), .012f, .012f, Steel);
                b.Tube(strut + V(0, .088f, .224f), strut + V(0, 0, .234f), .012f, .012f, Steel);
            }

            RadioWhip(b, V(-shoulder, 2.23f, -.246f), .512f, .235f);
            RadioWhip(b, V(-shoulder + .081f, 2.235f, -.262f), .33f, .155f);
            b.Hull(Chamfer, 0, .449f, .15f, .101f, 1.826f, 2.002f, Joint, Steel);
            for (int j = 0; j < 5; j++)
                b.Box(0, .552f, .124f, .014f, 1.849f + j * .03f, 1.862f + j * .03f, j == 4 ? f.Edge : Steel);
            CommanderLens(b, V(-.294f, 2.062f, .568f), Vector3.forward, .055f, Joint, blue);
            CommanderLens(b, V(.294f, 2.062f, .568f), Vector3.forward, .055f, Joint, Lamp);
            // A rack of capped smoke launchers sits beside the vertical upgrade port.
            for (int row = 0; row < 2; row++)
                for (int i = -1; i <= 1; i++)
                {
                    var anchor = V(shoulder + .093f * i, 2.16f, -.333f + .117f * row);
                    var axis = V(.21f, .83f, .53f);
                    b.Tube(anchor, anchor + axis * .24f, .049f, .047f, Joint, 10, Dark);
                    b.Tube(anchor + axis * .195f, anchor + axis * .223f, .051f, .051f, f.Edge, 10);
                }
            for (int i = -1; i <= 1; i += 2)
                b.Tube(V(.103f * i, 1.609f, -.27f), V(.103f * i, 2.073f, -.511f), .013f, .012f, Steel);
            for (int j = 0; j < 7; j++)
            {
                var p = V(0, 1.621f + .071f * j, -.278f - .037f * j);
                b.Tube(p - Vector3.right * .105f, p + Vector3.right * .105f, .011f, .011f, j == 6 ? Warning : Piston);
            }
        }

        // Marshal: a low sensor bar between two turbine housings, with exposed cooling lines.
        static void MarshalArmor(Forge b, Finish f, float shoulder)
        {
            BrigadeTorso(b, false, f);
            var amber = new Alloy(1, .167f, .024f, emissive: .94f, roughness: .18f);
            b.Loft(0, f.Carbon, f.Plate, .48f, (-.199f, 2.083f, .202f, .094f),
                (.049f, 2.143f, .294f, .143f), (.32f, 2.121f, .256f, .146f),
                (.582f, 2.085f, .162f, .116f), (.733f, 2.023f, .079f, .066f));
            b.Loft(0, Dark, Joint, .74f, (.25f, 1.981f, .16f, .166f),
                (.496f, 1.926f, .183f, .121f), (.698f, 1.932f, .089f, .073f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                float x = shoulder * s;
                var axis = V(s * .143f, -.074f, 1).normalized;
                var hub = At(shoulder + .069f, 2.003f, .295f);
                Vector3 Ring(float t) => hub + axis * t;
                b.Tube(Ring(-.54f), Ring(-.18f), .153f, .233f, Joint, 18);
                b.Tube(Ring(-.186f), Ring(-.049f), .233f, .202f, f.Plate, 20, Dark);
                b.Tube(Ring(-.052f), Ring(-.021f), .209f, .202f, f.Edge, 20, Joint);
                b.Tube(Ring(-.025f), Ring(-.011f), .171f, .178f, Steel, 20, Dark);
                var u = Vector3.Cross(Vector3.up, axis).normalized;
                var v = Vector3.Cross(axis, u);
                Vector3 Blade(float i, float radius, float height) => Ring(height) +
                    radius * (Mathf.Cos(i * Mathf.PI / 8) * u + Mathf.Sin(i * Mathf.PI / 8) * v);
                for (int j = 0; j < 16; ++j)
                {
                    b.Quad(Blade(j, .058f, .01f), Blade(j + .76f, .163f, .015f), Blade(j + 1.42f, .163f, -.009f),
                        Blade(j + .7f, .058f, -.009f), j % 4 == 0 ? f.Edge : Steel, axis);
                    var nut = Blade(j, .192f, -.022f);
                    b.Tube(nut, nut + axis * .009f, .008f, .007f, Joint, 6);
                }
                b.Tube(Ring(-.037f), Ring(.036f), .083f, .066f, Joint, 12, f.Edge);
                b.Tube(Ring(.027f), Ring(.076f), .062f, .038f, Steel, 12, Dark);
                if (s < 0) b.Tube(Ring(.025f), V(x, 1.99f, .383f), .078f, .073f, Joint, 10);
                else b.Tube(At(shoulder, 2.146f, .263f), At(shoulder, 2.236f, .252f), .101f, .079f, Joint);
                DriveBlade(b, f, s, (-.651f, .917f, 2.336f, .061f, .068f),
                    (-.228f, .811f, 2.243f, .133f, .165f), (.13f, .781f, 2.179f, .114f, .103f),
                    (.271f, .756f, 2.153f, .062f, .077f));
                DriveBlade(b, f, s, (-.951f, .709f, 2.574f, .043f, .071f),
                    (-.698f, .638f, 2.506f, .087f, .16f), (-.404f, .503f, 2.27f, .106f, .13f),
                    (-.185f, .439f, 2.156f, .091f, .134f));
                b.Tube(At(.392f, 2.057f, -.286f), At(.63f, 2.416f, -.692f), .035f, .021f, Steel);
                // Nested cheek blades leave the vertical heat exchanger visible.
                for (int j = 0; j < 3; j++)
                {
                    float lift = j * .102f;
                    MantlePlate(b, At(.118f, 1.628f + lift, .297f + lift * .77f),
                        At(.365f + .03f * j, 1.831f + lift, .164f), At(.523f, .13f, 1),
                        .048f, .087f, .063f, f.Plate, f.Edge, false);
                    var pipe = At(.234f + .039f * j, 1.58f, -.04f);
                    var joint = At(.372f + .034f * j, 1.747f, -.181f);
                    b.Tube(pipe, joint, .018f, .019f, ThreaderCable);
                    b.Tube(joint, At(.357f + .039f * j, 1.968f, -.288f), .019f, .021f, ThreaderCable);
                    b.Tube(pipe, At(.17f, 1.419f, -.102f), .018f, .014f, Joint);
                }
                for (int j = 0; j < 5; j++)
                {
                    var a = At(.023f, 1.684f + j * .043f, .34f + j * .041f);
                    b.Tube(a, a + At(.117f, .055f, -.042f), .014f, .009f, f.Edge, 6);
                }
                b.Rib(At(.067f, 1.893f, .648f), At(.277f, 1.958f, .567f),
                    At(.319f, 2.159f, .054f), .061f, .056f, f, f.Edge, At(1, 0, 1));
                b.Quad(At(0, 2.017f, .759f), At(.219f, 2.101f, .55f), At(.213f, 2.17f, .555f),
                    At(0, 2.091f, .766f), Glass, At(1, 0, 1));
                b.Quad(At(.009f, 2.046f, .763f), At(.172f, 2.111f, .607f), At(.2f, 2.15f, .581f),
                    At(.013f, 2.074f, .761f), amber, At(1, 0, 1));
                b.Quad(At(0, 2.091f, .766f), At(.213f, 2.17f, .555f), At(.202f, 2.235f, .459f),
                    At(0, 2.119f, .735f), f.Edge, At(1, 1, 1));
                for (int j = 0; j < 3; j++)
                    CommanderLens(b, At(.05f + .045f * j, 1.946f + j * .024f, .709f - j * .031f),
                        At(.48f, 0, 1), .019f, Steel, j == 1 ? amber : Glass);
            }
        }

        // Envoy: an optical column inside a split ceramic cowl and an open triangulated array.
        static void EnvoyArmor(Forge b, Finish f, float shoulder)
        {
            IskurMasts(b, false, f);
            var violet = new Alloy(.432f, .243f, 1, emissive: .95f, roughness: .13f);
            b.Shell(0, Joint, f.Carbon, .61f, (1.936f, .319f, .098f, .1f),
                (2.204f, .299f, .163f, .212f), (2.479f, .173f, .136f, .143f), (2.566f, .107f, .063f, .084f));
            b.Loft(0, Joint, f.Edge, .72f, (.021f, 2.357f, .138f, .181f), (.293f, 2.326f, .171f, .17f),
                (.441f, 2.283f, .136f, .143f), (.562f, 2.251f, .077f, .11f));
            CommanderLens(b, V(0, 2.251f, .613f), V(0, .1f, 1), .094f, f.Edge, violet);
            CommanderLens(b, V(0, 2.095f, .548f), Vector3.forward, .044f, f.Plate, Glass);
            for (int i = 0; i < 5; i++)
            {
                float z = .427f - i * .048f;
                b.Box(0, z, .046f, .012f, 2.39f + i * .035f, 2.415f + i * .035f, i == 1 ? violet : f.Edge);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                var outboard = At(1, 0, 0);
                b.Loft(s * shoulder, Joint, f.Plate, .69f, (-.278f, 2.066f, .113f, .086f),
                    (.04f, 2.031f, .186f, .136f), (.266f, 2.01f, .137f, .121f), (.415f, 1.99f, .078f, .073f));
                IskurSpar(b, f, At(shoulder, 2.133f, -.154f), At(.904f, 1.869f, .264f), .132f, .044f, .058f, outboard);
                IskurSpar(b, f, At(.213f, 2.204f, .152f), At(.566f, 1.984f, .281f), .138f, .052f, .05f, Vector3.forward);
                MantlePlate(b, At(.056f, 1.661f, .291f), At(.416f, 2.076f, .309f), At(.297f, .05f, 1), .063f, .15f,
                    .08f, f.Plate, f.Edge, false);
                IskurSpar(b, f, At(.068f, 1.763f, .401f), At(.308f, 2.01f, .423f), .042f, .074f, .039f, Vector3.forward);
                IskurFork(b, f, At(.137f, 1.445f, .152f), At(.436f, 1.896f, .183f),
                    At(.186f, 1.593f, -.169f), .062f, outboard);
                MantlePlate(b, At(.1f, 2.099f, .531f), At(.168f, 2.514f, .297f), At(.65f, .39f, .82f),
                    .034f, .098f, .047f, f.Plate, f.Stripe, false);
                IskurSpar(b, f, At(.151f, 2.157f, .363f), At(.154f, 2.622f, .051f),
                    .142f, .032f, .064f, outboard);
                var peak = At(.818f, 2.877f, -.663f);
                var basePin = At(.422f, 2.111f, -.352f);
                var bearing = At(1.053f, 2.341f, -.381f);
                IskurFork(b, f, basePin, peak, bearing, .111f, Vector3.forward);
                IskurSpar(b, f, At(.418f, 2.485f, -.51f), peak, .046f, .031f, .028f);
                IskurSpar(b, f, bearing, At(1.168f, 2.048f, -.689f), .126f, .023f, .035f, outboard);
                for (int j = 0; j < 6; j++)
                {
                    var a = Vector3.Lerp(basePin, peak, .43f + .075f * j);
                    var c = Vector3.Lerp(bearing, peak, .16f + .112f * j);
                    b.Tube(a, c, .013f, .01f, j == 5 ? f.Stripe : Steel, 6);
                    b.Tube(a, c + V(0, .04f, -.019f), .008f, .008f, Joint, 5);
                }
                IskurOptics(b, f, peak, Vector3.forward, .044f);
                IskurHatch(b, f, s * shoulder, -.065f, 2.167f, .074f);
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 p = At(.028f, 1.832f + .065f * i, .37f + .015f * i);
                    b.Tube(p, p + At(.09f, .052f, .019f), .015f, .008f, i == 1 ? violet : f.Edge, 6);
                }
            }
        }

        // Regent: overlapping scutes on the ribs and shoulders, anchored to banks of living muscle.
        static void RegentArmor(Forge b, Finish f, float shoulder)
        {
            XebyllTorso(b, false, f, true);
            var teal = new Alloy(.052f, .708f, .588f, emissive: .86f, roughness: .16f);
            b.Loft(0, BroodMuscle, f.Plate, .91f, (-.302f, 2.251f, .163f, .084f),
                (.037f, 2.273f, .323f, .189f), (.342f, 2.227f, .29f, .213f),
                (.64f, 2.151f, .18f, .147f), (.773f, 2.075f, .087f, .078f));
            b.Loft(0, Joint, BroodBronze, .79f, (.266f, 1.99f, .191f, .171f),
                (.503f, 2.018f, .148f, .131f), (.704f, 2.05f, .12f, .105f));
            b.Tube(V(0, 1.935f, .351f), V(0, 1.935f, .506f), .124f, .079f, Joint, 12, BroodBronze);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                var front = At(.49f, 0, 1);
                b.Loft(shoulder * s, BroodMuscle, f.Plate, .91f, (-.469f, 2.117f, .164f, .132f),
                    (-.191f, 2.09f, .278f, .249f), (.127f, 2.051f, .242f, .19f),
                    (.353f, 1.998f, .15f, .137f), (.402f, 1.996f, .079f, .087f));
                for (int i = 0; i < 4; i++)
                {
                    float h = .127f * i;
                    var root = At(.035f, 1.521f + h, .259f + h * .578f);
                    var bow = At(.367f + .067f * i, 1.649f + h, .39f + h * .71f);
                    var end = At(.339f + .063f * i, 1.771f + h, -.088f);
                    b.Rib(root, bow, end, .114f + i * .012f, .095f, f, BroodBronze, front, .46f);
                    b.Rib(root + V(0, .036f, .04f), bow + V(0, .044f, .039f), end, .027f, .058f, f, BroodVein, front);
                    var tendon = At(.188f + .052f * i, 1.425f + .049f * i, -.123f);
                    b.Tube(tendon, At(.469f + .059f * i, 1.945f, -.265f), .022f, .04f, BroodMuscle, 8);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = .209f - i * .242f;
                    var root = At(shoulder + .151f, 2.002f, z);
                    var arch = At(.951f + .053f * i, 2.305f, z - .137f);
                    var barb = At(1.221f - .104f * i, 2.339f + .158f * i, z - .484f);
                    b.Rib(root, arch, barb, .129f, .088f, f, BroodBronze, At(1, .55f, 0));
                    b.Tube(root, Vector3.Lerp(root, arch, .42f), .115f, .092f, BroodBronze, 12, Joint);
                    b.Rib(At(.146f, 2.271f, .526f - .174f * i), At(.277f, 2.528f, .478f - .223f * i),
                        At(.212f + .073f * i, 2.599f + .059f * i, -.014f - .279f * i), .089f, .065f, f, BroodBronze);
                    var p = At(.109f + .061f * i, 2.094f + .044f * i, .749f - .089f * i);
                    CommanderLens(b, p, front, .034f - .006f * i, BroodBronze, teal);
                }
                b.Rib(At(.072f, 2.173f, .714f), At(.228f, 2.362f, .526f),
                    At(.42f, 2.283f, -.113f), .076f, .082f, f, BroodVein);
                b.Rib(At(.231f, 2.106f, .456f), At(.277f, 1.997f, .838f),
                    At(.063f, 1.841f, .714f), .104f, .076f, f, BroodBronze, front);
                b.Rib(At(.116f, 2.061f, .672f), At(.151f, 1.961f, .801f),
                    At(.034f, 1.917f, .76f), .048f, .043f, f, FieldBronze, front);
                for (int j = 0; j < 5; j++)
                {
                    var p = At(shoulder - .082f + .042f * j, 2.061f, .373f - .008f * Mathf.Abs(2 - j));
                    b.Tube(p, p + At(.028f, .081f, -.046f), .012f, .006f, j == 2 ? teal : BroodVein, 6);
                }
            }
        }
    }
}
