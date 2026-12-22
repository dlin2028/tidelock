using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuBuggy(Design design, Spec d, Finish f)
        {
            const float axle = .69f, radius = .273f;
            design.Profile = V(.9f, .89f, 1.04f);
            design.Width = .71f;
            design.Length = 1.08f;
            GeuAxles(design, f, .552f, radius, -axle, axle);
            Forge b = design.Hull;

            // Narrow ends leave the suspension exposed on either side of the frame.
            b.Loft(0, f.Plate.Shade(.74f), f.Plate, .37f,
                (-.997f, .312f, .262f, .077f), (-.916f, .316f, .313f, .132f),
                (-.467f, .316f, .327f, .132f), (-.284f, .328f, .392f, .156f),
                (.316f, .328f, .392f, .156f), (.592f, .326f, .305f, .129f),
                (.938f, .32f, .267f, .077f), (1.002f, .309f, .23f, .052f));
            b.Tube(V(-.363f, .239f, 1.036f), V(.363f, .239f, 1.036f), .034f, .034f, Joint, 8, Steel);

            // A raked windscreen meets the roll cage just ahead of the gun ring.
            b.Shell(0, Glass, Glass, .38f, (.446f, .195f, .328f, .387f),
                (.681f, .131f, .241f, .214f));
            b.Shell(0, Joint, f.Plate, .32f, (.454f, -.245f, .335f, .209f),
                (.681f, -.185f, .246f, .199f));
            b.Shell(0, f.Plate, f.Plate.Shade(1.09f), .41f, (.664f, -.011f, .268f, .38f),
                (.699f, -.011f, .27f, .38f), (.718f, -.017f, .238f, .347f));
            GeuMount(design, d, f, 0, V(0, .718f, -.111f), .236f, .952f, rise: .048f);

            // A full-size spare rides flat in the rear rack, below the turret sweep.
            const float spare = -.716f;
            float depth = radius * design.Profile.y / design.Profile.z;
            b.Shell(0, Dark, Dark, 1, (.439f, spare, .235f, depth * .86f),
                (.473f, spare, radius, depth), (.584f, spare, radius, depth),
                (.622f, spare, .235f, depth * .86f));
            b.Hull(Circle12, 0, spare, .162f, depth * .595f, .617f, .634f, Steel, f.Plate);
            b.Post(0, spare, .628f, .664f, .069f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hoop = V(s * .245f, .68f, .306f);
                Vector3 brace = V(s * .255f, .67f, -.324f);
                b.Tube(V(s * .321f, .424f, .52f), hoop, .029f, .022f, f.Edge, 8);
                b.Tube(hoop, brace, .022f, .022f, f.Edge, 8);
                b.Tube(brace, V(s * .295f, .413f, -.803f), .023f, .03f, Joint, 8);
                b.Tube(V(s * .374f, .36f, -.297f), hoop, .021f, .017f, Joint, 6);
                b.Tube(V(s * .189f, .251f, .894f), V(s * .268f, .239f, 1.036f),
                    .027f, .026f, Steel, 8, structural: true);
                b.Tube(V(s * .182f, .342f, .965f), V(s * .182f, .342f, 1.021f),
                    .045f, .039f, Joint, 10, Lamp);
                b.Tube(V(s * .204f, .335f, -.973f), V(s * .204f, .335f, -1.009f),
                    .031f, .028f, Joint, 8, Hot);
                GeuCase(b, f, s * .405f, -.054f, .247f, .112f, .227f, .167f);
                b.Box(s * .141f, .205f, .034f, .096f, .717f, .722f, f.Stripe);
                b.Quad(V(s * .168f, .447f, .65f), V(s * .168f, .437f, .711f),
                    V(0, .415f, .847f), V(0, .426f, .783f), f.Badge, Vector3.up);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * axle;
                    b.Tube(V(s * .273f, .38f, z), V(s * .498f, .611f, z),
                        .02f, .019f, Joint, 6, structural: true);
                }
            }

            b.BeginCloseUp();
            b.Box(0, 1.004f, .114f, .006f, .271f, .351f, Dark);
            for (int i = -2; i <= 2; i++)
                b.Box(i * .041f, 1.012f, .008f, .006f, .273f, .348f, Steel);
            b.Tube(V(0, .454f, .577f), V(0, .681f, .341f), .012f, .01f, Joint, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                float strap = s * .183f;
                b.Box(strap, spare, .018f, .141f, .621f, .632f, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Tube(V(strap, .626f, spare + end * .137f), V(strap, .424f, spare + end * .23f),
                        .015f, .015f, f.Edge, 6);
                    float z = end * axle;
                    StriderPiston(b, V(s * .303f, .423f, z * .82f), V(s * .436f, .285f, z), .034f);
                }
            }
        }
    }
}
