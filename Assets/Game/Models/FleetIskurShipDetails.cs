using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void PaleCurrentSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Both fast battlecruisers carry their forward launcher on this gallery.
            const float gallery = BreakPulseGallery;
            Deckhouse(b, f.Plate, Steel, (deck - .008f, .041f, .16f, .628f),
                (gallery, .115f, .133f, .49f));
            b.Hull(Chamfer, 0, .115f, .147f, .498f, gallery - .018f, gallery, Steel, f.Edge);

            // Forward-canted wheelhouse with clear views along both sides of the magazine.
            Deckhouse(b, f.Plate, Steel, (gallery, .016f, .129f, .226f),
                (.466f, .029f, .148f, .18f));
            b.Hull(Chamfer, 0, .029f, .173f, .19f, .457f, .471f, Joint, f.Edge);
            Deckhouse(b, Glass, Joint, (.471f, .075f, .149f, .13f), (.514f, .08f, .161f, .139f));
            b.Hull(Chamfer, 0, .08f, .173f, .151f, .514f, .528f, Steel, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .035f, .471f, .205f), V(i * .038f, .514f, .219f), .004f, .004f, Steel, 4);

            // Short integrated mast with a sweeping planar antenna.
            Deckhouse(b, f.Plate, Steel, (gallery, -.155f, .113f, .106f),
                (.575f, -.196f, .058f, .052f));
            var array = new Forge();
            array.Hull(Chamfer, 0, 0, .106f, .028f, 0, .046f, Joint, f.Edge);
            array.Box(0, .028f, .087f, .003f, .007f, .039f, Steel);
            Articulate(design, array, V(0, .575f, -.196f), Motion.Sweep);

            // Raked exhaust casing with two recessed grilles.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.692f, .147f, .241f),
                (.368f, -.737f, .109f, .128f));
            b.Hull(Chamfer, 0, -.737f, .113f, .133f, .361f, .385f, Joint, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                RadioWhip(b, V(s * .134f, .527f, .051f), .132f);
                GeuCatwalk(b, s * .143f, -.258f, -.138f, gallery, .035f);
                b.Box(s * .048f, -.737f, .039f, .093f, .385f, .39f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .048f, -.737f + i * .034f, .04f, .004f, .389f, .395f, Steel);
            }
        }

        // Pale Current
        static void IskurPaleCurrentDetails(Forge b, Finish f)
        {
            // The wide-baseline rangefinder feeds both optical paths into the aft deck prism.
            const float prism = -.914f;
            b.Tube(V(0, .148f, prism), V(0, .169f, prism), .143f, .126f, f.Edge, 16, f.Plate);
            b.Tube(V(0, .167f, prism), V(0, .176f, prism), .106f, .098f, Steel, 16, f.Carbon);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                float foot = s * .451f;
                IskurSpar(b, f, At(.433f, .165f, -.742f), At(.106f, .158f, prism), .058f, .044f, .028f);
                b.Box(.083f * s, prism, .008f, .023f, .175f, .179f, f.Core);
                b.Hull(Chamfer, foot, -.719f, .094f, .344f, .148f, .198f, f.Edge, f.Plate);
                b.Hull(Chamfer, foot, -.737f, .067f, .294f, .194f, .206f, Joint, f.Carbon);
                for (int i = 0; i < 5; i++)
                    b.Box(foot, -.704f - .045f * i, .049f, .012f, .204f, .22f, i == 4 ? f.Stripe : Steel);

                float head = s * .575f;
                IskurSpar(b, f, At(.451f, .172f, -.445f), At(.575f, .424f, -.951f), .103f, .066f, .052f);
                Vector3 heel = At(.451f, .216f, -.977f);
                Vector3 pivot = At(.575f, .426f, -1.007f);
                b.Tube(heel, pivot, .03f, .022f, Piston, 10);
                b.Tube(heel, Vector3.Lerp(heel, pivot, .62f), .045f, .038f, f.Edge, 10, Steel);
                b.Tube(Vector3.Lerp(heel, pivot, .46f), Vector3.Lerp(heel, pivot, .55f), .041f, .04f, f.Stripe, 10);
                b.Tube(At(.388f, .216f, -.977f), At(.514f, .216f, -.977f), .037f, .037f, Joint, 10, Steel);
                b.Tube(At(.51f, .216f, -.977f), At(.521f, .216f, -.977f), .024f, .021f, f.Plate, 10, f.Badge);

                b.Shell(head, f.Edge, f.Plate, .49f,
                    (.397f, -.978f, .049f, .061f), (.432f, -.967f, .091f, .118f),
                    (.448f, -.963f, .092f, .123f), (.457f, -.963f, .085f, .118f));
                b.Hull(Chamfer, head, -.963f, .081f, .115f, .455f, .499f, Glass, Joint, .035f);
                b.Shell(head, f.Edge, f.Plate, .47f,
                    (.495f, -.966f, .091f, .125f), (.504f, -.966f, .092f, .127f),
                    (.528f, -.977f, .074f, .097f));
                b.Box(head, -.997f, .066f, .017f, .527f, .53f, f.Stripe);
                b.Box(head, -1.03f, .057f, .006f, .527f, .53f, f.Badge);
                b.Box(head, -1.078f, .039f, .006f, .465f, .488f, f.Carbon);
                b.Box(head, -1.085f, .024f, .003f, .472f, .481f, Lamp);
                for (int lens = -1; lens <= 1; lens += 2)
                {
                    float x = head + s * lens * .036f;
                    b.Tube(V(x, .476f, -.861f), V(x, .476f, -.842f), .021f, .019f, Steel, 10, f.Carbon);
                    b.Tube(V(x, .476f, -.843f), V(x, .476f, -.839f), .014f, .012f, Glass, 10, lens > 0 ? f.Core : Lamp);
                }
            }
        }

        // Prize Angle
        static void IskurPrizeAngleDetails(Forge b, Finish f)
        {
            // Canted shield projectors on the two insulated floats, clear of the bridge gun.
            var crystal = Glass;
            for (int side = -1; side <= 1; side += 2)
            {
                float pod = side * .64f;
                Vector3 At(float x, float y, float z) => V(x * side, y, z);
                Vector3 outboard = Vector3.right * side;
                Vector3 hub = At(.713f, .747f, -.164f);
                IskurSpar(b, f, At(.64f, .476f, .157f), hub, .084f, .056f, .082f, outboard);
                IskurSpar(b, f, At(.64f, .478f, -.257f), hub, .053f, .037f, .067f, outboard);
                b.Hull(Chamfer, pod, -.074f, .061f, .126f, .519f, .536f, f.Edge, f.Badge);
                b.Box(pod, -.071f, .027f, .103f, .533f, .54f, crystal);
                for (int i = -1; i <= 1; i++)
                    b.Box(pod, -.072f + .057f * i, .042f, .008f, .536f, .547f, Piston);

                Vector3 axis = At(.8f, .6f, 0);
                Vector3 radial = At(-.6f, .8f, 0);
                Vector3 Lens(float t) => hub + axis * t;
                b.Tube(Lens(-.085f), Lens(.029f), .066f, .109f, f.Edge, 16, f.Carbon);
                b.Tube(Lens(-.066f), Lens(-.036f), .078f, .089f, f.Stripe, 16);
                b.Tube(Lens(.017f), Lens(.062f), .113f, .103f, f.Plate, 16, Piston);
                b.Tube(Lens(.059f), Lens(.073f), .091f, .089f, f.Badge, 16, Glass);
                b.Tube(Lens(.071f), Lens(.079f), .071f, .065f, crystal, 16);
                b.Tube(Lens(.078f), Lens(.088f), .047f, .036f, f.Badge, 12, f.Core);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 ray = Quaternion.AngleAxis(i * 120, axis) * radial;
                    b.Tube(Lens(.079f) + ray * .053f, Lens(.079f) + ray * .093f, .006f, .009f, Steel, 6);
                }

                for (int i = -1; i <= 1; i += 2)
                {
                    float z = -.041f + i * .149f;
                    Vector3 feed = At(.809f, .282f, z);
                    b.Tube(At(.803f, .153f, z), feed, .031f, .029f, f.Edge);
                    b.Tube(feed, At(.748f, .468f, z), .028f, .02f, f.Conduit);
                    b.Tube(At(.77f, .399f, z), At(.737f, .477f, z), .032f, .028f, Piston);
                }
                b.Loft(pod, f.Edge, f.Plate, .59f, (.29f, .237f, .11f, .044f),
                    (.401f, .236f, .126f, .069f), (.642f, .213f, .094f, .058f), (.844f, .19f, .037f, .033f));
                b.Hull(Chamfer, pod, .454f, .076f, .111f, .262f, .312f, f.Edge, f.Stripe, .08f);
                b.Box(pod, .411f, .058f, .044f, .31f, .316f, f.Carbon);
                for (int i = -1; i <= 1; i++)
                    b.Box(pod, .411f + .027f * i, .051f, .006f, .315f, .327f, Steel);
                b.Chevrons(pod, .512f, .314f, .045f, f.Plate, 1);
            }
        }

        private void LongBeamIsland(Design design, Finish f, float x, float z, float floor)
        {
            var b = design.Hull;
            // The inboard bridge wing overlooks the runway. Leave the aft end for flight control.
            float bridge = z + .127f, sill = floor + .134f, brow = sill + .043f;
            b.Hull(Chamfer, x, z + .015f, .101f, .284f, floor - .021f, floor + .079f, f.Plate, Steel);
            b.Hull(Chamfer, x, bridge, .083f, .146f, floor + .077f, sill - .016f, f.Plate, f.Edge);
            b.Hull(Chamfer, x, bridge, .122f, .158f, sill - .016f, sill, Steel, f.Edge);
            b.Hull(Chamfer, x, bridge, .108f, .141f, sill, brow, Glass, Joint, 0);
            b.Hull(Chamfer, x, bridge, .119f, .155f, brow, brow + .014f, Steel, f.Plate);
            for (int i = -2; i <= 2; i++)
                b.Box(x + i * .035f, bridge + .141f, .003f, .004f, sill, brow, f.Edge);

            // The aft control room's stays terminate at the foot of the radar arrays.
            float mast = z - .137f, platform = floor + .207f;
            b.Hull(Chamfer, x, mast, .079f, .103f, floor + .075f, platform, f.Plate, Steel, .23f);
            b.Hull(Chamfer, x, mast, .076f, .087f, platform - .009f, platform, Steel, f.Edge);
            b.Hull(Chamfer, x, mast, .059f, .062f, platform, platform + .089f, Joint, Steel, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Box(x + side * .108f, bridge + i * .063f, .004f, .003f, sill, brow, f.Edge);
                RadioWhip(b, V(x + side * .087f, brow + .014f, bridge - .061f), .121f);
                b.Box(x + side * .059f, mast, .003f, .047f, platform + .012f, platform + .077f, Steel);
                b.Box(x, mast + side * .062f, .045f, .003f, platform + .012f, platform + .077f, Steel);
            }
            b.Hull(Chamfer, x, mast, .062f, .066f, platform + .089f, platform + .116f, f.Plate, f.Edge, .4f);
            b.Post(x, mast, platform + .116f, platform + .151f, .018f, Steel);
            var scanner = new Forge();
            scanner.Box(0, 0, .115f, .018f, 0, .039f, f.Edge);
            scanner.Box(0, .018f, .104f, .003f, .005f, .034f, Joint);
            Articulate(design, scanner, V(x, platform + .151f, mast), Motion.Sweep);
        }

        // Long Beam
        static void IskurLongBeamDetails(Spec d, Forge b, Finish f)
        {
            // The two glide slope indicators share a sight line across the aft threshold.
            float lane = World.AircraftDeckSide(d);
            float paint = World.AircraftDeckLevel(d) + .006f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float span, float y, float z) => V(lane + s * span, y, z);
                float pontoon = lane + s * .648f;
                b.Loft(pontoon, f.Edge, f.Plate, .55f,
                    (-1.812f, .114f, .063f, .042f), (-1.637f, .158f, .113f, .067f),
                    (-1.245f, .189f, .129f, .073f), (-1.046f, .18f, .077f, .047f));
                Vector3 crown = At(.812f, .484f, -1.563f);
                IskurFork(b, f, At(.658f, .195f, -1.19f), crown,
                    At(.658f, .162f, -1.659f), .119f, s * Vector3.right);
                Vector3 shoe = At(.714f, .204f, -1.476f);
                Vector3 collar = At(.772f, .349f, -1.527f);
                b.Tube(shoe, collar, .023f, .018f, Joint, 8, Steel);
                b.Tube(collar, crown, .011f, .011f, Piston);
                b.Tube(At(.62f, .191f, -1.474f), shoe, .032f, .031f, Steel, 10, f.Stripe);

                float x = crown.x;
                b.Hull(Wedge, x, crown.z, .131f, .151f, .426f, .466f, f.Edge, Steel, .09f);
                b.Hull(Wedge, x, crown.z, .121f, .144f, .461f, .53f, Glass, f.Carbon, .05f);
                b.Hull(Wedge, x, crown.z, .14f, .164f, .525f, .556f, f.Plate, f.Plate, .105f);
                b.Box(x, -1.61f, .108f, .021f, .555f, .559f, f.Stripe);
                b.Box(x, -1.656f, .092f, .006f, .555f, .559f, f.Badge);
                b.Box(x, -1.71f, .079f, .017f, .46f, .53f, f.Carbon);
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Box(x + side * .049f, -1.728f, .022f, .004f, .489f, .501f, Lamp);
                    b.Box(x + side * .071f, -1.535f, .006f, .042f, .555f, .56f, f.Edge, -side * 28);
                }
                for (int row = -1; row <= 1; row++)
                {
                    float y = .495f + row * .02f;
                    b.Box(x, -1.728f, .017f, .005f, y - .006f, y + .006f, row == 0 ? Hot : f.Conduit);
                }

                for (int i = 0; i < 4; i++)
                    b.Box(lane + s * (.0525f + i * .0414f), -1.622f, .011f, .115f, paint, paint, f.Plate);
                b.Box(lane + s * .208f, -1.143f, .019f, .111f, paint, paint, f.Plate);
                Vector3 inner = At(.166f, paint, 1.606f), outer = At(.184f, paint, 1.619f);
                b.Quad(At(.244f, paint, 1.413f), At(.263f, paint, 1.421f), outer, inner, f.Plate, Vector3.up);
                b.Quad(inner, outer, At(.067f, paint, 1.733f), At(.052f, paint, 1.718f), f.Plate, Vector3.up);
            }
            for (int i = -4; i <= 4; i++)
            {
                // End the approach stripe just short of the raised jet deflector.
                float trim = i == -3 ? .03f : 0;
                b.Box(lane, i * .2881f - trim, .008f, .078f - trim, paint + .001f, paint + .001f, f.Plate);
            }
        }

        private void SextantSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // A broad pilothouse with outward-sloping glazing and wing stations.
            const float sill = .438f, brow = .492f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .031f, .19f, .346f),
                (sill, .024f, .154f, .286f));
            b.Hull(Chamfer, 0, .14f, .219f, .181f, sill - .023f, sill, f.Edge, Steel);
            Deckhouse(b, Glass, Joint, (sill, .14f, .158f, .142f), (brow, .149f, .171f, .151f));
            b.Hull(Chamfer, 0, .149f, .183f, .166f, brow - .001f, .511f, Steel, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .041f, sill, .282f), V(i * .045f, brow, .3f), .004f, .004f, Steel, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .158f, sill, .14f + i * .08f),
                        V(side * .171f, brow, .149f + i * .085f), .004f, .004f, Steel, 4);
                b.Box(side * .204f, .14f, .009f, .132f, sill, sill + .024f, f.Plate);
                RadioWhip(b, V(side * .139f, .51f, .061f), .166f);
            }
            SightHead(b, f, V(0, .511f, .209f), .066f);

            // The paired tracking galleries rig to the masthead below the sweeping bar.
            const float mast = -.177f;
            Deckhouse(b, f.Plate, Steel, (sill - .008f, -.139f, .134f, .122f),
                (.626f, mast, .087f, .081f));
            b.Hull(Chamfer, 0, mast, .091f, .084f, .622f, .729f, Joint, f.Edge, 0);
            for (int side = -1; side <= 1; side += 2)
                b.Box(0, mast + side * .084f, .069f, .004f, .633f, .716f, Steel);
            Deckhouse(b, f.Plate, Steel, (.729f, mast, .083f, .078f), (.766f, mast, .054f, .05f));
            b.Post(0, mast, .765f, .802f, .028f, Joint);
            var scanner = new Forge();
            scanner.Hull(Chamfer, 0, 0, .145f, .032f, -.002f, .063f, f.Plate, f.Edge);
            scanner.Box(0, .032f, .118f, .004f, .008f, .052f, Joint);
            for (int i = -2; i <= 2; i++)
                scanner.Box(i * .046f, .036f, .021f, .002f, .012f, .048f, Steel);
            Articulate(design, scanner, V(0, .801f, mast), Motion.Sweep);

            // Low, raked exhaust trunk between the two outboard radar platforms.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.535f, .163f, .207f),
                (.464f, -.594f, .127f, .141f));
            b.Hull(Chamfer, 0, -.594f, .132f, .146f, .463f, .493f, Joint, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .056f;
                b.Box(x, -.594f, .046f, .113f, .492f, .499f, Dark);
                for (int i = -3; i <= 3; i++)
                    b.Box(x, -.594f + i * .031f, .044f, .005f, .498f, .508f, Steel);
            }
        }

        // Sextant
        static void IskurSextantDetails(Forge b, Finish f)
        {
            // The interceptor's fixed search array spans an open sextant frame on the aft deck.
            b.Hull(Chamfer, 0, -.94f, .151f, .269f, .169f, .224f, f.Edge, f.Carbon, .08f);
            b.Shell(0, f.Edge, f.Plate, .51f, (.22f, -.94f, .139f, .245f),
                (.257f, -.94f, .132f, .229f), (.283f, -.94f, .104f, .19f));
            b.Box(0, -.955f, .081f, .022f, .282f, .286f, f.Stripe);
            var arc = new[] { V(0, .707f, -.837f), V(.151f, .684f, -.873f),
                V(.264f, .62f, -.965f), V(.351f, .544f, -1.075f) };
            var receiver = Glass;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(int i, float y, float z) => V(s * arc[i].x, arc[i].y + y, arc[i].z + z);
                Vector3 hub = At(2, 0, 0);
                IskurSpar(b, f, V(s * .058f, .254f, -.815f), hub, .067f, .038f, .039f, Vector3.forward);
                Vector3 shoe = V(s * .077f, .255f, -1.098f);
                Vector3 collar = Vector3.Lerp(shoe, hub, .42f);
                b.Tube(shoe, collar, .031f, .021f, f.Edge, 8, Steel);
                b.Tube(collar, hub, .015f, .013f, Piston);
                for (int i = 0; i < 3; i++)
                {
                    void Band(float y, float z, float h, float k, Alloy paint, Vector3 normal) =>
                        b.Quad(At(i, y, z), At(i + 1, y, z), At(i + 1, h, k), At(i, h, k), paint, normal);
                    Band(-.041f, -.054f, -.041f, .041f, f.Edge, Vector3.down);
                    Band(-.041f, .041f, -.026f, .061f, Steel, Vector3.forward);
                    Band(-.026f, .061f, .026f, .041f, f.Badge, Vector3.forward);
                    Band(.026f, .041f, .047f, .025f, f.Plate, Vector3.up);
                    Band(.047f, .025f, .047f, -.054f, i == 2 ? f.Stripe : f.Plate, Vector3.up);
                    Band(.047f, -.054f, -.041f, -.054f, f.Plate.Shade(.73f), Vector3.back);
                    Vector3 Tile(float t, float y) =>
                        Vector3.Lerp(At(i, y, .053f - y * .385f), At(i + 1, y, .053f - y * .385f), t);
                    b.Quad(Tile(.064f, -.018f), Tile(.936f, -.018f), Tile(.936f, .018f), Tile(.064f, .018f),
                        receiver, Vector3.forward);
                }
                Vector3 Tick(float t, float z) => Vector3.Lerp(At(1, .049f, z), At(2, .049f, z), t);
                for (int j = 0; j < 2; j++)
                {
                    float t = .39f + .18f * j;
                    b.Quad(Tick(t, -.054f), Tick(t + .077f, -.054f), Tick(t + .17f, .025f), Tick(t + .093f, .025f),
                        j == 0 ? f.Badge : f.Stripe, Vector3.up);
                }
                Vector3 side = Vector3.right * s;
                b.Quad(At(3, -.041f, -.054f), At(3, -.041f, .041f), At(3, .047f, .025f), At(3, .047f, -.054f), f.Edge, side);
                b.Quad(At(3, -.041f, .041f), At(3, -.026f, .061f), At(3, .026f, .041f), At(3, .047f, .025f), Steel, side);
                b.Tube(At(2, 0, -.067f), At(2, 0, .074f), .049f, .044f, f.Plate, 10, f.Edge);
                b.Tube(At(2, 0, .071f), At(2, 0, .083f), .034f, .029f, Steel, 10, Glass);
                b.Tube(At(2, 0, .082f), At(2, 0, .087f), .016f, .013f, f.Conduit, 8, f.Core);
            }
        }

        private void ShelfWalkerSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // The forward windows lean out under the visor, clear of the bow laser.
            float sill = deck + .158f;
            float brow = sill + .056f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .183f, .163f, .427f),
                (sill, .182f, .134f, .349f));
            b.Hull(Chamfer, 0, .389f, .187f, .177f, sill - .019f, sill + .004f, f.Edge, Steel);
            Deckhouse(b, Glass, Joint, (sill + .003f, .389f, .151f, .139f),
                (brow, .396f, .164f, .151f));
            b.Hull(Chamfer, 0, .396f, .175f, .165f, brow - .001f, brow + .019f, Steel, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .039f, sill, .528f), V(i * .043f, brow, .547f), .004f, .004f, Steel, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .151f, sill, .389f + i * .079f),
                        V(side * .164f, brow, .396f + i * .086f), .004f, .004f, Steel, 4);
                b.Box(side * .187f, .406f, .004f, .057f, sill - .015f, sill, f.Stripe);
                RadioWhip(b, V(side * .139f, brow + .018f, .298f), .167f);
            }
            SightHead(b, f, V(0, brow + .018f, .461f), .069f);

            // Four fixed radar faces below the rotating optical director.
            float yard = deck + .381f;
            Deckhouse(b, f.Plate, f.Edge, (sill - .005f, .027f, .126f, .164f),
                (yard, -.024f, .082f, .092f));
            b.Hull(Chamfer, 0, -.024f, .087f, .095f, yard - .01f, yard + .088f, Joint, f.Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .087f, -.024f, .004f, .071f, yard + .003f, yard + .075f, Steel);
                b.Box(0, -.024f + side * .095f, .062f, .004f, yard + .003f, yard + .075f, Steel);
            }
            b.Post(0, -.024f, yard + .087f, yard + .119f, .033f, Steel);
            var director = new Forge();
            director.Hull(Chamfer, 0, 0, .064f, .052f, -.003f, .056f, f.Plate, f.Edge);
            director.Box(0, .052f, .049f, .005f, .006f, .047f, Joint);
            director.Box(0, .057f, .038f, .004f, .013f, .039f, Glass);
            Articulate(design, director, V(0, yard + .118f, -.024f), Motion.Sweep);

            // Two banks of cooling louvers run aft to the radio room.
            float vent = deck + .177f;
            Deckhouse(b, f.Plate, Steel, (deck - .005f, -.53f, .154f, .261f),
                (vent, -.588f, .123f, .179f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .057f;
                b.Box(x, -.588f, .047f, .145f, vent - .003f, vent + .009f, Dark);
                for (int i = -4; i <= 4; i++)
                    b.Box(x, -.588f + i * .032f, .044f, .006f, vent + .008f, vent + .019f, Steel);
            }
        }

        // Shelf Walker
        static void IskurShelfWalkerDetails(Forge b, Finish f)
        {
            // The laser's twin stacks feed swept banks of cooling vanes above the stern rails.
            b.Shell(0, f.Edge, f.Plate, .49f, (.168f, -1.032f, .144f, .282f),
                (.226f, -1.032f, .141f, .271f), (.289f, -1.032f, .081f, .222f));
            b.Hull(Pierced, 0, -1.028f, .064f, .186f, .286f, .298f, f.Edge, f.Badge);
            b.Chevrons(0, -.968f, .3f, .042f, f.Stripe);
            IskurHatch(b, f, 0, -1.119f, .298f, .029f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Pipe(float z) => V(side * .115f, .251f, z);
                b.Tube(Pipe(-.64f), Pipe(-1.274f), .052f, .048f, Steel, 12, f.Carbon);
                b.Tube(Pipe(-.718f), Pipe(-.773f), .059f, .059f, f.Stripe, 12);
                b.Tube(Pipe(-1.234f), Pipe(-1.282f), .054f, .052f, f.Edge, 12, Piston);
                b.Tube(Pipe(-1.28f), Pipe(-1.291f), .031f, .029f, Joint, 10, f.Conduit);

                Vector3 Vane(float span, float chord, float lift) =>
                    V(side * (.115f + .303f * span), .251f + .127f * span + lift,
                        -.802f - .27f * span - (.434f - .18f * span) * chord);
                void Fold(float a, float h, float c, float k, Alloy paint, Vector3 normal) =>
                    b.Quad(Vane(0, a, h), Vane(1, a, h), Vane(1, c, k), Vane(0, c, k), paint, normal);
                Fold(0, -.008f, .066f, .032f, f.Plate, Vector3.forward);
                Fold(.066f, .032f, .265f, .032f, f.Plate, Vector3.up);
                Fold(.265f, .032f, .285f, 0, f.Edge, Vector3.back);
                for (int i = 0; i < 4; i++)
                {
                    float t = .285f + .135f * i;
                    Fold(t, 0, t + .046f, 0, f.Carbon, Vector3.up);
                    Fold(t + .046f, 0, t + .086f, .021f, f.Conduit, Vector3.forward);
                    Fold(t + .086f, .021f, t + .135f, 0, Steel, Vector3.back);
                }
                Fold(.825f, 0, .844f, .022f, f.Edge, Vector3.forward);
                Fold(.844f, .022f, .96f, .022f, f.Plate, Vector3.up);
                Fold(.96f, .022f, 1, -.018f, f.Edge, Vector3.back);
                Fold(1, -.018f, .09f, -.032f, Joint, Vector3.down);
                Fold(.09f, -.032f, 0, -.008f, f.Edge, Vector3.forward);

                void Band(float a, float c) => b.Quad(Vane(a, .066f, .034f), Vane(c, .066f, .034f),
                    Vane(c, .265f, .034f), Vane(a, .265f, .034f), f.Stripe, Vector3.up);
                Band(.47f, .64f);
                Band(.684f, .729f);

                Vector3 foot = V(side * .213f, .19f, -.938f);
                Vector3 seat = Vane(.83f, .51f, -.026f);
                b.Tube(foot - Vector3.right * .034f, foot + Vector3.right * .034f, .027f, .027f, Joint, 8, Steel);
                b.Tube(foot, Vector3.Lerp(foot, seat, .58f), .023f, .019f, f.Edge, 8, Steel);
                b.Tube(Vector3.Lerp(foot, seat, .56f), seat, .012f, .012f, Piston);

                float x = side * .418f;
                b.Shell(x, f.Badge, f.Plate, .47f, (.332f, -1.199f, .03f, .149f),
                    (.38f, -1.199f, .051f, .176f), (.401f, -1.199f, .048f, .173f),
                    (.432f, -1.204f, .034f, .146f));
                b.Box(x, -1.195f, .015f, .109f, .429f, .436f, f.Edge);
                b.Box(x, -1.157f, .007f, .057f, .435f, .439f, f.Conduit);
                b.Box(x, -1.258f, .008f, .024f, .435f, .439f, f.Core);
            }
        }

        private void RillKnifeSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // A continuous sloping deckhouse carries both the bridge and the mast.
            Deckhouse(b, f.Plate, Steel, (deck - .008f, .155f, .207f, .409f),
                (.508f, .143f, .159f, .324f));
            b.Hull(Chamfer, 0, .318f, .21f, .186f, .493f, .521f, f.Edge, Steel);
            Deckhouse(b, Glass, Joint, (.52f, .318f, .17f, .146f),
                (.583f, .323f, .189f, .158f));
            b.Hull(Chamfer, 0, .323f, .203f, .173f, .582f, .604f, Steel, f.Plate, .055f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .046f, .519f, .464f), V(i * .052f, .584f, .481f), .005f, .005f, Steel, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .17f, .519f, .318f + i * .088f),
                        V(side * .189f, .584f, .323f + i * .096f), .005f, .005f, Steel, 4);
                b.Box(side * .209f, .325f, .005f, .06f, .496f, .513f, f.Stripe);
                RadioWhip(b, V(side * .141f, .603f, .234f), .18f);
            }
            SightHead(b, f, V(0, .604f, .38f), .077f);

            // The swept blade carries a rotating flat array above the roof aerials.
            Deckhouse(b, f.Plate, f.Edge, (.505f, .001f, .109f, .137f),
                (.806f, -.11f, .052f, .059f));
            b.Post(0, -.11f, .804f, .851f, .029f, Steel);
            var array = new Forge();
            array.Box(0, 0, .176f, .027f, -.004f, .057f, f.Edge);
            array.Box(0, .027f, .156f, .004f, .005f, .048f, Glass);
            array.Box(0, 0, .045f, .028f, .056f, .064f, f.Stripe);
            Articulate(design, array, V(0, .849f, -.11f), Motion.Sweep);

            // A low, aft-raked uptake with a recessed grille behind the mast.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.498f, .165f, .212f),
                (.49f, -.604f, .123f, .15f));
            b.Hull(Chamfer, 0, -.604f, .128f, .155f, .488f, .516f, Joint, Dark, .04f);
            for (int i = -3; i <= 3; i++)
                b.Box(0, -.604f + .039f * i, .106f, .006f, .515f, .527f, Steel);
        }

        // Rill Knife
        static void IskurRillKnifeDetails(Forge b, Finish f)
        {
            // Keep the wheelhouse abaft the short gun. Its flared windows
            // sit under a projecting visor with a clear view along both rails.
            Deckhouse(b, f.Edge, f.Plate, (.13f, -1.038f, .152f, .209f),
                (.343f, -1.059f, .126f, .155f));
            Deckhouse(b, Glass, f.Carbon, (.342f, -1.059f, .126f, .155f),
                (.409f, -1.05f, .139f, .164f));
            b.Hull(Chamfer, 0, -1.05f, .153f, .178f, .408f, .435f, Steel, f.Plate);
            for (int i = -2; i <= 2; i++)
                b.Tube(V(i * .051f, .341f, -.904f), V(i * .056f, .41f, -.886f), .005f, .005f, Steel, 4);

            // Swept mast and a thin transverse search array above the sight.
            Deckhouse(b, f.Plate, Steel, (.432f, -1.121f, .064f, .071f),
                (.592f, -1.173f, .028f, .031f));
            b.Box(0, -1.173f, .166f, .023f, .589f, .638f, f.Edge);
            b.Box(0, -1.149f, .147f, .003f, .599f, .628f, Glass);
            b.Box(0, -1.173f, .039f, .024f, .637f, .643f, f.Stripe);
            b.Box(0, -.943f, .033f, .036f, .431f, .468f, Steel);
            IskurOptics(b, f, V(0, .479f, -.979f), Vector3.forward, .036f);
            RadioWhip(b, V(-.094f, .433f, -1.153f), .242f);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .126f, .341f, -1.059f + i * .09f),
                        V(side * .139f, .41f, -1.05f + i * .096f), .005f, .005f, Steel, 4);
                b.Box(side * .147f, -1.018f, .008f, .047f, .414f, .429f, f.Stripe);
                b.Box(side * .151f, -.953f, .005f, .009f, .414f, .425f, Lamp);

                // Paired louvres in the machinery deck between the two banks.
                float x = side * .088f;
                b.Box(x, -.306f, .058f, .088f, .14f, .17f, f.Carbon);
                for (int i = 0; i < 5; i++)
                    b.Box(x, -.37f + .032f * i, .053f, .007f, .169f, .183f, Steel);

                float cheek = side * .103f;
                b.Loft(cheek, f.Edge, f.Plate, .52f, (.522f, .151f, .019f, .017f),
                    (.688f, .169f, .038f, .042f), (.818f, .17f, .033f, .041f), (.991f, .151f, .012f, .013f));
                b.Box(cheek, .751f, .017f, .056f, .207f, .215f, f.Stripe);
                b.Box(cheek, .783f, .008f, .013f, .214f, .218f, f.Core);
            }
        }

        // Low Meridian
        static void IskurLowMeridianDetails(Forge b, Finish f)
        {
            // A pair of swept frames isolates the listening arrays from the pressure hull.
            var hydrophone = Joint;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float rail = side * .437f;
                IskurSpar(b, f, At(.118f, .116f, .397f), At(.43f, .041f, -.323f), .107f, .046f, .042f);
                IskurSpar(b, f, At(.129f, .065f, -1.097f), At(.432f, .044f, -.673f), .081f, .044f, .036f);
                b.Loft(rail, f.Edge, f.Plate, .64f,
                    (-.97f, .03f, .012f, .017f), (-.757f, .041f, .056f, .073f),
                    (-.649f, .045f, .065f, .092f), (-.317f, .045f, .065f, .092f),
                    (-.178f, .034f, .047f, .061f), (-.074f, .03f, .013f, .025f));
                b.Loft(rail, f.Stripe, f.Stripe, .64f, (-.405f, .045f, .068f, .095f), (-.334f, .045f, .068f, .095f));
                b.Loft(rail, f.Badge, f.Badge, .64f, (-.438f, .045f, .068f, .095f), (-.422f, .045f, .068f, .095f));
                b.Loft(side * .493f, f.Carbon, f.Badge, .48f,
                    (-.674f, .048f, .004f, .021f), (-.627f, .048f, .022f, .054f),
                    (-.31f, .048f, .022f, .054f), (-.287f, .048f, .004f, .021f));
                for (int i = 0; i < 4; i++)
                    b.Box(side * .514f, -.588f + i * .079f, .005f, .033f, .012f, .084f, hydrophone);
                b.Hull(Pierced, rail, -.55f, .039f, .094f, .117f, .146f, Steel, f.Badge);
                b.Box(rail, -.554f, .011f, .057f, .144f, .15f, hydrophone);
                b.Box(rail, -.598f, .012f, .009f, .149f, .153f, f.Core);
            }

            void PressureCollar(float z, float bore)
            {
                b.Tube(V(0, .238f, z), V(0, .286f, z), bore + .054f, bore + .047f, f.Edge, 16, f.Carbon);
                for (int sector = 0; sector < 16; sector++)
                {
                    float angle = sector * Mathf.PI / 8;
                    Vector3 a = V(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Vector3 c = V(Mathf.Cos(angle + Mathf.PI / 8), 0, Mathf.Sin(angle + Mathf.PI / 8));
                    void Lip(float r, float h, float next, float rise, Alloy paint, Vector3 normal)
                    {
                        Vector3 low = V(0, h, z), high = V(0, rise, z);
                        b.Quad(low + a * r, low + c * r, high + c * next, high + a * next, paint, normal);
                    }
                    Lip(bore + .005f, .285f, bore + .009f, .309f, Steel, -a);
                    Lip(bore + .009f, .309f, bore + .031f, .304f, sector % 4 == 1 ? f.Stripe : f.Plate, Vector3.up);
                    Lip(bore + .031f, .304f, bore + .046f, .285f, f.Badge, a);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (bore + .032f);
                    b.Hull(Chamfer, x, z, .021f, .074f, .246f, .308f, f.Edge, f.Carbon, .12f);
                    b.Tube(V(x, .307f, z - .062f), V(x, .307f, z + .062f), .013f, .013f, Piston);
                    for (int end = -1; end <= 1; end += 2)
                        b.Hull(Chamfer, x, z + end * .044f, .021f, .015f, .299f, .326f, f.Badge, f.Plate);
                    b.Box(x, z, .009f, .013f, .313f, .323f, f.Core);
                }
            }
            PressureCollar(-.119f, .125f);
            PressureCollar(-.539f, .101f);

            b.Shell(0, f.Edge, f.Plate, .52f, (.248f, .59f, .076f, .209f),
                (.279f, .577f, .088f, .191f), (.294f, .57f, .083f, .175f));
            b.Shell(0, Glass, Glass, .52f, (.293f, .57f, .079f, .169f), (.331f, .56f, .071f, .143f));
            b.Shell(0, f.Stripe, f.Plate, .52f, (.329f, .56f, .073f, .148f),
                (.34f, .559f, .077f, .153f), (.355f, .556f, .054f, .106f));
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(.08f * side, .29f, .617f), V(.07f * side, .334f, .595f), .007f, .006f, Piston, 6);
                b.Box(.075f * side, .52f, .005f, .026f, .306f, .314f, f.Core);
            }
        }

        // Hydroline
        private void HydrolineSuperstructure(Design design, Finish f, float floor, float deck)
        {
            var b = design.Hull;
            // Wide bridge wings overlook the transducer well and both side passages.
            float gallery = floor + .119f;
            Deckhouse(b, f.Plate, Steel, (floor - .006f, .117f, .237f, .597f),
                (gallery, .132f, .195f, .531f));
            b.Hull(Chamfer, 0, .456f, .294f, .215f, gallery - .019f, gallery, Joint, f.Edge);
            GeuCab(b, f, 0, .456f, gallery, .218f, .171f, .101f, .043f);
            for (int side = -1; side <= 1; side += 2)
            {
                GeuCatwalk(b, side * .282f, .327f, .585f, gallery, .046f);
                RadioWhip(b, V(side * .174f, gallery + .1f, .382f), .16f);
                b.Hull(Chamfer, side * .089f, 1.129f, .085f, .188f, deck, deck + .026f, Joint, f.Edge);
                b.Box(side * .089f, 1.129f, .066f, .146f, deck + .026f, deck + .032f, f.Plate);
            }

            // A raked mast carries the scanning bar above the fixed receiver panels.
            float yard = gallery + .178f;
            Deckhouse(b, f.Plate, Steel, (gallery, .1f, .117f, .144f),
                (yard, .04f, .072f, .074f));
            b.Hull(Chamfer, 0, .04f, .084f, .084f, yard, yard + .078f, Joint, f.Edge);
            for (int side = -1; side <= 1; side += 2)
                b.Box(side * .084f, .04f, .004f, .055f, yard + .011f, yard + .065f, Steel);
            GeuForemast(design, f, V(0, yard + .078f, .04f), .121f);

            // The machinery exhaust ends forward of the array winch.
            Deckhouse(b, f.Plate, Joint, (floor, -.608f, .145f, .134f),
                (gallery + .054f, -.684f, .112f, .105f));
            for (int i = -2; i <= 2; i++)
                b.Box(0, -.684f + i * .033f, .084f, .012f, gallery + .054f, gallery + .061f, Dark);
        }

        static void IskurHydrolineDetails(Forge b, Finish f)
        {
            // A three-point spider suspends the fleet relay lens inside the aft optical frame.
            Vector3 center = V(0, .445f, -.688f);
            Vector3 axis = V(0, .6f, .8f);
            Vector3 Rim(int index, float radius, float depth)
            {
                float angle = index * Mathf.PI * .2f;
                Vector3 ray = Vector3.right * Mathf.Sin(angle) + V(0, -.8f, .6f) * Mathf.Cos(angle);
                return center + ray * radius + axis * depth;
            }
            var prism = Glass;
            for (int i = 0; i < 10; i++)
            {
                Vector3 radial = Rim(i, 1, 0) + Rim(i + 1, 1, 0) - 2 * center;
                void Facet(float r, float z, float nextR, float nextZ, Alloy paint, Vector3 normal) =>
                    b.Quad(Rim(i, r, z), Rim(i + 1, r, z), Rim(i + 1, nextR, nextZ), Rim(i, nextR, nextZ), paint, normal);
                Alloy enamel = i == 2 || i == 7 ? f.Stripe : f.Plate;
                Facet(.26f, -.041f, .26f, .019f, f.Edge, radial);
                Facet(.26f, .019f, .244f, .042f, enamel, radial);
                Facet(.244f, .042f, .204f, .042f, enamel, axis);
                Facet(.204f, .042f, .19f, .022f, i == 2 || i == 7 ? prism : f.Badge, axis);
                Facet(.19f, .022f, .19f, -.041f, f.Conduit, -radial);
                Facet(.19f, -.041f, .26f, -.041f, enamel, -axis);
                if (i == 0 || i == 3 || i == 7)
                    b.Tube(Rim(i, .201f, -.018f), center, .016f, .01f, Piston, 6);
            }
            Vector3 Lens(float depth) => center + axis * depth;
            b.Tube(Lens(-.055f), Lens(.017f), .044f, .086f, f.Edge, 10, Steel);
            b.Tube(Lens(.016f), Lens(.044f), .088f, .079f, f.Plate, 10, f.Carbon);
            b.Tube(Lens(.043f), Lens(.056f), .063f, .057f, Glass, 10, prism);
            b.Tube(Lens(.055f), Lens(.064f), .033f, .022f, f.Badge, 10, f.Core);

            b.Hull(Chamfer, 0, -.613f, .135f, .174f, .148f, .206f, f.Edge, f.Plate);
            b.Box(0, -.732f, .093f, .019f, .206f, .21f, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                int index = side < 0 ? 9 : 1;
                Vector3 bearing = Rim(index, .231f, 0);
                Vector3 shoe = V(.088f * side, .198f, -.707f);
                Vector3 collar = Vector3.Lerp(shoe, bearing, .56f);
                IskurSpar(b, f, V(side * .092f, .185f, -.487f), bearing, .051f, .034f, .036f, side * Vector3.right);
                b.Tube(shoe, collar, .024f, .021f, f.Badge, 8, Steel);
                b.Tube(collar, bearing, .013f, .013f, Piston);
                b.Tube(Rim(index, .231f, -.052f), Rim(index, .231f, .053f), .036f, .036f, f.Edge, 10, Piston);
                b.Tube(Rim(index, .231f, .052f), Rim(index, .231f, .059f), .023f, .018f, f.Badge, 8, f.Core);
            }
        }

        // Blind Angle and Ghost Foil
        static readonly Vector2[] IskurSailPlan = Outline(
            -.08f, -1, .08f, -1, 1, .05f, 1, .76f, .43f, 1, -.43f, 1, -1, .76f, -1, .05f);

        void IskurFoilSail(Design design, Finish f, float h, float sail, bool pursuit)
        {
            Forge b = design.Hull;
            // Ghost Foil carries a lower sail with a longer run aft into the pressure hull.
            float roof = h + (pursuit ? .108f : .129f);
            float root = pursuit ? .322f : .256f;
            float chord = pursuit ? .194f : .152f;
            b.Hull(IskurSailPlan, 0, sail + .198f - root, .069f, root, h - .032f, h + .032f, f.Edge, f.Plate, .31f);
            b.Hull(IskurSailPlan, 0, sail + .12f - chord, .044f, chord, h + .01f, roof, f.Plate, f.Carbon, .09f);
            if (pursuit)
            {
                b.Post(0, sail - .157f, roof - .004f, roof + .038f, .009f, Joint);
                b.Post(0, sail - .157f, roof + .037f, roof + .043f, .01f, Steel);
            }
            b.Hull(Chamfer, 0, sail + .043f, .025f, .035f, roof - .002f, roof + .005f, Steel, Joint);
            b.Post(0, sail - .095f, roof - .003f, roof + .055f, .005f, Joint);
            b.Post(0, sail - .034f, roof - .004f, roof + .016f, .016f, f.Edge);

            var scope = new Forge();
            scope.Post(0, 0, .012f, .091f, .008f, Steel);
            scope.Hull(Chamfer, 0, .004f, .015f, .018f, .084f, .111f, Joint, f.Plate);
            scope.Box(0, .022f, .01f, .002f, .089f, .104f, Glass);
            Articulate(design, scope, V(0, roof, sail - .034f), Motion.Sweep);
        }

        static void IskurBlindAngleDetails(Forge b, Finish f)
        {
            // Open channels separate the passive hydrophones from the pressure hull.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float z) => V(side * x, 0, z);
                Vector3 outward = Vector3.right * side;
                void Rail(Vector3 innerA, Vector3 outerA, Vector3 innerB, Vector3 outerB, bool band)
                {
                    Vector3 Point(float t, float width, float height) =>
                        Vector3.Lerp(Vector3.Lerp(innerA, outerA, width), Vector3.Lerp(innerB, outerB, width), t)
                        + Vector3.up * height;
                    void Facet(float a, float c, float u, float y, float v, float h, Alloy paint, Vector3 normal) =>
                        b.Quad(Point(a, u, y), Point(c, u, y), Point(c, v, h), Point(a, v, h), paint, normal);

                    Facet(0, 1, 0, .009f, 0, .076f, Joint, -outward);
                    Facet(0, 1, 0, .076f, .16f, .099f, f.Edge, Vector3.up);
                    void Crown(float a, float c, Alloy paint) => Facet(a, c, .16f, .099f, .81f, .099f, paint, Vector3.up);
                    if (band)
                    {
                        Crown(0, .19f, f.Plate);
                        Crown(.19f, .39f, f.Stripe);
                        Crown(.39f, .44f, f.Plate);
                        Crown(.44f, .49f, f.Badge);
                        Crown(.49f, 1, f.Plate);
                    }
                    else Crown(0, 1, f.Plate);
                    Facet(0, 1, .81f, .099f, 1, .082f, f.Plate.Shade(.79f), Vector3.up);
                    Facet(0, 1, 1, .082f, 1, 0, f.Badge, outward);
                    Facet(0, 1, 1, 0, .78f, -.019f, f.Edge, Vector3.down);
                    Facet(0, 1, .78f, -.019f, .15f, -.019f, f.Carbon, Vector3.down);
                    Facet(0, 1, .15f, -.019f, 0, .009f, Joint, Vector3.down);
                }
                Vector3 heel = At(.282f, -.455f), aft = At(.365f, -.507f);
                Vector3 toe = At(.282f, -.041f), fore = At(.365f, .02f);
                Rail(At(.077f, -.686f), At(.077f, -.914f), heel, aft, false);
                Rail(heel, aft, toe, fore, false);
                Rail(toe, fore, At(.116f, .192f), At(.116f, .355f), true);

                for (int i = -2; i <= 2; i++)
                {
                    Vector3 seat = At(.362f, -.244f + i * .098f) + Vector3.up * .041f;
                    b.Tube(seat, seat + outward * .011f, .038f, .035f, Steel, 10, f.Carbon);
                    b.Tube(seat + outward * .01f, seat + outward * .015f, .028f, .022f, f.Edge, 10, Glass);
                }
                float x = side * .322f;
                b.Hull(Chamfer, x, -.245f, .021f, .178f, .097f, .106f, Steel, f.Carbon);
                b.Box(x, -.267f, .009f, .104f, .105f, .108f, f.Conduit);
                b.Box(x, -.123f, .009f, .018f, .105f, .109f, f.Core);
            }
        }

        // Ghost Foil
        static void IskurGhostFoilDetails(Forge b, Finish f)
        {
            // Swept outriggers carry the pursuit pumps clear of the hull's boundary layer.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .425f;
                Vector3 Axis(float z) => V(x, .042f, z);
                IskurSpar(b, f, V(side * .166f, .08f, -.125f), Axis(-.594f), .125f, .059f, .041f);
                IskurSpar(b, f, V(side * .117f, .042f, -1.162f), Axis(-.786f), .073f, .038f, .029f);
                b.Loft(x, f.Edge, f.Plate, .94f, (-.907f, .042f, .069f, .069f),
                    (-.82f, .042f, .092f, .092f), (-.693f, .042f, .105f, .105f),
                    (-.524f, .042f, .105f, .105f), (-.456f, .042f, .092f, .092f));
                b.Tube(Axis(-.592f), Axis(-.542f), .109f, .109f, f.Stripe, 16);
                b.Tube(Axis(-.617f), Axis(-.606f), .108f, .108f, f.Badge, 16);
                b.Tube(Axis(-.474f), Axis(-.442f), .099f, .094f, Steel, 16, f.Edge);
                b.Tube(Axis(-.445f), Axis(-.439f), .084f, .078f, f.Badge, 16, f.Carbon);
                for (int vane = 0; vane < 6; vane++)
                {
                    float angle = vane * Mathf.PI / 3;
                    Vector3 Spoke(float a, float r) => V(side * Mathf.Cos(a), Mathf.Sin(a), 0) * r;
                    b.Tube(Axis(-.435f) + Spoke(angle, .017f),
                        Axis(-.438f) + Spoke(angle + .4f, .081f), .009f, .005f, Steel, 5);
                }
                b.Tube(Axis(-.444f), Axis(-.413f), .029f, .012f, Piston, 10, f.Conduit);
                b.Tube(Axis(-.886f), Axis(-.95f), .079f, .061f, Joint, 16, f.Carbon);
                b.Tube(Axis(-.943f), Axis(-.96f), .024f, .017f, Steel);
                b.Hull(Pierced, x, -.698f, .041f, .087f, .127f, .153f, f.Edge, f.Badge);
                b.Box(x, -.691f, .014f, .048f, .151f, .158f, f.Conduit);
                b.Box(x, -.66f, .014f, .009f, .156f, .16f, f.Core);
            }

            b.Loft(0, f.Badge, f.Edge, .63f, (.958f, .16f, .064f, .022f),
                (1.192f, .164f, .135f, .058f), (1.396f, .145f, .144f, .057f),
                (1.566f, .117f, .116f, .043f), (1.615f, .093f, .078f, .018f));
            b.Loft(0, Glass, f.Conduit, .66f, (1.317f, .153f, .139f, .058f),
                (1.399f, .147f, .146f, .063f), (1.565f, .12f, .119f, .047f),
                (1.621f, .097f, .081f, .021f));
            b.Loft(0, f.Edge, f.Plate, .63f, (.993f, .166f, .057f, .023f),
                (1.19f, .171f, .136f, .063f), (1.374f, .157f, .146f, .061f),
                (1.484f, .148f, .083f, .044f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Tick(float x, float z) => V(side * x, .236f - .087f * (z - 1.19f) - .045f * x, z);
                b.Quad(Tick(0, 1.255f), Tick(.084f, 1.205f), Tick(.084f, 1.253f), Tick(0, 1.303f),
                    f.Stripe, Vector3.up);
                b.Tube(V(side * .091f, .161f, 1.568f), V(side * .047f, .163f, 1.575f),
                    .007f, .007f, f.Core, 6);
            }
        }
    }
}
