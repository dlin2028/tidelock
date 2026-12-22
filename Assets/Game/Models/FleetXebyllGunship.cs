using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllGunship(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            design.Profile = V(.973f, .93f, 1.137f);
            design.Length = 1.54f;
            design.Width = 1.59f;
            const float nose = 1.22f;
            b.Loft(0, f.Carbon, f.Plate, .75f,
                (-1.36f, .146f, .029f, .033f), (-1.074f, .091f, .143f, .109f),
                (-.697f, .042f, .216f, .138f), (-.245f, .01f, .322f, .207f),
                (.288f, 0, .368f, .225f), (.548f, -.01f, .255f, .17f),
                (.838f, -.022f, .238f, .146f), (1.093f, -.049f, .193f, .102f),
                (nose, -.088f, .086f, .057f));
            FlightCabin(b, d.Role, d.Tier, .19f, .206f, nose, f);
            AirData(b, f, .259f, .202f, nose, false);
            BroodCell(b, V(0, .241f, .052f), .189f, .303f, .107f, f);
            XebyllHatch(b, V(0, .222f, -.41f), .115f, .125f, .079f, f);

            // Separate chin and abdominal sockets leave both turrets free to turn.
            b.Shell(0, Joint, BroodBronze, .72f,
                (-.214f, 1.033f, .153f, .152f), (-.147f, 1.009f, .178f, .194f),
                (-.066f, .976f, .194f, .215f));
            XebyllMouth(design, d, f, 0, V(0, -.251f, 1.033f), .79f);
            b.Shell(0, Joint, BroodBronze, .74f,
                (-.263f, -.21f, .102f, .102f), (-.203f, -.21f, .159f, .219f),
                (-.112f, -.21f, .214f, .318f));
            XebyllMouth(design, d, f, 1, V(0, -.292f, -.21f), .62f);

            var blades = new Forge();
            Vector3 hinge = V(0, .14f, .82f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                Vector3 side = Vector3.right * s;
                void Duct(float x, float z, float radius, Vector3 shoulder)
                {
                    Vector3 rim = At(x - .91f * radius, .057f, z);
                    b.Rib(shoulder, Vector3.Lerp(shoulder, rim, .56f) + Vector3.up * .115f,
                        rim, radius * .438f, .086f, f, f.Edge, blunt: .66f);
                    XebyllBundle(b, shoulder - Vector3.up * .074f, rim - Vector3.up * .047f, .016f);
                    LiftFan(design, s * x, z, radius, d.Faction, f);
                }
                Duct(1.11f, .115f, .48f, At(.248f, .024f, .294f));
                Duct(.717f, -.693f, .357f, At(.173f, .065f, -.428f));
                b.Rib(At(.254f, .029f, -.115f), At(.799f, .124f, -.177f),
                    At(.954f, .066f, -.251f), .094f, .066f, f, BroodBronze, blunt: .54f);

                // Overlapping shoulder plates taper into a raised, segmented tail.
                for (int i = 0; i < 4; i++)
                {
                    float z = .489f - i * .213f;
                    b.Rib(At(.123f, .174f, z), At(.516f, .318f, z - .12f),
                        At(.297f, .053f, z - .384f), .123f, .082f, f,
                        i == 1 ? f.Stripe : f.Edge, side, .23f);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = -.619f - i * .19f;
                    float w = .266f - i * .043f;
                    b.Rib(At(.022f, .176f, z), At(w, .297f, z - .033f),
                        At(w * .77f, .117f, z - .321f), .084f, .056f, f, BroodBronze);
                }
                b.Rib(At(.094f, .124f, -.946f), At(.215f, .365f, -1.154f),
                    At(.039f, .293f, -1.467f), .102f, .056f, f, f.Stripe, side);

                Vector3 elbow = hinge + side * .818f;
                b.Rib(At(.192f, .045f, .418f), At(.637f, .252f, .556f),
                    elbow, .16f, .103f, f, f.Edge, blunt: .58f);
                XebyllBundle(b, At(.231f, .052f, .583f), elbow - side * .054f, .021f);
                XebyllWingSensor(b, f, At(.196f, .025f, 1.086f), .092f, .433f);
                b.Tube(elbow - side * .131f, elbow + side * .114f, .107f, .094f, Joint, 12, BroodBronze);
                b.Tube(elbow + side * .11f, elbow + side * .124f, .064f, .05f, Steel, 10, BroodTeal);

                // Both sickle blades pivot about the same transverse axis.
                blades.Rib(elbow - hinge, At(.929f, .023f, .528f), At(.326f, -.22f, .72f),
                    .132f, .081f, f, f.Stripe);
                blades.Rib(At(.803f, -.013f, .207f), At(.642f, -.09f, .36f),
                    At(.456f, -.207f, .337f), .062f, .044f, f, BroodBronze);
            }
            Articulate(design, blades, hinge, Motion.Flap);
        }
    }
}
