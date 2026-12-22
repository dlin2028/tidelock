using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static readonly Alloy RainCopper = new Alloy(.71f, .384f, .193f, metal: .67f, roughness: .46f);

        void CopperRain(Design design, Spec d, Finish f)
        {
            const float length = 3.81f;
            var bearing = V(0, .699f, .044f);
            var hinge = V(0, .898f, .068f);
            CopperRainBed(design, d, f, bearing);
            var mount = new Forge();
            CopperRainCarriage(mount, hinge, f);
            var cradle = new Forge();
            var slide = new Forge();
            CopperRainCradle(cradle, slide, f);
            var tube = new Forge();
            CopperRainGun(tube, f, length);
            Articulate(design, mount, bearing, Motion.Traverse);
            Articulate(design, slide, bearing + hinge, Motion.Rammer, axis: hinge, tip: Vector3.forward * .116f);
            Articulate(design, cradle, bearing + hinge, Motion.Housing, axis: hinge);
            Articulate(design, tube, bearing + hinge, Motion.Gun, axis: hinge, tip: Vector3.forward * length);
        }

        void CopperRainBed(Design design, Spec d, Finish f, Vector3 bearing)
        {
            var b = design.Hull;
            // The longitudinal bunker ties the paired radiator wings to the central bearing.
            SiteSlab(b, Chamfer, .956f, 1.184f, .079f);
            b.Hull(Chamfer, 0, -.028f, .831f, 1.143f, .058f, .203f, Footing, Steel, .069f);
            b.Loft(0, Joint, f.Plate.Shade(.84f), .24f,
                (-1.069f, .267f, .602f, .153f), (-.771f, .327f, .68f, .216f),
                (-.399f, .334f, .717f, .234f), (.479f, .334f, .717f, .234f),
                (.735f, .326f, .652f, .224f), (1.116f, .199f, .531f, .091f));
            // A recessed air intake lies between the two sloping forward buttresses.
            b.Hull(Chamfer, 0, .959f, .386f, .19f, .172f, .378f, Steel, f.Plate, .092f);
            b.Box(0, 1.145f, .32f, .017f, .2f, .333f, Dark);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.164f, .313f, .012f, .259f + .041f * i, .273f + .041f * i, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .532f * s;
                b.Loft(x, f.Plate.Shade(.7f), f.Plate, .32f,
                    (.484f, .309f, .165f, .205f), (.672f, .351f, .177f, .247f),
                    (.805f, .343f, .178f, .23f), (1.144f, .229f, .134f, .127f),
                    (1.191f, .218f, .112f, .079f));
                b.Hull(Chamfer, x, .738f, .124f, .116f, .519f, .598f, Joint, f.Edge, .13f);
                b.Panel(x, .739f, .086f, .073f, .601f, f);
                b.Box(x, 1.18f, .094f, .021f, .211f, .279f, Joint);
                b.Box(x, 1.204f, .061f, .006f, .238f, .259f, Lamp);
                b.Box(.183f * s, 1.177f, .013f, .013f, .194f, .347f, f.Plate);

                float fan = .86f * s;
                b.Hull(Chamfer, fan, -.039f, .172f, .211f, .362f, .491f, Joint, Steel);
                VentFan(design, V(fan, .541f, -.046f), .147f, f);
                b.Box(fan, .397f, .132f, .159f, .503f, .562f, Joint);
                b.Panel(fan, .399f, .097f, .144f, .562f, f);
                // The forward and aft heat exchangers feed the main coolant ring.
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 At(float offset, float y, float z) => V(s * offset, y, z * end - .046f);
                    Vector3 root = At(.888f, .483f, .302f);
                    Vector3 elbow = At(.888f, .607f, .302f);
                    Vector3 bend = At(.73f, .607f, .302f);
                    b.Tube(root, elbow, .036f, .035f, RainCopper, 10);
                    b.Tube(elbow, bend, .036f, .036f, RainCopper, 10);
                    b.Tube(bend, At(.571f, .527f, .241f), .037f, .032f, RainCopper, 10);
                    b.Tube(At(.883f, .606f, .302f), At(.846f, .606f, .302f), .043f, .043f, Joint, 10, Steel);
                    b.Tube(At(.888f, .54f, .302f), At(.888f, .566f, .302f), .052f, .05f, Steel, 8, Joint);
                }
                // Sealed hoist doors sit on the rear apron, below the rotating frame.
                b.Hull(Chamfer, s * .251f, -.867f, .242f, .216f, .382f, .562f, Joint, f.Plate, .08f);
                b.Box(s * .25f, -.863f, .205f, .163f, .556f, .575f, Steel);
                b.Box(s * .25f, -.864f, .188f, .149f, .57f, .586f, f.Plate);
                b.Box(s * .119f, -.887f, .025f, .076f, .583f, .593f, Joint);
                b.Box(s * .119f, -.887f, .009f, .058f, .589f, .605f, Steel);
                b.Hull(Chamfer, s * .566f, -.878f, .088f, .229f, .321f, .544f, Steel, f.Plate);
                ServiceDecks(design, d, b, f, s, .63f, -1.032f, -.763f, .262f, 4);
                GeuCatwalk(b, s * .603f, -1.043f, -.681f, .543f, ServiceHeight(d));
            }
            b.Hull(Circle12, 0, bearing.z, .698f, .698f, .484f, .596f, Steel, f.Edge, .055f);
            b.Hull(Circle12, 0, bearing.z, .628f, .628f, .591f, .674f, Joint, Steel, .044f);
            b.Hull(Circle12, 0, bearing.z, .583f, .583f, .666f, bearing.y, RainCopper, Joint, .042f);
            for (int i = 0; i < 36; i++)
            {
                float angle = i * 10f;
                float a = angle * Mathf.Deg2Rad;
                b.Box(.623f * Mathf.Sin(a), .623f * Mathf.Cos(a) + bearing.z,
                    .021f, .018f, .607f, .661f, i % 9 == 0 ? Warning : f.Plate, angle);
            }
        }

        // A rolled beam in the vertical plane. Its flanges pick up highlights around the open webs.
        static void RainGirder(Forge b, Vector3 a, Vector3 c, float width, float depth, Alloy web, Alloy flange)
        {
            Vector3 up = Vector3.Cross(c - a, Vector3.right).normalized;
            void Plate(float w, float y, float h, Alloy finish)
            {
                Vector3 x = Vector3.right * w, n = up * h;
                Vector3 p = a + y * up, q = c + y * up;
                b.Quad(p - x + n, p + x + n, q + x + n, q - x + n, finish, up);
                b.Quad(p - x - n, p + x - n, q + x - n, q - x - n, finish, -up);
                b.Quad(p + x + n, q + x + n, q + x - n, p + x - n, finish, x);
                b.Quad(p - x + n, q - x + n, q - x - n, p - x - n, finish, -x);
                b.Quad(p - x + n, p + x + n, p + x - n, p - x - n, finish, a - c);
                b.Quad(q - x + n, q + x + n, q + x - n, q - x - n, finish, c - a);
            }
            Plate(width * .46f, 0, depth * .84f, web);
            Plate(width, depth * .9f, depth * .13f, flange);
            Plate(width, -depth * .9f, depth * .13f, flange);
        }

        static void CopperRainCarriage(Forge b, Vector3 hinge, Finish f)
        {
            b.Hull(Circle12, 0, 0, .548f, .548f, -.011f, .059f, Joint, f.Plate, .043f);
            b.Hull(Circle12, 0, 0, .496f, .496f, .057f, .093f, Steel, f.Carbon, .052f);
            b.Hull(Chamfer, 0, 0, .228f, .373f, .088f, .106f, Joint, Dark, .077f);
            for (int i = -5; i <= 5; i++)
                b.Box(0, i * .062f, .204f, .016f, .105f, .119f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .393f * s;
                Vector3 outer = s * Vector3.right;
                Vector3 eye = hinge + Vector3.right * x;
                Vector3 heel = V(x, .176f, -.571f), toe = V(x, .176f, .669f);
                RainGirder(b, heel - Vector3.forward * .073f, toe + Vector3.forward * .073f, .114f, .092f,
                    Joint, f.Plate);
                RainGirder(b, heel, eye, .073f, .091f, f.Plate, f.Edge);
                RainGirder(b, toe, eye, .071f, .091f, f.Plate, f.Edge);
                RainGirder(b, V(x, .432f, -.339f), V(x, .432f, .456f), .059f, .045f, Joint, f.Plate);
                RainGirder(b, V(x, .19f, .042f), V(x, .439f, -.329f), .041f, .036f, f.Plate, Steel);
                RainGirder(b, V(x, .19f, .042f), V(x, .439f, .45f), .041f, .036f, f.Plate, Steel);
                b.Hull(Chamfer, x, .058f, .091f, .221f, .634f, .811f, f.Plate, f.Edge, .221f);
                b.Tube(eye - outer * .261f, eye + outer * .063f, .086f, .086f, Steel, 16, Joint);
                b.Tube(eye - outer * .068f, eye + outer * .093f, .139f, .136f, f.Plate, 16, Joint);
                b.Tube(eye + outer * .091f, eye + outer * .116f, .103f, .098f, RainCopper, 16, Steel);
                b.Tube(eye + outer * .113f, eye + outer * .139f, .064f, .052f, Steel, 8, Joint);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 foot = end < 0 ? heel : toe;
                    b.Tube(foot - outer * .101f, foot + outer * .121f, .081f, .084f, Steel, 10, Joint);
                    b.Tube(foot + outer * .119f, foot + outer * .14f, .057f, .043f, f.Edge, 8, Joint);
                    Vector3 jack = foot + outer * .085f;
                    Vector3 head = eye + outer * .051f + V(0, -.113f, end * .04f);
                    b.Tube(jack, head, .031f, .029f, Piston, 10);
                    b.Tube(jack, Vector3.Lerp(jack, head, .472f), .052f, .047f, f.Plate, 12, Joint);
                    b.Tube(Vector3.Lerp(jack, head, .39f), Vector3.Lerp(jack, head, .471f),
                        .056f, .055f, RainCopper, 10, Joint);
                }
            }
            // Crossmembers close the truss only at the feet, below the recoil envelope.
            b.Box(0, .684f, .404f, .045f, .121f, .219f, f.Plate, structural: true);
            b.Box(0, -.573f, .405f, .054f, .152f, .246f, f.Plate, structural: true);
            b.Loft(-.462f, Joint, f.Plate, .22f,
                (-.56f, .279f, .056f, .056f), (-.392f, .351f, .097f, .172f),
                (-.223f, .349f, .088f, .147f), (-.138f, .296f, .042f, .049f));
            b.Post(-.507f, -.336f, .449f, .843f, .041f, Steel);
            b.Post(-.507f, -.336f, .508f, .726f, .065f, f.Plate);
            b.Tube(V(.264f, .438f, .063f), V(.486f, .438f, .063f), .102f, .087f, Steel, 16, Joint);
            b.Tube(V(.479f, .438f, .063f), V(.535f, .438f, .063f), .065f, .057f, RainCopper, 12, Joint);
            b.BeginCloseUp();
            SightHead(b, f, V(-.507f, .834f, -.336f), .182f);
            b.Box(-.526f, -.479f, .053f, .013f, .356f, .421f, Glass);
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 10; i++)
            {
                float t = i * Mathf.PI * .2f;
                Vector3 a = hinge + V(.484f * s, .121f * Mathf.Cos(t), .121f * Mathf.Sin(t));
                b.Tube(a, a + Vector3.right * (.011f * s), .011f, .01f, Steel, 6);
            }
        }

        static void CopperRainCradle(Forge b, Forge slide, Finish f)
        {
            Vector3 Axis(float z) => Vector3.forward * z;
            b.Tube(Axis(-.168f), Axis(.381f), .167f, .153f, f.Plate, 20, Joint);
            b.Tube(Axis(.374f), Axis(.918f), .155f, .128f, f.Plate, 20, Steel);
            b.Tube(Axis(.907f), Axis(.985f), .143f, .136f, Joint, 20, Steel, structural: true);
            b.Loft(0, f.Carbon, f.Plate, .29f,
                (-.21f, -.118f, .121f, .059f), (.073f, -.155f, .164f, .104f),
                (.604f, -.146f, .136f, .082f), (.936f, -.112f, .082f, .054f));
            // The recuperator rides over the jacket. Its sliding crosshead runs between the end stops.
            Vector3 Top(float z) => V(0, .228f, z);
            b.Tube(Top(-.373f), Top(.189f), .082f, .074f, f.Plate, 16, Steel);
            b.Tube(Top(-.396f), Top(-.347f), .079f, .091f, Steel, 12, Joint);
            b.Tube(Top(.176f), Top(.869f), .038f, .038f, Piston, 12);
            b.Tube(Top(.858f), V(0, .092f, .937f), .055f, .062f, Steel, 10);
            slide.Tube(Top(.406f), Top(.585f), .066f, .066f, Joint, 12, Steel);
            slide.Tube(Top(.428f), Top(.486f), .07f, .07f, RainCopper, 12, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .174f;
                // Laminate the counterweights to either side of the breech and leave its path open.
                RainGirder(b, V(x, .138f, -.565f), V(x, -.024f, .125f), .046f, .074f, Steel, f.Plate);
                b.Loft(x, Joint, f.Plate, .34f,
                    (-.626f, .137f, .044f, .114f), (-.583f, .122f, .077f, .176f),
                    (-.378f, .092f, .072f, .159f), (-.267f, .073f, .049f, .089f));
                for (int i = 0; i < 3; i++)
                {
                    float z = -.55f + .061f * i;
                    b.Box(x, z, .081f, .021f, -.043f, .31f - i * .015f, i == 1 ? f.Stripe : f.Plate);
                }
                b.Tube(V(x, .221f, -.633f), V(x, .221f, -.352f), .024f, .024f, Steel, 10, RainCopper);
                b.Box(0, .168f * s, .063f, .031f, .126f, .239f, Steel);
                b.Tube(Top(.166f * s - .03f), Top(.166f * s + .03f), .086f, .087f, RainCopper, 12);
                Vector3 front = V(.119f * s, -.087f, .823f);
                Vector3 rear = V(.173f * s, -.138f, -.088f);
                b.Tube(rear, front, .033f, .029f, Piston, 10);
                b.Tube(rear, Vector3.Lerp(rear, front, .593f), .058f, .048f, Steel, 12, Joint);
                b.Tube(front - V(.06f * s, 0, 0), front + V(.046f * s, 0, 0), .054f, .054f, f.Plate, 12, Steel);
            }
            // A toothed quadrant follows the tube past the fixed elevation drive.
            Vector3 Rim(int i, float radius) => V(.273f, -radius * Mathf.Cos(i * .091f), -radius * Mathf.Sin(i * .091f));
            for (int i = -2; i < 19; i++)
            {
                if (i % 4 == 0)
                    RainGirder(b, V(.273f, 0, 0), Rim(i, .376f), .018f, .023f, Steel, f.Plate);
                b.Tube(Rim(i, .37f), Rim(i + 1, .37f), .031f, .031f, Steel, 6, structural: true);
            }
            b.BeginCloseUp();
            for (int i = -2; i < 19; i++)
                b.Tube(Rim(i, .393f), Rim(i, .411f), .013f, .011f, RainCopper, 5);
            Vector3 Sight(float z) => V(-.226f, .159f, z);
            b.Tube(V(-.104f, .078f, .172f), Sight(.173f), .033f, .031f, Steel, 8);
            b.Tube(V(-.099f, .059f, .483f), Sight(.469f), .028f, .025f, Steel, 8);
            b.Tube(Sight(.047f), Sight(.562f), .041f, .047f, Joint, 12);
            b.Tube(Sight(.487f), Sight(.61f), .054f, .071f, f.Plate, 12, Steel);
            b.Tube(Sight(.603f), Sight(.618f), .057f, .056f, Joint, 12, Glass);
            b.Tube(Sight(.063f), Sight(.029f), .048f, .044f, Steel, 10, Glass);
        }

        static void CopperRainGun(Forge b, Finish f, float length)
        {
            Vector3 At(float z) => V(0, 0, z);
            b.Loft(0, Joint, Steel, .241f,
                (-.401f, 0, .075f, .093f), (-.352f, 0, .099f, .134f),
                (-.219f, 0, .099f, .133f), (-.169f, 0, .091f, .107f));
            b.Tube(At(-.242f), At(1.182f), .112f, .104f, Piston, 20);
            b.Tube(At(1.155f), At(1.261f), .147f, .143f, Joint, 20, Steel);
            b.Tube(At(1.246f), At(2.268f), .136f, .097f, f.Plate, 20);
            b.Tube(At(2.247f), At(2.354f), .106f, .092f, Steel, 20, Joint);
            b.Tube(At(2.339f), At(3.448f), .082f, .064f, f.Plate.Shade(.74f), 20);
            // External heat paths terminate at a collector, well behind the brake.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(.11f * s, .051f, 1.199f);
                Vector3 shoulder = V(.186f * s, .091f, 1.365f);
                Vector3 bend = V(.133f * s, .068f, 2.051f);
                Vector3 drain = V(.086f * s, .033f, 2.256f);
                b.Tube(root, shoulder, .034f, .029f, RainCopper, 10, structural: true);
                b.Tube(shoulder, bend, .029f, .022f, RainCopper, 10);
                b.Tube(bend, drain, .022f, .029f, RainCopper, 10, structural: true);
                Vector3 saddle = Vector3.Lerp(shoulder, bend, .465f);
                b.Tube(At(saddle.z), saddle, .036f, .034f, Steel, 8);
                b.Tube(saddle - Vector3.forward * .031f, saddle + Vector3.forward * .031f,
                    .036f, .036f, Joint, 10, Steel);
            }
            // Deep baffles with open exhaust windows and a single recessed bore.
            b.Tube(At(length - .443f), At(length - .359f), .078f, .114f, Steel, 16, Joint);
            for (int i = 0; i < 3; i++)
            {
                float z = length - .364f + .146f * i, w = .176f - .012f * i;
                b.Hull(Chamfer, 0, z, w, .029f, -.116f, .116f, f.Carbon, Steel, .085f, structural: true);
            }
            for (int s = -1; s <= 1; s += 2)
                b.Box(0, length - .216f, .092f, .155f, .101f * s - .021f, .101f * s + .021f, Steel, structural: true);
            MuzzleCrown(b, At(length), .094f, .0443f, .044f, Joint, f.Edge);
            for (int i = 0; i < 4; i++)
            {
                Vector3 stud = V(i < 2 ? -.11f : .11f, i % 2 == 0 ? -.078f : .078f, length - .047f);
                b.Tube(stud, stud + Vector3.forward * .015f, .013f, .011f, f.Edge, 6);
            }
            b.Box(0, -.397f, .06f, .015f, -.064f, .071f, f.Plate);
            b.Tube(At(1.248f), At(1.283f), .146f, .145f, RainCopper, 16);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * .25f;
                Vector3 point = V(.127f * Mathf.Cos(a), .127f * Mathf.Sin(a), 1.162f);
                b.Tube(point, point - Vector3.forward * .021f, .011f, .012f, Steel, 6);
            }
            b.Tube(At(3.056f), At(3.142f), .079f, .079f, Joint, 16);
            b.Hull(Chamfer, 0, 3.103f, .043f, .047f, .064f, .142f, f.Plate, Steel);
            b.Box(0, 3.053f, .028f, .008f, .093f, .127f, Glass);
        }
    }
}
