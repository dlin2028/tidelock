using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllHunter(Design design, Spec d, Finish f)
        {
            const float axle = .49f;
            design.Width = .66f;
            design.Length = 1.04f;
            design.Contact = (Plume.Tire, axle, .103f);
            var body = design.Hull;
            body.Loft(0, f.Carbon, BroodMuscle, .86f,
                (-.97f, .359f, .068f, .059f), (-.73f, .325f, .261f, .119f),
                (-.45f, .321f, .326f, .166f), (-.088f, .331f, .229f, .137f),
                (.318f, .348f, .322f, .179f), (.566f, .331f, .258f, .146f),
                (.746f, .292f, .085f, .057f));
            body.Shell(0, f.Plate, BroodBronze, .72f,
                (.341f, .335f, .308f, .349f), (.461f, .355f, .306f, .292f),
                (.523f, .364f, .232f, .223f));
            for (int s = -1; s <= 1; s += 2)
            {
                XebyllHunterRoller(design, f, s, -1, axle);
                XebyllHunterRoller(design, f, s, 1, axle);
                body.Rib(V(s * .16f, .384f, .047f), V(s * .445f, .625f, -.396f),
                    V(s * .112f, .375f, -1.044f), .111f, .095f, f, f.Stripe);
                body.Rib(V(s * .224f, .357f, -.404f), V(s * .465f, .445f, -.675f),
                    V(s * .261f, .41f, -.971f), .062f, .054f, f, f.Edge);
                XebyllBundle(body, V(s * .206f, .366f, -.29f), V(s * .272f, .419f, .275f), .017f);
                for (int i = 0; i < 3; i++)
                {
                    float z = .112f - i * .123f;
                    body.Rib(V(s * .146f, .316f, z), V(s * .342f, .36f, z - .012f),
                        V(s * .327f, .225f, z - .112f), .043f, .038f, f, BroodBronze);
                }
            }

            // The soft dorsal sac expands between the two rigid wing cases.
            var sac = new Forge();
            BroodCell(sac, Vector3.zero, .189f, .334f, .119f, f);
            Articulate(design, sac, V(0, .474f, -.448f), Motion.Pulse);
            XebyllHunterHead(design, f, V(0, .565f, .362f));
        }

        private void XebyllHunterRoller(Design design, Finish f, int side, int end, float axle)
        {
            float z = end * .486f;
            Vector3 hub = V(side * axle, .22f, z);
            var body = design.Hull;
            body.Tube(V(side * .208f, .33f, z), hub, .089f, .067f, Joint);
            XebyllJacket(body, f, V(side * .193f, .387f, z * .5f), V(side * .59f, .603f, z * .61f),
                V(side * .505f, .474f, z * 1.24f), .103f, .069f, Vector3.up, glazed: end > 0);
            body.Rib(V(side * .481f, .463f, z * .96f), V(side * .628f, .541f, z * 1.49f),
                V(side * .55f, .29f, z * 1.78f), .084f, .057f, f, f.Badge);

            var roller = new Forge();
            Vector3 axis = Vector3.right * side;
            roller.Tube(-axis * .092f, axis * .086f, .18f, .168f, f.Carbon, 16, BroodMuscle);
            roller.Tube(axis * .081f, axis * .119f, .097f, .066f, BroodBronze, 10, BroodTeal);
            // Curled claws form a continuous tread around each joint.
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + .25f * end * side) * Mathf.PI / 4;
                Vector3 radial = V(0, Mathf.Sin(angle), Mathf.Cos(angle));
                Vector3 tangent = Vector3.Cross(radial, Vector3.right);
                roller.Rib(axis * .085f + radial * .075f, axis * .119f + radial * .204f,
                    axis * .057f + radial * .159f + tangent * .134f, .051f, .03f, f, f.Edge, axis);
                Vector3 pad = radial * .182f + tangent * .03f;
                roller.Tube(pad - axis * .098f, pad + axis * .074f, .023f, .025f, BroodBronze, 6);
            }
            MountWheel(design, roller, hub, side * .119f, f);
        }

        private void XebyllHunterHead(Design design, Finish f, Vector3 root)
        {
            design.Hull.Tube(root - Vector3.up * .108f, root, .213f, .158f, Joint, 14, f.Edge);
            var head = new Forge();
            Vector3 hinge = V(0, .186f, .087f);
            head.Shell(0, f.Carbon, f.Plate, .79f, (-.018f, 0, .156f, .154f),
                (.116f, -.024f, .265f, .231f), (.228f, -.046f, .264f, .19f),
                (.314f, -.087f, .146f, .118f));
            head.Rib(V(0, .295f, -.029f), V(0, .41f, -.174f), V(0, .201f, -.356f),
                .079f, .041f, f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                head.Rib(V(s * .169f, .13f, .048f), V(s * .537f, .095f, .408f),
                    V(s * .126f, .181f, .792f), .103f, .077f, f, f.Badge);
                head.Rib(V(s * .314f, .133f, .363f), V(s * .241f, .104f, .429f),
                    V(s * .189f, .122f, .52f), .039f, .04f, f, f.Edge);
                head.Rib(V(s * .199f, .117f, .072f), V(s * .394f, .314f, .128f),
                    V(s * .303f, .292f, -.243f), .092f, .06f, f, f.Stripe);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 eye = V(s * (.15f + .049f * i), .229f - .009f * i, .089f - i * .012f);
                    Vector3 sight = V(s * .022f, .025f, .071f);
                    float radius = .043f - i * .007f;
                    head.Tube(eye, eye + sight, radius * 1.25f, radius, f.Carbon, 10, BroodBronze);
                    head.Tube(eye + sight, eye + sight * 1.2f, radius * .86f, radius * .65f, BroodTeal, 10, f.Core);
                }
            }
            Articulate(design, head, root, Motion.Traverse);

            var throat = new Forge();
            throat.Loft(0, BroodMuscle, f.Plate, .85f,
                (-.089f, 0, .094f, .087f), (.092f, 0, .123f, .118f),
                (.281f, 0, .076f, .073f), (.451f, 0, .061f, .05f));
            for (int i = 0; i < 3; i++)
            {
                float z = .118f + i * .084f, r = .123f - i * .021f;
                throat.Tube(V(0, 0, z), V(0, 0, z + .031f), r, r * .97f, BroodBronze, 12);
            }
            Vector3 tip = V(0, 0, .628f);
            throat.Tube(V(0, 0, .403f), V(0, 0, .59f), .069f, .052f, f.Carbon, 10);
            throat.Tube(V(0, 0, .553f), V(0, 0, .617f), .068f, .057f, f.Edge, 10, Joint);
            throat.Tube(V(0, 0, .617f), tip, .041f, .037f, BroodTeal, 10, f.Carbon);
            Articulate(design, throat, root + hinge, Motion.Gun, axis: hinge, tip: tip);
        }
    }
}
