using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static float BatteryGun(Forge bed, Forge mount, Forge cradle, Forge barrel, Finish f)
        {
            HowitzerBreech(barrel, f);
            barrel.Tube(V(0, 0, .303f), V(0, 0, .984f), .065f, .058f, Piston, 16);
            float length;
            switch (f.Faction)
            {
                case 1:
                    length = RivenMortarTube(barrel, f);
                    RivenDetail(bed, mount, cradle, barrel, f);
                    break;
                case 2:
                    length = ZenithTube(barrel, f);
                    ZenithDetail(bed, mount, cradle, barrel, f);
                    break;
                case 3:
                    length = AshMortarTube(barrel, f);
                    AshMortarDetail(bed, mount, cradle, barrel, f);
                    break;
                default:
                    length = HighBatteryTube(barrel, f);
                    HighBatteryDetail(bed, mount, cradle, barrel, f);
                    break;
            }
            return length;
        }

        const float HighBatteryLength = 3.79f;

        static float HighBatteryTube(Forge b, Finish f)
        {
            const float length = HighBatteryLength;
            Vector3 At(float z) => V(0, 0, z);
            b.Tube(At(.947f), At(1.009f), .099f, .099f, Joint, 16, Steel);
            b.Tube(At(.995f), At(1.638f), .096f, .073f, f.Plate, 16);
            b.Tube(At(1.62f), At(1.686f), .078f, .075f, Steel, 16, Joint, structural: true);
            b.Tube(At(1.677f), At(2.392f), .069f, .062f, f.Plate.Shade(.89f), 16);
            b.Tube(At(2.348f), At(2.428f), .072f, .067f, Steel, 16, Joint);
            b.Tube(At(2.417f), At(length - .271f), .061f, .049f, f.Plate.Shade(.77f), 16);
            for (int i = 0; i < 2; i++)
            {
                float z = length - .644f + i * .054f;
                b.Tube(At(z), At(z + .027f), .057f, .057f, f.Edge, 16);
            }
            FieldMuzzleBrake(b, f, At(length), .078f);
            return length;
        }

        static float RivenMortarTube(Forge b, Finish f)
        {
            const float length = 2.84f;
            Vector3 At(float z) => V(0, 0, z);
            b.Tube(At(.944f), At(2.083f), .091f, .066f, f.Plate, 12);
            b.Tube(At(2.071f), At(2.608f), .068f, .055f, Steel, 12);
            // The open web and its high spine bridge the two barrel bands.
            b.Tube(At(.945f), At(1.045f), .139f, .135f, f.Edge, 8, Joint);
            b.Tube(At(2.004f), At(2.098f), .095f, .091f, f.Edge, 8, Joint);
            b.Loft(0, Joint, f.Edge, .21f,
                (.959f, .094f, .087f, .041f), (1.15f, .287f, .072f, .041f),
                (1.89f, .176f, .047f, .029f), (2.065f, .055f, .052f, .028f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Node(int i) => V(s * (.053f - .003f * i),
                    i % 2 == 0 ? .046f : .289f - .019f * (i - 1), 1.03f + i * .12f);
                for (int i = 0; i < 8; i++)
                    b.Tube(Node(i), Node(i + 1), .021f, .021f, Steel, 6);
            }
            b.Tube(At(2.526f), At(2.602f), .073f, .101f, Joint, 8, Steel);
            b.Hull(Chamfer, 0, 2.606f, .143f, .033f, -.092f, .092f, f.Plate, f.Edge, .042f, structural: true);
            b.Hull(Chamfer, 0, 2.776f, .127f, .036f, -.099f, .099f, Joint, f.Edge, .042f, structural: true);
            for (int s = -1; s <= 1; s += 2)
                b.Box(0, 2.695f, .083f, .102f, .081f * s - .018f, .081f * s + .018f, Steel);
            MuzzleCrown(b, At(length), .085f, .061f, .029f, f.Carbon, Steel);
            return length;
        }

        static float ZenithTube(Forge b, Finish f)
        {
            const float length = 3.43f;
            Vector3 At(float z) => V(0, 0, z);
            b.Tube(At(.95f), At(3.308f), .065f, .036f, f.Edge, 12);
            b.Tube(At(.954f), At(1.099f), .109f, .122f, Joint, 8, f.Conduit);
            // Swept ceramic cheeks taper to a long exposed steel tip.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(s * .101f, .037f, 1.041f);
                IskurSpar(b, f, root, V(s * .038f, 0, 2.76f), .105f, .023f, .112f);
                IskurSpar(b, f, root, V(s * .298f, .21f, .667f), .121f, .018f, .065f);
                b.Tube(V(s * .06f, -.049f, 1.093f), V(s * .028f, -.029f, 2.468f),
                    .029f, .012f, f.Conduit, 8);
            }
            b.Tube(At(2.737f), At(2.805f), .062f, .059f, f.Plate, 8, Joint);
            b.Tube(At(3.238f), At(3.393f), .056f, .043f, f.Plate, 8, Steel, structural: true);
            MuzzleCrown(b, At(length), .044f, .031f, .037f, f.Conduit, f.Edge, 12);
            return length;
        }

        static float AshMortarTube(Forge b, Finish f)
        {
            const float length = 2.92f;
            Vector3 At(float z) => V(0, 0, z);
            b.Tube(At(.949f), At(2.69f), .112f, .063f, f.Carbon, 16);
            // Curved heat returns loop out of the jacket and rejoin beneath the muzzle bell.
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f;
                Vector3 outboard = V(Mathf.Sin(a), Mathf.Cos(a), 0);
                b.Rib(At(1.025f) + .087f * outboard, At(1.308f) + .393f * outboard,
                    At(2.513f) + .068f * outboard, .061f, .045f, f, f.Edge, outboard, .36f);
            }
            b.Tube(At(.95f), At(1.108f), .123f, .159f, f.Plate, 16, BroodBronze);
            b.Tube(At(1.089f), At(1.29f), .158f, .106f, f.Plate, 16);
            for (int i = 0; i < 4; i++)
            {
                float z = 1.387f + .207f * i, r = .133f - .008f * i;
                b.Tube(At(z), At(z + .069f), r, r - .018f, BroodBronze, 16, Joint);
            }
            b.Tube(At(2.444f), At(2.589f), .112f, .081f, f.Plate, 16, f.Edge);
            return length;
        }
    }
}
