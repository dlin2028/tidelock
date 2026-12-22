using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void RuleOfThreeGun(Design design, Vector3 root, Finish f)
        {
            // The chassis stretches along Z, but traverse and elevation use the same scale in plan.
            float length = 2.48f * design.Length * design.Profile.z / design.Profile.x;
            Vector3 hinge = V(0, .402f, .033f);
            RuleOfThreeDeck(design.Hull, f, root);

            var mount = new Forge();
            RuleOfThreeCarriage(mount, f, hinge);
            Articulate(design, mount, root, Motion.Traverse);

            var cradle = new Forge();
            RuleOfThreeCradle(cradle, f);
            Articulate(design, cradle, root + hinge, Motion.Housing, axis: hinge);

            var barrel = new Forge();
            RuleOfThreeTube(barrel, f, length);
            Articulate(design, barrel, root + hinge, Motion.Gun, axis: hinge, tip: Vector3.forward * length);
        }

        static void RuleOfThreeCarriage(Forge b, Finish f, Vector3 hinge)
        {
            b.Hull(Circle12, 0, 0, .369f, .369f, -.014f, .049f, f.Carbon, Steel, .041f);
            b.Hull(Circle12, 0, 0, .348f, .348f, .046f, .084f, f.Edge, Joint, .068f);
            for (int s = -1; s <= 1; s += 2)
            {
                // The open cheeks leave room for the breech between the trunnions.
                float x = s * .251f;
                b.Loft(x, f.Edge, f.Plate, .28f,
                    (-.322f, .137f, .041f, .043f), (-.241f, .176f, .086f, .106f),
                    (-.067f, .282f, .074f, .219f), (.077f, .296f, .068f, .231f),
                    (.239f, .154f, .065f, .087f), (.302f, .112f, .041f, .027f));
                Vector3 At(float offset) => hinge + Vector3.right * (s * offset);
                b.Tube(At(.084f), At(.342f), .079f, .079f, Steel, 16, Joint, structural: true);
                b.Tube(At(.285f), At(.343f), .127f, .114f, f.Plate, 16, f.Carbon);
                b.Tube(At(.339f), At(.355f), .079f, .071f, Steel, 16, f.Edge);
                b.Tube(At(.354f), At(.368f), .045f, .039f, Joint, 8, f.Plate);
                b.Hull(Chamfer, x, -.043f, .113f, .272f, .074f, .145f, Joint, f.Plate, .21f);
            }

            // Offset panoramic head on the port cheek. The elevation drive sits opposite.
            b.Loft(-.336f, f.Edge, f.Plate, .31f,
                (-.304f, .236f, .034f, .076f), (-.216f, .334f, .068f, .205f),
                (-.135f, .368f, .064f, .174f), (-.079f, .314f, .039f, .078f));
            b.Tube(V(-.346f, .49f, -.168f), V(-.346f, .558f, -.168f),
                .061f, .068f, Steel, 12, Joint, structural: true);
            b.Loft(-.346f, f.Badge, f.Plate, .23f,
                (-.286f, .593f, .057f, .053f), (-.237f, .609f, .104f, .079f),
                (-.102f, .61f, .104f, .081f), (-.071f, .603f, .093f, .071f));
            b.Loft(.353f, f.Edge, f.Plate, .33f,
                (-.317f, .201f, .036f, .061f), (-.233f, .225f, .073f, .098f),
                (-.089f, .207f, .071f, .087f), (.067f, .174f, .037f, .046f));
            b.Tube(V(.328f, .202f, -.119f), V(.329f, .367f, .025f),
                .054f, .038f, Steel, 10, Joint, structural: true);

            b.BeginCloseUp();
            b.Box(-.346f, -.072f, .088f, .013f, .544f, .663f, f.Carbon);
            b.Box(-.346f, -.091f, .098f, .061f, .662f, .681f, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                float r = s < 0 ? .045f : .033f;
                Vector3 lens = V(-.342f + .043f * s, .602f, -.067f);
                b.Tube(lens, lens + Vector3.forward * .028f, r, r, Steel, 12, Joint);
                b.Tube(lens + Vector3.forward * .026f, lens + Vector3.forward * .035f,
                    r * .81f, r * .736f, f.Edge, 12, s < 0 ? IskurFilter : f.Core);

                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    Vector3 pin = hinge + V(s * .342f, .094f * Mathf.Cos(a), .094f * Mathf.Sin(a));
                    b.Tube(pin, pin + Vector3.right * (.01f * s), .012f, .01f, Steel, 6);
                }
                Vector3 start = V(s * .278f, .127f, .241f);
                Vector3 end = V(s * .284f, .327f, .111f);
                b.Tube(start, end, .024f, .019f, Piston, 8);
                b.Tube(start, Vector3.Lerp(start, end, .63f), .043f, .037f, f.Edge, 10, Steel);
            }
            b.Box(.421f, -.16f, .009f, .064f, .193f, .265f, f.Carbon);
            for (int i = -1; i <= 1; i++)
                b.Box(.432f, -.16f + .038f * i, .009f, .007f, .2f, .258f, Steel);
        }

        static void RuleOfThreeCradle(Forge b, Finish f)
        {
            // Long recoil sled with a low ceramic shield wrapping the receiver.
            b.Loft(0, f.Edge, f.Plate, .41f,
                (-.193f, -.024f, .109f, .099f), (-.117f, -.013f, .149f, .139f),
                (.152f, -.016f, .148f, .144f), (.435f, -.028f, .116f, .127f),
                (.616f, -.011f, .101f, .099f));
            b.Tube(V(0, 0, .58f), V(0, 0, .669f), .116f, .108f, f.Edge, 16, Steel);
            Vector3 Top(float z) => V(0, .137f, z);
            b.Tube(Top(-.218f), Top(.322f), .061f, .056f, f.Plate, 16, Joint);
            b.Tube(Top(.318f), Top(.592f), .027f, .027f, Piston, 10, Steel, structural: true);
            b.Tube(Top(.584f), V(0, .058f, .617f), .037f, .042f, f.Edge, 10, Joint, structural: true);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 rear = V(s * .151f, -.041f, .04f), nose = V(s * .104f, -.024f, .634f);
                b.Tube(rear, nose, .04f, .024f, Piston, 10);
                b.Tube(rear, Vector3.Lerp(rear, nose, .59f), .048f, .041f, f.Edge, 12, Steel, structural: true);
            }

            b.BeginCloseUp();
            b.Tube(Top(-.24f), Top(-.208f), .049f, .067f, Steel, 12, f.Carbon);
            b.Tube(Top(.259f), Top(.328f), .062f, .061f, f.Carbon, 12, Steel);
            for (int i = -1; i <= 1; i += 2)
            {
                float z = .067f + i * .151f;
                b.Tube(Top(z - .019f), Top(z + .019f), .066f, .066f, Steel, 12);
                b.Box(0, z, .064f, .019f, .079f, .137f, f.Edge);
                b.Tube(V(i * .103f, -.024f, .585f), V(i * .104f, -.024f, .662f),
                    .037f, .039f, f.Carbon, 10, Steel);
                b.Tube(V(i * .117f, .064f, .107f), V(i * .091f, .029f, .566f), .013f, .011f, f.Conduit, 6);
            }
        }

        static void RuleOfThreeTube(Forge b, Finish f, float length)
        {
            Vector3 At(float z) => V(0, 0, z);
            float jacket = length * .435f, muzzle = length - .33f;
            b.Tube(At(-.088f), At(.943f), .092f, .081f, Piston, 16);
            b.Tube(At(.916f), At(.979f), .108f, .108f, f.Carbon, 16, Steel);
            b.Tube(At(.969f), At(jacket), .103f, .074f, f.Plate, 16);
            b.Tube(At(jacket - .004f), At(muzzle + .033f), .069f, .053f, f.Edge, 16);

            // A short, three-port brake at the end of an uninterrupted tapered tube.
            b.Tube(At(muzzle - .057f), At(muzzle + .025f), .058f, .081f, Joint, 16, Steel, structural: true);
            for (int i = 0; i < 3; i++)
            {
                float z = muzzle + .026f + i * .094f;
                b.Tube(At(z - .015f), At(z + .015f), .087f, .085f, f.Badge, 12, Steel, structural: true);
            }
            for (int s = -1; s <= 1; s += 2)
                b.Box(0, length - .159f, .056f, .146f, s * .066f - .012f, s * .066f + .012f,
                    f.Edge, structural: true);
            MuzzleCrown(b, At(length), .083f, .042f, .034f, f.Badge, Steel, 16);

            // Split retaining bands and a narrow longitudinal seam on the thermal jacket.
            b.Tube(At(jacket - .044f), At(jacket + .029f), .082f, .079f, Steel, 16, Joint);
            b.Tube(At(jacket + .029f), At(jacket + .066f), .077f, .076f, f.Carbon, 16);
            b.Tube(At(muzzle - .11f), At(muzzle - .074f), .061f, .06f, Steel, 16);
            b.Tube(V(0, .102f, .991f), V(0, .074f, jacket - .021f), .009f, .008f, Steel, 6);
            for (int i = 0; i < 2; i++)
            {
                float t = i == 0 ? .127f : .782f;
                float z = Mathf.Lerp(.969f, jacket, t), r = Mathf.Lerp(.103f, .074f, t) + .005f;
                b.Tube(At(z - .018f), At(z + .018f), r, r, f.Stripe, 16, f.Edge);
                b.Box(0, z, .019f, .019f, r - .007f, r + .009f, f.Edge);
            }
        }

        static void RuleOfThreeDeck(Forge b, Finish f, Vector3 root)
        {
            float deck = root.y;
            b.Hull(Chamfer, 0, root.z, .352f, .339f, deck - .047f, deck + .013f, Joint, f.Edge, .092f);
            // Flush access hatch in front of the traversing race.
            b.Hull(Pierced, 0, .335f, .217f, .253f, deck - .014f, deck + .018f, f.Edge, Joint, .083f);
            b.Hull(Pierced, 0, .335f, .181f, .224f, deck + .014f, deck + .033f, Steel, f.Plate, .107f);
            b.Box(0, .313f, .009f, .173f, deck + .032f, deck + .036f, f.Conduit);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .456f * s, roof = deck + .058f;
                b.Box(.119f * s, .312f, .022f, .062f, deck + .028f, deck + .038f, f.Edge);
                b.Box(x, .325f, .061f, .131f, roof - .004f, roof + .007f, f.Carbon);
                for (int i = -2; i <= 2; i++)
                    b.Box(x, .325f + .047f * i, .056f, .011f, roof + .005f, roof + .021f, Steel);
                // Recessed spindles on the exposed ends of the three suspension pods.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 Hub(float offset) => V(s * offset, .523f, .242f - .421f * i);
                    b.Tube(Hub(.886f), Hub(.899f), .045f, .039f, Piston, 8, f.Carbon);
                    b.Tube(Hub(.897f), Hub(.904f), .024f, .02f, f.Edge, 6, Steel);
                }
            }
        }
    }
}
