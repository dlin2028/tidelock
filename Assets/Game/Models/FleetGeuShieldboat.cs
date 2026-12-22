using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuShieldboat(Design design, Spec d, Finish f)
        {
            const float length = 1.62f, keel = .405f, beam = .174f, deck = .192f;
            design.Profile = V(.774f, .68f, 2 / length);
            design.Length = length;
            design.Width = keel + beam;
            design.TwinKeels = P(0, keel);
            Forge b = design.Hull;
            float rail = ServiceHeight(d, design.Profile.y);

            // The crossdeck stops short of the bows and the two waterjets.
            b.Shell(0, Joint, f.Plate, .34f, (.062f, -.045f, .376f, 1.186f),
                (.152f, -.026f, .454f, 1.273f), (deck, -.03f, .432f, 1.25f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * keel;
                GeuKeel(b, f, x, -length + .08f, length, beam);
                GeuCatwalk(b, s * .541f, -.99f, .753f, .164f, rail);
                b.Box(s * .491f, -.094f, .009f, .843f, .164f, .169f, f.Stripe);
                b.Box(x, 1.174f, .074f, .024f, .166f, .174f, f.Stripe);
                b.Box(x, 1.238f, .065f, .011f, .167f, .175f, f.Badge);

                // Louvered turbine covers and paired feeds into the emitter bed.
                float plant = s * .357f;
                b.Loft(plant, f.Plate.Shade(.82f), f.Plate, .42f,
                    (-1.406f, .176f, .083f, .024f), (-1.274f, .2f, .114f, .083f),
                    (-1.135f, .241f, .128f, .12f), (-.858f, .241f, .128f, .12f),
                    (-.738f, .198f, .097f, .062f));
                b.Panel(plant, -.988f, .088f, .117f, .368f, f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 start = V(plant + i * .042f, .265f, -.822f);
                    Vector3 end = V(plant * .69f + i * .042f, .258f, -.47f);
                    b.Tube(start, end, .024f, .024f, f.Conduit);
                    b.Tube(Vector3.Lerp(start, end, .26f), Vector3.Lerp(start, end, .34f),
                        .031f, .031f, Steel);
                }
                b.Shell(plant, f.Plate, f.Edge, .42f, (.165f, .432f, .101f, .33f),
                    (.278f, .411f, .084f, .256f), (.31f, .428f, .072f, .208f));
                b.Panel(plant, .342f, .057f, .082f, .316f, f);
                GeuCase(b, f, plant, .527f, .305f, .054f, .078f, .041f);
                b.Box(plant, .794f, .069f, .021f, deck, deck + .005f, Warning);
            }

            GeuWheelhouse(design, d, f, .435f, .198f, .281f, deck);
            GeuShieldboatEmitter(design, f, -.295f, deck);
            GeuMount(design, d, f, 0, V(0, deck, 1.032f), .186f, .414f, rise: .088f);
            GeuMount(design, d, f, 1, V(0, deck, -1.034f), .16f, .318f, rise: .114f);
        }

        private void GeuShieldboatEmitter(Design design, Finish f, float z, float deck)
        {
            Forge b = design.Hull;
            // Match the circular bearing to the rotating part after the hull is stretched.
            float aspect = design.Profile.x / design.Profile.z;
            b.Hull(Circle8, 0, z, .516f, .516f * aspect, deck - .035f, .292f, f.Plate, f.Edge);
            b.Hull(Circle12, 0, z, .454f, .454f * aspect, .289f, .346f, Steel, Dark);
            var rotor = new Forge();
            rotor.Tube(Vector3.down * .018f, Vector3.up * .041f, .418f, .449f, Joint, 24, Steel);
            rotor.Tube(Vector3.up * .04f, Vector3.up * .058f, .41f, .399f, f.Conduit, 24, f.Core);
            rotor.Tube(Vector3.up * .057f, Vector3.up * .076f, .341f, .325f, Joint, 24, Dark);
            rotor.Shell(0, f.Conduit, f.Core, 1, (.075f, 0, .219f, .219f),
                (.184f, 0, .197f, .197f), (.24f, 0, .153f, .153f));
            rotor.Tube(Vector3.up * .157f, Vector3.up * .185f, .21f, .201f, f.Core, 20);
            rotor.Tube(Vector3.up * .218f, Vector3.up * .255f, .178f, .151f, Steel, 20, f.Core);
            rotor.Shell(0, f.Core, Lamp, 1, (.25f, 0, .119f, .119f),
                (.302f, 0, .094f, .094f), (.336f, 0, .049f, .049f));

            // Six angled coils surround a raised lens, leaving the luminous annulus exposed between them.
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60;
                Vector3 radial = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 foot = radial * .296f + Vector3.up * .061f;
                Vector3 head = radial * .456f + Vector3.up * .288f;
                rotor.Tube(foot, head, .085f, .068f, f.Plate, 8);
                rotor.Tube(Vector3.Lerp(foot, head, .56f), Vector3.Lerp(foot, head, .71f),
                    .084f, .08f, Warning, 8);
                rotor.Hull(Chamfer, head.x, head.z, .137f, .088f, .246f, .334f, Joint, f.Edge, .18f, yaw);
                rotor.Box(head.x, head.z, .104f, .053f, .333f, .344f, Dark, yaw);
                rotor.Box(head.x, head.z, .087f, .029f, .343f, .355f, f.Core, yaw);
            }
            Articulate(design, rotor, V(0, .346f, z), Motion.Beacon);
        }
    }
}
