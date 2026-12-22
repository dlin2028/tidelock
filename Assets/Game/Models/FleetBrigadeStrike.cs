using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeStrike(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            const float nose = 1.36f, beam = .182f, height = .117f, span = 1.45f;
            design.Profile = V(.953f, .846f, 1.174f);
            design.Length = (nose + 1.14f) * .5f;
            design.Width = span;
            b.Loft(0, f.Carbon, f.Plate, .41f,
                (-.98f, .027f, .047f, .018f), (-.71f, .015f, .134f, .076f),
                (-.49f, 0, beam, height), (.42f, 0, beam, height),
                (.91f, -.013f, .127f, .077f), (nose, -.026f, .019f, .022f));
            AirData(b, f, beam, height, nose, true);
            FlightCabin(b, d.Role, d.Tier, beam, height, nose, f);
            b.Chevrons(0, .34f, height + .003f, .056f, f.Badge, d.Tier);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 shoulder = At(.436f, .026f, .473f);
                Vector3 heel = At(.436f, .026f, -.762f);
                Airfoil(b, At(.09f, .014f, .966f), shoulder, heel, At(.09f, .014f, -.684f),
                    .069f, .041f, f, false);
                FlightPod(b, side * .311f, .042f, -1.14f, .105f, 1.86f, d.Faction, f);

                // Two spars join at each outboard sensor, leaving a triangular opening.
                Vector3 joint = At(1.105f, .071f, -.257f);
                Vector3 front = At(1.105f, .071f, -.081f);
                Vector3 rear = At(1.105f, .071f, -.443f);
                Airfoil(b, shoulder, front, joint, At(.436f, .026f, .168f), .04f, .026f, f, true);
                Airfoil(b, At(.436f, .026f, -.346f), joint, rear, heel, .04f, .026f, f, false);
                Airfoil(b, front, At(span, .113f, -.417f), At(span, .113f, -.556f), rear,
                    .026f, .009f, f, false);

                float x = joint.x;
                b.Loft(x, f.Carbon, f.Plate, .47f,
                    (-.611f, joint.y, .011f, .012f), (-.34f, joint.y, .058f, .049f),
                    (-.138f, joint.y, .063f, .055f), (-.042f, joint.y, .041f, .04f));
                Vector3 lens = At(1.105f, joint.y, -.042f);
                b.Tube(lens, lens + Vector3.forward * .025f, .041f, .036f, f.Edge, 8, Glass);
                b.Tube(lens + Vector3.forward * .024f, lens + Vector3.forward * .037f,
                    .024f, .013f, Glass, 8, f.Core);
                b.Box(x, -.196f, .036f, .023f, .12f, .129f, f.Stripe);

                Vector3 hinge = (rear - heel) * .9f;
                b.Tube(heel, heel + hinge, .012f, .008f, Joint, 8);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 pin = heel + hinge * (.12f + i * .38f);
                    b.Tube(pin, pin + Vector3.forward * .077f, .016f, .009f, f.Edge, 6, Steel);
                }
                var flap = new Forge();
                Airfoil(flap, Vector3.zero, hinge, hinge + Vector3.back * .067f,
                    Vector3.back * .137f, .016f, .008f, f, false);
                Articulate(design, flap, heel, Motion.Aileron, axis: hinge.normalized);
            }

            b.Hull(Chamfer, 0, .026f, .122f, .326f, -.164f, -.081f, Joint, f.Plate);
            b.Box(0, .026f, .084f, .242f, -.17f, -.163f, f.Carbon);
            BrigadePorts(design, d, 0, V(0, -.213f, .026f), Vector3.down, .086f, f);
            BrigadeRack(design, d, 1, V(0, .25f, -.594f), .05f, f, .083f);
        }
    }
}
