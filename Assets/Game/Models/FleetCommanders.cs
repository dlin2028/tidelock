using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Visual dimensions only. Travel and selection use the rendered size, collision uses the simulation radius.
        internal const float CommanderScale = 1.6f;

        static float CommanderDrop(Spec spec) => spec.Role != Role.Commander ? 0 : spec.Faction switch
        {
            0 => .138f,
            1 => .131f,
            2 => .048f,
            _ => .209f
        };

        static float CommanderPitch(int faction) => faction switch { 0 => 2, 1 => 12, 2 => 5, _ => 10 };

        // The Regent braces sideways like a mantis. The Grant has a shallow outward cant.
        static float CommanderSplay(Spec spec) => spec.Role != Role.Commander ? 0 : spec.Faction switch
        {
            0 => .27f,
            3 => 1.04f,
            _ => 0
        };

        static Vector3 CommanderFootOffset(float side, float stance) => V(.18f, 0, -.201f) * (side * stance);

        void CommanderFrame(Design design, Spec d, float shoulder, Finish f, int ports)
        {
            int faction = d.Faction;
            design.Width = shoulder + .247f;
            var baseFrame = design.Hull;
            float rail = LegSocket(d);
            baseFrame.Tube(V(-rail, Hip, 0), V(rail, Hip, 0), .152f, .152f, faction == 3 ? BroodMuscle : Joint, 16, Steel);
            baseFrame.Hull(Circle12, 0, 0, .293f, .282f, 1.347f, 1.53f, Joint, f.Edge);
            if (faction == 0)
            {
                baseFrame.Loft(0, Joint, f.Plate, .384f, (-.596f, 1.373f, .286f, .131f),
                    (-.377f, 1.352f, .395f, .19f), (.252f, 1.336f, .339f, .196f), (.492f, 1.368f, .214f, .131f));
                for (int i = 0; i < 5; i++)
                    baseFrame.Box(0, .493f, .152f, .015f, 1.293f + .035f * i, 1.309f + .035f * i, i == 4 ? Warning : Steel);
            }
            if (faction == 3)
            {
                // Tapered counterweight behind the load-bearing socket.
                design.Length = 1.15f;
                baseFrame.Loft(0, BroodMuscle, f.Plate, .81f, (-1.341f, 1.454f, .078f, .091f),
                    (-.941f, 1.526f, .419f, .292f), (-.563f, 1.438f, .555f, .334f),
                    (.193f, 1.345f, .36f, .243f), (.501f, 1.316f, .148f, .114f));
                BroodCell(baseFrame, V(0, 1.785f, -.877f), .294f, .361f, .101f, f);
            }

            // The bearing carries the whole upper hull, including both independent gimbals.
            var b = new Forge();
            b.Shell(0, Dark, Joint, .594f, (1.343f, 0, .206f, .204f),
                (1.496f, .017f, .291f, .297f), (1.756f, .059f, .422f, .357f),
                (1.984f, .071f, .455f, .293f), (2.102f, .052f, .409f, .254f), (2.187f, .044f, .235f, .192f));
            b.Loft(0, Joint, f.Plate, faction == 0 ? .39f : .73f,
                (-.579f, 1.929f, .231f, .162f), (-.409f, 1.911f, .382f, .286f),
                (-.106f, 1.837f, .431f, .307f), (.323f, 1.781f, .325f, .232f), (.438f, 1.821f, .18f, .124f));
            for (int s = -1; s <= 1; s += 2)
            {
                StriderLeg(design, s, faction, false, f);
                var bearing = V(s * shoulder, 2.015f, .017f);
                b.Tube(V(s * .301f, 1.976f, .018f), bearing, .157f, .149f, Joint, 12);
                var axis = Vector3.right * s;
                b.Tube(bearing - axis * .123f, bearing + axis * .179f, .175f, .159f, Dark, 16, Steel);
                b.Tube(bearing + axis * .176f, bearing + axis * .196f, .121f, .12f, Joint, 16, f.Edge);
                b.Tube(bearing + axis * .194f, bearing + axis * .206f, .083f, .07f, Steel, 12, Dark);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var nut = bearing + axis * .195f + V(0, Mathf.Cos(a), Mathf.Sin(a)) * .099f;
                    b.Tube(nut, nut + axis * .012f, .012f, .01f, Joint, 6, Steel);
                }

                var mount = CommanderMount(b, baseFrame, f, s, bearing);
                if (s > 0) CommanderWeapon(design, mount, f, Mathf.Max(1, ports));
                else CommanderTool(design, mount, f);
            }
            switch (faction)
            {
                case 0: GrantArmor(b, f, shoulder); break;
                case 1: MarshalArmor(b, f, shoulder); break;
                case 2: EnvoyArmor(b, f, shoulder); break;
                case 3: RegentArmor(b, f, shoulder); break;
            }
            StriderBeacon(design, f);
            ModelDetails(design, d, b, f);
            Articulate(design, b, Vector3.zero, Motion.Torso, tips: CommanderPorts(b, shoulder, faction, f));
        }

        static Vector3 CommanderMount(Forge b, Forge chassis, Finish f, int side, Vector3 bearing)
        {
            Vector3 At(float x, float y, float z) => V(x * side, y, z);
            Vector3 pivot;
            switch (f.Faction)
            {
                case 0:
                    pivot = side > 0 ? At(.961f, 1.883f, .353f) : At(.638f, 1.768f, .376f);
                    b.Loft(.534f * side, Joint, f.Plate, .36f, (-.708f, 1.84f, .124f, .127f),
                        (-.314f, 1.928f, .247f, .243f), (.154f, 1.88f, .236f, .219f), (.403f, 1.877f, .172f, .119f));
                    b.Tube(At(.488f, 1.831f, .182f), pivot, .164f, .118f, Steel, 12);
                    MantlePlate(chassis, At(.225f, 1.422f, .417f), At(.178f, 1.236f, .475f),
                        Vector3.forward, .144f, .111f, .042f, f.Plate, f.Edge);
                    MantlePlate(chassis, At(.356f, 1.41f, -.246f), At(.348f, 1.292f, .228f),
                        Vector3.right * side, .154f, .109f, .057f, f.Plate, f.Edge);
                    StriderPiston(b, At(.632f, 1.791f, -.162f), pivot, .043f);
                    break;
                case 1:
                    pivot = side > 0 ? At(.646f, 1.681f, .117f) : At(.407f, 1.587f, .069f);
                    b.Loft(side * .273f, Joint, f.Plate, .58f, (-1.082f, 2.071f, .086f, .043f),
                        (-.639f, 1.984f, .171f, .152f), (-.107f, 1.77f, .206f, .213f), (.321f, 1.764f, .13f, .134f));
                    DriveBlade(b, f, side, (-1.291f, .425f, 2.19f, .045f, .047f),
                        (-.641f, .358f, 2.132f, .155f, .234f), (-.106f, .341f, 2.042f, .173f, .262f));
                    b.Tube(bearing, pivot, .129f, .084f, Joint, 12);
                    StriderPiston(b, At(.359f, 1.949f, -.269f), pivot, .042f);
                    break;
                case 2:
                    pivot = side > 0 ? At(.536f, 1.735f, .178f) : At(.719f, 1.849f, -.034f);
                    IskurFork(b, f, At(.237f, 1.542f, .035f), pivot, bearing, .139f, Vector3.forward);
                    IskurSpar(b, f, At(.457f, 1.943f, -.383f), pivot, .093f, .053f, .041f);
                    IskurFork(b, f, At(.236f, 1.716f, -.163f), At(.449f, 1.406f, -.642f),
                        At(.397f, 1.976f, -.326f), .125f, At(1, 0, -1));
                    IskurSpar(chassis, f, At(.41f, 1.402f, -.042f), At(.121f, 1.152f, .258f),
                        .084f, .031f, .047f, Vector3.forward);
                    break;
                default:
                    pivot = side > 0 ? At(.793f, 1.889f, .414f) : At(.639f, 1.868f, .338f);
                    b.Rib(At(.263f, 1.721f, .132f), At(.617f, 1.876f, .535f), bearing,
                        .248f, .233f, f, BroodBronze, At(0, -1, 1), .68f);
                    b.Tube(bearing, pivot, .164f, .128f, BroodMuscle, 12);
                    for (int j = 0; j < 4; j++)
                    {
                        float z = -.176f - .224f * j;
                        chassis.Rib(At(.247f, 1.562f, z), At(.713f, 1.647f, z - .108f), At(.579f, 1.419f, z - .512f),
                            .165f, .138f, f, BroodBronze, At(1, .5f, 0));
                    }
                    chassis.Rib(At(.29f, 1.514f, .104f), At(.275f, 1.36f, .489f),
                        At(.053f, 1.156f, .552f), .101f, .071f, f, BroodBronze, At(1, 0, 1));
                    chassis.Rib(At(.119f, 1.62f, -.716f), At(.323f, 1.988f, -1.16f),
                        At(.327f, 1.819f, -1.609f), .169f, .111f, f, BroodVein);
                    break;
            }
            var pin = Vector3.right * .143f;
            b.Tube(pivot - pin, pivot + pin, .103f, .103f, Joint, 14, f.Edge);
            return pivot;
        }

        static void CommanderThigh(Forge thigh, int side, float bend, Finish f)
        {
            Vector3 outer = Vector3.right * side;
            var end = V(0, -LegHalf, bend);
            switch (f.Faction)
            {
                case 0:
                    MantlePlate(thigh, V(0, -.103f, .227f), V(0, -.438f, .349f), Vector3.forward,
                        .141f, .094f, .026f, f.Plate, f.Edge);
                    MantlePlate(thigh, outer * .161f, outer * .128f + end * .64f, outer,
                        .176f, .126f, .049f, f.Plate, f.Edge);
                    for (int i = 0; i < 3; i++)
                        thigh.Tube(outer * .212f + V(0, -.087f - .038f * i, -.018f), outer * .212f +
                            V(0, -.087f - .038f * i, .123f), .01f, .011f, Joint, 6);
                    break;
                case 1:
                    StriderPiston(thigh, outer * .141f + V(0, -.11f, .069f), outer * .15f + end, .049f);
                    thigh.Tube(outer * .128f + V(0, -.09f, -.107f), outer * .091f + end, .022f, .024f, ThreaderCable);
                    DriveBlade(thigh, f, side, (-.446f, .149f, -.351f, .029f, .036f),
                        (-.203f, .136f, -.059f, .082f, .211f), (.036f, .101f, -.044f, .061f, .125f));
                    break;
                case 2:
                    IskurFork(thigh, f, outer * .144f, outer * .165f + end * .95f,
                        outer * .132f + V(0, -.112f, .075f), .087f, outer);
                    IskurSpar(thigh, f, V(0, -.072f, .145f), V(0, -.441f, -.028f), .102f, .041f, .042f, Vector3.forward);
                    break;
                case 3:
                    for (int i = 0; i < 3; i++)
                    {
                        var root = V(.052f * side, -.098f - .112f * i, .207f + .049f * i);
                        thigh.Rib(root, root + V(side * .294f, .021f, -.101f), root + V(side * .103f, -.186f, -.316f),
                            .109f, .075f, f, BroodBronze, outer + Vector3.forward, .21f);
                    }
                    break;
            }
            thigh.Tube(outer * .123f, outer * .188f, .139f, .114f, Joint, 12, f.Plate);
            thigh.Tube(outer * .183f, outer * .204f, .073f, .057f, f.Edge, 10, Dark);
        }

        static void CommanderGreave(Forge shin, int side, float bend, Finish f)
        {
            var outward = Vector3.right * side;
            var ankle = V(0, -LegHalf, -bend);
            switch (f.Faction)
            {
                case 0:
                    shin.Shell(0, f.Plate, f.Edge, .44f, (-.513f, -.152f, .083f, .063f),
                        (-.253f, .017f, .173f, .133f), (-.084f, .113f, .186f, .137f), (.083f, .121f, .119f, .089f));
                    MantlePlate(shin, V(0, .038f, .226f), V(0, -.365f, .065f), Vector3.forward,
                        .158f, .102f, .046f, f.Plate, f.Edge);
                    for (int i = 0; i < 6; i++)
                    {
                        float y = -.052f - i * .036f;
                        shin.Box(0, .252f + .4f * y, .094f - .004f * i, .018f, y, y + .016f, i == 0 ? f.Stripe : Joint);
                    }
                    StriderPiston(shin, outward * .173f + V(0, -.093f, -.088f), outward * .12f + ankle, .046f);
                    break;
                case 1:
                    ShinArmor(shin, side, .128f, bend, 1, f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var p = V(i * .117f, -.108f, .039f);
                        StriderPiston(shin, p, V(i * .103f, -.548f, .308f), .039f);
                        shin.Tube(p, V(i * .085f, .112f, -.222f), .062f, .021f, f.Edge, 8, Dark);
                    }
                    MantlePlate(shin, V(0, -.089f, .22f), V(0, -.283f, .316f), Vector3.forward,
                        .148f, .059f, .031f, f.Plate, f.Edge);
                    break;
                case 2:
                    IskurSpar(shin, f, V(0, .103f, .128f), V(0, -.532f, .347f), .134f, .052f, .08f, Vector3.forward);
                    IskurFork(shin, f, outward * .136f + ankle, outward * .207f + V(0, .203f, -.21f),
                        outward * .14f + V(0, -.115f, .077f), .083f, outward);
                    IskurOptics(shin, f, outward * .168f, outward, .037f);
                    break;
                case 3:
                    StriderTendons(shin, outward * .169f + V(0, -.078f, -.037f), outward * .116f + ankle * .84f, side);
                    for (int i = 0; i < 4; i++)
                    {
                        float z = .223f - .058f * i, y = .03f - .118f * i;
                        shin.Shell(0, BroodBronze, f.Plate, .83f, (y - .185f, z - .066f, .051f, .046f),
                            (y - .069f, z - .066f, .186f - .017f * i, .124f), (y + .061f, z - .084f, .123f, .097f));
                        shin.Rib(V(.064f * side, y - .153f, z), V(.256f * side, y - .026f, z - .066f),
                            V(.242f * side, y + .125f, z - .303f), .075f, .044f, f, BroodBronze, outward);
                    }
                    break;
            }
        }

        static void CommanderSole(Forge foot, Finish f, float width)
        {
            // The ankle is shared with the strider solver. Each chassis has its own ground contacts.
            if (f.Faction == 0)
            {
                foot.Hull(Chamfer, 0, .014f, .201f, .18f, -.109f, -.023f, Joint, Steel, .14f);
                foot.Hull(Circle12, 0, .017f, .167f, .153f, -.041f, .012f, Steel, f.Plate);
            }
            else if (f.Faction == 2)
                IskurSpar(foot, f, Vector3.zero, V(0, -.104f, -.316f), .124f, .061f, .063f);
            else
                foot.Rib(Vector3.zero, V(0, .042f, -.251f), V(0, -Ankle, -.381f), .126f, .077f, f,
                    f.Faction == 3 ? BroodBronze : f.Edge, Vector3.up, .25f);

            for (int s = -1; s <= 1; s += 2)
            {
                var pin = V(width * s, 0, 0);
                foot.Tube(pin, pin * 1.16f, .082f, .071f, Joint, 10, f.Edge);
                foot.Tube(pin * 1.15f, pin * 1.22f, .038f, .033f, Dark, 8, Steel);
                switch (f.Faction)
                {
                    case 0:
                        float x = .127f * s;
                        foot.Hull(Chamfer, x, .018f, .115f, .32f, -.119f, -.065f, Dark, Steel, .087f);
                        foot.Loft(x, Steel, f.Plate, .36f, (-.301f, -.079f, .086f, .034f),
                            (-.122f, -.015f, .102f, .068f), (.147f, -.016f, .106f, .073f), (.339f, -.078f, .095f, .035f));
                        for (int i = 0; i < 7; i++)
                            foot.Box(x, -.25f + .09f * i, .114f, .026f, -Ankle, -.102f, Joint);
                        foot.Box(x, .251f, .072f, .014f, -.034f, -.005f, Warning);
                        break;
                    case 1:
                        var toe = V(.157f * s, -.093f, .327f);
                        StriderPiston(foot, pin * .74f, toe, .052f);
                        foot.Rib(pin * .61f, V(.16f * s, .118f, .303f), V(.193f * s, -Ankle, .446f),
                            .081f, .063f, f, f.Edge, Vector3.up, .209f);
                        foot.Tube(toe, V(.174f * s, -.12f, .391f), .046f, .016f, Dark, 8);
                        break;
                    case 2:
                        IskurSpar(foot, f, pin * .49f, V(.194f * s, -.104f, .401f), .089f, .048f, .057f);
                        foot.Hull(Chamfer, .182f * s, .355f, .056f, .066f, -Ankle, -.098f, Dark, Steel);
                        IskurSpar(foot, f, pin, V(.093f * s, -.073f, -.208f), .051f, .03f, .034f);
                        break;
                    case 3:
                        var knuckle = V(.197f * s, -.029f, .177f);
                        foot.Tube(pin * .66f, knuckle, .087f, .078f, BroodMuscle, 10, BroodBronze);
                        foot.Rib(pin * .67f, V(.291f * s, .105f, .302f), V(.242f * s, -Ankle, .416f),
                            .104f, .086f, f, BroodBronze);
                        foot.Rib(pin * .48f, V(.182f * s, -.041f, -.161f), V(.257f * s, -.138f, -.282f),
                            .082f, .057f, f, BroodVein);
                        break;
                }
            }
            if (f.Faction == 3)
                foot.Rib(Vector3.zero, V(0, .113f, .379f), V(0, -Ankle, .521f), .118f, .102f, f, BroodBronze);
        }
    }
}
