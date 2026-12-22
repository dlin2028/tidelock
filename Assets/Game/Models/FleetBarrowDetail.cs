using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void BarrowDetail(Forge body, Forge mount, Forge cradle, Forge barrel, Finish f, float length, float r)
        {
            for (int side = -1; side <= 1; side += 2)
                BarrowRunningBoards(body, f, side);
            BarrowElevationDrive(mount, f);
            BarrowRecoilGear(cradle, f, length);
            BarrowJacket(barrel, f, length, r);
        }

        static void BarrowRunningBoards(Forge b, Finish f, int side)
        {
            Vector3 At(float x, float y, float z) => V(side * x, y, z);

            // Match the four fixed hubs of the short rear bogie. Leave the tread shoes free.
            const float pitch = .484f * 1.43f / 3;
            for (int i = 0; i < 4; i++)
            {
                float hub = -.344f + (i - 1.5f) * pitch;
                float bearing = hub + (i % 2 == 0 ? .059f : -.059f);
                b.Tube(At(.917f, .158f, hub), At(.903f, .321f, bearing), .023f, .032f, f.Plate, 5);
                b.Tube(At(.883f, .321f, bearing), At(.931f, .321f, bearing), .038f, .032f, Joint, 6, Steel);
                b.Tube(At(.906f, .158f, hub), At(.946f, .158f, hub), .039f, .023f, f.Edge, 7, Joint);
            }

            // Slotted boarding step behind the front wheel and folding mirrors on the fender.
            for (int end = -1; end <= 1; end += 2)
            {
                float z = .291f + end * .101f;
                b.Tube(At(.348f, .324f, z), At(.564f, .239f, z), .025f, .017f, Joint, 5);
                b.Box(side * .514f, z, .093f, .015f, .232f, .265f, Steel);
            }
            for (int i = 0; i < 4; i++)
                b.Box(side * (.439f + .051f * i), .291f, .017f, .099f, .25f, .267f, f.Plate);

            b.Tube(At(.413f, .517f, .664f), At(.517f, .622f, .647f), .013f, .009f, Joint, 6);
            b.Box(side * .519f, .647f, .039f, .013f, .61f, .693f, f.Plate, side * 13);
            var mirror = new Alloy(.22f, .327f, .351f, metal: .81f, roughness: .18f);
            b.Box(side * .516f, .633f, .031f, .004f, .618f, .685f, mirror, side * 13);
            b.Tube(At(.091f, .551f, .892f), At(.167f, .569f, .865f), .009f, .006f, Joint, 5);
            b.Tube(At(.044f, .569f, .866f), At(.238f, .569f, .86f), .006f, .006f, Dark, 4);

            // Recessed locker lids have separate hinges and a raised pull.
            for (int end = -1; end <= 1; end += 2)
            {
                b.Box(side * (.679f + end * .066f), -.564f, .027f, .015f, .55f, .575f, Steel);
                float x = .679f + end * .047f;
                b.Tube(At(x, .562f, -.318f), At(x, .59f, -.334f), .009f, .008f, Joint, 5);
            }
            b.Tube(At(.632f, .59f, -.334f), At(.726f, .59f, -.334f), .008f, .008f, Steel, 6);
        }

        static void BarrowElevationDrive(Forge b, Finish f)
        {
            // A handwheel beside the panoramic sight drives the elevation gearbox.
            Vector3 hub = V(-.283f, .192f, -.198f);
            Vector3 Rim(int i)
            {
                float angle = i * Mathf.PI / 6;
                return hub + .084f * V(0, Mathf.Cos(angle), Mathf.Sin(angle));
            }
            b.Tube(hub + Vector3.right * .074f, hub, .053f, .038f, Joint, 8, Steel);
            b.Tube(hub, hub + Vector3.left * .018f, .026f, .02f, f.Edge, 6, Steel);
            for (int i = 0; i < 12; i++)
            {
                b.Tube(Rim(i), Rim(i + 1), .009f, .009f, f.Edge, 4);
                if (i % 4 == 0) b.Tube(hub, Rim(i), .009f, .006f, Steel, 4);
            }
            b.Tube(Rim(8), Rim(8) + Vector3.left * .048f, .012f, .013f, Joint, 6, f.Plate);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 axis = Vector3.right * side;
                Vector3 bearing = V(.241f * side, .338f, .032f);
                b.Tube(bearing - axis * .006f, bearing + axis * .013f, .032f, .026f, Joint, 8, Steel);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * .4f;
                    Vector3 bolt = bearing + .068f * V(0, Mathf.Sin(a), Mathf.Cos(a));
                    b.Tube(bolt - axis * .014f, bolt + axis * .002f, .011f, .01f, Steel, 4, f.Edge);
                }
            }
        }

        static void BarrowRecoilGear(Forge b, Finish f, float length)
        {
            // The return cylinder and its rod sit on the fixed portion of the elevating cradle.
            Vector3 Top(float z) => V(0, .184f, z);
            float nose = .157f * length;
            b.Loft(0, Joint, f.Plate, .35f,
                (-.127f, .116f, .04f, .034f), (-.071f, .133f, .052f, .047f),
                (.281f, .128f, .049f, .054f), (.336f, .109f, .038f, .026f));
            b.Tube(Top(-.176f), Top(.338f), .061f, .053f, f.Plate, 12, Joint);
            b.Tube(Top(.257f), Top(nose), .028f, .028f, Piston, 10);
            b.Loft(0, Steel, f.Plate, .47f, (nose - .039f, .153f, .028f, .058f),
                (nose, .145f, .048f, .078f), (nose + .065f, .094f, .04f, .033f));
            for (int end = -1; end <= 1; end += 2)
            {
                float z = .104f + .173f * end;
                b.Box(0, z, .049f, .024f, .071f, .157f, f.Plate);
                b.Tube(Top(z - .023f), Top(z + .023f), .066f, .065f, Steel, 10);
            }

            b.BeginCloseUp();
            b.Tube(Top(-.168f), Top(-.207f), .063f, .044f, Joint, 10, Steel);
            b.Tube(Top(-.2f), Top(-.224f), .027f, .02f, f.Edge, 6);
            b.Tube(Top(.333f), Top(.404f), .046f, .041f, Dark, 10, Steel);
            b.Tube(Top(nose - .091f), Top(nose), .041f, .043f, f.Plate, 10, Joint);

            // A separate direct sight stays parallel to the gun through elevation.
            Vector3 Sight(float z) => V(-.139f, .143f, z);
            b.Tube(V(-.073f, .038f, .227f), Sight(.196f), .027f, .019f, Steel, 6);
            b.Tube(V(-.066f, .036f, .392f), Sight(.38f), .026f, .018f, f.Plate, 6);
            b.Tube(Sight(.134f), Sight(.396f), .026f, .032f, f.Carbon, 10);
            b.Tube(Sight(.388f), Sight(.463f), .034f, .046f, f.Plate, 10, Joint);
            b.Tube(Sight(.46f), Sight(.473f), .036f, .035f, Steel, 10, Glass);
            b.Tube(Sight(.154f), Sight(.106f), .03f, .035f, Joint, 8, Glass);
        }

        static void BarrowJacket(Forge b, Finish f, float length, float r)
        {
            // The split jacket and its clamp rails travel with the barrel during recoil.
            Vector3 At(float t) => V(0, 0, t * length);
            b.Tube(At(.375f), At(.574f), r * 1.087f, r * .978f, f.Plate.Shade(.87f), 16);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 front = At(.574f) + Vector3.right * (side * .967f * r);
                Vector3 back = At(.375f) + Vector3.right * (side * 1.075f * r);
                b.Tube(back, front, .011f, .009f, Joint, 5);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 clamp = Vector3.Lerp(back, front, .08f + .42f * i);
                    b.Box(clamp.x, clamp.z, .017f, .024f, -.019f, .019f, f.Edge);
                }
            }
            b.Tube(At(.373f), At(.387f), r * 1.14f, r * 1.14f, Steel, 12);
            b.Tube(At(.564f), At(.579f), r * 1.039f, r * 1.007f, Joint, 12, Steel);
            b.Tube(At(.884f), At(.903f), r * .866f, r * .873f, Steel, 12, Joint);
        }
    }
}
