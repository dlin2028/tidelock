using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Channel Eye
        static void GeuChannelEyeDetails(Forge b, Finish f)
        {
            // The indexed lower fairing stays fixed while the antenna turns above it.
            const float hub = -.168f;
            b.Shell(0, Joint, Steel, .7f, (.104f, -.113f, .088f, .153f),
                (.201f, -.146f, .061f, .093f), (.263f, hub, .105f, .112f));
            b.Shell(0, f.Edge, f.Carbon, 1, (.249f, hub, .171f, .171f),
                (.267f, hub, .339f, .339f), (.284f, hub, .443f, .443f),
                (.295f, hub, .448f, .448f));
            b.Tube(V(0, .292f, hub), V(0, .302f, hub), .129f, .129f, Steel, 16);
            for (int i = 0; i < 16; i++)
            {
                float angle = (i + .5f) * 22.5f;
                float x = Mathf.Sin(angle * Mathf.Deg2Rad), z = Mathf.Cos(angle * Mathf.Deg2Rad);
                bool index = i % 4 == 0 || i % 4 == 3;
                b.Box(.41f * x, hub + .41f * z, index ? .066f : .014f, .024f,
                    .293f, .3f, index ? f.Stripe : f.Badge, angle);
                if (i == 0 || i == 15)
                    b.Box(.421f * x, hub + .421f * z, .042f, .007f, .299f, .303f, f.Core, angle);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .834f;
                b.Loft(x, Steel, f.Edge, .66f, (.431f, -.068f, .116f, .095f),
                    (.496f, -.068f, .116f, .091f), (.557f, -.068f, .105f, .077f));
                b.Loft(x, f.Badge, f.Badge, .66f, (.551f, -.068f, .107f, .079f),
                    (.572f, -.068f, .101f, .073f));
                b.Loft(x, f.Carbon, Joint, .66f, (.571f, -.068f, .091f, .063f),
                    (.575f, -.068f, .087f, .059f));
                for (int j = -1; j <= 1; j++)
                    b.Box(x + j * .041f, .576f, .004f, .004f, -.126f, -.01f, Steel);
                b.Tube(V(x, -.068f, .574f), V(x, -.068f, .596f), .025f, .012f, f.Edge, 10, Joint);
            }
        }

        // Kiteglass
        static void GeuKiteglassDetails(Forge b, Finish f)
        {
            // The two boom roots carry matched, downward-canted stereo survey cameras.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .313f;
                b.Loft(x, f.Plate, f.Edge, .56f, (-.128f, .03f, .035f, .041f),
                    (.112f, .022f, .076f, .073f), (.265f, .022f, .076f, .073f),
                    (.348f, .018f, .069f, .067f));
                b.Box(x, .186f, .064f, .041f, .071f, .099f, Joint);
                b.Box(x, .194f, .063f, .03f, .098f, .102f, f.Stripe);
                b.Box(x, .154f, .05f, .006f, .098f, .102f, f.Badge);

                Vector3 Lens(float depth) => V(x, .018f - .16f * depth, .348f + depth);
                b.Tube(Lens(-.016f), Lens(.027f), .066f, .063f, f.Carbon, 12);
                b.Tube(Lens(.026f), Lens(.04f), .064f, .057f, f.Edge, 12, Joint);
                b.Tube(Lens(.039f), Lens(.055f), .05f, .039f, Glass.Shade(1.8f), 12, Glass);
                b.Tube(Lens(.054f), Lens(.058f), .021f, .016f, f.Conduit, 10, f.Core);
            }
        }

        // Glacier
        static void GeuGlacierDetails(Forge b, Finish f)
        {
            // Twin swept pylons carry the broadside search array clear of the spine.
            for (int end = -1; end <= 1; end += 2)
            {
                float z = .068f + end * .276f;
                b.Shell(0, f.Plate, f.Edge, .42f,
                    (.144f, z + .073f, .126f, .158f), (.209f, z + .06f, .095f, .127f),
                    (.276f, z + .026f, .061f, .091f), (.333f, z, .047f, .068f));
                b.Hull(Chamfer, 0, z, .087f, .112f, .299f, .343f, Joint, Steel);
            }
            b.Loft(0, f.Plate, f.Edge, .36f,
                (-.552f, .398f, .029f, .022f), (-.472f, .402f, .094f, .063f),
                (-.359f, .403f, .128f, .078f), (.495f, .403f, .128f, .078f),
                (.613f, .396f, .094f, .061f), (.669f, .387f, .048f, .029f));
            b.Hull(Chamfer, 0, .068f, .096f, .417f, .469f, .488f, Steel, f.Plate, .067f);
            b.Box(0, .169f, .093f, .106f, .484f, .491f, f.Stripe);
            b.Chevrons(0, .217f, .493f, .091f, f.Badge, 1);
            b.Box(0, -.194f, .061f, .094f, .486f, .493f, f.Carbon);
            for (int i = -2; i <= 2; i++)
                b.Box(0, -.194f + i * .034f, .056f, .009f, .492f, .501f, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .126f, .068f, .006f, .41f, .347f, .457f, f.Carbon);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .132f, .068f + i * .158f, .004f, .074f, .356f, .448f, Glass.Shade(1.6f));
                b.Box(s * .13f, .068f, .007f, .402f, .449f, .463f, f.Badge);
                b.Box(s * .137f, .42f, .002f, .031f, .363f, .375f, f.Core);

                float tip = s * 2.014f;
                b.Loft(tip, Joint, f.Edge, .64f,
                    (-.506f, .108f, .018f, .019f), (-.397f, .104f, .048f, .047f),
                    (-.251f, .101f, .048f, .047f), (-.163f, .097f, .027f, .03f));
                b.Box(tip, -.319f, .033f, .041f, .134f, .152f, f.Stripe);
                b.Tube(V(tip, .097f, -.169f), V(tip, .097f, -.144f), .029f, .016f, Steel, 10, Lamp);
                b.Tube(V(tip, .108f, -.501f), V(tip, .108f, -.518f), .02f, .013f, Joint, 8, Hot);
            }
            b.Shell(0, Joint, f.Plate, .61f, (-.17f, 1.246f, .083f, .089f),
                (-.142f, 1.218f, .106f, .144f), (-.078f, 1.19f, .093f, .166f));
            b.Shell(0, f.Edge, Steel, 1, (-.261f, 1.246f, .029f, .029f),
                (-.238f, 1.246f, .065f, .065f), (-.196f, 1.246f, .078f, .078f),
                (-.163f, 1.246f, .07f, .07f));
            Vector3 eye = V(0, -.213f, 1.302f);
            Vector3 look = V(0, -.36f, .933f);
            b.Tube(eye, eye + look * .031f, .057f, .05f, f.Carbon, 12, Steel);
            b.Tube(eye + look * .03f, eye + look * .038f, .042f, .038f, Joint, 12, Glass);
            b.Tube(eye + look * .037f, eye + look * .041f, .018f, .015f, Glass, 10, f.Core);
        }

        // Iron Drizzle
        static void GeuIronDrizzleDetails(Forge b, Finish f)
        {
            // Armored intake collars with mirrored guide vanes.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .794f;
                Vector3 Axis(float z) => V(x, -.09f, z);
                b.Loft(x, f.Plate, f.Plate.Shade(1.19f), 1,
                    (.164f, -.09f, .128f, .114f), (.286f, -.09f, .154f, .141f),
                    (.423f, -.09f, .166f, .166f), (.486f, -.09f, .156f, .156f));
                b.Tube(Axis(.421f), Axis(.504f), .169f, .164f, f.Stripe, 16);
                b.Tube(Axis(.503f), Axis(.581f), .165f, .154f, f.Edge, 16, f.Badge);
                b.Tube(Axis(.579f), Axis(.586f), .134f, .127f, Steel, 16, f.Carbon);
                for (int blade = 0; blade < 4; blade++)
                {
                    Vector3 Vane(float angle, float radius, float z)
                    {
                        float a = (blade * 90 + angle) * Mathf.Deg2Rad;
                        return Axis(z) + V(side * Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
                    }
                    b.Quad(Vane(0, .027f, .596f), Vane(38, .124f, .588f),
                        Vane(62, .124f, .588f), Vane(51, .027f, .596f), Steel, Vector3.forward);
                }
                b.Tube(Axis(.585f), Axis(.645f), .048f, .015f, f.Edge, 10, Lamp);
            }
        }

        // Sky Trestle
        static void GeuSkyTrestleDetails(Forge b, Finish f)
        {
            // The swept stabilizers grow out of the bay shoulders, above the hinged wing edges.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Loft(s * .791f, Joint, f.Plate, .44f,
                    (-.651f, .099f, .043f, .022f), (-.527f, .118f, .123f, .047f),
                    (-.103f, .139f, .145f, .052f), (.217f, .104f, .052f, .032f));
                Vector3 Leading(float t, int face) => V(s * (.738f + .441f * t + face * (.028f - .022f * t)),
                    .103f + .247f * t, .161f - .849f * t);
                Vector3 Trailing(float t, int face) => Leading(t, face) - Vector3.forward * (.723f - .434f * t);
                for (int face = -1; face <= 1; face += 2)
                {
                    void Band(float start, float end, Alloy paint) =>
                        b.Quad(Leading(start, face), Trailing(start, face), Trailing(end, face), Leading(end, face),
                            paint, Vector3.right * (s * face));
                    Band(0, .55f, f.Plate.Shade(1.13f));
                    Band(.55f, .62f, f.Carbon);
                    Band(.62f, .81f, f.Stripe);
                    Band(.81f, .86f, f.Badge);
                    Band(.86f, 1, f.Plate);
                }
                b.Quad(Leading(0, -1), Leading(0, 1), Leading(1, 1), Leading(1, -1), f.Edge, Vector3.forward);
                b.Quad(Trailing(0, -1), Trailing(0, 1), Trailing(1, 1), Trailing(1, -1), Joint, Vector3.back);
                b.Quad(Leading(1, -1), Leading(1, 1), Trailing(1, 1), Trailing(1, -1), Steel, Vector3.up);
                b.Tube(Trailing(.99f, 0) + Vector3.forward * .057f, Trailing(1, 0), .012f, .009f, Dark, 6, f.Core);

                float x = s * .43f;
                b.Loft(x, f.Plate.Shade(.74f), f.Plate, .35f,
                    (-.708f, .137f, .065f, .017f), (-.391f, .158f, .118f, .056f),
                    (-.242f, .161f, .128f, .076f), (.113f, .156f, .13f, .081f), (.24f, .159f, .135f, .078f));
                b.Box(x, .235f, .124f, .012f, .097f, .223f, f.Carbon);
                b.Loft(x, Steel, f.Edge, .31f, (.207f, .222f, .131f, .014f),
                    (.287f, .224f, .139f, .013f), (.349f, .216f, .136f, .006f));
                b.Hull(Chamfer, x, .278f, .134f, .056f, .073f, .112f, Joint, Steel);
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Box(x + side * .124f, .281f, .01f, .047f, .104f, .22f, f.Edge);
                    b.Box(x + side * .041f, .275f, .005f, .033f, .109f, .218f, Steel);
                }
                b.Hull(Chamfer, x, -.064f, .087f, .143f, .218f, .241f, Steel, Joint);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, -.064f + i * .081f, .071f, .023f, .239f, .251f, f.Edge);
                b.Chevrons(x, .169f, .239f, .059f, f.Badge, 1);

                b.Box(x, -.986f, .063f, .005f, .043f, .064f, f.Conduit);
                for (int i = -1; i <= 1; i++)
                    b.Box(x + i * .042f, -.988f, .005f, .009f, .026f, .081f, Joint);
            }
        }

        // Spar
        static void GeuSparDetails(Forge b, Finish f)
        {
            // The raked winglets seat on the fixed strip beyond each aileron.
            for (int side = -1; side <= 1; side += 2)
            {
                b.Loft(side * .916f, Joint, f.Edge, .56f,
                    (-.483f, .056f, .012f, .008f), (-.439f, .056f, .024f, .019f),
                    (-.322f, .056f, .025f, .021f), (-.27f, .056f, .012f, .008f));

                Vector3 upper = V(-side * .76f, .65f, 0);
                Vector3 Point(float span, float chord, int face) =>
                    V(side * (.916f + .137f * span), .056f + .161f * span,
                        -.296f - .238f * span - chord * (.156f - .088f * span))
                    + upper * (face * (.011f - .007f * span));
                for (int face = -1; face <= 1; face += 2)
                {
                    void Band(float a, float c, Alloy color) =>
                        b.Quad(Point(a, 0, face), Point(a, 1, face), Point(c, 1, face), Point(c, 0, face), color, upper * face);
                    Band(0, .51f, f.Plate.Shade(1.16f));
                    Band(.51f, .7f, f.Badge);
                    Band(.7f, 1, f.Carbon);
                }
                b.Quad(Point(0, 0, -1), Point(1, 0, -1), Point(1, 0, 1), Point(0, 0, 1), f.Edge, Vector3.forward);
                b.Quad(Point(0, 1, -1), Point(1, 1, -1), Point(1, 1, 1), Point(0, 1, 1), Steel, Vector3.back);
                b.Quad(Point(1, 0, -1), Point(1, 1, -1), Point(1, 1, 1), Point(1, 0, 1), Joint, Vector3.up);
                b.Tube(Point(1, .82f, 0), Point(1, 0, 0), .005f, .008f, f.Conduit, 6, f.Core);
            }
        }

        // Wingrail
        static void GeuWingrailDetails(Forge b, Finish f)
        {
            // Swept antenna fins carry the decoy transmitters above the wingtip receivers.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Fin(float span, int face, float chord) =>
                    V(side * (1.13f + .118f * span + face * (.024f - .013f * span)),
                        .158f + .151f * span, .009f - .226f * span - chord * (.249f - .091f * span));
                for (int face = -1; face <= 1; face += 2)
                {
                    void Band(float lower, float upper, Alloy paint) =>
                        b.Quad(Fin(lower, face, 0), Fin(lower, face, 1), Fin(upper, face, 1),
                            Fin(upper, face, 0), paint, Vector3.right * (side * face));
                    Band(0, .42f, f.Plate);
                    Band(.42f, .65f, f.Stripe);
                    Band(.65f, .72f, f.Badge);
                    Band(.72f, 1, f.Carbon);
                }
                b.Quad(Fin(0, -1, 0), Fin(0, 1, 0), Fin(1, 1, 0), Fin(1, -1, 0), f.Edge, Vector3.forward);
                b.Quad(Fin(0, -1, 1), Fin(0, 1, 1), Fin(1, 1, 1), Fin(1, -1, 1), Joint, Vector3.back);

                float rail = side * 1.248f;
                b.Loft(rail, Joint, f.Edge, .49f, (-.448f, .309f, .011f, .012f),
                    (-.376f, .309f, .033f, .026f), (-.213f, .309f, .033f, .026f),
                    (-.177f, .309f, .023f, .019f));
                b.Box(rail, -.296f, .022f, .067f, .331f, .337f, Glass);
                b.Box(rail, -.259f, .013f, .018f, .336f, .339f, f.Core);
                Vector3 Lens(float z) => V(side * 1.13f, .123f, z);
                b.Tube(Lens(.194f), Lens(.231f), .054f, .043f, f.Edge, 12, f.Carbon);
                b.Tube(Lens(.229f), Lens(.248f), .034f, .024f, Glass, 12, f.Conduit);
            }
        }

        // Vigil Lance
        static void GeuVigilLanceDetails(Forge b, Finish f)
        {
            // The foreplane pivots sit in the two shoulder fairings ahead of the split intakes.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .25f;
                b.Loft(x, Joint, f.Edge, .48f, (.337f, .074f, .099f, .062f),
                    (.591f, .072f, .081f, .053f), (.829f, .063f, .054f, .046f),
                    (.934f, .046f, .023f, .017f));
                b.Tube(V(x, .078f, .723f), V(side * .335f, .078f, .723f), .045f, .034f, Joint, 10, Steel);
                b.Tube(V(side * .33f, .078f, .723f), V(side * .347f, .078f, .723f), .031f, .028f, f.Badge, 10, Joint);

                Vector3 Foil(float span, float chord, float camber) =>
                    V(side * (.238f + .38f * span), .069f + .057f * span + (.027f - .017f * span) * camber,
                        .901f - .313f * span - (.304f - .196f * span) * chord);
                void Skin(float a, float c, float liftA, float liftC, Alloy paint, Vector3 normal) =>
                    b.Quad(Foil(0, a, liftA), Foil(1, a, liftA), Foil(1, c, liftC), Foil(0, c, liftC), paint, normal);
                void Band(float from, float to, Alloy paint) =>
                    b.Quad(Foil(from, .15f, 1), Foil(to, .15f, 1), Foil(to, .7f, .76f), Foil(from, .7f, .76f), paint, Vector3.up);
                Skin(0, .15f, 0, 1, f.Edge, Vector3.up);
                Band(0, .611f, f.Plate);
                Band(.611f, .784f, f.Stripe);
                Band(.784f, .828f, f.Badge);
                Band(.828f, 1, f.Carbon);
                Skin(.7f, .746f, .76f, .68f, f.Carbon, Vector3.up);
                Skin(.746f, 1, .68f, 0, f.Edge, Vector3.up);
                Skin(0, .31f, 0, -.67f, Steel, Vector3.down);
                Skin(.31f, 1, -.67f, 0, Joint, Vector3.down);
                Vector3 tip = Foil(1, .31f, -.67f);
                b.Quad(Foil(1, 0, 0), Foil(1, .15f, 1), Foil(1, .7f, .76f), tip, Steel, Vector3.right * side);
                b.Quad(Foil(1, .7f, .76f), Foil(1, .746f, .68f), Foil(1, 1, 0), tip, Steel, Vector3.right * side);
                b.Tube(Foil(1, .73f, 0), Foil(1, .16f, 0), .008f, .007f, f.Conduit, 6, f.Core);

                b.Loft(x, f.Plate, f.Edge, .32f, (-.369f, .146f, .058f, .019f),
                    (-.053f, .165f, .096f, .061f), (.269f, .168f, .108f, .058f), (.446f, .161f, .098f, .054f));
                b.Box(x, .449f, .088f, .005f, .135f, .206f, f.Carbon);
                b.Loft(x, Steel, f.Edge, .31f, (.426f, .208f, .096f, .008f), (.509f, .207f, .102f, .008f));
                b.Loft(x, Joint, Steel, .31f, (.425f, .127f, .093f, .011f), (.494f, .129f, .098f, .008f));
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    b.Box(x + edge * .094f, .466f, .008f, .032f, .129f, .208f, f.Edge);
                    b.Box(x + edge * .031f, .466f, .004f, .02f, .135f, .202f, Steel);
                    void Flash(float z, float length, Alloy paint) =>
                        b.Quad(V(x, .227f, z), V(x + edge * .077f, .227f, z - .076f),
                            V(x + edge * .077f, .227f, z - .076f - length), V(x, .227f, z - length), paint, Vector3.up);
                    Flash(.258f, .036f, f.Carbon);
                    Flash(.222f, .121f, f.Stripe);
                    Flash(.087f, .021f, f.Badge);
                }

                float jet = side * .245f;
                b.Box(jet, -.985f, .055f, .003f, .026f, .062f, f.Carbon);
                b.Box(jet, -.988f, .051f, .002f, .038f, .05f, f.Conduit);
                for (int i = -1; i <= 1; i++)
                    b.Box(jet + i * .032f, -.989f, .003f, .008f, .022f, .066f, Steel);
            }
        }

        // Crossbrace
        static void GeuCrossbraceDetails(Forge b, Finish f)
        {
            // A fixed radar spindle passes through the two coaxial rotor hubs.
            const float mast = .089f;
            b.Tube(V(0, .434f, mast), V(0, .507f, mast), .035f, .042f, Piston, 10);
            b.Shell(0, Joint, f.Plate, .83f, (.495f, mast, .052f, .052f),
                (.518f, mast, .138f, .112f), (.535f, mast, .169f, .141f));
            b.Hull(Circle12, 0, mast, .172f, .145f, .532f, .562f, f.Carbon, Dark, .04f);
            b.Shell(0, f.Edge, f.Plate.Shade(1.14f), .79f, (.559f, mast, .177f, .149f),
                (.568f, mast, .174f, .146f), (.591f, mast, .134f, .112f), (.597f, mast, .101f, .087f));
            b.Box(0, mast, .037f, .08f, .595f, .599f, f.Stripe);
            b.Box(0, mast + .038f, .029f, .009f, .598f, .601f, f.Badge);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .059f, mast, .006f, .058f, .595f, .599f, f.Badge);
                float x = side * .691f;
                Vector3 Eye(float z) => V(x, -.051f, z);
                b.Tube(Eye(.454f), Eye(.512f), .078f, .072f, Joint, 10, f.Edge);
                b.Tube(Eye(.509f), Eye(.529f), .062f, .059f, Steel, 10, Dark);
                b.Tube(Eye(.528f), Eye(.54f), .048f, .041f, f.Conduit, 12, Glass);
                b.Tube(Eye(.539f), Eye(.544f), .024f, .021f, Glass, 10, f.Conduit);
                b.Tube(Eye(.543f) + V(side * .009f, .006f, 0),
                    Eye(.546f) + V(side * .009f, .006f, 0), .008f, .007f, Glass, 8, f.Core);
                b.Loft(x, f.Plate, f.Plate.Shade(1.13f), .39f, (.318f, .021f, .059f, .012f),
                    (.392f, .025f, .075f, .019f), (.491f, .025f, .075f, .019f),
                    (.546f, .016f, .057f, .008f));
                b.Box(x, .447f, .058f, .028f, .041f, .046f, f.Stripe);
                b.Box(x, .408f, .058f, .005f, .041f, .046f, f.Badge);
                b.Tube(Eye(.483f) + V(side * .066f, 0, 0),
                    Eye(.483f) + V(side * .084f, 0, 0), .028f, .022f, Steel, 8, f.Edge);
            }
        }

        // Harbor Gull
        static void GeuHarborGullDetails(Forge b, Finish f)
        {
            // Stepped floats with raised bows, spray rails and inset landing lights.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.158f;
                b.Loft(x, Joint, f.Plate.Shade(1.14f), .43f,
                    (-.479f, -.212f, .052f, .059f), (-.191f, -.233f, .108f, .082f),
                    (-.166f, -.223f, .135f, .097f), (.204f, -.205f, .149f, .110f),
                    (.744f, -.134f, .037f, .054f));
                for (int rim = -1; rim <= 1; rim += 2)
                {
                    Vector3 chine = V(x + rim * .149f, -.205f, .204f);
                    b.Tube(V(x + rim * .135f, -.223f, -.166f), chine, .012f, .017f, f.Edge, 6);
                    b.Tube(chine, V(x + rim * .037f, -.134f, .744f), .017f, .008f, f.Edge, 6);

                    Vector3 Deck(float t, bool outer)
                    {
                        float offset = outer ? rim * .75f * (.149f - t * .112f) : 0;
                        float drop = outer ? .023f * (.110f - t * .056f) : 0;
                        return V(x + offset, -.0935f + t * .015f - drop, .204f + t * .54f);
                    }
                    b.Quad(Deck(.31f, false), Deck(.19f, true), Deck(.39f, true), Deck(.51f, false), f.Stripe, Vector3.up);
                    b.Quad(Deck(.56f, false), Deck(.44f, true), Deck(.49f, true), Deck(.61f, false), f.Badge, Vector3.up);
                }
                b.Tube(V(x, -.13f, .72f), V(x, -.13f, .755f), .041f, .034f, f.Carbon, 8, Glass);
                b.Tube(V(x, -.13f, .753f), V(x, -.13f, .761f), .022f, .017f, Steel, 8, Lamp);

                b.Loft(x, f.Carbon, f.Edge, .46f,
                    (-.279f, .014f, .019f, .014f), (-.158f, .018f, .059f, .052f),
                    (.015f, .020f, .064f, .055f), (.132f, .007f, .038f, .023f));
                b.Box(x, -.054f, .034f, .042f, .061f, .077f, f.Stripe);
                b.Tube(V(x, -.004f, -.173f), V(x, -.167f, -.255f), .032f, .023f, Steel, 6);
                b.Tube(V(x - .069f, -.156f, -.25f), V(x + .069f, -.156f, -.25f), .032f, .032f, Joint, 8, f.Edge);
            }
        }

        // Depthline
        static void GeuDepthlineDetails(Forge b, Finish f)
        {
            // Each tail boom continues through the wing into a three-cell sonobuoy magazine.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .424f;
                b.Loft(x, Joint, f.Plate.Shade(1.13f), .42f,
                    (-.235f, .07f, .086f, .066f), (-.089f, .061f, .102f, .084f),
                    (.008f, .045f, .102f, .103f), (.417f, .045f, .111f, .103f),
                    (.547f, .033f, .105f, .094f), (.594f, .023f, .095f, .08f));
                b.Hull(Chamfer, x, .204f, .077f, .216f, .13f, .154f, f.Edge, f.Carbon, .06f);
                for (int cell = -1; cell <= 1; cell++)
                {
                    float z = .204f + .139f * cell;
                    b.Tube(V(x, .152f, z), V(x, .164f, z), .062f, .057f, Steel, 12, f.Edge);
                    b.Tube(V(x, .163f, z), V(x, .167f, z), .046f, .044f, Joint, 12, f.Badge);
                    b.Box(x, z, .024f, .007f, .166f, .17f, Joint);
                }
                b.Loft(x, f.Stripe, f.Stripe, .42f, (.426f, .044f, .114f, .105f),
                    (.516f, .036f, .11f, .099f));
                b.Loft(x, f.Badge, f.Badge, .42f, (.517f, .036f, .11f, .099f),
                    (.54f, .034f, .109f, .098f));
                b.Loft(x, Glass, Glass.Shade(1.38f), .75f,
                    (.582f, .024f, .099f, .085f), (.638f, .015f, .094f, .079f),
                    (.679f, .006f, .068f, .055f), (.69f, .004f, .04f, .033f));
                b.Box(x, .689f, .038f, .006f, .007f, .019f, f.Core);
            }
        }

        // Tide Sling
        static void GeuTideSlingDetails(Forge b, Finish f)
        {
            // The two sling drums span the cable pickup points for paired loads.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Hull(Chamfer, side * .406f, end * .167f, .256f, .048f, -.084f, -.022f,
                        Joint, f.Plate.Shade(1.17f), .095f, side * end * 3);
                    b.Tube(V(side * .224f, -.301f, end * .369f), V(side * .434f, -.067f, end * .165f),
                        .014f, .023f, Steel, 6);
                }
                Vector3 Axle(float x) => V(side * x, -.017f, 0);
                b.Tube(Axle(.372f), Axle(.423f), .127f, .139f, Warning, 12, Joint);
                b.Tube(Axle(.421f), Axle(.613f), .098f, .098f, Steel, 12);
                b.Tube(Axle(.498f), Axle(.536f), .103f, .103f, Piston, 12);
                b.Tube(Axle(.611f), Axle(.665f), .139f, .126f, f.Stripe, 12, f.Edge);
                b.Tube(Axle(.664f), Axle(.679f), .081f, .067f, Joint, 10, Dark);
                b.Tube(Axle(.678f), Axle(.685f), .027f, .021f, Steel, 8, Lamp);
            }
        }

        // Gantry
        static void GeuGantryDetails(Forge b, Finish f)
        {
            // The winch beams straddle the engine pods and share a drive between the rotor towers.
            b.Loft(0, Joint, f.Plate, .39f,
                (-.716f, .222f, .077f, .062f), (-.481f, .216f, .135f, .065f),
                (.328f, .216f, .135f, .065f), (.516f, .219f, .086f, .053f));
            b.Hull(Chamfer, 0, -.077f, .089f, .283f, .258f, .294f, f.Carbon, f.Stripe);
            b.Chevrons(0, -.041f, .295f, .079f, f.Badge, 1);
            for (int end = -1; end <= 1; end += 2)
            {
                float z = -.077f + end * .405f;
                b.Hull(Chamfer, 0, z, .233f, .102f, .176f, .272f, Joint, Steel);
                b.Hull(Chamfer, 0, z, .575f, .081f, .246f, .314f, f.Plate, f.Edge, .083f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * .544f;
                    b.Tube(V(side * .267f, -.142f, z), V(x, .131f, z), .033f, .022f, Steel, 6);
                    b.Tube(V(x, .186f, z - .096f), V(x, .186f, z + .096f), .079f, .079f, f.Carbon, 10);
                    for (int rim = -1; rim <= 1; rim += 2)
                        b.Tube(V(x, .186f, z + rim * .089f), V(x, .186f, z + rim * .116f),
                            .089f, .084f, Warning, 10, Joint);
                    b.Tube(V(x, .186f, z + end * .113f), V(x, .186f, z + end * .126f),
                        .033f, .022f, Steel, 8, end > 0 ? Lamp : Hot);
                    b.Box(side * .431f, z, .031f, .077f, .306f, .318f, Warning);
                }
            }
        }
    }
}
