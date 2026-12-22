using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurStrike(Design design, Spec d, Finish f)
        {
            const float beam = .189f, height = .132f, nose = 1.305f;
            design.Profile = V(1, .864f, 1.128f);
            design.Width = 1.318f;
            design.Length = 1.282f;
            Forge b = design.Hull;
            b.Loft(0, f.Edge, f.Plate, .71f,
                (-1.084f, .044f, .038f, .028f), (-.694f, .027f, .125f, .072f),
                (-.318f, .012f, beam, .114f), (.318f, 0, beam, height),
                (.766f, -.008f, .151f, .118f), (1.073f, -.02f, .097f, .074f),
                (nose, -.027f, .074f, .05f));
            FlightCabin(b, d.Role, d.Tier, beam, height, nose, f);
            AirData(b, f, beam, height, nose, true);
            IskurHatch(b, f, 0, .289f, height, .052f / d.Radius);

            IskurStrikeWings(design, f);
            IskurStrikeBay(design, f);
            b.Hull(Circle12, 0, 1.229f, .083f, .079f, -.017f, .044f, f.Badge, Steel, .1f);
            IskurBank(design, d, 1, f, V(0, .048f, 1.229f), .099f, .204f);
        }

        private void IskurStrikeWings(Design design, Finish f)
        {
            const float aft = -.569f, span = 1.26f, rise = .121f;
            Forge b = design.Hull;
            var flaps = new Forge();
            Vector3 pivot = V(0, 0, aft);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 elbow = At(.737f, 0, .014f);
                Vector3 corner = At(.737f, 0, aft);
                Vector3 front = At(span, rise, .475f);
                Vector3 back = At(span, rise, .224f);
                Airfoil(b, At(.089f, 0, .461f), elbow, corner, At(.094f, 0, aft), .067f, .034f, f, false);
                Airfoil(b, elbow, front, back, corner, .034f, .012f, f, true);

                // The forward spar closes the wing around an open triangular sight line.
                IskurSpar(b, f, At(.097f, .024f, .961f), At(span, rise, .436f), .102f, .054f, .032f);
                b.Loft(side * span, f.Badge, f.Plate, .62f,
                    (.131f, rise, .016f, .015f), (.249f, rise, .049f, .044f),
                    (.449f, rise, .058f, .059f), (.533f, rise, .042f, .034f));
                b.Box(side * span, .419f, .037f, .018f, .155f, .181f, f.Stripe);
                IskurOptics(b, f, At(span, rise, .518f), V(0, -.6f, .8f), .04f);
                b.Tube(At(span, rise, .146f), At(span, rise, .12f), .017f, .011f, Steel, 8, Lamp);

                IskurNacelle(b, f, side * .317f, .012f, -1.062f, .345f, .108f);
                FlightFin(b, side, .317f, .074f, -.779f, .319f, 2, f);
                IskurSpar(b, f, At(.102f, .054f, -.515f), At(.308f, .076f, -.81f), .058f, .036f, .021f);

                Vector3 inner = At(.451f, 0, 0), outer = At(.722f, 0, 0);
                b.Tube(pivot + inner, pivot + outer, .012f, .01f, Joint, 6);
                Airfoil(flaps, inner, outer, outer - Vector3.forward * .107f,
                    inner - Vector3.forward * .156f, .017f, .012f, f, false);
                Vector3 hinge = (back - corner) * .87f;
                b.Tube(corner, corner + hinge, .012f, .007f, Joint, 6);
                var aileron = new Forge();
                Airfoil(aileron, Vector3.zero, hinge, hinge - Vector3.forward * .063f,
                    Vector3.back * .104f, .015f, .009f, f, false);
                Articulate(design, aileron, corner, Motion.Aileron, axis: hinge.normalized);
            }
            Articulate(design, flaps, pivot, Motion.Flap);
        }

        private static void IskurStrikeBay(Design design, Finish f)
        {
            Forge b = design.Hull;
            const float z = .036f, lip = -.235f;
            b.Loft(0, f.Edge, f.Plate, .54f,
                (-.603f, -.062f, .038f, .03f), (-.299f, -.123f, .139f, .084f),
                (.317f, -.129f, .141f, .086f), (.623f, -.092f, .036f, .042f));
            b.Box(0, z, .086f, .242f, lip, -.178f, f.Carbon);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .106f;
                b.Hull(Chamfer, x, z, .021f, .27f, lip - .006f, -.162f, f.Badge, Steel);
                b.Box(x, z, .011f, .173f, lip - .009f, lip, Warning);
                for (int end = -1; end <= 1; end += 2)
                    b.Box(x, z + end * .206f, .026f, .019f, lip - .011f, -.192f, f.Edge);
            }
            Socket(design, 0, V(0, lip, z), Vector3.down);
        }
    }
}
