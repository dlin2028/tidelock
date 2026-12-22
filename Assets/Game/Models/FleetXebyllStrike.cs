using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllStrike(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            design.Profile = V(.957f, .826f, 1.154f);
            design.Length = 1.34f;
            design.Width = 1.64f;
            b.Loft(0, f.Carbon, f.Plate, .79f,
                (-1.18f, .025f, .046f, .032f), (-.83f, .02f, .134f, .081f),
                (-.42f, .018f, .213f, .134f), (.08f, 0, .268f, .176f),
                (.54f, 0, .207f, .148f), (.86f, -.007f, .155f, .116f),
                (1.15f, -.061f, .081f, .066f), (design.Length, -.122f, .025f, .021f));
            FlightCabin(b, d.Role, d.Tier, .18f, .151f, design.Length, f);
            AirData(b, f, .231f, .147f, design.Length, true);
            BroodOptic(b, V(0, -.088f, 1.125f), V(0, -.153f, 1.315f), .037f);

            // A single exposed reservoir feeds the ventral drop port.
            BroodCell(b, V(0, .185f, .077f), .168f, .246f, .079f, f);
            b.Shell(0, BroodMuscle, BroodBronze, .79f,
                (-.268f, .077f, .113f, .126f), (-.211f, .077f, .16f, .334f),
                (-.124f, .062f, .216f, .451f), (-.053f, .041f, .219f, .427f));
            XebyllVents(design, d, f, 0, V(0, -.298f, .077f), Vector3.down, .081f);

            const float turret = -.412f;
            b.Shell(0, Joint, BroodBronze, .78f,
                (.083f, turret, .18f, .235f), (.154f, turret, .154f, .156f),
                (.194f, turret, .114f, .114f));
            XebyllMouth(design, d, f, 1, V(0, .215f, turret), .51f);
            XebyllHatch(b, V(0, .114f, -.746f), .081f, .12f, .046f, f);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                b.Rib(At(.139f, .069f, .73f), At(.333f, .187f, .114f),
                    At(.151f, .083f, -.554f), .072f, .052f, f, BroodBronze, blunt: .28f);
                for (int i = -1; i <= 1; i++)
                {
                    float z = .077f + i * .151f;
                    b.Rib(At(.136f, .179f, z), At(.374f, .016f, z - .066f),
                        At(.104f, -.224f, z - .04f), .036f, .023f, f, BroodBronze,
                        Vector3.right * s, .41f);
                }

                // The outer wings turn forward and rise to hooked tips.
                Vector3 elbow = At(.73f, -.082f, .206f);
                Vector3 trailing = At(.73f, -.082f, -.503f);
                Vector3 wrist = At(1.439f, .09f, .578f);
                Vector3 hinge = At(1.439f, .09f, .257f);
                Vector3 point = At(design.Width, .195f, .824f);
                Airfoil(b, At(.126f, .032f, .674f), elbow, trailing, At(.126f, .032f, -.557f),
                    .091f, .043f, f, false);
                Airfoil(b, elbow, wrist, hinge, trailing, .043f, .021f, f, true);
                Airfoil(b, wrist, point, point + Vector3.back * .096f, hinge, .021f, .008f, f, false);
                b.Rib(elbow, At(1.178f, -.018f, .35f), wrist, .058f, .031f, f, BroodBronze, blunt: .38f);
                b.Rib(wrist, At(1.625f, .154f, .722f), point, .047f, .023f, f, f.Stripe);
                XebyllWingSensor(b, f, At(.73f, -.067f, .296f), .081f, .652f);

                var aileron = new Forge();
                Vector3 axis = hinge - trailing;
                Airfoil(aileron, Vector3.zero, axis, axis + Vector3.back * .067f,
                    Vector3.back * .142f, .018f, .009f, f, false);
                b.Tube(trailing, hinge, .012f, .006f, FieldRubber);
                Articulate(design, aileron, trailing, Motion.Aileron, axis: axis.normalized);

                FlightPod(b, s * .427f, -.012f, -1.038f, .111f, 1.569f, d.Faction, f);
                FlightFin(b, s, .427f, .045f, -.825f, .296f, d.Faction, f);
                Airfoil(b, At(.081f, .022f, -.632f), At(.915f, .093f, -1.136f),
                    At(.915f, .093f, -1.248f), At(.081f, .022f, -.995f), .035f, .012f, f, true);
            }
        }
    }
}
