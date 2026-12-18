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
            // The two raised fairings protect the return hoses leading from
            // the outer culture beds into the central pump manifold.
            b.Hull(Carapace, 0, .154f, .286f, .248f, 2.151f, 2.243f, f.Plate, f.Plate);
            XebyllHatch(b, V(0, 2.246f, .178f), .082f, .149f, .043f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                b.Rib(At(.121f, 2.193f, .447f), At(.236f, 2.415f, .079f), At(.307f, 2.284f, -.326f),
                    .093f, .068f, f, BroodBronze, blunt: .57f);
                b.Tube(At(.312f, 2.267f, -.301f), At(.485f, 2.249f, -.259f), .034f, .043f, BroodMuscle);
                b.Tube(At(.279f, 2.271f, -.309f), At(.349f, 2.263f, -.29f), .048f, .044f, BroodBronze, 10);
                b.Tube(At(.482f, 2.249f, -.259f), At(.553f, 2.231f, -.247f), .054f, .053f, Joint, 10);
            }
        }

        // Scoriac Crown
        static void XebyllScoriacCrownDetails(Design design, Spec d, Forge b, Finish f)
        {
            // The six lift units carry serviceable pump housings on the outer
            // wall and braided power feeds under low ceramic shoulder covers.
            float metre = .1f / ScaleOf(d);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Side(float x, float y, float z) => V(s * x, y, z);
                for (int row = -1; row <= 1; row++)
                {
                    float x = row == 0 ? 1.109f : .977f;
                    float z = row * .677f * design.Length;
                    float pump = s * (x + .406f);
                    b.Loft(pump, Joint, f.Plate, .74f,
                        (z - .329f, .038f, .031f, .027f), (z - .153f, .038f, .079f, .077f),
                        (z + .068f, .038f, .086f, .089f), (z + .229f, .028f, .046f, .05f));
                    XebyllHatch(b, V(pump, .119f, z), .057f, .11f, .051f, f);
                    Vector3 socket = Side(x + .472f, .048f, z + .036f);
                    Vector3 axis = s * Vector3.right;
                    b.Tube(socket, socket + axis * .033f, .042f, .036f, BroodBronze, 12, Joint);
                    b.Tube(socket + axis * .031f, socket + axis * .037f, metre, .81f * metre, Glass, 10, BroodTeal);
                    b.Rib(Side(.324f, .077f, z + .112f), Side(.506f, .157f, z + .122f),
                        Side(x - .364f, .098f, z + .055f), .069f, .048f, f, BroodBronze, blunt: .59f);
                }

                // Leave the three nursery doors and the sight's sweep clear.
                b.Loft(s * .345f, Joint, f.Plate, .694f,
                    (.072f, .101f, .067f, .039f), (.465f, .091f, .131f, .105f),
                    (.808f, .082f, .114f, .109f), (1.132f, .028f, .042f, .031f));
                BroodCell(b, Side(.345f, .197f, .609f), .077f, .248f, .047f, f);
                for (int i = 0; i < 3; i++)
                {
                    float z = .061f - .315f * i;
                    b.Rib(Side(.402f, .103f, z), Side(.514f, .182f, z - .167f),
                        Side(.493f, .11f, z - .399f), .078f, .057f, f, BroodBronze, blunt: .45f);
                }
            }
        }

        // Living Hearth
        static void XebyllLivingHearthDetails(Forge b, Finish f)
        {
            // Three flanged returns carry the pressure vessel clear of the rotating
            // cage below it. The inspection panel is removable from the roof.
            b.Shell(0, Joint, f.Plate, 1,
                (2.072f, 0, .254f, .254f), (2.109f, 0, .351f, .351f),
                (2.287f, 0, .396f, .396f), (2.406f, 0, .358f, .358f),
                (2.463f, 0, .302f, .302f));
            b.Tube(V(0, 2.131f, 0), V(0, 2.159f, 0), .372f, .374f, BroodBronze, 20);
            b.Tube(V(0, 2.377f, 0), V(0, 2.409f, 0), .381f, .364f, Joint, 20);
            BroodCell(b, V(0, 2.477f, 0), .139f, .204f, .057f, f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2 / 3;
                Vector3 radial = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 side = V(radial.z, 0, -radial.x);
                Vector3 Arch(float x, float y, float r) => side * x + Vector3.up * y + radial * r;
                Vector3 inlet = Arch(.267f, 2.38f, .682f);
                Vector3 outlet = Arch(.084f, 2.258f, .298f);
                XebyllJacket(b, f, inlet, Arch(.181f, 2.461f, .509f), outlet, .153f, .108f, Vector3.up);
                Vector3 hub = Arch(.184f, 2.08f, .859f);
                Vector3 pin = Arch(.041f, 2.128f, .348f);
                b.Tube(hub - side * .193f, hub + side * .193f, .072f, .072f, Joint, 10, BroodBronze);
                b.Tube(pin - side * .121f, pin + side * .121f, .053f, .053f, Joint, 10, BroodBronze);
                for (int j = -2; j <= 2; j++)
                {
                    Vector3 line = side * j;
                    b.Tube(hub + line * .058f, pin + line * .039f, .016f, .014f, BroodMuscle, 6);
                }
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 point = Arch(j * .084f, 2.415f, .269f);
                    b.Tube(point, point + Vector3.up * .054f, .019f, .017f, Joint, 6, Steel);
                }
            }
        }

        // Walking Caldera
        static void XebyllWalkingCalderaDetails(Forge b, Finish f)
        {
            // Five jacketed outlets share the rear heat exchanger. Their
            // short, flanged throats leave the rotating center bank clear.
            for (int i = -2; i <= 2; ++i)
            {
                float a = i * 32f * Mathf.Deg2Rad;
                Vector3 radial = V(Mathf.Sin(a), 0, -Mathf.Cos(a));
                Vector3 At(float radius, float y) => V(0, y, -.308f) + radial * radius;
                Vector3 intake = At(.232f, 2.023f), elbow = At(.431f, 2.225f);
                Vector3 outlet = At(.502f, 2.493f - .023f * Mathf.Abs(i));
                Vector3 axis = (outlet - elbow).normalized;
                b.Tube(intake, elbow, .107f, .119f, Joint, 12);
                b.Tube(elbow - axis * .059f, outlet, .122f, .097f, f.Plate, 12);
                b.Tube(outlet - axis * .037f, outlet + axis * .013f, .108f, .105f, BroodBronze, 12, Steel);
                b.Tube(outlet, outlet + axis * .016f, .085f, .082f, Joint, 12, Dark);
                b.Rib(intake + radial * .041f, elbow + radial * .207f, outlet + radial * .093f - axis * .051f,
                    .128f, .065f, f, f.Plate, radial, .48f);
            }

            // One sheltered sensor strip spans the front of the pressure hull.
            b.Loft(0, f.Carbon, f.Plate, .49f,
                (.361f, 2.224f, .236f, .078f), (.51f, 2.184f, .237f, .072f),
                (.607f, 2.137f, .212f, .069f), (.663f, 2.118f, .178f, .052f));
            b.Box(0, .662f, .149f, .007f, 2.095f, 2.133f, Glass);
            b.Box(0, .651f, .173f, .031f, 2.134f, 2.148f, BroodBronze);
            for (int i = -3; i <= 3; ++i)
                b.Box(i * .043f, .67f, .003f, .003f, 2.092f, 2.135f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                // A tapered keel over the filter bank at the lower back.
                Vector3 Back(float x, float y, float z) => V(s * x, y, z);
                b.Rib(Back(.246f, 2.08f, -.455f), Back(.266f, 1.763f, -.748f),
                    Back(.07f, 1.463f, -.323f), .106f, .075f, f, FieldGlass, Vector3.back, .36f);
                for (int i = 0; i < 4; ++i)
                {
                    float y = 1.62f + i * .076f;
                    float z = -.505f - i * .034f;
                    b.Tube(Back(.008f, y, z), Back(.183f, y + .082f, z - .034f),
                        .032f, .025f, i == 3 ? BroodBronze : FieldBronze, 6);
                }
            }
        }
    }
}
