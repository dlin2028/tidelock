using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Floating Meridian
        static void IskurFloatingMeridianDetails(Forge b, Finish f)
        {
            // The shipyard's fenders bridge the lift caissons. Their shoulders climb
            // behind the fans, leaving the forward sections low under the beam.
            var rail = new (float x, float y, float z, float dx, float dz, float depth)[]
            {
                (.870f, .466f, -1.083f, .038f, -.074f, .103f),
                (1.246f, .702f, -.947f, .067f, -.122f, .193f),
                (1.584f, .702f, -.659f, .104f, -.062f, .170f),
                (1.697f, .498f, -.357f, .092f, -.008f, .144f),
                (1.697f, .498f, -.123f, .092f, .008f, .144f),
                (1.582f, .427f,  .165f, .087f, .066f, .126f),
                (1.238f, .427f,  .431f, .077f, .114f, .139f),
                (.870f, .453f,  .673f, .054f, .063f, .095f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(int i, float across, float down)
                {
                    var p = rail[i];
                    return V(side * (p.x + p.dx * across), p.y - down * p.depth, p.z + p.dz * across);
                }
                for (int i = 0; i < rail.Length - 1; i++)
                {
                    Vector3 outboard = (At(i, 1, 0) - At(i, 0, 0)).normalized;
                    void Panel(float a, float h, float c, float k, Alloy paint, Vector3 normal) =>
                        b.Quad(At(i, a, h), At(i + 1, a, h), At(i + 1, c, k), At(i, c, k), paint, normal);
                    Panel(-.64f, 1, -.95f, .18f, f.Edge, -outboard);
                    Panel(-.95f, .18f, -.68f, 0, i == 3 ? Steel : f.Conduit, Vector3.up);
                    Panel(-.68f, 0, .58f, 0, i == 3 ? f.Badge : f.Plate.Shade(1.1f), Vector3.up);
                    Panel(.58f, 0, 1, .34f, i == 3 ? f.Stripe : f.Plate, outboard + Vector3.up);
                    Panel(1, .34f, .97f, .67f, i == 3 ? f.Conduit : f.Carbon, outboard);
                    Panel(.97f, .67f, .64f, 1, f.Edge, outboard + Vector3.down);
                    Panel(.64f, 1, -.64f, 1, Joint, Vector3.down);
                }

                // Two sprung ties take thrust from the stationary annulus.
                for (int end = -1; end <= 1; end += 2)
                {
                    bool aft = end < 0;
                    int index = aft ? 1 : 5;
                    Vector3 Mark(float t, float u) => Vector3.Lerp(At(index, u, 0), At(index + 1, u, 0), t) + Vector3.up * .002f;
                    Vector3 pivot = Mark(.724f, -.04f);
                    Vector3 foot = V(side * 1.385f, .416f, -.24f + end * .268f);
                    Vector3 head = pivot - Vector3.up * (aft ? .094f : .069f);
                    Vector3 Link(float t) => Vector3.Lerp(foot, head, t);
                    b.Tube(foot, Link(.25f), .046f, .037f, f.Edge, 8, Joint);
                    b.Tube(Link(.22f), Link(.66f), .022f, .022f, Piston);
                    b.Tube(Link(.58f), head, .038f, .056f, f.Plate);
                    b.Tube(Link(.57f), Link(.64f), .041f, .041f, f.Stripe);

                    // Flush identification bands, with a narrow return stripe at each end.
                    void Band(float a, float c, Alloy paint) =>
                        b.Quad(Mark(a, -.68f), Mark(a, .58f), Mark(c, .58f), Mark(c, -.68f), paint, Vector3.up);
                    Band(.13f, .19f, f.Badge);
                    Band(.225f, .446f, f.Stripe);
                    Band(.50f, .536f, f.Stripe);
                    b.Tube(pivot - Vector3.up * .012f, pivot + Vector3.up * .013f, .062f, .052f, f.Edge, 10, Joint);
                    b.Tube(pivot + Vector3.up * .011f, pivot + Vector3.up * .018f, .036f, .031f, Steel, 10, f.Core);
                }

                // Central bearing and two cheek blocks tie the guard to the outer rim.
                float x = side * 1.697f;
                for (int j = -1; j <= 1; j += 2)
                    b.Box(side * 1.604f, -.24f + j * .046f, .039f, .022f, .376f, .453f, Steel);
                b.Hull(Circle12, x, -.24f, .091f, .091f, .471f, .523f, f.Edge, f.Plate);
                b.Hull(Circle12, x, -.24f, .067f, .067f, .521f, .539f, f.Carbon, f.Core);
                b.Tube(V(x, .537f, -.24f), V(x, .551f, -.24f), .042f, .036f, Steel, 10, f.Badge);
            }
        }

        // Lattice Envoy
        static void IskurLatticeEnvoyDetails(Forge b, Finish f)
        {
            // Brace each survey mast against the front pivot. The lower tie
            // triangulates the outboard bearing without closing the aperture.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                Vector3 foot = At(.684f, 2.11f, .183f);
                Vector3 bearing = At(1.053f, 2.341f, -.381f);
                Vector3 mast = At(.418f, 2.416f, -.47f);
                Vector3 tie = At(.796f, 2.069f, -.199f);
                IskurFork(b, f, foot, bearing, mast, .075f);
                IskurSpar(b, f, mast, foot, .036f, .054f, .027f);
                b.Tube(tie, bearing, .039f, .027f, Joint, 8);
                b.Tube(tie, Vector3.Lerp(bearing, foot, .51f), .021f, .017f, Steel, 6);
                b.Tube(tie, Vector3.Lerp(bearing, mast, .53f), .021f, .017f, Steel, 6);
                b.Tube(bearing - Vector3.up * .043f, bearing + Vector3.up * .03f, .059f, .055f, f.Edge, 10, f.Plate);
                b.Tube(bearing + Vector3.up * .03f, bearing + Vector3.up * .041f, .031f, .029f, Steel, 8, Joint);
                b.Hull(Chamfer, .684f * s, .179f, .084f, .073f, 2.047f, 2.138f, f.Plate, Steel);
                b.Box(.684f * s, .249f, .057f, .006f, 2.091f, 2.122f, Glass);
            }
        }

        // Sunline
        static void IskurSunlineDetails(Spec d, Forge b, Finish f)
        {
            // Sunline carries each bank of three fans in a single joined wing. The
            // crossmembers run below the service galleries and between the rotor discs.
            float deck = World.AircraftDeckLevel(d);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                float rail = s * 1.333f;
                b.Loft(rail, f.Carbon, Steel, .57f,
                    (-1.354f, .042f, .029f, .022f), (-.951f, -.007f, .075f, .058f),
                    (-.47f, -.014f, .095f, .067f), (0, -.004f, .068f, .057f),
                    (.47f, -.014f, .095f, .067f), (.962f, .002f, .074f, .054f),
                    (1.124f, .048f, .036f, .032f));
                b.Loft(rail, f.Edge, f.Plate, .49f,
                    (-1.372f, .065f, .028f, .027f), (-.942f, .064f, .086f, .084f),
                    (-.471f, .064f, .115f, .099f), (0, .056f, .089f, .082f),
                    (.471f, .064f, .115f, .099f), (.942f, .056f, .089f, .082f),
                    (1.104f, .061f, .066f, .06f), (1.196f, .061f, .024f, .017f));

                // Swept leading edge with a glazed approach light at the knuckle.
                Vector3 bend = At(.96f, .077f, 1.388f);
                IskurSpar(b, f, At(.508f, .119f, 1.184f), bend, .108f, .067f, .059f);
                IskurSpar(b, f, At(1.332f, .068f, 1.103f), bend, .077f, .069f, .061f);
                b.Shell(s * .96f, f.Edge, f.Plate, .58f,
                    (.016f, 1.36f, .077f, .057f), (.076f, 1.378f, .118f, .092f),
                    (.117f, 1.369f, .102f, .074f), (.141f, 1.357f, .068f, .049f));
                b.Hull(Chamfer, s * .96f, 1.453f, .071f, .018f, .059f, .098f, Glass, f.Edge);
                b.Box(s * .96f, 1.471f, .045f, .005f, .072f, .085f, Lamp);
                b.Box(s * .96f, 1.36f, .053f, .015f, .14f, .145f, f.Stripe);

                for (int gap = -1; gap <= 1; gap += 2)
                {
                    float z = gap * .471f;
                    IskurSpar(b, f, At(.596f, .013f, z), At(1.309f, .081f, z), .114f, .066f, .062f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float line = z + k * .109f;
                        b.Tube(At(.603f, .007f, line), At(1.282f, .024f, line), .021f, .014f, Steel, 8);
                        b.Tube(At(.779f, .011f, line), At(.856f, .013f, line), .026f, .024f, f.Conduit, 8);
                    }
                    b.Hull(Chamfer, rail, z, .086f, .136f, .121f, .172f, f.Plate, f.Carbon, .12f);
                    for (int j = -2; j <= 2; j++)
                        b.Box(rail, z + j * .039f, .061f, .01f, .171f, .186f, j == 2 ? f.Stripe : Steel);
                    b.Box(rail, z - .111f, .035f, .007f, .171f, .176f, f.Core);
                }

                // Split stabilizer with an open throat above the aft fan's outer rim.
                Vector3 crest = At(1.392f, .471f, -1.427f);
                IskurFork(b, f, At(1.333f, .112f, -.707f), crest,
                    At(1.333f, .084f, -1.248f), .117f, s * Vector3.right);
                b.Loft(crest.x, f.Edge, f.Plate, .71f,
                    (-1.547f, .487f, .012f, .012f), (-1.456f, .475f, .035f, .034f),
                    (-1.362f, .459f, .031f, .024f), (-1.311f, .446f, .014f, .012f));
                b.Tube(At(1.392f, .487f, -1.53f), At(1.392f, .487f, -1.553f), .016f, .011f, Joint, 8, Hot);

                IskurHatch(b, f, s * .514f, .679f, .223f, .071f / ScaleOf(d));

                // Contrast the landing threshold and launch guides against the graphite deck.
                for (int j = 0; j < 4; j++)
                    b.Box(s * (.047f + .037f * j), -1.384f, .01f, .096f, deck + .006f, deck + .006f, f.Plate);
                for (int j = 0; j < 3; j++)
                    b.Box(s * .182f, .689f + .168f * j, .012f, .051f, deck + .007f, deck + .007f, f.Plate, -s * 35);
            }

            // Stencilled 04 on the bow beyond the launch chevrons.
            void Paint(float x, float z, float w, float h) =>
                b.Box(x, 1.438f + z, w, h, deck + .006f, deck + .006f, f.Plate);
            for (int end = -1; end <= 1; end += 2)
            {
                Paint(-.068f, end * .071f, .043f, .011f);
                Paint(-.068f + end * .033f, 0, .01f, .054f);
            }
            Paint(.033f, .047f, .01f, .035f);
            Paint(.101f, .039f, .011f, .043f);
            Paint(.068f, -.021f, .045f, .011f);
            Paint(.101f, -.057f, .011f, .025f);
        }

        // Skyline Relay
        static void IskurSkylineRelayDetails(Forge b, Finish f)
        {
            // Retain the six mounting flats for the finder and yoke. Each
            // telescope has a recessed primary and a three-vane secondary.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 120 * i, 0);
                Vector3 centre = turn * V(0, 2.042f, 1.018f);
                Vector3 sight = turn * V(0, .292f, .956f).normalized;
                Vector3 right = turn * Vector3.right;
                Vector3 top = Vector3.Cross(sight, right);
                Vector3 Axis(float t) => centre + sight * t;

                // Folded ceramic glare hood with a dark inner bevel and an exposed metal rim.
                Vector3 Corner(int j)
                {
                    float a = (j % 6) * Mathf.PI / 3;
                    return right * Mathf.Cos(a) + top * Mathf.Sin(a);
                }
                for (int j = 0; j < 6; j++)
                {
                    Vector3 u = Corner(j), v = Corner(j + 1);
                    void Band(float back, float r0, float front, float r1, Alloy paint, Vector3 normal) =>
                        b.Quad(Axis(back) + u * r0, Axis(back) + v * r0,
                            Axis(front) + v * r1, Axis(front) + u * r1, paint, normal);
                    b.Face(Axis(.024f), Axis(.024f) + u * .119f, Axis(.024f) + v * .119f, Joint, -sight);
                    Band(.024f, .119f, .127f, .319f, f.Plate.Shade(.84f), u + v);
                    Band(.127f, .319f, .157f, .342f, f.Edge, u + v);
                    Band(.157f, .342f, .309f, .361f, f.Plate, u + v);
                    Band(.309f, .361f, .319f, .298f, Steel, sight);
                    Band(.319f, .298f, .219f, .229f, f.Carbon, sight);
                    Band(.219f, .229f, .196f, .174f, f.Edge, sight);
                    if (j % 2 == 0)
                        b.Tube(Axis(.286f), Axis(.281f) + u * .284f, .007f, .009f, Steel, 4);
                }
                b.Tube(Axis(-.015f), Axis(.198f), .114f, .178f, Joint, 20, f.Edge);
                b.Tube(Axis(.197f), Axis(.205f), .15f, .144f, Steel, 24, IskurFilter);
                b.Tube(Axis(.256f), Axis(.301f), .044f, .036f, f.Carbon, 12, f.Edge);

                // One, two and three registration strokes on the upper flats.
                Vector3 Mark(float x, float t) =>
                    Axis(t) + right * x + top * (.8660254f * (.342f + .125f * (t - .157f)) + .002f);
                for (int j = 0; j <= i; j++)
                {
                    float x = (j - i * .5f) * .044f;
                    b.Quad(Mark(x - .021f, .191f), Mark(x + .002f, .191f),
                        Mark(x + .021f, .276f), Mark(x - .002f, .276f), f.Badge, top);
                }

                // Split yokes take the trunnion loads back to the existing outer pylons.
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 side = right * s;
                    Vector3 Pivot(float x) => Axis(.219f) + side * x;
                    Vector3 hinge = Pivot(.35f);
                    IskurSpar(b, f, turn * V(s * .082f, .542f, .887f), hinge,
                        .098f, .055f, .056f, turn * Vector3.forward);
                    Vector3 shoe = turn * V(s * .079f, 1.318f, .785f);
                    Vector3 sleeve = Vector3.Lerp(shoe, hinge, .58f);
                    b.Tube(shoe, sleeve, .053f, .043f, f.Edge, 8, Steel);
                    b.Tube(sleeve, hinge, .024f, .024f, Piston, 8);
                    b.Tube(Pivot(.239f), Pivot(.409f), .102f, .098f, f.Carbon, 12, Steel);
                    b.Tube(Pivot(.406f), Pivot(.429f), .082f, .064f, f.Plate, 12, f.Badge);
                    b.Tube(Pivot(.427f), Pivot(.435f), .027f, .023f, f.Edge, 8, Steel);
                }
            }
        }

        // Meridian Driver
        static void IskurMeridianDriverDetails(Forge b, Finish f)
        {
            // Six recoil shoes pick up the corners of the canted cage below the turntable.
            float first = 30f - Mathf.Atan2(.453f, 1.234f) * Mathf.Rad2Deg;
            for (int i = 0; i < 6; i++)
            {
                float angle = first + 60f * i;
                Quaternion turn = Quaternion.Euler(0, angle, 0);
                Vector3 radial = turn * Vector3.forward;
                Vector3 At(float x, float y, float radius) => turn * V(x, y, radius);
                void Shoe(float radius, float width, float depth, float bottom, float top, Alloy side, Alloy face)
                {
                    Vector3 center = radial * radius;
                    b.Hull(Pierced, center.x, center.z, width, depth, bottom, top, side, face, .108f, angle + 180f);
                }

                Shoe(1.418f, .237f, .19f, -.145f, .046f, Footing, Joint);
                Shoe(1.425f, .217f, .17f, .041f, .116f, f.Edge, f.Plate);
                Shoe(1.427f, .185f, .128f, .107f, .151f, Steel, f.Carbon);
                Vector3 toe = radial * 1.563f;
                b.Box(toe.x, toe.z, .091f, .009f, .115f, .12f, f.Stripe, angle);

                // A pair of cylinders bears on each shoe. Route their pressure
                // lines back along the two guide members below the corner clamp.
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 Ram(float y) => At(.062f * s, y, 1.477f - y * .184f);
                    b.Tube(Ram(.108f), Ram(.311f), .042f, .038f, f.Edge, 10, Steel);
                    b.Tube(Ram(.28f), Ram(.298f), .041f, .041f, Warning, 10);
                    b.Tube(Ram(.3f), Ram(.47f), .022f, .022f, Piston, 10);
                    b.Tube(Ram(.444f), Ram(.553f), .031f, .047f, f.Carbon, 10);
                    Vector3 elbow = At(.142f * s, .216f, 1.442f);
                    b.Tube(Ram(.192f), elbow, .007f, .007f, Steel, 6);
                    b.Tube(elbow, At(.159f * s, .54f, 1.372f), .007f, .007f, Steel, 6);
                    IskurSpar(b, f, At(.143f * s, .102f, 1.428f), At(.161f * s, .557f, 1.325f),
                        .047f, .053f, .043f, radial);
                }

                // Recessed tie rods hold the two halves of the ceramic cap.
                Shoe(1.302f, .284f, .207f, .516f, .65f, f.Edge, f.Carbon);
                Shoe(1.305f, .266f, .192f, .644f, .699f, f.Plate.Shade(.8f), f.Plate);
                Vector3 panel = radial * 1.342f;
                b.Panel(panel.x, panel.z, .083f, .067f, .702f, f, angle);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 lockPin = At(.139f * s, .698f, 1.315f);
                    b.Tube(lockPin, lockPin + Vector3.up * .011f, .031f, .027f, Steel, 10, Joint);
                    b.Tube(lockPin, lockPin + Vector3.up * .016f, .017f, .015f, Joint, 6, f.Plate);
                }
            }
        }
    }
}
