using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Furnace Coil
        static void XebyllFurnaceCoilDetails(Design design, Forge b, Finish f)
        {
            // A chambered furnace balances the offset rocket tower. The tall inner turns
            // sit behind the main battery, and the lip slopes down under the barrel sweep.
            const float cx = -.232f, cz = -1.114f;
            float aspect = design.Profile.x / design.Profile.z;
            Vector3 Polar(float angle, float radius, float height) =>
                V(cx + radius * Mathf.Cos(angle), height, cz + aspect * radius * Mathf.Sin(angle));
            Alloy enamel = FieldBronze;
            Alloy ember = Steel;
            b.Shell(cx, f.Carbon, f.Plate, .856f,
                (.549f, -1.071f, .336f, .317f), (.776f, cz, .446f, .357f),
                (.928f, cz, .434f, .348f), (1.019f, cz, .375f, .301f));
            b.Shell(cx, FieldBronze, Dark, 1,
                (.983f, cz, .408f, .408f * aspect), (1.033f, cz, .377f, .377f * aspect),
                (1.048f, cz, .353f, .353f * aspect));
            b.Shell(cx, ember, ember, 1,
                (.864f, cz, .455f, .455f * aspect), (.889f, cz, .45f, .45f * aspect));
            for (int i = 0; i < 11; ++i)
            {
                float a = i * (Mathf.PI * 2 / 11);
                b.Rib(Polar(a, .399f, .699f), Polar(a + .16f, .612f, .967f),
                    Polar(a + .32f, .348f, 1.061f), .091f, .059f, f,
                    i == 4 || i == 5 ? f.Stripe : enamel, V(Mathf.Cos(a), .32f, Mathf.Sin(a)), .45f);
            }

            // Sweep a tapered channel as a continuous strip. The bridge pieces cross
            // the amber throat at widening intervals as the spiral unrolls.
            const int segments = 26;
            Vector3 Coil(int i, int side, bool lip)
            {
                float t = (float)i / segments;
                float radius = .069f + .215f * t;
                float width = lip ? .02f + .009f * t : .044f + .009f * t;
                return Polar(i * Mathf.PI / 8, radius + side * width, lip ? 1.175f - .076f * t : 1.032f);
            }
            for (int i = 0; i < segments; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 8;
                Vector3 outward = V(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int s = -1; s <= 1; s += 2)
                    b.Quad(Coil(i, s, false), Coil(i + 1, s, false), Coil(i + 1, s, true), Coil(i, s, true),
                        s > 0 ? FieldBronze.Shade(1.49f) : f.Carbon, s * outward);
                b.Quad(Coil(i, -1, true), Coil(i, 1, true), Coil(i + 1, 1, true), Coil(i + 1, -1, true),
                    i % 6 == 5 ? Joint : i < 9 ? Hot : ember, Vector3.up);
            }
            b.Quad(Coil(0, -1, false), Coil(0, 1, false), Coil(0, 1, true), Coil(0, -1, true),
                FieldBronze, Vector3.back);
            b.Quad(Coil(segments, -1, false), Coil(segments, 1, false), Coil(segments, 1, true), Coil(segments, -1, true),
                enamel, V(1, 0, -1));
            b.Shell(cx, Joint, enamel, 1, (1.039f, cz, .068f, .055f), (1.191f, cz, .057f, .046f));
            b.Hull(Circle12, cx, cz, .04f, .032f, 1.188f, 1.204f, FieldBronze, Hot);

            // The outer lips of the cell guards turn back over the track shoulders,
            // leaving the glass and the service decks outside them exposed.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float z = i * .407f;
                    float y = .778f - .019f * i * i;
                    b.Rib(V(s * .867f, y - .069f, z + .155f), V(s * 1.015f, y + .247f, z + .015f),
                        V(s * .927f, y + .063f, z - .213f), .062f, .065f, f, i == 1 ? f.Stripe : enamel,
                        V(s * .35f, 1, 0), .37f);
                    b.Tube(V(s * .858f, y - .038f, z + .143f), V(s * .918f, y + .063f, z + .079f),
                        .047f, .035f, FieldBronze, 8, i == 2 ? Hot : FieldGlass);
                }
            }

            // Four overlapping pairs of breastplates protect the feed to the bow.
            b.Loft(0, f.Carbon, Dark, .58f, (.596f, .729f, .459f, .065f),
                (.829f, .718f, .518f, .071f), (1.112f, .681f, .43f, .058f), (1.26f, .621f, .237f, .033f));
            for (int i = 0; i < 4; ++i)
            {
                float z = .746f + .134f * i;
                float y = .837f - .03f * i;
                float reach = .538f - .017f * i;
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(V(.068f * s, y - .013f, z + .052f), V(.394f * s, y - .026f, z - .019f),
                        .024f, .012f, ember);
                    b.Rib(V(.02f * s, y - .023f, z), V(.331f * s, y + .083f, z - .019f),
                        V(reach * s, y - .079f, z - .128f), .07f, .056f, f, i == 0 ? f.Stripe : enamel,
                        Vector3.up, .54f);
                }
            }
            b.Loft(0, FieldBronze, f.Plate, .763f, (.622f, .788f, .095f, .071f),
                (.795f, .798f, .084f, .087f), (1.094f, .743f, .064f, .055f), (1.273f, .631f, .036f, .048f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(.25f * s, .603f, .157f, .013f, .826f, .893f, FieldBronze);
                b.Box(.25f * s, .616f, .141f, .008f, .844f, .877f, FieldGlass);
                for (int i = -1; i <= 1; ++i)
                    b.Box((.25f + i * .073f) * s, .621f, .009f, .01f, .829f, .89f, i == 0 ? enamel : Joint);
            }
        }

        // Sere Regent
        static void XebyllSereRegentDetails(Forge b, Finish f)
        {
            // Sloped armored brow and a binocular observation head.
            VisionBlocks(b, f, V(0, 2.188f, .289f), .187f);
            b.Hull(Chamfer, 0, .109f, .166f, .111f, 2.137f, 2.252f, f.Plate, FieldBronze);
            SightHead(b, f, V(.051f, 2.248f, .091f), .173f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .654f * s;
                EquipmentRack(b, f, x, -.105f, 2.184f, .136f, .211f);
                b.Tube(V(x, 2.13f, .067f), V(x, 2.11f, .292f), .088f, .075f, f.Plate, 10, Dark);
                b.Tube(V(x, 2.11f, .29f), V(x, 2.11f, .301f), .048f, .044f, Steel, 10, Glass);
            }
            RadioWhip(b, V(.654f, 2.244f, -.256f), .515f);
        }

        // Scoriac Crown
        static void XebyllScoriacCrownDetails(Design design, Spec d, Forge b, Finish f)
        {
            // The six ducts wear overlapping shell lips. The long vanes sweep aft,
            // leaving the inlets open below the revolving sight.
            Alloy ivory = FieldBronze;
            Alloy enamel = FieldBronze;
            float metre = .1f / ScaleOf(d);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Side(float x, float y, float z) => V(s * x, y, z);
                Vector3 outboard = Vector3.right * s;

                // Follow the actual six sections of the shell, including its taper.
                // The enamel seam sits between two pale, mineralized shoulders.
                void Crest(Vector3 root, Vector3 bend, Vector3 tip, float width, float depth)
                {
                    const float blunt = .145f;
                    b.Rib(root, bend, tip, width, depth, f, ivory, blunt: blunt);
                    Vector3 axis = (tip - root).normalized;
                    Vector3 across = Vector3.Cross(Vector3.up, axis).normalized;
                    Vector3 up = Vector3.Cross(axis, across);
                    Vector3 last = default;
                    float previous = 0;
                    for (int k = 1; k <= 6; k++)
                    {
                        float t = k / 6f, u = 1 - t;
                        float r = (.72f + 2.18f * t) * u * (1 - .48f * t) + blunt * t * t;
                        Vector3 top = u * u * root + (2 * u * t) * bend + t * t * tip + up * (r * depth);
                        float radius = width * r * (k == 1 ? .115f : .236f);
                        if (k > 1)
                            b.Tube(last, top, previous, radius, k == 3 ? f.Stripe : enamel, 8);
                        if (k == 2 || k == 3)
                        {
                            for (int flank = -1; flank <= 1; flank += 2)
                            {
                                Vector3 edge = top + r * (.707f * width * flank * across - .293f * depth * up);
                                b.Tube(top, edge, .086f * width, .044f * width, f.Badge, 6);
                            }
                        }
                        last = top;
                        previous = radius;
                    }
                }

                for (int row = -1; row <= 1; row++)
                {
                    float x = row == 0 ? 1.109f : .977f;
                    float z = row * .677f * design.Length;
                    Vector3 Duct(float dx, float y, float dz) => Side(x + dx, y, z + dz);
                    // A deep return on the outer wall and a shorter trailing scale
                    // carry the folded lip back into the bronze ring.
                    b.Rib(Duct(.383f, -.031f, .089f), Duct(.559f, .031f, -.042f),
                        Duct(.404f, .084f, -.406f), .164f, .105f, f, FieldBronze, outboard, .31f);
                    b.Rib(Duct(.258f, .038f, -.265f), Duct(.428f, .136f, -.202f),
                        Duct(.507f, .148f, -.248f), .087f, .072f, f, ivory);
                    Crest(Duct(.31f, .021f, .276f), Duct(.678f, .119f, .164f),
                        Duct(row < 0 ? .374f : .464f, .239f - .052f * row, row < 0 ? -.673f : -.524f),
                        .143f, .145f);
                    // A lacquered tendon protects the feed spar on the inboard side.
                    b.Rib(Side(.337f, .064f, z + .099f), Side(.494f, .192f, z + .046f),
                        Duct(-.358f, .102f, -.033f), .105f, .062f, f, FieldTrim, blunt: .348f);
                    Vector3 socket = Duct(.522f, .062f, .115f);
                    b.Tube(socket, socket + outboard * .095f, .077f, .06f, Joint, 10, ivory);
                    b.Tube(socket + outboard * .094f, socket + outboard * .106f, .045f, .038f, Glass, 10, enamel);
                    b.Tube(socket + outboard * .105f, socket + outboard * .11f, metre, .85f * metre, FieldBronze, 8, f.Core);
                }

                // The front pair shelter the long growth cell. Behind the turntable
                // the plates break into three separate gills beside the nursery.
                Crest(Side(.158f, .018f, 1.325f), Side(.485f, .276f, .865f),
                    Side(.528f, .247f, .121f), .151f, .115f);
                b.Rib(Side(.271f, .021f, 1.148f), Side(.562f, .094f, .803f),
                    Side(.587f, .131f, .333f), .115f, .086f, f, FieldBronze, outboard);
                for (int i = 0; i < 3; i++)
                {
                    float z = .061f - .315f * i;
                    b.Rib(Side(.397f, .091f, z), Side(.565f, .198f, z - .167f),
                        Side(.511f, .239f + .031f * i, z - .484f), .115f, .086f, f, i == 1 ? enamel : ivory);
                }
            }
        }

        // Living Hearth
        static void XebyllLivingHearthDetails(Forge b, Finish f)
        {
            // The three cooling flutes cradle an amber egg above the spinning five-lobed cage.
            Alloy resin = Joint;
            Alloy nectar = Steel;
            b.Shell(0, f.Carbon, FieldBronze, 1,
                (2.086f, 0, .064f, .064f), (2.114f, 0, .16f, .16f),
                (2.196f, 0, .281f, .281f), (2.244f, 0, .271f, .271f));
            b.Tube(V(0, 2.188f, 0), V(0, 2.211f, 0), .282f, .289f, f.Badge, 18);
            b.Shell(0, resin, nectar, 1,
                (2.23f, 0, .238f, .238f), (2.318f, 0, .304f, .304f), (2.419f, 0, .318f, .318f),
                (2.522f, 0, .291f, .291f), (2.627f, 0, .218f, .218f), (2.707f, 0, .116f, .116f),
                (2.746f, 0, .032f, .032f));

            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2 / 3;
                Vector3 radial = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 side = V(radial.z, 0, -radial.x);
                Vector3 Arch(float x, float y, float r) => side * x + Vector3.up * y + radial * r;
                b.Rib(Arch(.118f, 1.713f, 1.082f), Arch(.495f, 2.848f, 1.077f), Arch(.075f, 2.182f, .16f),
                    .183f, .124f, f, f.Stripe, blunt: .37f);
                b.Rib(Arch(.195f, 2.055f, .909f), Arch(.13f, 2.208f, .602f), Arch(.04f, 2.134f, .145f),
                    .087f, .051f, f, FieldBronze, blunt: .48f);
                b.Rib(Arch(.054f, 2.176f, .222f), Arch(.188f, 2.411f, .518f), Arch(-.029f, 2.682f, .138f),
                    .108f, .069f, f, f.Badge, radial);
                b.Rib(Arch(-.152f, 2.176f, .156f), Arch(-.341f, 2.335f, .267f), Arch(-.213f, 2.5f, .19f),
                    .074f, .048f, f, FieldGlass, radial - side);

                Vector3 knot = Arch(.268f, 2.499f, .707f);
                b.Tube(Arch(.114f, 1.758f, 1.12f), Arch(.224f, 2.134f, 1.102f), .013f, .023f, f.Badge);
                b.Tube(Arch(.224f, 2.134f, 1.102f), Arch(.283f, 2.364f, 1.025f), .023f, .021f, f.Badge);
                b.Tube(Arch(.283f, 2.364f, 1.025f), Arch(.298f, 2.484f, .893f), .021f, .016f, f.Badge);
                b.Tube(Arch(.298f, 2.484f, .893f), knot, .016f, .023f, f.Badge);
                b.Tube(knot, Arch(.194f, 2.41f, .469f), .023f, .004f, FieldTrim);
                b.Tube(knot - .063f * Vector3.up, knot + .019f * Vector3.up, .102f, .078f, FieldBronze, 12, f.Carbon);
                b.Tube(knot + .016f * Vector3.up, knot + .047f * Vector3.up, .057f, .041f, FieldGlass, 10, FieldTrim);

                Vector3 ScalePoint(int row, float u, float lift)
                {
                    switch (row)
                    {
                        case 0: return Arch(.013f + .033f * u, .623f, 1.057f + .01f * lift);
                        case 1: return Arch(.03f + .184f * u, .947f, 1.089f + .169f * lift);
                        case 2: return Arch(.067f + .158f * u, 1.342f, 1.12f + .165f * lift);
                        default: return Arch(.119f + .035f * u, 1.735f, 1.09f + .012f * lift);
                    }
                }
                for (int sign = -1; sign <= 1; sign += 2)
                for (int row = 0; row < 3; row++)
                {
                    void Inlay(float inner, float innerLift, float outer, float outerLift, Alloy finish)
                    {
                        b.Quad(ScalePoint(row, sign * inner, innerLift), ScalePoint(row, sign * outer, outerLift),
                            ScalePoint(row + 1, sign * outer, outerLift), ScalePoint(row + 1, sign * inner, innerLift),
                            finish, radial);
                    }
                    Inlay(0, 1, .53f, .87f, FieldGlass);
                    Inlay(.53f, .87f, .625f, .978f, f.Carbon);
                    Inlay(.625f, .978f, .78f, .884f, row == 1 ? f.Stripe : f.Badge);
                    Inlay(.78f, .884f, 1, 0, FieldBronze);
                }
                Vector3 gate = Arch(.067f, 1.342f, 1.285f);
                b.Tube(ScalePoint(0, 0, 1), ScalePoint(1, 0, 1), .005f, .021f, resin);
                b.Tube(ScalePoint(1, 0, 1), gate, .021f, .033f, nectar);
                b.Tube(gate, ScalePoint(3, 0, 1), .027f, .006f, resin);
                b.Tube(gate - .067f * radial, gate + .021f * radial, .102f, .084f, f.Edge, 12, f.Carbon);
                b.Tube(gate + .018f * radial, gate + .057f * radial, .06f, .035f, resin, 10, nectar);
            }
        }

        // Walking Caldera
        static void XebyllWalkingCalderaDetails(Forge b, Finish f)
        {
            // Five shell valves flare aft of the rotating vent cluster. Each has a
            // folded heat shield on the outside and a living gill facing the hot core.
            var nacre = FieldBronze;
            var enamel = FieldBronze;
            var amber = Steel;
            for (int leaf = -2; leaf <= 2; leaf++)
            {
                float a = leaf * 38f * Mathf.Deg2Rad;
                float k = Mathf.Abs(leaf);
                Vector3 radial = V(Mathf.Sin(a), 0, -Mathf.Cos(a));
                Vector3 across = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 At(float radius, float y) => V(0, y, -.308f) + radial * radius;

                Vector3 foot = At(.226f, 2.087f);
                Vector3 throat = At(.358f, 2.415f - .031f * k);
                Vector3 lip = At(.542f - .047f * k, 2.694f - .084f * k);
                Vector3 crown = At(.663f - .055f * k, 2.822f - .109f * k);
                b.Rib(foot + radial * .051f, throat + radial * .212f, crown + radial * .03f - Vector3.up * .044f,
                    .144f, .091f, f, FieldBronze.Shade(1.5f), radial, .32f);

                // The central fold and side bevels are shared by successive courses.
                void Course(Vector3 low, Vector3 high, float w0, float w1, float fold0, float fold1,
                    float depth0, float depth1, Alloy coat)
                {
                    Vector3 l = low + radial * fold0, h = high + radial * fold1;
                    Vector3 backL = l + radial * depth0, backH = h + radial * depth1;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 u = across * (w0 * s), v = across * (w1 * s);
                        b.Quad(low, l + u, h + v, high, coat, -radial);
                        b.Quad(l + u, backL + u * .84f, backH + v * .84f, h + v, FieldBronze, u);
                    }
                    b.Quad(backL - across * (.84f * w0), backL + across * (.84f * w0),
                        backH + across * (.84f * w1), backH - across * (.84f * w1), f.Plate, radial);
                }
                float span = .174f - .013f * k;
                Course(foot, throat, .079f, .127f, .038f, .064f, .068f, .072f, f.Carbon);
                Course(throat, lip, .127f, span, .064f, .073f, .072f, .051f, f.Plate.Shade(1.24f));
                Course(lip, crown, span, .058f, .073f, .018f, .051f, .032f, nacre);
                Vector3 rim = crown + radial * .018f, outer = crown + radial * .05f;
                Vector3 end = across * .058f;
                b.Face(crown, rim - end, rim + end, nacre, Vector3.up);
                b.Quad(rim - end, rim + end, outer + end * .84f, outer - end * .84f, nacre, Vector3.up);
                for (int s = -1; s <= 1; s += 2)
                {
                    // The inlaid green fan and gold vein stay clear of the rotor.
                    Vector3 u = throat + (radial * .064f + across * (.127f * s)) * .49f;
                    Vector3 v = lip + (radial * .073f + across * (span * s)) * .68f;
                    Vector3 pad = radial * .005f;
                    b.Quad(throat - pad, u - pad, v - pad, lip - pad, enamel, -radial);
                    b.Face(lip - pad, v - pad, Vector3.Lerp(lip, crown, .53f) - pad, enamel, -radial);
                }
                b.Tube(throat - radial * .006f, lip - radial * .006f, .017f, .008f, amber, 7);
                b.Tube(Vector3.Lerp(foot, throat, .64f), throat, .039f, .025f, FieldRubber);
            }

            // A low brow over the two amber compound eyes between the existing horns.
            b.Loft(0, f.Carbon, FieldBronze, .72f,
                (.389f, 2.241f, .116f, .066f), (.511f, 2.184f, .204f, .08f),
                (.625f, 2.11f, .137f, .069f), (.683f, 2.055f, .052f, .039f));
            for (int s = -1; s <= 1; s += 2)
            {
                // Three narrow amber facets follow the swept edge of each brow.
                Vector3 socket = V(.112f * s, 2.158f, .576f);
                Vector3 gaze = V(s * .42f, .49f, .77f).normalized;
                Vector3 ridge = V(.811f * s, .44f, -.69f).normalized;
                Vector3 lens = socket + gaze * .047f;
                b.Tube(socket - gaze * .053f, lens, .082f, .069f, f.Carbon, 10, Glass);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 at = lens + ridge * (.039f * k);
                    b.Tube(at - gaze * .018f, at + gaze * .009f, .029f, .019f, FieldBronze, 6, amber);
                }
                b.Rib(V(.214f * s, 2.243f, .444f), V(.168f * s, 2.291f, .624f),
                    V(.02f * s, 2.153f, .674f), .062f, .055f, f, nacre, Vector3.up, .31f);

                // A tapered keel over the filter bank at the lower back.
                Vector3 Back(float x, float y, float z) => V(s * x, y, z);
                b.Rib(Back(.246f, 2.08f, -.455f), Back(.266f, 1.763f, -.748f),
                    Back(.07f, 1.463f, -.323f), .106f, .075f, f, FieldGlass, Vector3.back, .36f);
                for (int i = 0; i < 4; ++i)
                {
                    float y = 1.62f + i * .076f;
                    float z = -.505f - i * .034f;
                    b.Tube(Back(.008f, y, z), Back(.183f, y + .082f, z - .034f),
                        .032f, .025f, i == 3 ? nacre : FieldBronze, 6);
                }
            }
        }
    }
}
