using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void CommanderWeapon(Design design, Vector3 pivot, Finish f, int count)
        {
            var arm = new Forge();
            float reach = f.Faction switch { 0 => 1.316f, 1 => .989f, 2 => 1.417f, _ => 1.116f };
            float bore = f.Faction switch { 0 => .056f, 1 => .067f, 2 => .049f, _ => .091f };
            float span = f.Faction == 1 ? .229f : .181f;
            float spacing = Mathf.Min(.202f, span * 2 / count);
            bore = Mathf.Min(bore, spacing * .36f);
            arm.Tube(V(-.151f, 0, 0), V(.151f, 0, 0), .125f, .125f, Joint, 16, Steel);
            arm.Loft(0, Joint, f.Plate, f.Faction == 3 ? .85f : .45f,
                (-.156f, -.009f, .099f, .089f), (.046f, 0, .148f, .147f),
                (.251f, .012f, span, .177f), (.489f, .009f, span * .89f, .142f),
                (.576f, 0, span * .78f, .112f));

            var tips = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * spacing;
                Vector3 At(float z) => V(x, 0, z);
                tips[i] = At(reach);
                switch (f.Faction)
                {
                    case 0:
                        arm.Tube(At(.431f), At(.881f), bore * 2.2f, bore * 1.94f, Joint, 16, Steel);
                        arm.Tube(At(.871f), At(1.123f), bore * 1.55f, bore * 1.42f, Steel, 16);
                        for (int j = 0; j < 5; j++)
                        {
                            float z = .579f + j * .053f;
                            arm.Tube(At(z), At(z + .026f), bore * 2.38f, bore * 2.38f, f.Plate, 16, f.Edge);
                        }
                        arm.Tube(At(1.077f), At(1.258f), bore * 1.68f, bore * 1.86f, Joint, 16, Steel);
                        for (int j = 0; j < 3; j++)
                            arm.Tube(At(1.11f + j * .051f), At(1.132f + j * .051f), bore * 1.91f, bore * 1.91f, f.Plate, 16);
                        break;
                    case 1:
                        arm.Tube(At(.358f), At(.929f), bore * 1.46f, bore * 1.43f, Steel, 16, Joint);
                        for (int j = 0; j < 3; j++)
                        {
                            float z = .611f + j * .124f;
                            arm.Tube(At(z), At(z + .053f), bore * 1.56f, bore * 1.56f, f.Plate, 16, f.Edge);
                            arm.Tube(At(z + .034f), At(z + .045f), bore * 1.58f, bore * 1.58f, f.Edge, 16);
                        }
                        break;
                    case 2:
                        arm.Tube(At(.39f), At(1.36f), bore * 1.56f, bore * 1.19f, f.Carbon, 16);
                        for (int j = 0; j < 8; j++)
                        {
                            float z = .55f + j * .103f;
                            arm.Tube(At(z), At(z + .051f), bore * 1.79f, bore * 1.67f, f.Edge, 12, f.Plate);
                            arm.Tube(At(z + .052f), At(z + .062f), bore * 1.58f, bore * 1.58f, f.Core, 12);
                        }
                        break;
                    case 3:
                        arm.Tube(At(.432f), At(1.051f), bore * 1.87f, bore * 1.19f, BroodMuscle, 16, BroodBronze);
                        for (int j = 0; j < 5; j++)
                        {
                            float z = .547f + j * .101f;
                            float r = bore * (2.07f - .139f * j);
                            arm.Tube(At(z), At(z + .056f), r, r * .927f, BroodBronze, 16, Joint);
                        }
                        break;
                }
                // The last face is the actual outlet sampled by the projectile and beam renderers.
                arm.Tube(At(reach - .092f), At(reach - .011f), bore * 1.34f, bore * 1.29f, f.Edge, 16, Joint);
                arm.Tube(At(reach - .014f), tips[i], bore, bore, Dark, 16, f.Faction == 2 ? f.Core : f.Carbon, true);
            }
            if (count > 1) (tips[0], tips[count / 2]) = (tips[count / 2], tips[0]);

            for (int s = -1; s <= 1; s += 2)
            {
                var outward = Vector3.right * s;
                switch (f.Faction)
                {
                    case 0:
                        MantlePlate(arm, V(.161f * s, 0, .176f), V(.123f * s, 0, .734f), outward,
                            .147f, .088f, .034f, f.Plate, f.Edge);
                        StriderPiston(arm, V(.112f * s, -.114f, .328f), V(.054f * s, -.078f, .872f), .031f);
                        arm.Tube(V(.119f * s, -.048f, .213f), V(.21f * s, -.048f, .213f), .129f, .126f, Joint, 16, f.Plate);
                        arm.Tube(V(.209f * s, -.048f, .213f), V(.226f * s, -.048f, .213f), .087f, .077f, Steel, 12, Dark);
                        break;
                    case 1:
                        DriveBlade(arm, f, s, (.065f, .131f, .128f, .056f, .121f), (.294f, .142f, .211f, .115f, .212f),
                            (.593f, .161f, .165f, .099f, .212f), (.808f, .153f, .123f, .052f, .082f));
                        StriderPiston(arm, V(.19f * s, -.086f, .171f), V(.114f * s, -.089f, .749f), .031f);
                        break;
                    case 2:
                        IskurFork(arm, f, V(.144f * s, .042f, .209f), V(.096f * s, .012f, 1.335f),
                            V(.115f * s, -.107f, .456f), .093f, outward);
                        IskurSpar(arm, f, V(.126f * s, .091f, .193f), V(.183f * s, .084f, .827f), .066f, .029f, .046f);
                        break;
                    case 3:
                        for (int i = -1; i <= 1; i += 2)
                            arm.Rib(V(.109f * s, .092f * i, .158f), V(.326f * s, .271f * i, .583f),
                                V(.081f * s, .094f * i, 1.067f), .088f, .063f, f, BroodVein, V(s, i, 0));
                        arm.Rib(V(.129f * s, .016f, .269f), V(.359f * s, .119f, .016f),
                            V(.237f * s, .167f, -.27f), .079f, .067f, f, BroodBronze);
                        break;
                }
            }
            if (f.Faction == 0)
            {
                StriderChannel(arm, V(0, .19f, .251f), V(0, .13f, .598f), Vector3.up, .072f, f);
                CommanderLens(arm, V(0, .139f, .705f), Vector3.forward, .041f, Joint, Glass);
            }
            if (f.Faction == 3) BroodCell(arm, V(0, .188f, .296f), .139f, .223f, .082f, f);
            Articulate(design, arm, pivot, Motion.Gun, tips: tips);
        }

        void CommanderTool(Design design, Vector3 pivot, Finish f)
        {
            var arm = new Forge();
            arm.Loft(0, Joint, f.Plate, .65f, (-.069f, .003f, .104f, .093f),
                (.092f, .018f, .169f, .164f), (.234f, .025f, .182f, .153f),
                (.426f, .006f, .127f, .106f), (.49f, 0, .101f, .091f));
            arm.Tube(V(0, 0, .402f), V(0, 0, .532f), .125f, .107f, Joint, 12, f.Edge);
            Vector3 tip = V(0, 0, .683f);
            arm.Tube(V(0, 0, .501f), tip, .092f, .057f, Steel, 10, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wrist = V(s * .079f, 0, .477f);
                switch (f.Faction)
                {
                    case 0:
                        Vector3 knuckle = V(s * .156f, .009f, .635f);
                        arm.Tube(wrist, knuckle, .069f, .051f, f.Plate, 8, f.Edge);
                        arm.Tube(knuckle, V(s * .078f, -.057f, .793f), .054f, .017f, Joint, 8, f.Core);
                        arm.Tube(knuckle, knuckle + Vector3.right * (.062f * s), .044f, .038f, Steel, 8, Warning);
                        StriderPiston(arm, V(s * .146f, -.048f, .18f), wrist, .032f);
                        MantlePlate(arm, V(s * .155f, 0, .081f), V(s * .141f, 0, .402f), Vector3.right * s, .141f, .094f, .036f, f.Plate, f.Edge);
                        break;
                    case 1:
                        DriveBlade(arm, f, s, (-.238f, .178f, .294f, .021f, .032f), (.15f, .132f, .204f, .107f, .172f),
                            (.541f, .118f, .102f, .064f, .114f), (.89f, .091f, -.041f, .019f, .027f));
                        arm.Tube(wrist, V(s * .151f, -.093f, .62f), .04f, .046f, Joint, 8, f.Edge);
                        arm.Tube(V(s * .151f, -.093f, .62f), V(s * .074f, -.067f, .811f), .041f, .012f, ThreaderCable);
                        break;
                    case 2:
                        IskurSpar(arm, f, wrist, V(s * .079f, .028f, .853f), .075f, .022f, .042f, Vector3.right * s);
                        IskurFork(arm, f, V(-.129f, s * .087f, .34f), V(-.234f, s * .264f, -.103f),
                            V(-.154f, s * .069f, .054f), .092f, Vector3.left);
                        break;
                    case 3:
                        arm.Rib(wrist, V(.314f * s, .04f, .643f), V(.078f * s, -.052f, .975f), .094f, .073f, f, BroodBronze);
                        arm.Rib(V(s * .128f, .013f, .176f), V(.267f * s, -.22f, .436f),
                            V(.059f * s, -.108f, .824f), .085f, .069f, f, BroodVein);
                        break;
                }
            }
            if (f.Faction == 0)
                StriderChannel(arm, V(0, .178f, .128f), V(0, .106f, .428f), Vector3.up, .057f, f);
            if (f.Faction == 2)
            {
                MantlePlate(arm, V(-.211f, 0, -.044f), V(-.191f, 0, .638f), Vector3.left,
                    .244f, .082f, .041f, f.Plate, f.Edge, false);
                IskurSpar(arm, f, V(-.253f, 0, .002f), V(-.243f, 0, .638f), .056f, .026f, .019f, Vector3.left);
            }
            if (f.Faction == 3)
                BroodCell(arm, V(0, .171f, .196f), .138f, .257f, .081f, f);
            Articulate(design, arm, pivot, Motion.Tool, tip: tip);
        }
    }
}
