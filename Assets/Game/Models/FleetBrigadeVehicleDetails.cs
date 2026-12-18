using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Wispnet
        static void BrigadeWispnetDetails(Forge b, Finish f)
        {
            // Swept sky receivers hinge outboard of the launcher between the axles.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .515f;
                Vector3 Hub(float span) => V(side * span, .406f, .18f);
                b.Tube(Hub(.283f), Hub(.655f), .103f, .094f, Joint, 10, f.Edge);
                b.Tube(Hub(.654f), Hub(.672f), .067f, .053f, Steel, 8, f.Badge);
                b.Shell(x, f.Plate.Shade(1.62f), f.Stripe, .31f,
                    (.321f, .18f, .088f, .112f), (.55f, .175f, .143f, .179f),
                    (.796f, -.063f, .075f, .095f), (.837f, -.09f, .045f, .045f));

                Vector3 Cell(float u, float v, float lift) =>
                    V(x + u * (.143f - .068f * v), .55f + .246f * v, .354f - .322f * v + lift);
                void Band(float width, float from, float to, float lift, Alloy coat) =>
                    b.Quad(Cell(-width, from, lift), Cell(width, from, lift), Cell(width, to, lift),
                        Cell(-width, to, lift), coat, Vector3.up);
                Band(.81f, .046f, .954f, .002f, f.Edge);
                Band(.714f, .088f, .912f, .004f, f.Carbon);
                for (int row = 0; row < 3; row++)
                    Band(.59f, .145f + row * .236f, .348f + row * .236f, .006f, Glass.Shade(2.35f));
                Band(.41f, .68f, .73f, .008f, f.Core);
            }
        }

        // Stitch
        static void BrigadeStitchDetails(Forge b, Finish f)
        {
            // A split rangefinder bridges the forward wheel wells below the launcher sweep.
            var enamel = f.Plate.Shade(1.61f);
            for (int side = -1; side <= 1; side += 2)
            {
                var brow = Outline(-.337f * side, .04f, -.084f * side, -.131f, .29f * side, -.198f,
                    .355f * side, -.145f, .355f * side, .03f, .195f * side, .115f,
                    -.182f * side, .21f, -.337f * side, .16f);
                b.Hull(brow, .355f * side, .38f, 1, 1, .479f, .568f, f.Carbon, f.Edge, .04f);
                b.Hull(brow, .355f * side, .38f, .98f, .98f, .561f, .634f, f.Plate, enamel, .095f);
                Vector3 Mark(float x, float z) => V(x * side, .636f, z);
                b.Quad(Mark(.072f, .463f), Mark(.321f, .313f), Mark(.383f, .338f), Mark(.072f, .512f), f.Stripe, Vector3.up);
                b.Quad(Mark(.142f, .515f), Mark(.353f, .383f), Mark(.368f, .397f), Mark(.175f, .523f), f.Badge, Vector3.up);

                Vector3 Pin(float x) => V(x * side, .579f, .311f);
                b.Tube(Pin(.636f), Pin(.731f), .081f, .071f, Joint, 10, f.Edge);
                b.Tube(Pin(.73f), Pin(.745f), .052f, .046f, Steel, 8, f.Carbon);
                b.Tube(Pin(.744f), Pin(.752f), .022f, .02f, f.Edge, 6, f.Badge);

                Vector3 eye = V(.59f * side, .773f, .418f);
                Vector3 look = V(.394f * side, .818f, .42f).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, look).normalized;
                Vector3 up = Vector3.Cross(look, right);
                b.Tube(eye - look * .248f, eye - look * .049f, .118f, .157f, enamel, 12);
                b.Tube(eye - look * .053f, eye, .157f, .144f, f.Edge, 12, f.Carbon);
                b.Tube(eye - look * .002f, eye + look * .009f, .127f, .118f, Steel, 12, Glass.Shade(2.3f));
                Vector3 Lens(float u, float v) => eye + look * .011f + right * (u * side) + up * v;
                for (int row = -1; row <= 1; row++)
                {
                    float y = row * .039f;
                    float half = row == 0 ? .066f : .048f;
                    b.Quad(Lens(-half, y - .01f), Lens(half, y - .01f), Lens(half, y + .01f),
                        Lens(-half, y + .01f), row == 0 ? f.Core : f.Conduit, look);
                }
            }
        }

        // Tripwire
        static void BrigadeTripwireDetails(Spec d, Forge b, Finish f)
        {
            var frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
            float deck = frame.Deck + .074f;
            var enamel = f.Plate.Shade(1.55f);

            // The two phased arrays fold out from a common hinge behind the cooling grilles.
            b.Hull(Chamfer, 0, -1.035f, .321f, .094f, deck - .112f, deck + .09f, Joint, enamel);
            b.Tube(V(-.318f, deck + .09f, -1.035f), V(.318f, deck + .09f, -1.035f), .052f, .052f, Steel, 10, f.Edge);
            var profile = Outline(0, 0, .9f, 0, 1, .23f, 1, .77f, .81f, 1, 0, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 origin = V(side * .043f, deck + .19f, -.919f);
                Vector3 span = V(side * .546f, .145f, -.248f);
                Vector3 rise = V(side * .052f, .21f, -.209f);
                Vector3 normal = Vector3.Cross(span, rise).normalized * side;
                Vector3 Point(float u, float v, float depth) => origin + span * u + rise * v + normal * depth;
                Vector3 Rim(int i, float scale, float depth) =>
                    Point(.5f + (profile[i].x - .5f) * scale, .5f + (profile[i].y - .5f) * scale, depth);

                for (int i = 0; i < profile.Length; i++)
                {
                    int j = (i + 1) % profile.Length;
                    Vector3 a = Rim(i, 1, -.026f), c = Rim(j, 1, -.026f);
                    Vector3 edge = (a + c) * .5f - Point(.5f, .5f, -.026f);
                    b.Quad(a, c, Rim(j, .96f, -.069f), Rim(i, .96f, -.069f), i == 2 ? f.Stripe : f.Plate, edge);
                    b.Quad(a, c, Rim(j, .84f, 0), Rim(i, .84f, 0), i == 2 ? f.Stripe : f.Edge, normal);
                }
                void Cover(float scale, float depth, Alloy finish, Vector3 facing)
                {
                    Vector3 Corner(int i) => Rim(i, scale, depth);
                    b.Quad(Corner(0), Corner(1), Corner(2), Corner(5), finish, facing);
                    b.Quad(Corner(5), Corner(2), Corner(3), Corner(4), finish, facing);
                }
                Cover(.96f, -.069f, enamel, -normal);
                Cover(.84f, 0, f.Carbon, normal);
                for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    float u = .123f + col * .252f, v = .15f + row * .358f;
                    float end = u + .236f;
                    float outer = row == 1 && col == 2 ? end - .047f : end;
                    b.Quad(Point(u, v, .002f), Point(end, v, .002f), Point(outer, v + .328f, .002f),
                        Point(u, v + .328f, .002f), (row + col) % 2 == 0 ? Glass.Shade(2.4f) : Glass.Shade(1.85f), normal);
                }
                b.Quad(Point(.18f, .85f, .003f), Point(.32f, .85f, .003f), Point(.32f, .881f, .003f),
                    Point(.18f, .881f, .003f), f.Core, normal);
                b.Quad(Point(.65f, .02f, -.071f), Point(.77f, .02f, -.071f), Point(.58f, .98f, -.071f),
                    Point(.46f, .98f, -.071f), f.Stripe, -normal);
                Vector3 joint = V(side * .192f, deck + .09f, -1.035f);
                b.Tube(joint - Vector3.right * .074f, joint + Vector3.right * .074f, .071f, .071f, Joint, 10, Warning);
                b.Tube(joint, Point(.253f, .455f, -.055f), .055f, .047f, f.Plate, 8);
                b.Tube(Point(.11f, .455f, -.078f), Point(.43f, .455f, -.078f), .029f, .029f, Steel, 8, f.Edge);
                b.Tube(joint, Point(.405f, .455f, -.08f), .019f, .016f, Piston, 6);
            }

            // A fixed optical tracker balances the beam turret on the opposite shoulder.
            float x = -frame.Axle;
            b.Shell(x, f.Plate, enamel, .42f, (deck - .107f, .592f, .154f, .234f),
                (deck + .07f, .616f, .15f, .186f), (deck + .188f, .582f, .111f, .121f));
            b.Hull(Chamfer, x, .577f, .113f, .112f, deck + .176f, deck + .211f, f.Stripe, Joint);
            Vector3 eye = V(x - .016f, deck + .293f, .675f);
            Vector3 look = V(-.212f, .582f, .785f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, look).normalized;
            Vector3 up = Vector3.Cross(look, right);
            b.Tube(eye - look * .174f, eye - look * .024f, .087f, .13f, enamel, 10);
            b.Tube(eye - look * .029f, eye, .131f, .119f, f.Edge, 10, f.Carbon);
            b.Tube(eye, eye + look * .008f, .103f, .099f, Steel, 10, Glass);
            void Lens(float dx, float dy, float radius, Alloy lens)
            {
                Vector3 p = eye + right * dx + up * dy;
                b.Tube(p + look * .006f, p + look * .022f, radius, radius * .96f, Joint, 8, f.Edge);
                b.Tube(p + look * .021f, p + look * .026f, radius * .77f, radius * .66f, Dark, 8, lens);
            }
            Lens(-.034f, .017f, .058f, f.Core);
            Lens(.047f, .035f, .023f, Lamp);
            Lens(.036f, -.041f, .032f, Hot);
        }

        // Threader I Airworks
        static void BrigadeThreaderIAirworksDetails(Spec d, Forge b, Finish f)
        {
            // A raked light bar throws two pools of light past the working boom.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            float level = deck + .406f;
            var enamel = f.Plate.Shade(1.65f);
            b.Hull(Chamfer, 0, -.915f, .229f, .109f, deck - .149f, deck + .038f, Joint, enamel);
            b.Hull(Chamfer, 0, -.972f, .269f, .068f, level - .069f, level + .051f, f.Carbon, f.Badge, .08f);
            b.Box(0, -.972f, .059f, .065f, level + .05f, level + .057f, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .152f;
                b.Shell(x, enamel, f.Edge, .32f,
                    (deck + .021f, -.919f, .05f, .077f), (deck + .099f, -.926f, .042f, .059f),
                    (level - .052f, -.972f, .031f, .045f));
                b.Tube(V(x, deck + .068f, -.88f), V(x, level - .06f, -.922f), .017f, .013f, Piston);
                Vector3 lens = V(x, level - .009f, -.873f);
                Vector3 aim = V(side * .27f, -.19f, 1);
                b.Tube(lens - aim * .051f, lens, .067f, .078f, f.Edge, 12, Joint);
                b.Tube(lens - aim * .001f, lens + aim * .013f, .064f, .057f, Steel, 12, Lamp);
                b.Box(side * .153f, -1.041f, .072f, .006f, level - .033f, level + .005f, Hot);
                for (int mark = 0; mark < 2; mark++)
                    b.Box(side * (.107f + mark * .076f), -.972f, .016f, .059f,
                        level + .053f, level + .053f, f.Carbon, side * 26);
            }
        }

        // Threader II Airworks
        static void BrigadeThreaderIIAirworksDetails(Spec d, Forge b, Finish f)
        {
            // The airlift yoke tips aft to leave the cab and both tool booms clear.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            var enamel = f.Plate.Shade(1.74f);
            Vector3 Pin(float x) => V(x, deck + .451f, -1.158f);
            b.Hull(Chamfer, 0, -1.048f, .279f, .178f, deck - .116f, deck + .053f, Joint, enamel);
            b.Tube(Pin(-.24f), Pin(.24f), .053f, .053f, Piston, 14);
            b.Tube(Pin(-.085f), Pin(.085f), .065f, .065f, f.Carbon, 14);
            b.Chevrons(0, -.989f, deck + .055f, .084f, Warning, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .209f;
                b.Hull(Chamfer, x, -.952f, .067f, .082f, deck + .037f, deck + .117f, Joint, f.Edge);
                b.Shell(x, enamel, f.Stripe, .29f,
                    (deck + .042f, -.949f, .055f, .071f),
                    (deck + .138f, -.973f, .052f, .066f),
                    (deck + .386f, -1.109f, .052f, .066f),
                    (deck + .455f, -1.158f, .058f, .091f),
                    (deck + .514f, -1.158f, .049f, .067f));
                b.Quad(V(x - .031f, deck + .138f, -.905f), V(x + .031f, deck + .138f, -.905f),
                    V(x + .031f, deck + .386f, -1.041f), V(x - .031f, deck + .386f, -1.041f), f.Edge, Vector3.forward);
                b.Tube(Pin(side * .138f), Pin(side * .163f), .074f, .084f, f.Badge, 14);
                b.Tube(Pin(side * .242f), Pin(side * .278f), .078f, .069f, f.Edge, 12, Joint);
                b.Tube(Pin(side * .277f), Pin(side * .289f), .041f, .035f, Steel, 6, f.Badge);
                Vector3 ram = V(x, deck + .223f, -1.165f);
                b.Tube(V(x, deck + .042f, -1.184f), ram, .034f, .031f, Joint, 8, f.Edge);
                b.Tube(ram, V(x, deck + .371f, -1.139f), .017f, .017f, Piston);
                b.Box(x, -1.068f, .043f, .024f, deck + .427f, deck + .48f, f.Carbon);
                b.Box(x, -1.062f, .034f, .023f, deck + .438f, deck + .468f, Lamp);
            }
        }

        // Threader III Airworks
        static void BrigadeThreaderIIIAirworksDetails(Spec d, Forge b, Finish f)
        {
            // Twin recovery drums feed separate tow lines over the rollers on the rear beam.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            const float drum = -1.016f;
            var enamel = f.Plate.Shade(1.56f);
            var cable = new Alloy(.622f, .598f, .515f, metal: .72f, roughness: .43f);
            Vector3 Shaft(float x) => V(x, deck + .258f, drum);
            b.Hull(Chamfer, 0, drum, .278f, .228f, deck - .098f, deck + .043f, Joint, enamel);
            b.Tube(Shaft(-.212f), Shaft(.212f), .139f, .139f, Joint, 16);
            b.Tube(Shaft(-.022f), Shaft(.022f), .197f, .197f, f.Edge, 16);
            b.Tube(Shaft(-.011f), Shaft(.011f), .202f, .202f, f.Carbon, 16);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int turn = 0; turn < 6; turn++)
                {
                    float x = .037f + turn * .028f;
                    b.Tube(Shaft(side * (x - .012f)), Shaft(side * (x + .012f)), .152f, .153f, cable, 16);
                }
                b.Tube(Shaft(side * .19f), Shaft(side * .219f), .202f, .192f, f.Badge, 16, f.Edge);
                b.Tube(Shaft(side * .218f), Shaft(side * .229f), .161f, .149f, Joint, 16, enamel);

                float cheek = side * .25f;
                b.Shell(cheek, enamel, f.Stripe, .34f,
                    (deck + .022f, drum, .031f, .219f), (deck + .075f, drum, .032f, .209f),
                    (deck + .306f, drum, .032f, .113f), (deck + .373f, drum, .027f, .074f));
                b.Tube(Shaft(side * .276f), Shaft(side * .311f), .092f, .086f, f.Edge, 12, Dark);
                b.Tube(Shaft(side * .31f), Shaft(side * .325f), .061f, .052f, Steel, 8, f.Badge);
                b.Tube(Shaft(side * .324f), Shaft(side * .331f), .025f, .024f, Joint, 6);
                b.Hull(Chamfer, cheek, drum, .042f, .071f, deck + .361f, deck + .427f, Joint, enamel);
                b.Box(cheek, drum + .07f, .031f, .006f, deck + .38f, deck + .406f, Lamp);
                b.Box(cheek, drum - .07f, .028f, .006f, deck + .38f, deck + .401f, Hot);

                float line = .121f * side;
                b.Tube(V(line, deck + .348f, -1.14f), V(line, deck + .031f, -1.382f), .014f, .014f, cable);
                for (int end = -1; end <= 1; end += 2)
                {
                    float x = line + end * .072f;
                    b.Hull(Chamfer, x, -1.303f, .019f, .067f, deck - .074f, deck + .114f, enamel, f.Edge);
                }
                b.Tube(V(line - .095f, deck + .068f, -1.298f), V(line + .095f, deck + .068f, -1.298f),
                    .032f, .032f, Piston, 10, f.Edge);
                b.Box(line, -1.366f, .042f, .034f, deck - .106f, deck + .026f, Steel);
                b.Tube(V(line, deck + .062f, -1.358f), V(line, deck + .006f, -1.401f), .022f, .031f, Warning, 8, Joint);
                for (int mark = 0; mark < 3; mark++)
                    b.Box(side * (.45f + .048f * mark), -1.273f, .012f, .069f, deck - .079f, deck - .075f, f.Carbon, side * 26);
            }
        }

        // Shrapnel Kite
        static void BrigadeShrapnelKiteDetails(Forge b, Finish f)
        {
            // Paired snare magazines sit in tapered saddles between the axles.
            for (int side = -1; side <= 1; side += 2)
            {
                float saddle = side * .334f;
                b.Hull(Wedge, saddle, .107f, .143f, .293f, .216f, .372f, f.Plate.Shade(1.32f), Steel);
                for (int cell = 0; cell < 2; cell++)
                {
                    float x = side * (.401f - cell * .02f);
                    float z = -.05f + cell * .228f;
                    b.Tube(V(x, .337f, z), V(x, .497f, z), .102f, .109f, f.Plate.Shade(1.35f));
                    b.Tube(V(x, .407f, z), V(x, .454f, z), .108f, .11f, f.Stripe);
                    b.Tube(V(x, .49f, z), V(x, .526f, z), .113f, .09f, f.Edge, 12, f.Carbon);
                    b.Box(x, z, .071f, .018f, .522f, .538f, f.Badge, side * 31);
                }
                b.Box(saddle, .319f, .038f, .014f, .357f, .377f, f.Core);
            }
        }

        // Dogleg
        static void BrigadeDoglegDetails(Forge b, Finish f)
        {
            // Retracted leveling jacks brace the siege chassis just outside the track skirts.
            var enamel = f.Plate.Shade(1.58f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .766f;
                const float z = .546f;
                Vector3 Jack(float y) => V(x, y, z);
                b.Hull(Chamfer, x, z, .121f, .179f, .075f, .123f, f.Carbon, Steel);
                b.Hull(Chamfer, x, z, .114f, .165f, .119f, .167f, f.Edge, f.Plate, .39f);
                b.Tube(Jack(.16f), Jack(.301f), .055f, .055f, Piston, 10);
                b.Tube(Jack(.274f), Jack(.315f), .081f, .09f, Warning, 10);
                b.Tube(Jack(.311f), Jack(.467f), .085f, .107f, Joint, 10);

                var arm = Outline(-.267f * side, -.257f, -.104f * side, -.316f, .252f * side, .05f,
                    .271f * side, .21f, .156f * side, .282f, -.059f * side, .179f, -.247f * side, -.076f);
                b.Hull(arm, side * .604f, .41f, 1, 1, .368f, .468f, f.Carbon, f.Edge, .06f);
                b.Hull(arm, side * .604f, .41f, .97f, .97f, .452f, .583f, f.Plate, enamel, .115f);
                Vector3 Paint(float u, float v) => V(side * u, .586f, v);
                b.Quad(Paint(.418f, .344f), Paint(.565f, .37f), Paint(.655f, .46f), Paint(.508f, .434f), f.Stripe, Vector3.up);
                b.Quad(Paint(.565f, .37f), Paint(.55f, .205f), Paint(.64f, .295f), Paint(.655f, .46f), f.Stripe, Vector3.up);

                Vector3 hinge = V(side * .531f, .44f, .914f);
                Vector3 tie = V(side * .759f, .481f, .6f);
                b.Tube(hinge - Vector3.right * .086f, hinge + Vector3.right * .086f, .066f, .066f, Joint, 8, f.Edge);
                b.Tube(hinge, tie, .026f, .026f, Piston);
                b.Tube(hinge, Vector3.Lerp(hinge, tie, .53f), .054f, .046f, enamel, 8, f.Badge);
                b.Tube(Jack(.42f), Jack(.602f), .119f, .126f, f.Edge, 10, Joint);
                b.Tube(Jack(.6f), Jack(.631f), .094f, .081f, Steel, 6, f.Carbon);
                b.Box(x, z, .046f, .011f, .63f, .637f, f.Core);
            }
        }

        // Threader I
        static void BrigadeThreaderIDetails(Spec d, Forge b, Finish f)
        {
            // A single feed reel sits between the rear wheel arches, behind the operator.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            const float drum = -.954f;
            float axle = deck + .23f;
            Vector3 Spindle(float x) => V(x, axle, drum);
            var copper = new Alloy(.887f, .385f, .153f, metal: .52f, roughness: .33f);
            b.Hull(Chamfer, 0, -.937f, .282f, .173f, deck - .104f, deck + .016f, Joint, f.Plate);
            b.Tube(Spindle(-.177f), Spindle(.177f), .139f, .139f, f.Conduit, 16);
            for (int turn = -2; turn <= 2; turn++)
            {
                float x = turn * .069f;
                b.Tube(Spindle(x - .03f), Spindle(x + .03f), .157f, .153f, copper, 16, f.Conduit);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .242f;
                b.Tube(Spindle(side * .17f), Spindle(side * .205f), .201f, .19f, f.Badge, 16, f.Edge);
                b.Shell(x, f.Plate.Shade(1.5f), Steel, .42f,
                    (deck + .009f, -.93f, .039f, .149f), (axle, drum, .034f, .081f),
                    (axle + .074f, drum, .031f, .049f));
                b.Box(x, drum, .022f, .038f, axle + .072f, axle + .084f, f.Stripe);
                b.Tube(Spindle(side * .201f), Spindle(side * .292f), .069f, .061f, Steel, 8, Joint);
                b.Tube(Spindle(side * .291f), Spindle(side * .303f), .032f, .025f, f.Edge, 8, f.Core);
            }
            Vector3 guide = V(.069f, deck + .115f, -.711f);
            b.Tube(Spindle(.069f) + V(0, .069f, .139f), guide, .015f, .015f, copper);
            b.Tube(guide - Vector3.up * .081f, guide, .048f, .036f, Steel, 8, Dark);
        }

        // Threader II
        static void BrigadeThreaderIIDetails(Spec d, Forge b, Finish f)
        {
            // Two upright wire reels feed the booms through guides beside the cab.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .074f;
            const float stern = -.958f;
            var copper = new Alloy(.874f, .376f, .136f, metal: .57f, roughness: .35f);
            b.Hull(Chamfer, 0, stern, .437f, .222f, deck - .118f, deck + .076f, Joint, f.Plate.Shade(1.6f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .211f;
                Vector3 Reel(float h) => V(x, deck + h, stern);
                b.Tube(Reel(.072f), Reel(.121f), .173f, .189f, Steel, 16, f.Edge);
                b.Tube(Reel(.12f), Reel(.397f), .142f, .142f, f.Conduit, 16);
                for (int turn = 0; turn < 4; turn++)
                {
                    float rise = .127f + turn * .068f;
                    b.Tube(Reel(rise), Reel(rise + .057f), .155f, .152f, copper, 16);
                }
                b.Tube(Reel(.393f), Reel(.432f), .191f, .181f, f.Badge, 16, f.Edge);
                b.Tube(Reel(.431f), Reel(.462f), .155f, .141f, Steel, 16, f.Plate.Shade(1.5f));
                b.Tube(Reel(.46f), Reel(.493f), .079f, .066f, Joint, 8, f.Badge);
                b.Tube(Reel(.49f), Reel(.502f), .037f, .034f, f.Carbon, 8, f.Core);
                for (int lug = -1; lug <= 1; lug += 2)
                    b.Box(x + lug * .105f, stern, .026f, .035f, deck + .458f, deck + .474f, f.Stripe);

                Vector3 guide = V(side * .247f, deck + .124f, -.592f);
                b.Tube(guide - V(0, .095f, 0), guide, .052f, .04f, Steel, 8, Joint);
                b.Tube(Reel(.36f) + V(side * .138f, 0, .052f), guide, .019f, .019f, copper, 8);
            }
        }

        // Threader III
        static void BrigadeThreaderIIIDetails(Spec d, Forge b, Finish f)
        {
            // A divided feed reel on the counterweights supplies one strand to each boom.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .074f;
            float axle = deck + .406f;
            const float drum = -1.07f;
            Vector3 Spindle(float x) => V(x, axle, drum);
            var copper = new Alloy(.823f, .332f, .127f, metal: .55f, roughness: .34f);
            b.Tube(Spindle(-.325f), Spindle(.325f), .193f, .193f, f.Carbon, 20);
            b.Hull(Chamfer, 0, -.755f, .275f, .058f, deck - .025f, deck + .14f, Joint, f.Plate);
            for (int lane = -1; lane <= 1; lane++)
            {
                float x = lane * .22f;
                for (int turn = -2; turn <= 2; turn++)
                {
                    float at = x + turn * .04f;
                    b.Tube(Spindle(at - .017f), Spindle(at + .017f), .207f, .207f,
                        turn == 0 ? copper.Shade(1.32f) : copper, 20, f.Conduit);
                }
                b.Tube(V(x, axle + .068f, drum + .19f), V(x, deck + .144f, -.762f), .017f, .017f, copper, 8);
                b.Tube(V(x, deck + .128f, -.758f), V(x, deck + .182f, -.771f), .044f, .039f, Steel, 10, Dark);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Hub(float offset) => Spindle(s * offset);
                b.Tube(Hub(.1f), Hub(.12f), .231f, .231f, Piston, 20, Steel);
                b.Tube(Hub(.319f), Hub(.356f), .268f, .264f, f.Badge, 20, f.Edge);
                b.Tube(Hub(.355f), Hub(.368f), .222f, .205f, Steel, 20, f.Plate);
                b.Tube(Hub(.365f), Hub(.481f), .101f, .101f, Joint, 12, Warning);
                float x = s * .443f;
                b.Shell(x, f.Plate.Shade(1.52f), f.Edge, .36f,
                    (deck + .104f, -1.162f, .071f, .103f),
                    (deck + .173f, -1.153f, .069f, .108f),
                    (axle, drum, .061f, .092f),
                    (axle + .105f, drum, .05f, .064f));
                b.Hull(Chamfer, x, drum, .044f, .055f, axle + .101f, axle + .114f, Joint, f.Stripe);
                b.Tube(Hub(.478f), Hub(.519f), .113f, .099f, Warning, 12, Joint);
                b.Tube(Hub(.518f), Hub(.539f), .068f, .06f, Steel, 10, f.Carbon);
                b.Tube(Hub(.537f), Hub(.546f), .029f, .026f, f.Edge, 8, f.Core);
                Vector3 foot = V(s * .532f, deck + .128f, -.781f);
                Vector3 pin = Hub(.497f) + V(0, -.035f, .075f);
                b.Box(foot.x, foot.z, .022f, .049f, deck + .105f, deck + .153f, Joint);
                b.Tube(foot, pin, .016f, .016f, Piston);
                b.Tube(foot, Vector3.Lerp(foot, pin, .54f), .023f, .024f, f.Edge, 8, Steel);

                float angle = s * 8;
                Vector3 blade = V(s * .422f, 0, 1.412f);
                Quaternion yaw = Quaternion.Euler(0, angle, 0);
                Vector3 Lip(float u, float y, float z) => blade + yaw * V(s * u, y, z);
                b.Hull(Chamfer, blade.x, blade.z, .419f, .063f, .058f, .135f, Joint, Piston, .12f, angle);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 tooth = Lip(-.273f + .182f * i, 0, .056f);
                    b.Hull(Chamfer, tooth.x, tooth.z, .043f, .047f, .042f, .123f, Steel, f.Edge, .38f, angle);
                    float u = -.239f + .12f * i;
                    b.Quad(Lip(u, .169f, .049f), Lip(u + .055f, .169f, .049f),
                        Lip(u + .117f, .303f, .05f), Lip(u + .062f, .303f, .05f), f.Badge, Vector3.forward);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 rib = Lip(end * .31f, 0, .046f);
                    b.Hull(Chamfer, rib.x, rib.z, .028f, .024f, .122f, .378f, f.Plate, f.Stripe, .32f, angle);
                }
            }
        }

        // Ghost Ram
        static void BrigadeGhostRamDetails(Forge b, Finish f)
        {
            // The warning optics sit under two hinged brows over the front idlers.
            var enamel = f.Plate.Shade(1.57f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .535f;
                b.Loft(x, f.Carbon, Joint, .32f,
                    (.671f, .532f, .124f, .061f), (.938f, .541f, .219f, .107f),
                    (1.242f, .502f, .202f, .096f), (1.365f, .495f, .157f, .083f));
                b.Loft(x, f.Plate, enamel, .33f,
                    (.571f, .604f, .095f, .024f), (.932f, .653f, .249f, .078f),
                    (1.312f, .575f, .202f, .042f), (1.409f, .559f, .132f, .014f));
                Vector3 Paint(float u, float z) => V(x + side * u, .734f - .3f * (z - .932f), z);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float wing = .151f * edge;
                    b.Quad(Paint(wing, .974f), Paint(0, 1.081f), Paint(0, 1.179f),
                        Paint(wing, 1.072f), f.Stripe, Vector3.up);
                    b.Quad(Paint(wing, 1.104f), Paint(0, 1.211f), Paint(0, 1.24f),
                        Paint(wing, 1.133f), f.Badge, Vector3.up);
                }

                Vector3 Pin(float radius) => V(x + side * radius, .544f, .94f);
                b.Tube(Pin(.129f), Pin(.246f), .103f, .091f, Joint, 12, f.Edge);
                b.Tube(Pin(.245f), Pin(.26f), .073f, .061f, Steel, 10, f.Carbon);
                b.Tube(Pin(.259f), Pin(.269f), .032f, .029f, f.Edge, 6, f.Badge);

                b.Box(x, 1.364f, .138f, .01f, .441f, .546f, Glass);
                Vector3 Lens(float z) => V(x - side * .068f, .493f, z);
                b.Tube(Lens(1.369f), Lens(1.389f), .055f, .046f, f.Edge, 10, Joint);
                b.Tube(Lens(1.388f), Lens(1.395f), .034f, .027f, Glass, 10, f.Core);
                b.Box(x + side * .055f, 1.376f, .057f, .004f, .497f, .514f, Hot);
                b.Box(x + side * .034f, 1.376f, .036f, .004f, .47f, .481f, f.Core);
            }

            // Forward-swept guards carry the lateral intercept sensors above the tracks.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .787f;
                b.Hull(Wedge, x, .32f, .183f, .469f, .362f, .567f, f.Plate, enamel, .12f, 18 * s);
                b.Hull(Wedge, x, .32f, .164f, .45f, .457f, .491f, f.Edge, Joint, .14f, 18 * s);
                b.Hull(Chamfer, x, .32f, .101f, .197f, .56f, .588f, Joint, f.Carbon, .13f, 18 * s);
                for (int j = -1; j <= 1; j++)
                    b.Box(x + .033f * s * j, .32f + .098f * j, .083f, .031f, .58f, .597f, j == 1 ? f.Badge : Steel, 18 * s);
            }
        }

        // Raker
        static void BrigadeRakerDetails(Spec d, Forge b, Finish f)
        {
            // Swept wing cases shield the opening rams above all three pairs of drop doors.
            var frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
            float deck = frame.Deck + .074f;
            var enamel = f.Plate.Shade(1.52f);
            for (int side = -1; side <= 1; side += 2)
            {
                float X(float offset) => side * (frame.Axle + offset);
                var wing = Outline(-side, -.76f, .42f * side, -1, side, -.73f, .72f * side, .36f,
                    -.16f * side, 1, -.73f * side, .84f, -side, .49f);
                for (int bay = -1; bay <= 1; ++bay)
                {
                    float z = .793f * bay;
                    float crest = deck + .22f - .016f * bay;
                    Vector3 Ram(float x, float along) => V(X(x), deck + .064f, z + along);
                    b.Hull(Chamfer, X(.256f), z - .209f, .088f, .052f, deck + .016f, deck + .122f, Joint, Steel);
                    b.Tube(Ram(.313f, -.213f), Ram(.313f, .137f), .021f, .021f, Piston);
                    b.Tube(Ram(.313f, -.202f), Ram(.313f, -.025f), .042f, .038f, f.Plate, 8, f.Edge);
                    b.Tube(Ram(.174f, .136f), Ram(.357f, .136f), .071f, .063f, Joint, 10, f.Edge);
                    b.Tube(Ram(.355f, .136f), Ram(.37f, .136f), .046f, .04f, Steel, 10, f.Carbon);
                    b.Tube(Ram(.369f, .136f), Ram(.376f, .136f), .021f, .018f, f.Edge, 6, f.Badge);

                    b.Hull(wing, X(.258f), z, .138f, .345f, deck + .098f, deck + .132f, f.Edge, Joint, .085f);
                    b.Hull(wing, X(.258f), z, .134f, .337f, deck + .122f, crest, f.Plate, enamel, .21f);
                    Vector3 Paint(float u, float v) => V(X(.258f + u * .134f), crest + .002f, z + v * .337f);
                    b.Quad(Paint(-.64f, -.11f), Paint(-.15f, .43f), Paint(-.15f, .66f), Paint(-.64f, .12f), f.Stripe, Vector3.up);
                    b.Quad(Paint(-.15f, .43f), Paint(.54f, -.17f), Paint(.54f, .06f), Paint(-.15f, .66f), f.Badge, Vector3.up);
                    b.Hull(Chamfer, X(.272f), z - .149f, .06f, .041f, crest - .006f, crest + .013f, Steel, f.Carbon);
                    b.Box(X(.272f), z - .162f, .036f, .009f, crest + .012f, crest + .017f, f.Core);
                }
            }
        }

        // False Flag
        static void BrigadeFalseFlagDetails(Spec d, Forge b, Finish f)
        {
            // Each corner mast carries one angled reflector for a separate false contact.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 socket = V(side * .459f, deck + .405f, end * .462f);
                Vector3 aim = V(side * .684f, .62f, end * .39f).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, aim).normalized;
                Vector3 rise = Vector3.Cross(aim, across);
                Vector3 At(float depth) => socket + aim * depth;
                b.Tube(socket, At(.132f), .064f, .073f, Steel, 8, Joint);
                b.Tube(At(.117f), At(.224f), .076f, .142f, f.Plate.Shade(1.65f), 14);
                b.Tube(At(.222f), At(.25f), .143f, .136f, f.Edge, 14, f.Badge);
                b.Tube(At(.249f), At(.262f), .119f, .113f, f.Carbon, 14, Glass.Shade(1.9f));

                Vector3 Mirror(float x, float y) => At(.264f) + across * x + rise * y;
                for (int half = -1; half <= 1; half += 2)
                    b.Quad(Mirror(half * .097f, half * .025f), Mirror(half * .062f, half * .073f),
                        Mirror(-half * .052f, half * .073f), Mirror(-half * .087f, half * .025f),
                        half > 0 ? f.Stripe : f.Edge, aim);
                b.Quad(Mirror(-.056f, -.011f), Mirror(.056f, -.011f),
                    Mirror(.056f, .011f), Mirror(-.056f, .011f), f.Core, aim);
            }
        }

        // Raster
        static void BrigadeRasterDetails(Spec d, Forge b, Finish f)
        {
            // Swept receiver panels sit on a braced collar below the rotating array.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .113f;
            Vector3 Mast(float h) => V(0, deck + h, -.156f);
            b.Tube(Mast(.371f), Mast(.524f), .119f, .16f, Steel, 12, f.Edge);
            b.Tube(Mast(.52f), Mast(.562f), .145f, .116f, f.Edge, 12, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .342f;
                var wing = Outline(-side * .248f, .083f, side * .133f, -.375f,
                    side * .201f, -.375f, side * .256f, -.262f, side * .256f, -.075f,
                    -side * .001f, .224f, -side * .076f, .254f, -side * .192f, .254f, -side * .248f, .21f);
                b.Hull(wing, x, -.17f, .97f, .97f, deck + .381f, deck + .43f, Joint, f.Edge, .025f);
                b.Hull(wing, x, -.17f, 1, 1, deck + .426f, deck + .516f, Glass.Shade(1.7f), Joint, 0);
                b.Hull(wing, x, -.17f, 1.04f, 1.04f, deck + .509f, deck + .535f, f.Edge, f.Badge, .035f);
                b.Hull(wing, x, -.17f, 1, 1, deck + .532f, deck + .602f, f.Plate, f.Plate.Shade(1.58f), .119f);

                Vector3 Mark(float u, float z) => V(side * u, deck + .604f, z);
                b.Quad(Mark(.215f, -.166f), Mark(.397f, -.065f), Mark(.454f, -.131f),
                    Mark(.272f, -.232f), f.Stripe, Vector3.up);
                b.Quad(Mark(.288f, -.251f), Mark(.47f, -.15f), Mark(.485f, -.168f),
                    Mark(.303f, -.269f), f.Badge, Vector3.up);
                for (int i = 0; i < 3; i++)
                    b.Box(side * .6f, -.288f - .05f * i, .006f, .014f, deck + .434f, deck + .502f, Steel);
                b.Box(side * .208f, .085f, .048f, .006f, deck + .458f, deck + .479f, f.Core);

                Vector3 foot = V(side * .161f, deck + .104f, -.019f);
                Vector3 lug = V(side * .334f, deck + .403f, -.051f);
                b.Tube(foot, lug, .025f, .025f, Piston);
                b.Tube(foot, Vector3.Lerp(foot, lug, .56f), .048f, .042f, f.Plate, 8, f.Edge);
                Vector3 pin = Vector3.right * (side * .044f);
                b.Tube(foot - pin, foot + pin, .052f, .052f, Joint, 8, f.Badge);
            }
        }

        // Silkdome
        static void BrigadeSilkdomeDetails(Spec d, Forge b, Finish f)
        {
            // Two arched field coils couple the corner emitters outside the scanner's sweep.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .074f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Hub(float x) => V(side * x, deck + .639f, 0);
                b.Tube(Hub(.636f), Hub(.857f), .104f, .112f, f.Plate.Shade(1.55f), 12, f.Edge);
                b.Tube(Hub(.854f), Hub(.876f), .102f, .091f, f.Edge, 12, f.Carbon);
                b.Tube(Hub(.875f), Hub(.882f), .067f, .064f, Steel, 12, f.Core);
                b.Tube(Hub(.881f), Hub(.893f), .046f, .039f, Joint, 8, f.Badge);
                for (int end = -1; end <= 1; end += 2)
                {
                    DriveBlade(b, f, side,
                        (end * .556f, .677f, deck + .389f, .069f, .094f),
                        (end * .388f, .704f, deck + .584f, .101f, .172f),
                        (end * .192f, .738f, deck + .698f, .115f, .159f),
                        (end * .055f, .750f, deck + .713f, .078f, .136f));
                    Vector3 socket = V(side * .676f, deck + .363f, end * .377f);
                    Vector3 lug = Hub(.749f) + V(0, -.05f, end * .045f);
                    b.Tube(socket, lug, .016f, .016f, Piston);
                    b.Tube(socket, Vector3.Lerp(socket, lug, .47f), .037f, .032f, f.Edge, 8, Joint);
                    for (int wing = -1; wing <= 1; wing += 2)
                        b.Box(side * .677f + wing * .035f, end * .666f, .008f, .035f,
                            deck + .394f, deck + .404f, f.Badge, -end * wing * 50);
                }
            }
        }

        // Threader I Littoral
        static void BrigadeThreaderILittoralDetails(Forge b, Finish f)
        {
            // A single mooring winch sits between the aft drive covers, behind the boom's sweep.
            Vector3 Drum(float x) => V(x, .726f, -.956f);
            b.Tube(Drum(-.16f), Drum(.16f), .149f, .149f, f.Conduit, 16);
            for (int turn = -2; turn <= 2; ++turn)
            {
                float x = turn * .061f;
                b.Tube(Drum(x - .025f), Drum(x + .025f), .158f, .158f, f.Conduit.Shade(1.56f), 16);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(Drum(side * .154f), Drum(side * .181f), .216f, .216f, f.Badge, 16, f.Edge);
                b.Tube(Drum(side * .18f), Drum(side * .204f), .184f, .137f, Steel, 16, Joint);
                b.Shell(side * .254f, f.Plate.Shade(1.4f), f.Edge, .42f,
                    (.354f, -.937f, .064f, .165f), (.505f, -.937f, .064f, .165f),
                    (.754f, -.956f, .043f, .072f));
                b.Tube(V(side * .343f, .467f, -.646f), Drum(side * .27f), .034f, .022f, f.Edge, 6);
                b.Tube(Drum(side * .199f), Drum(side * .322f), .098f, .092f, f.Plate, 12, f.Edge);
                b.Tube(Drum(side * .32f), Drum(side * .343f), .061f, .044f, Joint, 8, Hot);
            }
        }

        // Threader II Littoral
        static void BrigadeThreaderIILittoralDetails(Spec d, Forge b, Finish f)
        {
            // A folding A-frame stows the sounding bell just inboard of the stern roller.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .074f;
            const float aft = -.922f;
            Vector3 Bell(float rise) => V(0, deck + rise, aft);
            Vector3 Hub(float x) => Bell(.555f) + V(x, 0, .071f);
            b.Shell(0, f.Carbon, f.Plate, .91f,
                (deck + .035f, aft, .055f, .055f), (deck + .079f, aft, .126f, .126f),
                (deck + .151f, aft, .16f, .16f), (deck + .228f, aft, .16f, .16f));
            b.Tube(Bell(.17f), Bell(.23f), .167f, .167f, Glass, 16);
            b.Tube(Bell(.228f), Bell(.264f), .172f, .167f, f.Badge, 16);
            b.Tube(Bell(.263f), Bell(.343f), .161f, .088f, f.Edge, 16, Steel);
            b.Tube(Bell(.34f), Bell(.38f), .065f, .054f, Joint, 10, Warning);
            b.Tube(Bell(.378f), Bell(.556f), .017f, .017f, Piston);
            b.Tube(Hub(-.091f), Hub(.091f), .074f, .074f, f.Conduit.Shade(1.4f), 16);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = V(side * .686f, .644f, -.653f);
                Vector3 head = Hub(side * .173f);
                Vector3 Rise(float t) => Vector3.Lerp(foot, head, t);
                b.Hull(Chamfer, foot.x, foot.z, .112f, .116f, .499f, .655f, Joint, f.Edge);
                b.Tube(foot - V(side * .09f, 0, 0), foot + V(side * .12f, 0, 0), .078f, .078f, Steel, 12, Warning);
                b.Tube(foot, head, .084f, .061f, f.Plate.Shade(1.65f), 6);
                b.Tube(Rise(.14f), Rise(.31f), .086f, .082f, f.Stripe, 6);
                b.Tube(Rise(.36f), Rise(.398f), .081f, .08f, f.Badge, 6);
                Vector3 heel = V(.667f * side, .451f, -1.076f);
                b.Tube(heel, Rise(.61f), .026f, .023f, Piston);
                b.Tube(heel, Vector3.Lerp(heel, Rise(.61f), .55f), .048f, .043f, Joint, 8, Warning);
                b.Tube(Hub(.085f * side), Hub(.119f * side), .11f, .105f, f.Badge, 16, f.Edge);
                b.Tube(Hub(.115f * side), Hub(.236f * side), .083f, .08f, Steel, 12, Joint);
                b.Tube(Hub(.232f * side), Hub(.255f * side), .048f, .04f, f.Edge, 8, Piston);
                b.Tube(head + V(0, 0, .068f), head + V(0, 0, .095f), .042f, .034f, Joint, 8, Lamp);
            }
        }

        // Threader III Littoral
        static void BrigadeThreaderIIILittoralDetails(Spec d, Forge b, Finish f)
        {
            // Twin stern winches feed the pier spreader behind the three independent work arms.
            float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .074f;
            const float fall = -.009f;
            b.Hull(Chamfer, 0, fall, .516f, .038f, deck + .404f, deck + .49f, Warning, f.Badge);
            b.Box(0, fall, .386f, .042f, deck + .396f, deck + .414f, Steel);
            b.Box(0, fall + .039f, .383f, .004f, deck + .421f, deck + .472f, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .466f;
                Vector3 drum = V(x, deck + .249f, -.604f);
                Vector3 pulley = V(x, deck + .925f, -.096f);
                Vector3 axle = Vector3.right * side;
                b.Hull(Chamfer, x, drum.z, .184f, .189f, deck - .092f, deck + .047f, Joint, f.Plate);
                b.Tube(drum - axle * .114f, drum + axle * .114f, .132f, .132f, f.Conduit.Shade(1.22f), 16);
                for (int i = -2; i <= 2; ++i)
                {
                    Vector3 winding = drum + axle * (.04f * i);
                    b.Tube(winding - axle * .013f, winding + axle * .013f, .137f, .137f, Steel, 16);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 outboard = axle * end;
                    float support = x + outboard.x * .164f;
                    b.Shell(support, f.Plate.Shade(1.3f), f.Edge, .42f,
                        (deck + .036f, drum.z, .029f, .137f),
                        (deck + .245f, drum.z, .024f, .069f),
                        (deck + .296f, drum.z, .02f, .037f));
                    b.Tube(drum + outboard * .108f, drum + outboard * .133f, .17f, .164f, f.Badge, 16, f.Stripe);
                    b.Tube(drum + outboard * .13f, drum + outboard * .199f, .058f, .049f, Joint, 10, Steel);
                    b.Tube(pulley + outboard * .021f, pulley + outboard * .044f, .106f, .101f, f.Edge, 12, f.Plate);
                    b.Hull(Chamfer, x + outboard.x * .061f, pulley.z, .016f, .06f,
                        deck + .81f, deck + .952f, f.Plate.Shade(1.36f), f.Stripe);
                }
                b.Tube(pulley - axle * .023f, pulley + axle * .023f, .078f, .078f, Joint, 12);
                b.Tube(pulley - axle * .084f, pulley + axle * .084f, .035f, .035f, Steel, 10, Warning);

                Vector3 Rim(float angle) => V(0, Mathf.Cos(angle), Mathf.Sin(angle));
                Vector3 last = drum + Rim(-.86f) * .142f;
                for (int i = 0; i <= 4; ++i)
                {
                    Vector3 next = pulley + Rim(Mathf.Lerp(-.86f, Mathf.PI * .5f, i * .25f)) * .087f;
                    b.Tube(last, next, .012f, .012f, Piston, 6);
                    last = next;
                }
                b.Tube(last, V(x, deck + .5f, fall), .012f, .012f, Piston, 6);
                b.Hull(Chamfer, x, fall, .075f, .054f, deck + .388f, deck + .521f, f.Plate, Steel);
                b.Tube(V(x, deck + .455f, fall + .048f), V(x, deck + .455f, fall + .063f),
                    .034f, .028f, Steel, 8, Hot);
                b.Post(x, fall, deck + .341f, deck + .394f, .025f, Steel);
                b.Box(x, fall, .05f, .024f, deck + .331f, deck + .353f, Warning);
                for (int i = 0; i < 3; ++i)
                {
                    float mark = side * (.221f + i * .055f);
                    Vector3 stripe = V(.012f, 0, 0);
                    Vector3 low = V(mark, deck + .421f, fall + .045f);
                    Vector3 high = low + V(side * .032f, .051f, 0);
                    b.Quad(low - stripe, low + stripe, high + stripe, high - stripe, f.Badge, Vector3.forward);
                }
            }
        }

        // Latch
        static void BrigadeLatchDetails(Forge b, Finish f)
        {
            // The sloping flanks carry a flush hydrophone array between each pair of wheels.
            var pod = Outline(-.55f, -1, .24f, -.96f, 1, -.65f, 1, .62f, .17f, .97f, -.55f, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .392f;
                b.Hull(pod, x, 0, side * .184f, .372f, .101f, .255f, Joint, f.Carbon);
                b.Hull(pod, x, 0, side * .2f, .391f, .149f, .539f, f.Plate.Shade(1.65f), f.Edge, .5f);
                b.Hull(pod, x, 0, side * .083f, .176f, .536f, .556f, Joint, f.Plate.Shade(1.5f), .09f);
                b.Box(side * .412f, .053f, .05f, .026f, .555f, .56f, f.Stripe, side * 25);

                Vector3 normal = V(side, .1f / (.39f * .46f), 0).normalized;
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 center = V(side * .564f, .4098f, i * .135f);
                    b.Tube(center - normal * .024f, center + normal * .012f, .065f, .059f, Joint, 10, f.Edge);
                    b.Tube(center + normal * .011f, center + normal * .019f, .048f, .043f, f.Carbon, 10,
                        i == 0 ? f.Core : Glass.Shade(2));
                }
            }
        }

        // Needleback
        static void BrigadeNeedlebackDetails(Forge b, Finish f)
        {
            // Three pack-link windows sit in the bevel of each swept flank fairing.
            var fairing = Outline(-1, -1, .48f, -.89f, 1, -.62f, 1, .32f, .11f, .94f, -1, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .395f;
                b.Hull(fairing, x, .063f, side * .115f, .305f, .18f, .297f, Joint, f.Carbon);
                b.Hull(fairing, x, .063f, side * .135f, .357f, .235f, .486f, f.Plate.Shade(1.68f), f.Edge, .38f);
                b.Hull(fairing, x, .063f, side * .08f, .208f, .475f, .505f, Joint, f.Plate.Shade(1.38f), .08f);
                b.Box(x, -.025f, .063f, .026f, .504f, .509f, f.Stripe, side * 22);

                Vector3 Window(float z, float t, float lift) =>
                    V(side * (.395f + .135f * (1 - .38f * t) + lift), .37054f + .11546f * t, .063f + z * (1 - .38f * t));
                Vector3 outward = V(side, .45f, 0);
                b.Quad(Window(-.2f, .1f, .002f), Window(.09f, .1f, .002f),
                    Window(.09f, .9f, .002f), Window(-.2f, .9f, .002f), Glass, outward);
                for (int i = -1; i <= 1; i++)
                {
                    float z = -.055f + i * .085f;
                    b.Quad(Window(z - .029f, .24f, .004f), Window(z + .012f, .24f, .004f),
                        Window(z + .029f, .76f, .004f), Window(z - .012f, .76f, .004f), i == 0 ? f.Core : Hot, outward);
                }
            }
        }

        // Skimblade
        static void BrigadeSkimbladeDetails(Forge b, Finish f)
        {
            // The split spray guard shelters a line of sonar tiles above the returning tracks.
            var keel = Outline(0, -.112f, .469f, -.266f, .595f, -.229f, .623f, -.043f,
                .562f, .094f, 0, .364f, -.562f, .094f, -.623f, -.043f, -.595f, -.229f, -.469f, -.266f);
            b.Hull(keel, 0, 1.35f, 1, 1, .247f, .41f, f.Carbon, Joint, .08f);
            b.Hull(Pierced, 0, 1.472f, .054f, .267f, .375f, .479f, Joint, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                var guard = Outline(-.28f * side, -.156f, .172f * side, -.308f, .302f * side, -.27f,
                    .341f * side, -.072f, .274f * side, .091f, -.28f * side, .357f);
                b.Hull(guard, side * .3f, 1.38f, 1, 1, .389f, .469f, f.Edge, f.Plate.Shade(1.58f), .13f);
                Vector3 Mark(float x, float z) => V(side * x, .471f, z);
                b.Quad(Mark(.084f, 1.628f), Mark(.504f, 1.426f), Mark(.558f, 1.307f),
                    Mark(.164f, 1.503f), f.Stripe, Vector3.up);
                b.Quad(Mark(.189f, 1.468f), Mark(.543f, 1.292f), Mark(.549f, 1.259f),
                    Mark(.217f, 1.429f), f.Badge, Vector3.up);

                Vector3 Pin(float x) => V(side * x, .453f, 1.186f);
                b.Tube(Pin(.352f), Pin(.57f), .042f, .042f, Joint, 8, Steel);
                b.Tube(Pin(.403f), Pin(.47f), .046f, .046f, f.Edge, 8);
                b.Tube(Pin(.569f), Pin(.59f), .03f, .026f, Steel, 8, f.Carbon);

                float yaw = side * 25.64f;
                for (int i = 0; i < 4; ++i)
                {
                    float x = .11f + .122f * i;
                    b.Box(side * x, 1.697f - .48f * x, .061f, .026f, .281f, .393f,
                        Glass.Shade(1.82f), yaw);
                }
                b.Box(side * .486f, 1.49f, .043f, .007f, .342f, .359f, f.Core, yaw);
            }
        }
    }
}
