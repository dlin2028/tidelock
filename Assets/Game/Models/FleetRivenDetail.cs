using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void RivenDetail(Forge bed, Forge mount, Forge cradle, Forge barrel, Finish f)
        {
            RivenAnchorWorks(bed, f);
            RivenElevationDrive(mount, cradle, f);
            RivenTrussFittings(barrel, f);
        }

        static void RivenAnchorWorks(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                // Stiffeners in the open rail webs, with a return line along the inside flange.
                for (int i = 0; i < 4; i++)
                    b.Box(s * .592f, .463f + .162f * i, .143f, .016f, .17f, .302f, f.Plate);
                b.Tube(At(.512f, .238f, .956f), At(.407f, .238f, .899f), .03f, .024f, Steel, 6);
                b.Tube(At(.41f, .238f, .901f), At(.41f, .238f, .413f), .024f, .024f, f.Edge, 8);
                b.Tube(At(.41f, .238f, .444f), At(.41f, .238f, .499f), .037f, .037f, Joint, 8, Steel);
                for (int j = -1; j <= 1; j += 2)
                {
                    // Steel end plates key the beam into the concrete. Lugs sit beside the jack shoes.
                    b.Box(.472f * s, 1.096f * j, .094f, .025f, -.094f, .091f, Joint);
                    b.Box(.472f * s, 1.122f * j, .073f, .013f, -.072f, .074f, Steel);
                    b.Tube(At(.472f, .031f, 1.127f * j), At(.472f, .031f, 1.153f * j),
                        .037f, .028f, f.Plate, 6, f.Edge);
                    b.Box(.862f * s, .527f * j, .017f, .229f, -.061f, .096f, Joint);
                    for (int rib = 0; rib < 4; rib++)
                        b.Box(.884f * s, (.35f + .115f * rib) * j, .017f, .025f, -.068f, .106f, Steel);

                    // A short hydraulic jumper loops from the anchor block to each outer ram.
                    Vector3 port = At(1.027f, .366f, .145f * j);
                    Vector3 bend = At(1.118f, .401f, .278f * j);
                    Vector3 elbow = At(1.066f, .482f, .422f * j);
                    Vector3 seal = At(.987f, .481f, .439f * j);
                    b.Tube(port, bend, .021f, .017f, f.Carbon, 6);
                    b.Tube(bend, elbow, .017f, .017f, f.Carbon, 6);
                    b.Tube(elbow, seal, .017f, .022f, Steel, 6);
                    b.Tube(Vector3.Lerp(elbow, seal, .48f), seal, .029f, .029f, f.Edge, 6);

                    // Two hinge knuckles and two locking dogs per sealed magazine.
                    float z = -.722f + j * .153f;
                    b.Box(.748f * s, z, .041f, .04f, .392f, .436f, Joint);
                    b.Tube(At(.765f, .438f, z - .06f), At(.765f, .438f, z + .06f), .021f, .021f, Steel, 8, f.Edge);
                    b.Box(.443f * s, z, .043f, .024f, .411f, .446f, f.Edge);
                    b.Tube(At(.448f, .44f, z), At(.448f, .461f, z), .016f, .016f, Steel, 6);
                }
                b.Box(.538f * s, -.722f, .074f, .033f, .423f, .432f, Joint);
                b.Tube(At(.49f, .428f, -.722f), At(.49f, .462f, -.722f), .013f, .013f, Steel, 6);
                b.Tube(At(.586f, .428f, -.722f), At(.586f, .462f, -.722f), .013f, .013f, Steel, 6);
                b.Tube(At(.477f, .459f, -.722f), At(.599f, .459f, -.722f), .012f, .012f, f.Edge, 6);
            }
        }

        static void RivenElevationDrive(Forge mount, Forge cradle, Finish f)
        {
            // Fixed reduction housing and output shaft on the starboard A-frame.
            Vector3 Drive(float x) => V(x, .31f, -.09f);
            mount.Tube(Drive(.337f), Drive(.371f), .083f, .081f, f.Plate, 12, Steel);
            mount.Tube(Drive(.369f), Drive(.386f), .064f, .058f, Joint, 10, f.Edge);
            mount.Tube(Drive(.381f), Drive(.405f), .034f, .029f, Steel, 6);
            mount.Tube(V(.383f, .43f, .03f), V(.404f, .43f, .03f), .041f, .034f, Steel, 8, Joint);
            for (int j = -1; j <= 1; j += 2)
            {
                float z = -.116f + .026f * j;
                mount.Tube(V(.341f, .255f, z), V(.37f, .201f, z), .016f, .013f, f.Carbon, 5);
                mount.Tube(V(.37f, .201f, z), V(.341f, .159f, z - .119f), .013f, .016f, f.Carbon, 5);
            }

            cradle.BeginCloseUp();
            // Index pins on the outside of the moving sector, clear of the fixed dial.
            for (int i = -1; i <= 9; i++)
            {
                float a = .17f * i;
                Vector3 p = V(.369f, -.153f * Mathf.Cos(a), -.153f * Mathf.Sin(a));
                cradle.Tube(p - .008f * Vector3.right, p + .016f * Vector3.right, .013f, .012f,
                    i % 3 == 0 ? f.Edge : Joint, 5);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // The exposed shaft ends turn inside the fixed amber bearing caps.
                Vector3 axis = Vector3.right * s;
                cradle.Tube(axis * .355f, axis * .37f, .042f, .036f, Steel, 8, Joint);
                cradle.Tube(axis * .367f, axis * .381f, .024f, .021f, Joint, 6, Steel);
                // Saddle runners meet the guide ring. Tie plates bind the counterweights.
                Vector3 end = V(.076f * s, -.093f, .595f);
                cradle.Tube(V(.112f * s, -.106f, .199f), end, .023f, .017f, Steel, 8);
                cradle.Tube(end, V(.046f * s, -.059f, .752f), .023f, .02f, f.Edge, 6);
                cradle.Box(.218f * s, -.393f, .012f, .085f, .021f, .1f, Joint);
                for (int j = -1; j <= 1; j += 2)
                {
                    float z = -.393f + j * .054f;
                    cradle.Tube(V(.228f * s, .061f, z), V(.242f * s, .061f, z), .021f, .02f, Steel, 6, f.Edge);
                }
            }
        }

        static void RivenTrussFittings(Forge b, Finish f)
        {
            // Continuous lower chords carry the diagonal stays between the octagonal collars.
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .09f, .012f, 1.025f), V(s * .067f, .012f, 2.033f), .023f, .019f, Joint, 6);
            for (int i = 1; i < 8; i++)
            {
                // Each transverse pin passes through both webs. Taper the gussets with the spine.
                bool upper = i % 2 == 1;
                float z = 1.03f + .12f * i;
                float y = upper ? .289f - .019f * (i - 1) : .044f;
                float x = (upper ? .086f : .1f) - .004f * i;
                Vector3 pin = V(0, y, z), axle = Vector3.right * x;
                b.Tube(pin - axle, pin + axle, .022f, .022f, Steel, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 face = pin + s * axle;
                    Vector3 outward = Vector3.right * s;
                    b.Tube(face - outward * .009f, face + outward * .009f, .028f, .024f, f.Edge, 6, f.Badge);
                    if (!upper) continue;
                    Vector3 top = V(.002f * s, .005f, -.035f);
                    Vector3 lower = Vector3.down * .045f;
                    Vector3 width = Vector3.forward * .019f;
                    Vector3 a = face + top, c = face + lower + width;
                    Vector3 d = face + lower - width, e = face - top;
                    Vector3 lip = outward * .023f;
                    b.Quad(a, e, c, d, f.Plate, outward);
                    b.Quad(a, a - lip, e - lip, e, Steel, Vector3.up);
                    b.Quad(e, e - lip, c - lip, c, Joint, Vector3.forward);
                    b.Quad(d, d - lip, a - lip, a, Joint, Vector3.back);
                    b.Quad(c, c - lip, d - lip, d, Joint, Vector3.down);
                }
            }
            // Machined steps beside each collar and the heat band under the square brake.
            Vector3 At(float z) => V(0, 0, z);
            b.Tube(At(1.042f), At(1.089f), .119f, .104f, Steel, 12, Joint);
            b.Tube(At(1.964f), At(2.008f), .077f, .089f, Steel, 12, Joint);
            b.Tube(At(2.389f), At(2.513f), .071f, .068f, f.Plate, 12);
            b.Tube(At(2.493f), At(2.535f), .078f, .076f, f.Edge, 12, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .109f, .061f, 2.624f), V(s * .094f, .061f, 2.774f), .014f, .014f, f.Edge, 6);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 bolt = V(s * .089f, j * .063f, 2.832f);
                    b.Tube(bolt, bolt + Vector3.forward * .007f, .014f, .013f, Steel, 6);
                }
            }
        }
    }
}
