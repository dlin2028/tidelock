using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllLeviathan(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            var shell = new Finish(f.Faction, mobile: true, layer: Layer.Naval);
            design.Length = 1.72f;
            design.Width = 1.12f;
            design.Profile = V(.82f, .78f, 2 / design.Length);

            b.Loft(0, f.Carbon, f.Plate, .89f,
                (-1.22f, 0, .12f, .089f), (-.97f, 0, .17f, .121f),
                (-.47f, -.014f, .332f, .207f), (.09f, 0, .468f, .255f),
                (.61f, 0, .527f, .291f), (1.07f, -.018f, .491f, .263f),
                (1.34f, -.051f, .345f, .167f));
            for (int i = 0; i < 5; i++)
            {
                float z = .06f - .236f * i;
                float w = .467f - .069f * i;
                float h = .267f - .031f * i;
                b.Loft(0, Joint, i == 1 ? f.Stripe : shell.Plate, .84f,
                    (z - .23f, h * .49f, w * .77f, h * .42f),
                    (z - .17f, h * .42f, w * .96f, h * .76f),
                    (z, h * .36f, w, h * .73f), (z + .08f, h * .27f, w * .9f, h * .57f));
                b.Rib(V(0, h, z), V(0, h * 1.62f, z - .13f),
                    V(0, h * 1.35f, z - .361f), w * .19f, h * .21f, shell, f.Badge);
            }

            // A breathing sac lies between the armored gill arches.
            var sac = new Forge();
            BroodCell(sac, Vector3.zero, .21f, .334f, .142f, shell);
            Articulate(design, sac, V(0, .305f, .426f), Motion.Pulse);
            b.Loft(0, BroodBronze, shell.Plate, .81f,
                (.685f, .118f, .271f, .153f), (.828f, .12f, .475f, .213f),
                (1.164f, .122f, .441f, .178f), (1.408f, .096f, .297f, .077f));
            b.Loft(0, f.Plate, BroodMuscle, .66f,
                (.91f, -.161f, .374f, .102f), (1.288f, -.184f, .431f, .117f),
                (1.47f, -.176f, .352f, .049f));
            XebyllVents(design, d, f, 0, V(0, -.029f, 1.493f), Vector3.forward, .105f);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                MarineJet(b, s * .236f, -.062f, -.804f, .087f, BroodBronze);
                b.Rib(P(.238f, -.083f, -.63f), P(.454f, -.117f, -.26f),
                    P(.49f, -.038f, .54f), .107f, .12f, f, BroodBronze, blunt: .69f);
                for (int i = 0; i < 4; i++)
                {
                    float z = .792f - i * .181f;
                    float x = .532f - i * .013f;
                    b.Rib(P(.163f, .242f, z), P(x, .311f, z - .091f),
                        P(x, .018f, z - .295f), .115f, .076f, shell, f.Edge, blunt: .28f);
                    b.Tube(P(x * .77f, .185f, z - .12f), P(x, .052f, z - .216f),
                        .044f, .032f, BroodTeal, 8, f.Core);
                }
                b.Rib(P(.373f, -.029f, .988f), P(.68f, -.118f, 1.435f),
                    P(.234f, -.092f, 1.72f), .153f, .134f, shell, f.Badge);
                b.Rib(P(.113f, .285f, .836f), P(.435f, .261f, 1.079f),
                    P(.356f, .1f, 1.425f), .094f, .078f, f, f.Stripe);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 eye = P(.492f - .038f * i, .151f, 1.062f + .103f * i);
                    float r = .046f - .006f * i;
                    b.Tube(eye - P(.094f, .038f, .073f), eye, r * 1.51f, r, Joint, 10, Dark);
                    b.Tube(eye, eye + P(.021f, .013f, .017f), r * .8f, r * .63f, BroodTeal, 10, f.Core);
                }
            }
            XebyllLeviathanFins(design, f, shell);
        }

        private void XebyllLeviathanFins(Design design, Finish f, Finish shell)
        {
            var fins = new Forge();
            var tail = new Forge();
            tail.Loft(0, f.Carbon, shell.Plate, .88f,
                (-.375f, 0, .078f, .025f), (-.247f, 0, .231f, .072f),
                (-.095f, 0, .182f, .107f), (.074f, 0, .104f, .08f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                Airfoil(fins, P(.351f, 0, .32f), P(1.075f, -.058f, -.208f),
                    P(1.11f, -.053f, -.343f), P(.374f, 0, -.28f), .082f, .017f, f, true);
                fins.Rib(P(.337f, .013f, .278f), P(.853f, .087f, .064f),
                    P(1.12f, -.053f, -.36f), .092f, .065f, shell, f.Badge);
                fins.Rib(P(.411f, .038f, -.043f), P(.734f, -.012f, -.099f),
                    P(.968f, -.109f, -.431f), .071f, .046f, shell, BroodBronze);
                Airfoil(tail, P(.052f, 0, -.033f), P(.69f, .066f, -.427f),
                    P(.733f, .082f, -.56f), P(.063f, 0, -.344f), .071f, .018f, shell, true);
                tail.Rib(P(.066f, .012f, -.06f), P(.508f, .047f, -.134f),
                    P(.736f, .082f, -.56f), .11f, .069f, f, f.Stripe);
            }
            Articulate(design, fins, V(0, -.081f, .365f), Motion.Flap);
            Articulate(design, tail, V(0, 0, -1.16f), Motion.Aileron, axis: Vector3.right);
        }
    }
}
