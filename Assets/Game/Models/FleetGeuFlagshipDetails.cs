using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void GeuMarchingFoundryDetails(Forge b, Finish f)
        {
            const float bridge = -1.218f;
            // The hoist shoes ride the lower flange, leaving the truss open above them.
            b.Box(0, bridge, .879f, .071f, 1.169f, 1.185f, Steel);
            b.Box(0, bridge, .876f, .022f, 1.184f, 1.215f, Joint);
            b.Box(0, bridge, .873f, .056f, 1.213f, 1.225f, f.Plate);
            for (int i = -3; i <= 3; ++i)
                b.Box(i * .208f, bridge, .009f, .054f, 1.339f, 1.351f, Steel);

            for (int s = -1; s <= 1; s += 2)
            {
                float z = bridge + s * .046f;
                ServiceTruss(b, V(-.832f, 1.222f, z), V(.832f, 1.222f, z), .124f, 16, f);
                float x = s * .87f;
                b.Shell(x, f.Plate.Shade(.86f), f.Plate, .46f,
                    (.668f, -1.261f, .153f, .087f), (.778f, -1.266f, .126f, .078f),
                    (1.106f, -1.231f, .078f, .052f), (1.218f, bridge, .095f, .065f));
                b.Shell(x, f.Plate, f.Edge, .48f,
                    (.666f, -1.043f, .132f, .084f), (.789f, -1.065f, .098f, .052f),
                    (1.162f, -1.183f, .057f, .04f));
                b.Tube(V(s * .943f, .772f, -1.227f), V(s * .925f, .952f, -1.126f),
                    .019f, .015f, Steel, 6);
                b.Tube(V(s * .824f, .942f, -1.247f), V(s * .663f, 1.185f, bridge),
                    .032f, .021f, Steel, 6);
                b.Shell(x, Steel, f.Plate, .53f, (1.145f, bridge, .092f, .084f),
                    (1.222f, bridge, .122f, .092f), (1.328f, bridge, .091f, .07f),
                    (1.364f, bridge, .068f, .048f));
                Vector3 axle = V(x, 1.257f, bridge);
                Vector3 outboard = Vector3.right * s;
                b.Tube(axle, axle + outboard * .135f, .072f, .065f, Joint, 12, Steel);
                b.Tube(axle + outboard * .132f, axle + outboard * .153f, .041f, .037f, f.Plate, 10, Joint);
                b.Box(x, bridge, .047f, .009f, 1.363f, 1.367f, f.Stripe);

                float shoulder = s * .749f;
                b.Loft(shoulder, f.Plate, f.Plate.Shade(.93f), .53f,
                    (.187f, .434f, .129f, .038f), (.384f, .524f, .19f, .087f),
                    (.528f, .547f, .178f, .095f), (.763f, .534f, .143f, .064f));
                CoolingSlots(b, V(shoulder, .612f, .384f), V(shoulder, .643f, .528f),
                    Vector3.right * .119f, Vector3.right * .113f, Vector3.up * .012f);
            }
        }

        static void GeuKingspanDetails(Design design, Spec d, Forge b, Finish f)
        {
            float chord = design.Profile.x / design.Profile.z;
            float port = .105f / ScaleOf(d);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int j = -1; j <= 1; j++)
                {
                    float x = s * .328f, z = j * .698f;
                    b.Loft(x, f.Plate.Shade(.76f), f.Plate, .91f,
                        (z - .304f, .067f, .024f, .021f), (z - .112f, .106f, .084f, .075f),
                        (z + .063f, .104f, .086f, .082f), (z + .192f, .094f, .061f, .048f),
                        (z + .246f, .078f, .03f, .024f));
                    for (int i = 0; i < 4; i++)
                        b.Box(x, z - .073f + i * .031f, .031f, .009f, .169f, .184f + .001f * i, Joint);
                }
                for (int end = -1; end <= 1; end += 2)
                for (int i = -1; i <= 1; i++)
                {
                    float z = end * .352f + i * .067f;
                    b.Tube(V(s * .347f, .042f, z), V(s * .369f, .042f, z), port, port * .81f, Joint, 10, Glass);
                }
                float tip = s * (design.Width - .011f);
                b.Loft(tip, Steel, f.Edge, .91f, (-.067f * chord, .069f, .005f, .006f),
                    (0, .062f, .026f, .031f), (.045f * chord, .062f, .011f, .014f));
                b.Tube(V(tip, .059f, 0), V(tip, .097f, 0), .013f, .009f, Joint, 8, f.Core);
            }
            b.Loft(0, f.Plate.Shade(.83f), f.Plate, .84f, (-.923f, .193f, .032f, .015f),
                (-.591f, .211f, .088f, .042f), (.394f, .211f, .088f, .042f),
                (.805f, .199f, .034f, .014f));
            b.Shell(0, f.Plate, f.Edge, .81f, (.241f, -.202f, .015f, .082f),
                (.325f, -.257f, .005f, .029f));
            b.Loft(0, Steel, f.Plate, .41f, (-1.344f, .051f, .182f, .04f),
                (-1.267f, .036f, .203f, .065f), (-.864f, -.13f, .229f, .086f),
                (-.73f, -.121f, .211f, .057f));
            b.Tube(V(-.211f, -.21f, -.867f), V(.211f, -.21f, -.867f), .015f, .015f, Joint, 8);
        }

        static void GeuBreakwaterForgeDetails(Design design, Forge b, Finish f)
        {
            const float bridge = -1.024f;
            const float hinge = 1.098f;
            const float drum = 1.272f;
            for (int s = -1; s <= 1; s += 2)
            {
                // Brace the crane behind the cooling fans, clear of the central slipway.
                float x = s * .769f;
                b.Shell(x, Joint, f.Plate, .44f, (.342f, -1.215f, .173f, .164f),
                    (.532f, -1.226f, .15f, .143f), (.621f, -1.211f, .132f, .109f));
                b.Shell(x, f.Plate, f.Edge, .47f, (.605f, -1.211f, .121f, .102f),
                    (.806f, -1.17f, .086f, .071f), (1.025f, -1.047f, .067f, .076f),
                    (hinge, bridge, .076f, .095f));
                b.Shell(x, f.Stripe, f.Stripe, .47f, (.627f, -1.206f, .12f, .104f),
                    (.651f, -1.201f, .116f, .1f));
                b.Shell(s * .967f, Joint, Steel, .55f, (.439f, -.817f, .079f, .122f),
                    (.563f, -.829f, .046f, .056f));
                b.Roller(design.Profile, V(.91f * s, .556f, -.829f), V(1.023f * s, .556f, -.829f),
                    .04f, .04f, Joint, 10, f.Edge);
                StriderPiston(b, V(s * .967f, .556f, -.829f), V(s * .877f, hinge, bridge), .026f);
                b.Roller(design.Profile, V(.675f * s, hinge, bridge), V(.887f * s, hinge, bridge),
                    .084f, .077f, f.Plate, 16, Steel);
                b.Roller(design.Profile, V(.886f * s, hinge, bridge), V(.905f * s, hinge, bridge),
                    .049f, .044f, Joint, 12, f.Edge);
                b.Post(x, bridge, 1.16f, 1.209f, .009f, Joint);
                b.Post(x, bridge, 1.207f, 1.218f, .009f, Hot);

                for (int face = -1; face <= 1; face += 2)
                {
                    float z = bridge + face * .051f;
                    Vector3 Spar(float t, float lift) =>
                        V(s * Mathf.Lerp(.138f, .752f, t), Mathf.Lerp(drum, hinge, t) + lift, z);
                    b.Tube(Spar(0, -.049f), Spar(1, -.049f), .018f, .025f, Steel, 8);
                    b.Tube(Spar(0, .06f), Spar(1, .06f), .026f, .024f, f.Plate, 8);
                    b.Tube(Spar(.74f, .06f), Spar(.81f, .06f), .026f, .026f, Warning, 8);
                    for (int i = 0; i < 6; ++i)
                    {
                        float lift = i % 2 == 0 ? -.049f : .06f;
                        b.Tube(Spar(i / 6f, lift), Spar((i + 1) / 6f, .011f - lift),
                            .009f, .009f, f.Edge, 6);
                    }
                }
                b.Shell(.139f * s, Joint, f.Edge, .38f, (1.195f, bridge, .018f, .066f),
                    (drum, bridge, .026f, .089f), (1.354f, bridge, .019f, .073f));
                b.Roller(design.Profile, V(.149f * s, drum, bridge), V(.19f * s, drum, bridge),
                    .043f, .032f, Steel, 10, f.Plate);
                for (int line = -1; line <= 1; line += 2)
                    b.Tube(V(s * .092f, drum, bridge + line * .051f),
                        V(s * .112f, 1.073f, bridge + line * .02f), .004f, .004f, Piston, 5);

                float bow = s * 1.103f;
                b.Loft(bow, Steel, f.Plate, .58f, (.885f, .493f, .112f, .035f),
                    (1.095f, .515f, .166f, .057f), (1.319f, .517f, .163f, .068f),
                    (1.548f, .532f, .112f, .06f), (1.697f, .551f, .043f, .024f));
                b.Loft(bow, f.Stripe, f.Stripe, .58f, (1.146f, .516f, .166f, .062f),
                    (1.195f, .516f, .165f, .065f));
                b.Loft(bow, Joint, Steel, .47f, (1.288f, .577f, .073f, .012f),
                    (1.379f, .595f, .068f, .028f), (1.482f, .597f, .052f, .022f));
                for (int light = -1; light <= 1; light += 2)
                {
                    float lamp = bow + light * .024f;
                    b.Tube(V(lamp, .597f, 1.48f), V(lamp, .597f, 1.493f), .014f, .013f, Joint, 8, Lamp);
                }
            }
            b.Roller(design.Profile, V(-.134f, drum, bridge), V(.134f, drum, bridge),
                .054f, .054f, Steel, 16);
            for (int i = -3; i <= 3; ++i)
            {
                float x = i * .035f;
                float r = Mathf.Abs(i) == 3 ? .071f : .057f;
                b.Roller(design.Profile, V(x - .013f, drum, bridge), V(x + .013f, drum, bridge),
                    r, r, Joint, 12);
            }
            b.Hull(Chamfer, 0, bridge, .181f, .036f, 1.049f, 1.089f, Warning, Steel);
            for (int i = -1; i <= 1; ++i)
                b.Box(.057f * i, bridge, .011f, .038f, 1.048f, 1.091f, Joint);
        }

        static void GeuGrantCommandRigDetails(Forge b, Finish f)
        {
            const float hatch = -.087f;
            b.Tube(V(hatch, 2.394f, .119f), V(hatch, 2.423f, .119f), .115f, .104f, Joint, 16, Dark);
            b.Tube(V(hatch, 2.422f, .119f), V(hatch, 2.435f, .119f), .098f, .089f, Steel, 16, f.Plate);
            b.Tube(V(hatch - .045f, 2.427f, .022f), V(hatch + .045f, 2.427f, .022f), .014f, .014f, Steel);
            b.Box(hatch, .154f, .035f, .007f, 2.434f, 2.445f, Joint);
            b.Hull(Chamfer, .118f, .121f, .069f, .086f, 2.401f, 2.415f, Steel, Dark);
            for (int i = -2; i <= 2; i++)
                b.Box(.118f, .121f + i * .03f, .057f, .007f, 2.413f, 2.424f, f.Plate);
            SightHead(b, f, V(.154f, 2.402f, .256f), .094f);

            for (int s = -1; s <= 1; s += 2)
            {
                b.Quad(V(0, 2.41f, .348f), V(s * .102f, 2.41f, .299f),
                    V(s * .102f, 2.41f, .274f), V(0, 2.41f, .323f), f.Badge, Vector3.up);
                b.Quad(V(0, 2.41f, .314f), V(s * .102f, 2.41f, .265f),
                    V(s * .102f, 2.41f, .241f), V(0, 2.41f, .29f), f.Stripe, Vector3.up);
                b.Loft(s * .309f, Joint, f.Plate, .57f,
                    (.188f, 2.031f, .092f, .096f), (.384f, 2.048f, .111f, .103f),
                    (.488f, 2.056f, .078f, .084f), (.557f, 2.063f, .036f, .047f));
                Vector3 grip = V(s * .405f, 2.055f, .266f);
                Vector3 outer = Vector3.right * (s * .042f);
                Vector3 end = V(0, .017f, .136f);
                b.Tube(grip - outer, grip + outer, .009f, .009f, Steel, 6);
                b.Tube(grip + outer, grip + end + outer, .009f, .009f, Steel, 6);
                b.Tube(grip + end + outer, grip + end - outer, .009f, .009f, Steel, 6);
            }
        }

        static void GeuCopperRainDetails(Forge b, Finish f)
        {
            var copper = new Alloy(.699f, .395f, .228f, metal: .68f, roughness: .49f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.117f;
                b.Shell(x, Footing, Steel, .39f, (-.138f, .012f, .217f, .862f),
                    (.086f, .012f, .217f, .862f), (.165f, .018f, .183f, .773f));
                b.Loft(x, Joint, f.Plate, .39f,
                    (-.781f, .164f, .087f, .07f), (-.523f, .238f, .194f, .153f),
                    (.467f, .226f, .194f, .165f), (.826f, .157f, .094f, .063f));

                // A lowered pipe chase separates the radiator from the forward pressure manifold.
                b.Loft(x, f.Plate, f.Plate.Shade(1.07f), .44f,
                    (-.712f, .285f, .097f, .059f), (-.493f, .4f, .177f, .149f),
                    (-.274f, .4f, .177f, .149f), (-.225f, .381f, .15f, .104f));
                b.Hull(Chamfer, x, -.384f, .121f, .092f, .524f, .552f, Joint, Dark);
                for (int slat = -2; slat <= 2; slat++)
                    b.Box(x, -.384f + slat * .033f, .104f, .007f, .549f, .564f, Steel);

                b.Loft(x, Steel, f.Plate, .42f,
                    (.235f, .368f, .14f, .107f), (.302f, .39f, .174f, .166f),
                    (.448f, .39f, .174f, .166f), (.76f, .229f, .1f, .058f));
                b.Hull(Chamfer, x, .374f, .106f, .063f, .538f, .565f, Joint, f.Plate);
                b.Box(x, .374f, .068f, .009f, .563f, .569f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                {
                    float line = x + side * end * .048f;
                    Vector3 Pipe(float z) => V(line, .437f, z);
                    b.Tube(Pipe(-.244f), Pipe(.256f), .027f, .027f, copper, 10);
                    for (int joint = -1; joint <= 1; joint += 2)
                    {
                        float z = joint * .215f + .005f;
                        b.Tube(Pipe(z - .018f), Pipe(z + .018f), .038f, .038f, Steel, 10, Joint);
                    }
                    b.Box(line, 0, .035f, .016f, .376f, .435f, Joint);
                    b.Tube(Pipe(-.014f), Pipe(.014f), .032f, .032f, Steel, 10);
                }

                float outer = side * 1.312f;
                b.Box(outer, -.033f, .008f, .334f, .176f, .29f, Steel);
                b.Box(outer + side * .009f, -.033f, .004f, .319f, .188f, .278f, Dark);
                for (int i = -1; i <= 1; i++)
                {
                    float y = .234f + .027f * i;
                    b.Box(outer + side * .014f, -.033f, .009f, .311f, y, y + .009f, Joint);
                }
            }
        }
    }
}
