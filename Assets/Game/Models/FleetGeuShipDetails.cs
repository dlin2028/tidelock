using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Forty Fathoms
        static void FortyFathomsFoundation(Forge b, Finish f, Vector3 root, float rise, float size, bool main)
        {
            float z = root.z, top = root.y + rise;
            float shoulder = top - .32f * size;
            if (main)
            {
                // The inner bow gun sits one deck above the end barbettes.
                float step = Mathf.Min(shoulder, .37f);
                Deckhouse(b, f.Plate, Steel, (root.y - .012f, z, .205f, .208f),
                    (step, z, .174f, .181f));
                b.Hull(Chamfer, 0, z, .182f, .186f, step - .022f, step, Joint, f.Edge);
                if (shoulder > step)
                    Deckhouse(b, f.Plate, Steel, (step, z, .171f, .174f),
                        (shoulder, z, .148f, .136f));
            }
            else
            {
                // The launcher is carried on the forward end of the bridge roof.
                Deckhouse(b, f.Plate, Steel, (.682f, z - .121f, .169f, .235f),
                    (shoulder, z - .046f, .119f, .141f));
                b.Hull(Chamfer, 0, z - .046f, .134f, .155f, shoulder - .024f, shoulder, Joint, f.Edge);
            }
            b.Hull(Circle12, 0, z, .79f * size, .79f * size, shoulder, top, Steel, Joint);
        }

        private void FortyFathomsBridge(Design design, Finish f)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.15f, .066f, .191f, .464f),
                (.401f, .079f, .178f, .431f));
            b.Hull(Chamfer, 0, .079f, .195f, .439f, .399f, .425f, Joint, f.Edge);
            Deckhouse(b, f.Plate, Steel, (.424f, .147f, .176f, .352f),
                (.575f, .181f, .152f, .298f));
            Deckhouse(b, Glass, Joint, (.575f, .181f, .152f, .298f),
                (.657f, .185f, .17f, .306f));
            b.Hull(Chamfer, 0, .185f, .19f, .318f, .656f, .684f, f.Plate, f.Edge);
            for (int i = -2; i <= 2; i++)
                b.Tube(V(i * .054f, .574f, .479f), V(i * .061f, .658f, .491f), .005f, .005f, f.Edge, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -3; i <= 3; i++)
                    b.Tube(V(side * .152f, .574f, .181f + i * .074f),
                        V(side * .17f, .658f, .185f + i * .076f), .005f, .005f, f.Edge, 4);
                GeuCatwalk(b, side * .184f, -.264f, .238f, .425f, .058f);
                b.Box(side * .182f, .11f, .009f, .099f, .284f, .376f, Dark);
                for (int i = 0; i < 4; i++)
                    b.Box(side * .19f, .11f, .005f, .095f, .29f + i * .021f, .298f + i * .021f, Steel);
            }
            Deckhouse(b, Joint, f.Plate, (.421f, -.237f, .088f, .105f),
                (.487f, -.284f, .061f, .061f));
            GeuForemast(design, f, V(0, .487f, -.284f), .178f);

            // Twin exhaust slots and a low aft optical rangefinder between the intake hoods.
            Deckhouse(b, f.Plate, Steel, (.145f, -.611f, .139f, .284f),
                (.339f, -.634f, .12f, .25f));
            Deckhouse(b, Steel, Joint, (.338f, -.493f, .111f, .11f),
                (.466f, -.529f, .097f, .079f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .046f, -.529f, .036f, .062f, .466f, .474f, Dark);
                b.Box(s * .124f, -.779f, .024f, .032f, .389f, .442f, f.Edge);
                b.Box(s * .124f, -.813f, .017f, .004f, .399f, .43f, Glass);
            }
            b.Hull(Chamfer, 0, -.779f, .084f, .079f, .337f, .441f, f.Plate, f.Edge);
            b.Box(0, -.779f, .124f, .017f, .405f, .426f, Steel);
        }

        static void GeuFortyFathomsDetails(Forge b, Finish f)
        {
            // Swept shoulders carry the outer foil bearings clear of the waterline.
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = Outline(-side, -.57f, -.61f * side, -.74f, .78f * side, -.88f,
                    side, -.72f, side, -.14f, -.54f * side, .87f, -side, 1);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * .779f;
                    float arm = side * (end > 0 ? .346f : .416f);
                    float hinge = arm + side * .125f;
                    b.Hull(shoulder, arm, z, .161f, .205f, .009f, .069f, Joint, Steel, .08f);
                    b.Hull(shoulder, arm, z, .158f, .199f, .055f, .148f, f.Plate, f.Plate.Shade(1.2f), .115f);
                    Vector3 Paint(float x, float dz) => V(arm + x * side, .149f, z + dz);
                    b.Quad(Paint(-.043f, -.122f), Paint(.018f, -.129f), Paint(.018f, .028f),
                        Paint(-.043f, .078f), f.Stripe, Vector3.up);
                    b.Quad(Paint(.031f, -.131f), Paint(.052f, -.134f), Paint(.052f, .001f),
                        Paint(.031f, .018f), f.Badge, Vector3.up);

                    b.Hull(Chamfer, hinge, z, .078f, .093f, -.229f, -.187f, Steel, f.Plate);
                    b.Shell(hinge, f.Plate, Steel, .53f, (-.207f, z, .024f, .064f),
                        (-.018f, z - .045f, .033f, .079f), (.061f, z - .065f, .048f, .091f));
                    Vector3 Pin(float dz) => V(hinge, .085f, z + dz);
                    b.Tube(Pin(-.169f), Pin(.044f), .063f, .074f, Joint, 10, Steel);
                    b.Tube(Pin(.041f), Pin(.061f), .065f, .062f, f.Edge, 10, Dark);
                    b.Tube(Pin(.059f), Pin(.07f), .042f, .038f, Steel, 8, Warning);
                    b.Tube(Pin(.069f), Pin(.075f), .019f, .016f, Joint, 6, Piston);
                    b.Hull(Chamfer, hinge, z - .067f, .051f, .093f, .119f, .174f, f.Plate, f.Edge);
                    b.Box(hinge, z - .092f, .033f, .036f, .173f, .18f, Dark);
                    b.Box(hinge, z - .11f, .024f, .008f, .179f, .183f, end > 0 ? Lamp : Hot);
                    b.Box(hinge, z - .074f, .024f, .006f, .179f, .185f, Steel);
                }

                float intake = side * .224f;
                b.Shell(intake, f.Plate, Joint, .31f, (.13f, -.498f, .103f, .164f),
                    (.254f, -.482f, .082f, .122f));
                b.Loft(intake, f.Plate, f.Plate.Shade(1.17f), .29f,
                    (-.668f, .216f, .062f, .048f), (-.516f, .284f, .084f, .086f),
                    (-.395f, .294f, .092f, .094f), (-.358f, .294f, .085f, .084f));
                b.Box(intake, -.357f, .069f, .007f, .233f, .355f, Dark);
                for (int vane = -1; vane <= 1; vane++)
                {
                    float y = .289f + vane * .034f;
                    b.Box(intake, -.349f, .065f, .009f, y, y + .01f, f.Edge);
                }
                b.Box(intake, -.341f, .005f, .005f, .236f, .352f, Steel);
                Vector3 Hood(float x, float z) => V(intake + x, .389f + .149f * (z + .395f), z);
                b.Quad(Hood(-.06f, -.468f), Hood(.06f, -.468f), Hood(.06f, -.423f),
                    Hood(-.06f, -.423f), f.Stripe, Vector3.up);
            }
        }

        // Hinterland
        // The directors stand on the ends of the deckhouse. Leave only a
        // shallow steel bearing exposed below each rotating assembly.
        static void HinterlandFoundation(Forge b, Finish f, Vector3 root, float rise, float size, bool main)
        {
            float z = root.z, top = root.y + rise;
            float shoulder = top - .29f * size;
            if (main)
            {
                Deckhouse(b, f.Plate, Steel, (root.y - .012f, z, size * 1.23f, size * .96f),
                    (shoulder, z, size * .96f, size * .81f));
            }
            else
            {
                float inward = z > 0 ? -1 : 1;
                float step = root.y + rise * .46f;
                Deckhouse(b, f.Plate, Steel,
                    (root.y - .012f, z + inward * .174f, .26f, .315f),
                    (step, z + inward * .145f, .213f, .218f));
                b.Hull(Chamfer, 0, z + inward * .145f, .229f, .23f, step - .009f, step + .018f, Joint, f.Edge);
                Deckhouse(b, f.Plate, Steel, (step + .016f, z + inward * .089f, .178f, .165f),
                    (shoulder, z, .124f, .092f));
                b.Hull(Chamfer, 0, z, .143f, .101f, shoulder - .019f, shoulder + .004f, Joint, f.Edge);
            }
            b.Hull(Circle12, 0, z, size * .79f, size * .79f, shoulder, top, Steel, Joint);
        }

        private void HinterlandBridge(Design design, Finish f)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.178f, -.225f, .34f, .471f),
                (.392f, -.225f, .285f, .425f));
            b.Hull(Chamfer, 0, -.222f, .302f, .437f, .387f, .415f, Joint, f.Edge);

            // Forward-canted windows below the flag deck and optical rangefinder.
            Deckhouse(b, f.Plate, Steel, (.413f, -.146f, .244f, .225f),
                (.533f, -.146f, .211f, .188f));
            Deckhouse(b, Glass, Joint, (.533f, -.146f, .211f, .188f),
                (.588f, -.139f, .222f, .195f));
            b.Hull(Chamfer, 0, -.139f, .24f, .21f, .586f, .606f, f.Plate, f.Edge);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .051f, .532f, .042f), V(i * .054f, .589f, .056f), .005f, .005f, f.Edge, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .272f, -.497f, .104f, .414f, .056f);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .211f, .532f, -.146f + i * .064f),
                        V(s * .222f, .589f, -.139f + i * .067f), .005f, .005f, f.Edge, 4);
            }
            Deckhouse(b, Joint, f.Plate, (.413f, -.47f, .117f, .122f),
                (.673f, HinterlandMast, .064f, .062f));
            GeuForemast(design, f, V(0, .673f, HinterlandMast), .261f);
        }

        const float HinterlandMast = -.232f - .261f * .822f - .041f;

        static void GeuHinterlandDetails(Design design, Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Raked exhaust trunks rise from the machinery boxes aft of the escort turrets.
                float x = side * .477f;
                b.Hull(Chamfer, x, -1.346f, .126f, .208f, .331f, .385f, Joint, Steel, .07f);
                b.Shell(x, f.Plate, f.Plate.Shade(1.19f), .31f,
                    (.379f, -1.346f, .118f, .198f), (.47f, -1.365f, .114f, .174f),
                    (.67f, -1.458f, .088f, .107f));
                b.Shell(x, f.Stripe, f.Stripe, .31f,
                    (.531f, -1.393f, .109f, .156f), (.594f, -1.423f, .101f, .135f));
                b.Shell(x, f.Badge, f.Badge, .31f,
                    (.605f, -1.428f, .099f, .132f), (.625f, -1.437f, .096f, .125f));
                b.Hull(Chamfer, x, -1.458f, .101f, .121f, .648f, .689f, Joint, Steel, .09f);
                b.Hull(Chamfer, x, -1.458f, .081f, .104f, .688f, .694f, Steel, f.Carbon);
                for (int i = -1; i <= 1; ++i)
                    b.Box(x, -1.458f + i * .046f, .079f, .005f, .693f, .703f, i == 0 ? f.Edge : Joint);
                b.Box(x, -1.181f, .089f, .037f, .374f, .463f, Joint);
                for (int i = 0; i < 3; ++i)
                    b.Box(x, -1.144f, .073f, .012f, .39f + i * .023f, .397f + i * .023f, f.Edge);
                b.Box(x, -1.17f, .098f, .044f, .462f, .479f, f.Plate);
                b.Box(x, -1.128f, .046f, .006f, .463f, .473f, Lamp);
                Vector3 Intake(float a) => V(side * a, .463f, -1.403f);
                b.Roller(design.Profile, Intake(.565f), Intake(.61f), .071f, .071f, Joint, 12, f.Edge);
                b.Roller(design.Profile, Intake(.608f), Intake(.619f), .059f, .055f, Steel, 12, Dark);
                for (int i = -1; i <= 1; ++i)
                    b.Box(side * .619f, -1.403f, .005f, .028f, .46f + i * .022f, .467f + i * .022f, Steel);

                // Armoured buoyancy blisters stay below the gun arcs, outside the handrails.
                float belt = side * .733f;
                b.Loft(side * .717f, Joint, Steel, .36f, (-.883f, .041f, .064f, .062f),
                    (-.652f, .03f, .11f, .121f), (.346f, .03f, .11f, .121f),
                    (.55f, .069f, .064f, .058f));
                b.Loft(belt, f.Plate, f.Plate.Shade(1.17f), .33f, (-.857f, .109f, .059f, .041f),
                    (-.622f, .132f, .092f, .083f), (.328f, .132f, .092f, .083f),
                    (.522f, .111f, .061f, .045f));
                b.Loft(belt, f.Stripe, f.Stripe, .33f, (.103f, .132f, .095f, .086f),
                    (.242f, .132f, .095f, .086f));
                b.Loft(belt, f.Badge, f.Badge, .33f, (.269f, .132f, .095f, .086f),
                    (.305f, .132f, .095f, .086f));
                b.Hull(Chamfer, belt, -.294f, .06f, .288f, .207f, .224f, Joint, Dark, .08f);
                for (int i = 0; i < 3; ++i)
                {
                    float z = -.474f + i * .18f;
                    b.Hull(Chamfer, belt, z, .053f, .084f, .223f, .24f, Steel, f.Edge, .09f);
                    b.Box(belt + side * .022f, z, .008f, .037f, .239f, .245f, Joint);
                }
                b.Box(side * .825f, -.148f, .009f, .455f, .091f, .118f, Dark);
                b.Box(side * .834f, .172f, .004f, .042f, .098f, .11f, f.Core);
            }
        }

        // Fleet Tender
        static void GeuFleetTenderDetails(Forge b, Finish f)
        {
            // A twin-girder salvage crane lifts engine blocks at the head of the repair slip.
            const float bridge = -.421f, trolley = .048f;
            var enamel = Warning.Shade(1.16f);
            var casing = f.Plate.Shade(1.26f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .416f;
                b.Hull(Chamfer, x, bridge, .108f, .244f, .311f, .379f, Joint, Steel, .082f);
                b.Box(x, bridge, .078f, .221f, .376f, .394f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                {
                    float foot = bridge + end * .186f;
                    b.Hull(Chamfer, x, foot, .094f, .057f, .373f, .465f, casing, f.Edge);
                    b.Shell(x, casing, f.Edge, .24f,
                        (.455f, foot, .078f, .045f),
                        (.829f, bridge + end * .097f, .052f, .036f),
                        (.912f, bridge + end * .074f, .078f, .044f));
                    b.Tube(V(x, .487f, foot), V(side * .253f, .923f, bridge + end * .074f),
                        .022f, .016f, Steel, 6);
                    float stripe = side * .337f;
                    b.Box(stripe, bridge + end * .116f, .026f, .006f, .927f, 1.014f, f.Badge);
                    b.Box(stripe - side * .048f, bridge + end * .116f, .009f, .006f, .927f, 1.014f, f.Badge);
                }
                b.Box(x, bridge, .045f, .153f, .568f, .602f, Joint);
                b.Hull(Chamfer, x, bridge, .102f, .133f, .86f, .924f, f.Plate, Steel);
                b.Box(x, bridge, .084f, .106f, 1.015f, 1.052f, casing);
                b.Box(x, bridge, .077f, .023f, 1.051f, 1.056f, f.Stripe);
                b.Post(x, bridge - .068f, 1.05f, 1.077f, .02f, Joint);
                b.Post(x, bridge - .068f, 1.076f, 1.098f, .014f, Hot);
                float beam = bridge + side * .074f;
                b.Box(0, beam, .526f, .049f, .905f, .929f, Joint);
                b.Box(0, beam, .52f, .041f, .926f, 1.016f, enamel);
                b.Box(0, beam, .529f, .049f, 1.013f, 1.028f, f.Edge);
                b.Box(0, beam, .385f, .014f, 1.026f, 1.043f, Steel);
            }

            b.Hull(Chamfer, trolley, bridge, .143f, .119f, 1.039f, 1.094f, Joint, f.Edge);
            b.Hull(Chamfer, trolley, bridge, .106f, .086f, 1.09f, 1.155f, casing, f.Badge);
            b.Box(trolley, bridge, .031f, .079f, 1.151f, 1.159f, f.Stripe);
            b.Tube(V(trolley - .124f, .986f, bridge), V(trolley + .124f, .986f, bridge), .029f, .029f, Steel, 10);
            b.Hull(Chamfer, trolley, bridge, .157f, .078f, .469f, .522f, enamel, f.Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = trolley + side * .102f;
                b.Box(x, bridge, .018f, .026f, .966f, 1.048f, Joint);
                b.Tube(V(x, .546f, bridge), V(x, .986f, bridge), .007f, .007f, Piston, 5);
                b.Tube(V(x, .529f, bridge - .033f), V(x, .529f, bridge + .033f), .032f, .032f, Joint, 8, Steel);
                b.Box(x, bridge, .026f, .043f, .444f, .48f, Joint);
                b.Box(x, bridge, .018f, .032f, .438f, .446f, f.Core);
                b.Box(trolley, bridge + side * .078f, .048f, .004f, .483f, .503f, Dark);
            }

            const float cab = -.422f;
            b.Hull(Chamfer, cab, -.244f, .097f, .079f, .741f, .813f, f.Plate, f.Edge);
            b.Shell(cab, Glass, Glass, .24f, (.806f, -.234f, .084f, .067f), (.859f, -.229f, .091f, .072f));
            b.Hull(Chamfer, cab, -.235f, .103f, .086f, .854f, .879f, casing, f.Edge);
            b.Box(cab, -.157f, .005f, .012f, .805f, .86f, f.Edge);
            b.Box(cab, -.166f, .044f, .008f, .775f, .789f, Lamp);
        }

        // Channel Bastion
        private void ChannelBastionBridge(Design design, Finish f)
        {
            var b = design.Hull;
            // A continuous signal deck carries the chaff mortars on its outer wings.
            Deckhouse(b, f.Plate, Steel, (.151f, -.018f, .245f, .382f),
                (.256f, -.014f, .216f, .344f));
            b.Hull(Chamfer, 0, .137f, .366f, .253f, .249f, .271f, Joint, f.Edge);
            Deckhouse(b, f.Plate, Steel, (.269f, .066f, .219f, .252f),
                (.338f, .064f, .193f, .229f));
            Deckhouse(b, Glass, Joint, (.338f, .064f, .193f, .229f),
                (.391f, .07f, .204f, .235f));
            // The roof doubles as the close-defense turntable foundation.
            b.Hull(Chamfer, 0, .067f, .219f, .249f, .389f, .409f, f.Plate, f.Edge);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .051f, .337f, .294f), V(i * .054f, .392f, .306f), .004f, .004f, f.Edge, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(side * .194f, .337f, .064f + i * .081f),
                        V(side * .205f, .392f, .07f + i * .081f), .004f, .004f, f.Edge, 4);
                b.Hull(Chamfer, side * .285f, .089f, .066f, .147f, .27f, .308f, f.Plate, Steel);
                b.Box(side * .285f, .177f, .051f, .022f, .307f, .312f, f.Stripe);
                b.Box(side * .285f, .14f, .051f, .006f, .307f, .312f, f.Badge);
                for (int i = 0; i < 4; i++)
                    b.Box(side * .285f, -.006f + i * .036f, .046f, .009f, .307f, .313f, Dark);
            }
            Deckhouse(b, Joint, f.Plate, (.253f, -.263f, .104f, .095f),
                (.46f, -.295f, .053f, .051f));
            GeuForemast(design, f, V(0, .46f, -.295f), .149f);
        }

        static void GeuChannelBastionDetails(Design design, Forge b, Finish f)
        {
            // A four-face search radar spans an open A-frame aft of the interceptor.
            const float mast = -1.185f;
            b.Hull(Chamfer, 0, mast, .231f, .291f, .154f, .195f, Joint, f.Plate, .065f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .146f;
                b.Hull(Chamfer, x, mast, .061f, .263f, .189f, .225f, Steel, f.Edge, .09f);
                b.Shell(x, f.Plate, f.Edge, .28f,
                    (.218f, mast + .162f, .051f, .075f), (.436f, mast + .024f, .036f, .052f));
                b.Shell(x, Joint, f.Plate, .28f,
                    (.217f, mast - .178f, .043f, .054f), (.44f, mast - .036f, .033f, .05f));
                b.Tube(V(side * .19f, .219f, mast - .18f), V(side * .18f, .43f, mast - .038f),
                    .015f, .012f, Steel, 6);
                b.Box(x, mast, .046f, .071f, .223f, .23f, Dark);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, mast + i * .044f, .039f, .01f, .229f, .237f, Steel);
            }
            b.Hull(Chamfer, 0, mast, .232f, .172f, .419f, .466f, Joint, Steel, .05f);
            b.Hull(Chamfer, 0, mast, .238f, .177f, .453f, .481f, f.Stripe, f.Edge, .04f);
            var tile = new Alloy(.201f, .319f, .349f, emissive: .043f, metal: .42f, roughness: .285f);
            for (int face = 0; face < 4; face++)
            {
                Vector3 normal = face == 0 ? Vector3.forward : face == 1 ? Vector3.right :
                    face == 2 ? Vector3.back : Vector3.left;
                Vector3 across = Vector3.Cross(Vector3.up, normal);
                Vector3 At(float x, float y, float depth)
                {
                    Vector3 p = normal * depth + across * x;
                    return V(p.x, y, mast + p.z * design.Profile.x / design.Profile.z);
                }
                b.Quad(At(-.18f, .48f, .225f), At(.18f, .48f, .225f),
                    At(.132f, .72f, .165f), At(-.132f, .72f, .165f), f.Plate.Shade(1.22f), normal);
                b.Quad(At(.18f, .48f, .225f), At(.225f, .48f, .18f),
                    At(.165f, .72f, .132f), At(.132f, .72f, .165f), f.Edge, normal + across);
                void Panel(float x, float y, float w, float h, float offset, Alloy paint)
                {
                    float depth = .195f - (y - .6f) * .25f + offset;
                    b.Quad(At(x - w, y - h, depth + h * .25f), At(x + w, y - h, depth + h * .25f),
                        At(x + w, y + h, depth - h * .25f), At(x - w, y + h, depth - h * .25f), paint, normal);
                }
                Panel(0, .604f, .117f, .1f, .001f, Dark);
                for (int row = -1; row <= 1; row++)
                for (int col = -1; col <= 1; col++)
                    Panel(col * .073f, .604f + row * .062f, .034f, .029f, .002f,
                        tile.Shade(row == 0 ? 1.08f : .94f));
                Panel(0, .493f, .027f, .004f, .001f, f.Core);
            }
            b.Hull(Chamfer, 0, mast, .175f, .13f, .718f, .747f, Steel, f.Plate, .1f);
            b.Box(0, mast + .071f, .122f, .022f, .746f, .75f, f.Stripe);
            b.Box(0, mast + .104f, .122f, .006f, .746f, .75f, f.Badge);
            b.Shell(0, f.Edge, Steel, .92f, (.741f, mast, .057f, .042f),
                (.815f, mast, .026f, .019f), (.823f, mast, .013f, .01f), (.949f, mast, .01f, .008f));
            b.Box(0, mast, .128f, .011f, .8f, .816f, Joint);
            for (int side = -1; side <= 1; side += 2)
                b.Post(side * .119f, mast, .808f, .889f, .006f, f.Edge);
            b.Post(0, mast, .942f, .963f, .015f, Hot);
        }

        // Stonewake
        private void StonewakeBridge(Design design, Finish f)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.151f, -.069f, .224f, .364f),
                (.29f, -.073f, .19f, .317f));
            b.Hull(Chamfer, 0, .024f, .214f, .222f, .288f, .307f, Joint, f.Edge);
            Deckhouse(b, f.Plate, Steel, (.305f, .023f, .171f, .196f),
                (.352f, .016f, .161f, .185f));
            Deckhouse(b, Glass, Joint, (.352f, .016f, .161f, .185f),
                (.406f, .022f, .17f, .191f));
            b.Hull(Chamfer, 0, .022f, .183f, .204f, .404f, .422f, f.Plate, f.Edge);
            for (int i = -2; i <= 2; i++)
                b.Box(i * .058f, .207f, .004f, .008f, .35f, .407f, f.Edge);
            for (int side = -1; side <= 1; side += 2)
                for (int i = -2; i <= 2; i++)
                    b.Box(side * .165f, .022f + i * .064f, .007f, .004f, .35f, .407f, f.Edge);

            // Keep the radar aft of the optical director and above the funnel.
            Deckhouse(b, f.Plate, Steel, (.287f, -.266f, .107f, .103f),
                (.487f, -.284f, .053f, .054f));
            GeuForemast(design, f, V(0, .487f, -.284f), .178f);
        }

        static void GeuStonewakeDetails(Forge b, Finish f)
        {
            // A wide optical rangefinder sits over the bridge hatch, ahead of the sweeping radar.
            const float director = -.028f;
            var canvas = f.Edge.Shade(1.18f);
            Deckhouse(b, f.Plate, Steel, (.42f, director, .112f, .086f),
                (.514f, director, .088f, .071f));
            b.Hull(Chamfer, 0, director, .116f, .089f, .507f, .551f, f.Plate, Steel, .11f);
            b.Hull(Chamfer, 0, director, .099f, .077f, .548f, .592f, Glass, Joint, .025f);
            for (int i = -2; i <= 2; i++)
                b.Box(i * .039f, .048f, .003f, .004f, .549f, .591f, canvas);
            b.Hull(Chamfer, 0, director, .117f, .094f, .586f, .612f, f.Edge, canvas, .23f);
            b.Box(0, director, .028f, .077f, .611f, .615f, f.Stripe);
            b.Box(.039f, director, .005f, .077f, .611f, .615f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                float eye = s * .199f;
                b.Tube(V(s * .076f, .533f, director), V(eye, .533f, director), .039f, .035f, Joint, 10);
                b.Tube(V(s * .118f, .533f, director), V(s * .141f, .533f, director), .044f, .044f, Steel, 10);
                b.Tube(V(s * .065f, .466f, director), V(eye, .511f, director), .015f, .011f, f.Edge, 6);
                b.Loft(eye, f.Plate.Shade(1.14f), canvas, .37f, (-.104f, .534f, .038f, .036f),
                    (-.079f, .534f, .053f, .052f), (.019f, .534f, .053f, .052f), (.035f, .534f, .046f, .045f));
                b.Box(eye, -.055f, .054f, .012f, .501f, .587f, f.Stripe);
                b.Box(eye, -.034f, .055f, .004f, .504f, .588f, f.Badge);
                b.Tube(V(eye, .534f, .034f), V(eye, .534f, .046f), .041f, .038f, Joint, 12, Steel);
                b.Tube(V(eye, .534f, .045f), V(eye, .534f, .049f), .031f, .029f, Dark, 12, Glass);
                b.Tube(V(eye, .534f, .048f), V(eye, .534f, .051f), .018f, .016f, Glass, 10, f.Conduit);
                b.Box(eye - .005f, .051f, .006f, .001f, .535f, .542f, f.Core);
                b.Hull(Chamfer, eye, .027f, .054f, .036f, .575f, .59f, Joint, f.Plate, .1f);

                float stack = s * .106f;
                b.Hull(Chamfer, stack, -.666f, .072f, .104f, .459f, .529f, f.Plate, canvas, .06f);
                b.Hull(Chamfer, stack, -.681f, .057f, .09f, .527f, .544f, Steel, Dark, .07f);
                for (int i = -2; i <= 2; i++)
                    b.Box(stack, -.681f + i * .031f, .051f, .004f, .543f, .551f, Steel);
                b.Box(stack, -.681f, .004f, .086f, .544f, .554f, f.Edge);
            }
        }

        // Crossing Guard
        private void CrossingGuardBridge(Design design, Finish f)
        {
            var b = design.Hull;
            // A narrow wheelhouse leaves room for the lookout wings and the aft vehicle lane.
            b.Hull(Chamfer, 0, .035f, .187f, .324f, .151f, .256f, f.Plate, f.Edge);
            b.Hull(Chamfer, 0, .086f, .159f, .233f, .251f, .278f, Joint, f.Plate);
            b.Hull(Chamfer, 0, .086f, .148f, .224f, .276f, .335f, Glass, Glass, 0);
            b.Hull(Chamfer, 0, .086f, .167f, .241f, .333f, .354f, f.Plate, f.Edge, .06f);
            for (int i = -2; i <= 2; i++)
                b.Box(i * .05f, .31f, .004f, .006f, .276f, .335f, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -2; i <= 2; i++)
                    b.Box(side * .148f, .086f + i * .071f, .005f, .005f, .276f, .335f, f.Plate);
                b.Box(side * .085f, -.171f, .041f, .048f, .253f, .267f, Joint);
                for (int i = 0; i < 4; i++)
                    b.Box(side * .085f, -.204f + i * .022f, .036f, .005f, .266f, .274f, Steel);
            }
            b.Hull(Chamfer, 0, -.108f, .048f, .058f, .348f, .426f, Joint, f.Plate);
            GeuForemast(design, f, V(0, .421f, -.108f), .178f);
            b.Hull(Chamfer, 0, .187f, .103f, .103f, .352f, .395f, f.Plate, Steel);
            b.Box(0, .187f, .069f, .069f, .394f, .403f, Joint);

            // The forecastle narrows with the bow. Flat armour plates support the gun
            // above the missile rack while leaving a walkway along each side.
            var deck = Outline(-.76f,-1, .76f,-1, 1,-.72f, .94f,.28f,
                .56f,1, -.56f,1, -.94f,.28f, -1,-.72f);
            b.Hull(deck, 0, .706f, .246f, .386f, .149f, .321f, f.Plate, f.Edge, .11f);
            b.Hull(Chamfer, 0, .719f, .184f, .285f, .319f, .463f, f.Plate, f.Edge, .16f);
            b.Hull(Chamfer, 0, .764f, .139f, .159f, .462f, .558f, f.Plate, Steel);
            b.Hull(Chamfer, 0, .764f, .105f, .105f, .557f, .583f, Joint, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .184f, .689f, .006f, .061f, .328f, .431f, f.Stripe);
                b.Box(side * .184f, .775f, .006f, .014f, .328f, .431f, f.Badge);
                b.Box(side * .209f, .557f, .012f, .121f, .32f, .327f, Steel);
            }
        }

        static void GeuCrossingGuardDetails(Design design, Forge b, Finish f)
        {
            // Raked hoists flank the engineer's ramp. The falls run down to the two outer toe pins.
            var enamel = f.Plate.Shade(1.21f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .249f;
                b.Hull(Chamfer, x, -1.277f, .074f, .099f, .185f, .271f, Joint, Steel, .084f);
                b.Shell(x, enamel, f.Edge, .32f, (.264f, -1.27f, .065f, .089f),
                    (.453f, -1.326f, .046f, .063f), (.507f, -1.326f, .046f, .063f));
                b.Shell(x, f.Stripe, f.Stripe, .32f, (.307f, -1.283f, .064f, .086f),
                    (.367f, -1.301f, .058f, .078f));
                b.Shell(x, f.Badge, f.Badge, .32f, (.376f, -1.303f, .057f, .077f),
                    (.392f, -1.308f, .056f, .075f));
                b.Hull(Chamfer, x, -1.326f, .061f, .071f, .496f, .526f, Joint, f.Edge, .1f);
                b.Box(x, -1.326f, .044f, .019f, .525f, .531f, Warning);
                b.Box(x, -1.262f, .038f, .01f, .457f, .497f, Dark);
                b.Box(x, -1.25f, .028f, .004f, .468f, .487f, Lamp);

                Vector3 Axle(float offset) => V(side * offset, .453f, -1.326f);
                b.Roller(design.Profile, Axle(.178f), Axle(.311f), .056f, .059f, Joint, 12, Steel);
                b.Roller(design.Profile, Axle(.31f), Axle(.32f), .046f, .044f, Steel, 12, Warning);
                b.Roller(design.Profile, Axle(.319f), Axle(.328f), .027f, .022f, Dark, 8, Piston);
                b.Roller(design.Profile, Axle(.174f), Axle(.185f), .061f, .061f, f.Edge, 12);
                b.Tube(V(side * .191f, .47f, -1.359f), V(side * .177f, .229f, -1.432f),
                    .005f, .005f, Piston, 6);
                b.Box(side * .175f, -1.43f, .014f, .029f, .198f, .231f, Joint);
                b.Roller(design.Profile, V(side * .155f, .227f, -1.432f), V(side * .196f, .227f, -1.432f),
                    .015f, .015f, Steel, 8, Warning);

                float stay = side * .229f;
                b.Hull(Chamfer, stay, -1.094f, .04f, .066f, .234f, .279f, Joint, enamel);
                b.Tube(V(stay, .271f, -1.084f), V(stay, .379f, -1.203f), .022f, .02f, Steel, 8);
                b.Tube(V(stay, .371f, -1.194f), V(stay, .447f, -1.277f), .012f, .012f, Piston, 8);

                float track = side * .094f;
                b.Box(track, -1.281f, .057f, .132f, .201f, .205f, Dark);
                for (int i = 0; i < 6; i++)
                    b.Box(track, -1.173f - i * .043f, .053f, .009f, .204f, .211f, Steel);
                b.Box(side * .161f, -.879f, .007f, .235f, .176f, .181f, Warning);
                b.Box(side * .16f, -1.134f, .011f, .014f, .201f, .207f, f.Core);
            }
        }

        // Unseen Signal
        static void GeuUnseenSignalDetails(Forge b, Finish f)
        {
            // The two pressure doors meet at the existing amber stripe over the launch socket.
            const float silo = .368f;
            var door = Outline(-1,-1, 1,-1, .88f,.02f, .51f,.75f, 0,1, -.51f,.75f, -.88f,.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                float turn = s > 0 ? 0 : 180;
                b.Hull(door, 0, silo + s * .091f, .143f, .061f, .315f, .335f, Steel, f.Edge, .085f, turn);
                b.Hull(door, 0, silo + s * .087f, .12f, .046f, .332f, .34f, Joint, f.Plate, .08f, turn);
                b.Box(0, silo + s * .064f, .094f, .008f, .339f, .343f, f.Badge);
                b.Tube(V(-.078f, .319f, silo + s * .161f), V(.078f, .319f, silo + s * .161f),
                    .016f, .016f, Joint, 8, Steel);
                for (int end = -1; end <= 1; end += 2)
                    b.Hull(Chamfer, end * .061f, silo + s * .167f, .014f, .035f, .295f, .339f, Steel, Warning);

                float lockX = s * .19f;
                b.Hull(Chamfer, lockX, silo, .026f, .115f, .288f, .324f, Joint, f.Edge);
                b.Box(lockX, silo, .015f, .088f, .323f, .327f, Dark);
                b.Box(lockX, silo, .009f, .04f, .326f, .331f, f.Stripe);
                b.Box(lockX, silo + .066f, .008f, .009f, .326f, .33f, Hot);

                // Long passive arrays in flooded cheek fairings, ending abaft the bow planes.
                float cheek = s * .271f;
                b.Loft(cheek, f.Plate.Shade(.76f), f.Plate.Shade(1.13f), .41f,
                    (-.927f, .034f, .012f, .014f), (-.723f, .093f, .076f, .073f),
                    (-.555f, .137f, .122f, .118f), (.515f, .137f, .122f, .118f),
                    (.655f, .112f, .097f, .086f), (.791f, .064f, .016f, .018f));
                b.Loft(cheek, f.Stripe, f.Stripe, .41f,
                    (.369f, .137f, .126f, .122f), (.472f, .137f, .126f, .122f));
                b.Loft(cheek, f.Badge, f.Badge, .41f,
                    (.328f, .137f, .125f, .121f), (.348f, .137f, .125f, .121f));
                b.Loft(s * .382f, Steel, f.Edge, .32f,
                    (-.548f, .137f, .009f, .031f), (-.495f, .137f, .027f, .071f),
                    (.236f, .137f, .027f, .071f), (.299f, .137f, .009f, .034f));
                for (int i = 0; i < 5; i++)
                    b.Box(s * .405f, -.42f + i * .145f, .009f, .067f, .085f, .189f, Glass);
                float cover = s * .301f;
                b.Hull(Chamfer, cover, -.337f, .057f, .167f, .226f, .264f, Steel, Dark, .085f);
                for (int i = 0; i < 5; i++)
                    b.Box(cover, -.445f + i * .054f, .041f, .013f, .263f, .272f, f.Edge);
                b.Hull(Chamfer, cover, .063f, .053f, .166f, .225f, .265f, Joint, f.Plate);
                b.Box(cover, .052f, .013f, .128f, .264f, .269f, f.Stripe);
                b.Box(cover, .196f, .031f, .008f, .264f, .269f, f.Badge);
            }

            // A low, glazed observation band sits below the rotating periscope.
            b.Shell(0, f.Plate, f.Stripe, .37f, (.27f, -.431f, .096f, .216f),
                (.381f, -.49f, .082f, .18f), (.411f, -.509f, .083f, .168f));
            b.Shell(0, Glass, Glass, .37f, (.41f, -.509f, .08f, .164f), (.443f, -.526f, .078f, .156f));
            b.Shell(0, Joint, f.Edge, .37f, (.441f, -.526f, .084f, .162f),
                (.452f, -.53f, .085f, .16f), (.477f, -.54f, .066f, .138f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .079f, -.571f, .006f, .018f, .403f, .451f, f.Edge);
                b.Box(s * .08f, -.454f, .005f, .026f, .423f, .431f, f.Core);
            }
            b.Post(0, -.599f, .473f, .498f, .027f, Steel);
            b.Hull(Circle8, 0, -.45f, .024f, .02f, .474f, .484f, Joint, f.Plate);
            b.Hull(Chamfer, 0, .033f, .114f, .096f, .294f, .31f, Steel, f.Plate);
            b.Hull(Circle12, 0, .033f, .071f, .057f, .309f, .319f, Joint, f.Edge);
            b.Box(0, .033f, .04f, .009f, .318f, .322f, f.Stripe);
            b.Chevrons(0, .731f, .302f, .075f, f.Badge);
        }

        // Listening Post
        static void GeuListeningPostDetails(Design design, Forge b, Finish f)
        {
            // The recovery frame straddles the stern roller, with twin falls holding the tow guide.
            const float head = -1.176f;
            var enamel = Warning.Shade(1.19f);
            var casing = f.Plate.Shade(1.22f);
            for (int side = -1; side <= 1; side += 2)
            {
                float heel = side * .305f;
                b.Hull(Chamfer, heel, -1.012f, .072f, .069f, .205f, .357f, f.Plate, Steel);
                Vector3 Axle(float x) => V(side * x, .343f, -1.012f);
                b.Roller(design.Profile, Axle(.242f), Axle(.386f), .078f, .078f, Joint, 12, Steel);
                b.Roller(design.Profile, Axle(.385f), Axle(.401f), .06f, .052f, enamel, 12, Dark);
                b.Roller(design.Profile, Axle(.4f), Axle(.412f), .031f, .028f, Steel, 8, f.Edge);

                Vector3 Leg(float t, float across, float fore) =>
                    V(side * (.305f - .151f * t + across * (.054f - .018f * t)),
                        .343f + .359f * t, -1.012f - .164f * t + fore * (.053f - .015f * t));
                b.Quad(Leg(0,-1,1), Leg(0,1,1), Leg(1,1,1), Leg(1,-1,1), casing, Vector3.forward);
                b.Quad(Leg(0,-1,-1), Leg(0,1,-1), Leg(1,1,-1), Leg(1,-1,-1), casing, Vector3.back);
                for (int edge = -1; edge <= 1; edge += 2)
                    b.Quad(Leg(0,edge,-1), Leg(0,edge,1), Leg(1,edge,1), Leg(1,edge,-1),
                        edge > 0 ? f.Edge : Joint, Vector3.right * (side * edge));
                void Band(float low, float high, Alloy paint)
                {
                    b.Quad(Leg(low,-1,1.035f), Leg(low,1,1.035f), Leg(high,1,1.035f), Leg(high,-1,1.035f),
                        paint, Vector3.forward);
                    b.Quad(Leg(low,1.035f,-1), Leg(low,1.035f,1), Leg(high,1.035f,1), Leg(high,1.035f,-1),
                        paint, Vector3.right * side);
                }
                Band(.646f, .824f, f.Stripe);
                Band(.852f, .906f, f.Badge);

                b.Hull(Chamfer, heel, -.632f, .058f, .083f, .156f, .229f, Joint, casing);
                Vector3 anchor = V(heel, .217f, -.628f), rod = Leg(.52f, 0, .87f);
                b.Tube(anchor, Vector3.Lerp(anchor, rod, .59f), .034f, .03f, Steel);
                b.Tube(Vector3.Lerp(anchor, rod, .51f), Vector3.Lerp(anchor, rod, .61f), .034f, .034f, enamel);
                b.Tube(Vector3.Lerp(anchor, rod, .6f), rod, .018f, .018f, Piston);
                b.Roller(design.Profile, Leg(.52f, -.8f, .86f), Leg(.52f, 1.18f, .86f), .041f, .041f, Joint, 10, f.Edge);

                float eye = side * .083f;
                b.Box(eye, head, .018f, .034f, .59f, .691f, Steel);
                b.Tube(V(eye, .601f, head), V(eye, .319f, head), .008f, .008f, Piston, 6);
                b.Box(side * .158f, head + .064f, .036f, .011f, .692f, .733f, Joint);
                b.Box(side * .158f, head + .076f, .026f, .006f, .702f, .723f, Lamp);
                b.Post(side * .169f, head, .758f, .786f, .021f, Joint);
                b.Post(side * .169f, head, .784f, .809f, .015f, Hot);
            }
            b.Hull(Chamfer, 0, head, .219f, .061f, .665f, .691f, Joint, Steel, .06f);
            b.Hull(Chamfer, 0, head, .216f, .067f, .684f, .761f, enamel, enamel, .09f);
            b.Hull(Chamfer, 0, head, .094f, .074f, .734f, .788f, Joint, casing);
            b.Box(0, head, .029f, .055f, .786f, .792f, f.Stripe);
            b.Box(0, head + .074f, .041f, .005f, .742f, .757f, f.Core);
            b.Roller(design.Profile, V(-.111f,.608f,head), V(.111f,.608f,head), .031f, .031f, Joint, 10, Steel);
            b.Roller(design.Profile, V(-.062f,.608f,head), V(.062f,.608f,head), .073f, .073f, Steel, 12);
            b.Roller(design.Profile, V(-.129f,.315f,head), V(.129f,.315f,head), .044f, .044f, enamel, 10, Joint);
            for (int coil = -3; coil <= 3; coil++)
            {
                float x = coil * .032f;
                b.Tube(V(x - .014f,.337f,-.423f), V(x + .014f,.337f,-.423f), .113f, .113f, Steel, 12);
            }

            Vector3 Fish(float t) => Vector3.Lerp(V(0,-.062f,-1.645f), V(0,-.092f,-1.957f), t);
            void Collar(float start, float end, Alloy finish)
            {
                b.Tube(Fish(start), Fish(end), .069f - .022f * start, .069f - .022f * end, finish, 12);
            }
            Collar(.04f, .135f, Joint);
            Collar(.161f, .201f, f.Badge);
            Collar(.295f, .54f, Glass);
            Collar(.559f, .597f, f.Badge);
            Collar(.891f, .99f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                var vane = Outline(0,-.23f, side * .94f,-1, side,-.34f, side * .27f,.97f, 0,1);
                b.Hull(vane, 0, -1.886f, .152f, .071f, -.101f, -.073f, Joint, enamel, .06f);
                b.Box(side * .13f, -1.925f, .008f, .013f, -.074f, -.07f, f.Badge, -side * 10);
            }
            b.Shell(0, enamel, f.Edge, .36f, (-.063f,-1.894f,.012f,.055f), (.026f,-1.932f,.009f,.026f));
        }

        // Sounder
        static void GeuSounderDetails(Forge b, Finish f)
        {
            // The picket's curved hydrophone bank rides above the centreline torpedo port.
            var casing = f.Plate.Shade(1.2f);
            var membrane = new Alloy(.105f, .19f, .207f, metal: .12f, roughness: .37f);
            b.Shell(0, Joint, Steel, 1, (.022f, 1.061f, .176f, .19f),
                (.073f, 1.061f, .251f, .25f), (.085f, 1.061f, .257f, .253f));
            b.Shell(0, Dark, Dark, 1, (.084f, 1.061f, .252f, .248f), (.174f, 1.04f, .205f, .2f));
            b.Shell(0, f.Edge, casing, 1, (.173f, 1.04f, .21f, .206f),
                (.184f, 1.04f, .215f, .208f), (.213f, 1.03f, .174f, .17f));

            Vector3 Rim(int index, float lift)
            {
                float angle = index * Mathf.PI / 8;
                return V((.254f - lift * .047f) * Mathf.Sin(angle), .084f + .09f * lift,
                    1.061f - .021f * lift + (.25f - .048f * lift) * Mathf.Cos(angle));
            }
            for (int i = -5; i <= 5; i++)
            {
                b.Tube(Rim(i, 0), Rim(i, 1), .0055f, .0045f, Steel, 6);
                if (i == 5) continue;
                Vector3 Tile(float u, float v) => Vector3.Lerp(Rim(i, v), Rim(i + 1, v), u);
                Vector3 normal = Tile(.5f, .5f) - V(0, 0, 1.05f);
                b.Quad(Tile(.08f, .09f), Tile(.92f, .09f), Tile(.92f, .91f), Tile(.08f, .91f), membrane, normal);
                if (i == 3 || i == -4)
                {
                    Vector3 inset = normal.normalized * .002f;
                    b.Quad(Tile(.24f, .74f) + inset, Tile(.76f, .74f) + inset,
                        Tile(.76f, .85f) + inset, Tile(.24f, .85f) + inset, f.Core, normal);
                }
            }

            b.Hull(Circle12, 0, .995f, .063f, .05f, .211f, .227f, Joint, Steel);
            b.Hull(Circle12, 0, .995f, .052f, .042f, .225f, .234f, Dark, casing);
            b.Box(0, .995f, .029f, .006f, .233f, .24f, Warning);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Lid(float x, float z) => V(side * x, .215f, z);
                b.Quad(Lid(0, 1.085f), Lid(.139f, 1.039f), Lid(.139f, 1.083f), Lid(0, 1.129f), f.Stripe, Vector3.up);
                b.Quad(Lid(0, 1.14f), Lid(.134f, 1.096f), Lid(.134f, 1.108f), Lid(0, 1.152f), f.Badge, Vector3.up);
                b.Box(side * .055f, .995f, .009f, .016f, .215f, .232f, f.Edge);
            }

            // A broad root fairs into flat sides with a fine trailing edge aft.
            var foil = Outline(-.12f,-1, .12f,-1, .78f,-.32f, 1,.08f, 1,.65f,
                .72f,.91f, .32f,1, -.32f,1, -.72f,.91f, -1,.65f, -1,.08f, -.78f,-.32f);
            Vector3 Rib(int i, float y, float width, float aft, float bow)
                => V(foil[i].x * width, y, Mathf.Lerp(aft, bow, .5f + .5f * foil[i].y));
            Vector3 Root(int i) => Rib(i, .174f, .096f, -.81f, -.176f);
            Vector3 Foot(int i) => Rib(i, .215f, .062f, -.733f, -.304f);
            Vector3 Rail(int i) => Rib(i, .337f, .053f, -.696f, -.342f);
            Vector3 Cap(int i) => Rib(i, .353f, .046f, -.686f, -.354f);
            for (int i = 0; i < foil.Length; i++)
            {
                int j = (i + 1) % foil.Length;
                var normal = Rail(i) + Rail(j) - 2 * V(0, .337f, -.52f);
                b.Quad(Root(i), Root(j), Foot(j), Foot(i), f.Plate, normal);
                b.Quad(Foot(i), Foot(j), Rail(j), Rail(i), casing, normal);
                b.Quad(Rail(i), Rail(j), Cap(j), Cap(i), f.Edge, normal);
                b.Face(Cap(i), Cap(j), V(0, .353f, -.52f), Joint, Vector3.up);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int slot = 0; slot < 3; slot++)
                    b.Box(side * .055f, -.474f + slot * .026f, .002f, .009f, .304f, .319f, Glass);
                b.Box(side * .06f, -.463f, .002f, .031f, .231f, .246f, f.Stripe);
            }
        }

        // Lockjaw
        static void GeuLockjawDetails(Forge b, Finish f)
        {
            // A swept listening wing spaces the flank receivers clear of both pressure hulls.
            var casing = f.Plate.Shade(1.19f);
            var rubber = new Alloy(.129f, .176f, .18f, metal: .045f, roughness: .52f);
            b.Shell(0, f.Plate, casing, .47f, (.157f, -.373f, .119f, .286f),
                (.243f, -.427f, .103f, .253f), (.325f, -.499f, .081f, .196f));
            b.Shell(0, Glass, Glass, .33f, (.323f, -.499f, .077f, .192f), (.36f, -.514f, .074f, .18f));
            b.Hull(Chamfer, 0, -.514f, .085f, .19f, .357f, .381f, Joint, f.Edge, .12f);
            b.Post(0, -.599f, .379f, .4f, .028f, Steel);
            b.Hull(Circle12, 0, -.419f, .032f, .026f, .38f, .39f, Joint, casing);
            b.Box(0, -.419f, .018f, .004f, .389f, .396f, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .076f, -.546f, .005f, .012f, .319f, .362f, f.Edge);
                b.Box(s * .076f, -.431f, .004f, .037f, .337f, .345f, Lamp);
                var foil = Outline(-s,-.34f, s * .88f,-1, s,-.93f, s,-.24f, s * .64f,.06f, -s,1);
                b.Hull(foil, s * .244f, -.47f, .217f, .23f, .219f, .274f, Joint, casing, .11f);
                b.Shell(s * .263f, Steel, f.Plate, .44f, (.15f, -.426f, .073f, .125f),
                    (.244f, -.487f, .053f, .086f));
                Vector3 Wing(float x, float z) => V(s * x, .275f, z);
                b.Quad(Wing(.093f, -.454f), Wing(.333f, -.569f), Wing(.333f, -.486f),
                    Wing(.093f, -.328f), f.Stripe, Vector3.up);
                b.Quad(Wing(.093f, -.49f), Wing(.333f, -.602f), Wing(.333f, -.582f),
                    Wing(.093f, -.469f), f.Badge, Vector3.up);

                float ear = s * .443f;
                b.Loft(ear, rubber, Steel, .42f,
                    (-.841f, .224f, .033f, .025f), (-.695f, .229f, .104f, .066f),
                    (-.384f, .229f, .104f, .066f), (-.267f, .223f, .071f, .05f),
                    (-.218f, .214f, .031f, .027f));
                b.Box(s * .545f, -.54f, .009f, .155f, .182f, .273f, Steel);
                for (int tile = 0; tile < 4; tile++)
                    b.Box(s * .554f, -.651f + tile * .074f, .005f, .034f, .19f, .265f, Glass);
                b.Hull(Carapace, ear, -.533f, .109f, .277f, .265f, .321f, f.Plate, casing, .103f);
                b.Box(ear, -.463f, .077f, .039f, .32f, .324f, f.Stripe, s * 11);
                b.Box(ear, -.402f, .064f, .009f, .32f, .324f, f.Badge, s * 11);
                b.Hull(Chamfer, ear, -.622f, .06f, .087f, .317f, .33f, Steel, Dark);
                for (int i = -1; i <= 1; i++)
                    b.Box(ear, -.638f + i * .031f, .05f, .008f, .328f, .338f, f.Edge);
                b.Box(ear, -.561f, .024f, .006f, .329f, .334f, f.Core);

                float bow = s * .245f;
                b.Loft(bow, rubber, rubber, .78f, (1.164f, .107f, .106f, .078f),
                    (1.306f, .11f, .134f, .088f), (1.419f, .083f, .11f, .063f),
                    (1.49f, .056f, .053f, .03f));
                b.Loft(bow, f.Plate, casing, .56f, (.952f, .094f, .076f, .041f),
                    (1.116f, .11f, .133f, .088f), (1.267f, .11f, .14f, .094f));
                b.Loft(bow, f.Stripe, f.Stripe, .56f, (1.129f, .11f, .137f, .092f),
                    (1.208f, .11f, .141f, .095f));
                b.Loft(bow, f.Badge, f.Badge, .56f, (1.223f, .11f, .142f, .096f),
                    (1.244f, .11f, .143f, .097f));
            }
        }
    }
}
