using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void HighBatteryDetail(Forge bed, Forge mount, Forge cradle, Forge barrel, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                HighBatteryApron(bed, f, s);
                HighBatteryShield(mount, f, s);
            }

            // A cage protects the panoramic sight without obscuring its forward lenses.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = -.37f + s * .092f;
                mount.Tube(V(-.37f + s * .029f, .611f, -.208f), V(x, .699f, -.208f), .014f, .011f, Steel, 6);
                mount.Tube(V(x, .696f, -.208f), V(x, .837f, -.208f), .011f, .011f, Steel, 6);
            }
            mount.Tube(V(-.469f, .835f, -.208f), V(-.271f, .835f, -.208f), .012f, .012f, f.Plate, 6);
            HighBatteryInstruments(cradle, f);
            HighBatteryJacket(barrel, f);
        }

        static void HighBatteryApron(Forge b, Finish f, int s)
        {
            // Armored lamps flank the front grille. Thin vertical bars stand proud of the glass.
            float x = s * .434f;
            b.Hull(Chamfer, x, .887f, .085f, .053f, .209f, .323f, Joint, f.Plate, .092f);
            b.Box(x, .938f, .068f, .009f, .229f, .293f, f.Carbon);
            b.Box(x, .948f, .055f, .005f, .249f, .277f, Lamp);
            for (int j = -1; j <= 1; j++)
                b.Box(x + j * .041f, .955f, .006f, .009f, .225f, .296f, Steel);

            // A recessed folding pull and two hinge straps on each sealed magazine cover.
            x = .167f * s;
            b.Hull(Chamfer, x, -.802f, .063f, .102f, .428f, .451f, Steel, f.Carbon, .16f);
            b.Box(x, -.802f, .033f, .07f, .45f, .454f, Joint);
            b.Tube(V(x, .47f, -.864f), V(x, .47f, -.74f), .013f, .013f, f.Edge, 8);
            for (int j = -1; j <= 1; j += 2)
            {
                b.Box(x, -.802f + j * .061f, .019f, .015f, .451f, .477f, Steel);
                b.Box(.373f * s, -.802f + j * .146f, .046f, .021f, .433f, .446f, f.Edge);
                b.Box(.338f * s, -.802f + j * .146f, .009f, .01f, .445f, .45f, Joint);

                // Return line and gland follow the existing hydraulic jack down to its anchor.
                Vector3 top = V(.899f * s, .408f, .124f * j), foot = V(1.053f * s, .142f, .174f * j);
                Vector3 At(float t) => Vector3.Lerp(top, foot, t);
                b.Tube(At(.503f), At(.598f), .052f, .049f, Steel, 8, Joint);
                Vector3 elbow = V(.977f * s, .418f, .115f * j);
                Vector3 bend = At(.31f) + V(.068f * s, .031f, 0);
                b.Tube(top, elbow, .016f, .015f, Steel, 6);
                b.Tube(elbow, bend, .014f, .014f, f.Carbon, 6);
                b.Tube(bend, At(.448f), .014f, .018f, Joint, 6);
                Vector3 face = foot + Vector3.forward * (.058f * j);
                b.Tube(face, face + Vector3.forward * (.016f * j), .029f, .028f, Joint, 6, f.Edge);

                // Wrapped steel shoes and exposed anchor heads on the foundation blocks.
                float edge = s * 1.15f, z = j * .153f;
                b.Box(edge, z, .019f, .064f, -.035f, .058f, Joint);
                b.Tube(V(edge, .02f, z), V(edge + .028f * s, .02f, z), .025f, .024f, Steel, 6, f.Edge);
            }
            b.Hull(Chamfer, 1.033f * s, 0, .076f, .049f, .119f, .152f, Joint, Steel, .16f);
            b.Box(1.033f * s, 0, .049f, .014f, .15f, .156f, Warning);

            // Emergency release beside the two doors on the rear apron.
            b.Box(.405f * s, -1.134f, .067f, .028f, .162f, .298f, Joint);
            b.Box(.405f * s, -1.163f, .046f, .018f, .179f, .266f, f.Plate);
            b.Box(.405f * s, -1.182f, .037f, .009f, .218f, .24f, Warning);
        }

        static void HighBatteryShield(Forge b, Finish f, int s)
        {
            // Follow the rake of the splinter shield. The inner edge clears the balancing cylinder.
            Vector3 Face(float x, float y, float depth) =>
                V(s * (.361f + x), .421f + y, .259f - .222f * y + depth);
            Vector3 normal = V(0, .222f, 1);
            Vector3 Corner(int i, float scale, float depth)
            {
                Vector2 p = Chamfer[i % Chamfer.Length];
                return Face(.096f * p.x * scale, .142f * p.y * scale, depth);
            }
            for (int i = 0; i < Chamfer.Length; i++)
            {
                Vector3 a = Corner(i, 1, -.008f), c = Corner(i + 1, 1, -.008f);
                Vector3 u = Corner(i, .86f, .019f), v = Corner(i + 1, .86f, .019f);
                b.Quad(a, c, v, u, Steel, normal);
                b.Face(Face(0, 0, .019f), u, v, f.Plate.Shade(.74f), normal);
                if (i % 2 == 1)
                {
                    Vector3 bolt = Vector3.Lerp(Face(0, 0, .019f), (u + v) * .5f, .86f);
                    b.Tube(bolt - normal * .003f, bolt + normal * .012f, .013f, .012f, Joint, 6, f.Edge);
                }
            }
            for (int j = -1; j <= 1; j += 2)
                b.Quad(Face(0, .049f, .021f), Face(j * .054f, .003f, .021f),
                    Face(j * .054f, -.023f, .021f), Face(0, .023f, .021f), f.Badge, normal);
        }

        static void HighBatteryInstruments(Forge b, Finish f)
        {
            b.BeginCloseUp();
            // Hard lines bend around the return cylinder, clear of the sliding collar.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 lead = V(.091f * s, .145f, .134f);
                Vector3 bend = V(.082f * s, .123f, .444f);
                b.Tube(V(.047f * s, .151f, .083f), lead, .025f, .019f, Joint, 8, Steel);
                b.Tube(lead, bend, .014f, .014f, Steel, 8);
                b.Tube(bend, V(.016f * s, .103f, .508f), .017f, .02f, Joint, 8);
                b.Tube(V(.081f * s, .124f, .411f), V(.056f * s, .018f, .411f), .01f, .014f, f.Plate, 6);
                // Retaining bolts on the rear counterweight stack.
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 pin = V(.154f * s, .072f + j * .057f, -.482f);
                    b.Tube(pin, pin + Vector3.back * .022f, .026f, .022f, Joint, 6, Steel);
                }
            }
            Vector3 scope = V(-.242f, .164f, .054f);
            b.Tube(scope + Vector3.back * .043f, scope + Vector3.forward * .043f, .043f, .043f, f.Plate, 10, Steel);
            void Adjuster(Vector3 axis)
            {
                b.Tube(scope, scope + axis * .058f, .027f, .023f, Steel, 8);
                b.Tube(scope + axis * .054f, scope + axis * .079f, .034f, .032f, Joint, 10, f.Edge);
            }
            Adjuster(Vector3.up);
            Adjuster(Vector3.left);
        }

        static void HighBatteryJacket(Forge b, Finish f)
        {
            // The muzzle reference mirror and its reader ride the same recoiling tube.
            b.Hull(Chamfer, 0, 1.106f, .061f, .094f, .076f, .179f, f.Plate, f.Edge, .19f);
            const float mirror = HighBatteryLength - .457f;
            b.Hull(Chamfer, 0, mirror, .053f, .049f, .044f, .165f, Joint, f.Plate, .21f);
            b.Tube(V(0, 0, mirror - .055f), V(0, 0, mirror + .056f), .065f, .067f, f.Plate, 16, Steel);
            b.Tube(V(0, 0, 1.218f), V(0, 0, 1.273f), .099f, .096f, f.Stripe, 16, Joint);
            b.Tube(V(0, .13f, 1.187f), V(0, .13f, 1.214f), .034f, .032f, Joint, 12, Glass);
            b.Box(0, mirror - .047f, .035f, .005f, .097f, .154f, Steel);
            b.Box(0, mirror - .053f, .026f, .003f, .109f, .148f, Glass);
            b.Tube(V(0, 0, 1.49f), V(0, 0, 1.52f), .087f, .086f, Steel, 16, Joint);
            b.Tube(V(0, 0, 1.689f), V(0, 0, 1.708f), .072f, .069f, f.Carbon, 16);
            // Conduit tucked along the taper and retained by split clamps.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 start = V(s * .094f, .012f, .984f), end = V(s * .074f, .012f, 1.609f);
                b.Tube(start, end, .014f, .012f, Steel, 8);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 p = Vector3.Lerp(start, end, i == 0 ? .418f : .834f);
                    b.Box(p.x, p.z, .019f, .017f, -.024f, .043f, f.Plate);
                    b.Tube(p, p + Vector3.right * (s * .028f), .012f, .012f, Joint, 6, f.Edge);
                }
                // Locking studs secure the brake to its collar, behind both open ports.
                const float collar = HighBatteryLength - .342f;
                b.Tube(V(s * .057f, 0, collar), V(s * .09f, 0, collar), .018f, .016f, Joint, 6, Steel);
            }
        }
    }
}
