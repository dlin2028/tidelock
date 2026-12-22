using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void FortyFathomsFoundation(Forge b, Finish f, Vector3 root, float rise, float size, bool main)
        {
            float z = root.z, top = root.y + rise;
            float shoulder = top - .32f * size;
            if (main)
            {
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
                Deckhouse(b, f.Plate, Steel, (.682f, z - .121f, .169f, .235f),
                    (shoulder, z - .046f, .119f, .141f));
                b.Hull(Chamfer, 0, z - .046f, .134f, .155f, shoulder - .024f, shoulder, Joint, f.Edge);
            }
            b.Hull(Circle12, 0, z, .79f * size, .79f * size, shoulder, top, Steel, Joint);
        }

        private void FortyFathomsBridge(Design design, Finish f, float rail)
        {
            var b = design.Hull;
            // Carry the tumblehome up to the bridge, leaving a narrow weather deck.
            Deckhouse(b, f.Plate, Steel, (.147f, .033f, .194f, .491f),
                (.385f, .051f, .151f, .402f));
            Deckhouse(b, f.Plate, f.Edge, (.383f, .051f, .151f, .402f),
                (.599f, .109f, .115f, .287f));
            Deckhouse(b, Joint, Steel, (.583f, .134f, .117f, .265f),
                (.604f, .152f, .145f, .259f));
            Deckhouse(b, Glass, Joint, (.604f, .152f, .145f, .259f),
                (.648f, .16f, .155f, .268f));
            Deckhouse(b, f.Edge, f.Plate, (.647f, .163f, .167f, .28f),
                (.663f, .162f, .155f, .267f));
            // Seat the elevated air-defense pedestal directly on the roof.
            Deckhouse(b, f.Plate, Steel, (.648f, .239f, .15f, .196f),
                (.685f, .247f, .135f, .207f));
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .038f, .603f, .411f), V(i * .041f, .649f, .428f), .003f, .003f, f.Edge, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -3; i <= 3; i++)
                    b.Tube(V(side * .145f, .603f, .152f + i * .066f),
                        V(side * .155f, .649f, .16f + i * .069f), .003f, .003f, f.Edge, 4);
                b.Loft(side * .156f, Joint, f.Plate, .39f,
                    (-.318f, .364f, .012f, .012f), (-.192f, .369f, .034f, .025f),
                    (.207f, .369f, .034f, .025f), (.339f, .375f, .009f, .009f));
                GeuCatwalk(b, side * .182f, -.185f, .198f, .394f, rail);
                Vector3 Wall(float y, float z) => V(side * (.155f - (y - .385f) * .167f), y, z);
                b.Quad(Wall(.439f, -.165f), Wall(.439f, .026f), Wall(.538f, .026f),
                    Wall(.538f, -.121f), Joint, side * Vector3.right);
                for (int i = 0; i < 5; i++)
                {
                    float y = .446f + i * .02f;
                    b.Tube(Wall(y, -.161f + .009f * i), Wall(y, .025f), .004f, .004f, Steel, 4);
                }
            }
            Deckhouse(b, f.Plate, Steel, (.326f, -.214f, .117f, .157f),
                (.541f, -.291f, .053f, .065f));
            GeuForemast(design, f, V(0, .541f, -.291f), .158f);

            b.Loft(0, f.Plate.Shade(.84f), f.Plate, .39f,
                (-.921f, .181f, .079f, .037f), (-.757f, .217f, .149f, .094f),
                (-.479f, .248f, .164f, .128f), (-.288f, .246f, .14f, .107f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .068f;
                b.Shell(x, f.Plate, Steel, .53f, (.29f, -.514f, .082f, .145f),
                    (.402f, -.576f, .063f, .089f), (.454f, -.626f, .049f, .071f));
                b.Shell(x, Joint, Dark, .66f, (.451f, -.626f, .05f, .071f),
                    (.472f, -.645f, .045f, .062f));
                for (int i = -1; i <= 1; i++)
                    b.Box(x, -.645f + i * .026f, .035f, .003f, .471f, .476f, Steel);
            }
        }

        static void GeuFortyFathomsDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * .779f;
                    float x = side * (end > 0 ? .42f : .495f);
                    b.Loft(x, Steel, f.Plate, .72f, (z - .195f, .069f, .009f, .012f),
                        (z - .072f, .073f, .041f, .052f), (z + .024f, .077f, .042f, .047f),
                        (z + .081f, .077f, .019f, .024f), (z + .097f, .077f, .006f, .009f));
                    Vector3 pin = V(x, .073f, z - .023f);
                    Vector3 shaft = side * Vector3.right;
                    b.Tube(pin, pin + shaft * .048f, .032f, .028f, Joint, 10, Steel);
                    b.Tube(pin + shaft * .047f, pin + shaft * .053f, .017f, .015f, Steel, 8, Joint);
                    b.Box(x, z - .036f, .012f, .008f, .12f, .128f, end > 0 ? Lamp : Hot);
                    b.Box(x, z - .008f, .021f, .005f, .119f, .125f, f.Stripe);
                }

                float intake = side * .213f;
                b.Loft(intake, f.Plate.Shade(.86f), f.Plate, .44f,
                    (-.761f, .21f, .049f, .031f), (-.56f, .237f, .078f, .081f),
                    (-.413f, .233f, .072f, .091f), (-.364f, .24f, .063f, .074f));
                b.Shell(intake, Joint, Steel, .37f, (.188f, -.365f, .054f, .006f),
                    (.298f, -.365f, .052f, .006f));
                for (int vane = -2; vane <= 2; vane++)
                {
                    float y = .242f + vane * .021f;
                    b.Box(intake, -.358f, .049f, .005f, y, y + .005f, Steel);
                }
                b.Box(intake, -.357f, .003f, .004f, .19f, .295f, f.Edge);
            }
        }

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

        private void HinterlandBridge(Design design, Finish f, float rail)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.178f, -.21f, .355f, .477f),
                (.393f, -.244f, .256f, .377f));
            Deckhouse(b, Joint, f.Edge, (.388f, -.24f, .267f, .387f),
                (.405f, -.235f, .306f, .398f));

            // The bridge windows lean out over the sloped forward bulkhead.
            Deckhouse(b, f.Plate, Steel, (.403f, -.116f, .249f, .246f),
                (.532f, -.149f, .207f, .181f));
            Deckhouse(b, Glass, Joint, (.532f, -.149f, .207f, .181f),
                (.579f, -.138f, .226f, .192f));
            Deckhouse(b, Joint, f.Plate, (.578f, -.138f, .241f, .206f),
                (.594f, -.145f, .221f, .191f));
            for (int i = -4; i <= 4; i++)
                b.Tube(V(i * .042f, .531f, .032f), V(i * .046f, .58f, .054f), .003f, .003f, Steel, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .285f, -.528f, .081f, .405f, rail);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .207f, .531f, -.149f + i * .067f),
                        V(s * .226f, .58f, -.138f + i * .071f), .003f, .003f, Steel, 4);
                for (int i = 0; i < 5; i++)
                    b.Box(s * (.326f - .0092f * i), -.297f, .008f, .106f,
                        .247f + .02f * i, .257f + .02f * i, Joint);

                Vector3 foot = V(s * .177f, .402f, -.398f);
                Vector3 leg = V(s * .043f, .66f, HinterlandMast);
                b.Tube(foot, leg, .023f, .012f, Steel, 6);
                b.Tube(Vector3.Lerp(foot, leg, .46f), V(s * .218f, .849f, HinterlandMast),
                    .009f, .005f, Steel, 6);
            }
            Deckhouse(b, f.Plate, Steel, (.403f, -.431f, .146f, .161f),
                (.673f, HinterlandMast, .057f, .053f));
            GeuForemast(design, f, V(0, .673f, HinterlandMast), .261f);
        }

        const float HinterlandMast = -.232f - .261f * .822f - .041f;

        static void GeuHinterlandDetails(Design design, Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .477f;
                b.Shell(x, Joint, f.Plate, .54f, (.334f, -1.346f, .121f, .209f),
                    (.388f, -1.361f, .119f, .186f), (.496f, -1.426f, .089f, .104f),
                    (.546f, -1.458f, .077f, .071f));
                b.Shell(x, f.Stripe, f.Stripe, .54f, (.478f, -1.415f, .096f, .119f),
                    (.492f, -1.424f, .092f, .109f));
                b.Shell(x, Joint, Dark, .57f, (.543f, -1.456f, .081f, .074f),
                    (.561f, -1.465f, .081f, .074f));
                for (int i = -1; i <= 1; i++)
                    b.Box(x, -1.465f + i * .032f, .072f, .003f, .56f, .567f, Steel);
                for (int i = 0; i < 4; i++)
                    b.Box(x, -1.186f - i * .02f, .079f, .013f, .39f + i * .015f, .397f + i * .015f, Joint);

                // A utility launch hangs outboard from two gooseneck davits.
                float boat = side * .735f;
                b.Loft(boat, Joint, f.Plate, .72f, (-.441f, .162f, .042f, .042f),
                    (-.366f, .156f, .059f, .052f), (-.122f, .161f, .061f, .051f),
                    (-.047f, .182f, .045f, .041f), (.024f, .214f, .006f, .021f));
                b.Loft(boat, Steel, Dark, .43f, (-.416f, .207f, .033f, .006f),
                    (-.324f, .21f, .044f, .009f), (-.132f, .213f, .043f, .008f),
                    (-.057f, .221f, .027f, .005f));
                b.Shell(boat, f.Plate, Glass, .39f, (.212f, -.168f, .032f, .048f),
                    (.235f, -.171f, .029f, .037f), (.255f, -.181f, .026f, .025f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = -.23f + end * .129f;
                    Vector3 foot = V(side * .586f, .149f, z);
                    Vector3 elbow = V(side * .61f, .297f, z);
                    Vector3 hook = V(boat, .324f, z);
                    b.Tube(foot, elbow, .018f, .012f, Steel, 6);
                    b.Tube(elbow, hook, .013f, .008f, f.Plate, 6);
                    b.Roller(design.Profile, hook - Vector3.right * .005f, hook + Vector3.right * .005f,
                        .014f, .014f, Joint, 8, Steel);
                    b.Tube(hook, V(boat, .197f, z), .003f, .003f, Dark, 5);
                }
            }
        }

        private const float TenderGantryZ = -.421f, TenderTrolleyX = .048f;

        static void FleetTenderGantry(Forge b, Finish f)
        {
            // The open span and its lifting tackle are part of the distant silhouette.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .417f;
                float beam = TenderGantryZ + side * .075f;
                ServiceTruss(b, V(-.478f, .816f, beam), V(.478f, .816f, beam), .095f, 10, f);
                b.Box(0, beam, .478f, .017f, .899f, .917f, f.Plate);
                b.Box(x, TenderGantryZ, .066f, .125f, .799f, .833f, Joint);
                for (int end = -1; end <= 1; end += 2)
                {
                    float foot = TenderGantryZ + end * .207f;
                    b.Hull(Chamfer, x, foot, .083f, .069f, .315f, .366f, Joint, Steel);
                    b.Shell(x, f.Plate, f.Edge, .37f, (.361f, foot, .059f, .054f),
                        (.746f, TenderGantryZ + end * .091f, .032f, .032f),
                        (.812f, TenderGantryZ + end * .075f, .051f, .043f));
                    b.Tube(V(x, .484f, foot - end * .036f), V(side * .247f, .816f, TenderGantryZ + end * .075f),
                        .015f, .009f, Steel, 6);
                }
                float line = TenderTrolleyX + side * .084f;
                b.Tube(V(line, .51f, TenderGantryZ), V(line, .922f, TenderGantryZ), .005f, .005f, Dark, 5);
            }
            b.Hull(Chamfer, TenderTrolleyX, TenderGantryZ, .125f, .101f, .912f, .944f, Joint, f.Plate);
            b.Tube(V(TenderTrolleyX - .091f, .955f, TenderGantryZ),
                V(TenderTrolleyX + .091f, .955f, TenderGantryZ), .046f, .046f, Steel, 10, Joint);
            b.Hull(Chamfer, TenderTrolleyX, TenderGantryZ, .122f, .041f, .459f, .518f, Warning, Steel);
        }

        static void GeuFleetTenderDetails(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // The drum feeds a pair of falls through rollers beneath the trolley.
                float x = TenderTrolleyX + s * .084f;
                b.Box(x, TenderGantryZ, .015f, .043f, .886f, .966f, Joint);
                b.Tube(V(x, .954f, TenderGantryZ), V(x + .014f * s, .954f, TenderGantryZ),
                    .052f, .052f, f.Plate, 10, Steel);
                b.Tube(V(x, .516f, TenderGantryZ - .031f), V(x, .516f, TenderGantryZ + .031f),
                    .026f, .026f, Joint, 8, Steel);
                b.Box(x, TenderGantryZ, .013f, .021f, .429f, .46f, Joint);
                b.Box(x, TenderGantryZ, .011f, .017f, .424f, .431f, f.Core);
                b.Panel(.105f * s, -.012f, .058f, .052f, .432f, f);
                b.Box(s * .219f, .72f, .01f, .008f, .647f, .659f, Lamp);
                b.Box(s * .414f, TenderGantryZ, .008f, .104f, .83f, .919f, f.Stripe);
            }

            const float cab = -.417f, z = TenderGantryZ + .158f;
            b.Tube(V(cab, .815f, TenderGantryZ + .079f), V(cab, .747f, z), .03f, .021f, Steel, 6);
            b.Shell(cab, f.Plate, f.Edge, .49f, (.656f, z, .048f, .042f), (.704f, z, .074f, .061f));
            b.Shell(cab, Glass, Joint, .46f, (.702f, z, .074f, .061f), (.748f, z, .079f, .065f));
            b.Hull(Chamfer, cab, z, .083f, .073f, .746f, .76f, f.Plate, f.Edge);
        }

        private void ChannelBastionBridge(Design design, Finish f)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.15f, -.111f, .255f, .559f),
                (.299f, -.13f, .229f, .498f));
            Deckhouse(b, f.Plate, f.Edge, (.298f, -.112f, .219f, .451f),
                (.442f, -.086f, .174f, .362f));
            Deckhouse(b, f.Plate, Joint, (.408f, .067f, .178f, .214f),
                (.449f, .085f, .214f, .191f));
            Deckhouse(b, Glass, Joint, (.449f, .085f, .214f, .191f),
                (.493f, .093f, .23f, .199f));
            Deckhouse(b, f.Edge, f.Plate, (.493f, .093f, .24f, .208f),
                (.509f, .087f, .221f, .195f));

            // Flare the launcher foundations into the ends of the deckhouse.
            Deckhouse(b, f.Plate, Steel, (.151f, .423f, .234f, .265f),
                (.394f, .481f, .204f, .204f));
            Deckhouse(b, f.Plate, Joint, (.394f, .481f, .204f, .204f),
                (.631f, .549f, .158f, .107f));
            Deckhouse(b, f.Plate, Steel, (.151f, -.669f, .231f, .254f),
                (.374f, -.733f, .179f, .181f));
            Deckhouse(b, f.Plate, Joint, (.374f, -.733f, .179f, .181f),
                (.607f, -.813f, .138f, .092f));
            for (int side = -1; side <= 1; side += 2)
            {
                b.Shell(side * .236f, Joint, f.Plate, .46f,
                    (.245f, .16f, .016f, .121f), (.283f, .193f, .102f, .161f),
                    (.299f, .193f, .108f, .157f));
                b.Shell(side * .118f, Joint, f.Plate, .57f,
                    (.297f, -.471f, .084f, .117f), (.458f, -.492f, .067f, .083f),
                    (.554f, -.526f, .052f, .059f));
                b.Shell(side * .118f, Steel, Dark, .66f,
                    (.551f, -.526f, .046f, .054f), (.572f, -.532f, .042f, .049f));
            }

            // Keep the array amidships, clear of both aft gun and interceptor.
            Deckhouse(b, f.Plate, Steel, (.398f, -.222f, .182f, .184f),
                (.558f, -.267f, .165f, .114f));
            Deckhouse(b, f.Plate, Steel, (.558f, -.267f, .165f, .114f),
                (.792f, -.281f, .122f, .085f));
            Deckhouse(b, Steel, f.Edge, (.792f, -.281f, .122f, .085f),
                (.825f, -.285f, .074f, .062f));
            GeuForemast(design, f, V(0, .825f, -.285f), .132f);
        }

        static void GeuChannelBastionDetails(Design design, Forge b, Finish f)
        {
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .057f, .449f, .276f), V(i * .061f, .493f, .292f), .003f, .003f, f.Edge, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -3; i <= 3; i++)
                    b.Tube(V(side * .214f, .449f, .085f + i * .052f),
                        V(side * .23f, .493f, .093f + i * .055f), .003f, .003f, f.Edge, 4);
                b.Box(side * .136f, .082f, .009f, .071f, .508f, .512f, f.Stripe);
                b.Tube(V(side * .128f, .506f, -.037f), V(side * .149f, .603f, -.062f),
                    .006f, .003f, Joint, 6);
                for (int i = 0; i < 5; i++)
                    b.Box(side * .118f, -.563f + i * .016f, .034f, .002f, .571f, .576f, Steel);
            }

            // Each aperture follows the mast rake. Compensate for the long hull profile.
            var tile = new Alloy(.216f, .258f, .271f, metal: .33f, roughness: .61f);
            for (int face = 0; face < 4; face++)
            {
                Vector3 normal = face == 0 ? Vector3.forward : face == 1 ? Vector3.right :
                    face == 2 ? Vector3.back : Vector3.left;
                Vector3 across = Vector3.Cross(Vector3.up, normal);
                Vector3 At(float x, float y, float offset)
                {
                    float t = (y - .558f) / .234f;
                    float w = Mathf.Lerp(.165f, .122f, t), l = Mathf.Lerp(.114f, .085f, t);
                    float z = Mathf.Lerp(-.267f, -.281f, t);
                    return V(normal.x * (w + offset) + across.x * x, y,
                        z + normal.z * (l + offset) + across.z * x * design.Profile.x / design.Profile.z);
                }
                void Panel(float x, float y, float width, float height, float offset, Alloy paint)
                {
                    b.Quad(At(x - width, y - height, offset), At(x + width, y - height, offset),
                        At(x + width, y + height, offset), At(x - width, y + height, offset), paint, normal);
                }
                Panel(0, .673f, .097f, .104f, .001f, Joint);
                for (int row = -2; row <= 2; row++)
                for (int col = -2; col <= 2; col++)
                {
                    if (Mathf.Abs(row) + Mathf.Abs(col) == 4) continue;
                    Panel(col * .036f, .673f + row * .039f, .0174f, .0189f, .002f, tile);
                }
            }
        }

        private void StonewakeBridge(Design design, Finish f)
        {
            var b = design.Hull;
            b.Shell(0, f.Plate.Shade(.83f), f.Plate, .53f,
                (.151f, -.012f, .242f, .486f), (.209f, -.018f, .228f, .455f),
                (.298f, -.059f, .195f, .359f), (.347f, -.09f, .162f, .312f));
            Deckhouse(b, Joint, f.Plate, (.327f, .044f, .189f, .173f),
                (.351f, .048f, .226f, .165f));
            Deckhouse(b, f.Plate, Steel, (.35f, .046f, .171f, .158f),
                (.378f, .042f, .162f, .154f));
            Deckhouse(b, Glass, Joint, (.378f, .042f, .162f, .154f),
                (.418f, .053f, .174f, .165f));
            Deckhouse(b, f.Edge, f.Plate, (.417f, .053f, .186f, .179f),
                (.431f, .048f, .169f, .164f));

            b.Shell(0, f.Plate, Steel, .49f, (.303f, -.209f, .139f, .149f),
                (.402f, -.244f, .097f, .116f), (.53f, -.299f, .052f, .061f));
            GeuForemast(design, f, V(0, .53f, -.299f), .164f);

            // Carry the aft signal platform down to the weather deck between the funnel and turret.
            Deckhouse(b, f.Plate, Steel, (.156f, -.782f, .197f, .147f),
                (.333f, -.823f, .143f, .104f));
        }

        static void GeuStonewakeDetails(Forge b, Finish f)
        {
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .045f, .377f, .196f), V(i * .048f, .419f, .218f),
                    .004f, .003f, f.Edge, 4);

            b.Post(0, .059f, .428f, .462f, .052f, Joint);
            b.Shell(0, f.Plate, f.Edge, .84f, (.456f, .059f, .047f, .052f),
                (.474f, .059f, .064f, .06f), (.508f, .054f, .062f, .057f),
                (.531f, .047f, .043f, .038f), (.539f, .046f, .023f, .021f));
            b.Tube(V(0, .491f, .099f), V(0, .491f, .125f), .028f, .023f, Joint, 12, Glass);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .162f, .377f, .042f + i * .062f),
                        V(s * .174f, .419f, .053f + i * .067f), .004f, .003f, f.Edge, 4);
                GeuCatwalk(b, s * .22f, -.08f, .176f, .35f, .033f);
                b.Tube(V(s * .173f, .284f, .109f), V(s * .219f, .345f, .109f),
                    .013f, .008f, Steel, 6);
                b.Box(s * .21f, .175f, .013f, .008f, .35f, .369f, Joint);
                b.Box(s * .21f, .184f, .009f, .004f, .355f, .365f, Lamp);
                b.Box(s * .134f, .039f, .009f, .063f, .43f, .433f, f.Stripe);

                float stack = s * .086f;
                b.Shell(stack, f.Plate, Joint, .65f, (.456f, -.651f, .074f, .096f),
                    (.498f, -.672f, .066f, .086f), (.535f, -.696f, .056f, .074f));
                b.Shell(stack, Steel, Dark, .7f, (.533f, -.696f, .057f, .075f),
                    (.545f, -.701f, .052f, .068f));
                for (int i = -2; i <= 2; i++)
                    b.Box(stack, -.701f + i * .024f, .047f - .004f * Mathf.Abs(i), .003f, .544f, .55f, Steel);
            }
        }

        private void CrossingGuardBridge(Design design, Finish f)
        {
            var b = design.Hull;
            Deckhouse(b, f.Plate, Steel, (.151f, .047f, .223f, .358f), (.263f, .069f, .18f, .314f));
            Deckhouse(b, f.Plate, Joint, (.261f, .079f, .154f, .239f), (.294f, .068f, .14f, .218f));
            Deckhouse(b, Glass, Joint, (.293f, .068f, .14f, .218f), (.334f, .078f, .152f, .226f));
            b.Shell(0, f.Plate, f.Edge, .31f, (.333f, .078f, .168f, .244f),
                (.343f, .078f, .168f, .244f), (.351f, .078f, .15f, .222f));
            for (int i = -2; i <= 2; i++)
                b.Tube(V(i * .047f, .292f, .286f), V(i * .051f, .336f, .304f), .0036f, .003f, f.Plate, 5);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(side * .14f, .292f, .068f + i * .073f),
                        V(side * .152f, .336f, .078f + i * .076f), .0036f, .003f, f.Plate, 5);
                b.Box(side * .085f, -.191f, .041f, .043f, .259f, .266f, Joint);
                for (int i = 0; i < 4; i++)
                    b.Box(side * .085f, -.221f + i * .02f, .036f, .004f, .265f, .27f, Steel);
            }
            b.Shell(0, f.Plate, Steel, .42f, (.346f, -.087f, .075f, .078f), (.424f, -.108f, .04f, .043f));
            GeuForemast(design, f, V(0, .421f, -.108f), .178f);
            b.Shell(0, f.Plate, Steel, .95f, (.347f, .187f, .109f, .097f), (.392f, .187f, .079f, .076f));
            b.Post(0, .187f, .389f, .403f, .075f, Joint);

            // Flare the gun foundation into the foredeck, leaving the anchor gear exposed.
            b.Loft(0, f.Plate.Shade(.82f), f.Plate, .46f,
                (.306f, .203f, .188f, .053f), (.474f, .229f, .243f, .08f),
                (.708f, .241f, .218f, .097f), (.877f, .223f, .176f, .086f),
                (1.044f, .17f, .094f, .026f));
            b.Shell(0, f.Plate, f.Edge, .69f, (.247f, .685f, .19f, .273f),
                (.402f, .731f, .141f, .197f), (.493f, .756f, .099f, .123f),
                (.549f, .764f, .092f, .099f));
            b.Tube(V(0, .547f, .764f), V(0, .569f, .764f), .103f, .098f, Steel, 12);
            b.Tube(V(0, .567f, .764f), V(0, .583f, .764f), .094f, .094f, Joint, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Loft(side * .104f, Steel, f.Plate, .36f,
                    (.412f, .249f, .021f, .033f), (.608f, .368f, .041f, .064f),
                    (.727f, .385f, .034f, .044f), (.915f, .266f, .014f, .026f));
                b.Tube(V(side * .153f, .363f, .686f), V(side * .147f, .382f, .752f),
                    .007f, .007f, f.Stripe, 6);
            }
        }

        static void GeuCrossingGuardDetails(Design design, Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .249f;
                b.Shell(x, Joint, Steel, .54f, (.219f, -1.22f, .061f, .114f),
                    (.271f, -1.226f, .05f, .072f));
                b.Shell(x, f.Plate, f.Edge, .36f, (.267f, -1.226f, .041f, .066f),
                    (.343f, -1.286f, .03f, .042f), (.42f, -1.362f, .024f, .031f));
                b.Shell(x, f.Stripe, f.Stripe, .36f, (.285f, -1.24f, .04f, .062f),
                    (.298f, -1.25f, .038f, .058f));
                b.Tube(V(x, .383f, -1.326f), V(x, .389f, -1.293f), .017f, .014f, Joint, 8, Lamp);

                Vector3 Axle(float offset) => V(side * offset, .411f, -1.354f);
                b.Roller(design.Profile, Axle(.18f), Axle(.28f), .026f, .026f, Joint, 10, Steel);
                b.Roller(design.Profile, Axle(.279f), Axle(.288f), .016f, .014f, Steel, 8, Piston);
                b.Roller(design.Profile, Axle(.181f), Axle(.214f), .034f, .034f, Dark, 12);
                for (int i = 0; i < 2; i++)
                    b.Roller(design.Profile, Axle(.177f + i * .035f), Axle(.184f + i * .035f),
                        .04f, .04f, f.Plate, 12, Steel);
                b.Tube(V(side * .198f, .417f, -1.372f), V(side * .177f, .229f, -1.432f),
                    .003f, .003f, Steel, 6);
                b.Box(side * .175f, -1.43f, .014f, .029f, .198f, .231f, Joint);
                b.Roller(design.Profile, V(side * .155f, .227f, -1.432f), V(side * .196f, .227f, -1.432f),
                    .015f, .015f, Steel, 8, Warning);

                b.Shell(x, Joint, f.Plate, .45f, (.231f, -1.051f, .032f, .055f), (.269f, -1.059f, .023f, .033f));
                b.Tube(V(x, .262f, -1.059f), V(x, .337f, -1.212f), .016f, .014f, Steel, 8);
                b.Tube(V(x, .332f, -1.202f), V(x, .395f, -1.326f), .009f, .009f, Piston, 8);

                float track = side * .094f;
                b.Box(track, -1.281f, .057f, .132f, .201f, .205f, Dark);
                for (int i = 0; i < 6; i++)
                    b.Box(track, -1.173f - i * .043f, .053f, .009f, .204f, .211f, Steel);
                b.Box(side * .161f, -.879f, .004f, .235f, .176f, .18f, Steel);
                b.Box(side * .16f, -1.134f, .007f, .01f, .201f, .206f, Lamp);
            }
        }

        static void GeuUnseenSignalDetails(Forge b, Finish f)
        {
            b.Shell(0, f.Carbon, Joint, .84f, (.472f, -.537f, .041f, .157f),
                (.477f, -.537f, .035f, .148f));
            b.Tube(V(0, .475f, -.409f), V(0, .48f, -.409f), .018f, .016f, Steel, 10, Joint);

            const float silo = .368f;
            b.Box(0, silo, .003f, .108f, .325f, .327f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float hinge = s * .109f;
                b.Tube(V(hinge, .317f, silo - .047f), V(hinge, .317f, silo + .047f),
                    .008f, .008f, Steel, 8, Joint);
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Box(hinge, silo + end * .036f, .012f, .006f, .312f, .325f, f.Edge);
                    b.Box(s * .052f, silo + end * .066f, .019f, .004f, .325f, .328f, f.Stripe);
                }

                float x = s * .081f;
                for (int i = 0; i < 5; i++)
                {
                    float z = .026f + i * .032f;
                    b.Box(x, z, .022f, .005f, .305f, .312f, Joint, s * 12);
                }
                b.Tube(V(s * .042f, .421f, -.391f), V(s * .05f, .421f, -.391f),
                    .011f, .009f, Steel, 8, Glass);
                b.Box(s * .055f, -.528f, .003f, .043f, .425f, .432f, f.Stripe);
            }
            b.Tube(V(0, .307f, .638f), V(0, .315f, .638f), .054f, .05f, Joint, 12, Steel);
            b.Tube(V(0, .314f, .638f), V(0, .318f, .638f), .044f, .041f, f.Plate, 12);
            b.Box(0, .655f, .018f, .004f, .317f, .32f, Warning);
        }

        static void GeuListeningPostDetails(Design design, Forge b, Finish f)
        {
            const float head = -1.176f;
            var enamel = Warning.Shade(.78f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 heel = V(side * .286f, .343f, -1.012f);
                Vector3 top = V(side * .131f, .685f, head);
                Vector3 knuckle = Vector3.Lerp(heel, top, .55f);
                Vector3 pin = side * Vector3.right;
                b.Shell(heel.x, f.Plate, Steel, .44f, (.202f, heel.z, .071f, .073f),
                    (.337f, heel.z, .048f, .055f));
                b.Roller(design.Profile, heel + pin * .069f, heel + pin * .082f, .033f, .03f, Steel, 10, Joint);
                b.Tube(Vector3.Lerp(heel, top, .82f), Vector3.Lerp(heel, top, .87f), .032f, .031f, f.Stripe, 8);
                Vector3 anchor = V(side * .293f, .211f, -.636f);
                b.Tube(Vector3.Lerp(anchor, knuckle, .58f), Vector3.Lerp(anchor, knuckle, .63f),
                    .028f, .028f, enamel);
                b.Roller(design.Profile, knuckle - pin * .042f, knuckle + pin * .042f, .032f, .032f, Steel, 10, Joint);

                // Paired strops hold the stern fairlead beneath the hoist sheave.
                float eye = side * .065f;
                b.Tube(V(eye, .685f, head), V(eye, .607f, head), .016f, .013f, f.Plate);
                b.Tube(V(eye, .607f, head), V(eye, .383f, head), .006f, .006f, Joint, 6);
                b.Roller(design.Profile, V(eye, .607f, head), V(eye + side * .011f, .607f, head),
                    .047f, .047f, Steel, 12, Joint);
                b.Post(top.x, head, .706f, .736f, .012f, Joint);
                b.Post(top.x, head, .735f, .749f, .008f, Hot);
            }
            b.Roller(design.Profile, V(-.081f, .607f, head), V(.081f, .607f, head), .021f, .021f, Joint, 10, Steel);
            b.Roller(design.Profile, V(-.045f, .607f, head), V(.045f, .607f, head), .048f, .048f, Steel, 12);
            b.Roller(design.Profile, V(-.094f, .383f, head), V(.094f, .383f, head), .031f, .031f, enamel, 10, Joint);

            Vector3 Fish(float t) => Vector3.Lerp(V(0, -.062f, -1.645f), V(0, -.092f, -1.957f), t);
            void Collar(float start, float end, Alloy finish)
            {
                b.Tube(Fish(start), Fish(end), .068f - .022f * start, .068f - .022f * end, finish, 12);
            }
            Collar(.03f, .19f, Joint);
            Collar(.212f, .63f, f.Carbon);
            Collar(.65f, .69f, f.Stripe);
            Collar(.716f, .99f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                var vane = Outline(0, -.23f, side * .94f, -1, side, -.34f, side * .27f, .97f, 0, 1);
                b.Hull(vane, 0, -1.886f, .131f, .071f, -.094f, -.081f, Joint, f.Plate, .06f);
            }
            b.Shell(0, f.Plate, Steel, .53f, (-.063f, -1.894f, .009f, .055f), (.026f, -1.932f, .005f, .023f));
        }

        static void GeuSounderDetails(Forge b, Finish f)
        {
            // The rubber sonar fairing follows the pressure hull up to the torpedo tube.
            var rubber = new Alloy(.097f, .133f, .142f, metal: .04f, roughness: .63f);
            b.Loft(0, rubber, rubber.Shade(1.14f), .95f,
                (1.024f, 0, .188f, .164f), (1.049f, 0, .196f, .171f),
                (1.151f, 0, .188f, .164f), (1.251f, -.002f, .157f, .137f),
                (1.308f, -.006f, .115f, .103f), (1.331f, -.009f, .083f, .074f),
                (1.34f, -.018f, .043f, .042f));
            b.Hull(Circle12, 0, .388f, .054f, .044f, .159f, .184f, Joint, Steel);
            b.Hull(Circle12, 0, .388f, .046f, .037f, .183f, .187f, Joint, f.Plate);
            b.Tube(V(-.025f, .186f, .352f), V(.025f, .186f, .352f), .005f, .005f, Steel);

            b.Post(0, -.599f, .348f, .36f, .025f, Joint);
            b.Post(0, -.507f, .348f, .356f, .019f, Steel);
            b.Post(0, -.437f, .346f, .353f, .012f, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                Airfoil(b, V(side * .041f, .267f, -.422f), V(side * .163f, .27f, -.472f),
                    V(side * .163f, .27f, -.526f), V(side * .041f, .267f, -.544f), .011f, .004f, f, false);
                b.Box(side * .05f, -.495f, .002f, .018f, .307f, .316f, f.Stripe);
                for (int slot = 0; slot < 4; slot++)
                    b.Box(side * .054f, -.583f + slot * .026f, .002f, .008f, .235f, .243f, Joint);
            }
        }

        static void GeuAttackSail(Forge b, Finish f, Alloy casing, float root, float foot, float roof)
        {
            var foil = Outline(-.12f,-1, .12f,-1, .78f,-.32f, 1,.08f, 1,.65f,
                .72f,.91f, .32f,1, -.32f,1, -.72f,.91f, -1,.65f, -1,.08f, -.78f,-.32f);
            Vector3 Rib(int i, float y, float width, float aft, float bow)
                => V(foil[i].x * width, y, Mathf.Lerp(aft, bow, .5f + .5f * foil[i].y));
            Vector3 Root(int i) => Rib(i, root, .096f, -.81f, -.176f);
            Vector3 Foot(int i) => Rib(i, foot, .062f, -.733f, -.304f);
            Vector3 Rail(int i) => Rib(i, roof - .016f, .053f, -.696f, -.342f);
            Vector3 Cap(int i) => Rib(i, roof, .046f, -.686f, -.354f);
            for (int i = 0; i < foil.Length; i++)
            {
                int j = (i + 1) % foil.Length;
                var normal = Rail(i) + Rail(j) - 2 * V(0, roof - .016f, -.52f);
                b.Quad(Root(i), Root(j), Foot(j), Foot(i), f.Plate, normal);
                b.Quad(Foot(i), Foot(j), Rail(j), Rail(i), casing, normal);
                b.Quad(Rail(i), Rail(j), Cap(j), Cap(i), f.Edge, normal);
                b.Face(Cap(i), Cap(j), V(0, roof, -.52f), Joint, Vector3.up);
            }
        }

        static void GeuLockjawDetails(Forge b, Finish f)
        {
            var acoustic = new Alloy(.104f, .143f, .153f, metal: .045f, roughness: .61f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                    b.Box(s * .053f, -.481f + i * .032f, .003f, .011f, .332f, .344f, Glass);
                b.Box(s * .058f, -.478f, .002f, .033f, .261f, .269f, f.Stripe);

                // Flush flank arrays follow the parallel section of each pressure hull.
                float flank = s * .398f;
                b.Loft(flank, Joint, f.Plate, .81f,
                    (-.704f, .013f, .009f, .012f), (-.512f, .016f, .035f, .058f),
                    (.294f, .016f, .035f, .058f), (.51f, .012f, .012f, .018f));
                b.Loft(s * .422f, acoustic, acoustic, .65f,
                    (-.551f, .016f, .009f, .026f), (-.486f, .016f, .015f, .042f),
                    (.269f, .016f, .015f, .042f), (.338f, .016f, .009f, .026f));
                for (int i = 0; i < 5; i++)
                    b.Box(s * .436f, -.41f + i * .15f, .002f, .003f, -.01f, .042f, Joint);

                float x = s * .245f;
                b.Loft(x, acoustic, acoustic, .99f,
                    (1.17f, .039f, .148f, .098f), (1.265f, .033f, .165f, .126f),
                    (1.345f, .031f, .156f, .119f), (1.422f, .026f, .134f, .094f),
                    (1.471f, .023f, .105f, .073f), (1.498f, .019f, .057f, .035f));
                b.Hull(Circle12, x, .203f, .044f, .037f, .144f, .165f, Joint, Steel);
                b.Hull(Circle12, x, .203f, .037f, .031f, .164f, .17f, Joint, f.Plate);
                b.Box(x, .203f, .018f, .003f, .169f, .173f, f.Stripe);
                b.Tube(V(x - .018f, .165f, .171f), V(x + .018f, .165f, .171f), .005f, .005f, Steel, 6);
            }
        }
    }
}
