using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Recess the objective in a ceramic sunshade. The top lip projects
        // farther than the sill so reflections miss the dark return optic.
        static void IskurObjective(Forge b, Finish f, Vector3 mount, Vector3 sight, float size)
        {
            Vector3 axis = sight.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, axis).normalized;
            Vector3 up = Vector3.Cross(axis, right);
            Vector3 Along(float t) => mount + axis * (t * size);
            Vector3 Rim(Vector2 p, float t, float span) =>
                Along(t) + (p.x * right + p.y * up * .84f) * (size * span);
            b.Tube(Along(-.17f), Along(.46f), .59f * size, .62f * size, f.Edge, 10);
            b.Tube(Along(1.16f), Along(1.22f), .507f * size, .476f * size, Steel, 12, IskurFilter);
            for (int i = 0; i < Chamfer.Length; i++)
            {
                Vector2 a = Chamfer[i], c = Chamfer[(i + 1) % Chamfer.Length];
                Vector3 outward = (a.x + c.x) * right + (a.y + c.y) * up;
                float p = 1.47f + a.y * .18f, q = 1.47f + c.y * .18f;
                b.Face(Along(.41f), Rim(a, .41f, .741f), Rim(c, .41f, .741f), Joint, -axis);
                b.Face(Along(1.17f), Rim(a, 1.17f, .626f), Rim(c, 1.17f, .626f), f.Carbon, axis);
                b.Quad(Rim(a, .41f, .741f), Rim(c, .41f, .741f), Rim(c, q, .867f),
                    Rim(a, p, .867f), f.Plate, outward);
                b.Quad(Rim(a, p, .867f), Rim(c, q, .867f), Rim(c, q, .741f),
                    Rim(a, p, .741f), Steel, axis);
                b.Quad(Rim(a, p, .741f), Rim(c, q, .741f), Rim(c, 1.17f, .626f),
                    Rim(a, 1.17f, .626f), f.Carbon, -outward);
            }
        }

        // Star Pin
        static void IskurStarPinDetails(Forge b, Finish f)
        {
            // The three swept cage tips carry fixed, skyward optical pickups.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 60 + 120 * i, 0);
                Vector3 tip = turn * V(.541f, .533f, .89f);
                Vector3 axis = turn * V(.421f, .58f, .698f);
                b.Tube(tip - axis * .066f, tip + axis * .018f, .063f, .053f, f.Edge, 8);
                IskurObjective(b, f, tip + axis * .009f, axis, .087f);
            }
        }

        // Star Point
        static void IskurStarPointDetails(Forge b, Finish f)
        {
            // A single upward-facing tracker caps each of Star Point's five swept spars.
            for (int i = 0; i < 5; i++)
            {
                var turn = Quaternion.Euler(0, 36 + 72 * i, 0);
                Vector3 tip = turn * V(-.141f, .627f, 1.136f);
                Vector3 sight = turn * V(0, .8f, .6f);
                IskurObjective(b, f, tip - sight * .054f, sight, .086f);
            }
        }

        // North Star
        static void IskurNorthStarDetails(Forge b, Finish f)
        {
            // Each swept cage tip carries a pair of skyward rangefinders below the rotating rack.
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0, 30 + i * 60, 0);
                Vector3 tip = turn * V(.463f, .617f, 1.058f);
                Vector3 radial = V(tip.x, 0, tip.z).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, radial);
                Vector3 sight = radial * .6f + Vector3.up * .8f;
                b.Tube(tip - across * .131f, tip + across * .131f, .046f, .046f, f.Edge, 8, Steel);
                for (int s = -1; s <= 1; s += 2)
                    IskurObjective(b, f, tip + across * (.071f * s), sight, .067f);
            }
        }

        // Spindle I
        static void IskurSpindleIDetails(Forge b, Finish f)
        {
            // Tapered intake vanes span the two inclined spars of each outboard wing.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tip = V(s * 1.32f, .466f, -.224f);
                Vector3 rear = V(s * .796f, .34f, -.495f), front = V(s * .757f, .185f, .749f);
                Vector3 lip = V(-s * .029f, .012f, 0), crest = V(-s * .017f, .023f, 0);
                Vector3 toe = V(s * .028f, -.005f, 0), heel = V(s * .023f, -.013f, 0);
                for (int i = 0; i < 4; i++)
                {
                    float span = .333f - i * .075f;
                    Vector3 a = Vector3.Lerp(tip, rear, span / .524f);
                    Vector3 c = Vector3.Lerp(tip, front, span / .563f);
                    void BladeFace(Vector3 p, Vector3 q, Alloy paint, Vector3 normal) =>
                        b.Quad(a + p, c + p * .58f, c + q * .58f, a + q, paint, normal);
                    BladeFace(lip, crest, f.Plate, Vector3.up);
                    BladeFace(crest, toe, f.Stripe, Vector3.up);
                    BladeFace(toe, heel, f.Edge, Vector3.right * s);
                    BladeFace(heel, lip, f.Carbon, Vector3.down);
                }
                b.Hull(Pierced, s * 1.304f, tip.z, .061f, .096f, .421f, .534f, f.Plate, f.Edge, .18f);
                b.Hull(Pierced, s * 1.304f, tip.z, .028f, .054f, .53f, .548f, Glass, f.Core, .15f);
            }
        }

        // Spindle HQ II
        static void IskurSpindleHQIIDetails(Forge b, Finish f)
        {
            // Paired approach lights on the outer wing frames, clear of the lift fans.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.183f;
                Vector3 saddle = V(x, .813f, .566f);
                IskurSpar(b, f, V(s * .872f, .73f, .151f), saddle, .089f, .046f, .046f);
                IskurSpar(b, f, V(s * 1.297f, .613f, .606f), saddle, .059f, .087f, .046f, Vector3.forward);
                b.Hull(Chamfer, x, .566f, .124f, .078f, .797f, .84f, f.Edge, Steel);
                b.Hull(Chamfer, x, .574f, .141f, .081f, .831f, .866f, f.Carbon, Joint);
                b.Hull(Chamfer, x, .577f, .144f, .095f, .863f, .877f, f.Edge, f.Plate);
                b.Box(x, .596f, .017f, .065f, .876f, .879f, f.Stripe);
                for (int i = -3; i <= 3; i++)
                {
                    float lens = x + .034f * i;
                    b.Tube(V(lens, .85f, .649f), V(lens, .85f, .666f), .012f, .01f, Steel, 8, Glass);
                    b.Tube(V(lens, .85f, .665f), V(lens, .85f, .67f), .008f, .006f, Joint, 8, i == 0 ? f.Core : Lamp);
                }
            }
        }

        // Spindle Annex II
        static void IskurSpindleAnnexIIDetails(Forge b, Finish f)
        {
            // Swept marker fins lock into the two spars at each wingtip.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.294f;
                b.Hull(Wedge, x, .565f, .109f, .225f, .546f, .634f, f.Edge, Joint, .13f, 180);
                b.Hull(Wedge, x, .58f, .105f, .211f, .628f, .694f, Glass, f.Carbon, .04f, 180);
                b.Hull(Wedge, x, .559f, .116f, .247f, .689f, .732f, f.Edge, f.Plate, .085f, 180);
                b.Box(x, .739f, .075f, .019f, .731f, .736f, f.Stripe);
                Vector3 crest = V(s * 1.218f, .828f, .276f);
                IskurSupport(b, f, V(x, .675f, .554f), crest,
                    V(s * 1.083f, .497f, .118f), .103f, Vector3.right * s);
                for (int j = -1; j <= 1; j += 2)
                {
                    float lens = x + j * .032f;
                    b.Tube(V(lens, .662f, .778f), V(lens, .662f, .799f), .026f, .024f, f.Carbon, 8, Steel);
                    b.Tube(V(lens, .662f, .797f), V(lens, .662f, .806f), .018f, .016f, f.Edge, 8, j == s ? Lamp : f.Core);
                }
            }
        }

        // Spindle HQ III
        static void IskurSpindleHQIIIDetails(Spec d, Forge b, Finish f)
        {
            // The high optical spars meet the runway pylons at twin approach light banks.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .459f;
                Vector3 joint = V(x, 1.452f, -.168f);
                IskurSpar(b, f, V(s * .837f, .969f, .122f), joint, .083f, .049f, .047f, Vector3.forward);
                Vector3 foot = V(s * .611f, d.FactoryRoof - .045f, -.256f);
                Vector3 sleeve = Vector3.Lerp(foot, joint, .68f);
                b.Tube(foot, sleeve, .043f, .026f, f.Edge, 8, Steel);
                b.Tube(sleeve, joint, .017f, .017f, Piston);
                b.Hull(Wedge, x, -.162f, .114f, .158f, 1.394f, 1.448f, f.Edge, Joint, .12f, 180);
                b.Hull(Wedge, x, -.162f, .112f, .161f, 1.437f, 1.488f, Glass, f.Carbon, .04f, 180);
                b.Hull(Wedge, x, -.162f, .128f, .18f, 1.48f, 1.506f, f.Edge, f.Plate, .095f, 180);
                b.Panel(x, -.178f, .053f, .087f, 1.51f, f);
                for (int i = -2; i <= 2; i++)
                {
                    float u = x + i * .034f;
                    b.Tube(V(u, 1.464f, -.016f), V(u, 1.464f, .009f), .011f, .01f, Steel, 8, f.Carbon);
                    b.Tube(V(u, 1.464f, .007f), V(u, 1.464f, .014f), .009f, .007f, f.Edge, 8, i == 0 ? f.Core : Lamp);
                }
            }
        }

        // Spindle Annex III
        static void IskurSpindleAnnexIIIDetails(Spec d, Forge b, Finish f)
        {
            // The cooling towers carry an open diamond above the roof chevrons.
            // Its forward lens looks down the launch lane from behind the blast shield.
            float eye = d.FactoryRoof + .564f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 shoe = V(s * .794f, eye - .247f, -.525f);
                Vector3 nose = V(s * .067f, eye, -.319f);
                Vector3 tail = V(s * .038f, eye - .066f, -.895f);
                b.Hull(Pierced, shoe.x, shoe.z, .103f, .151f, shoe.y - .074f, shoe.y + .038f, f.Edge, f.Plate);
                IskurSpar(b, f, shoe, nose, .118f, .061f, .063f);
                IskurSpar(b, f, shoe, tail, .086f, .046f, .049f);
                Vector3 lower = shoe - Vector3.up * .065f;
                b.Tube(lower, nose - Vector3.up * .064f, .027f, .017f, Steel, 6);
                b.Tube(lower, tail - Vector3.up * .037f, .017f, .012f, Joint, 6);
            }
            b.Hull(Pierced, 0, -.894f, .113f, .097f, eye - .119f, eye - .021f, f.Edge, f.Stripe, .17f, 180);
            b.Hull(Pierced, 0, -.317f, .146f, .126f, eye - .092f, eye + .056f, f.Carbon, f.Edge);
            b.Hull(Pierced, 0, -.318f, .151f, .14f, eye + .047f, eye + .083f, f.Edge, f.Plate);
            b.Box(0, -.354f, .061f, .019f, eye + .082f, eye + .087f, f.Stripe);
            IskurObjective(b, f, V(0, eye - .031f, -.255f), V(0, -.42f, .908f), .076f);
        }

        // Aegis Lens
        static void IskurAegisLensDetails(Forge b, Finish f)
        {
            // The two fork tips carry a wide pair of skyward tracking lenses.
            Vector3 sight = V(0, .8f, .6f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tip = V(s * 1.026f, 1.166f, .308f);
                Vector3 bearing = tip + sight * .114f;
                b.Tube(tip - sight * .066f, tip + sight * .036f, .095f, .114f, f.Edge, 10);
                IskurObjective(b, f, tip, sight, .133f);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 side = Vector3.right * j;
                    Vector3 root = V(s * .95f, 1.038f, .166f) + side * .053f;
                    IskurSpar(b, f, root, bearing + side * .157f, .074f, .061f, .034f, side);
                    b.Tube(bearing + side * .105f, bearing + side * .19f, .078f, .072f, Joint, 8, f.Plate);
                    b.Tube(bearing + side * .187f, bearing + side * .201f, .051f, .044f, f.Edge, 8, f.Stripe);
                }
            }
        }

        // Capacitor Rack
        static void IskurCapacitorRackDetails(Forge b, Finish f)
        {
            // Ribbed ceramic bushings link the three capacitor terminals to the triangular bus.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 60 + 120 * i, 0);
                Vector3 cell = turn * V(0, .822f, .533f);
                Vector3 tap = turn * V(-.237f, 1.299f, .387f);
                b.Tube(cell, tap, .043f, .032f, f.Conduit);
                for (int j = 0; j < 2; j++)
                    b.Tube(Vector3.Lerp(cell, tap, .23f + .21f * j), Vector3.Lerp(cell, tap, .35f + .21f * j),
                        .09f, .052f, f.Plate, 8, f.Edge);
                b.Tube(tap - Vector3.up * .072f, tap + Vector3.up * .057f, .109f, .083f, f.Badge, 8, f.Stripe);
                b.Tube(tap + Vector3.up * .051f, tap + Vector3.up * .076f, .054f, .04f, f.Edge, 8, f.Core);
            }
        }

        // Lattice Forge
        static void IskurLatticeForgeDetails(Forge b, Finish f)
        {
            // Ceramic jaws cradle a faceted billet beyond the moving die.
            b.Hull(Pierced, 0, .647f, .302f, .268f, .118f, .491f, f.Edge, f.Badge, .12f);
            b.Hull(Rectangle, 0, .654f, .143f, .143f, .482f, .554f, Steel, f.Carbon, .12f, 45);
            b.Hull(Rectangle, 0, .654f, .108f, .108f, .548f, .607f, f.Conduit, f.Stripe, .11f, 45);
            b.Hull(Rectangle, 0, .654f, .109f, .109f, .596f, .709f, f.Stripe, Piston, .84f, 45);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 jaw = V(s * .202f, .593f, .654f);
                IskurSpar(b, f, V(s * .477f, .673f, .331f), jaw, .109f, .067f, .084f);
                b.Hull(Chamfer, jaw.x, jaw.z, .055f, .096f, .466f, .637f, f.Badge, f.Plate, .19f);
                b.Box(jaw.x, jaw.z, .023f, .052f, .633f, .649f, f.Stripe);
            }
        }

        // Grid Crucible
        static void IskurGridCrucibleDetails(Forge b, Finish f)
        {
            // The induction coil hangs from the pitched crosshead, clear of the fan below.
            Vector3 center = V(0, 1.678f, .024f), normal = V(0, .5f, .866f);
            Vector3 Spoke(int n) => V(Circle6[n].x, .866f * Circle6[n].y, -.5f * Circle6[n].y);
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = Spoke(i), c = Spoke((i + 1) % 6), radial = (a + c).normalized;
                Vector3 At(Vector3 v, float r, float depth) => center + v * r + normal * depth;
                void Band(float r, float h, float t, float k, Alloy paint, Vector3 face) =>
                    b.Quad(At(a, r, h), At(c, r, h), At(c, t, k), At(a, t, k), paint, face);
                Band(.328f, -.058f, .328f, .034f, f.Edge, radial);
                Band(.328f, .034f, .299f, .066f, f.Plate, radial + normal);
                Band(.299f, .066f, .231f, .066f, i % 3 == 1 ? f.Stripe : f.Plate, normal);
                Band(.231f, .066f, .197f, .028f, f.Badge, normal - radial);
                Band(.197f, .028f, .197f, -.058f, f.Carbon, -radial);
                Band(.197f, -.058f, .328f, -.058f, f.Plate, -normal);
                Vector3 lap = (c - a) * .008f;
                b.Tube(At(a, .211f, .048f) - lap, At(c, .211f, .048f) + lap, .013f, .013f, f.Conduit);
            }
            for (int s = -1; s <= 1; s += 2)
                IskurSpar(b, f, V(s * .55f, 1.645f, -.028f), V(s * .287f, center.y, center.z), .087f, .056f, .061f, normal);
        }

        // Light Cell I
        static void IskurLightCellIDetails(Forge b, Finish f)
        {
            // The five feed arms carry a pentagonal induction loop above the rotor.
            for (int i = 0; i < 5; i++)
            {
                float angle = 36 + 72 * i;
                Vector3 contact = Quaternion.Euler(0, angle, 0) * V(-.106f, 1.174f, .498f);
                b.Tube(contact, Quaternion.Euler(0, 72, 0) * contact, .021f, .021f, f.Conduit, 6);
                b.Hull(Pierced, contact.x, contact.z, .099f, .151f, 1.129f, 1.223f, f.Edge, f.Plate, .16f, angle + 168);
                b.Tube(contact + Vector3.up * .045f, contact + Vector3.up * .068f, .053f, .037f, f.Badge, 6, f.Core);
            }
        }

        // Light Cell II
        static void IskurLightCellIIDetails(Forge b, Finish f)
        {
            // Four folded cage tips carry induction contacts above the rotor.
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 45 + i * 90, 0);
                Vector3 tip = turn * V(.34f, 1.461f, .993f);
                Vector3 contact = turn * V(.346f, 1.555f, .461f);
                IskurSpar(b, f, tip, contact, .097f, .074f, .061f);
                b.Tube(contact - Vector3.up * .123f, contact + Vector3.up * .048f, .058f, .094f, f.Badge, 8, f.Edge);
                b.Tube(contact + Vector3.up * .044f, contact + Vector3.up * .079f, .076f, .049f, f.Stripe, 8, f.Core);
                b.Tube(contact - Vector3.up * .133f, contact - Vector3.up * .094f, .066f, .068f, f.Conduit, 8);
            }
        }

        // Light Cell III
        static void IskurLightCellIIIDetails(Forge b, Finish f)
        {
            // Six ceramic vanes turn in from the cage joints to an open induction ring.
            for (int i = 0; i < 6; i++)
            {
                float angle = 30 + 60 * i;
                Quaternion turn = Quaternion.Euler(0, angle, 0);
                Vector3 shoe = turn * V(-.346f, 1.875f, .718f);
                Vector3 lug = turn * V(0, 2.014f, .418f);
                Vector3 next = Quaternion.Euler(0, 60, 0) * lug;
                b.Hull(Pierced, shoe.x, shoe.z, .117f, .133f, 1.776f, 1.921f, f.Edge, f.Stripe, .17f, angle + 154);
                IskurSpar(b, f, shoe, lug, .119f, .063f, .055f);
                Vector3 drop = Vector3.up * .033f;
                b.Tube(lug - drop, next - drop, .048f, .048f, f.Badge);
                b.Tube(lug + drop, next + drop, .023f, .023f, f.Conduit);
                b.Hull(Pierced, lug.x, lug.z, .089f, .103f, 1.918f, 2.099f, f.Edge, f.Plate, .13f, angle + 180);
                b.Tube(V(lug.x, 2.096f, lug.z), V(lug.x, 2.116f, lug.z), .049f, .036f, f.Badge, 6, f.Core);
            }
        }

        // Zenith Gun
        static void IskurZenithGunDetails(Forge b, Finish f)
        {
            // The four spar tips seat on leveling jacks. The aft forks sit higher off the ground.
            for (int s = -1; s <= 1; s += 2)
            {
                void Jack(float x, float z, float seat, float angle)
                {
                    x *= s;
                    angle *= s;
                    b.Hull(Pierced, x, z, .182f, .239f, -.139f, .033f, Joint, f.Edge, .13f, angle);
                    b.Hull(Pierced, x, z, .159f, .214f, .026f, .075f, f.Carbon, Steel, .14f, angle);
                    b.Tube(V(x, .071f, z), V(x, seat - .059f, z), .077f, .077f, Piston);
                    b.Hull(Circle8, x, z, .116f, .116f, seat - .074f, seat + .021f, f.Edge, Joint, .09f);
                    b.Hull(Pierced, x, z, .154f, .184f, seat - .024f, seat + .104f, f.Plate, f.Plate, .17f, angle);
                    b.Hull(Circle8, x, z, .096f, .096f, seat + .099f, seat + .131f, f.Edge, f.Stripe, .09f);
                    b.Tube(V(x, seat + .128f, z), V(x, seat + .149f, z), .057f, .048f, f.Carbon, 8, Steel);
                    b.Tube(V(x, seat + .146f, z), V(x, seat + .155f, z), .027f, .019f, Joint, 6, f.Core);
                }
                Jack(.976f, .877f, .193f, 15);
                Jack(1.237f, -.671f, .371f, 151);
            }
        }

        // Weir Cell
        static void IskurWeirCellDetails(Forge b, Finish f)
        {
            // Three rim mounts hold each ceramic bearing bridge above the spinning fan.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hub = V(s * .435f, .796f, .16f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120 * Mathf.Deg2Rad;
                    Vector3 foot = hub + V(s * .301f * Mathf.Cos(a), -.072f, .301f * Mathf.Sin(a));
                    b.Tube(foot - Vector3.up * .069f, foot, .024f, .022f, f.Edge);
                    IskurSpar(b, f, hub, foot, .049f, .027f, .023f);
                }
                b.Tube(hub - Vector3.up * .034f, hub + Vector3.up * .035f, .073f, .062f, f.Edge, 10, f.Stripe);
                b.Tube(hub + Vector3.up * .031f, hub + Vector3.up * .045f, .033f, .024f, f.Carbon, 8, f.Core);
            }
        }

        // Counterphase
        static void IskurCounterphaseDetails(Forge b, Finish f)
        {
            // A pair of splayed tracking lenses bridges the forward fins below the turntable.
            b.Hull(Wedge, 0, .678f, .331f, .167f, .274f, .421f, f.Edge, f.Carbon, .122f);
            b.Hull(Pierced, 0, .699f, .081f, .169f, .357f, .449f, f.Plate, f.Stripe, .16f);
            for (int s = -1; s <= 1; s += 2)
            {
                IskurSpar(b, f, V(s * .461f, .474f, .403f), V(s * .219f, .378f, .733f), .069f, .047f, .043f);
                IskurObjective(b, f, V(s * .149f, .395f, .705f), V(s * .358f, .573f, .737f), .083f);
            }
        }

        // False Prism
        static void IskurFalsePrismDetails(Forge b, Finish f)
        {
            for (int i = 0; i < 3; i++)
            {
                float angle = 60f + i * 120f;
                Vector3 tip = Quaternion.Euler(0, angle, 0) * V(-.543f, 1.647f, .942f);
                Vector3 outward = Quaternion.Euler(0, angle - 30f, 0) * Vector3.forward;
                b.Hull(Pierced, tip.x, tip.z, .127f, .135f, 1.563f, 1.678f, f.Edge, f.Stripe, .21f, angle - 30f);
                IskurObjective(b, f, tip, (outward + Vector3.up).normalized, .114f);
            }
        }

        // Keelworks I
        static void IskurKeelworksIDetails(Forge b, Finish f)
        {
            // Recessed work lights on the arch shoulders illuminate the assembly rails.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .762f;
                Vector3 pivot = V(x, .837f, .256f), side = Vector3.right * s;
                b.Tube(pivot - side * .094f, pivot + side * .16f, .072f, .072f, Joint, 10, Steel);
                b.Tube(pivot + side * .158f, pivot + side * .181f, .062f, .053f, f.Edge, 10, f.Stripe);
                b.Hull(Wedge, x, .249f, .143f, .173f, .787f, .902f, f.Carbon, Joint, .08f, 180);
                b.Hull(Wedge, x, .239f, .164f, .211f, .893f, .941f, f.Edge, f.Plate, .12f, 180);
                b.Box(x, .27f, .03f, .133f, .938f, .947f, f.Stripe);
                Vector3 aim = V(-s * .29f, -.55f, .783f);
                // Short baffles and separate lamps keep the fixtures at human scale.
                b.Box(x, .416f, .104f, .019f, .815f, .869f, f.Carbon);
                for (int j = -3; j <= 3; j++)
                {
                    Vector3 seat = V(x + j * .029f, .846f, .43f);
                    b.Tube(seat, seat + aim * .023f, .013f, .012f, f.Edge, 8, Glass);
                    b.Tube(seat + aim * .022f, seat + aim * .026f, .009f, .008f, Steel, 8, Lamp);
                }
            }
        }

        // Keelworks HQ II
        static void IskurKeelworksHQIIDetails(Forge b, Finish f)
        {
            // A stereo inspection head hangs from the arch, looking down the outbound rails.
            b.Hull(Wedge, 0, .172f, .238f, .169f, .986f, 1.043f, f.Edge, f.Plate, .11f, 180);
            b.Hull(Wedge, 0, .181f, .216f, .184f, 1.035f, 1.148f, Glass, f.Carbon, .055f, 180);
            b.Hull(Wedge, 0, .189f, .249f, .219f, 1.14f, 1.201f, f.Plate, f.Plate, .126f, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(s * .851f, .836f, .275f);
                Vector3 lug = V(s * .167f, 1.016f, .258f);
                IskurSpar(b, f, root, lug, .077f, .05f, .039f);
                Vector3 stay = V(s * .512f, 1.038f, .137f);
                Vector3 joint = Vector3.Lerp(root, lug, .495f);
                Vector3 sleeve = Vector3.Lerp(stay, joint, .55f);
                b.Tube(stay, sleeve, .032f, .025f, f.Edge, 8, Joint);
                b.Tube(sleeve, joint, .016f, .016f, Piston);
                b.Hull(Chamfer, joint.x, joint.z, .048f, .082f, joint.y - .038f, joint.y + .035f, Joint, f.Stripe);
                b.Box(s * .054f, .22f, .028f, .121f, 1.2f, 1.207f, f.Stripe);
                b.Box(s * .054f, .356f, .028f, .008f, 1.2f, 1.207f, f.Badge);
                IskurObjective(b, f, V(s * .081f, 1.087f, .342f), V(0, -.573f, .82f), .064f);
            }
        }

        // Keelworks Annex II
        static void IskurKeelworksAnnexIIDetails(Forge b, Finish f)
        {
            // Twin hydraulic stays brace the forward corners of the open assembly arch.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = V(s * .764f, .218f, .853f);
                Vector3 shoulder = V(s * .877f, .963f, .158f);
                Vector3 hinge = V(s * .817f, .811f, .621f);
                Vector3 side = Vector3.right * s;
                b.Hull(Pierced, shoulder.x, shoulder.z, .122f, .151f, .912f, 1.026f, f.Edge, f.Plate);
                IskurSpar(b, f, shoulder, hinge, .115f, .083f, .065f);
                b.Hull(Wedge, foot.x, .812f, .083f, .123f, .174f, .284f, f.Edge, f.Stripe);
                Vector3 collar = Vector3.Lerp(foot, hinge, .58f);
                b.Tube(foot, Vector3.Lerp(foot, hinge, .54f), .076f, .061f, f.Plate);
                b.Tube(Vector3.Lerp(foot, hinge, .49f), collar, .069f, .068f, f.Stripe, 8, f.Edge);
                b.Tube(collar, hinge, .035f, .035f, Piston);
                b.Tube(hinge - side * .109f, hinge + side * .11f, .104f, .104f, f.Edge, 12, f.Carbon);
                b.Tube(hinge + side * .107f, hinge + side * .128f, .086f, .076f, Steel, 12, f.Plate);
                b.Tube(hinge + side * .126f, hinge + side * .139f, .049f, .046f, f.Badge, 8, f.Stripe);
                b.Tube(hinge + side * .137f, hinge + side * .146f, .022f, .019f, Joint, 8, f.Core);
            }
        }

        // Keelworks HQ III
        static void IskurKeelworksHQIIIDetails(Forge b, Finish f)
        {
            // The two high spars fold over the arch into glazed inspection bays above the rails.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .441f;
                Vector3 heel = V(x, 1.486f, -.243f), nose = V(x, 1.095f, .451f);
                Vector3 crown = V(x, 1.353f, .134f);
                b.Hull(Pierced, x, heel.z, .099f, .107f, 1.418f, 1.532f, f.Edge, f.Stripe);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 rib = V(x + s * j * .262f, 1.238f - j * .054f, .133f + j * .015f);
                    b.Face(heel, rib, crown, Glass, Vector3.up);
                    b.Face(nose, rib, crown, Glass, Vector3.up);
                    b.Face(heel, rib, crown, f.Carbon, Vector3.down);
                    b.Face(nose, rib, crown, f.Carbon, Vector3.down);
                    IskurSpar(b, f, rib, heel, .068f, .038f, .037f);
                    IskurSpar(b, f, rib, nose, .072f, .047f, .041f);
                }
                b.Tube(heel, crown, .026f, .037f, f.Edge, 6);
                b.Tube(crown, nose, .037f, .025f, f.Stripe, 6);
                b.Hull(Wedge, x, .442f, .127f, .141f, 1.003f, 1.111f, f.Carbon, Joint, .085f, 180);
                b.Hull(Wedge, x, .431f, .145f, .16f, 1.098f, 1.148f, f.Edge, f.Plate, .105f, 180);
                IskurObjective(b, f, V(x, 1.048f, .516f), V(-s * .32f, -.78f, .537f), .079f);
            }
        }

        // Keelworks Annex III
        static void IskurKeelworksAnnexIIIDetails(Forge b, Finish f)
        {
            // A ceramic inspection hood straddles the arch, sighted down the exit ramp.
            b.Hull(Wedge, 0, .138f, .255f, .206f, 1.198f, 1.273f, f.Edge, Steel, .12f, 180);
            b.Hull(Wedge, 0, .144f, .265f, .218f, 1.267f, 1.369f, Glass, f.Carbon, .038f, 180);
            b.Hull(Pierced, 0, .128f, .292f, .258f, 1.357f, 1.399f, f.Edge, f.Plate, .09f, 180);
            b.Hull(Pierced, 0, .123f, .115f, .201f, 1.395f, 1.411f, f.Badge, f.Stripe, .07f, 180);
            b.Chevrons(0, .229f, 1.413f, .068f, f.Plate, 3);
            IskurObjective(b, f, V(0, 1.274f, .319f), V(0, -.8f, .6f), .084f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 shoe = V(s * .819f, 1.179f, -.42f);
                Vector3 socket = V(s * .121f, 1.324f, .048f);
                b.Hull(Pierced, shoe.x, shoe.z, .105f, .157f, 1.136f, 1.206f, f.Edge, f.Plate, .14f, -12 * s);
                IskurSpar(b, f, shoe, socket, .091f, .054f, .048f);
                b.Tube(shoe - Vector3.up * .096f, socket - Vector3.up * .093f, .025f, .017f, Steel, 6);
                float x = s * .139f;
                b.Tube(V(x, 1.31f, .333f), V(x, 1.279f, .39f), .043f, .038f, f.Edge, 8, f.Carbon);
                b.Tube(V(x, 1.28f, .388f), V(x, 1.273f, .401f), .031f, .025f, Steel, 8, Lamp);
            }
        }

        // Balance Vault
        static void IskurBalanceVaultDetails(Forge b, Finish f)
        {
            // Paired transfer ports clamp the two banks of the Balance Vault together.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Chamfer, 0, s * .648f, .107f, .109f, .113f, .623f, f.Edge, Joint);
                b.Tube(V(0, .403f, s * .735f), V(0, .403f, s * .794f), .129f, .113f, f.Plate, 8, f.Stripe);
                b.Tube(V(0, .403f, s * .792f), V(0, .403f, s * .807f), .085f, .079f, Steel, 8, f.Carbon);
                b.Hull(Pierced, 0, s * .633f, .134f, .167f, .58f, .713f, f.Stripe, f.Plate, .15f, s > 0 ? 0 : 180);
                for (int side = -1; side <= 1; side += 2)
                    IskurSpar(b, f, V(side * .077f, .647f, s * .639f), V(side * .29f, .591f, s * .498f), .064f, .041f, .043f);
            }
        }

        // Vein Bore I
        static void IskurVeinBoreIDetails(Forge b, Finish f)
        {
            // Three hydraulic ground anchors damp the bore through the swept cage arms.
            for (int i = 0; i < 3; i++)
            {
                float angle = 60 + i * 120;
                Vector3 foot = Quaternion.Euler(0, angle, 0) * V(.256f, 0, 1.081f);
                Vector3 Ram(float h) => foot + Vector3.up * h;
                b.Hull(Pierced, foot.x, foot.z, .119f, .105f, -.116f, .066f, Joint, f.Plate, .17f, angle + 13);
                b.Tube(Ram(.058f), Ram(.307f), .04f, .04f, Steel, 8);
                b.Tube(Ram(.245f), Ram(.45f), .071f, .09f, f.Stripe, 8);
                b.Tube(Ram(.407f), Ram(.503f), .096f, .081f, f.Plate, 8, f.Edge);
                b.Tube(Ram(.498f), Ram(.522f), .052f, .043f, Joint, 6, Warning);
            }
        }

        // Vein Bore II
        static void IskurVeinBoreIIDetails(Forge b, Finish f)
        {
            // Three struts brace the feed head above the rotating spindle.
            Vector3 Feed(float y) => V(0, y, 0);
            b.Tube(Feed(1.413f), Feed(1.532f), .061f, .107f, f.Conduit, 9);
            b.Tube(Feed(1.521f), Feed(1.637f), .128f, .153f, f.Carbon, 9, f.Edge);
            b.Tube(Feed(1.632f), Feed(1.684f), .131f, .091f, f.Plate, 9, f.Stripe);
            b.Tube(Feed(1.681f), Feed(1.698f), .055f, .046f, Joint, 6, f.Core);
            for (int i = 0; i < 3; i++)
            {
                Vector3 lug = Quaternion.Euler(0, 60 + i * 120, 0) * V(.369f, 1.387f, 1.018f);
                Vector3 end = Feed(1.586f);
                b.Tube(lug - Vector3.up * .06f, lug + Vector3.up * .073f, .097f, .077f, f.Stripe, 6, f.Edge);
                b.Tube(lug, end, .026f, .02f, Steel, 6);
                b.Tube(Vector3.Lerp(lug, end, .07f), Vector3.Lerp(lug, end, .39f), .054f, .04f, f.Plate, 6, f.Stripe);
            }
        }

        // Vein Bore III
        static void IskurVeinBoreIIIDetails(Forge b, Finish f)
        {
            // Twin hoists on the unloading head lower the drill by its two shoulder pins.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Axle(float x) => V(s * x, 1.96f, .005f);
                b.Hull(Pierced, s * .207f, -.083f, .068f, .145f, 1.85f, 2.008f, f.Edge, f.Plate);
                b.Tube(Axle(.177f), Axle(.422f), .072f, .061f, f.Stripe, 10, f.Edge);
                b.Tube(Axle(.245f), Axle(.287f), .126f, .144f, f.Plate, 14, Joint);
                b.Tube(Axle(.28f), Axle(.369f), .104f, .104f, f.Carbon, 14);
                b.Tube(Axle(.363f), Axle(.398f), .144f, .127f, f.Stripe, 14, f.Plate);
                b.Tube(Axle(.414f), Axle(.437f), .043f, .037f, Joint, 8, Warning);
                Vector3 pin = V(.32f * s, 1.237f, .104f);
                b.Tube(pin, Axle(.325f) + Vector3.forward * .111f, .014f, .014f, Steel, 6);
                b.Tube(pin, pin + Vector3.up * .124f, .043f, .025f, f.Plate, 8, Warning);
            }
        }

        // Vector Cell
        static void IskurVectorCellDetails(Forge b, Finish f)
        {
            // The forward footing carries a stereo rangefinder below the turning rack.
            b.Hull(Pierced, 0, .721f, .412f, .212f, .138f, .409f, f.Edge, Steel, .18f);
            b.Hull(Pierced, 0, .744f, .389f, .162f, .399f, .514f, f.Carbon, Glass, .07f);
            b.Hull(Pierced, 0, .735f, .419f, .184f, .505f, .558f, f.Edge, f.Plate, .09f);
            b.Hull(Pierced, 0, .742f, .094f, .155f, .554f, .569f, f.Badge, f.Stripe, .07f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = V(s * .226f, .452f, .806f);
                IskurObjective(b, f, eye, V(s * .218f, .284f, .934f).normalized, .084f);
            }
        }

        // Shoal Yard I
        static void IskurShoalYardIDetails(Forge b, Finish f)
        {
            // Raked masts stay the two dock booms back to the rear pylons, clear of the slewing welders.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 heel = V(s * 1.08f, .78f, -.194f);
                Vector3 tip = V(s * .883f, .934f, .832f);
                Vector3 head = V(s * .995f, 1.173f, -.337f);
                Vector3 anchor = V(s * .819f, .672f, -.832f);
                IskurSpar(b, f, heel, head, .098f, .044f, .061f, Vector3.right * s);
                b.Tube(anchor, head, .018f, .013f, Steel);
                b.Tube(anchor, Vector3.Lerp(anchor, head, .31f), .049f, .033f, f.Edge, 8, Warning);
                b.Hull(Pierced, head.x, head.z, .076f, .115f, 1.122f, 1.219f, f.Edge, f.Plate);
                b.Tube(head, head + Vector3.up * .071f, .039f, .026f, f.Stripe, 8, Lamp);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 lug = Vector3.Lerp(heel, tip, i == 0 ? .53f : 1);
                    b.Hull(Wedge, lug.x, lug.z, .079f, .078f, lug.y - .045f, lug.y + .056f, f.Edge, f.Stripe, .14f, -11 * s);
                    b.Tube(lug, head, .012f, .012f, Steel, 6);
                    b.Tube(lug, Vector3.MoveTowards(lug, head, .155f), .027f, .02f, Joint, 8, Warning);
                }
                b.Tube(tip, tip + V(-s * .042f, -.079f, .031f), .051f, .061f, f.Plate, 10, Lamp);
            }
        }

        // Shoal Yard HQ II
        static void IskurShoalYardHQIIDetails(Forge b, Finish f)
        {
            // The forward davits hold magnetic lifting shoes above the parked welders.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .883f;
                Vector3 Axle(float z) => V(x, 1.277f, z);
                b.Tube(Axle(.795f), Axle(.855f), .063f, .106f, f.Plate, 12, f.Edge);
                b.Tube(Axle(.852f), Axle(.914f), .078f, .078f, f.Carbon, 12);
                b.Tube(Axle(.911f), Axle(.945f), .106f, .092f, f.Plate, 12, f.Stripe);
                b.Tube(Axle(.94f), Axle(.958f), .058f, .048f, f.Edge, 8, f.Carbon);
                b.Tube(Axle(.954f), Axle(.962f), .024f, .019f, Steel, 6, f.Core);
                for (int i = -1; i <= 1; i += 2)
                {
                    float lug = x + i * .048f;
                    b.Tube(V(x + i * .078f, 1.277f, .883f), V(lug, .951f, .883f), .009f, .009f, Steel, 6);
                    b.Tube(V(lug, .928f, .883f), V(lug, .977f, .883f), .023f, .015f, Warning, 6);
                }
                b.Hull(Wedge, x, .883f, .114f, .074f, .871f, .938f, f.Plate, f.Edge, .12f, 180);
                b.Hull(Wedge, x, .883f, .103f, .068f, .845f, .878f, Warning, Joint, .08f, 180);
                b.Hull(Wedge, x, .883f, .095f, .064f, .824f, .849f, f.Carbon, Joint, .08f, 180);
            }
        }

        // Shoal Yard Annex II
        static void IskurShoalYardAnnexIIDetails(Forge b, Finish f)
        {
            // A glazed slipway office spans the rear outriggers, behind both crane pivots.
            const float z = -.329f;
            b.Hull(Wedge, 0, z, .358f, .156f, .905f, .974f, f.Edge, f.Plate, .09f, 180);
            b.Hull(Wedge, 0, z, .323f, .144f, .971f, 1.054f, Joint, Steel, .045f, 180);
            b.Hull(Wedge, 0, z, .374f, .169f, 1.047f, 1.098f, f.Edge, f.Plate, .105f, 180);
            // Two storeys with the same glazing height as the main hall.
            for (int i = 0; i < 2; i++)
                FactoryWindows(b, 0, z + .143f, .982f + i * .054f, .216f, .022f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 outrigger = V(s * 1.162f, .85f, -.401f);
                IskurSpar(b, f, outrigger, V(s * .276f, 1.066f, -.302f), .096f, .072f, .048f);
                Vector3 foot = V(s * .819f, .79f, -.606f);
                Vector3 sill = V(s * .239f, .935f, -.341f);
                Vector3 sleeve = Vector3.Lerp(foot, sill, .42f);
                b.Tube(foot, sleeve, .043f, .033f, f.Edge, 8, Joint);
                b.Tube(sleeve, sill, .022f, .022f, Piston);
                b.Box(s * .049f, -.295f, .023f, .101f, 1.097f, 1.103f, f.Stripe);
                b.Box(s * .158f, -.181f, .061f, .017f, .91f, .945f, f.Carbon);
                b.Box(s * .158f, -.164f, .048f, .004f, .916f, .935f, Lamp);
            }
        }

        // Shoal Yard HQ III
        static void IskurShoalYardHQIIIDetails(Forge b, Finish f)
        {
            // A stereo inspection bridge links the four aft spar tips above the rotating array.
            b.Hull(Wedge, 0, -.614f, .256f, .248f, 1.632f, 1.709f, f.Edge, Joint, .12f, 180);
            b.Hull(Wedge, 0, -.602f, .263f, .252f, 1.697f, 1.835f, Glass, f.Carbon, .045f, 180);
            b.Hull(Wedge, 0, -.608f, .298f, .284f, 1.824f, 1.895f, f.Edge, f.Plate, .107f, 180);
            b.Hull(Pierced, 0, -.595f, .114f, .209f, 1.891f, 1.907f, f.Badge, f.Stripe, .08f, 180);
            b.Chevrons(0, -.495f, 1.909f, .08f, f.Plate, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 aft = V(s * .785f, 1.867f, -1.124f);
                b.Hull(Pierced, aft.x, aft.z, .104f, .119f, 1.798f, 1.927f, f.Edge, f.Plate, .16f);
                IskurSpar(b, f, aft, V(s * .157f, 1.841f, -.704f), .081f, .113f, .052f);
                Vector3 lug = V(s * .441f, 1.486f, -.243f);
                Vector3 socket = V(s * .176f, 1.674f, -.492f);
                Vector3 sleeve = Vector3.Lerp(lug, socket, .6f);
                b.Tube(lug - Vector3.right * .064f, lug + Vector3.right * .064f, .062f, .062f, f.Edge, 8, f.Stripe);
                b.Tube(lug, sleeve, .047f, .039f, f.Plate, 8, Joint);
                b.Tube(sleeve, socket, .025f, .025f, Piston);
                IskurObjective(b, f, V(s * .104f, 1.762f, -.385f), V(-s * .061f, -.682f, .729f), .077f);
            }
        }

        // Shoal Yard Annex III
        static void IskurShoalYardAnnexIIIDetails(Forge b, Finish f)
        {
            // The davits share a plate hoist parked above the rear hall, behind the crane pivots.
            const float z = -.344f;
            b.Hull(Pierced, 0, z, .208f, .224f, 1.526f, 1.641f, f.Edge, f.Plate, .13f);
            b.Hull(Pierced, 0, z, .077f, .178f, 1.637f, 1.653f, Joint, f.Stripe);
            b.Tube(V(-.153f, 1.474f, z), V(.153f, 1.474f, z), .098f, .098f, Steel, 14);
            b.Hull(Chamfer, 0, z, .331f, .058f, .992f, 1.064f, f.Edge, f.Plate, .08f);
            b.Box(0, z + .057f, .184f, .005f, 1.008f, 1.044f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 head = V(s * .129f, 1.573f, z);
                Vector3 davit = V(s * 1.086f, 1.446f, .338f);
                Vector3 heel = V(s * .819f, 1.058f, -.486f);
                IskurSpar(b, f, davit, head, .096f, .077f, .072f);
                IskurSpar(b, f, heel, head, .085f, .053f, .054f);
                b.Tube(V(s * .137f, 1.474f, z), V(s * .175f, 1.474f, z), .113f, .113f, f.Edge, 14, f.Stripe);
                float lug = s * .266f;
                for (int j = -1; j <= 1; j += 2)
                    b.Tube(V(s * .112f, 1.474f, z + j * .093f), V(lug, 1.043f, z + j * .042f), .009f, .009f, Steel, 6);
                b.Hull(Chamfer, lug, z, .063f, .079f, .974f, 1.083f, f.Plate, Warning, .15f);
                b.Hull(Chamfer, lug, z, .087f, .093f, .937f, .981f, f.Carbon, f.Edge, .08f);
                b.Box(lug, z + .079f, .036f, .005f, 1.007f, 1.029f, f.Core);
            }
        }

        // Total Lens
        static void IskurTotalLensDetails(Forge b, Finish f)
        {
            // Four horizon receivers sit on the swept cage tips, below the rotating array.
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 45 + 90 * i, 0);
                Vector3 hinge = turn * V(.547f, 1.43f, .938f);
                Vector3 outward = turn * V(.547f, 0, .938f).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, outward);
                Vector3 tail = hinge - .377f * outward - .087f * Vector3.up;
                IskurFork(b, f, hinge - .153f * across, tail, hinge + .153f * across, .053f);
                b.Tube(tail, hinge, .021f, .064f, f.Edge, 6);
                b.Tube(hinge - .184f * across, hinge + .184f * across, .069f, .069f, Joint);
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(hinge + s * .176f * across, hinge + s * .198f * across, .073f, .054f, f.Stripe, 8, f.Plate);
                IskurObjective(b, f, hinge, .866f * outward + .5f * Vector3.up, .125f);
            }
        }

        // Survey Lens
        static void IskurSurveyLensDetails(Forge b, Finish f)
        {
            // Each rear fork carries a fixed sky lens below the rotating array.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = V(s * .648f, .743f, -.749f);
                Vector3 gaze = V(s * .72f, .64f, .27f).normalized;
                Vector3 socket = elbow + gaze * .087f;
                b.Hull(Pierced, elbow.x, elbow.z, .107f, .138f, .676f, .801f, f.Edge, f.Plate, .21f, 69 * s);
                b.Tube(elbow, socket, .084f, .076f, f.Badge);
                b.Tube(socket - gaze * .024f, socket + gaze * .013f, .088f, .087f, f.Stripe);
                IskurObjective(b, f, socket, gaze, .117f);
            }
        }

        // Horizon Glass
        static void IskurHorizonGlassDetails(Forge b, Finish f)
        {
            // The two outer fork joints carry fixed horizon receivers below the sweeping array.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 joint = V(.946f * s, 1.439f, -.37f);
                Vector3 axis = V(.328f * s, .205f, .922f).normalized;
                Vector3 up = Vector3.ProjectOnPlane(Vector3.up, axis).normalized;
                b.Tube(joint - axis * .146f, joint + axis * .012f, .072f, .104f, f.Edge, 8);
                b.Tube(joint - axis * .067f, joint - axis * .025f, .093f, .102f, f.Stripe, 8);
                IskurObjective(b, f, joint, axis, .156f);
                IskurSpar(b, f, joint - axis * .135f + up * .055f, joint + axis * .238f + up * .14f,
                    .061f, .119f, .026f, up);
            }
        }

        // Lens Shield
        static void IskurLensShieldDetails(Forge b, Finish f)
        {
            // A split focusing ring rides on the two fixed forks outside the scanner's sweep.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hub = V(s * .923f, 1.29f, .048f);
                b.Tube(hub - Vector3.up * .079f, hub + Vector3.up * .056f, .085f, .112f, f.Edge, 12, f.Plate);
                b.Tube(hub + Vector3.up * .051f, hub + Vector3.up * .081f, .078f, .058f, Glass, 10, f.Conduit);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 knuckle = V(s * .704f, 1.203f, end * .469f);
                    IskurSpar(b, f, hub, knuckle, .094f, .069f, .046f);
                    IskurSpar(b, f, knuckle, V(s * .321f, 1.117f, end * .686f), .072f, .026f, .039f);
                    b.Tube(knuckle - Vector3.up * .048f, knuckle + Vector3.up * .049f, .067f, .077f, f.Edge, 8, f.Stripe);
                }
            }
        }

        // Great Facet
        static void IskurGreatFacetDetails(Forge b, Finish f)
        {
            // Five inward-facing prism mounts sit on the twisted cage above the rotating array.
            for (int i = 0; i < 5; i++)
            {
                Vector3 joint = Quaternion.Euler(0, 36 + 72 * i, 0) * V(.514f, 1.821f, .957f);
                Vector3 radial = V(joint.x, 0, joint.z).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, radial);
                float angle = Mathf.Atan2(radial.x, radial.z) * Mathf.Rad2Deg;
                Vector3 lens = radial * .638f + Vector3.up * 2.031f;
                b.Hull(Pierced, joint.x, joint.z, .179f, .133f, 1.748f, 1.896f, f.Edge, f.Stripe, .19f, angle);
                IskurSpar(b, f, joint + Vector3.up * .051f, lens, .178f, .084f, .066f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 seat = joint - radial * .204f + across * (.281f * s);
                    b.Tube(seat, lens + across * (.059f * s), .035f, .022f, Steel, 6);
                }
                b.Hull(Circle6, lens.x, lens.z, .124f, .133f, 1.969f, 2.078f, f.Plate, f.Carbon, .13f, angle);
                b.Hull(Circle6, lens.x, lens.z, .074f, .081f, 2.073f, 2.158f, f.Conduit, f.Core, .64f, angle);
            }
        }

        // Azimuth Silo
        static void IskurAzimuthSiloDetails(Forge b, Finish f)
        {
            // The rear fins carry an optical gantry aft of the sliding doors.
            const float bridge = -.736f;
            b.Hull(Pierced, 0, bridge, .182f, .171f, 1.207f, 1.305f, f.Edge, Steel, .14f, 180);
            b.Hull(Pierced, 0, bridge, .171f, .161f, 1.296f, 1.388f, Glass, f.Carbon, .055f, 180);
            b.Hull(Pierced, 0, bridge, .198f, .188f, 1.378f, 1.423f, f.Edge, f.Plate, .11f, 180);
            b.Hull(Pierced, 0, bridge, .062f, .148f, 1.419f, 1.431f, f.Badge, f.Stripe, .07f, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 heel = V(s * .562f, .966f, -.584f);
                Vector3 seat = V(s * .112f, 1.251f, -.722f);
                Vector3 shoulder = V(s * .48f, 1.287f, -.795f);
                Vector3 crown = V(s * .119f, 1.28f, bridge);
                IskurSpar(b, f, shoulder, crown, .081f, .058f, .043f);
                b.Tube(heel, seat, .037f, .022f, Steel, 6);
                b.Tube(heel, Vector3.Lerp(heel, seat, .39f), .049f, .042f, f.Edge, 6);
                b.Tube(Vector3.Lerp(heel, seat, .44f), Vector3.Lerp(shoulder, crown, .48f), .016f, .019f, f.Plate, 6);
                b.Hull(Chamfer, s * .461f, -.843f, .099f, .086f, 1.317f, 1.398f, f.Badge, f.Edge);
                b.Box(s * .461f, -.843f, .057f, .023f, 1.394f, 1.41f, Lamp);
                float x = s * .052f;
                b.Tube(V(x, 1.337f, -.59f), V(x, 1.337f, -.552f), .04f, .036f, f.Edge, 8, Glass);
                b.Tube(V(x, 1.337f, -.555f), V(x, 1.337f, -.545f), .024f, .019f, f.Carbon, 8, f.Core);
            }
        }

        // Depth Lens
        static void IskurDepthLensDetails(Forge b, Finish f)
        {
            // The two outrigger tips suspend hydrophones below the waterline.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tip = V(s * 1.227f, .212f, .224f);
                Vector3 At(float y) => tip + y * Vector3.up;
                b.Tube(At(-.343f), At(-.076f), .058f, .084f, f.Carbon);
                b.Tube(At(-.119f), At(-.046f), .085f, .108f, f.Stripe);
                b.Tube(At(-.053f), At(.069f), .107f, .122f, f.Plate, 8, f.Edge);
                b.Tube(At(.064f), At(.088f), .089f, .076f, Joint, 8, Glass);
                b.Tube(At(.085f), At(.102f), .036f, .026f, f.Conduit, 8, f.Core);
            }
        }

        // Depth Grid
        static void IskurDepthGridDetails(Forge b, Finish f)
        {
            // The forward spars carry three dipping hydrophones on a shallow chevron.
            Vector3 crown = V(0, .242f, 1.265f);
            Vector3 tip = V(.594f, .116f, 1.177f);
            for (int s = -1; s <= 1; s += 2)
                IskurSpar(b, f, crown, V(s * tip.x, tip.y, tip.z), .077f, .048f, .055f);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 seat = i == 0 ? crown : Vector3.Lerp(crown, V(i * tip.x, tip.y, tip.z), .56f);
                Vector3 At(float y) => seat + Vector3.up * y;
                b.Tube(V(seat.x, -.143f, seat.z), At(-.061f), .063f, .099f, f.Carbon);
                b.Tube(At(-.084f), At(-.018f), .101f, .105f, f.Stripe);
                b.Tube(At(-.023f), At(.087f), .109f, .092f, f.Plate, 8, Glass);
                b.Tube(At(.082f), At(.106f), .042f, .031f, f.Edge, 8, f.Core);
            }
        }

        // Runway Cell I
        static void IskurRunwayCellIDetails(Forge b, Finish f)
        {
            // Low service hatch at the berth, with amber guides inside the approach lights.
            b.Hull(Chamfer, 0, 0, .202f, .202f, .209f, .220f, f.Edge, f.Stripe, .09f, 45);
            b.Box(0, 0, .152f, .152f, .221f, .221f, f.Carbon, 45);
            b.Box(0, 0, .118f, .035f, .223f, .223f, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(0, s * .077f, .035f, .042f, .223f, .223f, f.Plate);
                for (int k = -1; k <= 1; k += 2)
                    b.Box(s * .412f, k * .064f, .015f, .075f, .220f, .220f, Warning, s * k * 31);
            }
        }

        // Runway Cell II
        static void IskurRunwayCellIIDetails(Forge b, Finish f)
        {
            // The two outboard forks cradle hose reels with ceramic flanges and violet hub lights.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Hub(float y) => V(s * 1.004f, y, .166f);
                IskurSpar(b, f, V(s * .736f, .262f, .033f), Hub(.309f), .132f, .098f, .059f);
                b.Tube(Hub(.277f), Hub(.346f), .106f, .158f, f.Edge, 12);
                b.Tube(Hub(.346f), Hub(.464f), .129f, .129f, f.Carbon, 12);
                b.Tube(V(s * .756f, .367f, -.065f), V(s * 1.021f, .404f, .074f), .031f, .031f, f.Carbon);
                b.Tube(Hub(.464f), Hub(.502f), .158f, .139f, f.Plate, 12);
                b.Tube(Hub(.502f), Hub(.521f), .092f, .079f, f.Stripe, 10, f.Badge);
                b.Tube(Hub(.521f), Hub(.529f), .038f, .032f, Steel, 8, f.Core);
                IskurSpar(b, f, V(s * 1.324f, .586f, .183f), V(s * 1.114f, .482f, .166f), .06f, .044f, .037f);
            }
        }

        // Auxiliary Lens
        static void IskurAuxiliaryLensDetails(Forge b, Finish f)
        {
            IskurObjective(b, f, V(0, .43f, .457f), V(0, .56f, .828f), .142f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pin = V(.183f * s, .508f, .573f);
                IskurSpar(b, f, V(.213f * s, .105f, .685f), pin, .061f, .039f, .047f, Vector3.forward);
                b.Tube(V(.118f * s, pin.y, pin.z), pin + Vector3.right * (.038f * s), .049f, .047f, f.Edge, 8, Steel);
            }
        }

        // Array Gantry
        static void IskurArrayGantryDetails(Forge b, Finish f)
        {
            // The gantry's open diamond truss carries two inspection lenses above the tool sweep.
            Vector3 crown = V(0, 1.913f, -.787f);
            b.Hull(Pierced, 0, crown.z, .221f, .163f, 1.804f, 1.951f, f.Carbon, f.Stripe);
            b.Hull(Pierced, 0, crown.z, .174f, .149f, 1.934f, 1.997f, f.Edge, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 shoe = V(.76f * s, 1.634f, -.722f);
                Vector3 brace = Vector3.Lerp(shoe, crown, .53f);
                b.Hull(Pierced, shoe.x, shoe.z, .12f, .16f, 1.569f, 1.725f, f.Edge, f.Stripe);
                IskurSpar(b, f, shoe, crown, .119f, .068f, .053f);
                b.Tube(brace, V(.155f * s, 1.474f, -.855f), .024f, .017f, Steel, 6);
                b.Tube(shoe + Vector3.up * .068f, brace + Vector3.up * .045f, .017f, .017f, f.Conduit, 6);
                IskurObjective(b, f, V(.085f * s, 1.875f, -.692f), V(-.135f * s, -.49f, .861f), .068f);
            }
        }

        // Blank Lens
        static void IskurBlankLensDetails(Forge b, Finish f)
        {
            // The fork tips carry a split waveguide, pitched down at the two forward lenses.
            Vector3 bridge = V(0, 2.342f, -1.067f);
            b.Hull(Pierced, 0, bridge.z, .154f, .162f, 2.246f, 2.385f, f.Edge, f.Plate);
            b.Hull(Pierced, 0, bridge.z, .086f, .121f, 2.38f, 2.407f, f.Carbon, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 fork = V(s * 1.039f, 2.127f, -.641f);
                Vector3 rear = V(s * .586f, 2.293f, -.993f);
                Vector3 bend = V(s * 1.094f, 1.994f, .148f);
                Vector3 lens = V(s * .743f, 1.867f, .726f);
                IskurSpar(b, f, fork, rear, .119f, .094f, .062f);
                IskurSpar(b, f, bridge, rear, .128f, .094f, .061f);
                IskurSpar(b, f, fork, bend, .126f, .092f, .063f);
                IskurSpar(b, f, bend, lens, .093f, .052f, .043f);
                b.Hull(Pierced, fork.x, fork.z, .163f, .176f, 2.044f, 2.194f, f.Edge, f.Plate, .12f, -s * 58);
                b.Hull(Pierced, fork.x, fork.z, .088f, .141f, 2.19f, 2.217f, f.Carbon, f.Stripe, .12f, -s * 58);
                b.Hull(Circle8, rear.x, rear.z, .103f, .11f, 2.249f, 2.336f, Joint, f.Edge);
                b.Hull(Circle8, bend.x, bend.z, .108f, .105f, 1.939f, 2.046f, Joint, f.Edge);
                b.Tube(fork - Vector3.up * .079f, bend - Vector3.up * .052f, .026f, .021f, Steel, 6);
                IskurObjective(b, f, lens, V(-s * .65f, -.13f, .748f), .079f);
            }
        }

        // Current Coil
        static void IskurCurrentCoilDetails(Forge b, Finish f)
        {
            // Swept intake guides tie the four flared cage tips to the fixed turbine rim.
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 45 + i * 90, 0);
                Vector3 tip = turn * V(.111f, .656f, 1.179f);
                Vector3 seat = turn * V(.301f, .857f, .323f);
                IskurSpar(b, f, tip, seat, .097f, .065f, .046f);
                b.Tube(seat - Vector3.up * .186f, seat + Vector3.up * .016f, .079f, .069f, f.Plate, 8, f.Edge);
                b.Tube(seat + Vector3.up * .013f, seat + Vector3.up * .035f, .056f, .047f, f.Stripe, 8, f.Carbon);
                b.Tube(seat + Vector3.up * .032f, seat + Vector3.up * .041f, .024f, .021f, f.Conduit, 8, f.Core);
            }
        }

        // Depth Pin
        static void IskurDepthPinDetails(Forge b, Finish f)
        {
            // A forked yoke braces the Depth Pin's forward hydrophone at the waterline.
            Vector3 Pin(float y) => V(0, y, .868f);
            b.Tube(Pin(-.186f), Pin(.173f), .129f, .15f, f.Carbon, 10);
            b.Tube(Pin(.138f), Pin(.201f), .166f, .161f, f.Stripe, 10);
            b.Tube(Pin(.197f), Pin(.276f), .145f, .138f, Glass, 10);
            for (int s = -1; s <= 1; s += 2)
                IskurSpar(b, f, V(s * .417f, .257f, .523f), V(s * .084f, .23f, .85f), .098f, .059f, .047f);
            b.Tube(Pin(.269f), Pin(.315f), .16f, .126f, f.Plate, 10, f.Plate);
            b.Tube(Pin(.312f), Pin(.332f), .093f, .081f, f.Edge, 10, Joint);
            b.Tube(Pin(.328f), Pin(.347f), .05f, .037f, f.Conduit, 8, f.Core);
        }

        // Counterdepth
        static void IskurCounterdepthDetails(Forge b, Finish f)
        {
            // A ceramic brow shelters the paired hydrophone banks between the launch pontoons.
            b.Hull(Pierced, 0, .695f, .315f, .222f, .077f, .222f, f.Edge, Joint, .062f);
            b.Hull(Pierced, 0, .695f, .30f, .207f, .216f, .343f, Glass, f.Carbon, .02f);
            b.Hull(Pierced, 0, .695f, .333f, .232f, .337f, .39f, f.Plate, f.Plate, .096f);
            b.Hull(Pierced, 0, .69f, .087f, .163f, .387f, .396f, f.Edge, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    float x = .038f + i * .07f, z = .901f - .325f * x;
                    b.Box(s * x, z, .021f, .013f, .217f, .34f, f.Edge, s * 18);
                    b.Box(s * (x + .004f), z + .013f, .011f, .004f, .252f, .306f, f.Core, s * 18);
                }
        }

        // Optical Pin
        static void IskurOpticalPinDetails(Forge b, Finish f)
        {
            // The forward rangefinder sits between two tapered banks of cooling vanes.
            b.Hull(Pierced, 0, .695f, .309f, .192f, .132f, .338f, f.Edge, f.Carbon, .12f);
            b.Hull(Pierced, 0, .696f, .087f, .194f, .315f, .369f, f.Plate, f.Stripe, .08f);
            IskurObjective(b, f, V(0, .258f, .824f), V(0, .342f, .94f), .078f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    float span = .067f - .009f * i;
                    b.Box(s * (.089f + span), .64f + .046f * i, span, .012f, .332f, .355f, f.Plate, s * 12);
                }
        }

        // Farsight Pin
        static void IskurFarsightPinDetails(Forge b, Finish f)
        {
            // Stepped ceramic heat sinks fill the two open bays below the traverse ring.
            for (int s = -1; s <= 1; s += 2)
            {
                float angle = s * 90f;
                b.Hull(Pierced, s * .747f, 0, .242f, .233f, .102f, .212f, f.Edge, Steel, .12f, angle);
                b.Hull(Wedge, s * .715f, 0, .192f, .136f, .206f, .434f, f.Carbon, Joint, .08f, angle);
                for (int i = 0; i < 3; i++)
                {
                    float y = .235f + i * .067f;
                    b.Hull(Pierced, s * (.794f - i * .036f), 0, .226f, .242f, y, y + .032f, f.Edge, f.Plate, .085f, angle);
                }
                b.Hull(Pierced, s * .724f, 0, .224f, .204f, .428f, .491f, f.Plate, f.Plate, .115f, angle);
                b.Hull(Pierced, s * .724f, 0, .066f, .151f, .487f, .497f, f.Edge, f.Stripe, .08f, angle);
            }
        }

        // Faceplate
        static void IskurFaceplateDetails(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // Seat the indicator rail on the outer forks, clear of the sliding beacon.
                float x = s * .526f;
                IskurSpar(b, f, V(x, 1.184f, 0), V(s * .809f, 1.043f, .022f), .108f, .079f, .062f);
                b.Hull(Chamfer, x, 0, .076f, .126f, 1.111f, 1.294f, f.Plate, f.Plate, .21f);
                b.Box(x, 0, .026f, .104f, 1.288f, 1.298f, f.Stripe);
            }
        }
    }
}
