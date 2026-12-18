using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Clearspan
        static void GeuClearspanDetails(Forge b, Finish f)
        {
            // A braced panoramic rangefinder bridges the cab clear of the flak mount.
            b.Hull(Chamfer, 0, .606f, .394f, .094f, .671f, .788f, f.Plate, f.Edge, .07f);
            b.Box(0, .701f, .319f, .01f, .683f, .756f, Dark);
            b.Box(0, .712f, .304f, .005f, .696f, .743f, Glass);
            b.Box(0, .701f, .331f, .033f, .755f, .772f, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                float foot = side * .413f;
                Vector3 pivot = V(side * .342f, .724f, .606f);
                b.Hull(Chamfer, foot, .521f, .064f, .148f, .528f, .561f, Joint, Steel);
                b.Tube(V(foot, .541f, .433f), pivot, .043f, .037f, f.Plate, 6);
                b.Tube(V(foot, .543f, .625f), pivot, .027f, .023f, Steel, 6);
                Vector3 outward = Vector3.right * side;
                b.Tube(pivot, pivot + outward * .07f, .073f, .063f, Joint, 10, f.Edge);
                b.Tube(pivot + outward * .068f, pivot + outward * .083f, .038f, .029f, Steel, 6, Joint);
                b.Box(side * .262f, .718f, .032f, .004f, .705f, .735f, f.Core);
                b.Box(side * .235f, .606f, .036f, .078f, .787f, .792f, f.Stripe, -side * 22);
            }
        }

        // Airgap
        static void GeuAirgapDetails(Forge b, Finish f)
        {
            // Paired skyward tracking optics sit on the fenders ahead of the rotating rack.
            Vector3 sight = V(0, .6f, .8f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .519f;
                b.Hull(Chamfer, x, .51f, .181f, .158f, .584f, .63f, Joint, Steel, .08f);
                b.Loft(x, f.Plate, f.Plate.Shade(1.19f), .22f,
                    (.364f, .692f, .131f, .075f), (.408f, .732f, .165f, .115f),
                    (.511f, .732f, .165f, .115f), (.661f, .632f, .155f, .015f));
                b.Box(x, .447f, .135f, .025f, .84f, .85f, f.Stripe);
                b.Box(x, .491f, .135f, .007f, .84f, .85f, f.Badge);

                Vector3 eye = V(x - side * .041f, .747f, .586f);
                b.Tube(eye - sight * .022f, eye + sight * .018f, .078f, .069f, Joint, 12, Steel);
                b.Tube(eye + sight * .016f, eye + sight * .027f, .065f, .058f, f.Carbon, 12, Glass);
                b.Tube(eye + sight * .026f, eye + sight * .037f, .041f, .032f, Glass, 12, Glass.Shade(1.87f));
                Vector3 pilot = eye + Vector3.right * (side * .142f);
                b.Tube(pilot - sight * .019f, pilot + sight * .018f, .033f, .029f, Steel, 8, Hot);

                Vector3 pin = V(side * .666f, .72f, .471f);
                Vector3 outward = Vector3.right * side;
                b.Tube(pin, pin + outward * .034f, .076f, .07f, Joint, 10, f.Edge);
                b.Tube(pin + outward * .032f, pin + outward * .046f, .043f, .038f, Steel, 6, Joint);
            }
        }

        // Skyblock
        static void GeuSkyblockDetails(Forge b, Finish f)
        {
            // Four stowed leveling jacks brace the launcher's turntable between the axles.
            for (int side = -1; side <= 1; side += 2)
            {
                b.Hull(Chamfer, side * .612f, -.412f, .147f, .228f, .392f, .551f, Joint, f.Plate, .13f);
                b.Hull(Chamfer, side * .643f, -.412f, .103f, .182f, .548f, .588f, Steel, f.Edge);
                b.Box(side * .643f, -.412f, .094f, .053f, .587f, .594f, f.Stripe);
                for (int end = -1; end <= 1; end += 2)
                {
                    float foot = .824f * side, z = -.412f + end * .545f;
                    float angle = side * end * 25f;
                    float hinge = -.412f + end * .115f;
                    b.Box(side * .724f, -.412f + end * .33f, .073f, .238f, .397f, .54f, f.Plate, angle);
                    b.Box(side * .724f, -.412f + end * .33f, .049f, .129f, .539f, .553f, f.Edge, angle);
                    b.Box(side * .739f, -.412f + end * .362f, .051f, .037f, .552f, .558f, f.Stripe, angle);
                    b.Tube(V(side * .624f, .58f, hinge), V(side * .624f, .61f, hinge), .05f, .041f, Joint, 8, Steel);

                    Vector3 clevis = V(side * .738f, .481f, -.412f + end * .082f);
                    Vector3 eye = V(side * .863f, .456f, z - end * .067f);
                    Vector3 collar = Vector3.Lerp(clevis, eye, .62f);
                    b.Tube(clevis, collar, .037f, .034f, Joint, 8, Warning);
                    b.Tube(collar, eye, .019f, .019f, Piston, 8);

                    b.Hull(Circle8, foot, z, .139f, .099f, .105f, .156f, Joint, f.Edge, .12f);
                    b.Tube(V(foot, .152f, z), V(foot, .27f, z), .06f, .056f, Piston, 10);
                    b.Tube(V(foot, .225f, z), V(foot, .34f, z), .074f, .084f, Joint, 10);
                    b.Tube(V(foot, .247f, z), V(foot, .273f, z), .079f, .081f, Warning, 10);
                    b.Hull(Chamfer, foot, z, .109f, .089f, .302f, .567f, f.Plate, f.Edge, .16f);
                    b.Hull(Circle8, foot, z, .077f, .057f, .563f, .596f, Joint, Steel);
                    b.Box(foot, z, .046f, .012f, .595f, .603f, f.Badge);
                    b.Box(side * .932f, z, .007f, .033f, .427f, .451f, Hot);
                }
            }
            b.Hull(Chamfer, 0, 1.132f, .405f, .119f, .307f, .465f, Joint, f.Plate, .14f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .204f, 1.25f, .15f, .013f, .342f, .431f, Dark);
                b.Box(side * .274f, 1.264f, .051f, .007f, .37f, .401f, Lamp);
                float edge = side * .308f;
                b.Quad(V(0, .468f, 1.137f), V(edge, .468f, 1.059f), V(edge, .468f, 1.119f),
                    V(0, .468f, 1.197f), f.Stripe, Vector3.up);
                b.Quad(V(0, .468f, 1.21f), V(edge, .468f, 1.132f), V(edge, .468f, 1.152f),
                    V(0, .468f, 1.23f), f.Badge, Vector3.up);
            }
        }

        // Rivet I Airworks
        static void GeuRivetIAirworksDetails(Design design, Forge b, Finish f)
        {
            // The tug catches a nose wheel between two rubber guides and a transverse buffer.
            b.Hull(Chamfer, 0, .999f, .556f, .077f, .169f, .388f, Joint, Steel);
            b.Roller(design.Profile, V(-.321f, .28f, 1.089f), V(.321f, .28f, 1.089f), .091f, .091f, f.Carbon, 14);
            for (int side = -1; side <= 1; side += 2)
            {
                float cheek = side * .408f, guide = side * .215f;
                b.Hull(Chamfer, cheek, 1.09f, .116f, .179f, .156f, .411f, f.Plate, Warning, .09f);
                for (int stripe = 0; stripe < 2; stripe++)
                    b.Box(cheek, 1.029f + stripe * .084f, .097f, .018f, .414f, .414f, f.Carbon, side * 27);
                b.Box(side * .322f, 1.235f, .155f, .05f, .128f, .184f, Steel);
                b.Tube(V(guide, .183f, 1.235f), V(guide, .391f, 1.235f), .071f, .071f, f.Carbon, 12);
                b.Hull(Chamfer, side * .322f, 1.235f, .155f, .05f, .389f, .438f, Joint, f.Edge);
                b.Tube(V(guide, .434f, 1.235f), V(guide, .456f, 1.235f), .038f, .031f, Steel, 8, f.Badge);
                b.Box(cheek, 1.285f, .044f, .005f, .397f, .419f, Hot);
            }
        }

        // Rivet II Airworks
        static void GeuRivetIIAirworksDetails(Forge b, Finish f)
        {
            // A grooved crown sheave balances the two lifting shoes on the flight-line hoist.
            const float liftZ = -1.073f;
            Vector3 Axle(float offset) => V(0, 1.369f, liftZ + offset);
            b.Tube(Axle(-.023f), Axle(.023f), .186f, .186f, Steel, 20);
            b.Hull(Chamfer, 0, liftZ, .217f, .063f, .718f, .789f, Joint, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(Axle(s * .019f), Axle(s * .042f), .21f, .203f, Warning, 20);
                b.Tube(Axle(s * .041f), Axle(s * .049f), .164f, .154f, Steel, 16, Joint);
                b.Shell(0, f.Plate, f.Edge, .32f,
                    (1.283f, liftZ + s * .059f, .123f, .021f),
                    (1.373f, liftZ + s * .065f, .069f, .016f),
                    (1.412f, liftZ + s * .065f, .047f, .015f));
                b.Tube(Axle(s * .075f), Axle(s * .099f), .07f, .061f, f.Stripe, 12);
                b.Tube(Axle(s * .098f), Axle(s * .112f), .033f, .029f, Steel, 6, f.Badge);
                b.Box(s * .059f, -.968f, .041f, .006f, 1.172f, 1.202f, Lamp);

                float lineX = s * .193f;
                b.Tube(V(lineX, 1.373f, liftZ), V(lineX, .819f, liftZ), .012f, .012f, Piston, 6);
                b.Tube(V(lineX, .789f, liftZ), V(lineX, .867f, liftZ), .032f, .018f, Steel, 8);
                float shoeX = s * .231f;
                b.Box(shoeX, liftZ, .076f, .07f, .706f, .803f, Warning);
                b.Hull(Chamfer, shoeX, liftZ, .087f, .079f, .661f, .717f, Dark, Steel);
                b.Box(s * .259f, liftZ, .015f, .052f, .805f, .805f, f.Carbon, -s * 23);
                b.Box(shoeX, liftZ + .071f, .039f, .004f, .732f, .749f, f.Core);
            }
        }

        // Rivet III Airworks
        static void GeuRivetIIIAirworksDetails(Design design, Forge b, Finish f)
        {
            // A cable drum above the bridge steadies the lifting bar on two outboard falls.
            const float bridge = -.776f;
            Vector3 Spindle(float x) => V(x, 1.607f, bridge);
            b.Hull(Chamfer, 0, bridge, .245f, .127f, 1.446f, 1.505f, Joint, Steel, .06f);
            b.Roller(design.Profile, Spindle(-.222f), Spindle(.222f), .074f, .074f, Joint, 12);
            for (int i = -3; i <= 3; i++)
                b.Roller(design.Profile, Spindle(i * .034f - .014f), Spindle(i * .034f + .014f),
                    .084f, .084f, f.Conduit, 12);
            b.Box(0, bridge, .125f, .096f, .782f, .864f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Roller(design.Profile, Spindle(s * .121f), Spindle(s * .158f), .105f, .11f, Warning, 14, Steel);
                b.Shell(s * .193f, f.Plate, f.Edge, .32f,
                    (1.492f, bridge, .046f, .112f), (1.545f, bridge, .046f, .095f),
                    (1.668f, bridge, .035f, .052f), (1.685f, bridge, .028f, .036f));
                b.Roller(design.Profile, Spindle(s * .218f), Spindle(s * .264f), .072f, .062f, Steel, 10, Dark);
                b.Roller(design.Profile, Spindle(s * .262f), Spindle(s * .279f), .032f, .028f, Joint, 8, f.Badge);

                Vector3 upper = V(s * .092f, 1.224f, bridge), lower = V(s * .243f, .898f, bridge);
                b.Tube(upper, lower, .012f, .012f, Piston, 6);
                b.Tube(upper, Vector3.Lerp(upper, lower, .18f), .034f, .022f, Steel);
                b.Tube(lower, Vector3.Lerp(lower, upper, .15f), .029f, .019f, Joint);
                b.Hull(Chamfer, lower.x, bridge, .077f, .101f, .738f, .911f, Warning, f.Edge);
                b.Box(lower.x, bridge, .084f, .095f, .708f, .751f, Dark);
                b.Box(0, bridge + s * .098f, .078f, .005f, .812f, .835f, f.Core);

                for (int i = 0; i < 2; i++)
                {
                    float x = s * (.283f + .083f * i);
                    b.Box(x, bridge, .02f, .09f, 1.457f, 1.457f, f.Carbon);
                    for (int face = -1; face <= 1; face += 2)
                    {
                        float z = bridge + face * .104f;
                        b.Quad(V(x - .072f * s, 1.306f, z), V(x - .032f * s, 1.306f, z),
                            V(x + .02f * s, 1.444f, z), V(x - .02f * s, 1.444f, z), f.Carbon, Vector3.forward * face);
                    }
                }

                float tower = s * .513f;
                b.Hull(Chamfer, tower, bridge, .112f, .153f, 1.424f, 1.538f, Joint, f.Plate);
                b.Box(tower, bridge, .072f, .041f, 1.537f, 1.545f, f.Stripe);
                b.Box(tower, bridge + .153f, .079f, .007f, 1.451f, 1.493f, Lamp);
                b.Box(tower, bridge - .153f, .066f, .007f, 1.451f, 1.479f, Hot);
                float jack = s * .657f;
                b.Hull(Chamfer, s * .627f, bridge, .081f, .106f, .679f, .825f, f.Plate, Steel);
                b.Post(jack, bridge, .801f, 1.061f, .051f, f.Stripe);
                b.Post(jack, bridge, 1.032f, 1.086f, .049f, Joint);
                b.Post(jack, bridge, 1.072f, 1.254f, .028f, Piston);
                b.Hull(Chamfer, s * .627f, bridge, .079f, .089f, 1.214f, 1.322f, f.Plate, f.Edge);
            }
        }

        // Barrow
        static void GeuBarrowDetails(Forge b, Finish f)
        {
            // A recovery winch and roller sit between the guarded running lights.
            b.Hull(Chamfer, 0, 1.042f, .342f, .108f, .146f, .219f, Joint, Steel);
            b.Tube(V(-.244f, .324f, 1.093f), V(.244f, .324f, 1.093f), .091f, .091f, Dark, 12);
            for (int wrap = 0; wrap < 4; wrap++)
            {
                float x = (wrap - 1.5f) * .096f;
                b.Tube(V(x - .044f, .324f, 1.093f), V(x + .044f, .324f, 1.093f), .098f, .098f, Steel, 12);
            }
            b.Tube(V(-.238f, .24f, 1.188f), V(.238f, .24f, 1.188f), .027f, .027f, Piston);
            for (int side = -1; side <= 1; side += 2)
            {
                float cheek = side * .253f;
                b.Hull(Chamfer, cheek, 1.075f, .055f, .142f, .188f, .477f, f.Plate, f.Edge);
                b.Box(cheek, 1.114f, .039f, .034f, .475f, .483f, Warning, side * 19);
                b.Tube(V(side * .302f, .324f, 1.093f), V(side * .337f, .324f, 1.093f), .073f, .061f, Joint, 8, Steel);

                float lamp = side * .445f;
                b.Hull(Chamfer, lamp, 1.002f, .144f, .08f, .396f, .556f, f.Plate, f.Edge);
                b.Box(lamp, 1.082f, .117f, .014f, .419f, .505f, Dark);
                b.Box(lamp, 1.097f, .082f, .008f, .443f, .482f, Lamp);
            }
        }

        // Rail Cart
        static void GeuRailCartDetails(Forge b, Finish f)
        {
            // Twin radiator packs flank the tractor cab above the drawbar steering rams.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .477f;
                b.Hull(Chamfer, x, .671f, .172f, .326f, .425f, .495f, Joint, Steel, .09f);
                b.Loft(x, f.Plate, f.Plate.Shade(1.18f), .23f,
                    (.351f, .565f, .126f, .083f), (.409f, .587f, .164f, .112f),
                    (.681f, .587f, .164f, .112f), (.961f, .516f, .137f, .043f));
                b.Hull(Circle12, x, .54f, .129f, .108f, .685f, .721f, Steel, f.Edge, .09f);
                b.Hull(Circle12, x, .54f, .106f, .089f, .718f, .726f, Joint, Dark, .045f);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, .54f + i * .041f, i == 0 ? .106f : .094f, .009f, .725f, .736f, Steel);

                Vector3 Shoulder(float u, float z) => V(x + side * u, .703f - .5f * (z - .681f), z);
                b.Quad(Shoulder(-.108f, .71f), Shoulder(.108f, .765f), Shoulder(.108f, .843f),
                    Shoulder(-.108f, .788f), f.Stripe, Vector3.up);
                b.Quad(Shoulder(-.108f, .803f), Shoulder(.108f, .858f), Shoulder(.108f, .879f),
                    Shoulder(-.108f, .824f), f.Badge, Vector3.up);
                b.Box(x, .961f, .104f, .009f, .493f, .544f, Joint);
                b.Box(x + side * .048f, .971f, .039f, .005f, .508f, .53f, Hot);
                b.Box(side * .64f, .54f, .009f, .107f, .523f, .621f, f.Edge);

                Vector3 ram = V(side * .335f, .327f, .424f);
                Vector3 pin = V(side * .212f, .335f, -.029f);
                Vector3 neck = Vector3.Lerp(ram, pin, .56f);
                b.Tube(ram, Vector3.Lerp(ram, pin, .53f), .047f, .043f, Joint);
                b.Tube(Vector3.Lerp(ram, pin, .49f), neck, .051f, .05f, Warning);
                b.Tube(neck, pin, .025f, .025f, Piston);
            }
        }

        // Rivet I
        static void GeuRivetIDetails(Design design, Forge b, Finish f)
        {
            // The repair hose winds onto a flanged reel between the cab and the cooling grille.
            Vector3 Axle(float x) => V(x, .8f, -.13f);
            b.Roller(design.Profile, Axle(-.198f), Axle(.198f), .16f, .16f, f.Carbon, 16);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * .078f;
                b.Roller(design.Profile, Axle(x - .031f), Axle(x + .031f), .18f, .18f, f.Conduit.Shade(1.4f), 16);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Roller(design.Profile, Axle(side * .195f), Axle(side * .244f), .235f, .235f, Warning.Shade(1.24f), 16, Warning);
                b.Roller(design.Profile, Axle(side * .243f), Axle(side * .253f), .181f, .167f, Steel, 16, Joint);
                b.Shell(side * .275f, f.Plate, f.Edge, .34f,
                    (.521f, -.13f, .045f, .159f), (.59f, -.13f, .044f, .15f), (.843f, -.13f, .026f, .056f));
                b.Roller(design.Profile, Axle(side * .252f), Axle(side * .322f), .081f, .063f, Joint, 10, f.Edge);
                b.Roller(design.Profile, Axle(side * .321f), Axle(side * .331f), .033f, .028f, Steel, 8, Hot);
                b.Quad(V(side * .196f, 1.037f, -.13f), V(side * .243f, 1.037f, -.13f),
                    V(side * .243f, 1.019f, -.0633f), V(side * .196f, 1.019f, -.0633f), f.Badge, Vector3.up);
            }
        }

        // Rivet II
        static void GeuRivetIIDetails(Forge b, Finish f)
        {
            // Slotted spill guards flank the driver's sightline above the replaceable rock teeth.
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = -side * 12;
                Vector3 Blade(float run, float rise, float depth) =>
                    V(side * (.416f + .97815f * run - .20791f * depth), rise, 1.141f + .20791f * run + .97815f * depth);
                Vector3 cheek = Blade(.391f, 0, .006f);
                b.Hull(Chamfer, cheek.x, cheek.z, .084f, .103f, .094f, .703f, f.Plate, f.Edge, .28f, yaw);
                b.Hull(Chamfer, cheek.x, cheek.z, .091f, .108f, .113f, .267f, Joint, Steel, .14f, yaw);
                b.Box(cheek.x, cheek.z, .067f, .079f, .698f, .713f, f.Stripe, yaw);
                Vector3 light = Blade(.391f, 0, .106f);
                b.Box(light.x, light.z, .062f, .022f, .516f, .612f, Dark, yaw);
                light = Blade(.391f, 0, .129f);
                b.Box(light.x, light.z, .043f, .007f, .544f, .586f, Lamp, yaw);

                for (int i = 0; i < 2; i++)
                {
                    Vector3 brace = Blade(-.19f + i * .258f, 0, -.018f);
                    b.Box(brace.x, brace.z, .025f, .035f, .449f, .625f, Steel, yaw);
                }
                Vector3 rail = Blade(.063f, 0, 0);
                b.Box(rail.x, rail.z, .265f, .021f, .521f, .551f, f.Edge, yaw);
                b.Hull(Chamfer, rail.x, rail.z, .291f, .062f, .594f, .657f, Warning, Warning.Shade(1.22f), .08f, yaw);
                for (int i = 0; i < 3; i++)
                {
                    float u = .011f + i * .083f;
                    b.Quad(Blade(u, .659f, -.056f), Blade(u + .039f, .659f, -.056f),
                        Blade(u + .096f, .659f, .056f), Blade(u + .057f, .659f, .056f), Dark, Vector3.up);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector3 tooth = Blade(-.309f + .181f * i, 0, .084f);
                    b.Loft(tooth.x, Steel, f.Edge, .26f,
                        (tooth.z - .047f, .121f, .069f, .067f),
                        (tooth.z + .024f, .093f, .071f, .052f),
                        (tooth.z + .117f, .052f, .046f, .015f));
                }
            }
        }

        // Rivet III
        static void GeuRivetIIIDetails(Forge b, Finish f)
        {
            // Two ribbed bridge tracks fold onto the rear lifting truss, clear of the tool pivots.
            b.Box(0, -.888f, .557f, .029f, 1.259f, 1.292f, Steel);
            b.Box(0, -.416f, .546f, .036f, 1.104f, 1.174f, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float track = side * .357f;
                Vector3 Pin(float x) => V(side * x, 1.148f, -.772f);
                b.Tube(Pin(.164f), Pin(.496f), .047f, .047f, Joint, 10);
                b.Tube(Pin(.461f), Pin(.807f), .076f, .076f, Steel, 12, Joint);
                b.Tube(Pin(.793f), Pin(.828f), .065f, .06f, Warning, 12);
                b.Tube(Pin(.826f), Pin(.84f), .036f, .032f, Joint, 8, Piston);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float girder = track + side * edge * .166f;
                    b.Box(girder, -.606f, .032f, .213f, 1.113f, 1.163f, f.Plate);
                    Vector3 JointAt(int i) => V(girder, i % 2 == 0 ? 1.145f : 1.305f, -.808f + i * .098f);
                    for (int i = 0; i < 4; i++)
                        b.Tube(JointAt(i), JointAt(i + 1), .024f, .024f, f.Edge, 5);
                }
                b.Hull(Chamfer, track, -.772f, .214f, .418f, 1.28f, 1.354f, f.Plate, f.Edge, .076f);
                b.Box(track, -.772f, .143f, .373f, 1.348f, 1.364f, Joint);
                for (int i = -4; i <= 4; i++)
                    b.Box(track, -.772f + i * .082f, .137f, .023f, 1.362f, 1.383f,
                        Mathf.Abs(i) == 4 ? Warning : Steel);
                b.Box(side * .185f, -.772f, .019f, .351f, 1.349f, 1.382f, f.Stripe);
                b.Box(side * .529f, -.772f, .028f, .354f, 1.349f, 1.386f, Warning);
                for (int i = 0; i < 3; i++)
                {
                    float z = -.608f + i * .061f;
                    b.Quad(V(side * .501f, 1.388f, z), V(side * .557f, 1.388f, z + .024f),
                        V(side * .557f, 1.388f, z + .053f), V(side * .501f, 1.388f, z + .029f), Dark, Vector3.up);
                }
                b.Box(track, -.394f, .108f, .027f, 1.196f, 1.29f, Joint);
                b.Box(track, -.365f, .073f, .006f, 1.222f, 1.259f, Lamp);
                b.Box(track, -1.19f, .059f, .011f, 1.301f, 1.329f, Hot);
            }
        }

        // Lockplate
        static void GeuLockplateDetails(Forge b, Finish f)
        {
            // Bolt-on cutting shoes follow the rake of each plow wing but bite straight ahead.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int tooth = 0; tooth < 4; tooth++)
                {
                    float offset = .129f + tooth * .235f;
                    float x = offset * side, z = 1.35f + (offset - .489f) * .30573f;
                    b.Loft(x, Joint, Piston, .26f,
                        (z - .061f, .132f, .109f, .094f), (z + .047f, .114f, .108f, .084f),
                        (z + .133f, .057f, .089f, .033f), (z + .176f, .04f, .078f, .014f));
                    b.Tube(V(x, .131f, z + .043f), V(x, .164f, z + .086f), .032f, .029f, Steel, 6, Joint);
                }

                float post = .892f * side;
                b.Hull(Chamfer, post, 1.373f, .127f, .165f, .225f, .563f, f.Plate, Joint, .086f);
                b.Box(post, 1.536f, .094f, .012f, .419f, .529f, f.Carbon);
                b.Box(post, 1.548f, .072f, .005f, .454f, .493f, Hot);
                b.Hull(Chamfer, post, 1.399f, .132f, .185f, .529f, .607f, Joint, f.Edge, .135f);
                b.Box(post, 1.388f, .112f, .046f, .606f, .613f, f.Stripe);
                b.Box(post, 1.458f, .112f, .009f, .606f, .613f, f.Badge);

                Vector3 Tape(float u, float v) => V(side * (.489f + .956305f * u - .292372f * v),
                    .548f, 1.243f + .292372f * u + .956305f * v);
                for (int bar = 0; bar < 3; bar++)
                {
                    float u = -.032f + .093f * bar;
                    b.Quad(Tape(u, -.037f), Tape(u + .039f, -.037f), Tape(u + .087f, .037f),
                        Tape(u + .048f, .037f), f.Carbon, Vector3.up);
                }
            }
        }

        // Stone Regiment
        static void GeuStoneRegimentDetails(Forge b, Finish f)
        {
            // The company leader carries a pair of fixed radar arrays on the forward track guards.
            b.Loft(0, Joint, Steel, .26f, (.828f, .461f, .306f, .064f),
                (1.232f, .342f, .346f, .069f), (1.373f, .317f, .286f, .053f));
            b.Loft(0, f.Plate, f.Plate.Shade(1.23f), .24f,
                (.826f, .516f, .291f, .026f), (1.352f, .369f, .318f, .026f));
            b.Box(0, 1.354f, .273f, .022f, .311f, .393f, f.Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Mark(float offset, float run) => V(offset * side, .548f - .2795f * (run - .826f), run);
                for (int i = 0; i < 2; i++)
                {
                    float z = 1.245f - i * .136f;
                    b.Quad(Mark(0, z), Mark(.242f, z - .101f), Mark(.242f, z - .036f), Mark(0, z + .065f),
                        i == 0 ? f.Badge : f.Stripe, Vector3.up);
                }
                b.Box(.205f * side, 1.381f, .047f, .015f, .274f, .366f, Joint);
                b.Tube(V(.148f * side, .321f, 1.394f), V(.262f * side, .321f, 1.394f),
                    .022f, .022f, Steel, 8, Warning);

                float x = .914f * side;
                var guard = Outline(-.174f * side, -.252f, .008f * side, -.350f, .143f * side, -.187f,
                    .143f * side, .197f, -.145f * side, .389f, -.187f * side, .354f, -.187f * side, -.149f);
                b.Hull(guard, x, .919f, 1, 1, .228f, .314f, Joint, Steel, .085f);
                b.Hull(guard, x, .919f, 1, 1, .295f, .592f, f.Plate, Joint, .045f);
                b.Hull(guard, x, .919f, 1, 1, .578f, .626f, f.Edge, f.Plate.Shade(1.2f), .105f);

                void Facet(float along, float depth, float w, float t, float low, float high, Alloy finish)
                {
                    b.Box(side * (.913f + .83205f * along + .5547f * depth), 1.212f - .5547f * along + .83205f * depth,
                        w, t, low, high, finish, side * 33.69f);
                }
                Facet(0, .001f, .152f, .017f, .339f, .553f, Joint);
                Facet(0, .018f, .134f, .008f, .363f, .531f, Glass);
                Facet(0, .019f, .161f, .037f, .532f, .562f, f.Edge);
                for (int i = -1; i <= 1; i++)
                {
                    Facet(i * .087f, .027f, .038f, .004f, .381f, .506f, f.Conduit.Shade(.79f));
                    Facet(i * .087f, .032f, .038f, .003f, .43f, .456f, f.Carbon);
                    Facet(i * .087f, .036f, .022f, .002f, .438f, .449f, i == 0 ? f.Core : Lamp);
                }
                b.Box(1.055f * side, .918f, .014f, .152f, .356f, .538f, Joint);
                b.Box(1.07f * side, .918f, .006f, .137f, .375f, .52f, Glass);
                for (int i = -1; i <= 1; i++)
                    b.Box(1.079f * side, .918f + i * .089f, .006f, .039f, .392f, .503f, f.Conduit.Shade(.79f));

                b.Hull(Chamfer, x, .812f, .104f, .117f, .622f, .646f, Steel, f.Carbon);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, .812f + i * .054f, .079f, .014f, .644f, .666f, f.Edge);
                b.Box(.894f * side, 1.013f, .131f, .053f, .625f, .633f, f.Stripe);
                b.Box(.894f * side, 1.091f, .131f, .014f, .625f, .633f, f.Badge);
            }
        }

        // Crosswire
        static void GeuCrosswireDetails(Forge b, Finish f)
        {
            // Outboard tracking heads share the radar crossbar and brace back to the equipment bays.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.016f;
                Vector3 foot = V(side * .424f, .384f, .078f);
                Vector3 lug = V(x, .623f, .324f);
                b.Tube(foot, lug, .028f, .024f, Piston);
                b.Tube(foot, Vector3.Lerp(foot, lug, .59f), .046f, .041f, Joint, 8, Warning);
                b.Shell(x, f.Plate, Steel, .27f, (.568f, .327f, .076f, .082f),
                    (.659f, .377f, .131f, .193f), (.702f, .38f, .131f, .193f));
                b.Hull(Chamfer, x, .38f, .113f, .178f, .698f, .907f, Glass, Joint, .032f);
                b.Box(x, .245f, .118f, .051f, .686f, .923f, f.Plate);
                b.Box(x, .558f, .08f, .009f, .757f, .863f, Joint);
                b.Box(x, .568f, .056f, .006f, .802f, .828f, f.Core);
                for (int i = 0; i < 3; i++)
                    b.Box(x + side * .113f, .334f + i * .071f, .005f, .009f, .709f, .896f, Steel);
                b.Shell(x, f.Plate, f.Edge, .25f, (.89f, .38f, .132f, .202f),
                    (.941f, .38f, .134f, .203f), (1.009f, .349f, .098f, .139f));
                b.Box(x, .379f, .09f, .038f, 1.008f, 1.014f, f.Stripe, -side * 17);
                b.Box(x, .311f, .09f, .009f, 1.008f, 1.014f, f.Badge, -side * 17);
            }
        }

        // Farwatch
        static void GeuFarwatchDetails(Forge b, Finish f)
        {
            // Flank arrays ride the stabilizer jacks and brace back to the two aft mast pins.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .891f;
                const float z = -.407f;
                b.Tube(V(x, .191f, z), V(x, .665f, z), .044f, .044f, Piston);
                b.Tube(V(x, .192f, z), V(x, .437f, z), .083f, .074f, Joint, 8, Warning);
                b.Hull(Chamfer, side * .417f, -.357f, .06f, .059f, .77f, .931f, Steel, f.Edge);
                b.Tube(V(side * .417f, .86f, -.357f), V(x, .733f, z), .044f, .034f, f.Edge, 6);

                b.Shell(x, Joint, f.Plate, .29f, (.58f, z, .066f, .095f),
                    (.665f, z, .108f, .278f), (.718f, z, .108f, .302f));
                b.Hull(Chamfer, x, z, .092f, .287f, .712f, .913f, Glass, Joint, .035f);
                b.Box(x + side * .091f, z, .005f, .234f, .761f, .788f, f.Conduit);
                for (int rib = -1; rib <= 1; rib++)
                    b.Box(x, z + rib * .218f, .101f, .01f, .708f, .919f, Steel);
                b.Shell(x, f.Plate, f.Edge, .28f, (.902f, z, .109f, .307f),
                    (.953f, z, .109f, .307f), (1.02f, z - .043f, .084f, .206f));
                b.Box(x, z + .304f, .058f, .009f, .914f, .944f, Joint);
                b.Box(x, z + .315f, .04f, .005f, .92f, .937f, f.Core);
                b.Box(x, z + .058f, .074f, .037f, 1.019f, 1.024f, f.Stripe, side * 15);
                b.Box(x, z - .009f, .074f, .009f, 1.019f, 1.024f, f.Badge, side * 15);
            }
        }

        // Quartermaster
        static void GeuQuartermasterDetails(Forge b, Finish f)
        {
            // The recovery boom carries a triangular truss and a floodlight bridge above the winch lines.
            b.Hull(Chamfer, 0, -.51f, .354f, .081f, 1.046f, 1.135f, Joint, Steel);
            b.Hull(Chamfer, 0, -.51f, .366f, .087f, 1.126f, 1.159f, f.Edge, f.Plate, .076f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = V(side * .371f, .819f, -.219f);
                Vector3 shoulder = V(side * .304f, 1.101f, -.51f);
                Vector3 head = V(side * .196f, 1.178f, -1.17f);
                Vector3 knee = V(side * .251f, .953f, -.733f);
                Vector3 brace = Vector3.Lerp(shoulder, head, .66f);
                b.Tube(foot, shoulder, .047f, .036f, Warning);
                b.Tube(foot, Vector3.Lerp(foot, shoulder, .39f), .063f, .056f, Joint, 8, Steel);
                b.Tube(shoulder, head, .041f, .033f, Warning);
                b.Tube(shoulder, V(side * .309f, .87f, -.484f), .023f, .026f, f.Edge, 6);
                b.Tube(shoulder, knee, .022f, .021f, f.Plate, 6);
                b.Tube(knee, brace, .021f, .022f, f.Edge, 6);
                b.Tube(V(side * .114f, .825f, -.11f), V(side * .147f, 1.144f, -1.119f), .012f, .012f, Piston, 6);
                b.Tube(V(side * .172f, 1.153f, -1.17f), V(side * .267f, 1.153f, -1.17f), .108f, .099f, Steel, 12, Warning);
                b.Tube(V(side * .264f, 1.153f, -1.17f), V(side * .287f, 1.153f, -1.17f), .062f, .047f, Joint, 8, Piston);

                b.Box(side * .169f, -.428f, .078f, .009f, 1.071f, 1.107f, Lamp);
                Vector3 Paint(float x, float z) => V(side * x, 1.162f, z);
                b.Quad(Paint(0, -.501f), Paint(.298f, -.564f), Paint(.298f, -.508f), Paint(0, -.445f), f.Stripe, Vector3.up);
                b.Quad(Paint(0, -.534f), Paint(.252f, -.587f), Paint(.252f, -.57f), Paint(0, -.517f), f.Badge, Vector3.up);
                b.Hull(Chamfer, side * .536f, 1.008f, .111f, .076f, .501f, .595f, Joint, f.Edge, .093f);
                b.Box(side * .536f, 1.084f, .071f, .009f, .528f, .563f, Hot);
            }
        }

        // Rivet I Littoral
        static void GeuRivetILittoralDetails(Design design, Forge b, Finish f)
        {
            // A folding stern davit carries a salvage magnet clear of the twin augers.
            var enamel = Warning.Shade(1.22f);
            Vector3 Axle(float x) => V(x, 1.112f, -1.106f);
            b.Roller(design.Profile, Axle(-.126f), Axle(.126f), .085f, .085f, Steel, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = .44f * side;
                Vector3 hinge = Axle(.157f * side);
                Vector3 ram = V(x, .773f, -1.104f);
                b.Hull(Chamfer, x, -.521f, .098f, .112f, .612f, .738f, Joint, f.Edge);
                b.Tube(V(x, .677f, -.521f), hinge, .084f, .063f, enamel, 6);
                b.Tube(ram, Vector3.Lerp(ram, hinge, .55f), .049f, .046f, Joint);
                b.Tube(Vector3.Lerp(ram, hinge, .53f), hinge, .027f, .027f, Piston);
                b.Hull(Chamfer, hinge.x, hinge.z, .074f, .097f, 1.008f, 1.218f, f.Plate, f.Edge);
                b.Roller(design.Profile, hinge, Axle(.249f * side), .073f, .059f, Joint, 10, enamel);
                b.Box(hinge.x, hinge.z, .036f, .078f, 1.216f, 1.222f, f.Stripe);
                b.Box(hinge.x, -1.01f, .044f, .009f, 1.124f, 1.151f, Lamp);
            }
            const float drop = -1.166f;
            b.Post(0, drop, .651f, 1.113f, .018f, Steel);
            b.Post(0, drop, .617f, .711f, .047f, enamel);
            b.Hull(Circle12, 0, drop, .156f, .107f, .546f, .641f, Joint, enamel, .46f);
            b.Hull(Circle12, 0, drop, .145f, .099f, .52f, .55f, f.Conduit, f.Core, .04f);
            b.Hull(Circle12, 0, drop, .162f, .111f, .473f, .524f, Dark, Steel);
        }

        // Rivet II Littoral
        static void GeuRivetIILittoralDetails(Design design, Forge b, Finish f)
        {
            // The salvage hose pays out over a stern roller and locks in a deck coupling for transit.
            const float reel = -.718f;
            var enamel = Warning.Shade(1.23f);
            var hose = f.Conduit.Shade(1.24f);
            Vector3 Hub(float x) => V(x, 1.018f, reel);
            Vector3 Guide(float x) => V(x, .756f, -1.061f);
            b.Roller(design.Profile, Hub(-.411f), Hub(.411f), .208f, .208f, Dark, 16);
            for (int turn = -4; turn <= 4; turn++)
            {
                float x = turn * .066f;
                b.Roller(design.Profile, Hub(x - .029f), Hub(x + .029f), .239f, .239f, hose, 16);
            }
            b.Roller(design.Profile, Guide(-.413f), Guide(.413f), .056f, .056f, Steel, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .421f;
                b.Hull(Chamfer, x, -.765f, .111f, .327f, .556f, .656f, Joint, f.Edge, .06f);
                b.Shell(x, f.Plate.Shade(1.23f), f.Edge, .32f,
                    (.641f, reel, .088f, .232f), (.947f, reel, .063f, .091f), (1.046f, reel, .068f, .073f));
                b.Roller(design.Profile, Hub(side * .293f), Hub(side * .341f), .292f, .292f, enamel, 16, enamel);
                b.Roller(design.Profile, Hub(side * .339f), Hub(side * .349f), .242f, .242f, Joint, 16, f.Edge);
                b.Roller(design.Profile, Hub(side * .344f), Hub(side * .501f), .112f, .112f, Joint, 12, Steel);
                b.Roller(design.Profile, Hub(side * .499f), Hub(side * .522f), .082f, .072f, enamel, 10, Dark);
                b.Roller(design.Profile, Hub(side * .521f), Hub(side * .531f), .039f, .035f, Piston, 6);
                b.Hull(Chamfer, x, reel, .079f, .084f, 1.095f, 1.151f, f.Plate, f.Edge);
                b.Box(x, reel, .064f, .029f, 1.149f, 1.156f, f.Stripe);
                b.Box(x, -.637f, .055f, .012f, 1.099f, 1.137f, Joint);
                b.Box(x, -.623f, .039f, .005f, 1.105f, 1.131f, Lamp);
                b.Hull(Chamfer, x, -1.036f, .054f, .082f, .643f, .812f, f.Plate, enamel);
                b.Roller(design.Profile, Guide(side * .353f), Guide(side * .386f), .081f, .081f, enamel, 10);
                b.Roller(design.Profile, Guide(side * .457f), Guide(side * .491f), .046f, .039f, Steel, 8, Dark);
                Vector3 Rim(float offset, int step)
                {
                    float angle = step * Mathf.PI / 8;
                    return Hub(side * offset) + V(0, .295f * Mathf.Cos(angle),
                        .295f * Mathf.Sin(angle) * design.Profile.y / design.Profile.z);
                }
                for (int i = -2; i < 2; i++)
                {
                    Vector3 Mark(float offset, float t) => Vector3.Lerp(Rim(offset, i), Rim(offset, i + 1), t);
                    b.Quad(Mark(.293f, .13f), Mark(.341f, .41f), Mark(.341f, .8f), Mark(.293f, .52f),
                        Dark, Vector3.up);
                }
            }
            const float lead = .132f;
            b.Tube(V(lead, 1.174f, -.821f), V(lead, .809f, -1.106f), .028f, .028f, hose);
            b.Tube(V(lead, .818f, -1.099f), V(lead, .744f, -1.124f), .028f, .028f, hose);
            b.Box(lead, -1.058f, .104f, .079f, .506f, .594f, Joint);
            b.Post(lead, -1.124f, .579f, .755f, .046f, Steel);
            b.Post(lead, -1.124f, .666f, .714f, .056f, enamel);
            b.Box(lead, -1.139f, .071f, .039f, .557f, .612f, f.Plate);
            b.Box(lead, -1.18f, .043f, .006f, .569f, .594f, f.Core);
        }

        // Rivet III Littoral
        static void GeuRivetIIILittoralDetails(Design design, Forge b, Finish f)
        {
            // The stern davits carry a telescoping pile spreader with a central hoist for heavy loads.
            const float stern = -1.062f;
            var enamel = Warning.Shade(1.17f);
            b.Box(0, stern, .861f, .058f, 1.181f, 1.224f, Steel);
            b.Box(0, stern, .846f, .061f, 1.211f, 1.229f, f.Edge);
            Vector3 Drum(float x) => V(x, 1.339f, stern);
            b.Roller(design.Profile, Drum(-.197f), Drum(.197f), .081f, .081f, Joint, 12);
            for (int i = -3; i <= 3; i++)
            {
                float x = .042f * i;
                b.Roller(design.Profile, Drum(x - .019f), Drum(x + .019f), .094f, .094f, Steel, 12);
            }
            b.Hull(Chamfer, 0, stern, .26f, .099f, 1.449f, 1.512f, f.Plate, f.Edge, .08f);
            b.Box(0, stern, .091f, .088f, 1.509f, 1.519f, f.Stripe);
            b.Box(0, stern, .917f, .032f, .839f, .899f, Piston);
            b.Hull(Chamfer, 0, stern, .533f, .048f, .817f, .921f, f.Plate, f.Edge, .06f);
            b.Hull(Chamfer, 0, stern, .173f, .088f, .804f, .951f, Joint, enamel);
            b.Box(0, stern + .088f, .064f, .005f, .858f, .883f, f.Core);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .215f, stern, .037f, .079f, 1.201f, 1.468f, f.Plate);
                b.Roller(design.Profile, Drum(side * .152f), Drum(side * .182f), .108f, .108f, enamel, 12);
                for (int face = -1; face <= 1; face += 2)
                    b.Tube(V(side * .126f, 1.339f, stern + face * .072f),
                        V(side * .126f, .934f, stern + face * .072f), .009f, .009f, Piston, 6);

                Vector3 Chord(float t, float y, float z) =>
                    V(side * (.225f + .659f * t), 1.464f - .168f * t + y, stern + z);
                Vector3 Brace(int i) => i % 2 == 0
                    ? V(side * (.243f + .148f * i), 1.214f, stern)
                    : Chord(i * .225f, -.014f, 0);
                for (int i = 0; i < 4; i++)
                    b.Tube(Brace(i), Brace(i + 1), .023f, .023f, f.Edge, 5);
                for (int face = -1; face <= 1; face += 2)
                {
                    float z = .061f * face;
                    b.Quad(Chord(0,-.026f,z), Chord(0,.026f,z), Chord(1,.026f,z), Chord(1,-.026f,z),
                        enamel, Vector3.forward * face);
                    float y = .026f * face;
                    b.Quad(Chord(0,y,-.061f), Chord(0,y,.061f), Chord(1,y,.061f), Chord(1,y,-.061f),
                        face > 0 ? enamel : Joint, Vector3.up * face);
                }
                for (int i = 0; i < 3; i++)
                {
                    float t = .412f + .134f * i;
                    b.Quad(Chord(t,.028f,-.061f), Chord(t + .067f,.028f,-.061f),
                        Chord(t + .15f,.028f,.061f), Chord(t + .083f,.028f,.061f), Dark, Vector3.up);
                }

                float end = side * .944f;
                b.Roller(design.Profile, V(end,1.243f,stern), V(side * 1.081f,1.243f,stern),
                    .066f, .066f, Joint, 10, Steel);
                b.Roller(design.Profile, V(side * 1.078f,1.243f,stern), V(side * 1.097f,1.243f,stern),
                    .041f, .034f, enamel, 8, f.Badge);
                b.Box(end, stern + .09f, .073f, .014f, 1.237f, 1.304f, Joint);
                b.Box(end, stern + .105f, .053f, .006f, 1.253f, 1.288f, Lamp);
                b.Post(end, stern, 1.312f, 1.352f, .033f, Joint);
                b.Post(end, stern, 1.351f, 1.398f, .024f, Hot);

                b.Box(side * .486f, stern, .047f, .056f, .808f, .93f, enamel);
                b.Box(side * .905f, stern, .078f, .054f, .788f, .842f, Joint);
                b.Box(side * .949f, stern, .033f, .051f, .719f, .797f, enamel);
                b.Box(side * .912f, stern, .067f, .054f, .697f, .738f, Steel);
            }
        }

        // Waymark
        static void GeuWaymarkDetails(Forge b, Finish f)
        {
            // The roll cage carries paired survey cameras on arched wheel guards.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .432f;
                b.Loft(x, Joint, f.Plate.Shade(1.12f), .29f,
                    (.337f, .414f, .071f, .016f), (.419f, .509f, .109f, .021f),
                    (.506f, .578f, .121f, .027f), (.694f, .578f, .121f, .027f),
                    (.815f, .522f, .104f, .052f));
                b.Tube(V(side * .307f, .547f, .466f), V(x, .543f, .466f), .035f, .024f, Steel);
                b.Tube(V(side * .307f, .651f, .354f), V(x, .557f, .484f), .017f, .015f, f.Edge, 6);
                b.Box(x, .618f, .098f, .038f, .597f, .609f, f.Stripe, side * 15);
                b.Box(x, .561f, .098f, .009f, .596f, .61f, f.Badge, side * 15);
                b.Box(x, .818f, .09f, .012f, .482f, .562f, Dark);
                float lens = x - side * .035f;
                b.Tube(V(lens, .522f, .826f), V(lens, .522f, .85f), .041f, .035f, f.Edge, 10, Glass);
                b.Box(x + side * .049f, .831f, .019f, .005f, .513f, .531f, f.Core);
            }
        }

        // Hearth
        static void GeuHearthDetails(Forge b, Finish f)
        {
            // The swept bumper carries a recovery roller between the two chassis hardpoints.
            var bumper = Outline(-.538f,-.05f, .538f,-.05f, .603f,.006f, .575f,.05f,
                0,.211f, -.575f,.05f, -.603f,.006f);
            var lip = Outline(-.307f,-.077f, .307f,-.077f, .567f,-.045f, .638f,.016f,
                .594f,.071f, 0,.237f, -.594f,.071f, -.638f,.016f, -.567f,-.045f);
            b.Hull(bumper, 0, 1, 1, 1, .208f, .396f, Joint, Steel, .035f);
            b.Hull(lip, 0, 1, 1, 1, .166f, .236f, Steel, f.Plate, .08f);
            b.Hull(lip, 0, 1, 1, 1, .367f, .449f, f.Edge, f.Plate, .064f);
            b.Tube(V(-.184f, .298f, 1.247f), V(.184f, .298f, 1.247f), .03f, .03f, Piston, 10);
            for (int side = -1; side <= 1; side += 2)
            {
                float angle = side * 15.64f;
                b.Hull(Chamfer, side * .202f, 1.189f, .047f, .079f, .192f, .408f, Steel, f.Edge, .12f, angle);
                b.Box(side * .222f, 1.265f, .03f, .009f, .25f, .349f, Warning, angle);
                b.Box(side * .404f, 1.099f, .138f, .015f, .25f, .352f, f.Carbon, angle);
                b.Box(side * .384f, 1.12f, .081f, .008f, .285f, .321f, Lamp, angle);
                b.Box(side * .51f, 1.085f, .018f, .008f, .279f, .327f, Hot, angle);
                b.Quad(V(0, .452f, 1.173f), V(.496f * side, .452f, 1.034f),
                    V(.496f * side, .452f, .969f), V(0, .452f, 1.108f), f.Stripe, Vector3.up);
                b.Quad(V(0, .452f, 1.089f), V(.377f * side, .452f, .983f),
                    V(.377f * side, .452f, .965f), V(0, .452f, 1.071f), f.Badge, Vector3.up);
            }
        }

        // Marshline
        static void GeuMarshlineDetails(Forge b, Finish f)
        {
            // Strapped ballast tanks flank the two cargo doors, aft of the gun's sweep.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .643f;
                const float axis = .638f;
                b.Hull(Chamfer, x, -.689f, .137f, .317f, .484f, .572f, Joint, Steel);
                b.Loft(x, f.Plate, f.Edge, 1f, (-1.04f, axis, .054f, .054f),
                    (-1.012f, axis, .118f, .118f), (-.967f, axis, .148f, .148f),
                    (-.439f, axis, .148f, .148f), (-.399f, axis, .116f, .116f),
                    (-.371f, axis, .069f, .069f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = -.692f + end * .23f;
                    b.Tube(V(x, axis, z - .018f), V(x, axis, z + .018f), .16f, .16f, Joint, 16, Steel);
                    b.Box(x + side * .12f, z, .026f, .027f, .702f, .753f, Steel);
                }
                b.Tube(V(x, axis, -.873f), V(x, axis, -.789f), .153f, .153f, f.Stripe, 16);
                b.Tube(V(x, axis, -.772f), V(x, axis, -.761f), .153f, .153f, f.Badge, 16);

                b.Hull(Circle12, x, -.635f, .09f, .063f, .751f, .803f, Joint, Dark);
                b.Hull(Circle12, x, -.635f, .065f, .045f, .799f, .821f, Steel, Warning);
                b.Box(x, -.635f, .047f, .009f, .818f, .835f, Joint, side * 25);
                b.Hull(Chamfer, x, -.375f, .089f, .033f, .59f, .684f, Joint, f.Plate);
                b.Box(x, -.341f, .055f, .006f, .626f, .645f, f.Core);
            }
        }
    }
}
