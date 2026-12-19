using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void IskurReflexDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 sight = V(side * .31f, .69f, .654f).normalized;
                Vector3 Eye(float depth) => V(side * .453f, .476f, -1.012f) + sight * depth;
                IskurSpar(b, f, V(side * .174f, .329f, -.832f), Eye(-.033f),
                    .117f, .059f, .056f, Vector3.forward);
                Vector3 heel = V(side * .211f, .298f, -1.054f);
                b.Tube(heel, Eye(-.079f), .026f, .019f, Piston);
                b.Tube(heel, Vector3.Lerp(heel, Eye(-.079f), .47f), .052f, .041f, f.Badge, 8, Steel);

                b.Loft(side * .453f, f.Edge, f.Plate, .47f,
                    (-1.217f, .416f, .044f, .036f), (-1.093f, .469f, .093f, .079f),
                    (-1.018f, .452f, .102f, .066f), (-.938f, .415f, .077f, .034f));
                b.Tube(Eye(-.052f), Eye(.048f), .084f, .082f, f.Plate, 12, f.Carbon);
                b.Tube(Eye(.047f), Eye(.062f), .071f, .065f, Steel, 12, IskurFilter);
                b.Box(side * .453f, -1.108f, .062f, .012f, .534f, .542f, f.Stripe);
            }
        }

        static void IskurGlintDetails(Forge b, Finish f)
        {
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

        static void IskurDivergenceDetails(Forge b, Finish f)
        {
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

        static void IskurPrismDetails(Forge b, Finish f)
        {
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

        static void IskurRuleOfThreeDetails(Forge b, Finish f)
        {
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

        static void IskurCaliperIDetails(Forge b, Finish f)
        {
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

        static void IskurCaliperIIDetails(Forge b, Finish f)
        {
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

        static void IskurCaliperIIIDetails(Forge b, Finish f)
        {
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

        static void IskurTrussLancerDetails(Forge b, Finish f)
        {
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

        static void IskurClockworkDetails(Forge b, Finish f)
        {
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

        static void IskurScatterplateDetails(Forge b, Finish f)
        {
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

        static void IskurBerylEyeDetails(Spec d, Forge b, Finish f)
        {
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

        static void IskurFacetDetails(Forge b, Finish f)
        {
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

        static void IskurPinlightDetails(Forge b, Finish f)
        {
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

        static void IskurVaneDetails(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Heel(float y) => V(side * .481f, y, -.555f);
                Vector3 Rim(float y) => V(side * .843f, y, .144f);
                IskurSpar(b, f, Heel(.246f), Rim(.223f), .101f, .053f, .058f);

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

        static void IskurFoilDetails(Forge b, Finish f)
        {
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
