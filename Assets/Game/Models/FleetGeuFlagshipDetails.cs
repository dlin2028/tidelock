using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Marching Foundry
        static void GeuMarchingFoundryDetails(Forge b, Finish f)
        {
            // The existing twin piers carry a travelling bridge over the launch ramp.
            const float bridge = -1.218f;
            var enamel = f.Edge.Shade(1.16f);
            b.Box(0, bridge, .79f, .071f, 1.169f, 1.195f, Joint);
            b.Box(0, bridge, .79f, .057f, 1.192f, 1.232f, enamel);
            b.Box(0, bridge, .79f, .065f, 1.383f, 1.422f, f.Plate.Shade(1.18f));
            b.Box(0, bridge, .79f, .034f, 1.421f, 1.435f, Steel);

            // Open Warren truss. The ends of the webs seat inside the two flanges.
            for (int i = 0; i < 8; ++i)
            {
                float x = (i - 4) * .18f;
                bool rising = i % 2 == 0;
                var a = V(x, rising ? 1.216f : 1.399f, bridge);
                var c = V(x + .18f, rising ? 1.399f : 1.216f, bridge);
                var u = Vector3.forward * .037f;
                var v = Vector3.Cross(Vector3.forward, c - a).normalized * .019f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var edge = u * s;
                    var face = v * s;
                    b.Quad(a + edge - v, a + edge + v, c + edge + v, c + edge - v, enamel, edge);
                    b.Quad(a + face - u, a + face + u, c + face + u, c + face - u, s > 0 ? f.Badge : Steel, face);
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .89f;
                b.Shell(x, f.Plate, enamel, .32f,
                    (.676f, -1.16f, .148f, .114f), (.848f, -1.156f, .151f, .122f),
                    (1.084f, -1.193f, .136f, .085f));
                b.Quad(V(x - .058f, .848f, -1.0335f), V(x + .058f, .848f, -1.0335f),
                    V(x + .058f, 1.084f, -1.1075f), V(x - .058f, 1.084f, -1.1075f), f.Stripe, Vector3.forward);
                b.Tube(V(s * .807f, .919f, bridge), V(s * .636f, 1.19f, bridge), .046f, .035f, Steel, 6);
                b.Hull(Chamfer, x, bridge, .156f, .103f, 1.14f, 1.196f, Steel, Joint);
                b.Shell(x, f.Plate.Shade(1.1f), enamel, .28f,
                    (1.18f, bridge, .15f, .099f), (1.252f, bridge, .183f, .12f),
                    (1.389f, bridge, .183f, .12f), (1.452f, bridge, .138f, .085f));
                b.Box(x, bridge, .061f, .082f, 1.451f, 1.457f, f.Stripe);
                b.Box(x + s * .092f, bridge, .012f, .078f, 1.451f, 1.457f, f.Badge);

                // Recessed drive hubs and clearance lamps on the end trucks.
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 At(float offset) => V(x, 1.319f, bridge + end * offset);
                    b.Tube(At(.106f), At(.128f), .099f, .094f, Steel, 12, Joint);
                    b.Tube(At(.127f), At(.144f), .071f, .063f, f.Edge, 12, Warning);
                    b.Tube(At(.143f), At(.15f), .033f, .029f, Dark, 8, Steel);
                }
                b.Box(x + s * .166f, bridge, .022f, .053f, 1.264f, 1.37f, Joint);
                b.Box(x + s * .189f, bridge, .006f, .041f, 1.326f, 1.349f, Hot);
                b.Box(x - s * .132f, bridge + .119f, .02f, .009f, 1.272f, 1.351f, f.Badge);

                // The same recognition bars wrap over the forward track shoulders.
                float shoulder = s * .769f;
                b.Loft(shoulder, f.Plate, enamel, .31f,
                    (.306f, .472f, .147f, .072f), (.39f, .536f, .188f, .096f),
                    (.51f, .549f, .182f, .103f), (.548f, .537f, .16f, .086f));
                Vector3 Top(float side, float z) => V(shoulder + .142f * side, .6326f + (z - .39f) / 6, z);
                b.Quad(Top(-1, .405f), Top(1, .405f), Top(1, .471f), Top(-1, .471f), f.Stripe, Vector3.up);
                b.Quad(Top(-1, .485f), Top(1, .485f), Top(1, .504f), Top(-1, .504f), f.Badge, Vector3.up);
                for (int i = 0; i < 2; ++i)
                {
                    float z = .997f - i * .061f;
                    var normal = Vector3.right * s;
                    Vector3 Mark(float height, float offset) => V(s * (.9935f + (height - .4f) * .0065f), height, z + offset);
                    b.Quad(Mark(.297f, -.047f), Mark(.297f, -.022f), Mark(.397f, .041f), Mark(.397f, .016f), f.Badge, normal);
                }
            }
        }

        // Kingspan
        static void GeuKingspanDetails(Design design, Spec d, Forge b, Finish f)
        {
            // Match LiftFan's circular shroud after the cargo spine is stretched.
            float chord = design.Profile.x / design.Profile.z;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    var cheek = Outline(-.98f * s, .72f * end, -.06f * s, -.78f * end, .90f * s, -.78f * end,
                        .76f * s, .14f * end, .10f * s, .77f * end, -.54f * s, .95f * end, -.89f * s, .93f * end);
                    for (int j = -1; j <= 1; j++)
                    {
                        float x = s * (j == 0 ? 1.127f : .905f), z = j * .791f;
                        b.Hull(cheek, x + s * .30f, z + end * .14f * chord, .115f, .153f * chord, -.066f, .142f,
                            f.Plate, f.Plate.Shade(1.21f), .24f);
                        b.Box(x + s * .316f, z + end * .144f * chord, .043f, .032f * chord, .144f, .144f, f.Stripe, s * end * 25);
                        b.Box(x + s * .287f, z + end * .208f * chord, .038f, .009f * chord, .144f, .144f, f.Badge, s * end * 30);
                    }
                }
                for (int j = -1; j <= 1; j++)
                {
                    float span = j == 0 ? 1.127f : .905f, z = j * .791f;
                    float tip = s * (span + .352f);
                    b.Hull(Chamfer, tip, z, .066f, .055f, -.052f, .164f, Joint, f.Edge);
                    b.Box(tip + s * .023f, z, .032f, .029f, .159f, .172f, Dark);
                    b.Box(tip + s * .03f, z, .021f, .014f, .171f, .177f, f.Core);

                    // The root gearbox and exposed bearing carry the load into the cargo spine.
                    float half = (span - .275f - .328f) * .5f;
                    b.Hull(Chamfer, s * (.328f + half), z, half, .159f, .027f, .135f, Joint, f.Plate, .09f);
                    float axle = s * (span - .359f);
                    b.Tube(V(axle, .12f, z), V(axle, .157f, z), .083f, .078f, Steel, 12, Dark);
                    b.Tube(V(axle, .156f, z), V(axle, .178f, z), .054f, .044f, f.Edge, 12, Joint);
                    b.Box(axle, z, .024f, .005f, .177f, .18f, Warning);
                    float root = s * .415f;
                    float width = j == 0 ? .084f : .066f;
                    b.Loft(root, Joint, f.Plate, .39f, (z - .219f, .079f, .051f, .037f),
                        (z - .119f, .123f, width, .106f), (z + .127f, .123f, width, .106f),
                        (z + .196f, .112f, .053f, .059f));
                    b.Box(root, z, .051f, .107f, .217f, .234f, Dark);
                    for (int vane = -1; vane <= 1; vane++)
                        b.Box(root, z + vane * .059f, .046f, .014f, .233f, .244f, f.Edge);
                }

                // Two flush latches along each hatch. Only the release tab is painted.
                for (int i = 0; i < 5; i++)
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = .447f - i * .334f + end * .087f;
                    b.Box(s * .065f, z, .024f, .013f, .233f, .237f, Joint);
                    b.Box(s * .061f, z, .016f, .008f, .236f, .24f, Steel);
                    b.Box(s * .049f, z, .005f, .008f, .239f, .241f, Warning);
                }
            }

            // A raised loadmaster station behind the flight canopy.
            GeuCab(b, f, 0, .759f, .171f, .218f, .122f, .10f, glazing: .13f / ScaleOf(d));
            b.Chevrons(0, .806f, .278f, .078f, f.Badge, 1);
        }

        // Breakwater Forge
        static void GeuBreakwaterForgeDetails(Design design, Forge b, Finish f)
        {
            // A marine A-frame straddles the stern slip. Its heels sit aft
            // of the two impellers, with the hydraulic stays passing outboard of them.
            const float bridge = -1.024f;
            const float hinge = .987f;
            const float drum = 1.343f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .769f;
                b.Hull(Chamfer, x, -1.216f, .158f, .148f, .312f, .524f, Joint, Steel);
                b.Shell(x, f.Plate, f.Plate.Shade(1.15f), .29f,
                    (.491f, -1.216f, .147f, .137f), (.603f, -1.211f, .145f, .129f),
                    (.803f, -1.151f, .097f, .088f), (.928f, bridge, .093f, .086f),
                    (hinge, bridge, .108f, .093f));
                b.Shell(x, f.Stripe, f.Stripe, .28f, (.607f, -1.21f, .148f, .132f),
                    (.708f, -1.18f, .124f, .112f));
                b.Shell(x, f.Badge, f.Badge, .28f, (.725f, -1.174f, .119f, .108f),
                    (.754f, -1.166f, .113f, .102f));
                b.Hull(Chamfer, s * .952f, -.778f, .059f, .082f, .397f, .623f, f.Plate, Steel);
                b.Roller(design.Profile, V(.891f * s, .623f, -.778f), V(1.017f * s, .623f, -.778f),
                    .061f, .061f, Joint, 10, f.Edge);
                StriderPiston(b, V(s * .953f, .623f, -.778f), V(s * .937f, hinge, bridge), .036f);

                // Replaceable end drives with exposed trunnions and a work lamp below the brow.
                b.Hull(Chamfer, x, bridge, .156f, .153f, .870f, 1.111f, f.Plate, f.Edge, .17f);
                b.Hull(Chamfer, x, bridge, .121f, .111f, 1.102f, 1.130f, Joint, f.Plate);
                b.Box(x, bridge, .034f, .091f, 1.129f, 1.136f, f.Stripe);
                b.Box(x, bridge + .147f, .094f, .015f, .922f, hinge, Joint);
                b.Box(x, bridge + .163f, .07f, .005f, .939f, .963f, Lamp);
                b.Roller(design.Profile, V(.882f * s, hinge, bridge), V(.957f * s, hinge, bridge),
                    .108f, .102f, Joint, 12, Warning);
                b.Roller(design.Profile, V(.956f * s, hinge, bridge), V(.975f * s, hinge, bridge),
                    .076f, .071f, Steel, 12, Dark);
                b.Roller(design.Profile, V(.974f * s, hinge, bridge), V(.985f * s, hinge, bridge),
                    .044f, .039f, Joint, 8, f.Edge);
                b.Post(s * .854f, bridge - .067f, 1.122f, 1.156f, .017f, Joint);
                b.Post(s * .854f, bridge - .067f, 1.128f, 1.181f, .012f, Hot);

                // Twin inclined spars feed the load from the winch down to each hinge.
                // Both sides of the arch are open so the assembly deck can be seen through it.
                for (int face = -1; face <= 1; face += 2)
                {
                    float z = bridge + face * .072f;
                    Vector3 Spar(float t, float lift) =>
                        V(s * Mathf.Lerp(.19f, .709f, t), Mathf.Lerp(drum, hinge, t) + lift, z);
                    b.Tube(Spar(0, -.079f), Spar(1, -.079f), .031f, .038f, Steel, 8);
                    b.Tube(Spar(0, .065f), Spar(1, .065f), .046f, .056f, f.Plate.Shade(1.3f), 8);
                    b.Tube(Spar(.24f, .065f), Spar(.47f, .065f), .054f, .056f, Warning, 8);
                    b.Tube(Spar(.51f, .065f), Spar(.574f, .065f), .057f, .057f, f.Badge, 8);
                    for (int i = 0; i < 4; ++i)
                    {
                        float lift = i % 2 == 0 ? -.079f : .065f;
                        b.Tube(Spar(i * .223f, lift), Spar((i + 1) * .223f, -.014f - lift),
                            .016f, .016f, f.Edge, 5);
                    }
                }
                b.Hull(Chamfer, .184f * s, bridge, .035f, .133f, 1.193f, 1.451f, Joint, f.Edge);
                b.Box(.184f * s, bridge, .024f, .105f, 1.45f, 1.456f, Warning);
                b.Roller(design.Profile, V(.211f * s, drum, bridge), V(.249f * s, drum, bridge),
                    .058f, .045f, Steel, 10, f.Plate);
                b.Box(s * .184f, bridge + .132f, .021f, .006f, 1.271f, 1.326f, f.Core);
                for (int line = -1; line <= 1; line += 2)
                    b.Tube(V(s * .117f, 1.298f, bridge + line * .044f),
                        V(s * .143f, 1.048f, bridge + line * .023f), .005f, .005f, Piston, 5);
                b.Box(s * .143f, bridge, .027f, .041f, 1.039f, 1.063f, Joint);
                b.Box(s * .196f, bridge, .035f, .046f, .98f, 1.028f, Steel);
                b.Box(s * .196f, bridge, .026f, .031f, .975f, .982f, f.Badge);

                // The outer bows carry matching replaceable ice shoes. Keep the inboard
                // lights, torpedo port and the full length of the cooling grilles clear.
                float bow = s * 1.103f;
                b.Loft(bow, Joint, f.Plate.Shade(1.16f), .41f,
                    (.878f, .47f, .128f, .062f), (1.019f, .459f, .173f, .105f),
                    (1.31f, .422f, .159f, .098f), (1.53f, .414f, .112f, .084f),
                    (1.763f, .407f, .043f, .055f));
                b.Loft(bow, f.Stripe, f.Stripe, .39f, (1.056f, .454f, .175f, .109f),
                    (1.186f, .438f, .169f, .106f));
                b.Loft(bow, f.Badge, f.Badge, .39f, (1.214f, .434f, .167f, .105f),
                    (1.254f, .429f, .165f, .104f));
                b.Loft(bow, Steel, f.Edge, .32f, (1.318f, .496f, .064f, .033f),
                    (1.533f, .479f, .064f, .032f), (1.616f, .471f, .05f, .024f));
                b.Box(bow, 1.613f, .045f, .009f, .462f, .491f, Dark);
                b.Box(bow, 1.623f, .032f, .004f, .471f, .483f, f.Core);
            }
            b.Roller(design.Profile, V(-.159f, drum, bridge), V(.159f, drum, bridge),
                .098f, .098f, Steel, 12);
            for (int i = -3; i <= 3; ++i)
            {
                float x = i * .042f;
                float r = Mathf.Abs(i) == 3 ? .111f : .101f;
                b.Roller(design.Profile, V(x - .012f, drum, bridge), V(x + .012f, drum, bridge),
                    r, r, Mathf.Abs(i) == 3 ? Warning : Joint, 12);
            }
            // Spreader stowed high above the assembly line.
            b.Hull(Chamfer, 0, bridge, .228f, .046f, .998f, 1.044f, Warning, f.Edge);
            for (int i = -1; i <= 1; ++i)
                b.Box(.073f * i, bridge, .013f, .049f, .996f, 1.047f, Joint);
        }

        // Grant Command Rig
        static void GeuGrantCommandRigDetails(Forge b, Finish f)
        {
            // Grant's pressure bridge sits between the two existing roof walks.
            var bridge = Outline(-.82f, -1, .82f, -1, 1, -.77f, 1, .48f,
                .66f, 1, -.66f, 1, -1, .48f, -1, -.77f);
            b.Hull(bridge, 0, .239f, .328f, .305f, 2.293f, 2.351f, Joint, Dark, .055f);
            b.Hull(bridge, 0, .244f, .319f, .304f, 2.343f, 2.39f, f.Plate, f.Edge, .09f);
            var glazing = new Alloy(.068f, .242f, .284f, emissive: .23f, metal: .21f, roughness: .144f);
            b.Hull(bridge, 0, .242f, .282f, .274f, 2.385f, 2.46f, glazing, Glass, 0);
            b.Hull(bridge, 0, .25f, .315f, .294f, 2.45f, 2.47f, Dark, Steel, .035f);
            b.Hull(bridge, 0, .25f, .337f, .316f, 2.464f, 2.541f, f.Plate.Shade(1.16f), f.Plate.Shade(1.27f), .21f);
            for (int i = -2; i <= 2; i++)
                b.Box(.092f * i, .516f, .006f, .008f, 2.389f, 2.454f, f.Edge);

            // Rear armored bulkhead and a flush dogged escape hatch.
            b.Box(0, -.019f, .23f, .022f, 2.383f, 2.456f, f.Plate);
            b.Tube(V(0, 2.538f, .121f), V(0, 2.554f, .121f), .041f, .038f, Joint, 10, Dark);
            b.Tube(V(0, 2.553f, .121f), V(0, 2.562f, .121f), .033f, .031f, Steel, 10, f.Edge);
            b.Box(0, .121f, .016f, .004f, 2.56f, 2.569f, Joint);
            b.Tube(V(-.022f, 2.556f, .089f), V(.022f, 2.556f, .089f), .009f, .009f, Steel);

            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .046f, .517f, .031f, .002f, 2.413f, 2.429f, f.Core);
                b.Box(side * .234f, .445f, .005f, .012f, 2.387f, 2.456f, Joint, -side * 34);

                // Short hooded observation optics on transverse trunnions.
                float x = side * .326f;
                b.Loft(x, Joint, f.Edge, .32f,
                    (.114f, 2.462f, .039f, .039f), (.201f, 2.465f, .073f, .084f),
                    (.331f, 2.461f, .071f, .074f), (.427f, 2.451f, .048f, .047f));
                b.Tube(V(side * .384f, 2.465f, .246f), V(side * .414f, 2.465f, .246f),
                    .064f, .057f, Steel, 10, Dark);
                b.Tube(V(side * .411f, 2.465f, .246f), V(side * .419f, 2.465f, .246f),
                    .043f, .037f, Joint, 8, f.Edge);
                b.Tube(V(side * .417f, 2.465f, .246f), V(side * .424f, 2.465f, .246f),
                    .018f, .016f, Steel, 6, Joint);
                b.Tube(V(x, 2.451f, .419f), V(x, 2.451f, .445f), .041f, .039f, f.Plate, 10, Dark);
                b.Tube(V(x, 2.451f, .443f), V(x, 2.451f, .45f), .03f, .026f, Steel, 10, Glass);
                b.Tube(V(x, 2.451f, .449f), V(x, 2.451f, .452f), .014f, .013f, Glass, 8, Lamp);

                // Canvas and team recognition chevrons follow the clipped corners of the roof.
                for (int bar = 0; bar < 2; bar++)
                {
                    float z = .47f - .107f * bar;
                    b.Quad(V(0, 2.543f, z), V(side * .225f, 2.543f, z - .126f),
                        V(side * .225f, 2.543f, z - .192f), V(0, 2.543f, z - .066f),
                        bar == 0 ? f.Badge : f.Stripe, Vector3.up);
                }
                float vent = side * .165f;
                b.Box(vent, .116f, .061f, .041f, 2.54f, 2.548f, Dark);
                for (int slat = -1; slat <= 1; slat++)
                    b.Box(vent, .116f + slat * .023f, .053f, .006f, 2.546f, 2.556f, Steel);
                b.Box(vent, -.043f, .047f, .007f, 2.395f, 2.439f, Joint);
                b.Box(vent, -.051f, .027f, .003f, 2.414f, 2.426f, Hot);
            }
        }

        // Copper Rain
        static void GeuCopperRainDetails(Forge b, Finish f)
        {
            // Each barrel draws from a transverse ready drum. The open upper arc sits
            // below the sweeping cheeks, with the return run inside the armored plinth.
            var copper = new Alloy(.932f, .504f, .211f, emissive: .042f, metal: .56f, roughness: .34f);
            var brass = new Alloy(.974f, .748f, .377f, metal: .49f, roughness: .33f);
            const float axleY = .411f, axleZ = .342f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.114f;
                Vector3 Hub(float u) => V(side * u, axleY, axleZ);
                b.Hull(Chamfer, x, .076f, .187f, .727f, -.138f, .096f, Footing, Steel, .076f);
                b.Hull(Chamfer, x, .107f, .166f, .686f, .081f, .308f, Joint, f.Plate, .119f);
                b.Box(side * 1.276f, .129f, .009f, .527f, .132f, .164f, Steel);

                // A replaceable drive pack behind the roller, with a recessed exhaust grille.
                b.Loft(x, f.Plate, f.Plate.Shade(1.18f), .28f,
                    (-.689f, .245f, .114f, .112f), (-.539f, .336f, .174f, .224f),
                    (-.177f, .336f, .174f, .224f), (-.048f, .316f, .136f, .114f));
                b.Box(x, -.427f, .125f, .097f, .546f, .566f, f.Carbon);
                for (int slat = -1; slat <= 1; ++slat)
                    b.Box(x, -.427f + slat * .053f, .107f, .013f, .562f, .586f, f.Edge);
                b.Box(x, -.234f, .132f, .043f, .546f, .564f, f.Stripe);
                b.Box(x, -.293f, .132f, .009f, .546f, .565f, f.Badge);
                b.Box(side * 1.288f, -.355f, .009f, .143f, .364f, .415f, Dark);
                b.Box(side * 1.298f, -.355f, .004f, .099f, .381f, .397f, f.Conduit);

                b.Tube(Hub(.913f), Hub(1.278f), .285f, .285f, f.Carbon, 20);
                b.Tube(Hub(.997f), Hub(1.028f), .38f, .368f, f.Edge, 20, Joint);
                for (int round = 0; round < 8; ++round)
                {
                    float a = (round * 24 - 84) * Mathf.Deg2Rad;
                    Vector3 seat = V(0, .319f * Mathf.Cos(a), .319f * Mathf.Sin(a));
                    Vector3 Case(float u) => Hub(u) + seat;
                    b.Tube(Case(1.025f), Case(1.095f), .027f, .053f, Steel, 8);
                    b.Tube(Case(1.084f), Case(1.263f), .055f, .061f, copper, 10);
                    b.Tube(Case(1.106f), Case(1.127f), .057f, .058f, brass, 10);
                    b.Tube(Case(1.236f), Case(1.268f), .064f, .064f, Joint, 10, brass);
                }

                // The outboard lock plate has six captive nuts and twin canvas bars.
                b.Tube(Hub(1.261f), Hub(1.286f), .374f, .374f, Joint, 20, Steel);
                b.Tube(Hub(1.282f), Hub(1.315f), .362f, .324f, f.Edge, 20, f.Plate);
                b.Tube(Hub(1.311f), Hub(1.326f), .24f, .225f, Steel, 16, Dark);
                b.Tube(Hub(1.325f), Hub(1.352f), .174f, .152f, f.Plate, 12, f.Stripe);
                for (int nut = 0; nut < 6; ++nut)
                {
                    float a = nut * 60 * Mathf.Deg2Rad;
                    Vector3 offset = V(0, .276f * Mathf.Cos(a), .276f * Mathf.Sin(a));
                    b.Tube(Hub(1.314f) + offset, Hub(1.335f) + offset, .032f, .028f, Joint, 6, f.Edge);
                }
                for (int bar = -1; bar <= 1; bar += 2)
                {
                    Vector3 mark = Hub(1.354f) + Vector3.forward * (bar * .039f);
                    Vector3 stroke = V(0, .092f, -.032f), width = Vector3.forward * .017f;
                    b.Quad(mark - stroke - width, mark - stroke + width, mark + stroke + width,
                        mark + stroke - width, f.Badge, Vector3.right * side);
                }

                // Raised lip shielding the point where the belt dives into the plinth.
                b.Hull(Chamfer, x, .766f, .192f, .062f, .164f, .396f, f.Plate, f.Edge, .102f);
                b.Box(x, .826f, .147f, .011f, .265f, .339f, f.Carbon);
                b.Box(x, .839f, .081f, .006f, .284f, .319f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                    b.Box(x + end * .118f, .839f, .018f, .007f, .286f, .317f, Lamp);
                b.Box(x, .766f, .137f, .026f, .396f, .403f, Warning);
            }
        }
    }
}
