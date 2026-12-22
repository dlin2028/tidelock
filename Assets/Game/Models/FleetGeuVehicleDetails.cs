using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuClearspanBody(Design design, Spec d, GroundFrame frame, Finish f)
        {
            var b = design.Hull;
            GeuAxles(design, f, .502f, .222f, -.764f, -.194f, .68f);
            GeuFoldedDeck(b, f, 0, .163f, .338f, .473f, .409f, -frame.Length, frame.Length,
                .371f, -1.017f, .922f);
            GeuMount(design, d, f, 0, V(0, .473f, -.412f), .374f, .674f, rise: .154f);

            // Rake the windscreen back into the line of the hood, below the gun sweep.
            b.Shell(0, f.Plate, f.Plate, .31f, (.353f, .622f, .398f, .444f),
                (.465f, .609f, .369f, .384f), (.548f, .532f, .318f, .247f));
            b.Shell(0, Glass, Glass, .36f, (.547f, .532f, .313f, .244f),
                (.64f, .482f, .279f, .175f));
            b.Shell(0, f.Plate, f.Edge, .37f, (.637f, .482f, .29f, .187f),
                (.665f, .477f, .27f, .172f), (.683f, .461f, .221f, .128f));
            b.Tube(V(0, .54f, .785f), V(0, .648f, .649f), .012f, .01f, f.Plate, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .306f, .54f, .675f), V(s * .271f, .646f, .582f), .017f, .013f, f.Plate, 6);
                b.Loft(s * .451f, Joint, f.Plate, .43f,
                    (-1.039f, .388f, .09f, .032f), (-.862f, .484f, .142f, .038f),
                    (-.118f, .484f, .142f, .038f), (.083f, .406f, .101f, .038f));
                b.Loft(s * .45f, Joint, f.Plate, .44f,
                    (.346f, .419f, .106f, .045f), (.588f, .483f, .141f, .049f),
                    (.735f, .483f, .141f, .049f), (.984f, .396f, .094f, .05f));
                b.Shell(s * .438f, Joint, f.Plate, .4f, (.197f, .233f, .072f, .152f),
                    (.341f, .233f, .119f, .208f), (.487f, .233f, .087f, .181f));
                b.Box(s * .448f, -.659f, .096f, .026f, .519f, .526f, f.Stripe);
            }
        }

        static void GeuClearspanDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.114f, .468f, .093f, .077f, .671f, .694f, Steel, f.Plate);
            b.Box(-.114f, .523f, .039f, .013f, .69f, .707f, Joint);
            b.Box(-.114f, .536f, .031f, .004f, .695f, .704f, Glass);
            b.Hull(Chamfer, 0, 1.036f, .343f, .056f, .249f, .318f, Steel, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .448f;
                b.Panel(x, .232f, .063f, .119f, .49f, f);
                b.Tube(V(x, .395f, .971f), V(x, .395f, 1.004f), .039f, .035f, Joint, 10, Lamp);
                b.Tube(V(x, .39f, -1.026f), V(x, .39f, -1.049f), .027f, .024f, Joint, 8, Hot);
                b.Tube(V(s * .545f, .334f, .09f), V(s * .583f, .231f, .09f), .012f, .012f, Steel, 6);
                b.Tube(V(s * .545f, .334f, .37f), V(s * .583f, .231f, .37f), .012f, .012f, Steel, 6);
                b.Box(s * .583f, .23f, .032f, .15f, .215f, .234f, Steel);
            }
        }

        private void GeuAirgapBody(Design design, Spec d, GroundFrame frame, Finish f)
        {
            var b = design.Hull;
            GeuAxles(design, f, .479f, .246f, .718f);
            GeuBogies(design, f, .524f, .65f, -.427f);
            b.Loft(0, Joint, f.Plate, .31f,
                (-frame.Length, .349f, .307f, .092f), (-.94f, .348f, .448f, .183f),
                (.036f, .348f, .442f, .183f), (.419f, .349f, .392f, .164f),
                (.923f, .348f, .389f, .161f), (frame.Length, .372f, .298f, .077f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .504f;
                b.Loft(x, f.Plate.Shade(.82f), f.Plate, .42f,
                    (-1.076f, .381f, .118f, .032f), (-.853f, .423f, .174f, .094f),
                    (-.131f, .423f, .174f, .094f), (.193f, .386f, .11f, .052f));
                b.Box(x, -.715f, .104f, .027f, .507f, .519f, f.Stripe);
                b.Tube(V(x, .249f, .177f), V(x, .249f, .502f), .018f, .018f, Steel, 6);
            }

            // Raked windscreen and shallow roof leave the launcher clear in traverse.
            b.Shell(0, f.Plate, f.Plate, .32f, (.442f, .589f, .39f, .448f), (.602f, .545f, .337f, .327f));
            b.Shell(0, Glass, Glass, .29f, (.599f, .545f, .331f, .321f), (.717f, .5f, .296f, .235f));
            b.Shell(0, f.Plate.Shade(.82f), f.Plate, .29f,
                (.713f, .5f, .317f, .254f), (.752f, .485f, .283f, .229f));
            b.Tube(V(0, .596f, .869f), V(0, .718f, .737f), .013f, .011f, f.Plate, 6);
            GeuMount(design, d, f, 0, V(0, .531f, -.412f), .447f, .95f, rise: .154f);
        }

        static void GeuAirgapDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .271f, .596f, .86f), V(side * .245f, .718f, .731f),
                    .019f, .015f, f.Plate, 6);
                b.Box(side * .214f, 1.148f, .051f, .013f, .346f, .411f, Dark);
                b.Box(side * .214f, 1.162f, .033f, .005f, .371f, .395f, Lamp);
                for (int i = 0; i < 6; i++)
                    b.Box(side * .504f, -.239f - i * .056f, .079f, .016f, .508f, .52f, Joint);
            }
            b.Box(0, 1.15f, .128f, .012f, .317f, .423f, Dark);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.163f, .126f, .006f, .363f + i * .031f, .373f + i * .031f, Steel);
            b.Hull(Circle12, -.107f, .468f, .123f, .106f, .749f, .773f, Joint, f.Plate);
            b.Loft(.148f, Joint, f.Plate, .47f, (.374f, .759f, .041f, .011f),
                (.463f, .777f, .072f, .037f), (.536f, .777f, .062f, .036f));
            b.Tube(V(.148f, .779f, .534f), V(.148f, .788f, .566f), .031f, .025f, Joint, 10, Glass);
        }

        private void GeuSkyblockBody(Design design, Spec d, GroundFrame frame, Finish f)
        {
            var b = design.Hull;
            const float deck = .456f;
            GeuAxles(design, f, .543f, .174f, -.91f, -.532f, -.15f, .395f, .82f);
            b.Loft(0, Joint, f.Plate, .31f,
                (-frame.Length, .313f, .347f, .084f), (-1.074f, .301f, .444f, .155f),
                (.139f, .301f, .434f, .155f), (.424f, .309f, .457f, .164f),
                (.908f, .315f, .452f, .158f), (1.119f, .337f, .412f, .103f),
                (frame.Length, .331f, .351f, .048f));
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * .511f;
                b.Loft(rail, Joint, f.Plate, .37f,
                    (-1.143f, .384f, .065f, .029f), (-1.012f, .419f, .119f, .033f),
                    (-.107f, .419f, .124f, .033f), (.048f, .389f, .078f, .026f));
                b.Loft(rail, f.Plate.Shade(.78f), f.Plate, .38f,
                    (.228f, .378f, .076f, .027f), (.389f, .427f, .127f, .047f),
                    (.811f, .427f, .127f, .047f), (1.015f, .39f, .103f, .051f),
                    (1.109f, .342f, .052f, .031f));
                b.Box(rail, .455f, .086f, .016f, .469f, .477f, f.Stripe);
            }

            // Offset the cab to clear the forward gun's turntable.
            const float cab = -.216f;
            b.Shell(cab, f.Plate.Shade(.85f), f.Plate, .34f,
                (.413f, .731f, .229f, .384f), (.522f, .747f, .211f, .323f),
                (.564f, .729f, .197f, .283f));
            b.Shell(cab, Glass, Glass, .35f, (.561f, .729f, .186f, .274f), (.647f, .684f, .16f, .219f));
            b.Shell(cab, f.Plate, f.Plate, .36f, (.641f, .686f, .176f, .238f), (.673f, .666f, .149f, .197f));
            b.Shell(.259f, f.Plate, Steel, .49f, (.426f, .73f, .209f, .344f),
                (.512f, .749f, .194f, .27f), (.582f, .766f, .155f, .176f));
            GeuMount(design, d, f, 0, V(0, deck, -.412f), .55f, .95f, rise: .154f);
            GeuMount(design, d, f, 1, V(.259f, deck, .766f), .21f, .521f, rise: .379f);

            const float mast = -1.106f;
            b.Tube(V(0, .394f, mast), V(0, .541f, mast), .128f, .071f, f.Plate, 10);
            b.Post(0, mast, .537f, .626f, .047f, Steel);
            var scanner = new Forge();
            scanner.Shell(0, Joint, f.Plate, .38f, (-.066f, 0, .256f, .034f),
                (-.022f, 0, .305f, .055f), (.068f, 0, .282f, .034f), (.091f, 0, .242f, .023f));
            for (int side = -1; side <= 1; side += 2)
            {
                float foot = side * .057f, lip = side * .037f;
                scanner.Quad(V(-.254f, -.022f, foot), V(.254f, -.022f, foot),
                    V(.226f, .067f, lip), V(-.226f, .067f, lip), f.Carbon, Vector3.forward * side);
            }
            Articulate(design, scanner, V(0, .672f, mast), Motion.Sweep);
        }

        static void GeuSkyblockDetails(Forge b, Finish f)
        {
            for (int i = -1; i <= 1; i++)
                b.Tube(V(-.216f + i * .151f, .557f, 1.002f), V(-.216f + i * .127f, .65f, .9f),
                    .012f, .01f, f.Plate, 6);
            b.Hull(Circle12, -.216f, .624f, .099f, .093f, .669f, .687f, Joint, f.Plate);
            b.Box(-.216f, .589f, .039f, .01f, .684f, .695f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float lamp = side * .238f;
                b.Box(lamp, 1.222f, .077f, .012f, .314f, .355f, Joint);
                b.Box(lamp, 1.235f, .041f, .004f, .325f, .344f, Lamp);
                b.Box(side * .304f, 1.235f, .009f, .004f, .325f, .344f, Warning);
                b.Box(side * .518f, -.54f, .076f, .217f, .445f, .456f, Dark);
                for (int i = -3; i <= 3; i++)
                    b.Box(side * .518f, -.54f + i * .059f, .071f, .013f, .455f, .465f, f.Plate);

                // Retracted stabilizers fit behind the rear axle and between the two axle groups.
                for (int end = -1; end <= 1; end += 2)
                {
                    float jack = side * .566f, z = end < 0 ? -1.154f : .123f;
                    b.Tube(V(side * .322f, .329f, z), V(jack, .363f, z), .078f, .058f, Joint, 8);
                    b.Hull(Circle8, jack, z, .091f, .072f, .173f, .204f, Joint, Steel);
                    b.Post(jack, z, .201f, .276f, .034f, Piston);
                    b.Tube(V(jack, .261f, z), V(jack, .451f, z), .051f, .062f, f.Plate, 10, Steel);
                    b.Post(jack, z, .266f, .28f, .054f, Warning);
                }
            }
        }

        static void GeuBarrowDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.11f, .449f, .116f, .089f, .672f, .683f, Joint, f.Plate);
            b.Box(-.11f, .376f, .051f, .012f, .679f, .691f, Steel);
            b.Panel(.12f, .449f, .076f, .123f, .678f, f);
            b.Loft(0, Joint, Steel, .42f, (.974f, .24f, .321f, .071f),
                (1.076f, .253f, .348f, .063f), (1.137f, .273f, .243f, .041f));
            b.Tube(V(-.17f, .339f, 1.129f), V(.17f, .339f, 1.129f), .046f, .046f, Steel, 10);
            b.Tube(V(-.17f, .298f, 1.183f), V(.17f, .298f, 1.183f), .014f, .014f, Piston);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .36f, .55f, .412f), V(side * .296f, .641f, .401f), .015f, .013f, f.Plate, 5);
                b.Hull(Chamfer, side * .178f, 1.13f, .024f, .064f, .27f, .387f, Joint, Steel);
                Vector3 lamp = V(side * .466f, .393f, 1.047f);
                b.Tube(lamp - Vector3.forward * .061f, lamp, .046f, .038f, Joint, 8, Steel);
                b.Tube(lamp, lamp + Vector3.forward * .009f, .025f, .024f, Dark, 8, Lamp);

                float x = side * .679f;
                b.Hull(Chamfer, x, -.43f, .112f, .143f, .54f, .561f, Joint, f.Plate);
                b.Box(x, -.318f, .047f, .008f, .56f, .57f, Steel);
                Vector3 brace = V(side * .609f, .453f, -.658f);
                Vector3 pin = V(side * .863f, .228f, -1.051f);
                Vector3 sleeve = Vector3.Lerp(brace, pin, .58f);
                b.Tube(brace, sleeve, .033f, .03f, f.Plate, 8, Joint);
                b.Tube(sleeve, pin, .018f, .018f, Piston, 6);
                b.Tube(pin - Vector3.right * .089f, pin + Vector3.right * .089f, .032f, .032f, Joint, 8, Steel);
            }
        }

        static void GeuRailCartDetails(Forge b, Finish f)
        {
            b.Panel(0, .556f, .243f, .099f, .47f, f);
            b.Hull(Circle12, .106f, .961f, .111f, .099f, .673f, .693f, Joint, f.Plate);
            b.Tube(V(.062f, .693f, .917f), V(.15f, .693f, .917f), .009f, .009f, Steel, 6);
            b.Box(0, 1.526f, .214f, .008f, .312f, .383f, Dark);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.535f, .201f, .006f, .341f + i * .02f, .348f + i * .02f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .477f;
                b.Box(x, .654f, .099f, .026f, .45f, .461f, f.Stripe);
                b.Tube(V(side * .382f, .253f, .889f), V(side * .527f, .225f, .889f),
                    .021f, .016f, Joint, 6);
                b.Box(side * .527f, .889f, .042f, .108f, .216f, .235f, Steel);
                b.Tube(V(side * .36f, .476f, 1.256f), V(side * .452f, .547f, 1.229f),
                    .012f, .009f, Steel, 6);
                b.Box(side * .452f, 1.228f, .031f, .011f, .537f, .603f, Joint);
                b.Box(side * .452f, 1.215f, .023f, .004f, .546f, .594f, Glass);

                Vector3 ram = V(side * .314f, .314f, .426f);
                Vector3 pin = V(side * .221f, .308f, -.029f);
                Vector3 neck = Vector3.Lerp(ram, pin, .56f);
                b.Tube(ram, Vector3.Lerp(ram, pin, .53f), .038f, .036f, Joint);
                b.Tube(Vector3.Lerp(ram, pin, .49f), neck, .04f, .04f, Steel);
                b.Tube(neck, pin, .02f, .02f, Piston);
            }
        }

        static void GeuRivetIDetails(Design design, Forge b, Finish f)
        {
            Vector3 Axle(float x) => V(x, .73f, -.143f);
            b.Roller(design.Profile, Axle(-.214f), Axle(.214f), .125f, .125f, f.Carbon, 16);
            for (int i = -5; i <= 5; i++)
            {
                float x = i * .038f;
                b.Roller(design.Profile, Axle(x - .017f), Axle(x + .017f), .136f, .136f, Joint, 16);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Roller(design.Profile, Axle(side * .211f), Axle(side * .234f), .171f, .166f, Steel, 16, f.Plate);
                b.Shell(side * .27f, f.Plate, f.Edge, .45f, (.521f, -.156f, .033f, .159f),
                    (.584f, -.163f, .033f, .133f), (.751f, -.143f, .022f, .039f));
                b.Roller(design.Profile, Axle(side * .23f), Axle(side * .313f), .062f, .052f, Joint, 10, Steel);
                b.Roller(design.Profile, Axle(side * .312f), Axle(side * .325f), .028f, .024f, Steel, 6, f.Edge);

                float guide = side * .138f;
                b.Tube(V(guide, .52f, -.346f), V(guide, .739f, -.408f), .032f, .021f, Steel);
                b.Roller(design.Profile, V(guide, .73f, -.408f), V(side * .16f, .73f, -.408f),
                    .047f, .04f, Warning, 10, Joint);
            }
            b.Roller(design.Profile, V(-.141f, .73f, -.408f), V(.141f, .73f, -.408f), .032f, .032f, Piston, 10);
            b.Tube(V(0, .866f, -.17f), V(0, .771f, -.417f), .012f, .012f, Joint);
            b.Tube(V(0, .771f, -.417f), V(0, .521f, -.474f), .012f, .012f, Joint);
        }

        static void GeuRivetIIDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = .071f + .139f * i;
                    float sweep = Mathf.Max(0, x - .54f) * .35f;
                    Vector3 bolt = V(side * x, .094f, 1.23f + sweep);
                    Vector3 axis = V(x > .54f ? -side * .35f : 0, .96f, 1);
                    b.Tube(bolt - axis * .006f, bolt + axis * .006f, .014f, .012f, Joint, 6);
                }

                // Rolled lip and the flexible corner markers visible from the cab.
                Vector3 bend = V(side * .54f, .522f, 1.155f);
                Vector3 end = V(side * .847f, .522f, 1.262f);
                b.Tube(V(0, .522f, 1.155f), bend, .021f, .021f, f.Plate, 8);
                b.Tube(bend, end, .021f, .021f, f.Plate, 8, Steel);
                b.Post(side * .815f, 1.249f, .509f, .64f, .009f, Joint);
                b.Post(side * .815f, 1.249f, .632f, .682f, .012f, Warning);

                Vector3 hose = V(side * .69f, .621f, .74f);
                b.Tube(V(side * .631f, .528f, .634f), hose, .011f, .011f, Dark, 6);
                b.Tube(hose, V(side * .639f, .5f, .911f), .011f, .011f, Dark, 6);
            }
        }

        static void GeuRivetIIIDetails(Forge b, Finish f)
        {
            const float axle = .984f, tread = axle + .168f;
            b.Tube(V(-.461f, axle, -.515f), V(.461f, axle, -.515f), .021f, .021f, Joint, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                float lane = side * .316f;
                Vector3 Pin(float x) => V(side * x, axle, -.856f);
                b.Tube(Pin(.451f), Pin(.541f), .078f, .078f, Joint, 10, Steel);
                b.Tube(Pin(.684f), Pin(.71f), .045f, .039f, f.Plate, 8, Piston);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float rail = lane + edge * .132f;
                    b.Tube(V(rail, axle, -1.041f), V(lane + edge * .09f, axle + .04f, -1.19f),
                        .014f, .011f, Steel, 6);
                    b.Tube(V(rail, axle, -.515f), V(lane + edge * .09f, axle + .04f, -.38f),
                        .014f, .011f, Steel, 6);
                    b.Box(rail, -.778f, .009f, .261f, tread - .008f, tread + .013f, f.Plate);
                }
                b.Box(lane, -.778f, .12f, .257f, tread - .009f, tread + .002f, Joint);
                for (int i = -3; i <= 3; i++)
                    b.Box(lane, -.778f + i * .073f, .113f, .012f, tread, tread + .012f, Steel);
                b.Box(lane + side * .132f, -.984f, .01f, .031f, tread + .012f, tread + .015f, f.Stripe);
                float jack = side * .832f;
                b.Tube(V(jack, .27f, -1.092f), V(jack, .301f, -1.092f), .073f, .073f, Warning, 10);
                b.Tube(V(jack, .59f, -1.092f), V(jack, .608f, -1.092f), .048f, .037f, Joint, 8, Steel);
                b.Box(side * .614f, -1.156f, .045f, .009f, .39f, .429f, Joint);
                b.Box(side * .614f, -1.166f, .031f, .005f, .399f, .419f, Hot);
            }
        }

        static void GeuLockplateDetails(Forge b, Finish f)
        {
            b.Hull(Chamfer, .182f, -.782f, .18f, .16f, .452f, .481f, Joint, Dark);
            for (int slot = -3; slot <= 3; slot++)
                b.Box(.182f, -.782f + slot * .037f, .146f, .01f, .479f, .493f, Steel);
            b.Shell(-.159f, f.Plate, f.Plate.Shade(1.08f), .56f,
                (.416f, .739f, .164f, .122f), (.495f, .694f, .139f, .091f),
                (.517f, .685f, .114f, .066f));
            for (int pane = -1; pane <= 1; pane++)
                b.Box(-.159f + pane * .062f, .767f, .026f, .015f, .492f, .511f, Glass);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .652f;
                b.Panel(x, -.696f, .105f, .146f, .488f, f);
                b.Box(x, -.493f, .127f, .024f, .469f, .488f, f.Stripe);
                b.Box(x, -.448f, .125f, .006f, .47f, .487f, f.Badge);
                b.Tube(V(x - .09f, .429f, .71f), V(x + .09f, .429f, .71f), .049f, .049f, Joint, 10, Steel);
                for (int lug = -1; lug <= 1; lug += 2)
                    b.Loft(x + lug * .064f, f.Plate, f.Edge, .42f,
                        (.571f, .431f, .02f, .025f), (.699f, .436f, .018f, .053f),
                        (.769f, .424f, .015f, .016f));
                b.Tube(V(.458f * side, .197f, 1.358f), V(.612f * side, .352f, 1.299f),
                    .038f, .031f, Steel, 6);
                b.Tube(V(.398f * side, .181f, 1.377f), V(.518f * side, .181f, 1.347f),
                    .054f, .054f, f.Plate, 8, Joint);
            }
        }

        static void GeuStoneRegimentDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.208f, .648f, .128f, .096f, .496f, .549f, Joint, f.Plate);
            for (int i = -1; i <= 1; i++)
            {
                float x = -.208f + i * .057f;
                b.Box(x, .712f, .026f, .022f, .537f, .568f, Joint, i * 13);
                b.Box(x, .733f, .02f, .005f, .55f, .562f, Glass, i * 13);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = .599f * side;
                b.Loft(x, Joint, f.Plate, .42f, (1.026f, .441f, .042f, .017f),
                    (1.145f, .436f, .079f, .051f), (1.196f, .432f, .075f, .047f));
                b.Tube(V(x, .43f, 1.19f), V(x, .43f, 1.201f), .039f, .037f, Steel, 10, Glass);
                b.Tube(V(x, .43f, 1.199f), V(x, .43f, 1.203f), .022f, .022f, Joint, 8, Lamp);
                b.Tube(V(x - side * .082f, .402f, 1.193f), V(x - side * .066f, .493f, 1.193f),
                    .009f, .009f, Steel, 5);
                b.Tube(V(x + side * .082f, .402f, 1.193f), V(x + side * .066f, .493f, 1.193f),
                    .009f, .009f, Steel, 5);
                b.Tube(V(x - .066f, .493f, 1.193f), V(x + .066f, .493f, 1.193f), .009f, .009f, Steel, 5);

                float lug = .297f * side;
                b.Box(lug, 1.303f, .026f, .069f, .287f, .341f, Joint);
                b.Tube(V(lug - .047f, .312f, 1.361f), V(lug + .047f, .312f, 1.361f),
                    .018f, .018f, Steel, 8);
                b.Box(x, .483f, .119f, .021f, .498f, .508f, f.Stripe);
                b.Box(x, .445f, .119f, .006f, .498f, .508f, f.Badge.Shade(.71f));
                for (int i = -1; i <= 1; i++)
                {
                    float z = i * .754f;
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float hinge = z + end * .227f;
                        b.Tube(V(side * .827f, .431f, hinge - .043f), V(side * .827f, .431f, hinge + .043f),
                            .014f, .014f, Joint, 6, Steel);
                    }
                }
            }
        }

        static void GeuCrosswireDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.14f, .839f, .084f, .081f, .637f, .651f, Joint, f.Plate);
            b.Panel(.128f, .829f, .091f, .103f, .648f, f);
            b.Box(0, 1.069f, .207f, .018f, .64f, .645f, f.Stripe);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.457f, .171f, .003f, .367f + .019f * i, .373f + .019f * i, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * CrosswireHeadOffset;
                Vector3 foot = V(side * .362f, .431f, .189f);
                Vector3 lug = V(x, .667f, .334f);
                b.Tube(foot, lug, .013f, .011f, Piston);
                b.Tube(foot, Vector3.Lerp(foot, lug, .59f), .023f, .02f, Joint, 8, Steel);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = .019f + end * .17f;
                    b.Tube(V(side * .337f, .315f, z - .017f), V(side * .337f, .315f, z + .017f),
                        .128f, .128f, Joint, 12);
                }
                b.Tube(V(side * .083f, .525f, 1.334f), V(side * .263f, .532f, 1.321f), .006f, .005f, Dark, 5);
                b.Tube(V(side * .085f, .531f, 1.325f), V(side * .128f, .506f, 1.356f), .006f, .006f, Joint, 5);
            }
        }

        private void GeuFarwatchBody(Design design, GroundFrame frame, Finish f)
        {
            var b = design.Hull;
            GeuBogies(design, f, .553f, .487f, -.52f, .52f);
            b.Loft(0, Joint, f.Plate, .42f, (-frame.Length, .305f, .356f, .087f),
                (-.903f, .322f, .444f, .186f), (-.274f, .334f, .477f, .206f),
                (.545f, .328f, .472f, .201f), (.869f, .32f, .436f, .126f),
                (frame.Length, .339f, .367f, .042f));

            // One offset driver's station leaves room for the power pack on the right.
            const float driver = -.157f;
            b.Shell(driver, f.Plate, f.Plate, .47f, (.42f, .542f, .306f, .404f),
                (.574f, .469f, .273f, .306f), (.625f, .41f, .239f, .233f));
            b.Shell(driver, Glass, Glass, .42f, (.623f, .41f, .231f, .227f),
                (.679f, .388f, .208f, .194f));
            b.Shell(driver, f.Plate, f.Plate, .44f, (.677f, .388f, .22f, .205f),
                (.708f, .378f, .192f, .173f));
            b.Panel(.269f, .357f, .129f, .185f, .54f, f);

            const float mast = -.277f;
            b.Tube(V(0, .491f, mast), V(0, .661f, mast), .311f, .177f, f.Plate, 12, Joint);
            b.Tube(V(0, .645f, mast), V(0, 1.014f, mast), .12f, .109f, Steel, 10);
            b.Tube(V(0, .99f, mast), V(0, 1.147f, mast), .099f, .071f, Piston, 10);
            b.Tube(V(0, 1.104f, mast), V(0, 1.162f, mast), .084f, .135f, Joint, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .531f;
                b.Loft(x, f.Plate.Shade(.81f), f.Plate, .44f,
                    (-1.007f, .368f, .137f, .036f), (-.821f, .447f, .183f, .098f),
                    (-.503f, .45f, .186f, .095f), (.34f, .436f, .184f, .071f),
                    (.746f, .42f, .176f, .058f), (1.014f, .369f, .119f, .025f));
                b.Tube(V(s * .379f, .474f, -.56f), V(s * .065f, .974f, mast),
                    .04f, .024f, f.Plate, 8);
                b.Tube(V(s * .363f, .478f, .05f), V(s * .062f, .968f, mast),
                    .036f, .023f, Joint, 8);
                b.Box(x, .351f, .104f, .024f, .501f, .512f, f.Stripe);
            }

            // The antenna face leans back on its rotating yoke.
            var head = new Forge();
            head.Tube(V(0, -.012f, 0), V(0, .065f, 0), .123f, .112f, f.Plate, 12);
            head.Shell(0, f.Plate, f.Plate, .23f, (.108f, .118f, .647f, .042f),
                (.176f, .084f, .759f, .055f), (.458f, -.057f, .759f, .055f),
                (.526f, -.091f, .647f, .042f));
            Vector3 Face(float x, float y) => V(x, y, .231f - .5f * y);
            for (int i = -3; i < 3; i++)
            {
                float x = (i + .5f) * .213f;
                head.Quad(Face(x - .102f, .171f), Face(x + .102f, .171f),
                    Face(x + .102f, .463f), Face(x - .102f, .463f), f.Conduit.Shade(.78f), Vector3.forward);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 bearing = V(.477f * s, .319f, -.042f);
                head.Tube(V(s * .077f, .039f, 0), bearing, .036f, .026f, Joint, 8);
                head.Tube(bearing, V(s * .477f, .394f, -.049f), .041f, .035f, f.Plate, 8);
            }
            Articulate(design, head, V(0, 1.16f, mast), Motion.Sweep);
        }

        static void GeuFarwatchDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.157f, .375f, .123f, .096f, .704f, .734f, Joint, f.Plate);
            b.Tube(V(-.157f, .619f, .64f), V(-.157f, .687f, .578f), .009f, .009f, f.Plate, 6);
            RadioWhip(b, V(.334f, .504f, -.74f), .637f);
            b.Panel(0, -.789f, .206f, .122f, .527f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .531f * s;
                b.Tube(V(x, .391f, .904f), V(x, .398f, .971f), .035f, .029f, Joint, 8);
                b.Tube(V(x, .399f, .97f), V(x, .4f, .981f), .022f, .02f, Steel, 8, Lamp);
                b.Tube(V(x, .501f, -.609f), V(s * .132f, .594f, -.362f), .016f, .012f, Dark, 6);
                b.Box(x, .299f, .063f, .007f, .503f, .514f, f.Badge);
            }
        }

        static void GeuQuartermasterDetails(Forge b, Finish f)
        {
            b.Hull(Circle12, -.221f, .418f, .115f, .09f, .76f, .784f, Joint, f.Plate);
            b.Box(-.221f, .39f, .045f, .007f, .783f, .795f, Steel);
            b.Post(.034f, .305f, .757f, .79f, .031f, Joint);
            b.Post(.034f, .305f, .788f, .823f, .023f, Warning);
            b.Box(.322f, .377f, .091f, .167f, .653f, .666f, Dark);
            for (int i = -3; i <= 3; i++)
                b.Box(.322f, .377f + i * .045f, .092f, .012f, .665f, .674f, f.Plate);
            b.Box(0, 1.116f, .239f, .01f, .334f, .416f, Dark);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.127f, .226f, .005f, .369f + i * .023f, .378f + i * .023f, Steel);

            for (int side = -1; side <= 1; side += 2)
            {
                float lamp = side * .421f;
                b.Box(lamp, 1.109f, .089f, .016f, .345f, .405f, Joint);
                b.Box(lamp, 1.126f, .054f, .004f, .361f, .39f, Lamp);
                b.Box(side * .506f, -.555f, .093f, .297f, .563f, .578f, f.Plate);
                b.Box(side * .506f, -.701f, .088f, .029f, .578f, .58f, f.Stripe);
                b.Box(side * .588f, -.486f, .012f, .048f, .577f, .589f, Joint);
                b.Tube(V(side * .398f, .693f, -.195f), V(side * .449f, .693f, -.195f),
                    .059f, .046f, Joint, 10, Piston);
                for (int flange = -1; flange <= 1; flange += 2)
                {
                    float inner = side * (.17f + flange * .106f);
                    b.Tube(V(inner, .626f, -.184f), V(inner + side * .017f, .626f, -.184f),
                        .15f, .15f, Joint, 12, Steel);
                    float rim = side * (.221f + flange * .048f);
                    b.Tube(V(rim, 1.153f, -1.17f), V(rim + side * .014f, 1.153f, -1.17f),
                        .098f, .098f, f.Plate, 12, f.Edge);
                }
            }
        }

        static void GeuWaymarkDetails(Forge b, Finish f)
        {
            b.Tube(V(-.294f, .279f, .945f), V(.294f, .279f, .945f), .023f, .023f, Joint, 8);
            b.Box(0, .989f, .131f, .004f, .323f, .366f, Dark);
            for (int i = -3; i <= 3; ++i)
                b.Box(i * .035f, .994f, .004f, .004f, .323f, .366f, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * .487f;
                b.Tube(V(rail, .215f, -.299f), V(rail, .215f, .297f), .018f, .018f, Steel, 6);
                for (int end = -1; end <= 1; end += 2)
                    b.Tube(V(side * .342f, .247f, end * .315f), V(rail, .215f, end * .285f),
                        .022f, .016f, Joint, 6);
                b.Tube(V(side * .204f, .272f, .872f), V(side * .204f, .279f, .945f), .027f, .019f, Steel, 8);
                b.Tube(V(side * .196f, .372f, -.961f), V(side * .196f, .372f, -.98f), .023f, .02f, Joint, 8, Hot);
                b.Box(side * .149f, .177f, .035f, .006f, .76f, .764f, f.Badge);
            }
        }

        static void GeuHearthDetails(Forge b, Finish f)
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = -.191f + i * .081f, z = .487f - Mathf.Abs(i) * .019f;
                b.Hull(Chamfer, x, z, .041f, .027f, .604f, .651f, f.Plate, f.Plate, .12f, i * 26);
                b.Box(x + i * .011f, z + .024f, .028f, .005f, .622f, .641f, Glass, i * 26);
            }
            b.Tube(V(-.258f, .626f, .27f), V(-.124f, .626f, .27f), .012f, .012f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .49f;
                b.Quad(V(side * .403f, .585f, .497f), V(side * .615f, .58f, .56f),
                    V(side * .615f, .576f, .612f), V(side * .403f, .581f, .549f), f.Stripe, Vector3.up);
                b.Tube(V(x, .441f, .948f), V(x, .441f, 1.069f), .053f, .046f, Joint, 10, Dark);
                b.Tube(V(x, .441f, 1.067f), V(x, .441f, 1.079f), .034f, .029f, Steel, 10, Lamp);
                b.Tube(V(x, .489f, .96f), V(x, .484f, 1.082f), .012f, .009f, f.Plate, 6);
                b.Tube(V(x, .458f, -1.055f), V(x, .458f, -1.092f), .046f, .042f, Steel, 10, Dark);
                b.Tube(V(x, .458f, -1.09f), V(x, .458f, -1.097f), .031f, .03f, Joint, 10, Dark);

                Vector3 step = V(side * .64f, .179f, -.036f);
                Vector3 end = Vector3.forward * .087f;
                b.Tube(step - end, step + end, .014f, .014f, Steel, 6);
                for (int i = -1; i <= 1; i += 2)
                    b.Tube(step + end * i, V(side * .541f, .246f, -.036f + i * .064f), .012f, .013f, Steel, 6);
            }
        }

        static void GeuMarshlineDetails(Forge b, Finish f)
        {
            b.Loft(-.29f, Joint, f.Plate, .35f, (.51f, .63f, .096f, .048f),
                (.624f, .632f, .111f, .046f), (.744f, .596f, .101f, .018f));
            for (int i = -1; i <= 1; i++)
                b.Box(-.29f + i * .063f, .652f, .026f, .016f, .646f, .673f, Glass);

            for (int side = -1; side <= 1; side += 2)
            {
                // Low saddles align the reservoirs with the stern plumbing.
                float x = side * .643f;
                const float axis = .638f;
                b.Loft(x, f.Plate.Shade(.8f), f.Plate, 1f, (-1.04f, axis, .054f, .054f),
                    (-1.009f, axis, .094f, .094f), (-.951f, axis, .108f, .108f),
                    (-.405f, axis, .108f, .108f), (-.354f, axis, .095f, .095f),
                    (-.314f, axis, .051f, .051f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = -.678f + end * .202f;
                    b.Hull(Chamfer, x, z, .122f, .039f, .506f, .59f, Joint, Steel);
                    b.Tube(V(x, axis, z - .012f), V(x, axis, z + .012f), .114f, .114f, Steel, 16, Joint);
                    float hinge = side * .323f;
                    b.Tube(V(hinge, .655f, z), V(hinge, .655f, z + .117f), .017f, .017f, Steel);
                }
                b.Hull(Circle12, x, -.606f, .047f, .034f, .731f, .757f, Joint, Steel);
                b.Panel(side * .622f, .083f, .101f, .228f, .549f, f);
                b.Tube(V(x, .439f, 1.083f), V(x, .439f, 1.159f), .045f, .036f, Joint, 10, Steel);
                b.Tube(V(x, .439f, 1.157f), V(x, .439f, 1.164f), .022f, .022f, Glass, 10, Lamp);
                b.Tube(V(side * .21f, .516f, -1.2f), V(side * .21f, .516f, -1.219f),
                    .023f, .021f, Joint, 8, Steel);
            }
        }
    }
}
