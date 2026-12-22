using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void GeuChannelEyeDetails(Forge b, Finish f)
        {
            b.Loft(0, f.Plate.Shade(.82f), f.Plate, .93f, (.856f, -.012f, .118f, .091f),
                (1.026f, -.02f, .112f, .088f), (1.172f, -.029f, .097f, .074f),
                (1.276f, -.037f, .072f, .059f), (1.339f, -.041f, .048f, .041f),
                (1.385f, -.047f, .016f, .017f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hub = V(side * .703f, -.133f, .406f);
                for (int blade = 0; blade < 12; blade++)
                {
                    float angle = blade * (Mathf.PI / 6);
                    Vector3 Rim(float offset, float radius) => hub +
                        V(Mathf.Cos(angle + offset), Mathf.Sin(angle + offset), 0) * radius;
                    b.Quad(Rim(0, .016f), Rim(.12f, .079f), Rim(.32f, .079f), Rim(.35f, .016f),
                        Steel.Shade(.68f), Vector3.forward);
                }
                b.Tube(hub - Vector3.forward * .004f, hub + Vector3.forward * .031f,
                    .022f, .006f, Steel, 10, Joint);
            }
        }

        static void GeuKiteglassDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .313f;
                b.Loft(x, Joint, f.Plate, .94f, (.288f, .019f, .016f, .015f),
                    (.298f, .019f, .012f, .011f), (.305f, .019f, .005f, .005f));
                b.Tube(V(x, .019f, .303f), V(x, .019f, .387f), .004f, .002f, Steel, 6);

                b.Tube(V(x, .041f, -.802f), V(x, .042f, -.817f), .032f, .032f, f.Stripe, 12);
                Vector3 horn = V(x + side * .034f, .1f, -1.166f);
                b.Tube(V(x, .1f, -1.166f), horn, .007f, .004f, Steel, 6);
                b.Tube(V(x + side * .019f, .076f, -.962f), horn, .005f, .002f, Joint, 6);
            }
        }

        static void GeuGlacierDetails(Forge b, Finish f)
        {
            b.Loft(0, f.Plate.Shade(.87f), f.Plate, .9f,
                (-.596f, .149f, .023f, .027f), (-.404f, .189f, .069f, .093f),
                (-.303f, .219f, .081f, .104f), (.157f, .223f, .081f, .105f),
                (.328f, .195f, .069f, .089f), (.568f, .153f, .025f, .029f));
            b.Loft(0, f.Carbon, f.Plate, .78f,
                (-.468f, .287f, .019f, .014f), (-.332f, .305f, .081f, .046f),
                (-.274f, .308f, .084f, .048f), (.213f, .308f, .084f, .048f),
                (.301f, .297f, .069f, .037f), (.366f, .283f, .017f, .013f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .17f, .039f, .577f), V(s * .194f, .039f, .577f),
                    .044f, .037f, Steel, 12, Glass);
                b.Tube(V(s * 2.023f, .101f, -.322f), V(s * 2.041f, .101f, -.322f),
                    .018f, .012f, Joint, 8, s < 0 ? Hot : Lamp);
            }
            b.Tube(V(0, -.111f, 1.246f), V(0, -.162f, 1.246f), .069f, .051f, Joint, 12);
            b.Shell(0, f.Edge, Steel, 1, (-.222f, 1.246f, .017f, .017f),
                (-.208f, 1.246f, .041f, .041f), (-.18f, 1.246f, .051f, .051f),
                (-.156f, 1.246f, .045f, .045f));
            Vector3 eye = V(0, -.187f, 1.28f);
            Vector3 look = V(0, -.36f, .933f);
            b.Tube(eye, eye + look * .021f, .032f, .027f, f.Carbon, 12, Steel);
            b.Tube(eye + look * .02f, eye + look * .025f, .023f, .021f, Joint, 12, Glass);
        }

        static void GeuIronDrizzleDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Axis(float z) => V(side * .622f, -.138f, z);
                b.Tube(Axis(.424f), Axis(.437f), .116f, .115f, f.Stripe, 16);
                b.Tube(Axis(-.313f), Axis(-.323f), .065f, .064f, Steel, 12);
                for (int blade = 0; blade < 12; blade++)
                {
                    Vector3 Vane(float angle, float radius, float z)
                    {
                        float a = (blade * 30 + angle) * Mathf.Deg2Rad;
                        return Axis(z) + V(side * Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
                    }
                    b.Quad(Vane(0, .018f, .531f), Vane(21, .087f, .529f),
                        Vane(35, .087f, .526f), Vane(22, .018f, .527f), Steel, Vector3.forward);
                }
                b.Tube(Axis(.524f), Axis(.554f), .025f, .008f, Joint, 12, Steel);
            }
        }

        static void GeuSkyTrestleDetails(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .43f;
                b.Tube(V(x, .087f, .387f), V(x, .138f, .387f), .004f, .003f, Steel, 6);
                b.Loft(x, Joint, f.Plate.Shade(.84f), .75f,
                    (-.426f, .17f, .042f, .004f), (-.297f, .187f, .064f, .009f),
                    (-.164f, .193f, .051f, .006f), (-.023f, .19f, .013f, .002f));
                for (int i = 0; i < 4; i++)
                {
                    float z = -.371f + .031f * i, y = .184f + .004f * i;
                    b.Tube(V(x - .032f, y, z), V(x + .032f, y, z), .004f, .004f, Joint, 6);
                }
                b.Loft(x, Steel, f.Carbon, .54f, (-.989f, .054f, .082f, .036f),
                    (-.981f, .054f, .094f, .047f), (-.889f, .054f, .102f, .064f));
                b.Loft(x, Dark, Joint, .58f, (-.992f, .054f, .072f, .025f),
                    (-.988f, .054f, .075f, .029f));
                for (int i = -1; i <= 1; i++)
                {
                    float u = x + i * .038f;
                    b.Tube(V(u, .032f, -.993f), V(u, .076f, -.993f), .003f, .003f, Steel, 5);
                }
            }
        }

        static void GeuSparDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * 1.012f;
                b.Loft(rail, Joint, f.Plate, .65f,
                    (-.458f, .046f, .006f, .006f), (-.357f, .046f, .016f, .018f),
                    (-.219f, .046f, .016f, .018f), (-.151f, .046f, .009f, .008f));
                b.Tube(V(rail, .046f, -.152f), V(rail, .046f, -.136f), .008f, .006f, Steel, 8, f.Core);

                b.Loft(side * .161f, Steel, f.Edge, .59f,
                    (.382f, -.003f, .009f, .041f), (.52f, -.017f, .006f, .062f),
                    (.593f, .002f, .003f, .025f));
                for (int i = 0; i < 3; i++)
                    b.Box(side * .237f, .113f + .027f * i, .035f, .006f,
                        .114f, .134f - .003f * i, Joint);
            }
        }

        static void GeuWingrailDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * 1.13f;
                Vector3 Axis(float z) => V(rail, .077f, z);
                b.Tube(Axis(-.406f), Axis(-.397f), .044f, .044f, Joint, 12);
                b.Tube(Axis(-.027f), Axis(-.012f), .044f, .044f, f.Stripe, 12);
                b.Tube(Axis(-.583f), Axis(-.674f), .006f, .002f, Steel, 6);
                b.Shell(rail, f.Plate, Joint, .67f, (.112f, -.338f, .008f, .055f),
                    (.124f, -.349f, .006f, .044f), (.178f, -.403f, .003f, .015f));
                b.Loft(side * 1.166f, Joint, f.Carbon, .71f,
                    (-.293f, .077f, .005f, .009f), (-.257f, .077f, .009f, .018f),
                    (-.113f, .077f, .009f, .018f), (-.087f, .077f, .005f, .009f));

                // Fillet under the inboard sensor, clear of the moving trailing edge.
                b.Loft(side * .843f, Steel, f.Plate, .85f,
                    (-.187f, .052f, .013f, .014f), (-.041f, .065f, .068f, .031f),
                    (.079f, .065f, .061f, .03f), (.192f, .082f, .029f, .021f));
            }
        }

        static void GeuVigilLanceDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .252f;
                b.Tube(V(x - side * .019f, -.079f, .495f), V(x - side * .032f, .003f, .495f),
                    .004f, .003f, Steel, 6);

                // Flush service markings follow the crown of the engine fairing.
                Vector3 PanelPoint(float edge, float z) =>
                    V(side * (.217f + edge), .151f - Mathf.Abs(edge) * .05f - (z - .038f) * .086f, z);
                void Band(float front, float rear, Alloy paint)
                {
                    for (int half = -1; half <= 1; half += 2)
                    {
                        float edge = .033f * half, sweep = .025f * half;
                        b.Quad(PanelPoint(0, front), PanelPoint(edge, front - sweep),
                            PanelPoint(edge, rear - sweep), PanelPoint(0, rear), paint, Vector3.up);
                    }
                }
                Band(.246f, .22f, f.Stripe);
                Band(.211f, .201f, Steel);
                for (int i = 0; i < 3; i++)
                    Band(.152f - i * .024f, .141f - i * .024f, Joint);
            }
        }

        static void GeuCrossbraceDetails(Forge b, Finish f)
        {
            const float mast = .089f;
            b.Post(0, mast, .463f, .505f, .023f, Piston);
            b.Shell(0, Joint, f.Plate, 1, (.495f, mast, .033f, .033f),
                (.507f, mast, .087f, .087f), (.518f, mast, .106f, .106f),
                (.532f, mast, .106f, .106f), (.546f, mast, .084f, .084f), (.554f, mast, .046f, .046f));
            b.Tube(V(0, .518f, mast), V(0, .526f, mast), .107f, .107f, Dark, 16);

            // The rear seat looks over the gunner through a raised canopy.
            b.Loft(0, f.Plate.Shade(.81f), f.Plate, .82f, (.174f, .111f, .132f, .051f),
                (.298f, .132f, .109f, .074f), (.468f, .133f, .093f, .026f),
                (.653f, .111f, .077f, .014f));
            b.Loft(0, Glass.Shade(.72f), Glass, .77f, (.303f, .143f, .089f, .058f),
                (.379f, .149f, .085f, .068f), (.473f, .148f, .082f, .065f),
                (.552f, .138f, .071f, .047f), (.648f, .123f, .058f, .014f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 corner = V(side * .064f, .19f, .487f);
                b.Tube(V(0, .213f, .473f), corner, .005f, .005f, f.Carbon, 5);
                b.Tube(corner, V(side * .087f, .125f, .51f), .005f, .006f, f.Carbon, 5);
                b.Tube(V(side * .702f, -.031f, .151f), V(side * .702f, -.031f, .169f),
                    .012f, .008f, Steel, 8, side < 0 ? Hot : Lamp);
                float x = side * .523f;
                b.Tube(V(x, -.125f, .017f), V(x, -.125f, .03f), .057f, .057f, Joint, 16);
                b.Tube(V(x, -.125f, .172f), V(x, -.125f, .187f), .057f, .057f, f.Stripe, 16);
            }
        }

        static void GeuHarborGullDetails(Forge b, Finish f)
        {
            b.Loft(0, f.Carbon, f.Plate.Shade(.78f), 1,
                (.802f, -.069f, .048f, .029f), (.954f, -.086f, .085f, .056f),
                (1.071f, -.089f, .079f, .052f), (1.163f, -.077f, .044f, .031f),
                (1.188f, -.071f, .017f, .012f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.046f;
                b.Tube(V(x, -.029f, -.134f), V(x, -.172f, -.207f), .012f, .009f, Steel, 8);
                b.Tube(V(x - side * .171f, -.063f, .023f), V(x, -.17f, .038f), .011f, .008f, Steel, 8);
                b.Loft(x, Joint, f.Plate, .96f,
                    (-.205f, -.024f, .005f, .007f), (-.072f, -.021f, .041f, .036f),
                    (.035f, -.02f, .044f, .038f), (.156f, -.02f, .012f, .013f));
                for (int rim = -1; rim <= 1; rim += 2)
                {
                    Vector3 step = V(x + rim * .074f, -.235f, -.081f);
                    Vector3 chine = V(x + rim * .079f, -.231f, .153f);
                    Vector3 bow = V(x + rim * .062f, -.213f, .383f);
                    b.Tube(step, chine, .005f, .006f, Steel, 5);
                    b.Tube(chine, bow, .006f, .005f, Steel, 5);
                    b.Tube(bow, V(x + rim * .035f, -.179f, .521f), .005f, .003f, Steel, 5);
                }
                b.Loft(x, f.Stripe, f.Stripe, .91f,
                    (.341f, -.2f, .069f, .058f), (.364f, -.198f, .068f, .056f));
            }
        }

        static void GeuDepthlineDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .424f;
                b.Loft(x, Steel, f.Stripe, .94f, (.412f, .004f, .058f, .06f),
                    (.432f, .003f, .056f, .058f));
                // Flush sonobuoy ports on the underside of each boom.
                for (int cell = 0; cell < 3; cell++)
                {
                    Vector3 lip = V(x, -.065f - .003f * cell, .014f + .06f * cell);
                    b.Tube(lip + Vector3.up * .012f, lip, .025f, .022f, Steel, 10, Joint);
                    b.Tube(lip, lip - Vector3.up * .002f, .016f, .016f, Joint, 10, Dark);
                }
            }
            // The magnetic detector trails clear of the port engine.
            b.Loft(-.424f, Steel, f.Plate, 1, (-1.657f, .131f, .005f, .005f),
                (-1.61f, .129f, .014f, .014f), (-1.493f, .124f, .014f, .014f),
                (-1.456f, .123f, .011f, .011f), (-1.341f, .117f, .017f, .017f));
        }

        static void GeuTideSlingDetails(Forge b, Finish f)
        {
            Vector3 crown = V(0, .198f, .968f);
            Vector3 bend = V(0, .143f, 1.127f);
            b.Tube(crown, bend, .008f, .007f, f.Plate, 6);
            b.Tube(bend, V(0, .024f, 1.272f), .007f, .005f, f.Plate, 6);
            Vector3 lamp = V(0, -.151f, 1.117f);
            Vector3 down = V(0, -.75f, .66f);
            b.Tube(lamp - .033f * down, lamp + .016f * down, .034f, .028f, Joint, 10, Steel);
            b.Tube(lamp + .015f * down, lamp + .021f * down, .023f, .022f, Steel, 10, Lamp);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shoulder = V(side * .134f, .166f, .968f);
                b.Tube(crown, shoulder, .008f, .008f, f.Plate, 6);
                b.Tube(shoulder, V(side * .185f, .068f, .981f), .009f, .007f, f.Plate, 6);
                b.Loft(side * .223f, Joint, Glass, .67f,
                    (.232f, .04f, .012f, .032f), (.267f, .048f, .026f, .059f),
                    (.501f, .048f, .019f, .054f), (.537f, .041f, .012f, .033f));
                b.Tube(V(side * .248f, -.041f, .393f), V(side * .239f, -.041f, .473f),
                    .007f, .007f, Steel, 6);

                float x = side * .091f;
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * .17f;
                    b.Tube(V(x - .03f, -.261f, z), V(x + .03f, -.261f, z),
                        .026f, .026f, Steel, 10, Warning);
                    b.Tube(V(x - .019f, -.261f, z), V(x + .019f, -.261f, z),
                        .029f, .029f, Joint, 10);
                }
            }
        }

        static void GeuGantryDetails(Forge b, Finish f)
        {
            b.Tube(V(-.19f, -.216f, -.941f), V(.19f, -.216f, -.941f), .013f, .013f, Steel, 8);
            b.Box(0, -1.267f, .105f, .004f, .028f, .044f, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .196f, -.211f, -.941f), V(side * .174f, -.019f, -1.231f),
                    .014f, .009f, Steel, 7);
                b.Tube(V(side * .139f, .229f, -.958f), V(side * .193f, .236f, -.966f),
                    .054f, .045f, f.Edge, 10, Dark);
                b.Tube(V(side * .185f, .238f, -.971f), V(side * .208f, .239f, -1.129f),
                    .041f, .033f, Steel, 10, Dark);
                for (int j = 0; j < 5; j++)
                {
                    float z = -.938f + .03f * j;
                    b.Tube(V(side * .167f, .277f, z), V(side * .14f, .333f, z - .012f),
                        .008f, .006f, Joint, 6);
                }

                // Flush sling guides leave the side windows and access doors clear.
                for (int end = -1; end <= 1; end += 2)
                {
                    float x = side * .085f, z = end * .18f;
                    b.Post(x, z, -.24f, -.208f, .041f, Steel);
                    b.Post(x, z, -.244f, -.237f, .026f, Dark);
                }
                b.Tube(V(side * .288f, -.113f, .175f), V(side * .288f, -.113f, .508f),
                    .012f, .012f, f.Edge, 6);
                b.Box(side * .309f, .589f, .007f, .038f, -.041f, -.03f, Steel);
            }
        }
    }
}
