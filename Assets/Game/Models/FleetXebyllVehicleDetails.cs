using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Coal Wasp
        static void XebyllCoalWaspDetails(Forge b, Finish f)
        {
            // Five-cell heat sinks draw heat from the fixed pedestal beneath the eye.
            Alloy honey = Steel;
            const float combZ = -.907f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .549f;
                b.Shell(x, f.Carbon, f.Plate, .79f,
                    (.505f, -.856f, .148f, .323f), (.682f, -.9f, .239f, .39f),
                    (.754f, combZ, .248f, .374f), (.811f, combZ, .223f, .319f));
                b.Hull(Carapace, x, combZ, .224f, .33f, .771f, .833f, Joint, honey, .061f);
                b.Hull(Carapace, x, combZ, .2f, .297f, .826f, .845f, FieldBronze, Dark, .036f);
                for (int cell = 0; cell < 5; cell++)
                {
                    bool outer = cell < 3;
                    float u = x + side * (outer ? .066f : -.066f);
                    float z = combZ + .151f * (outer ? cell - 1 : cell - 3.5f);
                    float lip = outer ? .879f : .898f;
                    b.Tube(V(u, .84f, z), V(u, lip, z), .085f, .082f, FieldBronze, 6, honey);
                    b.Tube(V(u, lip - .002f, z), V(u, lip + .004f, z), .07f, .067f, Joint, 6, Glass);
                    b.Tube(V(u, lip + .003f, z), V(u, lip + .017f, z), .055f, .042f, FieldGlass, 6,
                        cell == 1 ? FieldTrim : FieldGlass);
                }

                b.Rib(V(side * .567f, .619f, -.554f), V(side * 1.012f, 1.11f, -.94f),
                    V(side * .668f, .696f, -1.248f), .071f, .074f, f, honey, V(side * .65f, 1, 0), .39f);
                b.Rib(V(side * .397f, .642f, -.598f), V(side * .218f, 1.036f, -.926f),
                    V(side * .415f, .694f, -1.236f), .052f, .056f, f, f.Stripe, blunt: .38f);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 StripeFoot(float dz) => V(side * (.79f - .06f * dz), .682f, -.9f + end * dz);
                    Vector3 StripeTip(float dz) => V(side * (.799f - .063f * dz), .754f, combZ + end * dz);
                    b.Quad(StripeFoot(.111f), StripeFoot(.055f), StripeTip(.012f), StripeTip(.068f),
                        f.Badge, Vector3.right * side);
                    Vector3 port = V(side * .147f, .986f, -.869f + end * .113f);
                    Vector3 seat = V(side * .378f, .747f, combZ + end * .221f);
                    b.Tube(port, seat, .051f, .068f, FieldRubber);
                    b.Tube(port, Vector3.Lerp(port, seat, .36f), .063f, .065f, FieldBronze, 8, Dark);
                    b.Tube(Vector3.Lerp(port, seat, .62f), seat, .066f, .081f, Joint, 8);
                }
                b.Tube(V(x, .702f, -1.232f), V(x, .702f, -1.302f), .078f, .066f, FieldBronze, 8, Dark);
                b.Tube(V(x, .702f, -1.3f), V(x, .702f, -1.311f), .041f, .036f, Joint, 8, Hot);
            }
        }

        // Kilnback I Airworks
        static void XebyllKilnbackIAirworksDetails(Forge b, Finish f)
        {
            // A single sling roller carries the load through the curved yoke to the rear axle.
            var horn = FieldBronze;
            var jade = FieldGlass;
            Vector3 Roller(float x) => V(x, 1.302f, -.432f);
            b.Tube(Roller(-.124f), Roller(.124f), .059f, .059f, jade, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 hinge = At(.308f, .952f, -.432f);
                b.Rib(hinge, At(.393f, 1.192f, -.432f), Roller(side * .169f),
                    .086f, .069f, f, horn, At(1, .5f, 0), .79f);
                b.Tube(Roller(side * .106f), Roller(side * .324f), .086f, .077f, horn, 12, Joint);
                b.Tube(Roller(side * .322f), Roller(side * .341f), .051f, .039f, Steel, 10, jade);
                b.Rib(At(.438f, .445f, -.656f), At(.625f, .864f, -.713f), hinge,
                    .092f, .069f, f, horn, At(1, .4f, 0), .74f);
                b.Tube(At(.411f, .442f, -.565f), At(.414f, .933f, -.432f), .021f, .016f, jade);
                b.Tube(hinge, At(.408f, .952f, -.432f), .087f, .085f, FieldBronze, 12, Joint);
                b.Tube(At(.405f, .952f, -.432f), At(.444f, .952f, -.432f), .071f, .055f, f.Stripe, 10, FieldGlass);
                b.Tube(At(.443f, .952f, -.432f), At(.456f, .952f, -.432f), .027f, .021f, Glass, 8, Hot);
            }
        }

        // Kilnback II Airworks
        static void XebyllKilnbackIIAirworksDetails(Forge b, Finish f)
        {
            // Paired sling reels feed the pickup rails through arched horn guides.
            var horn = FieldBronze;
            var jade = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 Reel(float z) => At(.582f, .576f, z);
                b.Tube(At(.324f, .411f, -.357f), Reel(-.357f), .092f, .067f, FieldBronze);
                b.Tube(At(.327f, .414f, .087f), Reel(.087f), .082f, .061f, FieldBronze);
                b.Tube(Reel(-.364f), Reel(.096f), .127f, .127f, FieldGlass.Shade(.57f));
                for (int i = 0; i < 5; i++)
                {
                    float z = -.316f + i * .076f;
                    b.Tube(Reel(z), Reel(z + .067f), .153f, .141f, jade, 16);
                }
                b.Tube(Reel(-.321f), Reel(-.389f), .184f, .166f, horn, 16, FieldBronze);
                b.Tube(Reel(.053f), Reel(.119f), .184f, .166f, horn, 16, Joint);
                b.Tube(Reel(.116f), Reel(.142f), .133f, .115f, f.Stripe, 16, FieldBronze);
                b.Tube(Reel(.141f), Reel(.161f), .079f, .064f, Steel, 10, Glass);
                b.Tube(Reel(.159f), Reel(.169f), .039f, .032f, FieldGlass, 8, Hot);
                Vector3 pickup = At(.395f, .967f, -.444f);
                b.Rib(pickup, At(.833f, 1.015f, -.226f), At(.607f, .702f, .084f),
                    .077f, .056f, f, horn, At(.65f, 1, 0), .66f);
                b.Tube(At(.702f, .662f, -.225f), At(.482f, .964f, -.444f), .019f, .019f, jade);
                b.Tube(pickup, At(.502f, .967f, -.444f), .087f, .074f, FieldBronze, 12, f.Badge);
            }
        }

        // Kilnback III Airworks
        static void XebyllKilnbackIIIAirworksDetails(Forge b, Finish f)
        {
            // Open sling eyes tie the pickup rails to the rear beam, with smaller tie-downs over the front axle.
            var horn = FieldBronze;
            var jade = FieldGlass;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 aft = At(.604f, .887f, -1.061f);
                Vector3 fore = At(.425f, 1.11f, -.558f);
                Vector3 arch = At(.766f, 1.805f, -.905f);
                Vector3 ridge = Vector3.ProjectOnPlane(At(.48f, 1, 0), fore - aft).normalized;
                b.Rib(aft, arch, fore, .118f, .091f, f, horn, ridge, .72f);
                Vector3 Inlay(float t)
                {
                    float u = 1 - t;
                    return u * u * aft + 2 * t * u * arch + t * t * fore + (.057f + .084f * t * u) * ridge;
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector3 start = Inlay(i / 6f);
                    Vector3 end = Inlay((i + 1) / 6f);
                    Vector3 overlap = (end - start).normalized * .009f;
                    b.Tube(start - overlap, end + overlap, .034f, .034f, i == 3 ? f.Stripe : jade, 10);
                    if (i == 2 || i == 4)
                    {
                        Vector3 band = i == 2 ? end : start;
                        b.Tube(band - overlap * 2, band + overlap * 2, .041f, .041f, horn, 10);
                    }
                }

                void SlingPin(Vector3 seat, float depth, float radius)
                {
                    Vector3 Pin(float t) => seat + At(depth * t, 0, 0);
                    b.Tube(Pin(-.73f), Pin(.82f), radius, radius, FieldBronze, 14, f.Carbon);
                    b.Tube(Pin(.81f), Pin(.97f), radius * .89f, radius * .79f, horn, 12, Joint);
                    b.Tube(Pin(.96f), Pin(1.06f), radius * .56f, radius * .51f, Steel, 10, FieldGlass);
                    b.Tube(Pin(1.05f), Pin(1.12f), radius * .24f, radius * .19f, Glass, 8, Hot);
                }
                SlingPin(aft, .151f, .104f);
                SlingPin(fore, .113f, .087f);
                b.Rib(aft, At(.886f, .781f, -.493f), At(.536f, .667f, -.157f),
                    .08f, .062f, f, horn, At(1, .5f, 0), .61f);
                b.Hull(Carapace, side * .604f, -1.198f, .072f, .056f, .888f, .929f, Joint, FieldGlass);
                b.Box(side * .604f, -1.254f, .042f, .011f, .849f, .882f, Hot);

                Vector3 heel = At(.604f, .489f, .742f);
                Vector3 toe = At(.604f, .428f, 1.016f);
                b.Rib(heel, At(.69f, .814f, .922f), toe, .072f, .047f, f, horn, Vector3.up, .83f);
                b.Tube(At(.448f, .469f, .729f), At(.687f, .489f, .742f), .047f, .062f, FieldBronze, 10, jade);
                b.Tube(At(.604f, .429f, .983f), At(.604f, .432f, 1.059f), .073f, .062f, horn, 10, Joint);
                b.Tube(At(.604f, .432f, 1.058f), At(.604f, .432f, 1.071f), .044f, .036f, Glass, 10, f.Core);
            }
        }

        // Spore Seeder
        static void XebyllSporeSeederDetails(Forge b, Finish f)
        {
            // Split husks cradle the ripening spore sacs behind the two feed tanks.
            var sap = Steel;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .213f;
                Vector3 At(float offset, float y, float z) => V(x + side * offset, y, z);
                b.Hull(Carapace, x, .089f, .173f, .196f, .418f, .546f, f.Carbon, FieldBronze, .09f);
                b.Hull(Carapace, x, .089f, .149f, .173f, .539f, .562f, FieldRubber, f.Carbon, .075f);
                b.Shell(x, FieldGlass, sap, 1,
                    (.553f, .092f, .118f, .151f), (.591f, .088f, .135f, .157f),
                    (.647f, .078f, .124f, .134f), (.682f, .068f, .088f, .102f),
                    (.699f, .066f, .052f, .074f));
                for (int edge = -1; edge <= 1; edge += 2)
                    b.Rib(At(.075f * edge, .544f, .254f), At(.231f * edge, .784f, .066f),
                        At(.072f * edge, .539f, -.082f), .045f, .043f, f, edge > 0 ? f.Stripe : f.Badge,
                        V(side * edge * .62f, 1, 0), .45f);
                for (int pore = -1; pore <= 1; pore++)
                {
                    float radius = pore == 0 ? .029f : .017f;
                    float z = .066f + pore * .051f;
                    b.Tube(At(0, .691f, z), At(0, .707f, z), radius, radius * .78f,
                        FieldRubber, 8, pore == 0 ? f.Core : Hot);
                }
                b.Tube(At(-.021f, .519f, .203f), At(-.026f, .580f, .297f), .071f, .044f, FieldBronze, 10, FieldGlass);
            }
        }

        // Kilnback I
        static void XebyllKilnbackIDetails(Forge b, Finish f)
        {
            // Two strapped resin bladders feed the repair cassettes above the rear axle.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float reservoir = side * .389f;
                b.Loft(reservoir, Joint, f.Plate, .59f,
                    (-.867f, .559f, .079f, .047f), (-.69f, .57f, .17f, .082f),
                    (-.523f, .576f, .183f, .096f), (-.34f, .566f, .155f, .067f), (-.233f, .578f, .082f, .052f));
                b.Loft(reservoir, FieldGlass.Shade(.56f), FieldGlass.Shade(1.28f), .94f,
                    (-.852f, .606f, .035f, .044f), (-.776f, .669f, .104f, .116f),
                    (-.646f, .694f, .145f, .154f), (-.526f, .693f, .152f, .154f),
                    (-.391f, .682f, .116f, .11f), (-.325f, .661f, .044f, .055f));
                b.Rib(At(.216f, .641f, -.636f), At(.389f, 1.099f, -.602f),
                    At(.554f, .624f, -.537f), .066f, .033f, f, f.Badge, Vector3.up, .78f);
                b.Tube(At(.49f, .62f, -.537f), At(.585f, .62f, -.537f), .086f, .074f, FieldBronze, 10, Joint);
                b.Tube(At(.584f, .62f, -.537f), At(.602f, .62f, -.537f), .046f, .038f, Steel, 6, f.Badge);
                Vector3 valve = At(.383f, .796f, -.369f);
                b.Tube(At(.389f, .719f, -.425f), valve, .082f, .052f, FieldBronze, 10, f.Stripe);
                b.Tube(At(.386f, .778f, -.388f), At(.305f, .762f, -.096f), .031f, .024f, FieldTrim);
                b.Tube(At(.305f, .713f, -.096f), At(.305f, .793f, -.096f), .053f, .042f, Joint, 8, FieldBronze);
                b.Tube(At(.305f, .791f, -.096f), At(.305f, .803f, -.096f), .029f, .023f, f.Stripe, 8, Hot);
            }
        }

        // Kilnback II
        static void XebyllKilnbackIIDetails(Forge b, Finish f)
        {
            // Canted feed reels pay out repair filament through guides beside the tool swivel.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 axis = V(side * .906f, .423f, 0);
                Vector3 radial = V(-side * .423f, .906f, 0);
                Vector3 Axle(float at) => V(side * .713f, .788f, -.321f) + axis * at;
                Vector3 Spoke(float at, float radius, float angle) =>
                    Axle(at) + radius * (radial * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle));

                b.Tube(Axle(-.219f), Axle(-.143f), .192f, .251f, FieldBronze, 16, Joint);
                b.Tube(Axle(-.146f), Axle(-.034f), .212f, .212f, FieldGlass, 16);
                b.Tube(Axle(-.101f), Axle(-.079f), .218f, .218f, FieldTrim, 16);
                b.Tube(Axle(-.038f), Axle(.006f), .252f, .237f, f.Plate, 16, f.Badge);
                b.Tube(Axle(.004f), Axle(.024f), .209f, .191f, FieldBronze, 16, Glass);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2 * Mathf.PI / 3;
                    b.Rib(Spoke(.038f, .047f, a), Spoke(.091f, .174f, a + .19f),
                        Spoke(.009f, .206f, a + .93f), .047f, .032f, f, f.Badge, axis, .63f);
                }
                b.Tube(Axle(.019f), Axle(.068f), .083f, .064f, Joint, 10, f.Stripe);
                b.Tube(Axle(.066f), Axle(.078f), .041f, .033f, FieldBronze, 8, Hot);

                Vector3 guide = V(side * .417f, .592f, .296f);
                b.Tube(V(side * .556f, .659f, -.092f), guide, .048f, .041f, FieldGlass);
                b.Tube(guide, V(side * .129f, .614f, .407f), .041f, .034f, FieldGlass);
                b.Hull(Circle8, guide.x, guide.z, .087f, .094f, .474f, .651f, FieldBronze, f.Stripe);
                b.Tube(V(side * .239f, .606f, .365f), V(side * .148f, .613f, .4f), .051f, .056f, Steel, 8, f.Badge);
            }
        }

        // Kilnback III
        static void XebyllKilnbackIIIDetails(Forge b, Finish f)
        {
            // Arched clamps secure the repair medium lines to the six stock cassettes.
            var enamel = FieldBronze;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Loft(side * .426f, FieldGlass, FieldTrim, .94f,
                    (-.937f, .922f, .062f, .059f), (-.765f, .982f, .092f, .079f),
                    (-.442f, .99f, .089f, .078f), (-.146f, .962f, .085f, .072f),
                    (-.042f, .915f, .057f, .052f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = -.486f + end * .419f;
                    b.Tube(At(.426f, .917f, z), At(.426f, .917f, z + end * .065f),
                        .098f, .089f, FieldBronze, 10, Dark);
                    b.Tube(At(.426f, .917f, z + end * .063f), At(.426f, .917f, z + end * .074f),
                        .068f, .054f, Steel, 8, FieldGlass);
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = -.163f - i * .315f;
                    b.Rib(At(.247f, .878f, z + .052f), At(.724f, 1.333f + .066f * i, z - .073f),
                        At(.759f, .77f, z), .121f, .079f, f, i == 1 ? f.Stripe : enamel, blunt: .69f);
                    b.Tube(At(.695f, .759f, z), At(.796f, .759f, z), .138f, .115f, f.Carbon, 12, enamel);
                    b.Tube(At(.792f, .759f, z), At(.818f, .759f, z), .096f, .087f, FieldBronze, 10, Dark);
                    b.Tube(At(.815f, .759f, z), At(.831f, .759f, z), .058f, .044f, FieldGlass, 6, FieldTrim);
                }

                Vector3 Blade(float x, float y, float z) =>
                    At(.423f + .988f * x - .156f * z, y, 1.279f + .156f * x + .988f * z);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 shoe = Blade(i * .223f - .049f, .181f + i * .015f, .139f);
                    b.Hull(Chamfer, shoe.x, shoe.z, .103f, .081f, .061f, shoe.y, enamel, FieldBronze, .193f, -side * 9);
                    b.Tube(shoe - Vector3.up * .011f, shoe + Vector3.up * .014f, .03f, .023f, Joint, 6, Steel);
                }
                Vector3 anchor = At(.374f, .563f, .747f);
                Vector3 hinge = At(.702f, .401f, 1.307f);
                b.Tube(anchor, hinge, .042f, .048f, Piston);
                b.Tube(anchor, Vector3.Lerp(anchor, hinge, .53f), .089f, .068f, FieldBronze, 10, Joint);
                b.Tube(Vector3.Lerp(anchor, hinge, .38f), Vector3.Lerp(anchor, hinge, .486f), .078f, .076f, f.Stripe);
                b.Rib(At(.642f, .447f, 1.009f), At(.887f, .683f, 1.237f), At(.787f, .327f, 1.411f),
                    .105f, .087f, f, enamel, blunt: .68f);
                b.Tube(At(.637f, .401f, 1.307f), At(.867f, .401f, 1.307f), .124f, .112f, f.Carbon, 12, FieldBronze);
                b.Tube(At(.865f, .401f, 1.307f), At(.888f, .401f, 1.307f), .078f, .066f, Steel, 8, enamel);
                b.Tube(Blade(.037f, .324f, .102f), Blade(.248f, .324f, .102f), .055f, .047f, Glass);
                b.Tube(Blade(.065f, .324f, .151f), Blade(.222f, .324f, .151f), .02f, .015f, Hot);
            }
        }

        // Crest Ear
        static void XebyllCrestEarDetails(Forge b, Finish f)
        {
            // Paired fluted ears collect close echoes beneath the rotating long-range array.
            var membrane = Joint;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 root = At(.192f, .684f, .166f);
                var crest = new[] {
                    At(.169f, 1.179f, -.18f), At(.348f, 1.246f, -.283f),
                    At(.552f, 1.167f, -.3f), At(.665f, .984f, -.21f), At(.602f, .806f, -.04f)
                };
                for (int i = 0; i < crest.Length; i++)
                {
                    Vector3 tip = crest[i];
                    Vector3 bend = (root + tip) * .5f + At(.021f, .024f, -.017f);
                    b.Rib(root, bend, tip, i == 0 || i == 4 ? .055f : .036f, .041f,
                        f, i == 2 ? f.Stripe : f.Badge, Vector3.forward, .41f);
                    if (i == 0) continue;
                    Vector3 a = Vector3.Lerp(root, crest[i - 1], .91f);
                    Vector3 c = Vector3.Lerp(root, tip, .91f);
                    b.Face(root, a, c, i == 1 || i == 4 ? FieldGlass : membrane, Vector3.forward);
                    b.Face(root, a, c, FieldRubber, Vector3.back);
                }
                b.Tube(At(.192f, .556f, .075f), At(.192f, .69f, .193f), .122f, .111f, FieldBronze, 12);
                b.Tube(At(.192f, .685f, .187f), At(.192f, .721f, .23f), .112f, .094f, f.Badge, 12, Glass);
                b.Tube(At(.192f, .719f, .227f), At(.192f, .738f, .25f), .057f, .036f, FieldGlass, 10, f.Core);
            }
        }

        // Kilnback I Littoral
        static void XebyllKilnbackILittoralDetails(Forge b, Finish f)
        {
            // Ribbed ballast pumps tuck behind the sonar rails, above the rear wheels.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Loft(side * .443f, FieldGlass.Shade(.68f), FieldGlass.Shade(1.23f), .94f,
                    (-.836f, .592f, .118f, .105f), (-.681f, .648f, .17f, .17f),
                    (-.487f, .677f, .191f, .195f), (-.301f, .662f, .169f, .179f),
                    (-.144f, .609f, .098f, .09f));
                b.Rib(At(.427f, .658f, -.317f), At(.609f, .756f, -.252f), At(.605f, .619f, -.108f),
                    .11f, .098f, f, f.Stripe, blunt: .7f);
                for (int i = -1; i <= 1; i++)
                {
                    float z = -.464f + i * .136f;
                    float trim = i == 0 ? 0 : .036f;
                    float taper = i < 0 ? .036f : 0;
                    b.Rib(At(.305f, .79f - trim, z), At(.606f - taper, 1.018f - trim, z - .05f),
                        At(.623f - taper, .64f, z - .133f), .065f, .054f, f,
                        i == 0 ? f.Stripe : f.Badge, At(.61f, .8f, 0), .56f);
                }
                b.Tube(At(.443f, .592f, -.795f), At(.443f, .592f, -.875f), .116f, .094f, FieldBronze, 12, f.Badge);
                b.Tube(At(.443f, .592f, -.873f), At(.443f, .592f, -.9f), .081f, .069f, Joint, 12, Dark);
                b.Tube(At(.605f, .521f, .959f), At(.605f, .521f, .99f), .083f, .066f, f.Badge, 10, Dark);
                b.Tube(At(.605f, .521f, .987f), At(.605f, .521f, 1.002f), .039f, .026f, FieldGlass, 8, Hot);
            }
        }

        // Kilnback II Littoral
        static void XebyllKilnbackIILittoralDetails(Forge b, Finish f)
        {
            // A pair of ribbed acoustic sails bridges the workshop and the six hydrophones.
            var nacre = FieldBronze;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Tube(At(.324f, .652f, -.059f), At(.707f, .652f, -.059f), .103f, .088f, FieldBronze, 12);
                b.Tube(At(.431f, .652f, -.059f), At(.553f, .652f, -.059f), .113f, .113f, f.Stripe, 12);
                b.Shell(side * .492f, FieldGlass.Shade(.73f), FieldGlass.Shade(1.32f), .89f,
                    (.548f, -.4f, .145f, .23f), (.752f, -.414f, .157f, .35f),
                    (.857f, -.44f, .128f, .345f), (.994f, -.53f, .102f, .3f),
                    (1.102f, -.609f, .079f, .226f), (1.144f, -.684f, .033f, .119f));
                Vector3 crest = At(.492f, 1.105f, -.826f);
                b.Rib(At(.492f, .649f, -.735f), At(.492f, 1.039f, -.935f), crest,
                    .113f, .081f, f, FieldBronze, Vector3.back, .56f);
                b.Rib(At(.492f, .688f, -.062f), At(.492f, 1.195f, -.1f), crest,
                    .134f, .09f, f, nacre, Vector3.up, .61f);
                for (int edge = -1; edge <= 1; edge += 2)
                    b.Rib(At(.492f + edge * .129f, .741f, -.184f), At(.492f + edge * .142f, .992f, -.295f),
                        At(.492f + edge * .065f, 1.047f, -.789f), .041f, .042f, f, nacre,
                        Vector3.right * (side * edge), .54f);
                b.Tube(At(.426f, 1.018f, -.132f), At(.558f, 1.018f, -.132f), .019f, .019f, f.Badge);
                b.Tube(At(.426f, 1.102f, -.242f), At(.558f, 1.102f, -.242f), .021f, .021f, f.Stripe);
                for (int i = -1; i <= 0; i++)
                {
                    float z = .06f + i * .693f;
                    b.Tube(At(.728f, .843f, z), At(.728f, .855f, z), .064f, .057f, FieldBronze, 10, Dark);
                    b.Tube(At(.728f, .854f, z), At(.728f, .858f, z), .029f, .023f, nacre, 8, Hot);
                }
                b.Tube(At(.728f, .581f, 1.089f), At(.728f, .581f, 1.108f), .061f, .053f, nacre, 10, Dark);
                b.Tube(At(.728f, .581f, 1.106f), At(.728f, .581f, 1.118f), .034f, .026f, FieldGlass, 8, Hot);
            }
        }

        // Kilnback III Littoral
        static void XebyllKilnbackIIILittoralDetails(Forge b, Finish f)
        {
            // A shell-backed davit leads the winch line over the stern to a stowed tow eye.
            Alloy horn = FieldBronze;
            Alloy hawser = Joint;
            Vector3 Sheave(float x) => V(x, 1.475f, -1.283f);
            b.Tube(Sheave(-.044f), Sheave(.044f), .138f, .138f, hawser, 18);
            b.Tube(V(0, 1.054f, -.778f), V(0, 1.557f, -1.19f), .024f, .021f, hawser);
            b.Tube(V(0, 1.475f, -1.407f), V(0, 1.068f, -1.407f), .021f, .021f, hawser);
            b.Tube(V(0, 1.112f, -1.407f), V(0, 1.026f, -1.407f), .034f, .052f, FieldBronze);
            b.Tube(V(0, 1.065f, -1.407f), V(0, 1.038f, -1.407f), .051f, .055f, horn);
            Vector3 Eye(float a) => V(.079f * Mathf.Sin(a), .947f + .093f * Mathf.Cos(a), -1.407f);
            for (int i = 0; i < 10; ++i)
                b.Tube(Eye((i - .09f) * Mathf.PI / 5), Eye((i + 1.09f) * Mathf.PI / 5), .021f, .021f, horn, 7);
            b.Tube(V(-.515f, .833f, -1.407f), V(.515f, .833f, -1.407f), .036f, .036f, Steel, 10);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 hinge = At(.513f, .924f, -.736f);
                Vector3 head = Sheave(side * .136f);
                Vector3 ridge = At(.51f, 1.484f, -1.026f);
                Vector3 normal = At(.53f, .79f, .52f);
                b.Rib(hinge, ridge, head, .098f, .086f, f, horn, normal, .67f);
                b.Rib(hinge, ridge + normal * .127f, head, .039f, .031f, f, f.Stripe, normal, .41f);
                b.Tube(At(.454f, .931f, -.736f), At(.611f, .931f, -.736f), .096f, .082f, FieldBronze, 10, horn);
                b.Tube(At(.608f, .931f, -.736f), At(.622f, .931f, -.736f), .057f, .047f, Joint, 8, FieldGlass);
                Vector3 foot = At(.515f, .918f, -1.231f);
                Vector3 Ram(float t) => Vector3.Lerp(foot, head, t);
                b.Tube(foot, head, .031f, .026f, Piston);
                b.Tube(foot, Ram(.56f), .061f, .05f, FieldRubber);
                b.Tube(Ram(.48f), Ram(.59f), .061f, .058f, FieldBronze, 10, horn);
                b.Tube(At(.515f, .833f, -1.22f), At(.515f, .833f, -1.452f), .091f, .062f, Joint, 10, FieldBronze);
                b.Tube(At(.515f, .833f, -1.451f), At(.515f, .833f, -1.462f), .042f, .032f, Dark, 8, Hot);
                b.Tube(Sheave(side * .031f), Sheave(side * .074f), .156f, .145f, FieldBronze, 16, horn);
                b.Tube(Sheave(side * .071f), Sheave(side * .184f), .103f, .092f, Joint, 12, FieldGlass);
                b.Tube(Sheave(side * .181f), Sheave(side * .197f), .058f, .046f, FieldBronze, 8, f.Badge);

                for (int i = 0; i < 3; ++i)
                {
                    float z = -.819f + .629f * i;
                    float drop = i == 2 ? .064f : 0;
                    Vector3 root = At(.746f, .856f - drop, z + .101f);
                    Vector3 lip = At(.866f, .658f - drop, z - .09f);
                    Vector3 bow = At(1.09f, .969f - .038f * i - drop, z + .011f);
                    b.Rib(root, bow, lip, .109f, .063f, f, i == 1 ? f.Stripe : horn, At(1, 1, 0), .61f);
                    b.Rib(root, bow + At(.089f, .064f, 0), lip, .019f, .019f, f, horn, At(1, 1, 0), .52f);
                }
                b.Tube(At(.771f, .647f, 1.093f), At(.771f, .647f, 1.114f), .059f, .051f, FieldBronze, 10, FieldGlass);
                b.Tube(At(.771f, .647f, 1.113f), At(.771f, .647f, 1.121f), .024f, .017f, Glass, 8, Hot);
            }
        }

        // Hushling
        static void XebyllHushlingDetails(Forge b, Finish f)
        {
            // Fixed peripheral eyes watch both flanks while the forward feelers sweep.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Flank(float x, float y, float z) => V(side * x, y, z);
                b.Loft(side * .411f, f.Carbon, f.Plate, .89f,
                    (-.432f, .409f, .037f, .032f), (-.255f, .463f, .119f, .079f),
                    (-.073f, .489f, .153f, .132f), (.039f, .493f, .152f, .128f),
                    (.132f, .468f, .081f, .064f));
                Vector3 Eye(float depth) => Flank(.417f, .496f, .018f) + Flank(.597f, .078f, .798f) * depth;
                b.Tube(Eye(.011f), Eye(.134f), .13f, .12f, FieldBronze, 12, Dark);
                b.Tube(Eye(.132f), Eye(.148f), .109f, .101f, f.Badge, 12, Glass);
                b.Tube(Eye(.146f), Eye(.181f), .089f, .067f, FieldGlass, 12, Glass);
                b.Tube(Eye(.18f), Eye(.187f), .029f, .023f, FieldTrim, 8, Hot);
                b.Rib(Flank(.212f, .426f, .241f), Flank(.636f, .879f, .171f),
                    Flank(.428f, .434f, -.419f), .109f, .044f, f, f.Stripe, blunt: .29f);
                b.Rib(Flank(.215f, .331f, .247f), Flank(.577f, .357f, .164f),
                    Flank(.485f, .46f, -.291f), .064f, .032f, f, f.Badge, Flank(1, -.4f, .6f), .32f);
            }
            b.Shell(0, f.Carbon, FieldBronze, .89f, (.36f, .564f, .132f, .165f),
                (.453f, .571f, .119f, .137f), (.51f, .59f, .092f, .096f));
            b.Tube(V(0, .509f, .59f), V(0, .537f, .59f), .093f, .085f, FieldGlass, 12, Joint);
        }

        static void XebyllEquipment(Forge b, Finish f, Spec d, GroundFrame frame, float deck)
        {
            float l = frame.Length;
            if (d.Role is Role.Heavy or Role.Tank)
            {
                XebyllSideSkirts(b, f, frame, d.Role == Role.Heavy);
                if (d.Tier == 2)
                {
                    // Stagger the optical rangefinder clear of the offset gun.
                    float x = frame.Axle * .84f;
                    GeuCase(b, f, x, -.593f * l, deck + .041f, .121f, .144f, .142f);
                    SightHead(b, f, V(x, deck + .179f, -.593f * l), .177f);
                }
                return;
            }
            if (d.Role == Role.Shield)
            {
                EquipmentRack(b, f, 0, -.416f, deck + .118f, .213f, .256f);
                RadioWhip(b, V(.177f, deck + .194f, -.539f), .697f);
                return;
            }
            if (d.Role == Role.Jammer)
            {
                // Folded outriggers carry two pairs of direction-finding antennas.
                for (int s = -1; s <= 1; s += 2)
                {
                    float center = frame.Axle * s;
                    GeuCase(b, f, center, -.41f, deck, .148f, .377f, .178f);
                    for (int i = -1; i <= 1; i += 2)
                        RadioWhip(b, V(center, deck + .172f, -.41f + i * .268f), .692f - i * .134f);
                    EquipmentRack(b, f, center, .274f, deck - .047f, .123f, .259f);
                }
                return;
            }
            if (d.Role == Role.AA && d.Tier < 3)
            {
                float x = frame.Axle * .639f;
                b.Hull(Chamfer, 0, -.527f * l, x + .092f, .167f,
                    deck - .099f, deck + .153f, Joint, f.Plate);
                SightHead(b, f, V(x, deck + .145f, -.527f * l), .197f);
                float y = deck + .146f;
                b.Post(-x, -.527f * l, y, y + .253f, .031f, Steel);
                b.Box(-x, -.527f * l, .161f, .047f, y + .179f, y + .343f, f.Plate);
                b.Box(-x, -.527f * l + .049f, .146f, .008f, y + .194f, y + .328f, f.Carbon);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(-x + s * .056f, -.527f * l - .057f, .007f, .022f, y + .188f, y + .337f, Joint);
                return;
            }
            if (d.Role != Role.Artillery || d.Tier != 2) return;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * frame.Axle;
                GeuCase(b, f, x, .195f, deck - .044f, .153f, .451f, .162f);
                EquipmentRack(b, f, x, -.631f, deck + .049f, .143f, .241f);
                Vector3 foot = V(x, .179f, -1.035f * l);
                b.Tube(V(x, deck, -.726f * l), foot, .069f, .049f, Steel, 8);
                b.Box(x, foot.z, .168f, .077f, .094f, .228f, Joint);
            }
        }

        static void XebyllSideSkirts(Forge b, Finish f, GroundFrame frame, bool heavy)
        {
            float y = frame.Deck + .08f, w = frame.Belt, l = frame.Length;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * frame.Axle;
                EquipmentRack(b, f, x, -.573f * l, y, w * .856f, .256f * l);
                int panels = heavy ? 7 : 5;
                for (int i = 0; i < panels; i++)
                {
                    float z = (-.812f + (i + .5f) * 1.58f / panels) * l;
                    float inset = w * .988f * s;
                    b.Hull(Chamfer, x + inset, z, .047f, .759f * l / panels, y - .224f, y + .013f,
                        i % 3 == 1 ? FieldBronze : f.Plate, Steel);
                    b.Box(x + inset, z, .052f, .027f, y - .028f, y + .018f, Joint);
                }
                if (heavy)
                {
                    GeuCase(b, f, x, -.011f, y - .018f, w * .892f, .208f * l, .108f);
                    RadioWhip(b, V(x, y + .056f, -.789f * l), s > 0 ? .602f : .426f);
                }
                b.Box(x, l * .782f, .086f, .047f, y - .129f, y - .053f, Joint);
                b.Box(x, l * .828f, .056f, .006f, y - .108f, y - .074f, Lamp);
            }
        }
    }
}
