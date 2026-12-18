using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Reflex
        static void IskurReflexDetails(Forge b, Finish f)
        {
            // Splayed sky trackers keep a wide optical baseline behind the launcher sweep.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 sight = V(side * .31f, .69f, .654f).normalized;
                Vector3 Eye(float depth) => V(side * .453f, .476f, -1.012f) + sight * depth;
                IskurSpar(b, f, V(side * .174f, .329f, -.832f), Eye(-.033f),
                    .117f, .059f, .056f, Vector3.forward);
                Vector3 heel = V(side * .211f, .298f, -1.054f);
                b.Tube(heel, Eye(-.079f), .026f, .019f, Piston);
                b.Tube(heel, Vector3.Lerp(heel, Eye(-.079f), .47f), .052f, .041f, f.Badge, 8, Steel);

                // The lens sits under a swept weather hood behind the fan.
                b.Loft(side * .453f, f.Edge, f.Plate, .47f,
                    (-1.217f, .416f, .044f, .036f), (-1.093f, .469f, .093f, .079f),
                    (-1.018f, .452f, .102f, .066f), (-.938f, .415f, .077f, .034f));
                b.Tube(Eye(-.052f), Eye(.048f), .084f, .082f, f.Plate, 12, f.Carbon);
                b.Tube(Eye(.047f), Eye(.062f), .071f, .065f, Steel, 12, IskurFilter);
                b.Box(side * .453f, -1.108f, .062f, .012f, .534f, .542f, f.Stripe);
            }
        }

        // Glint
        static void IskurGlintDetails(Forge b, Finish f)
        {
            // The two skyward tracking prisms share a baseline across the front axle.
            var prism = IskurFilter;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .556f;
                b.Loft(x, f.Edge, f.Plate, .42f,
                    (.328f, .513f, .056f, .036f), (.587f, .541f, .125f, .079f),
                    (.712f, .541f, .154f, .079f), (.852f, .492f, .186f, .088f),
                    (1.058f, .43f, .124f, .062f), (1.213f, .385f, .063f, .027f));
                b.Box(x, .628f, .096f, .031f, .605f, .624f, f.Stripe, -9 * side);
                b.Tube(V(x + side * .161f, .492f, .852f), V(x + side * .196f, .492f, .852f),
                    .054f, .043f, Steel, 10, f.Badge);

                Vector3 Rim(int i, float size, float lift)
                {
                    Vector2 p = Rectangle[i] * (.5f * size);
                    float t = p.x + p.y;
                    return V(x + side * .162f * (p.x - p.y), .615f - .079f * t + lift, .852f + .193f * t);
                }
                Vector3 crown = V(x, .641f, .852f);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Vector3 a = Rim(i, 1, 0), c = Rim(j, 1, 0);
                    Vector3 u = Rim(i, .779f, .014f), v = Rim(j, .779f, .014f);
                    Vector3 outward = (a + c) * .5f - V(x, .615f, .852f);
                    b.Quad(Rim(i, .88f, -.107f), Rim(j, .88f, -.107f), c, a, f.Badge, outward);
                    b.Quad(a, c, v, u, i < 2 ? Piston : f.Edge, Vector3.up);
                    b.Face(u, v, crown, prism.Shade(i == 0 ? 1.26f : i == 2 ? .55f : .84f), Vector3.up);
                }
            }
        }

        // Divergence
        static void IskurDivergenceDetails(Forge b, Finish f)
        {
            // Four tracking sectors per cheek, splayed clear of both launcher turntables.
            var receiver = Glass;
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * .677f;
                b.Loft(rail, f.Carbon, f.Edge, .42f,
                    (-1.108f, .44f, .087f, .054f), (-.873f, .485f, .139f, .097f),
                    (-.452f, .478f, .115f, .082f), (-.218f, .432f, .064f, .034f));

                Vector3 normal = V(.747f * side, .626f, .15f).normalized;
                Vector3 ArrayPoint(float u, float v, float depth)
                {
                    float t = u + (.202f - .162f * u) * v;
                    return V(side * (.767f + .173f * t - .224f * v), .537f + .278f * v,
                        -.277f - .859f * t - .045f * v) + normal * depth;
                }
                void Tile(float u, float v, float end, float top, float depth, Alloy finish) =>
                    b.Quad(ArrayPoint(u, v, depth), ArrayPoint(end, v, depth),
                        ArrayPoint(end, top, depth), ArrayPoint(u, top, depth), finish, normal);

                Vector3 Corner(int i, float inset, float depth) => ArrayPoint(
                    .5f + Rectangle[i].x * (.5f - inset), .5f + Rectangle[i].y * (.5f - 2 * inset), depth);
                Vector3 Back(int i) => Corner(i, .035f, -.096f);
                b.Quad(Back(0), Back(1), Back(2), Back(3), f.Edge, -normal);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Vector3 a = Corner(i, 0, 0), c = Corner(j, 0, 0);
                    Vector3 outward = ((a + c) * .5f - ArrayPoint(.5f, .5f, 0)).normalized;
                    b.Quad(Back(i), Back(j), c, a, f.Plate.Shade(.77f), outward);
                    b.Quad(a, c, Corner(j, .06f, .021f), Corner(i, .06f, .021f), f.Plate, normal);
                    b.Quad(Corner(i, .06f, .021f), Corner(j, .06f, .021f),
                        Corner(j, .078f, 0), Corner(i, .078f, 0), Steel, normal - outward);
                }
                Tile(.078f, .156f, .922f, .844f, 0, f.Carbon);
                for (int sector = 0; sector < 4; sector++)
                {
                    float u = .089f + .21f * sector;
                    Tile(u, .199f, u + .192f, .801f, .004f, receiver);
                    Tile(u, .36f, u + .192f, .42f, .006f, f.Badge);
                    Tile(u + .029f, .607f, u + .163f, .638f, .007f, f.Core);
                }

                for (int end = 0; end < 2; end++)
                {
                    float station = .154f + end * .678f;
                    Vector3 foot = V(.604f * side, .49f, -.514f - end * .431f);
                    Vector3 socket = ArrayPoint(station, .705f, -.082f);
                    b.Tube(foot, socket, .038f, .029f, Piston, 8);
                    b.Tube(foot, Vector3.Lerp(foot, socket, .63f), .062f, .048f, f.Stripe, 8);
                }

                b.Loft(rail, f.Edge, f.Plate, .42f, (-.212f, .431f, .067f, .039f),
                    (.085f, .475f, .124f, .082f), (.54f, .475f, .124f, .082f),
                    (1.132f, .399f, .063f, .034f));
                b.Box(rail, .269f, .089f, .052f, .54f, .56f, f.Stripe, -17 * side);
                b.Box(rail, .353f, .087f, .011f, .54f, .56f, f.Badge, -17 * side);
                b.Box(rail, 1.131f, .051f, .016f, .378f, .42f, f.Carbon);
                b.Box(rail, 1.147f, .037f, .005f, .395f, .408f, Lamp);
            }
        }

        // Caliper I Airworks
        static void IskurCaliperIAirworksDetails(Forge b, Finish f)
        {
            // A single service reel spans the tank shoulders just forward of the access hatch.
            Vector3 Axle(float x) => V(x, .766f, -.181f);
            var hose = Joint;
            for (int turn = -1; turn <= 1; turn++)
            {
                float x = turn * .09f;
                b.Tube(Axle(x - .045f), Axle(x), .119f, .145f, hose, 16);
                b.Tube(Axle(x), Axle(x + .045f), .145f, .119f, hose, 16);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Hub(float x) => Axle(side * x);
                b.Tube(Hub(.134f), Hub(.155f), .157f, .168f, f.Stripe, 16);
                b.Tube(Hub(.154f), Hub(.187f), .168f, .15f, f.Plate, 16, f.Badge);
                b.Tube(Hub(.186f), Hub(.31f), .086f, .066f, Steel, 12, f.Carbon);
                IskurSpar(b, f, V(side * .397f, .543f, -.226f), Hub(.265f),
                    .075f, .048f, .038f, Vector3.forward);
                b.Tube(Hub(.309f), Hub(.322f), .043f, .031f, f.Edge, 10, f.Core);
            }
            Vector3 socket = V(.09f, .558f, .026f);
            Vector3 feed = V(.09f, .811f, -.094f);
            b.Tube(socket, feed, .03f, .03f, hose, 8);
            b.Tube(socket, Vector3.Lerp(socket, feed, .28f), .052f, .041f, Warning, 10, Joint);
        }

        // Caliper II Airworks
        static void IskurCaliperIIAirworksDetails(Forge b, Finish f)
        {
            // Paired service reels feed the tanks through the open frames between the lift ducts.
            var hose = Joint;
            for (int side = -1; side <= 1; side += 2)
            {
                const float z = -.062f;
                float x = side * .831f;
                Vector3 Hub(float y) => V(x, y, z);
                IskurFork(b, f, V(side * .47f, .452f, -.492f), Hub(.361f),
                    V(side * .431f, .288f, .218f), .106f);
                b.Tube(Hub(.325f), Hub(.394f), .115f, .193f, f.Edge, 16, f.Carbon);
                b.Tube(Hub(.393f), Hub(.421f), .193f, .188f, f.Stripe, 16, Joint);
                for (int i = 0; i < 2; i++)
                {
                    float y = .452f + .063f * i;
                    b.Tube(Hub(y - .032f), Hub(y), .139f, .165f, hose, 16);
                    b.Tube(Hub(y), Hub(y + .032f), .165f, .139f, hose, 16);
                }
                b.Tube(Hub(.546f), Hub(.59f), .2f, .185f, f.Plate, 16);
                b.Tube(Hub(.589f), Hub(.611f), .107f, .089f, Steel, 12, f.Badge);
                b.Tube(Hub(.61f), Hub(.622f), .049f, .034f, f.Edge, 10, f.Core);
                b.Box(x, z + .143f, .055f, .023f, .592f, .592f, f.Stripe);
                b.Box(x, z - .143f, .055f, .023f, .592f, .592f, f.Stripe);

                Vector3 feed = V(side * .528f, .518f, -.207f);
                Vector3 exit = Hub(.515f) + V(0, 0, -.145f);
                b.Tube(feed, exit, .023f, .023f, hose, 8);
                b.Tube(feed, Vector3.Lerp(feed, exit, .3f), .056f, .044f, f.Edge, 10);
                b.Tube(Vector3.Lerp(feed, exit, .25f), Vector3.Lerp(feed, exit, .36f), .047f, .04f, Warning, 10);
            }
        }

        // Caliper III Airworks
        static void IskurCaliperIIIAirworksDetails(Forge b, Finish f)
        {
            // Split hose drum between the service tanks, with separate feeds into the deck.
            Vector3 Axle(float x) => V(x, .825f, -.957f);
            var hose = Joint;
            b.Tube(Axle(-.269f), Axle(.269f), .166f, .166f, f.Carbon, 20);
            b.Tube(Axle(-.023f), Axle(.023f), .216f, .216f, f.Plate, 20);
            b.Tube(Axle(-.009f), Axle(.009f), .218f, .218f, f.Stripe, 20);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Hub(float x) => Axle(side * x);
                for (int turn = 0; turn < 4; turn++)
                {
                    float x = .052f + turn * .057f;
                    b.Tube(Hub(x - .028f), Hub(x), .163f, .191f, hose, 18);
                    b.Tube(Hub(x), Hub(x + .028f), .191f, .163f, hose, 18);
                }

                b.Tube(Hub(.25f), Hub(.266f), .219f, .238f, f.Edge, 20);
                b.Tube(Hub(.265f), Hub(.299f), .238f, .238f, f.Stripe, 20);
                b.Tube(Hub(.298f), Hub(.331f), .239f, .22f, f.Plate, 20, f.Badge);
                b.Tube(Hub(.33f), Hub(.345f), .184f, .17f, Steel, 16, f.Plate);
                b.Tube(Hub(.344f), Hub(.552f), .104f, .084f, Joint, 12, f.Edge);
                for (int mark = 0; mark < 3; mark++)
                {
                    Vector3 radius = Quaternion.AngleAxis(120 * mark + 30, Vector3.right) * Vector3.up;
                    b.Tube(Hub(.347f) + radius * .115f, Hub(.347f) + radius * .16f, .012f, .012f, Warning, 6);
                }

                Vector3 tank = V(side * .495f, .61f, -.69f);
                IskurSpar(b, f, tank, Hub(.471f), .082f, .059f, .052f, side * Vector3.right);
                IskurSpar(b, f, V(tank.x, .578f, -1.053f), Hub(.471f), .061f, .04f, .041f, side * Vector3.right);
                b.Tube(Hub(.526f), Hub(.568f), .094f, .08f, f.Plate, 12, f.Carbon);
                b.Tube(Hub(.567f), Hub(.578f), .052f, .045f, Steel, 10, f.Core);

                Vector3 socket = V(side * .136f, .677f, -.59f);
                Vector3 bend = socket + V(side * .011f, .101f, -.055f);
                Vector3 exit = V(side * .166f, .934f, -.839f);
                b.Tube(exit, bend, .028f, .028f, hose, 10);
                b.Tube(bend + V(0, .009f, -.009f), socket, .028f, .027f, hose, 10);
                b.Tube(socket - Vector3.up * .065f, socket, .054f, .05f, f.Edge, 10, f.Carbon);
                b.Tube(socket - Vector3.up * .009f, Vector3.Lerp(socket, bend, .36f), .039f, .035f, Warning, 10);
                b.Tube(Vector3.Lerp(exit, bend, .46f), Vector3.Lerp(exit, bend, .58f), .032f, .032f, Piston, 10);

                b.Tube(V(tank.x, .555f, -.064f), V(tank.x, .555f, -.03f), .063f, .056f, f.Badge, 10, Glass);
                b.Box(tank.x, -.029f, .035f, .005f, .55f, .564f, Lamp);
            }
        }

        // Prism
        static void IskurPrismDetails(Forge b, Finish f)
        {
            // Triangulate the rangefinder booms and fair the two optical heads into their rear stays.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .924f;
                IskurSpar(b, f, V(s * .337f, .286f, -.632f), V(x, .456f, -.264f),
                    .081f, .044f, .046f);
                b.Loft(x, f.Edge, f.Plate, .69f,
                    (-.475f, .462f, .026f, .034f), (-.304f, .464f, .102f, .118f),
                    (-.127f, .441f, .144f, .141f), (-.052f, .437f, .137f, .131f),
                    (-.027f, .437f, .121f, .121f));
                b.Tube(V(x, .437f, -.037f), V(x, .437f, -.008f), .129f, .122f, f.Conduit, 16, Steel);
                b.Box(x, -.274f, .064f, .019f, .554f, .586f, f.Stripe);
                b.Hull(Pierced, x, -.177f, .046f, .07f, .556f, .594f, f.Edge, Glass);
                b.Box(x, -.201f, .021f, .007f, .593f, .597f, f.Core);
                Vector3 Bearing(float offset) => V(x + s * offset, .435f, -.149f);
                b.Tube(Bearing(.114f), Bearing(.154f), .069f, .06f, f.Carbon, 12, Steel);
                b.Tube(Bearing(.153f), Bearing(.163f), .046f, .037f, f.Edge, 10, f.Plate);
            }
        }

        // Rule of Three
        static void IskurRuleOfThreeDetails(Forge b, Finish f)
        {
            // One swept cooling vane per mortar sleeve on each outboard heat exchanger.
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * .746f;
                b.Loft(rail, f.Carbon, f.Edge, .44f,
                    (-1.132f, .414f, .056f, .034f), (-.908f, .439f, .134f, .086f),
                    (.345f, .434f, .131f, .086f), (.549f, .422f, .059f, .038f));
                IskurSpar(b, f, V(.474f * side, .529f, .793f), V(rail, .467f, .391f),
                    .091f, .061f, .046f);

                for (int i = 0; i < 3; i++)
                {
                    float z = .242f - .421f * i;
                    float crest = .643f + .027f * i;
                    b.Shell(rail, f.Badge, f.Plate, .46f,
                        (.468f, z, .105f, .162f), (.535f, z - .014f, .129f, .187f),
                        (.563f, z - .036f, .126f, .178f), (crest - .022f, z - .115f, .117f, .102f),
                        (crest, z - .128f, .096f, .078f));
                    b.Box(rail, z - .134f, .074f, .032f, crest - .012f, crest + .005f, f.Carbon);
                    b.Box(rail, z - .141f, .049f, .009f, crest + .004f, crest + .009f, f.Core);
                    b.Tube(V(side * .831f, .523f, z), V(side * .889f, .523f, z),
                        .066f, .052f, Steel, 10, f.Stripe);
                }
            }
        }

        // Caliper I
        static void IskurCaliperIDetails(Forge b, Finish f)
        {
            // Canted feedstock drums sit on the aft skids, clear of the tool's full traverse.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 spindle = V(side * .791f, .563f, .24f).normalized;
                Vector3 Drum(float t) => V(side * .405f, .448f, -.558f) + spindle * t;
                b.Hull(Chamfer, side * .408f, -.586f, .083f, .103f, .274f, .454f, f.Edge, Steel);
                b.Tube(Drum(-.006f), Drum(.031f), .145f, .169f, f.Plate, 14, f.Badge);
                for (int turn = 0; turn < 3; turn++)
                {
                    float start = .03f + .054f * turn;
                    b.Tube(Drum(start), Drum(start + .054f), .138f, .12f, f.Conduit, 14);
                }
                b.Tube(Drum(.19f), Drum(.221f), .16f, .176f, f.Stripe, 14);
                b.Tube(Drum(.22f), Drum(.259f), .177f, .153f, f.Plate, 14, f.Plate);
                b.Tube(Drum(.256f), Drum(.272f), .105f, .091f, f.Edge, 12, f.Badge);
                b.Tube(Drum(.27f), Drum(.286f), .052f, .033f, Piston, 6, f.Core);
            }
        }

        // Caliper II
        static void IskurCaliperIIDetails(Forge b, Finish f)
        {
            // Transverse feedstock reels sit between the lift ducts, below the tool's sweep.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Axle(float x) => V(side * x, .443f, -.108f);
                b.Hull(Chamfer, side * .425f, -.108f, .081f, .144f, .304f, .547f, f.Edge, f.Plate);
                b.Tube(Axle(.483f), Axle(.534f), .181f, .21f, f.Plate, 16, f.Edge);
                b.Tube(Axle(.53f), Axle(.772f), .149f, .149f, f.Carbon, 16);
                for (int coil = 0; coil < 4; coil++)
                {
                    float x = .54f + coil * .055f;
                    b.Tube(Axle(x), Axle(x + .048f), .163f, .158f, f.Conduit, 16);
                }
                b.Tube(Axle(.76f), Axle(.792f), .211f, .218f, f.Stripe, 16);
                b.Tube(Axle(.79f), Axle(.833f), .219f, .188f, f.Plate, 16);
                Vector3 guide = V(0, .149f, .109f);
                b.Tube(Axle(.512f) + guide, Axle(.78f) + guide, .013f, .013f, Piston);
                for (int lug = 0; lug < 3; lug++)
                {
                    Vector3 pin = Quaternion.AngleAxis(120 * lug, Vector3.right) * Vector3.up * .143f;
                    b.Tube(Axle(.829f) + pin, Axle(.843f) + pin, .026f, .022f, f.Edge, 6, f.Badge);
                }
                b.Tube(Axle(.83f), Axle(.855f), .106f, .089f, f.Edge, 12, f.Carbon);
                b.Tube(Axle(.851f), Axle(.868f), .052f, .033f, Steel, 6, f.Core);
            }
        }

        // Caliper III
        static void IskurCaliperIIIDetails(Forge b, Finish f)
        {
            // Replaceable canisters between the lift ducts supply the shoulder manifolds.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .776f;
                const float z = -.117f;
                Vector3 Can(float y) => V(x, y, z);
                b.Hull(Chamfer, side * .638f, z, .213f, .126f, .434f, .521f, Joint, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                    IskurSpar(b, f, V(side * .487f, .265f, z + end * .202f),
                        V(x, .37f, z + end * .05f), .065f, .041f, .041f);

                b.Tube(Can(.263f), Can(.341f), .123f, .175f, Joint, 12);
                b.Shell(x, f.Plate.Shade(.87f), f.Plate, 1,
                    (.326f, z, .167f, .167f), (.406f, z, .182f, .182f),
                    (.687f, z, .182f, .182f), (.743f, z, .159f, .159f));
                b.Tube(Can(.387f), Can(.468f), .19f, .19f, f.Edge, 16);
                b.Tube(Can(.403f), Can(.451f), .194f, .194f, f.Stripe, 16);
                b.Tube(Can(.721f), Can(.809f), .169f, .158f, f.Carbon, 16);
                b.Tube(Can(.75f), Can(.778f), .17f, .17f, f.Conduit, 16);

                b.Tube(Can(.782f), Can(.827f), .184f, .197f, f.Edge, 18);
                b.Tube(Can(.823f), Can(.871f), .198f, .17f, f.Plate, 18, f.Stripe);
                b.Tube(Can(.869f), Can(.886f), .134f, .116f, Steel, 18, f.Badge);
                b.Tube(Can(.883f), Can(.896f), .087f, .076f, f.Carbon, 6, f.Conduit);
                b.Tube(Can(.892f), Can(.903f), .039f, .034f, f.Edge, 6, f.Core);
                for (int lockIndex = 0; lockIndex < 3; lockIndex++)
                {
                    float angle = side * (60 + lockIndex * 120);
                    Vector3 latch = Can(0) + Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * .153f;
                    b.Box(latch.x, latch.z, .026f, .033f, .842f, .888f, Warning, angle);
                }

                Vector3 outward = Quaternion.AngleAxis(60 * side, Vector3.up) * Vector3.forward;
                void Gauge(float radius, float width, float depth, float low, float high, Alloy material)
                {
                    Vector3 p = Can(0) + outward * radius;
                    b.Box(p.x, p.z, width, depth, low, high, material, 60 * side);
                }
                Gauge(.171f, .058f, .022f, .464f, .751f, f.Edge);
                Gauge(.192f, .045f, .007f, .48f, .734f, Glass);
                for (int level = 0; level < 5; level++)
                {
                    float y = .495f + level * .048f;
                    Gauge(.2f, .029f, .004f, y, y + .029f, level < 3 ? f.Core : f.Conduit);
                }

                Vector3 outlet = V(x, .658f, -.263f);
                Vector3 bend = V(x, .803f, -.463f);
                Vector3 elbow = V(side * .451f, .829f, -.463f);
                Vector3 inlet = V(elbow.x, .729f, elbow.z);
                b.Tube(outlet, bend, .032f, .032f, f.Conduit, 10);
                b.Tube(outlet, Vector3.Lerp(outlet, bend, .36f), .055f, .048f, Steel, 10);
                b.Tube(bend, elbow, .032f, .032f, f.Conduit, 10);
                b.Tube(inlet, elbow, .07f, .049f, f.Edge, 10, Piston);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 joint = i == 0 ? bend : elbow;
                    b.Tube(joint - Vector3.up * .045f, joint + Vector3.up * .045f, .052f, .048f, Joint, 10, Warning);
                }
                b.Tube(Vector3.Lerp(bend, elbow, .41f), Vector3.Lerp(bend, elbow, .55f), .036f, .036f, Piston, 10);

                b.Box(side * .397f, 1.245f, .062f, .009f, .209f, .265f, f.Edge);
                b.Box(side * .397f, 1.254f, .044f, .004f, .227f, .249f, Lamp);
            }
        }

        // Truss Lancer
        static void IskurTrussLancerDetails(Forge b, Finish f)
        {
            // Low triangular outriggers separate the two optical receivers beneath the slewing lance.
            var lens = IskurFilter;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 hub = At(.858f, .498f, .132f);
                IskurSpar(b, f, At(.576f, .511f, -.992f), hub, .119f, .059f, .061f);
                IskurSpar(b, f, At(.558f, .501f, 1.084f), hub, .104f, .055f, .057f);
                b.Tube(At(.682f, .498f, .132f), hub, .037f, .034f, Piston, 8);
                b.Tube(At(.674f, .498f, .132f), At(.739f, .498f, .132f), .052f, .046f, f.Badge, 8);
                b.Loft(hub.x, f.Edge, f.Plate, .53f,
                    (-.158f, .502f, .042f, .038f), (.061f, .499f, .119f, .083f),
                    (.195f, .496f, .112f, .079f), (.33f, .493f, .043f, .034f));

                Vector3 sight = At(.636f, .583f, .506f).normalized;
                Vector3 Rim(float depth) => hub + sight * depth;
                b.Tube(Rim(.022f), Rim(.103f), .126f, .119f, f.Carbon, 12);
                b.Tube(Rim(.101f), Rim(.118f), .12f, .116f, f.Stripe, 12);
                b.Tube(Rim(.116f), Rim(.138f), .117f, .099f, f.Plate, 12, f.Badge);
                b.Tube(Rim(.137f), Rim(.146f), .087f, .082f, Piston, 12, Glass);
                b.Tube(Rim(.145f), Rim(.159f), .061f, .044f, lens, 12, f.Core);
                Vector3 glint = At(-.052f, .05f, .008f);
                b.Tube(Rim(.145f) + glint, Rim(.151f) + glint, .009f, .008f, Steel, 6, Lamp);
            }
        }

        // Clockwork
        static void IskurClockworkDetails(Forge b, Finish f)
        {
            // Split ceramic guards carry the shield coils above the moving tracks.
            var violet = IskurFilter;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outboard = Vector3.right * side;
                Vector3 axis = V(.8f * side, .6f, 0);
                Vector3 radial = V(-.6f * side, .8f, 0);
                Vector3 Coil(float depth) => V(.857f * side, .394f, .034f) + axis * depth;
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 Wing(float t, float x, float y) =>
                        V(side * Mathf.Lerp(x, .85f + (x - .92f) * .33f, t),
                            Mathf.Lerp(y, .365f + (y - .4f) * .38f, t), .034f + end * .826f * t);
                    void Fold(float x, float y, float u, float h, Alloy skin, Vector3 normal) =>
                        b.Quad(Wing(0, x, y), Wing(1, x, y), Wing(1, u, h), Wing(0, u, h), skin, normal);

                    Fold(.803f, .459f, .874f, .573f, f.Edge, radial);
                    Fold(.874f, .573f, .997f, .469f, f.Plate, axis);
                    Fold(.997f, .469f, 1.007f, .417f, f.Plate.Shade(.84f), outboard);
                    Fold(1.007f, .417f, .973f, .408f, f.Carbon, Vector3.down);
                    Fold(.973f, .408f, .973f, .373f, violet, outboard);
                    Fold(.973f, .373f, .99f, .362f, Piston, Vector3.up);
                    Fold(.99f, .362f, .933f, .269f, f.Edge, outboard);
                    Fold(.933f, .269f, .825f, .252f, Joint, Vector3.down);
                    Fold(.825f, .252f, .803f, .459f, f.Carbon, -outboard);

                    void Band(float t, float w, Alloy paint)
                    {
                        Vector3 Mark(float offset, float x, float y) => Wing(t + offset, x, y) + axis * .002f;
                        b.Quad(Mark(0, .874f, .573f), Mark(.049f, .997f, .469f),
                            Mark(.049f + w, .997f, .469f), Mark(w, .874f, .573f), paint, axis);
                    }
                    Band(.377f, .105f, f.Stripe);
                    Band(.516f, .024f, f.Badge);
                }

                b.Tube(Coil(-.037f), Coil(.125f), .143f, .204f, f.Edge, 20);
                b.Tube(Coil(.123f), Coil(.154f), .205f, .204f, f.Stripe, 20);
                b.Tube(Coil(.153f), Coil(.19f), .211f, .186f, f.Plate, 20, Steel);
                b.Tube(Coil(.188f), Coil(.198f), .173f, .163f, f.Badge, 20, Glass);
                b.Tube(Coil(.197f), Coil(.212f), .132f, .121f, violet, 20, f.Core);
                b.Tube(Coil(.211f), Coil(.237f), .098f, .076f, f.Edge, 16, f.Plate);
                b.Tube(Coil(.236f), Coil(.241f), .044f, .038f, Joint, 12, f.Badge);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 spoke = Quaternion.AngleAxis(i * 60, axis) * radial;
                    b.Tube(Coil(.21f) + spoke * .092f, Coil(.194f) + spoke * .161f,
                        .011f, .018f, i % 3 == 0 ? f.Stripe : Piston, 6);
                }
            }

            Vector3 Shield(float y) => V(0, y, -.73f);
            b.Tube(Shield(.693f), Shield(.709f), .105f, .091f, Steel, 16, violet);
            b.Tube(Shield(.708f), Shield(.726f), .069f, .049f, f.Edge, 12, f.Core);
            for (int i = 0; i < 3; i++)
            {
                Vector3 spoke = Quaternion.AngleAxis(i * 120, Vector3.up) * Vector3.forward;
                b.Tube(Shield(.709f) + spoke * .07f, Shield(.684f) + spoke * .145f, .01f, .018f, f.Plate, 6);
            }
        }

        // Scatterplate
        static void IskurScatterplateDetails(Forge b, Finish f)
        {
            // Three canted reflectors on each fender sit outside the rotating projector's sweep.
            var mirror = IskurFilter;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 normal = V(.72f * side, .694f, 0);
                Vector3 across = V(-.694f * side, .72f, 0);
                Vector3 Rim(float z, float offset, float lift = 0) =>
                    V(.747f * side, .744f, z) + across * offset + normal * lift;
                for (int end = -1; end <= 1; end += 2)
                {
                    float hinge = -.139f + end * .331f;
                    Vector3 foot = V(.456f * side, .478f, end > 0 ? .45f : -.818f);
                    IskurSpar(b, f, foot, Rim(hinge, 0), .074f, .038f, .051f);
                    b.Tube(Rim(hinge, -.124f), Rim(hinge, .124f), .039f, .043f, f.Badge, 10, Piston);
                    IskurSpar(b, f, Rim(-.507f, end * .111f), Rim(.229f, end * .111f),
                        .048f, .035f, .038f, normal);
                }
                for (int panel = -1; panel <= 1; panel++)
                {
                    float z = -.139f + panel * .203f;
                    Vector3 a = Rim(z - .088f, -.11f, -.017f), c = Rim(z - .088f, .11f, -.017f);
                    Vector3 u = Rim(z + .088f, -.11f, .018f), v = Rim(z + .088f, .11f, .018f);
                    b.Quad(a, c, v, u, mirror.Shade(1 + panel * .21f), normal);
                    b.Quad(u, v, c, a, f.Conduit, -normal);
                    b.Tube(u, v, .007f, .007f, f.Core, 6);
                }
            }
        }

        // Beryl Eye
        static void IskurBerylEyeDetails(Spec d, Forge b, Finish f)
        {
            // Fixed stereo rangefinder under the sweeping radar.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .103f;
            float eye = deck + .286f;
            b.Hull(Circle12, 0, -.114f, .115f, .115f, deck + .302f, deck + .405f, f.Edge, f.Plate);
            b.Post(0, -.114f, deck + .404f, deck + .429f, .086f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .49f;
                IskurSpar(b, f, V(s * .071f, deck + .354f, -.114f), V(x, eye, .046f),
                    .084f, .057f, .043f);
                b.Tube(V(s * .218f, deck + .093f, .051f), V(x, eye - .035f, .097f),
                    .035f, .021f, Steel);
                b.Hull(Chamfer, s * .231f, .051f, .052f, .054f, deck + .063f, deck + .129f,
                    f.Edge, f.Plate);
                b.Loft(x, f.Edge, f.Plate, .52f,
                    (-.131f, eye + .009f, .052f, .044f),
                    (-.018f, eye, .118f, .093f),
                    (.146f, eye, .128f, .093f),
                    (.197f, eye, .113f, .078f));
                b.Box(x, .046f, .074f, .021f, eye + .086f, eye + .097f, f.Stripe);
                b.Box(x, .101f, .074f, .006f, eye + .087f, eye + .096f, f.Badge);
                b.Box(x, .194f, .103f, .017f, eye - .056f, eye + .055f, f.Carbon);
                Vector3 Lens(float z) => V(x - s * .031f, eye, z);
                b.Tube(Lens(.205f), Lens(.224f), .058f, .051f, Piston, 12, Glass);
                b.Tube(Lens(.222f), Lens(.233f), .038f, .026f, f.Conduit, 12, f.Core);
                b.Tube(V(x + s * .06f, eye, .207f), V(x + s * .06f, eye, .221f),
                    .023f, .019f, f.Edge, 8, Lamp);
            }
        }

        // Facet
        static void IskurFacetDetails(Forge b, Finish f)
        {
            // The side trunnions carry a diamond field coil around the hexagonal projector.
            var prism = IskurFilter;
            b.Hull(Circle6, 0, 0, .159f, .185f, .742f, .801f, f.Carbon, Steel, .085f, 30);
            b.Hull(Circle6, 0, 0, .144f, .165f, .799f, .842f, f.Stripe, f.Badge, .052f, 30);
            b.Hull(Circle6, 0, 0, .159f, .187f, .839f, .878f, f.Plate, f.Carbon, .095f, 30);
            b.Hull(Circle6, 0, 0, .119f, .143f, .876f, .914f, f.Edge, prism, .173f, 30);
            b.Tube(V(0, .913f, 0), V(0, .921f, 0), .043f, .036f, Steel, 12, f.Core);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 knuckle = V(side * .47f, .852f, 0);
                Vector3 axle = Vector3.right * side;
                IskurFork(b, f, V(side * .298f, .522f, .298f), knuckle,
                    V(side * .298f, .522f, -.319f), .083f, axle);
                b.Tube(V(side * .46f, .306f, 0), knuckle, .042f, .031f, Piston, 8);
                b.Tube(V(side * .46f, .304f, 0), V(side * .466f, .617f, 0), .077f, .057f, f.Edge, 8, f.Stripe);
                b.Tube(knuckle - axle * .073f, knuckle + axle * .061f, .094f, .11f, f.Edge, 12);
                b.Tube(knuckle + axle * .059f, knuckle + axle * .089f, .113f, .083f, f.Plate, 12, f.Badge);
                b.Tube(knuckle + axle * .087f, knuckle + axle * .096f, .059f, .047f, Steel, 10, prism);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 shoe = V(side * .084f, .775f, end * .541f);
                    IskurSpar(b, f, knuckle, shoe, .089f, .047f, .055f);
                    b.Tube(shoe - axle * .039f, shoe + axle * .027f, .047f, .057f, f.Badge, 8, Steel);
                }
            }
            for (int end = -1; end <= 1; end += 2)
                b.Tube(V(-.049f, .775f, end * .541f), V(.049f, .775f, end * .541f), .025f, .025f, f.Core, 8);
        }

        // Caliper I Littoral
        static void IskurCaliperILittoralDetails(Spec d, Forge b, Finish f)
        {
            // The towed sonar cable winds onto a transverse drum behind the service hatch.
            float deck = GroundFrame.For(d.Role, d.Tier, 2).Deck + .062f;
            Vector3 Drum(float x) => V(x, deck + .209f, -.815f);
            b.Tube(Drum(-.403f), Drum(.403f), .081f, .081f, f.Edge, 12, f.Badge);
            b.Tube(Drum(-.222f), Drum(.222f), .119f, .119f, f.Carbon, 16);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * .062f;
                b.Tube(Drum(x - .028f), Drum(x + .027f), .138f, .124f, f.Conduit, 16);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .328f;
                b.Tube(Drum(side * .214f), Drum(side * .247f), .17f, .177f, f.Stripe, 16, Steel);
                b.Shell(x, f.Plate.Shade(.81f), f.Plate, .49f,
                    (deck - .114f, -.662f, .069f, .276f),
                    (deck + .018f, -.672f, .076f, .265f),
                    (deck + .231f, -.802f, .062f, .128f),
                    (deck + .304f, -.823f, .046f, .078f));
                b.Box(x, -.791f, .037f, .017f, deck + .304f, deck + .308f, Warning);
                b.Tube(Drum(side * .399f), Drum(side * .416f), .054f, .031f, Piston, 12, f.Core);
            }
        }

        // Caliper II Littoral
        static void IskurCaliperIILittoralDetails(Spec d, Forge b, Finish f)
        {
            // Swept snorkels flank the service hatch, with paired hydrophones on the forward floats.
            float deck = GroundFrame.For(d.Role, d.Tier, 2).Deck + .062f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .461f;
                b.Hull(Chamfer, x, -.434f, .142f, .369f, deck - .093f, deck + .041f, f.Edge, f.Badge);
                b.Shell(x, f.Plate.Shade(.83f), f.Plate, .48f,
                    (deck + .037f, -.435f, .129f, .339f),
                    (deck + .14f, -.483f, .124f, .262f),
                    (deck + .313f, -.591f, .093f, .125f));
                b.Shell(x, f.Stripe, f.Edge, .48f,
                    (deck + .309f, -.588f, .095f, .13f),
                    (deck + .357f, -.606f, .094f, .12f));
                b.Hull(Chamfer, x, -.606f, .084f, .107f, deck + .355f, deck + .468f, f.Carbon, Steel);
                for (int slat = 0; slat < 2; slat++)
                {
                    float y = deck + .377f + slat * .039f;
                    b.Hull(Chamfer, x, -.606f, .096f, .119f, y, y + .013f, Piston, f.Edge);
                }
                b.Hull(Chamfer, x, -.606f, .112f, .145f, deck + .451f, deck + .502f, f.Edge, f.Plate);
                b.Box(x, -.551f, .064f, .018f, deck + .502f, deck + .505f, Warning);
                IskurSpar(b, f, V(x, deck - .065f, .086f), V(x, deck + .322f, -.48f), .079f, .046f, .028f);

                Vector3 Pickup(float z) => V(side * .878f, deck - .061f, z);
                b.Tube(Pickup(.557f), Pickup(.605f), .104f, .116f, f.Stripe, 16);
                b.Tube(Pickup(.603f), Pickup(.636f), .117f, .106f, f.Plate, 16, f.Edge);
                b.Tube(Pickup(.635f), Pickup(.648f), .087f, .079f, Steel, 16, Glass);
                for (int fin = -1; fin <= 1; fin++)
                {
                    float h = fin == 0 ? .061f : .047f;
                    b.Box(side * .878f + fin * .036f, .65f, .008f, .006f,
                        deck - .061f - h, deck - .061f + h, fin == 0 ? f.Core : Piston);
                }
            }
        }

        // Caliper III Littoral
        static void IskurCaliperIIILittoralDetails(Forge b, Finish f)
        {
            // The stern davit holds a caged dipping sonar clear of the engine vents.
            const float station = -.91f;
            Vector3 Bell(float y) => V(0, y, station);
            b.Shell(0, Glass, f.Badge, 1f,
                (.607f, station, .061f, .061f), (.635f, station, .129f, .129f),
                (.682f, station, .16f, .16f), (.736f, station, .168f, .168f));
            b.Tube(Bell(.599f), Bell(.62f), .063f, .089f, Steel, 16);
            b.Tube(Bell(.688f), Bell(.704f), .165f, .17f, f.Core, 16);
            b.Tube(Bell(.702f), Bell(.727f), .177f, .194f, f.Edge, 16);
            b.Tube(Bell(.726f), Bell(.771f), .195f, .195f, f.Stripe, 16);
            b.Shell(0, f.Plate.Shade(.79f), f.Plate, 1f,
                (.769f, station, .193f, .193f), (.805f, station, .19f, .19f),
                (.881f, station, .147f, .147f), (.911f, station, .098f, .098f));
            for (int rib = 0; rib < 6; rib++)
            {
                Vector3 radial = Quaternion.AngleAxis(60 * rib, Vector3.up) * Vector3.forward;
                Vector3 bend = Bell(.631f) + radial * .141f;
                b.Tube(Bell(.607f) + radial * .059f, bend, .012f, .009f, Steel, 6);
                b.Tube(bend, Bell(.74f) + radial * .19f, .01f, .014f, Piston, 6);
                b.Tube(Bell(.79f) + radial * .188f, Bell(.862f) + radial * .156f, .016f, .008f, f.Edge, 6);
            }
            b.Tube(Bell(.906f), Bell(.934f), .102f, .073f, Warning, 12, Joint);
            b.Tube(Bell(.93f), Bell(1.024f), .044f, .044f, Piston, 12);
            b.Hull(Chamfer, 0, station, .356f, .063f, 1.006f, 1.082f, f.Edge, f.Plate);
            b.Hull(Chamfer, 0, station, .094f, .085f, .986f, 1.111f, f.Carbon, f.Plate);
            b.Box(0, station, .029f, .071f, 1.111f, 1.115f, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                float rail = side * .397f;
                Vector3 Pin(float x) => V(side * x, 1.042f, station);
                b.Hull(Chamfer, rail, -.668f, .055f, .358f, .484f, .591f, f.Edge, f.Plate);
                IskurSpar(b, f, V(rail, .569f, -.401f), Pin(.35f), .057f, .049f, .055f);
                Vector3 foot = V(rail, .58f, -.971f);
                b.Tube(foot, Pin(.35f), .026f, .026f, Piston, 10);
                b.Tube(foot, Vector3.Lerp(foot, Pin(.35f), .56f), .051f, .044f, f.Edge, 10);
                b.Tube(Vector3.Lerp(foot, Pin(.35f), .51f), Vector3.Lerp(foot, Pin(.35f), .59f),
                    .046f, .043f, Warning, 10, Steel);
                b.Tube(Pin(.285f), Pin(.414f), .08f, .091f, Joint, 14);
                b.Tube(Pin(.399f), Pin(.447f), .094f, .077f, f.Plate, 14, f.Badge);
                b.Tube(Pin(.446f), Pin(.462f), .052f, .044f, Steel, 12, f.Stripe);
                b.Box(side * .203f, station, .047f, .016f, 1.082f, 1.086f, Warning, 23 * side);

                float pod = side * .665f;
                Vector3 Receiver(float z) => V(pod, .548f, z);
                b.Tube(Receiver(1.065f), Receiver(1.09f), .084f, .08f, f.Plate, 16, Steel);
                b.Tube(Receiver(1.089f), Receiver(1.103f), .073f, .067f, f.Carbon, 16, Glass);
                for (int fin = -2; fin <= 2; fin++)
                {
                    float h = .052f - fin * fin * .006f;
                    b.Box(pod + .02f * fin, 1.105f, .005f, .005f, .548f - h, .548f + h,
                        fin == 0 ? f.Core : Piston);
                }
            }
        }

        // Pinlight
        static void IskurPinlightDetails(Forge b, Finish f)
        {
            // Swept fins carry a stereo pair above the spray from the forward lift ducts.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .492f;
                Vector3 outward = Vector3.right * side;
                IskurSpar(b, f, V(side * .274f, .255f, -.511f), V(x, .521f, -.679f),
                    .075f, .039f, .038f, outward);
                IskurSpar(b, f, V(side * .274f, .236f, -.686f), V(x, .521f, -.757f),
                    .045f, .028f, .026f, outward);
                b.Tube(V(side * .332f, .252f, -.512f), V(side * .397f, .252f, -.512f),
                    .052f, .036f, f.Edge, 10, Steel);
                b.Loft(x, f.Edge, f.Plate, .47f, (-.871f, .518f, .024f, .019f),
                    (-.762f, .531f, .072f, .056f), (-.674f, .531f, .072f, .056f),
                    (-.634f, .531f, .063f, .047f));
                b.Box(x, -.721f, .054f, .016f, .574f, .59f, f.Stripe, -13 * side);
                b.Loft(x, f.Carbon, f.Badge, .43f, (-.637f, .531f, .064f, .047f),
                    (-.622f, .531f, .061f, .044f), (-.606f, .531f, .057f, .035f));
                b.Box(x, -.605f, .049f, .004f, .511f, .551f, Glass);
                b.Box(x + side * .019f, -.6f, .019f, .002f, .524f, .538f, f.Core);
            }
        }

        // Vane
        static void IskurVaneDetails(Forge b, Finish f)
        {
            // Swept stays brace the forward lift ducts against spray loads at speed.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Heel(float y) => V(side * .481f, y, -.555f);
                Vector3 Rim(float y) => V(side * .843f, y, .144f);
                IskurSpar(b, f, Heel(.246f), Rim(.223f), .101f, .053f, .058f);

                // The trim planes share the rear stay bearings, with the
                // trailing edges well outside the single aft duct.
                Vector3 tip = V(side * .912f, .372f, -.862f);
                IskurSpar(b, f, Heel(.277f), tip, .139f, .046f, .037f);
                b.Tube(Heel(.239f) - Vector3.forward * .057f, tip - Vector3.forward * .024f,
                    .028f, .012f, Joint, 6);

                b.Tube(Heel(.166f), Heel(.319f), .098f, .089f, f.Edge, 12, f.Badge);
                b.Tube(Heel(.318f), Heel(.343f), .068f, .057f, Steel, 10, f.Plate);
                b.Box(side * .481f, -.555f, .039f, .012f, .344f, .344f, f.Stripe, -27 * side);

                Vector3 anchor = V(side * .411f, .235f, -.129f);
                Vector3 joint = Vector3.Lerp(Heel(.246f), Rim(.223f), .785f);
                b.Tube(anchor, joint, .021f, .021f, Piston);
                b.Tube(anchor, Vector3.Lerp(anchor, joint, .46f), .046f, .036f, f.Badge, 8, Steel);
                b.Tube(Rim(.161f), Rim(.274f), .06f, .054f, f.Edge, 10, f.Carbon);
                b.Tube(Rim(.273f), Rim(.285f), .037f, .023f, Piston, 8, f.Core);
            }
        }

        // Foil
        static void IskurFoilDetails(Forge b, Finish f)
        {
            // Canted steering vanes ride on longitudinal hinges aft of both pulse mounts.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .239f;
                b.Loft(x, f.Edge, f.Plate, .52f,
                    (-1.282f, .337f, .049f, .052f), (-1.17f, .387f, .091f, .084f),
                    (-.893f, .416f, .087f, .068f), (-.682f, .401f, .042f, .036f));
                Vector3 Hinge(float z) => V(x + side * .031f, .448f, z);
                b.Tube(Hinge(-1.238f), Hinge(-.83f), .048f, .047f, f.Badge, 10, Piston);
                b.Tube(Hinge(-1.23f), Hinge(-1.249f), .049f, .039f, Steel, 10, f.Core);

                Vector3 normal = V(-side * .239f, .344f, 0).normalized;
                Vector3 Vane(float t, float chord, float face)
                {
                    float z = Mathf.Lerp(-.863f - t * .342f, -1.202f - t * .192f, chord);
                    return V(side * (.258f + t * .344f), .439f + t * .239f, z)
                        + normal * (face * Mathf.Lerp(.038f, .014f, t));
                }
                void Skin(float a, float c, float u, float v, Alloy paint, Vector3 outward) =>
                    b.Quad(Vane(0, a, c), Vane(1, a, c), Vane(1, u, v), Vane(0, u, v), paint, outward);
                Skin(0, -.49f, .137f, 1, f.Edge, Vector3.forward);
                Skin(.137f, 1, .91f, 1, f.Plate, normal);
                Skin(.91f, 1, 1, -.49f, Piston, Vector3.back);
                Skin(1, -.49f, 0, -.49f, f.Plate.Shade(.78f), -normal);
                b.Quad(Vane(1, 0, -.49f), Vane(1, .137f, 1), Vane(1, .91f, 1), Vane(1, 1, -.49f),
                    f.Badge, Vector3.up);
                void Band(float t, float width, Alloy paint)
                {
                    Vector3 Mark(float span, float chord) => Vane(span, chord, 1) + normal * .002f;
                    b.Quad(Mark(t, .137f), Mark(t + width, .137f), Mark(t + width - .094f, .91f),
                        Mark(t - .094f, .91f), paint, normal);
                }
                Band(.664f, .162f, f.Stripe);
                Band(.853f, .039f, f.Badge);
                b.Tube(Vane(.731f, .064f, .21f), Vane(.968f, .064f, .21f), .009f, .006f, f.Core, 6);
            }
        }
    }
}
