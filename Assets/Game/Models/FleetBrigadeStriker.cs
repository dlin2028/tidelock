using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeStriker(Design design, Spec d, Finish f)
        {
            design.Width = EstuaryFoot.x + EstuaryPadWidth;
            design.Length = EstuaryFoot.z + EstuaryPadLength;
            design.Contact = (Plume.Step, EstuaryFoot.x, EstuaryPadWidth);

            Forge b = design.Hull;
            b.Loft(0, f.Carbon, Joint, .42f,
                (-1.09f, .83f, .17f, .094f), (-.64f, .797f, .46f, .207f),
                (.54f, .813f, .465f, .234f), (1.127f, .789f, .244f, .094f));
            b.Loft(0, Joint, f.Plate, .32f,
                (-1.19f, .94f, .186f, .081f), (-.74f, .984f, .374f, .19f),
                (-.32f, .952f, .492f, .22f), (.546f, .95f, .538f, .193f),
                (.856f, .914f, .459f, .16f), (1.157f, .845f, .246f, .071f));
            VisionBlocks(b, f, V(0, .968f, 1.034f), .143f);
            EquipmentRack(b, f, 0, -.125f, 1.162f, .224f, .144f);
            for (int side = -1; side <= 1; side += 2)
            {
                new Beetle(b, f, side).BrigadeStrikerFlank();
                for (int end = -1; end <= 1; end += 2)
                    BrigadeStrikerLeg(design, f, side, end);
            }

            BrigadeStrikerCannon(design, f);
            b.Shell(0, Joint, f.Plate, .32f, (1.052f, -.683f, .299f, .38f),
                (1.215f, -.72f, .26f, .281f), (1.282f, -.72f, .188f, .21f));
            BrigadeRack(design, d, 1, V(0, 1.566f, -.72f), .119f, f, 1.277f);
        }

        private readonly partial struct Beetle
        {
            public void BrigadeStrikerFlank()
            {
                Case(V(.412f, 1.055f, .724f), V(.248f, .882f, 1.237f), .152f, .114f, false);
                Eye(V(.267f, .934f, 1.178f), .068f);
                Antenna(V(.336f, .811f, .993f), V(.426f, .777f, 1.139f),
                    V(.472f, .857f, 1.329f), .026f);
                Case(V(.444f, 1.054f, .316f), V(.514f, 1.136f, -.345f), .169f, .129f);
                BrigadeCooler(b, f, side, V(.434f, 1.232f, -.29f), V(.782f, 1.39f, -1.359f), .197f);
                StriderPiston(b, Place(V(.278f, .94f, -.864f)), Place(V(.699f, 1.238f, -1.116f)), .046f);
                Vector3 rear = Place(V(.107f, .951f, -1.2f));
                b.Tube(rear + Vector3.forward * .116f, rear + Vector3.back * .055f, .096f, .083f, Steel, 10, Joint);
                b.Tube(rear, rear + Vector3.back * .071f, .067f, .059f, f.Edge, 10, f.Carbon);
            }

            public void BrigadeStrikerThigh(Vector3 joint)
            {
                Case(V(.055f, .019f, 0), V(Mathf.Abs(joint.x), joint.y, joint.z), .181f, .138f);
            }
        }

        private void BrigadeStrikerLeg(Design design, Finish f, int side, int end)
        {
            Vector3 corner = V(side, 1, end);
            Vector3 hip = Vector3.Scale(EstuaryHip, corner);
            Vector3 knee = Vector3.Scale(EstuaryKnee, corner);
            Vector3 foot = Vector3.Scale(EstuaryFoot, corner);
            Vector3 pin = Vector3.forward * end;
            design.Hull.Tube(hip - pin * .153f, hip + pin * .153f, .161f, .161f, Joint, 10, f.Edge);

            var thigh = new Forge();
            Vector3 joint = knee - hip;
            thigh.Tube(Vector3.zero, joint, .121f, .088f, Joint);
            new Beetle(thigh, f, side).BrigadeStrikerThigh(joint);
            for (int s = -1; s <= 1; s += 2)
                StriderPiston(thigh, pin * (.134f * s), joint + pin * (.129f * s), .034f);
            thigh.Tube(joint - pin * .139f, joint + pin * .146f, .146f, .146f, f.Plate, 10, Steel);
            thigh.Tube(joint + pin * .144f, joint + pin * .176f, .116f, .093f, f.Edge, 10, Joint);
            thigh.Tube(joint + pin * .174f, joint + pin * .188f, .046f, .039f, Steel, 8, f.Badge);
            Articulate(design, thigh, hip, Motion.BrigadeLeg, 0, corner);

            var shin = new Forge();
            Vector3 ankle = foot - knee;
            shin.Tube(Vector3.zero, ankle, .091f, .058f, Piston, 10);
            shin.Tube(Vector3.zero, ankle * .55f, .125f, .103f, f.Plate, 8, Joint);
            shin.Tube(ankle * .553f, ankle * .612f, .105f, .088f, f.Edge, 8, Joint);
            shin.Tube(ankle * .841f, ankle, .077f, .106f, Joint);
            StriderPiston(shin, V(-side * .11f, 0, 0), ankle + V(-side * .087f, 0, 0), .032f);
            EstuaryGreave(shin, ankle, side, end, f);
            Articulate(design, shin, knee, Motion.BrigadeLeg, 1, corner);

            var pad = new Forge();
            pad.Hull(Chamfer, 0, 0, EstuaryPadWidth, EstuaryPadLength, -.14f, -.074f, Dark, Steel);
            pad.Hull(Wedge, 0, -.024f, .184f, .238f, -.078f, .033f, Joint, f.Plate);
            pad.Tube(-pin * .111f, pin * .111f, .083f, .083f, Steel, 10, Joint);
            for (int claw = -1; claw <= 1; claw += 2)
            {
                float x = claw * .098f;
                pad.Hull(Wedge, x, .176f, .074f, .132f, -.08f, .025f, f.Plate, f.Edge, .18f, claw * 11);
                pad.Box(x, -.224f, .047f, .049f, -.078f, .046f, f.Stripe);
            }
            Articulate(design, pad, foot, Motion.BrigadeLeg, 2, corner);
        }

        private void BrigadeStrikerCannon(Design design, Finish f)
        {
            Vector3 root = V(0, 1.212f, .472f);
            Vector3 hinge = V(0, .235f, .037f);
            design.Hull.Tube(root - Vector3.up * .142f, root, .35f, .279f, f.Plate, 12, Joint);
            var cradle = new Forge();
            cradle.Post(0, 0, -.006f, .062f, .267f, f.Stripe);
            cradle.Shell(0, Joint, f.Plate, .38f, (.045f, -.037f, .283f, .241f),
                (.132f, -.041f, .331f, .251f), (.28f, -.069f, .139f, .201f));
            cradle.Tube(hinge - Vector3.right * .383f, hinge + Vector3.right * .383f,
                .077f, .077f, Joint, 10, Steel);
            SightHead(cradle, f, V(0, .274f, -.015f), .178f);
            Articulate(design, cradle, root, Motion.Traverse);

            for (int i = 0; i < 2; i++)
            {
                float x = (2 * i - 1) * .235f;
                Vector3 At(float z) => V(x, 0, z);
                var barrel = new Forge();
                barrel.Loft(x, Joint, f.Plate, .36f, (-.254f, 0, .078f, .073f),
                    (-.146f, 0, .124f, .115f), (.247f, 0, .118f, .106f), (.413f, 0, .083f, .073f));
                barrel.Box(x, .036f, .059f, .113f, .102f, .118f, f.Stripe);
                barrel.Tube(At(.394f), At(.504f), .08f, .074f, f.Edge, 10, Joint);
                barrel.Tube(At(.499f), At(.831f), .055f, .046f, Steel, 10);
                barrel.Tube(At(.793f), At(.899f), .061f, .072f, Joint, 10, Steel);
                barrel.Tube(At(.897f), At(.907f), .05f, .048f, Joint, 10, f.Carbon);
                Articulate(design, barrel, root + hinge, Motion.Gun, 0, hinge, At(.907f), barrel: i);
            }
        }
    }
}
