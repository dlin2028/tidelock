using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Roof Hook
        static void GeuRoofHookDetails(Forge b, Finish f)
        {
            // A single sky-facing optic sits in a guarded recess between the forward braces.
            b.Shell(0, Joint, f.Plate, .26f, (.114f, .778f, .179f, .121f),
                (.19f, .793f, .192f, .131f), (.411f, .654f, .163f, .065f));
            Vector3 Lens(float t) => V(0, .303f + .68f * t, .819f + .733f * t);
            b.Tube(Lens(-.047f), Lens(.019f), .133f, .128f, f.Stripe, 16, f.Edge);
            b.Tube(Lens(.016f), Lens(.042f), .111f, .102f, Joint, 16, f.Carbon);
            b.Tube(Lens(.04f), Lens(.055f), .087f, .079f, Steel, 16, Glass);
            b.Tube(Lens(.053f), Lens(.061f), .033f, .027f, Glass, 12, f.Core);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .155f, .185f, .919f), V(s * .15f, .407f, .719f), .024f, .018f, f.Edge, 6, Warning);
        }

        // Skyward
        static void GeuSkywardDetails(Forge b, Finish f)
        {
            // Three sky-facing optical ports share a sloped housing between the forward buttresses.
            b.Shell(0, Joint, f.Plate, .26f, (.119f, .771f, .207f, .133f),
                (.216f, .77f, .212f, .14f), (.376f, .71f, .203f, .08f));
            b.Hull(Chamfer, 0, .738f, .188f, .061f, .367f, .394f, f.Edge, f.Stripe, .09f);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 Port(float t) => V(i * .127f, .296f + .6f * t, .85f + .8f * t);
                b.Tube(Port(-.038f), Port(.016f), .061f, .058f, f.Carbon, 10, f.Edge);
                b.Tube(Port(.014f), Port(.026f), .047f, .042f, Steel, 10, Glass);
                b.Tube(Port(.024f), Port(.03f), .019f, .016f, Glass, 8, i == 0 ? f.Core : Lamp);
            }
        }

        // Ceiling Rail
        static void GeuCeilingRailDetails(Forge b, Finish f)
        {
            // A skyward phased array nestles between the two forward buttresses.
            b.Shell(0, f.Plate, f.Edge, .25f, (.183f, .785f, .209f, .148f),
                (.26f, .794f, .262f, .19f), (.61f, .604f, .262f, .17f));
            Vector3 FacePoint(float x, float y, float lift = 0) => V(x, y, 1.14f - .6f * y + lift);
            void Tile(float x, float y, float w, float h, float lift, Alloy finish)
            {
                b.Quad(FacePoint(x - w, y - h, lift), FacePoint(x + w, y - h, lift),
                    FacePoint(x + w, y + h, lift), FacePoint(x - w, y + h, lift), finish, Vector3.forward);
            }
            Tile(0, .435f, .227f, .16f, .004f, Steel);
            for (int row = -1; row <= 1; row++)
                for (int col = -2; col <= 2; col++)
                    Tile(.088f * col, .435f + .098f * row, .04f, .045f, .008f, Glass);
            b.Hull(Chamfer, 0, .925f, .263f, .091f, .205f, .283f, Joint, f.Edge, .08f);
            b.Hull(Chamfer, 0, .711f, .266f, .109f, .588f, .651f, f.Plate, f.Stripe, .1f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(FacePoint(s * .236f, .264f), FacePoint(s * .236f, .603f), .026f, .021f, f.Edge, 6);
                b.Box(s * .179f, 1.013f, .037f, .008f, .236f, .255f, f.Core);
            }
            for (int i = -1; i <= 1; i++)
                b.Box(i * .063f, .73f, .019f, .058f, .649f, .656f, f.Badge);
        }

        // Flight Works I
        static void GeuFlightWorksIDetails(Spec d, Forge b, Finish f)
        {
            // A low launch-control gallery between the swept canopies, behind the blast deflector.
            float sill = d.FactoryRoof + .073f;
            b.Hull(Chamfer, 0, -.25f, .359f, .092f, sill - .13f, sill, f.Plate, f.Edge, .068f);
            b.Shell(0, Glass, Glass, .28f, (sill - .003f, -.249f, .316f, .084f),
                (sill + .081f, -.235f, .348f, .103f));
            float cap = sill + .108f;
            b.Hull(Chamfer, 0, -.234f, .377f, .115f, sill + .077f, cap, Joint, f.Plate, .069f);
            b.Box(0, -.234f, .302f, .086f, cap - .003f, cap + .005f, f.Stripe);
            b.Chevrons(0, -.234f, cap + .008f, .115f, f.Badge, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = s * (.052f + i * .101f);
                    b.Tube(V(x, sill - .005f, -.164f), V(x * 1.09f, sill + .081f, -.132f),
                        .009f, .009f, f.Edge, 4);
                }
                b.Box(s * .206f, -.274f, .074f, .012f, cap + .008f, cap + .008f, f.Badge);
                b.Box(s * .161f, -.238f, .065f, .009f, cap + .008f, cap + .008f, f.Badge);
                b.Box(s * .308f, -.158f, .031f, .009f, sill - .052f, sill - .011f, Joint);
                b.Box(s * .308f, -.149f, .019f, .004f, sill - .041f, sill - .022f, Lamp);
            }
        }

        // Flight Works HQ II
        static void GeuFlightWorksHQIIDetails(Forge b, Finish f)
        {
            // A swept flight crest bridges the launch truss and the two outboard control cabs.
            b.Hull(Chamfer, 0, .139f, .168f, .078f, .838f, .951f, Joint, f.Edge);
            b.Hull(Chamfer, 0, .135f, .146f, .162f, .923f, .989f, f.Plate, f.Edge, .083f);
            b.Hull(Chamfer, 0, .135f, .122f, .138f, .985f, .999f, Joint, f.Stripe, .086f);
            b.Box(0, .294f, .093f, .009f, .934f, .972f, f.Carbon);
            for (int s = -1; s <= 1; s += 2)
            {
                float angle = s * 22f;
                b.Box(s * .039f, .135f, .021f, .091f, .997f, 1.005f, f.Badge);
                b.Box(s * .039f, .303f, .021f, .006f, .942f, .964f, Lamp);
                b.Hull(Chamfer, s * .526f, -.075f, .062f, .057f, .814f, .929f, Joint, Steel);
                b.Hull(Chamfer, s * .361f, .054f, .307f, .102f, .909f, .949f, f.Plate, f.Carbon, .082f, angle);
                for (int i = 0; i < 3; i++)
                {
                    float span = .257f - i * .061f;
                    float x = .152f + span * .927f;
                    float z = .202f - span * .375f - i * .063f;
                    b.Box(s * x, z, span, .021f, .946f, .962f, i == 0 ? f.Badge : f.Stripe, angle);
                }
                b.Box(s * .586f, -.061f, .028f, .034f, .946f, .967f, Steel, angle);
                b.Box(s * .586f, -.061f, .012f, .024f, .965f, .972f, f.Core, angle);
            }
        }

        // Flight Works Annex II
        static void GeuFlightWorksAnnexIIDetails(Forge b, Finish f)
        {
            // The wing-service tanks sit in saddles on the annex's folded outriggers.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.122f;
                Vector3 Axis(float z) => V(x, .648f, z);
                b.Loft(x, f.Plate, f.Edge, 1f,
                    (-.194f, .648f, .044f, .044f), (-.166f, .648f, .078f, .078f), (-.13f, .648f, .09f, .09f),
                    (.319f, .648f, .09f, .09f), (.355f, .648f, .078f, .078f), (.383f, .648f, .044f, .044f));
                for (int i = -1; i <= 1; i += 2)
                {
                    float z = .095f + i * .157f;
                    b.Hull(Chamfer, x, z, .086f, .047f, .504f, .607f, Joint, Steel);
                    b.Tube(Axis(z - .021f), Axis(z + .021f), .097f, .097f, f.Carbon, 16);
                    b.Box(x, z, .028f, .022f, .738f, .753f, Warning);
                }
                b.Tube(Axis(.038f), Axis(.152f), .093f, .093f, f.Stripe, 16);
                b.Tube(V(x, .725f, .095f), V(x, .766f, .095f), .042f, .038f, Joint, 10, f.Badge);
                b.Tube(Axis(.372f), Axis(.402f), .049f, .037f, Steel, 10, Warning);
                b.Tube(Axis(-.18f), Axis(-.239f), .046f, .037f, Joint);
                b.Tube(Axis(-.226f), V(x, .702f, -.489f), .025f, .025f, Steel);
                b.Tube(V(x, .676f, -.473f), V(x, .79f, -.492f), .037f, .034f, Joint);
            }
        }

        // Flight Works HQ III
        static void GeuFlightWorksHQIIIDetails(Forge b, Finish f)
        {
            // The tier III flight crest spans the gantry as a glazed launch control gallery.
            b.Hull(Chamfer, 0, .14f, .196f, .086f, .943f, 1.059f, Joint, f.Plate);
            b.Hull(Chamfer, 0, .159f, .213f, .18f, 1.018f, 1.061f, f.Plate, f.Edge, .07f);
            b.Shell(0, Glass, Glass, .32f, (1.056f, .164f, .183f, .163f), (1.122f, .168f, .209f, .184f));
            b.Hull(Chamfer, 0, .162f, .231f, .204f, 1.115f, 1.164f, f.Plate, f.Edge, .075f);
            b.Hull(Chamfer, 0, .163f, .16f, .171f, 1.159f, 1.178f, Joint, f.Stripe, .08f);
            for (int i = -1; i <= 1; i++)
            {
                b.Box(i * .078f, .163f, .023f, .115f, 1.176f, 1.184f, f.Badge);
                b.Tube(V(i * .098f, 1.052f, .325f), V(i * .104f, 1.124f, .351f), .008f, .009f, f.Edge, 5);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Chamfer, s * .834f, .084f, .068f, .057f, .976f, 1.067f, Joint, Steel);
                b.Tube(V(s * .552f, .976f, -.103f), V(s * .449f, 1.089f, .083f), .034f, .025f, Steel, 6);
                Airfoil(b, V(s * .173f, 1.102f, .321f), V(s * 1.033f, 1.055f, .078f),
                    V(s * 1.011f, 1.055f, -.163f), V(s * .185f, 1.102f, .001f), .057f, .038f, f, true);
                float x = s * 1.017f;
                b.Hull(Chamfer, x, -.027f, .046f, .164f, 1.023f, 1.105f, f.Plate, f.Edge);
                b.Box(x, -.044f, .027f, .087f, 1.101f, 1.111f, f.Stripe);
                b.Box(x, .135f, .028f, .009f, 1.043f, 1.077f, Lamp);
            }
        }

        // Flight Works Annex III
        static void GeuFlightWorksAnnexIIIDetails(Forge b, Finish f)
        {
            // Twin engine test stands on the forward pylons, with counter-swept intake vanes.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .93f;
                Vector3 Hub(float z) => V(x, 1.01f, z);
                b.Hull(Chamfer, x, .562f, .09f, .145f, .844f, .925f, Joint, Steel);
                b.Tube(Hub(.337f), Hub(.452f), .076f, .119f, Joint, 16);
                b.Tube(Hub(.436f), Hub(.698f), .121f, .137f, f.Plate, 16);
                b.Tube(Hub(.468f), Hub(.494f), .127f, .129f, Steel, 16);
                b.Tube(Hub(.555f), Hub(.643f), .132f, .137f, f.Stripe, 16);
                b.Tube(Hub(.686f), Hub(.757f), .14f, .149f, f.Edge, 16, Steel);
                b.Tube(Hub(.754f), Hub(.766f), .13f, .123f, Joint, 16, Dark);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5;
                    Vector3 Blade(float r, float angle) => Hub(.769f) + V(s * Mathf.Cos(angle), Mathf.Sin(angle), 0) * r;
                    b.Quad(Blade(.025f, a), Blade(.116f, a + .21f), Blade(.116f, a + .52f),
                        Blade(.025f, a + .45f), Steel, Vector3.forward);
                }
                b.Tube(Hub(.765f), Hub(.79f), .042f, .029f, f.Edge, 12, Warning);
            }
        }

        // Overwatch
        static void GeuOverwatchDetails(Forge b, Finish f)
        {
            // A sky-facing optical tracker sits in a pinned cradle ahead of the sliding hatches.
            Vector3 eye = V(0, .602f, .675f);
            Vector3 Lens(float depth) => eye + V(0, .8f, .6f) * depth;
            b.Hull(Chamfer, 0, .702f, .349f, .163f, .367f, .431f, Joint, Steel, .09f);
            b.Tube(Lens(-.106f), Lens(-.032f), .121f, .183f, Joint, 16);
            b.Tube(Lens(-.036f), Lens(.037f), .183f, .183f, f.Plate, 16, f.Edge);
            b.Tube(Lens(.034f), Lens(.061f), .167f, .155f, f.Badge, 16, f.Carbon);
            b.Tube(Lens(.059f), Lens(.074f), .127f, .115f, Steel, 16, Glass);
            b.Tube(Lens(.073f), Lens(.083f), .054f, .043f, Glass, 12, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .265f;
                b.Shell(x, f.Plate, f.Edge, .29f, (.423f, .703f, .074f, .141f),
                    (.572f, .678f, .066f, .096f), (.678f, .675f, .057f, .064f));
                b.Box(x, .675f, .034f, .051f, .675f, .684f, f.Stripe);
                Vector3 Pin(float span) => eye + Vector3.right * (s * span);
                b.Tube(Pin(.144f), Pin(.224f), .053f, .053f, Steel, 10);
                b.Tube(Pin(.312f), Pin(.353f), .069f, .062f, Joint, 10, f.Edge);
                b.Tube(Pin(.351f), Pin(.364f), .039f, .035f, Steel, 6, Warning);
                b.Tube(V(x, .483f, .762f), V(x, .483f, .875f), .032f, .032f, Joint);
                b.Tube(V(x, .483f, .858f), V(s * .492f, .483f, .858f), .031f, .031f, Steel);
                b.Tube(V(s * .473f, .483f, .813f), V(s * .473f, .483f, .884f), .043f, .043f, Joint, 8, f.Stripe);
            }
        }

        // Power Bank
        static void GeuPowerBankDetails(Forge b, Finish f)
        {
            // Each capacitor supports one corner of the triangular bus around the cooling fan.
            for (int i = 0; i < 3; i++)
            {
                float angle = 60f + 120f * i;
                float x = .533f * Mathf.Sin(angle * Mathf.Deg2Rad), z = .533f * Mathf.Cos(angle * Mathf.Deg2Rad);
                b.Tube(V(x, .825f, z), V(x, .995f, z), .098f, .045f, f.Carbon, 10);
                for (int j = 0; j < 2; j++)
                {
                    float y = .882f + j * .046f;
                    b.Tube(V(x, y, z), V(x, y + .023f, z), .096f, .077f, f.Badge, 10);
                }
                b.Tube(V(x, .975f, z), V(x, 1.064f, z), .098f, .067f, Steel, 10, f.Conduit);
                b.Box(-x * .5f, -z * .5f, .421f, .035f, .999f, 1.044f, Warning, angle);
            }
        }

        // Sinter Press
        static void GeuSinterPressDetails(Forge b, Finish f)
        {
            // Outfeed rollers meet the die bed at .557, beyond the ram's stroke.
            b.Hull(Chamfer, 0, .668f, .318f, .216f, .11f, .462f, f.Plate, f.Carbon, .08f);
            b.Box(0, .414f, .246f, .036f, .506f, .557f, Steel);
            for (int i = 0; i < 5; i++)
            {
                float z = .492f + i * .093f;
                b.Tube(V(-.277f, .516f, z), V(.277f, .516f, z), .041f, .041f, i == 4 ? Warning : Piston, 8);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .294f;
                b.Hull(Chamfer, x, .657f, .047f, .252f, .423f, .587f, Joint, f.Stripe, .061f);
                b.Box(x, .82f, .036f, .039f, .58f, .593f, f.Badge);
            }
        }

        // Sinter Combine
        static void GeuSinterCombineDetails(Forge b, Finish f)
        {
            // Canted cooling intakes on the two press columns, with fixed radial guards.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .516f;
                Vector3 Axle(float t) => V(x, 1.018f + .6f * t, .649f + .8f * t);
                b.Hull(Chamfer, x, .609f, .132f, .108f, .505f, .826f, f.Plate, Joint);
                b.Box(x, .714f, .083f, .013f, .562f, .723f, Joint);
                b.Box(x, .727f, .046f, .007f, .587f, .636f, Warning);
                b.Tube(Axle(-.388f), Axle(-.159f), .132f, .186f, Steel, 16);
                b.Tube(Axle(-.182f), Axle(-.068f), .193f, .224f, f.Stripe, 16);
                b.Tube(Axle(-.071f), Axle(-.028f), .229f, .229f, Joint, 16);
                b.Tube(Axle(-.029f), Axle(0), .228f, .214f, f.Plate, 16, f.Edge);
                b.Tube(Axle(-.005f), Axle(.006f), .184f, .18f, Steel, 16, f.Carbon);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * .25f;
                    Vector3 ray = Vector3.right * Mathf.Cos(a) + V(0, .8f, -.6f) * Mathf.Sin(a);
                    b.Tube(Axle(.022f) + ray * .044f, Axle(.005f) + ray * .192f, .018f, .011f, Steel, 5);
                }
                b.Tube(Axle(0), Axle(.043f), .073f, .057f, Joint, 10, f.Badge);
                b.Tube(Axle(.04f), Axle(.051f), .032f, .029f, Steel, 8, f.Core);
            }
        }

        // Drum Dynamo I
        static void GeuDrumDynamoIDetails(Forge b, Finish f)
        {
            // Twin insulated feeders descend from the drum to the apron junction box.
            b.Hull(Chamfer, 0, .782f, .19f, .115f, .098f, .298f, f.Plate, f.Edge, .16f);
            b.Box(0, .895f, .129f, .012f, .156f, .237f, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .091f;
                Vector3 bend = V(x, .506f, .49f);
                b.Tube(V(x, .534f, .169f), bend, .043f, .043f, Warning);
                b.Tube(bend, V(x, .265f, .767f), .043f, .043f, Warning);
                b.Box(x, .49f, .056f, .054f, .444f, .561f, Steel);
                b.Tube(V(x, .363f, .654f), V(x, .296f, .731f), .055f, .061f, Joint);
                b.Box(x, .909f, .022f, .005f, .183f, .207f, f.Core);
            }
        }

        // Drum Dynamo II
        static void GeuDrumDynamoIIDetails(Forge b, Finish f)
        {
            // A flanged coolant crossover links the stack necks behind the spinning drum.
            Vector3 Pipe(float x) => V(x, 1.118f, -.529f);
            b.Tube(Pipe(-.456f), Pipe(.456f), .057f, .057f, f.Edge, 12);
            b.Hull(Chamfer, 0, -.529f, .115f, .092f, 1.031f, 1.206f, Joint, f.Stripe);
            b.Tube(V(0, 1.198f, -.529f), V(0, 1.234f, -.529f), .078f, .072f, Steel, 8, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(Pipe(s * .314f), Pipe(s * .428f), .068f, .074f, f.Stripe, 12);
                b.Tube(Pipe(s * .288f), Pipe(s * .323f), .082f, .082f, Joint, 12, Steel);
                b.Tube(Pipe(s * .143f), Pipe(s * .181f), .063f, .063f, Steel, 12);
                b.Box(s * .021f, -.529f, .01f, .041f, 1.232f, 1.239f, f.Badge);
            }
        }

        // Drum Dynamo III
        static void GeuDrumDynamoIIIDetails(Forge b, Finish f)
        {
            // Mirrored exhaust fans sit in reinforced collars on the two waisted cooling towers.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .744f;
                Vector3 Axis(float y) => V(x, y, -.263f);
                Vector3 Radial(float a, float r, float y) => Axis(y) + V(side * Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                b.Tube(Axis(.908f), Axis(.978f), .179f, .186f, Joint, 16, Steel);
                b.Tube(Axis(1.451f), Axis(1.493f), .224f, .232f, f.Edge, 16, f.Carbon);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    b.Quad(Radial(a, .028f, 1.496f), Radial(a + .21f, .183f, 1.496f),
                        Radial(a + .69f, .183f, 1.516f), Radial(a + .55f, .028f, 1.503f), f.Edge, Vector3.up);
                    Vector3 rim = Radial(a, .208f, 0);
                    b.Box(rim.x, rim.z, .072f, .021f, 1.479f, 1.533f, (i & 1) == 0 ? f.Stripe : Steel, side * i * 45);
                    if ((i & 1) == 0)
                        b.Tube(Radial(a, .17f, .959f), Radial(a, .224f, 1.412f), .018f, .023f, Steel, 6);
                }
                b.Tube(Axis(1.487f), Axis(1.548f), .061f, .036f, Steel, 10, Warning);
            }
        }

        // High Battery
        static void GeuHighBatteryDetails(Forge b, Finish f)
        {
            // Paired hydraulic braces tie the battery's side saddles to the transverse footing cleats.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Saddle(float z) => V(s * .874f, .485f, z);
                Vector3 Shoe(float z) => V(s * 1.079f, .198f, z);
                b.Hull(Chamfer, s * .783f, .018f, .104f, .214f, .353f, .575f, f.Plate, f.Stripe, .09f);
                for (int i = -1; i <= 1; ++i)
                    b.Box(s * .783f, .018f + i * .086f, .063f, .021f, .573f, .584f, f.Badge);
                b.Hull(Chamfer, s * 1.067f, 0, .096f, .185f, .091f, .193f, Joint, f.Edge, .08f);
                b.Tube(Saddle(-.226f), Saddle(.226f), .086f, .086f, Joint, 12);
                b.Tube(Shoe(-.195f), Shoe(.195f), .063f, .063f, Steel, 12);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 Ram(float t) => Vector3.Lerp(Saddle(j * .111f), Shoe(j * .111f), t);
                    b.Tube(Ram(.48f), Ram(1), .038f, .038f, Piston, 10);
                    b.Tube(Ram(0), Ram(.617f), .077f, .067f, f.Stripe, 10);
                    b.Tube(Ram(.262f), Ram(.332f), .079f, .078f, f.Edge, 10);
                    b.Tube(Ram(.538f), Ram(.649f), .075f, .074f, Joint, 10, Steel);
                    b.Tube(Saddle(j * .207f), Saddle(j * .244f), .091f, .078f, Steel, 12, Warning);
                    b.Tube(Saddle(j * .242f), Saddle(j * .253f), .045f, .04f, Joint, 6, f.Edge);
                    b.Tube(Shoe(j * .181f), Shoe(j * .211f), .072f, .056f, Joint, 10, Warning);
                }
            }
        }

        // Floodwheel
        static void GeuFloodwheelDetails(Forge b, Finish f)
        {
            // A handwheel throttles the equalizer between the two intake grilles.
            b.Tube(V(-.46f, .347f, .785f), V(.46f, .347f, .785f), .068f, .068f, Steel, 10);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .322f, .347f, .785f), V(s * .278f, .347f, .785f), .089f, .089f, Joint, 10, f.Edge);
            b.Tube(V(0, .265f, .785f), V(0, .446f, .785f), .12f, .083f, f.Plate, 12, Joint);
            b.Tube(V(0, .438f, .785f), V(0, .522f, .785f), .035f, .028f, Steel, 8, f.Badge);
            for (int i = 0; i < 2; i++)
                b.Box(0, .785f, .011f, .126f, .485f, .505f, Warning, 45 + i * 90);
            Vector3 Rim(float a) => V(.129f * Mathf.Sin(a), .495f, .785f + .129f * Mathf.Cos(a));
            for (int i = 0; i < 8; i++)
                b.Tube(Rim(i * Mathf.PI / 4 - .045f), Rim((i + 1) * Mathf.PI / 4 + .045f), .015f, .015f, Warning, 6);
        }

        // Screen Coil
        static void GeuScreenCoilDetails(Forge b, Finish f)
        {
            // Twin skyward tracking optics set into the sloping front glacis.
            b.Shell(0, Joint, f.Plate, .27f, (.243f, .692f, .282f, .133f),
                (.295f, .703f, .31f, .157f), (.475f, .57f, .267f, .11f));
            b.Box(0, .612f, .215f, .043f, .471f, .486f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Lens(float depth) => V(s * .126f, .385f + depth, .77f + depth);
                b.Tube(Lens(-.025f), Lens(.014f), .114f, .106f, Steel, 16, f.Badge);
                b.Tube(Lens(.012f), Lens(.022f), .097f, .084f, f.Carbon, 16, Glass);
                b.Tube(Lens(.021f), Lens(.026f), .028f, .021f, Glass, 12, f.Core);
                b.Box(s * .036f, .612f, .016f, .043f, .484f, .491f, f.Badge);
            }
        }

        // Ghost Mast
        static void GeuGhostMastDetails(Forge b, Finish f)
        {
            // Graduated dipoles on the two fixed booms flank the spinning decoy array.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 heel = V(s * .696f, 1.186f, -.244f), boom = V(s * .169f, .77f, -.204f);
                b.Hull(Chamfer, heel.x, heel.z, .112f, .126f, .815f, .941f, f.Plate, f.Stripe);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 center = heel + boom * (.175f + .37f * i);
                    Vector3 arm = V(s, -.153f, .25f) * (.203f - .046f * i);
                    b.Tube(center - arm, center + arm, .018f, .018f, f.Edge, 6, f.Badge);
                    b.Tube(center - boom * .043f, center + boom * .043f, .046f, .04f, i == 0 ? Warning : f.Stripe, 6);
                }
            }
        }

        // Foundry I
        static void GeuFoundryIDetails(Forge b, Finish f)
        {
            // The two rising conduits feed a bank of smoke extractors above the foundry doors.
            b.Loft(0, Joint, f.Carbon, .26f, (-.324f, .753f, .445f, .139f),
                (-.233f, .769f, .457f, .156f), (.077f, .643f, .457f, .082f), (.114f, .634f, .443f, .047f));
            b.Hull(Chamfer, 0, -.271f, .522f, .064f, .864f, .972f, Joint, f.Stripe, .075f);
            b.Hull(Chamfer, 0, .091f, .509f, .043f, .578f, .719f, f.Plate, f.Edge, .069f);
            for (int i = -1; i <= 1; i++)
            {
                b.Loft(i * .444f, Joint, i == 0 ? f.Stripe : f.Plate, .29f,
                    (-.25f, .784f, .073f, .178f), (.104f, .661f, .074f, .081f), (.141f, .646f, .062f, .048f));
            }
            b.Quad(V(-.024f, .94f, -.209f), V(.024f, .94f, -.209f),
                V(.024f, .766f, .071f), V(-.024f, .766f, .071f), f.Badge, Vector3.up);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -.174f + .053f * i;
                    float y = .925f - (z + .233f) * .2f / .31f;
                    b.Box(s * .222f, z, .166f, .014f, y - .021f, y + .024f, f.Edge);
                }
                b.Box(s * .222f, .134f, .132f, .008f, .619f, .682f, Joint);
                b.Box(s * .222f, .143f, .104f, .004f, .639f, .661f, Lamp);
            }
        }

        // Foundry HQ II
        static void GeuFoundryHQIIDetails(Forge b, Finish f)
        {
            // Twin cable drums on the lintel, with the lifting beam stowed against the frame.
            Vector3 Shaft(float x) => V(x, .982f, .312f);
            b.Hull(Chamfer, 0, .147f, .394f, .084f, .835f, .947f, Joint, f.Plate);
            b.Hull(Chamfer, 0, .231f, .124f, .184f, .878f, 1.081f, f.Plate, f.Edge);
            b.Hull(Chamfer, 0, .231f, .104f, .158f, 1.077f, 1.094f, Joint, f.Stripe);
            b.Tube(Shaft(-.419f), Shaft(.419f), .047f, .047f, Steel, 10);
            b.Hull(Chamfer, 0, .388f, .378f, .044f, .786f, .849f, Joint, Steel, .08f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .369f;
                b.Box(s * .037f, .231f, .021f, .112f, 1.092f, 1.101f, f.Badge);
                b.Hull(Chamfer, x, .249f, .049f, .183f, .831f, 1.036f, f.Plate, f.Edge, .092f);
                b.Tube(Shaft(s * .403f), Shaft(s * .438f), .071f, .054f, Joint, 10, f.Stripe);
                b.Tube(Shaft(s * .137f), Shaft(s * .308f), .076f, .076f, f.Carbon, 12);
                for (int i = 0; i < 6; i++)
                {
                    float rib = .154f + i * .026f;
                    b.Tube(Shaft(s * rib), Shaft(s * (rib + .016f)), .08f, .08f, Steel, 12);
                }
                for (int j = 0; j < 2; j++)
                    b.Tube(Shaft(s * (.124f + .169f * j)), Shaft(s * (.149f + .169f * j)), .103f, .103f, Warning, 14);
                b.Post(s * .214f, .389f, .837f, .984f, .012f, Steel);
                b.Box(s * .213f, .428f, .081f, .009f, .799f, .833f, Warning);
            }
        }

        // Foundry Annex II
        static void GeuFoundryAnnexIIDetails(Forge b, Finish f)
        {
            // A flared extraction hood feeds both stacks above the spinning roof fans.
            const float ductZ = -.273f, ductY = 1.049f;
            b.Shell(0, f.Plate, Joint, .34f, (.681f, -.233f, .311f, .122f),
                (.774f, -.233f, .303f, .121f), (.938f, ductZ, .167f, .083f));
            b.Hull(Chamfer, 0, ductZ, .188f, .096f, .915f, 1.132f, Joint, Steel, .072f);
            b.Hull(Chamfer, 0, ductZ, .211f, .117f, 1.114f, 1.154f, f.Plate, f.Stripe, .075f);
            b.Box(0, -.174f, .146f, .012f, .941f, 1.096f, f.Carbon);
            for (int i = 0; i < 4; i++)
                b.Box(0, -.161f, .131f, .012f, .958f + i * .033f, .971f + i * .033f, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = V(s * .43f, ductY, ductZ);
                Vector3 StackRun(float t) => Vector3.Lerp(elbow, V(s * .858f, 1.026f, -.698f), t);
                b.Box(s * .052f, ductZ, .024f, .077f, 1.151f, 1.16f, f.Badge);
                b.Tube(V(s * .161f, ductY, ductZ), elbow, .062f, .057f, f.Edge, 10);
                b.Tube(V(s * .194f, ductY, ductZ), V(s * .231f, ductY, ductZ), .072f, .072f, Warning, 10);
                b.Hull(Chamfer, elbow.x, ductZ, .076f, .077f, .977f, 1.121f, Joint, f.Plate);
                b.Tube(elbow, StackRun(1), .057f, .052f, f.Edge, 10);
                for (int i = 0; i < 3; i++)
                {
                    float t = .181f + i * .299f;
                    b.Tube(StackRun(t), StackRun(t + .059f), .066f, .066f, i == 2 ? Warning : Joint, 10);
                }
            }
        }

        // Foundry HQ III
        static void GeuFoundryHQIIIDetails(Forge b, Finish f)
        {
            // The lookout towers carry a hydraulic inspection canopy over the rollout lane.
            b.Hull(Chamfer, 0, .514f, .748f, .169f, 1.076f, 1.132f, Joint, f.Plate, .072f);
            b.Hull(Chamfer, 0, .562f, .234f, .192f, 1.098f, 1.194f, f.Plate, f.Edge, .093f);
            b.Hull(Chamfer, 0, .562f, .188f, .158f, 1.189f, 1.205f, Joint, f.Stripe, .079f);
            for (int i = -1; i <= 1; ++i)
                b.Box(i * .097f, .562f, .029f, .107f, 1.203f, 1.212f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hinge = V(s * .537f, 1.205f, .536f);
                Vector3 anchor = V(s * .764f, 1.417f, .132f);
                Vector3 Ram(float t) => Vector3.Lerp(hinge, anchor, t);
                b.Hull(Chamfer, anchor.x, .072f, .114f, .11f, 1.352f, 1.471f, f.Plate, Steel);
                b.Hull(Chamfer, hinge.x, .518f, .113f, .138f, 1.121f, 1.216f, f.Plate, f.Edge);
                b.Tube(hinge - Vector3.right * (.091f * s), hinge + Vector3.right * (.091f * s), .059f, .059f, Joint, 10, Warning);
                b.Tube(hinge, anchor, .027f, .027f, Piston);
                b.Tube(Ram(.415f), anchor, .049f, .053f, f.Stripe, 10);
                b.Tube(Ram(.398f), Ram(.482f), .056f, .056f, Steel, 10);
                b.Tube(Ram(.812f), Ram(.889f), .058f, .058f, Joint, 10);
                b.Panel(s * .332f, .505f, .073f, .109f, 1.137f, f);
                b.Box(s * .458f, .646f, .186f, .045f, 1.081f, 1.135f, f.Carbon);
                b.Box(s * .458f, .691f, .137f, .005f, 1.095f, 1.117f, Lamp);
            }
        }

        // Foundry Annex III
        static void GeuFoundryAnnexIIIDetails(Forge b, Finish f)
        {
            // A twin-girder crane rides the annex rails with its lifting beam parked above the rear workbench.
            const float bridge = -.08f, trolley = -.265f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .958f, z = bridge + s * .108f;
                b.Hull(Chamfer, x, bridge, .096f, .245f, 1.092f, 1.157f, Joint, Steel);
                b.Shell(x, f.Plate, f.Stripe, .28f, (1.145f, bridge, .087f, .214f),
                    (1.277f, bridge, .069f, .147f), (1.382f, bridge, .077f, .172f));
                b.Box(x, bridge, .043f, .126f, 1.378f, 1.391f, Warning);
                b.Box(0, z, .943f, .048f, 1.254f, 1.358f, f.Plate);
                b.Box(0, z, .894f, .028f, 1.353f, 1.376f, Steel);
                b.Box(0, z + s * .048f, .861f, .006f, 1.289f, 1.324f, f.Stripe);
                for (int j = -1; j <= 1; j += 2)
                    b.Tube(V(x, 1.121f, bridge + j * .173f), V(s * .684f, 1.279f, bridge + j * .108f), .035f, .024f, Steel, 6);
                b.Tube(V(trolley + s * .119f, 1.371f, bridge), V(trolley + s * .096f, 1.098f, bridge), .013f, .013f, Steel);
            }
            b.Hull(Chamfer, trolley, bridge, .203f, .189f, 1.362f, 1.421f, Joint, Steel);
            b.Hull(Chamfer, trolley, bridge, .167f, .166f, 1.407f, 1.493f, Warning, f.Stripe);
            for (int i = -1; i <= 1; i++)
                b.Box(trolley + i * .067f, bridge, .018f, .094f, 1.491f, 1.5f, f.Badge);
            b.Box(trolley, bridge, .157f, .055f, 1.067f, 1.115f, Warning);
            b.Box(trolley, bridge, .122f, .048f, 1.043f, 1.071f, f.Carbon);
        }

        // Stockpile
        static void GeuStockpileDetails(Forge b, Finish f)
        {
            // A rail trolley on the loading beam grips the lid of the forward stock bin.
            const float x = .377f;
            b.Box(x, .564f, .144f, .087f, .781f, .923f, Joint);
            b.Hull(Chamfer, x, .542f, .133f, .12f, .902f, 1.008f, f.Plate, f.Edge, .21f);
            b.Box(x, .542f, .051f, .098f, 1.004f, 1.015f, f.Stripe);
            b.Tube(V(x - .134f, .851f, .451f), V(x + .134f, .851f, .451f), .061f, .061f, Steel, 10);
            b.Box(x, .451f, .208f, .033f, .654f, .694f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(x + s * .128f, .851f, .451f), V(x + s * .158f, .851f, .451f), .074f, .074f, Warning, 10, Joint);
                b.Tube(V(x + s * .094f, .812f, .451f), V(x + s * .094f, .68f, .451f), .013f, .013f, Steel, 6);
                b.Box(x + s * .201f, .451f, .022f, .043f, .604f, .704f, Warning);
                b.Box(x + s * .104f, .652f, .016f, .006f, .798f, .901f, Warning);
            }
        }

        // Derrick I
        static void GeuDerrickIDetails(Forge b, Finish f)
        {
            // Bolt the drill guard to the four offset brace tips, clear of the spinning teeth.
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 4.086f;
                float x = .449f * Mathf.Sin(a * Mathf.Deg2Rad), z = .449f * Mathf.Cos(a * Mathf.Deg2Rad);
                b.Box(x, z, .092f, .088f, .873f, .973f, f.Edge, a);
                b.Tube(V(x, .969f, z), V(x, .991f, z), .041f, .035f, Joint, 6, Steel);
                float mx = (x + z) * .5f, mz = (z - x) * .5f;
                b.Box(mx, mz, .26f, .034f, .895f, .95f, Steel, a + 45f);
                b.Box(mx, mz, .148f, .036f, .92f, .961f, Warning, a + 45f);
            }
        }

        // Derrick II
        static void GeuDerrickIIDetails(Forge b, Finish f)
        {
            // Independent tower winches pull on the stationary collar below the drill teeth.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hub = V(s * .516f, 1.213f, -.492f), axle = V(.69f, 0, s * .724f);
                b.Tube(hub - axle * .046f, hub + axle * .046f, .098f, .098f, f.Carbon, 14);
                b.Tube(hub - axle * .121f, hub + axle * .121f, .037f, .037f, Joint, 8, f.Badge);
                b.Tube(hub + V(-s * .054f, .074f, .051f), V(s * .24f, .975f, -.229f), .016f, .016f, Steel, 6);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 post = hub + axle * (j * .081f);
                    b.Box(post.x, post.z, .022f, .052f, 1.046f, 1.25f, f.Plate, -s * 46.4f);
                    b.Tube(hub + axle * (j * .04f), hub + axle * (j * .058f), .131f, .127f, Warning, 14, f.Edge);
                }
            }
        }

        // Derrick III
        static void GeuDerrickIIIDetails(Forge b, Finish f)
        {
            // A twin-line winch takes the load of the rear drill brace through both tower heads.
            Vector3 Drum(float x) => V(x, 1.762f, -.322f);
            b.Box(0, -.493f, .527f, .046f, 1.598f, 1.649f, Joint);
            b.Tube(Drum(-.264f), Drum(.264f), .04f, .04f, Joint, 10);
            b.Tube(Drum(-.157f), Drum(.157f), .098f, .098f, f.Carbon, 16);
            b.Tube(Drum(-.018f), Drum(.018f), .118f, .118f, f.Edge, 16);
            b.Hull(Chamfer, 0, -.444f, .117f, .059f, 1.332f, 1.41f, Steel, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .221f;
                b.Hull(Chamfer, x, -.407f, .046f, .145f, 1.637f, 1.804f, f.Plate, f.Edge, .08f);
                b.Tube(Drum(s * .148f), Drum(s * .17f), .132f, .132f, Warning, 16, Steel);
                b.Tube(Drum(s * .26f), Drum(s * .286f), .061f, .052f, Joint, 10, f.Badge);
                b.Tube(Drum(s * .284f), Drum(s * .299f), .027f, .026f, Steel, 6);
                for (int i = 0; i < 4; i++)
                {
                    float coil = s * (.029f + i * .031f);
                    b.Tube(Drum(coil), Drum(coil + s * .021f), .102f, .102f, Steel, 16);
                }
                b.Tube(V(s * .071f, 1.403f, -.42f), V(s * .071f, 1.762f, -.42f), .009f, .009f, Steel, 6);
            }
        }

        // Signal Pike
        static void GeuSignalPikeDetails(Forge b, Finish f)
        {
            // Stepped exhaust louvres follow the 13-degree sweep of the outboard skids.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.036f, angle = s * 13f;
                b.Hull(Chamfer, x, .473f, .128f, .242f, .328f, .461f, f.Plate, f.Edge, .12f, angle);
                b.Box(x, .473f, .092f, .169f, .456f, .469f, f.Carbon, angle);
                for (int i = 0; i < 4; i++)
                {
                    float offset = (i - 1.5f) * .084f;
                    b.Box(x + s * .225f * offset, .473f + .974f * offset, .083f, .022f, .464f, .522f - i * .01f, Steel, angle);
                }
                b.Box(s * 1.08f, .664f, .086f, .017f, .458f, .475f, Warning, angle);
            }
        }

        // Tidal Wharf I
        static void GeuTidalWharfIDetails(Spec d, Forge b, Finish f)
        {
            // A twin-drum slipway winch between the two raised cable trays.
            float hub = d.FactoryRoof + .333f;
            Vector3 Axle(float x) => V(x, hub, -.354f);
            b.Tube(Axle(-.225f), Axle(.225f), .105f, .105f, f.Carbon, 16);
            b.Tube(Axle(-.014f), Axle(.014f), .139f, .139f, f.Edge, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .332f;
                b.Shell(x, f.Plate, f.Edge, .38f,
                    (hub - .344f, -.395f, .093f, .158f), (hub - .202f, -.39f, .086f, .139f),
                    (hub, -.354f, .065f, .097f));
                b.Tube(Axle(s * .201f), Axle(s * .45f), .069f, .069f, Joint, 12);
                b.Tube(Axle(s * .206f), Axle(s * .239f), .15f, .15f, Warning, 16, Steel);
                b.Tube(Axle(s * .265f), Axle(s * .401f), .113f, .113f, f.Stripe, 12, f.Edge);
                b.Tube(Axle(s * .437f), Axle(s * .472f), .071f, .058f, Steel, 8, f.Badge);
                for (int i = 0; i < 5; ++i)
                {
                    float turn = .035f + .037f * i;
                    b.Tube(Axle(s * (turn - .014f)), Axle(s * (turn + .014f)), .114f, .114f, Steel, 16);
                }
                float lead = s * .146f;
                b.Tube(V(lead, hub, -.247f), V(lead, hub - .306f, -.247f), .014f, .014f, Steel);
                b.Hull(Chamfer, lead, -.271f, .055f, .069f, hub - .38f, hub - .283f, Joint, f.Stripe);
                b.Box(lead, -.247f, .032f, .024f, hub - .288f, hub - .279f, f.Carbon);
            }
        }

        // Tidal Wharf HQ II
        static void GeuTidalWharfHQIIDetails(Spec d, Forge b, Finish f)
        {
            // Raked kingposts carry the dock cranes' stays above the moving welders.
            float boom = d.FactoryRoof + .592f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .97f * s;
                Vector3 Crown(float dx) => V(x + dx, boom + .406f, -.37f);
                Vector3 Pulley(float dx) => V(x + dx, boom + .055f, .236f);
                b.Shell(x, f.Plate, f.Edge, .32f, (boom - .013f, -.448f, .086f, .092f),
                    (boom + .118f, -.448f, .078f, .078f), (boom + .406f, -.37f, .049f, .041f));
                b.Hull(Chamfer, x, -.433f, .081f, .083f, boom + .135f, boom + .182f, f.Stripe, f.Edge);
                b.Tube(Crown(-.086f), Crown(.086f), .046f, .046f, Joint, 12);
                b.Shell(x, f.Plate, Warning, .32f, (boom - .016f, .236f, .052f, .04f),
                    (boom + .091f, .231f, .063f, .049f), (boom + .124f, .227f, .052f, .04f));
                b.Tube(Pulley(-.071f), Pulley(.071f), .046f, .046f, Steel, 12);
                b.Tube(Crown(0), V(x, boom + .106f, -.023f), .015f, .018f, f.Edge, 6);
                for (int j = -1; j <= 1; j += 2)
                {
                    b.Tube(Crown(j * .079f), Crown(j * .097f), .056f, .052f, Warning, 12, f.Stripe);
                    b.Tube(Pulley(j * .069f), Pulley(j * .085f), .038f, .029f, Joint, 10, Warning);
                    b.Tube(Crown(j * .045f), V(x + j * .049f, boom + .036f, -.68f), .009f, .009f, Steel, 6);
                    b.Tube(Crown(j * .045f), V(x + j * .042f, boom + .112f, .225f), .008f, .008f, Steel, 6);
                }
            }
        }

        // Tidal Wharf Annex II
        static void GeuTidalWharfAnnexIIDetails(Forge b, Finish f)
        {
            // A hauling winch occupies the unused crane shoe opposite the jib.
            const float x = -.97f, z = -.434f, axle = .686f;
            b.Hull(Chamfer, x, -.405f, .157f, .188f, .482f, .526f, Joint, f.Plate, .06f);
            b.Tube(V(x - .09f, axle, z), V(x + .09f, axle, z), .104f, .104f, Dark, 16);
            for (int i = -4; i <= 4; ++i)
            {
                float turn = x + .019f * i;
                b.Tube(V(turn - .007f, axle, z), V(turn + .007f, axle, z), .11f, .11f, Steel, 16);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float cheek = x + s * .125f;
                b.Tube(V(x + s * .085f, axle, z), V(x + s * .104f, axle, z), .14f, .14f, Warning, 16, f.Edge);
                b.Shell(cheek, f.Plate, f.Stripe, .38f, (.514f, z, .024f, .127f),
                    (.691f, z, .021f, .064f), (.737f, z, .018f, .042f));
                b.Tube(V(cheek, axle, z), V(cheek + s * .036f, axle, z), .069f, .062f, Joint, 12, f.Edge);
                b.Tube(V(cheek + s * .034f, axle, z), V(cheek + s * .048f, axle, z), .033f, .028f, Steel, 6, Warning);
                b.Box(x + s * .076f, -.271f, .016f, .033f, .519f, .587f, f.Stripe);
            }
            b.Tube(V(x - .081f, .549f, -.271f), V(x + .081f, .549f, -.271f), .021f, .021f, Joint);
            b.Tube(V(x, .579f, z), V(x, .579f, -.261f), .009f, .009f, Steel);
            b.Tube(V(x, .579f, -.264f), V(x, .551f, -.241f), .009f, .009f, Steel);
            b.Tube(V(x, .553f, -.241f), V(x, .519f, -.241f), .009f, .009f, Steel);
        }

        // Tidal Wharf HQ III
        static void GeuTidalWharfHQIIIDetails(Spec d, Forge b, Finish f)
        {
            // A-frame derricks carry the long wharf jibs on paired stays over the slipway walls.
            float boom = d.FactoryRoof + .85f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .97f;
                Vector3 crown = V(x, boom + .412f, -.334f);
                b.Tube(V(x, boom - .091f, -.463f), V(x, boom - .028f, -.463f), .089f, .111f, Joint, 12);
                b.Hull(Chamfer, x, -.449f, .119f, .129f, boom - .038f, boom + .121f, f.Plate, f.Stripe);
                b.Hull(Chamfer, x, -.653f, .069f, .059f, boom + .032f, boom + .132f, Steel, f.Edge);
                b.Tube(V(x, boom + .126f, -.653f), crown, .019f, .015f, Steel);
                b.Tube(crown - Vector3.right * .056f, crown + Vector3.right * .056f, .057f, .057f, f.Carbon, 12);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 lateral = Vector3.right * j;
                    b.Tube(V(x + j * .079f, boom + .098f, -.41f), crown + lateral * .041f, .036f, .026f, f.Edge, 6);
                    b.Tube(crown + lateral * .048f, crown + lateral * .069f, .069f, .065f, Warning, 12);
                    b.Tube(crown + lateral * .067f, crown + lateral * .084f, .036f, .031f, Joint, 8, f.Badge);
                    b.Tube(crown + lateral * .024f, V(x + j * .031f, boom + .122f, .559f), .01f, .01f, Steel, 6);
                }
                b.Hull(Chamfer, x, .557f, .056f, .066f, boom - .012f, boom + .132f, f.Plate, Warning);
                b.Box(x, .557f, .037f, .042f, boom + .131f, boom + .143f, f.Stripe);
                b.Tube(V(x - .061f, boom + .044f, .576f), V(x + .061f, boom + .044f, .576f), .046f, .046f, Joint, 10, Warning);
            }
        }

        // Tidal Wharf Annex III
        static void GeuTidalWharfAnnexIIIDetails(Forge b, Finish f)
        {
            // A hawser winch rides the short pedestal opposite the annex crane.
            const float x = -1.067f, z = -.463f;
            Vector3 Axle(float offset) => V(x, .782f, z + offset);
            b.Hull(Chamfer, -1.044f, z, .157f, .253f, .493f, .563f, Joint, f.Plate);
            b.Tube(Axle(-.149f), Axle(.149f), .114f, .114f, f.Carbon, 16);
            for (int i = -4; i <= 4; i++)
                b.Tube(Axle(.031f * i - .013f), Axle(.031f * i + .013f), .128f, .128f, Steel, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                float foot = z + s * .208f;
                b.Tube(Axle(s * .136f), Axle(s * .161f), .167f, .164f, Warning, 16);
                b.Tube(Axle(s * .158f), Axle(s * .17f), .143f, .136f, f.Stripe, 16);
                b.Shell(x, f.Plate, f.Edge, .43f, (.551f, foot, .127f, .035f),
                    (.597f, foot, .12f, .032f), (.786f, foot, .066f, .023f));
                b.Tube(Axle(s * .166f), Axle(s * .235f), .077f, .074f, Joint, 12, f.Edge);
                b.Tube(Axle(s * .23f), Axle(s * .25f), .049f, .044f, Steel, 8, f.Stripe);
                b.Tube(Axle(s * .246f), Axle(s * .256f), .021f, .021f, Joint, 6, f.Badge);
            }

            // The cable travels over a high fairlead and returns down the outside of the drum.
            Vector3 sheave = V(x, 1.327f, z);
            b.Tube(sheave - Vector3.forward * .068f, sheave + Vector3.forward * .068f,
                .117f, .117f, Joint, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 end = sheave + Vector3.forward * (s * .123f);
                Vector3 knuckle = V(x, .926f, z + s * .211f);
                b.Tube(Axle(s * .199f), knuckle, .052f, .046f, f.Plate, 8);
                b.Tube(knuckle, end, .046f, .042f, f.Plate, 8);
                b.Tube(V(x + .142f, .54f, z + s * .214f), end, .026f, .024f, f.Edge, 6);
                b.Tube(sheave + Vector3.forward * (s * .049f), sheave + Vector3.forward * (s * .079f),
                    .135f, .131f, Warning, 16);
                b.Tube(sheave + Vector3.forward * (s * .074f), end + Vector3.forward * (s * .043f),
                    .071f, .059f, Joint, 10, f.Stripe);
                b.Tube(Axle(0) + Vector3.right * (.127f * s), sheave + Vector3.right * (.116f * s),
                    .012f, .012f, Steel, 6);
            }
            b.Hull(Chamfer, x, z, .172f, .163f, 1.447f, 1.49f, f.Edge, f.Plate);
            b.Box(x, z, .114f, .099f, 1.489f, 1.496f, f.Stripe);
            b.Box(x, z + .164f, .071f, .008f, 1.456f, 1.479f, Lamp);
        }

        // Far Survey
        static void GeuFarSurveyDetails(Forge b, Finish f)
        {
            // Four fixed horizon receivers sit below the rotating survey array.
            for (int i = 0; i < 4; i++)
            {
                float a = 90f * i;
                Vector3 outward = V(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad));
                Vector3 across = V(outward.z, 0, -outward.x);
                Vector3 pivot = outward * .716f + Vector3.up * .735f;
                Vector3 Lens(float depth) => pivot + (outward + Vector3.up * .52f) * depth;
                b.Hull(Chamfer, outward.x * .658f, outward.z * .658f, .139f, .098f, .516f, .604f, Joint, f.Stripe, .11f, a);
                b.Tube(Lens(-.066f), Lens(.022f), .09f, .126f, f.Plate, 12);
                b.Tube(Lens(.019f), Lens(.049f), .128f, .118f, f.Edge, 12, Joint);
                b.Tube(Lens(.047f), Lens(.065f), .103f, .092f, f.Carbon, 12, f.Conduit);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 side = across * s;
                    Vector3 foot = outward * .658f + side * .106f + Vector3.up * .587f;
                    b.Tube(foot, pivot + side * .133f, .034f, .023f, Steel, 6);
                    b.Tube(pivot + side * .091f, pivot + side * .153f, .049f, .042f, f.Stripe, 8, f.Badge);
                }
            }
        }

        // Contact Mast
        static void GeuContactMastDetails(Forge b, Finish f)
        {
            // A fixed microwave link clamps to the forward leg below the sweep head.
            Vector3 hub = V(0, .988f, .557f), axis = V(0, .31f, .95f);
            b.Hull(Chamfer, 0, .436f, .068f, .07f, .878f, 1.029f, Joint, f.Edge);
            b.Tube(hub - axis * .12f, hub, .048f, .071f, Steel);
            b.Tube(hub, hub + axis * .072f, .069f, .174f, f.Plate, 16);
            b.Tube(hub + axis * .072f, hub + axis * .105f, .174f, .174f, f.Stripe, 16, f.Carbon);
            b.Tube(hub + axis * .103f, hub + axis * .112f, .156f, .154f, Steel, 16, f.Badge);
            Vector3 feed = hub + axis * .237f;
            for (int s = -1; s <= 1; s += 2)
                b.Tube(hub + axis * .103f + Vector3.right * (.142f * s), feed, .011f, .009f, Joint, 5);
            b.Tube(feed - axis * .037f, feed + axis * .016f, .043f, .028f, Joint, 8, f.Core);
        }

        // Range Mast
        static void GeuRangeMastDetails(Forge b, Finish f)
        {
            // Fixed relay dishes clamp to the two diagonal cab braces below the sweep.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 mount = V(s * .389f, 1.24f, .282f);
                Vector3 axis = V(s * .72f, .24f, .65f).normalized;
                Vector3 face = mount + axis * .238f, feed = face + axis * .114f;
                b.Tube(mount, mount + axis * .136f, .044f, .101f, Joint);
                b.Tube(mount + axis * .128f, face, .099f, .177f, f.Plate, 16, f.Badge);
                b.Tube(face - axis * .031f, face - axis * .006f, .166f, .184f, f.Stripe, 16, f.Edge);
                Vector3 offset = (Vector3.up - axis * axis.y) * .151f;
                b.Tube(face + offset - axis * .005f, feed, .012f, .009f, Joint, 5);
                b.Tube(face - offset - axis * .005f, feed, .012f, .009f, Joint, 5);
                b.Tube(feed - axis * .037f, feed + axis * .019f, .042f, .024f, f.Carbon, 8, f.Core);
            }
        }

        // Fort Dome
        static void GeuFortDomeDetails(Forge b, Finish f)
        {
            // Two open induction yokes rise from the battery shoulders beside the rotating crown.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .823f;
                for (int end = -1; end <= 1; end += 2)
                    b.Shell(x, f.Plate, f.Edge, .31f, (.668f, end * .198f, .066f, .063f),
                        (.766f, end * .195f, .069f, .055f), (.948f, end * .145f, .063f, .042f));
                b.Tube(V(x, .903f, -.159f), V(x, .903f, .159f), .051f, .051f, Joint, 10);
                b.Tube(V(x, .903f, -.099f), V(x, .903f, .099f), .059f, .059f, f.Conduit, 10);
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(x, .903f, i * .068f - .017f), V(x, .903f, i * .068f + .017f),
                        .073f, .073f, i == 0 ? f.Stripe : Steel, 10);
            }
        }

        // Holdfast
        static void GeuHoldfastDetails(Forge b, Finish f)
        {
            // The four pylon tips support a segmented induction loop outside the scanner's sweep.
            Vector3 Ring(float degrees) => V(Mathf.Sin(degrees * Mathf.Deg2Rad), 0, Mathf.Cos(degrees * Mathf.Deg2Rad));
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                Vector3 axis = Ring(angle), tangent = V(axis.z, 0, -axis.x);
                Vector3 joint = axis * .802f + Vector3.up * 1.343f;
                Vector3 next = Ring(angle + 30f) * .802f + Vector3.up * 1.343f;
                Vector3 lip = Ring(angle + 15f) * .022f + Vector3.up * .047f;
                b.Tube(joint, next, .055f, .055f, Joint);
                b.Tube(joint + lip, next + lip, .022f, .022f, f.Conduit);
                if (i % 3 != 0)
                {
                    b.Tube(joint - tangent * .036f, joint + tangent * .036f, .072f, .072f, Steel, 8, f.Edge);
                    continue;
                }
                b.Hull(Chamfer, axis.x * .797f, axis.z * .797f, .084f, .085f, 1.182f, 1.332f, Steel, Joint, .16f, angle);
                b.Hull(Chamfer, axis.x * .782f, axis.z * .782f, .134f, .107f, 1.277f, 1.428f, f.Plate, f.Stripe, .12f, angle);
                b.Box(axis.x * .835f, axis.z * .835f, .083f, .018f, 1.426f, 1.437f, f.Badge, angle);
            }
        }

        // Long Dispatch
        static void GeuLongDispatchDetails(Forge b, Finish f)
        {
            // Rear service bridge sits beyond both sliding leaves of the launch hatch.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .793f;
                b.Hull(Chamfer, x, -.619f, .134f, .133f, .684f, .823f, Joint, f.Edge);
                b.Hull(Chamfer, x, -.619f, .091f, .096f, .811f, 1.206f, f.Plate, Steel, .09f);
                b.Tube(V(x, .734f, -.335f), V(x, 1.014f, -.555f), .038f, .029f, Steel, 6);
                b.Hull(Chamfer, x, -.619f, .118f, .113f, 1.143f, 1.224f, f.Stripe, f.Plate);
                b.Box(x, -.508f, .069f, .008f, 1.156f, 1.194f, f.Badge);
                b.Post(x, -.619f, 1.216f, 1.251f, .055f, Joint);
                b.Post(x, -.619f, 1.248f, 1.303f, .037f, Hot);
            }
            ServiceTruss(b, V(-.731f, .973f, -.619f), V(.731f, .973f, -.619f), .176f, 8, f);
            b.Box(0, -.619f, .742f, .058f, 1.154f, 1.181f, f.Edge);
            b.Hull(Chamfer, 0, -.619f, .159f, .108f, 1.073f, 1.218f, Joint, f.Stripe, .08f);
            b.Box(0, -.511f, .107f, .009f, 1.099f, 1.151f, Glass);
            for (int i = -1; i <= 1; i++)
                b.Box(i * .078f, -.619f, .022f, .077f, 1.215f, 1.226f, Warning, -22);
        }

        // Sound Buoy
        static void GeuSoundBuoyDetails(Forge b, Finish f)
        {
            // Three flush hydrophones sit in a common shoe on each pontoon.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Chamfer, s * 1.003f, 0, .061f, .374f, -.024f, .279f, f.Carbon, f.Edge, .09f);
                b.Box(s * 1.031f, 0, .018f, .194f, .277f, .285f, f.Stripe);
                for (int i = -1; i <= 1; i++)
                {
                    float z = i * .237f, r = i == 0 ? .128f : .096f;
                    b.Tube(V(s * 1.043f, .132f, z), V(s * 1.091f, .132f, z), r, r * .92f, Steel, 12, f.Edge);
                    b.Tube(V(s * 1.087f, .132f, z), V(s * 1.106f, .132f, z), r * .76f, r * .68f, Joint, 12, Glass);
                }
            }
        }

        // Sound Array
        static void GeuSoundArrayDetails(Forge b, Finish f)
        {
            // Bow davits lower a pair of hydrophones clear of the pontoons.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .868f;
                b.Hull(Chamfer, x, .468f, .108f, .129f, .326f, .447f, Joint, f.Edge);
                b.Tube(V(x, .405f, .465f), V(x, .574f, .935f), .081f, .053f, f.Plate, 6);
                b.Tube(V(x - .086f, .57f, .926f), V(x + .086f, .57f, .926f), .074f, .074f, f.Stripe, 10, Joint);
                b.Tube(V(x, .56f, .926f), V(x, .275f, .926f), .023f, .023f, Steel);
                b.Tube(V(x, .303f, .926f), V(x, .217f, .926f), .048f, .11f, f.Edge, 10);
                b.Tube(V(x, .22f, .926f), V(x, -.067f, .926f), .109f, .084f, f.Carbon, 10);
                b.Tube(V(x, .198f, .926f), V(x, .145f, .926f), .113f, .11f, Warning, 10);
            }
        }

        // Service Apron I
        static void GeuServiceApronIDetails(Forge b, Finish f)
        {
            // Short refuelling reels sit in cradles outboard of the approach lights.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .987f;
                Vector3 Reel(float z) => V(x, .409f, .435f + z);
                b.Tube(Reel(-.22f), Reel(.22f), .046f, .046f, Steel, 10, Warning);
                b.Tube(Reel(-.104f), Reel(.104f), .098f, .098f, Joint, 16);
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Tube(Reel(end * .018f), Reel(end * .078f), .106f, .106f, f.Carbon, 16);
                    b.Tube(Reel(end * .098f), Reel(end * .128f), .129f, .129f, Warning, 16, f.Edge);
                    b.Shell(x, f.Plate, f.Stripe, .27f, (.241f, .435f + end * .16f, .107f, .029f),
                        (.467f, .435f + end * .16f, .054f, .022f));
                }
            }
        }

        // Service Apron II
        static void GeuServiceApronIIDetails(Forge b, Finish f)
        {
            // Each berth draws from a saddle tank strapped over its outboard service trench.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .982f;
                Vector3 Tank(float z) => V(x, .392f, z);
                b.Tube(Tank(.166f), Tank(.662f), .101f, .101f, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = .414f + end * .171f;
                    b.Box(x, z, .113f, .049f, .245f, .354f, Joint);
                    b.Tube(Tank(z - .03f), Tank(z + .03f), .111f, .111f, f.Stripe);
                    b.Tube(Tank(.414f + end * .248f), Tank(.414f + end * .308f), .101f, .058f, f.Plate, 14, Warning);
                }
                b.Tube(Tank(.706f), V(x, .233f, .811f), .037f, .037f, Steel);
            }
        }

        // Machine Gantry
        static void GeuMachineGantryDetails(Forge b, Finish f)
        {
            // The gantry trolley carries a cable drum and a lifting magnet parked above the stack.
            const float trolley = -.243f;
            b.Tube(V(trolley, 1.218f, -.702f), V(trolley, 1.218f, -.558f), .096f, .096f, Joint, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Axle(float depth) => V(trolley, 1.218f, -.63f + s * depth);
                b.Tube(Axle(.065f), Axle(.089f), .117f, .108f, f.Edge, 12, Warning);
                b.Tube(Axle(.086f), Axle(.105f), .056f, .046f, Joint, 8, Steel);
                b.Tube(V(trolley + s * .09f, 1.207f, -.63f), V(trolley + s * .064f, .964f, -.63f), .009f, .009f, Steel, 6);
            }
            b.Hull(Chamfer, trolley, -.63f, .092f, .048f, .94f, .99f, Warning, f.Edge);
            b.Tube(V(trolley, .945f, -.63f), V(trolley, .911f, -.63f), .065f, .105f, Joint, 10, Steel);
        }

        // Industrial Gantry
        static void GeuIndustrialGantryDetails(Forge b, Finish f)
        {
            // The cab roofs carry a feed bridge aft of the central arm's sweep.
            const float rail = -.829f;
            b.Box(0, rail, .654f, .041f, 1.374f, 1.409f, Joint);
            b.Hull(Chamfer, 0, rail, .753f, .086f, 1.52f, 1.568f, f.Plate, f.Edge, .067f);
            b.Box(0, rail, .698f, .052f, 1.565f, 1.577f, f.Stripe);
            b.Hull(Chamfer, 0, rail, .154f, .109f, 1.336f, 1.609f, f.Plate, f.Stripe);
            for (int i = -1; i <= 1; i++)
                b.Box(i * .064f, rail, .017f, .069f, 1.606f, 1.615f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .646f;
                b.Shell(x, f.Plate, Steel, .31f, (1.298f, -.69f, .097f, .061f),
                    (1.395f, rail, .078f, .072f), (1.532f, rail, .062f, .069f));
                b.Tube(V(x, 1.459f, rail), V(x, 1.459f, -.748f), .052f, .048f, Joint, 8, Warning);
                Vector3 Node(int i) => V(s * (.128f + i * .17f), 1.393f + .143f * (i % 2), rail);
                for (int i = 0; i < 3; i++)
                    b.Tube(Node(i), Node(i + 1), .022f, .022f, f.Edge, 5);
                Vector3 Feed(float y, float z) => V(s * .073f, y, z);
                b.Tube(Feed(1.367f, rail), Feed(1.052f, rail), .033f, .033f, Steel);
                b.Tube(Feed(1.351f, rail), Feed(1.241f, rail), .043f, .043f, Warning);
                b.Tube(Feed(1.08f, rail), Feed(.991f, -.573f), .036f, .036f, Joint);
                b.Box(s * .073f, rail, .044f, .043f, 1.023f, 1.101f, f.Plate);
            }
        }

        // Blanket
        static void GeuBlanketDetails(Forge b, Finish f)
        {
            // The four existing antenna posts carry an octagonal waveguide beneath the rotor.
            for (int i = 0; i < 8; i++)
            {
                float a = 45f * i, face = a + 22.5f;
                float x = Mathf.Sin(face * Mathf.Deg2Rad), z = Mathf.Cos(face * Mathf.Deg2Rad);
                b.Box(x * .61f, z * .61f, .222f, .045f, 1.332f, 1.404f, f.Carbon, face);
                b.Box(x * .61f, z * .61f, .222f, .049f, 1.392f, 1.414f, f.Edge, face);
                b.Box(x * .656f, z * .656f, .175f, .009f, 1.35f, 1.375f, f.Stripe, face);

                bool post = (i & 1) == 0;
                x = Mathf.Sin(a * Mathf.Deg2Rad);
                z = Mathf.Cos(a * Mathf.Deg2Rad);
                float radius = post ? .633f : .66f;
                b.Hull(Chamfer, x * radius, z * radius, .083f, post ? .101f : .074f,
                    1.311f, post ? 1.442f : 1.428f, f.Plate, f.Stripe, .13f, a);
                if (!post) b.Box(x * .734f, z * .734f, .041f, .01f, 1.345f, 1.377f, f.Core, a);
            }
        }

        // Deep Dynamo
        static void GeuDeepDynamoDetails(Forge b, Finish f)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = 30f + i * 120f;
                Vector3 axis = V(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad));
                Vector3 foot = axis * .418f;
                b.Hull(Chamfer, foot.x, foot.z, .068f, .045f, .654f, .876f, f.Plate, f.Edge, .18f, a);
                b.Box(foot.x, foot.z, .049f, .015f, .874f, .883f, Warning, a);
                SiteBus(b, f, foot + Vector3.up * .844f, axis * .063f + Vector3.up * .919f, Vector3.up, .061f, .68f);
            }
            b.Tube(V(0, .851f, 0), V(0, .941f, 0), .078f, .106f, Joint, 12, f.Edge);
            b.Tube(V(0, .939f, 0), V(0, .968f, 0), .075f, .058f, f.Stripe, 10, f.Carbon);
            b.Tube(V(0, .967f, 0), V(0, .976f, 0), .032f, .029f, Steel, 8, f.Core);
        }

        // Coast Fang
        static void GeuCoastFangDetails(Forge b, Finish f)
        {
            // A cable winch sits in the notch between the forward pontoons.
            Vector3 Drum(float x) => V(x, .292f, .786f);
            b.Hull(Chamfer, 0, .786f, .305f, .127f, .075f, .157f, Joint, f.Plate);
            b.Tube(Drum(-.214f), Drum(.214f), .085f, .085f, f.Carbon, 12);
            for (int i = -2; i <= 2; i++)
                b.Tube(Drum(i * .058f - .024f), Drum(i * .058f + .024f), .094f, .094f, Steel, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(Drum(s * .146f), Drum(s * .186f), .124f, .118f, Warning, 12, Joint);
                b.Hull(Chamfer, s * .231f, .786f, .046f, .105f, .148f, .358f, f.Plate, f.Edge, .24f);
                b.Tube(Drum(s * .262f), Drum(s * .294f), .055f, .046f, Joint, 8, Steel);
            }
        }

        // Harbor Chain
        static void GeuHarborChainDetails(Forge b, Finish f)
        {
            // Two banks of hydrophones cover the approaches between the pontoons.
            b.Hull(Chamfer, 0, .772f, .347f, .178f, .051f, .239f, Joint, f.Plate);
            b.Hull(Chamfer, 0, .874f, .063f, .138f, .154f, .406f, f.Plate, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 normal = V(s * .407f, 0, .914f);
                Vector3 bank = V(s * .165f, .276f, .849f);
                b.Hull(Chamfer, bank.x, bank.z, .181f, .095f, .19f, .349f, f.Carbon, Joint, .06f, s * 24);
                b.Hull(Chamfer, bank.x, bank.z, .186f, .119f, .342f, .387f, f.Edge, f.Stripe, .18f, s * 24);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 p = bank + V(normal.z, 0, -normal.x) * (.102f * i);
                    b.Tube(p + normal * .088f, p + normal * .11f, .047f, .04f, Steel, 10, Glass);
                }
                b.Tube(bank + normal * .108f, bank + normal * .115f, .019f, .016f, Joint, 8, f.Core);
            }
        }

        // Coast Pin
        static void GeuCoastPinDetails(Forge b, Finish f)
        {
            // Hooded rangefinders terminate the two exposed cable trays.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .925f;
                b.Hull(Chamfer, x, .414f, .143f, .165f, -.123f, .241f, Joint, f.Edge, .16f);
                b.Hull(Chamfer, x, .426f, .122f, .137f, .228f, .328f, Glass, f.Carbon, .078f);
                b.Hull(Chamfer, x, .434f, .138f, .161f, .318f, .367f, f.Edge, f.Plate, .2f);
                b.Box(x, .441f, .116f, .032f, .366f, .372f, f.Stripe);
                b.Tube(V(x, .275f, .542f), V(x, .275f, .573f), .039f, .035f, Steel, 10, f.Core);
                b.Box(x + s * .073f, .56f, .018f, .007f, .26f, .29f, Lamp);
            }
        }

        // Watch Fort
        static void GeuWatchFortDetails(Forge b, Finish f)
        {
            // A low observation slit with protected optics fits between the forward buttresses.
            b.Hull(Chamfer, 0, .731f, .303f, .161f, .109f, .306f, f.Plate, Steel, .13f);
            b.Hull(Chamfer, 0, .736f, .271f, .127f, .298f, .404f, Glass, Joint, .08f);
            b.Hull(Chamfer, 0, .726f, .319f, .183f, .397f, .472f, f.Edge, f.Plate, .19f);
            b.Box(0, .726f, .126f, .158f, .468f, .477f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .046f, .726f, .023f, .102f, .475f, .481f, f.Badge);
                b.Box(s * .126f, .854f, .014f, .024f, .303f, .401f, f.Edge);
                float x = s * .196f;
                b.Tube(V(x, .351f, .843f), V(x, .351f, .88f), .044f, .039f, Joint, 10, Steel);
                b.Tube(V(x, .351f, .878f), V(x, .351f, .886f), .027f, .021f, Glass, 10, f.Core);
            }
        }

        // Breakwall
        static void GeuBreakwallDetails(Forge b, Finish f)
        {
            // Lifting pins on the two end piers leave the indicator rail clear.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .746f;
                b.Hull(Chamfer, x, 0, .145f, .081f, 1.078f, 1.105f, Joint, f.Carbon);
                for (int side = -1; side <= 1; side += 2)
                    b.Hull(Rectangle, x + side * .093f, 0, .034f, .064f, 1.099f, 1.211f, Steel, f.Edge, .27f);
                b.Tube(V(x - .146f, 1.171f, 0), V(x + .146f, 1.171f, 0), .029f, .029f, Warning, 8);
            }
        }
    }
}
