using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void MeridianDriver(Design design, Spec d, Finish f)
        {
            const float length = 4.22f;
            Vector3 pivot = V(0, .932f, 0), hinge = V(0, .792f, .043f);
            MeridianPier(design, d, f, pivot.y);

            var mount = new Forge();
            var cradle = new Forge();
            var slide = new Forge();
            var barrel = new Forge();
            MeridianYoke(mount, f, hinge);
            MeridianCradle(cradle, slide, f);
            MeridianLance(barrel, f, length);
            Articulate(design, mount, pivot, Motion.Traverse);
            Articulate(design, slide, pivot + hinge, Motion.Rammer, axis: hinge, tip: Vector3.forward * .102f);
            Articulate(design, cradle, pivot + hinge, Motion.Housing, axis: hinge);
            Articulate(design, barrel, pivot + hinge, Motion.Gun, axis: hinge, tip: Vector3.forward * length);
        }

        void MeridianPier(Design design, Spec d, Finish f, float bearing)
        {
            var b = design.Hull;
            SiteSlab(b, Circle6, .953f, .953f, .109f);
            b.Hull(Circle6, 0, 0, .763f, .763f, .101f, .187f, f.Edge, Joint, .133f);
            b.Hull(Circle6, 0, 0, .527f, .527f, .154f, .344f, f.Plate, f.Edge, .208f);
            b.Hull(Circle6, 0, 0, .383f, .383f, .331f, .784f, f.Carbon, Steel, .083f);
            b.Hull(Circle6, 0, 0, .641f, .641f, .746f, .822f, f.Edge, f.Plate, .093f);
            b.Hull(Circle12, 0, 0, .516f, .516f, .809f, .863f, f.Carbon, f.Edge, .056f);
            b.Hull(Circle12, 0, 0, .487f, .487f, .856f, bearing, Steel, Joint, .037f);

            // Each inclined bridge seats directly in one of the six outer leveling heads.
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0, 30 + 60 * i, 0);
                Vector3 head = turn * V(-.453f, .589f, 1.234f);
                Vector3 saddle = turn * V(-.253f, .788f, .423f);
                Vector3 foot = turn * V(0, .185f, .406f);
                Vector3 radial = turn * Vector3.forward;
                IskurSpar(b, f, saddle, head, .139f, .084f, .086f);
                IskurSpar(b, f, foot, saddle, .125f, .069f, .073f, radial);
                Vector3 joint = Vector3.Lerp(saddle, head, .334f);
                b.Tube(foot, joint, .046f, .028f, Piston, 8, Joint);
                b.Tube(foot, Vector3.Lerp(foot, joint, .56f), .066f, .052f, f.Edge, 8, f.Plate);
                Vector3 dog = turn * V(.056f, .804f, .451f);
                b.Hull(Chamfer, dog.x, dog.z, .067f, .053f, .801f, .842f, f.Edge, f.Stripe, .141f, 30 + 60 * i);
                b.Post(dog.x, dog.z, .834f, .857f, .024f, Joint);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                // Walkways flank the service wells under the two turbine sponsons.
                float x = s * .742f;
                b.Hull(Chamfer, x, 0, .206f, .266f, .092f, .426f, f.Edge, f.Plate, .059f);
                b.Hull(Pierced, x, 0, .231f, .342f, .398f, .493f, f.Plate, f.Edge, .108f, s * 90);
                ServiceDecks(design, d, b, f, s, .938f, -.141f, .141f, .174f, 3);
                VentFan(design, V(x, .522f, 0), .146f, f);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 inlet = V(s * .681f, .401f, end * .194f);
                    Vector3 knee = V(s * .518f, .332f, end * .207f);
                    Vector3 outlet = V(s * .294f, .484f, end * .214f);
                    b.Tube(inlet, knee, .052f, .042f, f.Conduit, 10);
                    b.Tube(knee, outlet, .044f, .044f, f.Conduit, 10);
                    b.Tube(knee, Vector3.Lerp(knee, outlet, .157f), .058f, .052f, Steel);
                }
                // Flush inspection hatches over the underground transfer galleries.
                float z = .604f * s;
                b.Hull(Pierced, 0, z, .196f, .236f, .077f, .213f, Joint, f.Plate, .137f, s > 0 ? 0 : 180);
                IskurHatch(b, f, 0, z, .214f, .099f);
            }
            for (int i = 0; i < 36; i++)
            {
                float a = 10 * i;
                Vector3 p = Quaternion.Euler(0, a, 0) * V(0, 0, .484f);
                b.Box(p.x, p.z, i % 3 == 0 ? .021f : .009f, .009f, .864f, .914f,
                    i % 3 == 0 ? f.Plate : f.Carbon, a);
            }
        }

        static void MeridianYoke(Forge b, Finish f, Vector3 hinge)
        {
            b.Hull(Circle12, 0, 0, .463f, .463f, -.008f, .071f, f.Edge, f.Plate, .092f);
            b.Hull(Circle12, 0, 0, .384f, .384f, .064f, .092f, Steel, f.Carbon, .052f);
            b.Tube(hinge - Vector3.right * .399f, hinge + Vector3.right * .399f, .078f, .078f, Steel, 16);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                Vector3 pin = hinge + side * .336f;
                Vector3 heel = V(s * .263f, .108f, -.337f);
                Vector3 toe = V(s * .294f, .115f, .321f);
                b.Hull(Chamfer, s * .278f, -.006f, .091f, .392f, .034f, .148f, f.Carbon, f.Edge);
                // An open V transfers the load to the two ends of the bearing shoe.
                IskurSpar(b, f, heel, pin, .173f, .088f, .079f, side);
                IskurSpar(b, f, toe, pin, .087f, .049f, .071f, side);
                Vector3 shaft = V(.379f * s, .609f, -.073f);
                Vector3 piston = Vector3.Lerp(toe, shaft, .537f);
                b.Tube(toe, piston, .057f, .05f, Joint, 10, Steel, structural: true);
                b.Tube(piston, shaft, .031f, .031f, Piston, 10, structural: true);
                b.Tube(shaft - side * .074f, shaft + side * .026f, .05f, .039f, f.Edge, 10, Joint, structural: true);
                b.Tube(pin - side * .094f, pin + side * .076f, .132f, .12f, f.Plate, 20, f.Edge);
                b.Tube(pin + side * .069f, pin + side * .089f, .105f, .096f, Joint, 16, Steel);
                MeridianQuadrant(b, f, s, hinge);
            }

            b.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                Vector3 bearing = hinge + side * .425f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * .25f;
                    Vector3 p = bearing + V(0, .084f * Mathf.Cos(a), .084f * Mathf.Sin(a));
                    b.Tube(p - side * .006f, p + side * .008f, .011f, .009f, f.Carbon, 6);
                }
                for (int i = 0; i <= 18; i++)
                {
                    float a = i * 5 * Mathf.Deg2Rad;
                    Vector3 p = hinge + side * .424f;
                    Vector3 ray = V(0, -Mathf.Cos(a), Mathf.Sin(a));
                    b.Tube(p + ray * .362f, p + ray * (i % 3 == 0 ? .405f : .381f),
                        .005f, .005f, i % 3 == 0 ? f.Plate : Steel, 5);
                }
            }
        }

        // A stationary, graduated elevation quadrant surrounds the moving index on each cheek.
        static void MeridianQuadrant(Forge b, Finish f, int s, Vector3 hinge)
        {
            Vector3 side = Vector3.right * s;
            Vector3 At(float degrees, float radius, float offset = .394f)
            {
                float a = degrees * Mathf.Deg2Rad;
                return hinge + V(offset * s, -Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            }
            for (int i = 0; i < 20; i++)
            {
                float a = -18 + 6 * i, c = a + 6;
                Vector3 ray = (At(a + 3, 1, 0) - hinge).normalized;
                b.Quad(At(a, .346f, .363f), At(c, .346f, .363f), At(c, .411f, .363f), At(a, .411f, .363f), f.Edge, -side);
                b.Quad(At(a, .346f, .424f), At(c, .346f, .424f), At(c, .411f, .424f), At(a, .411f, .424f), Joint, side);
                b.Quad(At(a, .346f, .363f), At(c, .346f, .363f), At(c, .346f, .424f), At(a, .346f, .424f), f.Conduit, -ray);
                b.Quad(At(a, .411f, .363f), At(c, .411f, .363f), At(c, .411f, .424f), At(a, .411f, .424f), f.Plate, ray);
            }
            for (int end = -18; end <= 102; end += 120)
            {
                Vector3 outer = At(end, .373f);
                IskurSpar(b, f, At(end, .071f), outer, .058f, .037f, .04f, side);
                b.Tube(outer - side * .049f, outer + side * .051f, .052f, .046f, f.Edge, 10, f.Plate, structural: true);
            }
            IskurSpar(b, f, V(.319f * s, .126f, .328f), At(54, .395f), .068f, .039f, .041f, side);
        }

        static void MeridianCradle(Forge b, Forge slide, Finish f)
        {
            b.Loft(0, f.Edge, f.Plate, .54f, (-.254f, -.015f, .121f, .12f),
                (-.106f, -.037f, .169f, .157f), (.286f, -.05f, .157f, .15f),
                (.632f, -.04f, .134f, .133f), (.791f, -.019f, .098f, .095f));
            b.Tube(V(0, 0, .656f), V(0, 0, .808f), .126f, .113f, Joint, 16, Steel, structural: true);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                // Swept counterweights straddle the breech, with an open gap for the sliding block.
                Vector3 heel = V(s * .142f, .271f, -.487f);
                IskurSpar(b, f, V(s * .108f, .02f, .153f), heel, .127f, .081f, .081f, side);
                IskurSpar(b, f, V(s * .121f, -.077f, -.103f), heel, .064f, .044f, .057f, side);
                b.Loft(.14f * s, f.Edge, f.Plate, .39f, (-.567f, .257f, .051f, .107f),
                    (-.492f, .243f, .082f, .168f), (-.341f, .19f, .071f, .142f),
                    (-.232f, .163f, .058f, .051f));
                b.Tube(heel + side * .069f, heel + side * .092f, .064f, .051f, Joint, 10, f.Stripe);
                Vector3 rail = V(.071f * s, .204f, 0);
                Vector3 At(float z) => rail + Vector3.forward * z;
                b.Tube(At(-.09f), At(.67f), .022f, .022f, Piston, 10);
                for (int i = 0; i < 2; i++)
                {
                    float z = i == 0 ? -.069f : .642f;
                    b.Tube(At(z), V(.071f * s, .05f, z), .045f, .036f, f.Edge, 8, structural: true);
                    b.Tube(At(z - .042f), At(z + .042f), .041f, .041f, f.Plate, 10, Steel, structural: true);
                }
                // The crosshead runs on these fixed rails, clear of the barrel's recoil stroke.
                slide.Tube(At(.18f), At(.389f), .041f, .036f, Steel, 10, Joint, structural: true);
                slide.Tube(At(.237f), At(.289f), .047f, .048f, f.Stripe, 10);

                Vector3 pin = side * .445f;
                b.Tube(pin - side * .022f, pin + side * .081f, .065f, .051f, f.Edge, 14, Joint, structural: true);
                IskurSpar(b, f, pin, pin - Vector3.up * .364f, .044f, .006f, .014f, side);
                b.Tube(pin - Vector3.up * .333f, pin - Vector3.up * .397f, .015f, .008f, Warning, 6);
                // Dissimilar coaxial instruments sit outside the graduated arcs.
                float r = s == 1 ? .067f : .049f;
                Vector3 Eye(float z) => V(s * .526f, .034f, z);
                b.Tube(Eye(-.137f), Eye(.158f), r, r * 1.14f, f.Plate, 12, f.Edge, structural: true);
                b.Tube(Eye(.144f), Eye(.237f), r * 1.15f, r * 1.31f, f.Edge, 14, Joint, structural: true);
                b.Tube(Eye(.236f), Eye(.247f), r * 1.04f, r * .982f, Steel, 14, IskurFilter);
                b.Tube(Eye(.246f), Eye(.255f), r * .706f, r * .682f, Glass, 12, s == 1 ? Glass : f.Core);
            }
            slide.Loft(0, f.Edge, f.Plate, .39f, (.176f, .218f, .057f, .028f),
                (.239f, .221f, .107f, .039f), (.35f, .215f, .099f, .037f),
                (.401f, .214f, .068f, .027f));
            slide.Box(0, .283f, .059f, .026f, .253f, .262f, f.Conduit);
            b.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cheek = V(s * .216f, .213f, -.459f);
                for (int j = -2; j <= 2; j++)
                {
                    Vector3 p = cheek + V(0, .036f * j, 0);
                    b.Tube(p - Vector3.forward * .043f, p + V(-s * .011f, -.034f, .086f),
                        .01f, .008f, Dark, 6);
                }
                Vector3 anchor = V(s * .163f, -.134f, .128f);
                Vector3 toe = V(s * .136f, -.119f, .64f);
                b.Tube(anchor, toe, .026f, .024f, Steel, 8);
                b.Tube(anchor, Vector3.Lerp(anchor, toe, .52f), .04f, .035f, f.Conduit, 10, Piston);
                b.Tube(Vector3.Lerp(anchor, toe, .878f), toe, .036f, .036f, f.Plate, 10, Joint);
            }
        }

        static void MeridianLance(Forge b, Finish f, float length)
        {
            Vector3 At(float z) => Vector3.forward * z;
            b.Tube(At(-.344f), At(1.189f), .091f, .083f, Piston, 16);
            b.Loft(0, f.Edge, f.Plate, .38f, (-.418f, 0, .067f, .079f),
                (-.381f, 0, .104f, .121f), (-.306f, 0, .107f, .124f), (-.25f, 0, .089f, .089f));
            b.Tube(At(-.408f), At(-.432f), .063f, .056f, Steel, 8, Joint);
            b.Tube(At(.986f), At(1.109f), .103f, .167f, f.Edge, 12, Joint);
            b.Tube(At(1.102f), At(3.873f), .127f, .066f, Joint, 16);
            b.Tube(At(3.856f), At(length - .047f), .072f, .059f, Steel, 16, f.Edge, structural: true);
            b.Tube(At(length - .151f), At(length - .046f), .077f, .067f, f.Plate, 12, f.Edge, structural: true);

            // A chamfered, continuous ceramic fairing tapers to the exposed muzzle. Both
            // flanks are cut away to reveal the recessed alignment rail on the central tube.
            Vector3 Panel(int side, float z, float x, float y)
            {
                float t = (z - 1.075f) / 2.813f;
                return V(side * x * Mathf.Lerp(.201f, .079f, t), y * Mathf.Lerp(.218f, .084f, t), z);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 outboard = Vector3.right * s;
                Vector3 P(float z, float x, float y) => Panel(s, z, x, y);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 top = Vector3.up * sign;
                    Vector3 A(float u) => P(Mathf.Lerp(1.023f, 3.848f, u), 0, .974f * sign);
                    Vector3 B(float u) => P(Mathf.Lerp(1.062f, 3.819f, u), .462f, .974f * sign);
                    Vector3 C(float u) => P(Mathf.Lerp(1.134f, 3.779f, u), .986f, .397f * sign);
                    Vector3 D(float u) => P(Mathf.Lerp(1.143f, 3.75f, u), .969f, .174f * sign);
                    Vector3 E(float u) => P(Mathf.Lerp(1.143f, 3.75f, u), .754f, .15f * sign);
                    void Plate(float start, float end, Alloy coat, Alloy trim)
                    {
                        b.Quad(A(start), A(end), B(end), B(start), coat, top);
                        b.Quad(B(start), B(end), C(end), C(start), coat, top + outboard);
                        b.Quad(C(start), C(end), D(end), D(start), trim, outboard);
                        b.Quad(D(start), D(end), E(end), E(start), f.Edge, -top);
                    }
                    Plate(0, .085f, f.Plate, f.Stripe);
                    Plate(.085f, .097f, f.Stripe, f.Edge);
                    Plate(.097f, .58f, f.Plate, f.Plate.Shade(.83f));
                    Plate(.58f, .585f, f.Edge, Joint);
                    Plate(.585f, .963f, f.Plate, f.Plate.Shade(.83f));
                    Plate(.963f, 1, f.Edge, Steel);
                    for (int end = 0; end <= 1; end++)
                    {
                        Vector3 axis = end == 0 ? Vector3.back : Vector3.forward;
                        Vector3 center = At(A(end).z);
                        b.Face(center, A(end), B(end), Steel, axis);
                        b.Face(center, B(end), C(end), f.Edge, axis);
                        b.Quad(center, C(end), D(end), E(end), Joint, axis);
                    }
                }
                void Rail(float z0, float z1, float x, float height, Alloy finish) =>
                    b.Quad(P(z0, x, height), P(z1, x, height), P(z1, x, -height), P(z0, x, -height), finish, outboard);
                Rail(1.142f, 3.751f, .755f, .16f, f.Carbon);
                Rail(1.198f, 3.671f, .764f, .047f, f.Conduit);
                Rail(1.243f, 1.354f, .779f, .029f, f.Core);
                Rail(1.396f, 1.457f, .779f, .029f, f.Core);
                // The fairing terminates aft in swept vanes enclosing the coupling.
                IskurSpar(b, f, P(1.431f, .833f, .021f), V(s * .317f, .116f, .794f),
                    .119f, .036f, .052f, outboard);
                IskurSpar(b, f, P(1.096f, .738f, .035f), V(s * .302f, .107f, .819f),
                    .049f, .023f, .032f, outboard);
            }
            MuzzleCrown(b, At(length), .067f, .044f, .046f, f.Conduit, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = 1.372f + i * .081f;
                    Vector3 a = Panel(s, z, .523f, .916f);
                    Vector3 c = Panel(s, z + .05f, .869f, .535f);
                    b.Tube(a, c, .011f, .008f, f.Edge, 6);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = 3.319f + .104f * i;
                    b.Tube(Panel(s, z, .976f, .209f), Panel(s, z + .034f, .976f, .209f),
                        .008f, .008f, f.Stripe, 6);
                }
            }
        }
    }
}
