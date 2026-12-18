using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Brine Seer
        static void XebyllBrineSeerDetails(Forge b, Finish f)
        {
            // Paired listening loops carry the downward-facing receivers ahead of the wings.
            Alloy nacre = FieldBronze;
            Alloy brine = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 inner = At(.566f, .042f, .117f);
                Vector3 outer = At(1.294f, .061f, -.121f);
                Vector3 bow = At(1.285f, .31f, .639f);
                Vector3 receiver = At(.894f, .1f, .634f);
                b.Rib(inner, At(.457f, .185f, .586f), receiver, .084f, .06f, f, f.Stripe, blunt: .57f);
                b.Rib(outer, bow, receiver, .108f, .073f, f, FieldBronze, blunt: .49f);
                b.Rib(At(.555f, .061f, .154f), At(.606f, .122f, -.151f), At(.462f, .082f, -.275f),
                    .078f, .043f, f, nacre);
                b.Rib(At(1.295f, .072f, -.098f), At(1.159f, .129f, -.227f), At(.81f, .049f, -.269f),
                    .075f, .046f, f, nacre);

                Vector3 dorsal = Vector3.ProjectOnPlane(Vector3.up, receiver - outer).normalized;
                Vector3 crest = outer + dorsal * (.073f * .72f);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f, u = 1 - t;
                    float radius = (.72f + 2.18f * t) * u * (1 - .48f * t) + .49f * t * t;
                    Vector3 next = u * u * outer + 2 * u * t * bow + t * t * receiver + dorsal * (.073f * radius);
                    b.Tube(crest, next, .024f - .0015f * i, .0225f - .0015f * i, i == 3 ? f.Stripe : nacre);
                    crest = next;
                }

                b.Shell(receiver.x, f.Carbon, nacre, .94f,
                    (.019f, .643f, .084f, .105f), (.074f, .637f, .145f, .162f),
                    (.129f, .631f, .145f, .176f), (.163f, .62f, .103f, .144f));
                b.Shell(receiver.x, Glass, brine, 1f,
                    (.153f, .619f, .087f, .135f), (.19f, .614f, .082f, .114f),
                    (.215f, .594f, .056f, .072f), (.222f, .59f, .026f, .045f));
                b.Tube(At(.894f, .213f, .615f), At(.894f, .227f, .553f), .016f, .009f, FieldTrim, 7, Lamp);
                b.Tube(At(.894f, .033f, .645f), At(.894f, -.009f, .666f), .087f, .075f, FieldBronze, 12, Glass);
                b.Tube(At(.894f, .003f, .66f), At(.894f, -.023f, .673f), .064f, .051f, FieldGlass, 12, brine);
            }
        }

        // Ember Kite
        static void XebyllEmberKiteDetails(Forge b, Finish f)
        {
            // Forked winglets shield the outward-facing thermal eyes beyond the ailerons.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 eye = At(1.405f, .102f, .123f);
                b.Rib(At(.748f, .04f, .197f), At(1.143f, .124f, .346f), eye,
                    .09f, .055f, f, f.Badge, blunt: .78f);
                b.Rib(eye, At(1.686f, .144f, -.022f), At(1.553f, .307f, -.402f),
                    .113f, .055f, f, f.Badge);
                b.Rib(At(1.395f, .106f, .056f), At(1.478f, .205f, -.092f), At(1.39f, .22f, -.284f),
                    .066f, .036f, f, f.Stripe);
                b.Loft(eye.x, f.Carbon, FieldBronze, .98f,
                    (-.074f, .111f, .028f, .026f), (.039f, .106f, .089f, .068f),
                    (.13f, .103f, .109f, .091f), (.181f, .094f, .055f, .05f));

                Vector3 Lens(float depth) => eye + At(.493f, -.19f, .849f) * depth;
                b.Tube(Lens(.026f), Lens(.093f), .092f, .082f, f.Badge, 12, f.Carbon);
                b.Tube(Lens(.089f), Lens(.115f), .071f, .059f, Glass, 12, FieldGlass);
                b.Tube(Lens(.113f), Lens(.126f), .03f, .022f, FieldGlass, 10, f.Core);
            }
        }

        // Ash Moth
        static void XebyllAshMothDetails(Forge b, Finish f)
        {
            // Six swept optical vanes branch from each feeler, with a larger lens at the tip.
            Alloy nacre = FieldBronze;
            Alloy iris = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 root = At(.125f, .069f, .403f);
                Vector3 arch = At(.148f, .263f, .866f);
                Vector3 tip = At(.405f, .155f, 1.107f);
                b.Rib(At(.15f, .079f, .448f), At(.466f, .118f, .433f), At(.767f, .047f, .096f),
                    .118f, .058f, f, f.Stripe, blunt: .45f);
                b.Rib(root, arch, tip, .076f, .059f, f, FieldGlass, blunt: .357f);
                Vector3 previous = At(.124f, .111f, .399f);
                for (int i = 0; i < 6; i++)
                {
                    float t = (i + 1) / 6f, u = 1 - t;
                    Vector3 fork = root * (u * u) + arch * (2 * t * u) + tip * (t * t);
                    float radius = (.72f + 2.18f * t) * u * (1 - .48f * t) + .357f * t * t;
                    Vector3 crest = fork + At(-.002f, .059f, -.006f) * radius;
                    b.Tube(previous, crest, .015f - .001f * i, .014f - .001f * i, i == 3 ? f.Stripe : nacre);
                    previous = crest;

                    Vector3 end = At(.81f - .0105f * i * i, .09f + .014f * i, .188f + .157f * i);
                    Vector3 bow = (fork + end) * .5f + V(0, .042f - .007f * i, .146f - .02f * i);
                    float depth = .042f - .0034f * i;
                    b.Rib(fork, bow, end, .088f - .008f * i, depth, f, i == 3 ? f.Stripe : nacre, blunt: .26f);
                    Vector3 vein = (fork + 4 * bow + 4 * end) / 9 + Vector3.up * (depth * .60f);
                    b.Tube(vein, end + Vector3.up * (.25f * depth), .014f, .009f, FieldGlass, 7);
                    Vector3 axis = At(.58f, .77f, .26f);
                    b.Tube(end - axis * .017f, end + axis * .015f, .024f, .021f, FieldBronze, 9, Glass);
                    b.Tube(end + axis * .014f, end + axis * .022f, .015f, .01f, iris, 9, FieldTrim);
                }
                b.Loft(tip.x, Joint, nacre, 1f,
                    (1.052f, .167f, .019f, .021f), (1.095f, .158f, .05f, .042f),
                    (1.131f, .151f, .046f, .037f), (1.157f, .15f, .019f, .019f));
                b.Shell(tip.x, Glass, iris, 1f, (.171f, 1.11f, .041f, .045f),
                    (.198f, 1.11f, .037f, .04f), (.212f, 1.11f, .021f, .023f));
                b.Tube(At(.405f, .21f, 1.11f), At(.405f, .217f, 1.11f), .014f, .011f, Glass, 8, Hot);
            }
        }

        // Whelk
        static void XebyllWhelkDetails(Forge b, Finish f)
        {
            // Three nacre collars cradle the pollen chambers above the belly vents.
            Alloy nacre = FieldBronze;
            Alloy pollen = Steel;
            for (int i = 0; i < 3; i++)
            {
                float z = -.012f - i * .317f;
                float rim = i == 0 ? .195f : i == 1 ? .219f : .173f;
                float width = i == 0 ? .209f : i == 1 ? .234f : .181f;
                b.Shell(0, f.Carbon, nacre, 1f,
                    (.066f, z, width * .72f, .121f), (rim - .046f, z, width, .156f),
                    (rim - .015f, z, width * .95f, .145f), (rim, z, width * .84f, .13f));
                b.Shell(0, FieldGlass, pollen, 1f,
                    (rim - .009f, z, width * .76f, .119f), (rim + .035f, z, width * .71f, .107f),
                    (rim + .074f, z - .019f, width * .42f, .068f), (rim + .086f, z - .037f, .031f, .029f));
                b.Rib(V(-width * .94f, rim - .034f, z), V(0, rim + .197f, z + .137f),
                    V(width * .94f, rim - .034f, z), .042f, .026f, f, i == 1 ? f.Stripe : nacre, blunt: .72f);
                b.Tube(V(0, rim + .067f, z - .038f), V(0, rim + .094f, z - .047f),
                    .034f, .019f, FieldTrim, 8, Hot);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.159f, .11f, .421f), At(.501f, .121f, .487f), At(.977f, .065f, .022f),
                    .164f, .058f, f, f.Stripe, blunt: .21f);
                b.Rib(At(.141f, .108f, .535f), At(.523f, .181f, .709f), At(.934f, .052f, .125f),
                    .154f, .072f, f, nacre, blunt: .19f);
                b.Rib(At(.134f, .124f, -.64f), At(.166f, .24f, -.913f), At(.026f, .082f, -1.149f),
                    .059f, .043f, f, nacre, blunt: .24f);
            }
        }

        // Pitch Comet
        static void XebyllPitchCometDetails(Forge b, Finish f)
        {
            // Each pitch sac sits under three arched ribs. The rear collar grows into a swept stabilizer.
            Alloy nacre = FieldBronze;
            Alloy pitch = Joint;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float center = side * .139f;
                b.Loft(center, f.Carbon, FieldBronze, .68f,
                    (-.895f, .079f, .036f, .032f), (-.61f, .134f, .114f, .064f),
                    (-.336f, .135f, .133f, .077f), (.031f, .137f, .125f, .075f),
                    (.19f, .133f, .044f, .029f));
                b.Loft(center, Glass, pitch, 1f,
                    (-.687f, .163f, .042f, .027f), (-.49f, .193f, .094f, .079f),
                    (-.331f, .198f, .105f, .096f), (-.074f, .198f, .105f, .096f),
                    (.041f, .19f, .083f, .075f), (.139f, .154f, .046f, .039f));
                Vector3 vein = At(.139f, .19f, -.687f);
                foreach (var next in new[] { At(.139f, .272f, -.49f), At(.139f, .294f, -.331f),
                    At(.139f, .294f, -.074f), At(.139f, .265f, .041f), At(.139f, .193f, .139f) })
                {
                    b.Tube(vein, next, .009f, .009f, FieldTrim.Shade(1.26f), 6);
                    vein = next;
                }
                for (int row = -1; row <= 1; row++)
                {
                    float z = -.215f + row * .196f;
                    b.Rib(At(.257f, .171f, z + .065f), At(.139f, .444f - row * row * .036f, z),
                        At(.021f, .177f, z - .041f), .046f, .038f, f, row == 0 ? f.Stripe : nacre, blunt: .68f);
                    Vector3 stud = At(.264f, .211f, z + .057f);
                    b.Tube(stud - Vector3.up * .052f, stud, .027f, .019f, FieldBronze, 8, row == 0 ? Hot : FieldGlass);
                }

                var fin = new[]
                {
                    (lead: At(.133f, .164f, -.484f), aft: At(.133f, .089f, -.891f), radius: .045f),
                    (lead: At(.219f, .297f, -.67f), aft: At(.219f, .215f, -.946f), radius: .035f),
                    (lead: At(.36f, .399f, -.91f), aft: At(.36f, .335f, -1.039f), radius: .024f),
                    (lead: At(.421f, .416f, -1.009f), aft: At(.421f, .366f, -1.105f), radius: .018f),
                    (lead: At(.539f, .418f, -1.218f), aft: At(.539f, .402f, -1.261f), radius: .009f)
                };
                Vector3 inward = V(-side, 1, 0).normalized;
                for (int i = 0; i < fin.Length - 1; i++)
                {
                    var a = fin[i];
                    var c = fin[i + 1];
                    Alloy membrane = i == 2 ? f.Stripe : i == 3 ? FieldGlass : f.Plate;
                    Vector3 u = inward * (.48f * a.radius), v = inward * (.48f * c.radius);
                    b.Quad(a.lead + u, c.lead + v, c.aft + v, a.aft + u, membrane, inward);
                    b.Quad(a.lead - u, c.lead - v, c.aft - v, a.aft - u, membrane, -inward);
                    b.Quad(a.lead + u, c.lead + v, c.lead - v, a.lead - u, nacre, Vector3.forward);
                    b.Quad(a.aft + u, c.aft + v, c.aft - v, a.aft - u, f.Carbon, Vector3.back);
                    b.Tube(a.lead, c.lead, a.radius, c.radius, i == 2 ? nacre : FieldBronze, 8);
                    if (i == fin.Length - 2)
                        b.Quad(c.lead + v, c.aft + v, c.aft - v, c.lead - v, FieldBronze, Vector3.right * side);
                }
                b.Tube(fin[4].lead, fin[4].aft, .011f, .008f, nacre, 7, Hot);
            }
        }

        // Kiln Swift
        static void XebyllKilnSwiftDetails(Forge b, Finish f)
        {
            // Splitter plates run aft from the intake lips into the engine roots.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .211f;
                b.Loft(x, f.Plate, f.Edge, .284f, (-.287f, .011f, .165f, .084f),
                    (.294f, .006f, .121f, .081f), (.584f, -.022f, .075f, .054f));
                b.Box(x, .584f, .059f, .007f, -.064f, .015f, Dark);
                b.Box(x - s * .053f, .573f, .005f, .049f, -.067f, .026f, Steel);
                b.Tube(V(s * .127f, -.038f, .749f), V(s * .155f, -.044f, .764f), .023f, .017f, Steel, 8, Glass);
            }
        }

        // Ember Wren
        static void XebyllEmberWrenDetails(Forge b, Finish f)
        {
            // Eyespot filters between the lift ducts feed the ribbed salvage bladder.
            Alloy nacre = FieldBronze;
            Alloy sap = Steel;
            b.Loft(0, f.Carbon, FieldBronze, .86f,
                (-1.056f, .079f, .058f, .041f), (-.72f, .115f, .194f, .079f),
                (-.419f, .124f, .264f, .096f), (-.128f, .127f, .249f, .081f),
                (.136f, .115f, .119f, .048f));
            b.Loft(0, Glass, sap, 1f,
                (-.951f, .122f, .023f, .017f), (-.679f, .164f, .136f, .086f),
                (-.474f, .182f, .188f, .129f), (-.277f, .182f, .181f, .127f),
                (-.096f, .173f, .149f, .082f), (.091f, .14f, .043f, .022f));
            Vector3 vein = V(0, .139f, -.951f);
            foreach (Vector3 next in new[] { V(0, .25f, -.679f), V(0, .311f, -.474f),
                V(0, .309f, -.277f), V(0, .255f, -.096f), V(0, .162f, .091f) })
            {
                b.Tube(vein, next, .011f, .009f, FieldTrim, 6);
                vein = next;
            }
            for (int i = -1; i <= 1; i++)
            {
                float z = -.334f + i * .186f;
                float span = .238f - i * i * .023f;
                b.Rib(V(-span, .15f, z), V(0, .476f - i * i * .057f, z - .134f),
                    V(span, .15f, z), .053f, .031f, f, i == 0 ? f.Stripe : nacre, blunt: .72f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * side, y, z);
                float x = .411f * side;
                b.Shell(x, f.Carbon, f.Plate, 1f,
                    (-.039f, -.038f, .164f, .112f), (.041f, -.019f, .274f, .194f),
                    (.104f, .002f, .252f, .185f), (.141f, .016f, .181f, .14f));
                b.Rib(At(.187f, .109f, .166f), At(.473f, .186f, .254f), At(.668f, .061f, -.049f),
                    .067f, .044f, f, nacre, blunt: .29f);
                b.Shell(x, FieldBronze, nacre, 1f, (.123f, .016f, .153f, .117f),
                    (.153f, .016f, .169f, .125f), (.174f, .016f, .144f, .102f));
                b.Shell(x, Glass, sap, 1f, (.168f, .016f, .133f, .092f),
                    (.198f, .016f, .115f, .076f), (.221f, .016f, .069f, .045f));
                b.Tube(At(.427f, .214f, .02f), At(.427f, .231f, .02f), .037f, .029f, Glass, 10, Hot);
                b.Rib(At(.407f, .096f, -.108f), At(.298f, .162f, -.256f), At(.177f, .195f, -.35f),
                    .071f, .055f, f, FieldTrim, blunt: .62f);
            }
        }

        // Sun Ash
        static void XebyllSunAshDetails(Forge b, Finish f)
        {
            // Swept intake vanes feed a pair of slit-shaped glands at the wing roots.
            Alloy amber = Steel;
            Alloy acid = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                var vane = new[]
                {
                    (lip: At(.129f, .033f, .849f), baseEdge: At(.129f, .031f, .597f), r: .029f),
                    (lip: At(.428f, .131f, .659f), baseEdge: At(.428f, .041f, .137f), r: .041f),
                    (lip: At(.735f, .193f, .237f), baseEdge: At(.735f, .047f, -.267f), r: .031f),
                    (lip: At(.986f, .211f, -.239f), baseEdge: At(.986f, .059f, -.601f), r: .022f),
                    (lip: At(1.097f, .207f, -.511f), baseEdge: At(1.097f, .073f, -.785f), r: .016f),
                    (lip: At(1.259f, .174f, -.862f), baseEdge: At(1.259f, .161f, -.903f), r: .007f)
                };
                for (int i = 0; i < vane.Length; i++)
                {
                    var a = vane[i];
                    Vector3 u = Vector3.up * (a.r * .57f);
                    if (i == 0 || i == vane.Length - 1)
                        b.Quad(a.lip + u, a.baseEdge + u, a.baseEdge - u, a.lip - u, FieldBronze,
                            Vector3.right * (i == 0 ? -side : side));
                    if (i == vane.Length - 1) break;
                    var c = vane[i + 1];
                    Vector3 v = Vector3.up * (c.r * .57f);
                    Alloy surface = i == 3 ? f.Stripe : i == 4 ? f.Carbon : f.Plate.Shade(1.16f);
                    b.Quad(a.lip + u, c.lip + v, c.baseEdge + v, a.baseEdge + u, surface, Vector3.up);
                    b.Quad(a.lip - u, c.lip - v, c.baseEdge - v, a.baseEdge - u, f.Carbon, Vector3.down);
                    b.Quad(a.lip + u, c.lip + v, c.lip - v, a.lip - u, FieldBronze, Vector3.forward);
                    b.Quad(a.baseEdge + u, c.baseEdge + v, c.baseEdge - v, a.baseEdge - u, FieldBronze, Vector3.back);
                    b.Tube(a.lip, c.lip, a.r, c.r, i == 3 ? FieldBronze : amber, 8, i == 4 ? Hot : amber);
                }

                float glandX = side * .518f;
                b.Loft(glandX, f.Carbon, FieldBronze, .86f,
                    (-.674f, .044f, .024f, .02f), (-.369f, .065f, .107f, .049f),
                    (-.144f, .069f, .142f, .063f), (.057f, .076f, .109f, .052f), (.287f, .094f, .03f, .036f));
                b.Loft(glandX, Glass, acid, 1f,
                    (-.538f, .084f, .011f, .009f), (-.307f, .117f, .063f, .033f),
                    (-.137f, .124f, .084f, .049f), (.052f, .122f, .052f, .024f), (.174f, .112f, .012f, .011f));
                for (int edge = -1; edge <= 1; edge += 2)
                    b.Rib(At(.518f + edge * .042f, .107f, .173f), At(.518f + edge * .197f, .176f, -.13f),
                        At(.518f + edge * .014f, .068f, -.599f), .04f, .032f, f, f.Badge, blunt: .25f);
                b.Shell(glandX, FieldGlass, Glass, .95f, (.146f, -.136f, .045f, .143f),
                    (.17f, -.136f, .033f, .112f), (.181f, -.136f, .022f, .087f));
                b.Tube(At(.518f, .181f, -.072f), At(.518f, .181f, -.195f), .013f, .006f, Hot, 7);
                for (int i = 0; i < 3; i++)
                    b.Rib(At(.619f + i * .012f, .083f, -.069f - i * .088f),
                        At(.757f + i * .046f, .186f, -.118f - i * .099f),
                        At(.888f + i * .039f, .067f, -.421f - i * .102f), .033f, .021f, f, i == 0 ? amber : FieldBronze);
            }
        }

        // Pumice Finch
        static void XebyllPumiceFinchDetails(Forge b, Finish f)
        {
            // Forked guards cradle the forward eyes on the fixed rims of the lift fans.
            Alloy nacre = FieldBronze;
            Alloy venom = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 root = At(.131f, .091f, .363f);
                Vector3 bow = At(.402f, .253f, .818f);
                Vector3 eye = At(.887f, .099f, .443f);
                b.Rib(root, bow, eye, .103f, .071f, f, nacre, blunt: .54f);
                b.Rib(At(.204f, .058f, .182f), At(.487f, .122f, .472f), eye,
                    .053f, .036f, f, f.Stripe, blunt: .56f);
                b.Rib(eye, At(1.398f, .205f, .47f), At(1.329f, .094f, -.08f),
                    .074f, .053f, f, nacre, blunt: .29f);
                Vector3 vein = root + Vector3.up * .051f;
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f, u = 1 - t;
                    float radius = (.72f + 2.18f * t) * u * (1 - .48f * t) + .54f * t * t;
                    Vector3 next = root * (u * u) + bow * (2 * u * t) + eye * (t * t) + Vector3.up * (.071f * radius);
                    b.Tube(vein, next, .019f - .001f * i, .018f - .001f * i, i == 4 ? f.Stripe : FieldGlass, 7);
                    vein = next;
                }
                Vector3 axis = At(.087f, .777f, .624f);
                b.Tube(eye - axis * .062f, eye + axis * .046f, .076f, .119f, FieldBronze, 14);
                b.Tube(eye + axis * .044f, eye + axis * .079f, .121f, .098f, nacre, 14, Glass);
                b.Tube(eye + axis * .078f, eye + axis * .104f, .083f, .059f, FieldGlass, 14, venom);
                b.Tube(eye + axis * .103f, eye + axis * .115f, .038f, .022f, Glass, 10, Hot);
            }
            b.Loft(0, Glass, venom, .97f,
                (-.663f, .088f, .041f, .031f), (-.459f, .135f, .135f, .079f),
                (-.232f, .146f, .163f, .099f), (-.044f, .143f, .15f, .084f), (.148f, .106f, .061f, .031f));
            for (int i = -1; i <= 1; i++)
            {
                float z = -.189f + .196f * i, width = .185f - .017f * i * i;
                b.Rib(V(-width, .078f, z), V(0, .431f - .049f * i * i, z - .102f), V(width, .078f, z),
                    .067f, .041f, f, i == 0 ? f.Stripe : nacre, blunt: .71f);
            }
        }

        // Brine Moth
        static void XebyllBrineMothDetails(Forge b, Finish f)
        {
            // The salt filters form paired eyespots at the wing bends, feeding one ribbed cyst chamber.
            Alloy nacre = FieldBronze;
            Alloy brine = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float span, float height, float chord) => V(side * span, height, chord);
                float x = side * .87f;
                b.Loft(x, f.Carbon, f.Plate, .88f,
                    (-.341f, -.071f, .027f, .019f), (-.184f, -.056f, .144f, .081f),
                    (.062f, -.024f, .242f, .118f), (.275f, -.036f, .207f, .094f),
                    (.431f, -.056f, .127f, .063f), (.515f, -.072f, .032f, .023f));
                b.Rib(At(.458f, .048f, .149f), At(.613f, .108f, .528f), At(.875f, -.07f, .518f),
                    .103f, .071f, f, nacre, blunt: .32f);
                b.Rib(At(1.303f, .02f, .032f), At(1.106f, .078f, .491f), At(.865f, -.068f, .52f),
                    .112f, .073f, f, f.Stripe, blunt: .31f);
                b.Shell(x, f.Carbon, nacre, 1f,
                    (-.03f, .063f, .21f, .231f), (.057f, .063f, .206f, .229f),
                    (.101f, .063f, .181f, .209f), (.111f, .063f, .147f, .17f));
                b.Shell(x, Glass, brine, 1f,
                    (.096f, .063f, .149f, .176f), (.126f, .063f, .132f, .154f),
                    (.159f, .063f, .097f, .119f), (.171f, .063f, .061f, .079f));
                b.Shell(x, FieldGlass, Glass, .95f, (.151f, .04f, .075f, .093f),
                    (.174f, .04f, .067f, .081f), (.184f, .04f, .046f, .06f));
                b.Tube(At(.897f, .168f, .069f), At(.897f, .191f, .069f), .027f, .018f, nacre, 10, Hot);
                for (int i = 0; i < 2; i++)
                {
                    float z = -.024f - .104f * i;
                    b.Rib(At(1.046f - .055f * i, .019f, z), At(1.175f, .086f, z - .052f),
                        At(1.262f - .082f * i, .007f - .019f * i, z - .16f), .051f, .032f, f, nacre);
                    b.Rib(At(.694f + .055f * i, .019f, z), At(.587f, .067f, z - .043f),
                        At(.511f + .065f * i, -.043f - .015f * i, z - .18f), .051f, .032f, f, nacre);
                }
            }
            b.Loft(0, f.Carbon, FieldGlass, .93f,
                (-.829f, .09f, .045f, .032f), (-.577f, .137f, .152f, .087f),
                (-.33f, .152f, .184f, .111f), (-.084f, .15f, .151f, .089f),
                (.138f, .14f, .046f, .029f));
            for (int i = -1; i <= 1; i++)
            {
                float z = -.33f + .186f * i;
                float y = .438f + .006f * i - .042f * i * i;
                b.Rib(V(-.183f, .117f, z), V(0, y, z - .08f), V(.183f, .117f, z),
                    .05f, .031f, f, i == 0 ? f.Stripe : nacre, blunt: .67f);
            }
        }

        // Nacre Kite
        static void XebyllNacreKiteDetails(Forge b, Finish f)
        {
            // Swept, scalloped forewings hold the two sonar membranes clear of the belly launcher.
            Alloy nacre = FieldBronze;
            Alloy tide = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.049f, .028f, .918f), At(.64f, .182f, .986f), At(.855f, .021f, .359f),
                    .177f, .068f, f, nacre, blunt: .175f);
                b.Rib(At(.087f, .042f, .736f), At(.47f, .128f, .775f), At(.591f, .023f, .386f),
                    .152f, .053f, f, f.Stripe, blunt: .19f);

                float receiverX = side * .41f;
                b.Shell(receiverX, f.Carbon, nacre, 1f,
                    (-.046f, .91f, .083f, .096f), (.041f, .89f, .136f, .171f),
                    (.136f, .873f, .129f, .178f), (.178f, .871f, .106f, .142f));
                b.Shell(receiverX, Glass, tide, 1f,
                    (.17f, .871f, .094f, .13f), (.192f, .866f, .089f, .119f),
                    (.222f, .843f, .052f, .072f), (.23f, .837f, .022f, .037f));
                b.Tube(At(.41f, .224f, .863f), At(.41f, .233f, .815f), .015f, .009f, FieldTrim, 7, Hot);
                b.Tube(At(.41f, -.024f, .91f), At(.41f, -.071f, .921f), .088f, .079f, FieldBronze, 12, Glass);
                b.Tube(At(.41f, -.065f, .92f), At(.41f, -.082f, .924f), .065f, .051f, FieldGlass, 12, tide);

                b.Tube(At(.484f, .155f, .821f), At(.551f, .163f, .812f), .027f, .023f, nacre);
                b.Tube(At(.551f, .163f, .812f), At(.67f, .143f, .7f), .023f, .018f, f.Stripe);
                b.Tube(At(.67f, .143f, .7f), At(.773f, .096f, .55f), .018f, .013f, nacre);
                b.Tube(At(.773f, .096f, .55f), At(.855f, .032f, .359f), .013f, .006f, FieldTrim, 6);
            }
        }

        // Kelpwing
        static void XebyllKelpwingDetails(Forge b, Finish f)
        {
            // Paired hindwings brace the fan ducts and steady the suspended load.
            Alloy nacre = FieldBronze;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.213f, .1f, -.48f), At(.415f, .163f, -.693f), At(.572f, .041f, -1.219f),
                    .15f, .055f, f, nacre, blunt: .16f);
                b.Rib(At(.21f, .139f, -.175f), At(.49f, .25f, -.631f), At(.93f, .087f, -1.12f),
                    .249f, .074f, f, f.Stripe, blunt: .19f);
                b.Rib(At(.244f, .13f, -.278f), At(.463f, .225f, -.431f), At(.588f, .08f, -.316f),
                    .087f, .055f, f, nacre, blunt: .55f);

                Vector3 crest = At(.414f, .244f, -.483f);
                Vector3 eye = At(.596f, .222f, -.722f);
                Vector3 axis = At(.103f, .989f, -.105f);
                b.Tube(At(.207f, .211f, -.174f), crest, .022f, .014f, nacre, 7);
                b.Tube(crest, eye, .014f, .006f, FieldTrim, 7);
                b.Tube(eye - axis * .052f, eye + axis * .003f, .12f, .124f, f.Carbon, 14, nacre);
                b.Tube(eye + axis * .002f, eye + axis * .018f, .101f, .089f, FieldBronze, 14, FieldGlass);
                b.Tube(eye + axis * .017f, eye + axis * .03f, .048f, .039f, Glass, 10, Glass);
                b.Tube(eye + axis * .029f, eye + axis * .036f, .021f, .015f, FieldGlass, 8, f.Core);
            }
        }

        // Soot Whale
        static void XebyllSootWhaleDetails(Design design, Spec d, Forge b, Finish f)
        {
            // Each sling bay has a pair of load-bearing ribs and a glazed valve on the spine.
            Alloy nacre = FieldBronze;
            float ValveHeight(int i) => .367f - .011f * i * i - .006f * i;
            b.Loft(0, f.Carbon, FieldBronze.Shade(.74f), .78f,
                (-1.244f, .13f, .033f, .041f), (-.93f, ValveHeight(-2) - .125f, .142f, .125f),
                (-.67f, ValveHeight(-1) - .147f, .16f, .147f), (-.41f, ValveHeight(0) - .15f, .169f, .15f),
                (-.15f, ValveHeight(1) - .143f, .158f, .143f), (.11f, ValveHeight(2) - .116f, .14f, .116f),
                (.223f, .175f, .064f, .042f));
            for (int i = -2; i <= 2; i++)
            {
                float bay = i * design.Length * 1.137f / d.Capacity;
                float z = -.41f + i * .26f, y = ValveHeight(i);
                for (int s = -1; s <= 1; s += 2)
                    b.Rib(V(s * .318f, -.068f, bay), V(s * (.654f - .019f * i * i), y + .112f, bay - .115f),
                        V(s * .076f, y - .046f, z), .138f, .082f, f, i == 1 ? f.Stripe : nacre,
                        V(s, .78f, 0), .37f);
                b.Shell(0, Joint, FieldGlass, .89f, (y - .067f, z, .101f, .113f),
                    (y + .005f, z, .083f, .102f), (y + .026f, z, .059f, .084f));
                b.Tube(V(0, y + .026f, z + .058f), V(0, y + .026f, z - .056f), .013f, .004f, FieldTrim, 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .159f, .038f, 1.406f), V(s * .487f, .145f, 1.236f),
                    V(s * .319f, .019f, .887f), .105f, .083f, f, nacre, blunt: .29f);
                Vector3 lens = V(s * .304f, .048f, 1.286f);
                Vector3 axis = V(s * .72f, -.18f, .67f);
                b.Tube(lens - axis * .051f, lens + axis * .074f, .093f, .071f, FieldBronze, 12, Joint);
                b.Tube(lens + axis * .072f, lens + axis * .089f, .057f, .047f, Glass, 12, FieldGlass);
                b.Tube(lens + axis * .088f, lens + axis * .096f, .019f, .013f, nacre, 8, Hot);
            }
        }
    }
}
