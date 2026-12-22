using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static readonly Vector3 HowitzerHinge = V(0, .625f, .064f);

        private void HowitzerBattery(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            var pivot = f.Faction switch
            {
                0 => V(0, .65f, 0),
                1 => V(-.388f, .666f, .062f),
                2 => V(.414f, .571f, -.046f),
                _ => V(0, .484f, .117f)
            };
            switch (f.Faction)
            {
                case 0: HighBatteryBed(b, f, ServiceHeight(d), pivot); break;
                case 1: RivenBed(b, f, pivot); break;
                case 2: ZenithBed(b, f, pivot); break;
                case 3: AshBed(b, f); break;
            }

            b.Hull(Circle12, pivot.x, pivot.z, .499f, .499f, pivot.y - .115f, pivot.y - .067f, Joint, Steel, .068f);
            b.Hull(Circle12, pivot.x, pivot.z, .444f, .444f, pivot.y - .07f, pivot.y, f.Carbon, Steel, .055f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f, rad = a * Mathf.Deg2Rad;
                float x = Mathf.Sin(rad), z = Mathf.Cos(rad);
                b.Box(pivot.x + .445f * x, pivot.z + .445f * z, .013f, .014f, pivot.y - .063f, pivot.y - .019f,
                    i % 6 == 0 ? f.Stripe : Joint, a);
            }

            // The High Battery swings a rear-mounted carriage around a central kingpin.
            var setback = f.Faction == 0 ? Vector3.back * .702f : Vector3.zero;
            var hinge = HowitzerHinge + setback;
            var carriage = new Forge();
            carriage.Hull(Circle12, 0, -setback.z, .403f, .403f, -.009f, .064f, Joint, f.Plate, .062f);
            carriage.Hull(Circle12, 0, -setback.z, .369f, .369f, .062f, .079f, Steel, f.Carbon, .042f);
            if (f.Faction == 0) HighBatterySaddle(carriage, f, -setback.z);
            for (int s = -1; s <= 1; s += 2)
                HowitzerTrunnion(carriage, f, s, HowitzerHinge);
            HowitzerControls(carriage, f, HowitzerHinge);

            var cradle = new Forge();
            var slide = new Forge();
            HowitzerCradle(cradle, slide, f);
            var barrel = new Forge();
            float length = BatteryGun(b, carriage, cradle, barrel, f);

            Articulate(design, carriage, pivot + setback, Motion.Traverse, axis: setback);
            Articulate(design, slide, pivot + hinge, Motion.Rammer, axis: hinge, tip: Vector3.forward * .069f);
            Articulate(design, cradle, pivot + hinge, Motion.Housing, axis: hinge);
            Articulate(design, barrel, pivot + hinge, Motion.Gun, axis: hinge, tip: Vector3.forward * length);
            HowitzerEquilibrators(design, pivot, hinge, f);
        }

        static void HighBatteryBed(Forge b, Finish f, float rail, Vector3 pivot)
        {
            SiteSlab(b, Chamfer, .83f, 1.02f, .064f);
            b.Hull(Chamfer, 0, -.021f, .74f, .945f, .045f, .16f, Joint, Steel, .065f);
            b.Loft(0, f.Plate.Shade(.79f), f.Plate, .26f,
                (-.89f, .2f, .604f, .093f), (-.58f, .221f, .68f, .115f),
                (.43f, .217f, .681f, .129f), (.756f, .206f, .614f, .108f),
                (.928f, .15f, .514f, .048f));
            // The sealed magazine runs under the rear apron. Keep the bearing clear above it.
            HowitzerMagazine(b, f, rail);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .582f;
                b.Loft(x, Joint, f.Plate, .27f,
                    (-.725f, .227f, .088f, .092f), (-.451f, .258f, .16f, .146f),
                    (.294f, .267f, .152f, .156f), (.691f, .199f, .103f, .096f));
                b.Box(x, -.078f, .092f, .302f, .396f, .431f, Joint);
                for (int j = -4; j <= 4; j++)
                    b.Box(x, -.078f + .062f * j, .082f, .018f, .43f, .448f, f.Edge);
                b.Hull(Chamfer, s * .444f, .732f, .105f, .146f, .215f, .346f, f.Plate, f.Edge);
                b.Box(s * .444f, .74f, .052f, .076f, .344f, .354f, f.Stripe);
            }
            b.Box(0, .821f, .319f, .081f, .199f, .301f, Joint);
            for (int i = -5; i <= 5; i++)
                b.Box(i * .052f, .842f, .015f, .067f, .234f, .32f, Steel);
            b.Tube(V(-.343f, .335f, .777f), V(.343f, .335f, .777f), .021f, .021f, f.Edge, 10);
            b.Hull(Chamfer, 0, 0, .553f, .531f, .298f, .381f, Steel, f.Plate, .11f);
            b.Hull(Circle12, 0, 0, .504f, .504f, .375f, pivot.y - .107f, Joint, f.Edge, .09f);
            for (int i = 0; i < 12; i++)
            {
                float angle = 30 * i, rad = angle * Mathf.Deg2Rad;
                b.Hull(Chamfer, .49f * Mathf.Sin(rad), .49f * Mathf.Cos(rad), .061f, .043f,
                    .378f, .524f, f.Plate, Steel, .12f, angle);
            }
        }

        static void HighBatterySaddle(Forge b, Finish f, float kingpin)
        {
            // Two flanged girders carry the trunnions all the way back over the magazine.
            b.Hull(Chamfer, 0, .071f, .366f, .409f, .005f, .068f, Steel, Joint, .12f);
            b.Hull(Chamfer, 0, kingpin + .087f, .189f, .205f, .076f, .124f, Joint, f.Plate, .19f);
            b.Post(0, kingpin + .087f, .121f, .14f, .12f, Steel);
            b.Post(0, kingpin + .087f, .139f, .153f, .078f, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .272f;
                b.Loft(x, f.Plate, f.Edge, .22f,
                    (-.34f, .034f, .052f, .035f), (-.228f, .027f, .088f, .063f),
                    (.278f, .037f, .089f, .053f), (kingpin, .068f, .081f, .04f),
                    (kingpin + .218f, .074f, .041f, .029f));
                b.Box(x, .097f, .094f, .341f, .068f, .096f, Steel);
                b.Box(x, .476f, .037f, .16f, .096f, .116f, Joint);
                b.Tube(V(x, .098f, .296f), V(x, .098f, kingpin + .119f), .018f, .018f, f.Edge, 8);
                for (int i = 0; i < 4; i++)
                    b.Post(x + .061f * s, .353f + i * .119f, .091f, .117f, .014f, Steel);
            }
        }

        static void RivenBed(Forge b, Finish f, Vector3 pivot)
        {
            // A transverse girder ties two independent concrete anchor beams together.
            b.Hull(Chamfer, 0, .06f, .772f, .387f, -.205f, .127f, Footing, Joint);
            b.Hull(Chamfer, 0, .084f, .739f, .384f, .12f, .346f, Joint, Steel);
            b.Hull(Circle8, pivot.x, pivot.z, .558f, .567f, .163f, .411f, f.Plate, f.Edge, .075f);
            b.Hull(Circle8, pivot.x, pivot.z, .482f, .489f, .407f, pivot.y - .103f, Steel, Joint, .065f);
            // Leave the opposite beam available for the generator and its louvred cover.
            b.Hull(Chamfer, .473f, .058f, .272f, .408f, .326f, .463f, f.Carbon, Steel, .093f);
            b.Hull(Chamfer, .473f, .058f, .246f, .38f, .454f, .508f, f.Plate, f.Edge, .105f);
            b.Box(.464f, .085f, .186f, .263f, .503f, .518f, Joint);
            for (int i = -4; i <= 4; i++)
                b.Box(.464f, .085f + i * .055f, .164f, .013f, .514f, .543f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float z = .058f + s * .212f;
                b.Tube(V(-.037f, .449f, z), V(.247f, .449f, z), .042f, .042f, Joint, 8);
                b.Tube(V(.12f, .449f, z), V(.183f, .449f, z), .054f, .054f, f.Stripe, 8);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .592f;
                b.Hull(Chamfer, x, 0, .272f, 1.11f, -.191f, .122f, Footing, Steel, .072f);
                b.Hull(Chamfer, x, .013f, .227f, 1.056f, .104f, .174f, f.Carbon, Joint);
                b.Box(x, 0, .089f, 1.006f, .165f, .308f, Steel);
                b.Hull(Chamfer, x, .117f, .157f, .879f, .294f, .353f, f.Plate, f.Edge, .066f);
                b.Box(x, .509f, .108f, .429f, .344f, .362f, Joint);
                for (int i = 0; i < 5; i++)
                    b.Box(x, .183f + .155f * i, .095f, .035f, .359f, .383f, f.Edge, s * 24);
                // Flush doors over the separated magazine wells at the back of the rails.
                b.Hull(Chamfer, x, -.722f, .24f, .302f, .143f, .392f, f.Plate, Steel, .107f);
                b.Box(x, -.722f, .178f, .238f, .385f, .41f, Joint);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, -.722f + i * .15f, .171f, .069f, .403f, .425f, f.Plate);
                for (int j = -1; j <= 1; j += 2)
                    b.Post(x + .137f * j, 1.014f, .163f, .224f, .037f, f.Edge);
            }
        }

        static void ZenithBed(Forge b, Finish f, Vector3 pivot)
        {
            // A compact hexagonal pier leaves daylight beneath the swept cantilevers.
            SiteSlab(b, Circle6, .604f, .669f, .075f);
            b.Hull(Circle6, 0, .065f, .52f, .591f, .056f, .264f, Joint, f.Edge, .215f);
            b.Hull(Pierced, 0, .039f, .834f, .938f, .179f, .328f, f.Edge, f.Plate, .101f);
            b.Hull(Circle8, pivot.x, pivot.z, .545f, .548f, .249f, pivot.y - .104f, f.Carbon, f.Plate, .113f);
            // The swept port wing carries a recessed cooling bank opposite the gun.
            b.Hull(Pierced, -.407f, .02f, .312f, .655f, .286f, .357f, f.Edge, f.Plate, .16f);
            b.Hull(Pierced, -.407f, .013f, .21f, .466f, .353f, .383f, Joint, f.Carbon, .12f);
            for (int i = -3; i <= 3; i++)
            {
                float z = .102f * i, span = .177f - Mathf.Abs(i) * .021f;
                IskurSpar(b, f, V(-.407f - span, .391f, z - .045f), V(-.407f + span, .403f, z + .031f),
                    .041f, .019f, .033f);
            }
            for (int s = -1; s <= 1; s += 2)
                IskurSpar(b, f, V(.342f, .311f, s * .469f), V(.861f, .25f, s * .132f), .143f, .062f, .101f);
            b.Hull(Pierced, 0, -.706f, .379f, .434f, .131f, .354f, f.Edge, f.Plate, .195f, 180);
            b.Hull(Pierced, 0, -.736f, .225f, .296f, .351f, .372f, Joint, f.Conduit, .08f, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 shoulder = V(.69f * s, .251f, -.127f);
                IskurSpar(b, f, shoulder, V(.317f * s, .352f, .734f), .18f, .053f, .098f);
                IskurSpar(b, f, shoulder, V(.18f * s, .303f, -.938f), .179f, .066f, .129f);
                IskurSpar(b, f, V(.634f * s, .259f, .063f), V(.414f * s, .243f, -.59f), .142f, .092f, .084f);
            }
            IskurSpar(b, f, V(0, .26f, .513f), V(0, .211f, 1.133f), .242f, .058f, .119f);
        }

        static void AshBed(Forge b, Finish f)
        {
            SiteSlab(b, Carapace, .879f, .974f, .064f);
            b.Shell(0, f.Carbon, f.Plate, .92f, (.048f, -.024f, .864f, .931f),
                (.207f, -.043f, .928f, .979f), (.327f, -.017f, .803f, .859f),
                (.38f, .044f, .604f, .651f));
            // The magazine sits under a single curved spine between paired heat sinks.
            b.Loft(0, Joint, f.Plate, .84f, (-1.19f, .148f, .115f, .078f),
                (-.91f, .225f, .31f, .209f), (-.656f, .245f, .367f, .197f),
                (-.334f, .211f, .23f, .139f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                b.Rib(At(.543f, .239f, .688f), At(.773f, .562f, -.058f), At(.415f, .201f, -.843f),
                    .133f, .13f, f, f.Stripe, blunt: .59f);
                for (int i = 0; i < 4; i++)
                {
                    float z = -.953f + .16f * i;
                    b.Rib(At(.153f, .342f, z), At(.511f, .571f, z - .098f), At(.777f, .111f, z + .134f),
                        .099f, .093f, f, i == 0 ? f.Stripe : f.Edge, blunt: .47f);
                }
            }
        }

        static void HowitzerMagazine(Forge b, Finish f, float rail)
        {
            b.Hull(Chamfer, 0, -.823f, .655f, .394f, -.094f, .142f, Footing, Steel, .076f);
            b.Hull(Chamfer, 0, -.802f, .562f, .35f, .128f, .381f, f.Plate, f.Edge, .12f);
            b.Hull(Chamfer, 0, -.795f, .524f, .317f, .374f, .406f, Joint, f.Plate, .062f);
            b.Box(0, -1.137f, .33f, .02f, .14f, .318f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .23f * s;
                b.Hull(Chamfer, x, -.802f, .212f, .221f, .405f, .424f, Joint, Steel);
                b.Box(x, -.802f, .183f, .196f, .423f, .434f, f.Plate);
                b.Box(.158f * s, -1.153f, .153f, .011f, .15f, .305f, f.Plate);
                b.Box(.034f * s, -1.168f, .013f, .007f, .194f, .27f, Steel);
                for (int j = -1; j <= 1; j += 2)
                {
                    float z = -.802f + j * .146f;
                    b.Tube(V(x + s * .19f, .432f, z - .044f), V(x + s * .19f, .432f, z + .044f),
                        .014f, .014f, Joint, 8, Steel);
                    b.Box(x - s * .142f, z, .025f, .018f, .432f, .448f, f.Edge);
                }
                GeuCatwalk(b, .494f * s, -1.02f, -.56f, .405f, rail);
            }
        }

        static void HowitzerTrunnion(Forge b, Finish f, int side, Vector3 hinge)
        {
            float x = side * .272f;
            Vector3 pin = hinge + Vector3.right * x;
            b.Hull(Chamfer, x, 0, .078f, .313f, .055f, .146f, Joint, f.Plate, .094f);
            switch (f.Faction)
            {
                case 0:
                    // The split splinter shield leaves the buffer and sight lines open.
                    b.Loft(x, f.Plate.Shade(.76f), f.Plate, .31f,
                        (-.244f, .152f, .036f, .047f), (-.109f, .278f, .055f, .187f),
                        (.006f, .405f, .051f, .277f), (.103f, .41f, .052f, .296f),
                        (.167f, .32f, .048f, .197f), (.253f, .166f, .033f, .059f));
                    b.Shell(side * .361f, f.Plate, f.Edge, .18f,
                        (.135f, .271f, .074f, .039f), (.256f, .258f, .122f, .038f),
                        (.584f, .19f, .119f, .033f), (.624f, .182f, .081f, .027f));
                    for (int i = 0; i < 3; i++)
                        b.Post(side * .421f, .294f - i * .034f, .251f + i * .163f, .273f + i * .163f, .015f, Steel);
                    break;
                case 1:
                    // Open A-frame on horizontal pins with a bolted gusset under the trunnion.
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Vector3 foot = V(x, .136f, end * .254f);
                        b.Tube(foot, pin, .084f, .065f, f.Plate, 6);
                        b.Tube(foot, Vector3.Lerp(foot, pin, .24f), .093f, .088f, f.Edge, 6);
                        b.Tube(foot - Vector3.right * .09f, foot + Vector3.right * .09f, .061f, .061f, Joint, 10, Steel);
                    }
                    b.Hull(Chamfer, x, .056f, .084f, .134f, .429f, .623f, Steel, f.Edge, .213f);
                    b.Tube(pin + V(0, -.282f, -.172f), pin + V(0, -.282f, .122f), .036f, .036f, f.Edge, 6);
                    break;
                case 2:
                    IskurSpar(b, f, V(x, .097f, .241f), pin, .152f, .101f, .059f, Vector3.right * side);
                    IskurSpar(b, f, V(x, .109f, -.231f), pin, .082f, .039f, .066f, Vector3.right * side);
                    IskurSpar(b, f, pin + V(side * .027f, -.067f, 0),
                        V(side * .448f, .879f, -.378f), .167f, .032f, .048f, Vector3.right * side);
                    break;
                case 3:
                    b.Rib(V(x, .091f, .182f), V(side * .477f, .352f, .229f), pin,
                        .138f, .088f, f, f.Stripe, Vector3.right * side, .76f);
                    b.Rib(V(x, .107f, -.217f), V(side * .38f, .627f, -.191f), pin,
                        .124f, .093f, f, f.Edge, Vector3.right * side, .82f);
                    b.Rib(pin, V(side * .393f, .756f, .064f), V(side * .414f, .887f, -.293f),
                        .129f, .061f, f, f.Stripe, Vector3.right * side, .38f);
                    break;
            }
            Vector3 axis = Vector3.right * side;
            b.Tube(pin - axis * .165f, pin + axis * .047f, .075f, .075f, Steel, 16);
            b.Tube(pin - axis * .044f, pin + axis * .072f, .119f, .11f, f.Plate, 16, Joint);
            b.Tube(pin + axis * .069f, pin + axis * .087f, .079f, .067f, Steel, 16, f.Edge);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * .25f;
                Vector3 bolt = pin + axis * .071f + V(0, .093f * Mathf.Sin(a), .093f * Mathf.Cos(a));
                b.Tube(bolt, bolt + axis * .012f, .011f, .01f, Steel, 6);
            }
        }

        static void HowitzerControls(Forge b, Finish f, Vector3 hinge)
        {
            // Panoramic rangefinder on the left cheek and the elevation drive opposite it.
            b.Tube(V(-.277f, .214f, -.168f), V(-.37f, .381f, -.208f), .048f, .039f, f.Plate, 10);
            b.Post(-.37f, -.208f, .348f, .675f, .032f, Steel);
            b.Post(-.37f, -.208f, .477f, .642f, .045f, f.Plate);
            if (f.Faction == 1)
            {
                b.Post(-.37f, -.208f, .635f, .886f, .027f, Steel);
                b.Tube(V(-.37f, .79f, -.208f), V(-.28f, .61f, -.02f), .016f, .022f, f.Edge);
                SightHead(b, f, V(-.37f, .884f, -.208f), .139f);
            }
            else SightHead(b, f, V(-.37f, .665f, -.208f), .144f);
            b.Hull(Chamfer, -.332f, -.214f, .084f, .092f, .201f, .372f, Joint, f.Plate);
            b.Box(-.332f, -.302f, .053f, .01f, .26f, .338f, Glass);
            b.Tube(V(.282f, .31f, -.09f), V(.346f, .31f, -.09f), .097f, .087f, Steel, 12, Joint);
            b.Tube(V(.35f, .318f, -.09f), V(.344f, .437f, .035f), .054f, .048f, f.Plate, 12);
            b.Tube(V(.315f, .43f, .03f), V(.387f, .43f, .03f), .059f, .059f, Joint, 12, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                var lug = EquilibratorFoot + Vector3.right * (s * StrutOffset);
                b.Loft(lug.x, Joint, f.Plate, .36f,
                    (.046f, .104f, .064f, .05f), (.267f, .107f, .062f, .059f),
                    (lug.z, lug.y, .053f, .064f), (lug.z + .059f, lug.y, .024f, .03f));
                b.Tube(lug - Vector3.right * .076f, lug + Vector3.right * .076f, .053f, .053f, Steel, 12, Joint);
            }
            // The scale is fixed to the bearing. A pointer on the sector moves past it.
            b.Tube(hinge + Vector3.right * .294f, hinge + Vector3.right * .32f,
                .148f, .146f, Joint, 24, Steel);
            b.BeginCloseUp();
            for (int i = -5; i <= 5; i++)
            {
                float a = i * .18f;
                Vector3 mark = hinge + V(.326f, -.13f * Mathf.Cos(a), .13f * Mathf.Sin(a));
                b.Tube(mark - Vector3.right * .008f, mark, .008f, .007f, Steel, 5, i == 0 ? Warning : f.Edge);
            }
        }

        static void HowitzerBreech(Forge b, Finish f)
        {
            // The sliding block recoils with the tube. The side weights stay on the cradle.
            b.Tube(V(0, 0, -.265f), V(0, 0, .318f), .088f, .066f, Piston, 16);
            b.Loft(0, Joint, f.Plate, .31f,
                (-.347f, .005f, .068f, .064f), (-.314f, .006f, .097f, .101f),
                (-.207f, .004f, .097f, .106f), (-.168f, 0, .084f, .079f));
            b.Box(0, -.339f, .059f, .018f, -.046f, .067f, Steel);
            b.Box(0, -.358f, .049f, .008f, -.024f, .044f, Joint);
            b.Tube(V(-.072f, .062f, -.341f), V(.075f, .062f, -.341f), .018f, .016f, f.Edge, 10);
        }

        static void HowitzerCradle(Forge b, Forge slide, Finish f)
        {
            b.Tube(V(0, 0, -.086f), V(0, 0, .26f), .106f, .092f, f.Plate, 16, Joint);
            b.Tube(V(0, 0, .256f), V(0, 0, .466f), .093f, .073f, f.Plate, 16, Steel);
            b.Tube(V(0, 0, .458f), V(0, 0, .504f), .076f, .073f, Joint, 16, Steel);
            b.Loft(0, f.Carbon, f.Plate, .37f,
                (-.201f, -.077f, .086f, .042f), (-.043f, -.092f, .117f, .071f),
                (.248f, -.102f, .117f, .075f), (.593f, -.086f, .08f, .049f),
                (.692f, -.063f, .046f, .032f));
            b.Tube(V(0, -.135f, .015f), V(0, -.119f, .586f), .059f, .043f, Joint, 12, Steel);
            b.Tube(V(0, -.119f, .58f), V(0, -.082f, .763f), .026f, .026f, Piston, 10);
            b.Tube(V(0, 0, .736f), V(0, 0, .793f), .088f, .082f, f.Edge, 16, Steel);

            // The return cylinder sits above the barrel jacket.
            Vector3 Top(float z) => V(0, .153f, z);
            b.Tube(Top(-.376f), Top(.19f), .071f, .064f, f.Plate, 16, Steel);
            b.Tube(Top(-.396f), Top(-.358f), .061f, .074f, Joint, 16);
            b.Tube(Top(.182f), Top(.508f), .028f, .028f, Piston, 12);
            b.Tube(Top(.491f), V(0, .022f, .525f), .039f, .041f, Steel, 10);
            for (int i = 0; i < 2; i++)
            {
                float z = -.151f + .264f * i;
                b.Tube(Top(z - .018f), Top(z + .018f), .076f, .076f, f.Edge, 16);
                b.Box(0, z, .064f, .019f, .063f, .153f, f.Edge);
            }
            slide.Tube(Top(.272f), Top(.39f), .047f, .045f, Steel, 12, Joint);
            slide.Tube(Top(.354f), Top(.38f), .05f, .05f, f.Stripe, 12);

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .154f;
                b.Tube(V(x, .054f, -.367f), V(x, -.042f, .184f), .052f, .04f, Steel, 10);
                b.Tube(V(x, .045f, -.271f), V(s * .088f, .002f, -.05f), .036f, .03f, f.Edge, 8);
                b.Loft(x, Joint, f.Plate, .24f,
                    (-.498f, .092f, .05f, .101f), (-.465f, .085f, .064f, .146f),
                    (-.323f, .081f, .064f, .14f), (-.268f, .038f, .047f, .069f));
                for (int j = 0; j < 3; j++)
                {
                    float z = -.449f + .055f * j;
                    b.Box(x, z, .066f, .019f, -.054f, .232f, j == 1 ? f.Edge : f.Plate);
                }
                b.Tube(V(x, .189f, -.505f), V(x, .189f, -.308f), .016f, .016f, Steel, 8, f.Badge);
                b.Tube(V(s * .069f, EquilibratorLug.y, EquilibratorLug.z),
                    EquilibratorLug + Vector3.right * (s * .254f), .052f, .052f, f.Edge, 12, Joint);
            }
            // A direct sight and a graduated sector follow the elevation of the tube.
            Vector3 Scope(float z) => V(-.242f, .164f, z);
            b.Tube(V(-.142f, .064f, -.076f), Scope(-.034f), .021f, .027f, Steel, 8);
            b.Tube(V(-.117f, .018f, .188f), Scope(.156f), .025f, .026f, f.Edge, 8);
            b.Tube(Scope(-.147f), Scope(.234f), .027f, .034f, f.Carbon, 12);
            b.Tube(Scope(.209f), Scope(.303f), .04f, .054f, f.Plate, 12, Joint);
            b.Tube(Scope(.301f), Scope(.308f), .042f, .042f, Steel, 12, Glass);
            b.Tube(Scope(-.141f), Scope(-.175f), .037f, .031f, Joint, 10, Glass);
            Vector3 Sector(float angle) => V(.351f, -.153f * Mathf.Cos(angle), -.153f * Mathf.Sin(angle));
            b.Tube(V(.373f, -.052f, 0), V(.373f, -.145f, 0), .014f, .007f, Warning, 6);
            for (int i = -2; i < 10; i++)
            {
                float angle = i * .17f;
                b.Tube(Sector(angle), Sector(angle + .171f), .024f, .024f, Steel, 6);
                if (i % 4 == 0) b.Tube(V(.34f, 0, 0), Sector(angle), .016f, .019f, f.Edge, 6);
            }
        }

        const float StrutOffset = .202f;
        static readonly Vector3 EquilibratorFoot = V(0, .187f, .602f);
        static readonly Vector3 EquilibratorLug = V(0, -.062f, .14f);

        void HowitzerEquilibrators(Design design, Vector3 pivot, Vector3 hinge, Finish f)
        {
            // Both sides share the same elevation plane, so each mirrored pair needs only one joint.
            var body = new Forge();
            var rods = new Forge();
            var upper = hinge + EquilibratorLug;
            var foot = hinge - HowitzerHinge + EquilibratorFoot;
            var axis = (upper - foot).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 offset = Vector3.right * (side * StrutOffset);
                Vector3 At(float distance) => offset + distance * axis;
                body.Tube(At(0), At(.37f), .04f, .043f, f.Plate, 12, Joint);
                body.Tube(At(.023f), At(.087f), .047f, .047f, Steel, 12);
                body.Tube(At(.338f), At(.389f), .05f, .045f, f.Edge, 12, Joint);
                rods.Tube(At(-.394f), At(0), .025f, .025f, Piston, 12);
                rods.Tube(At(-.064f), At(0), .034f, .042f, Joint, 10);
            }
            Articulate(design, body, pivot + foot, Motion.Equilibrator, axis: foot);
            Articulate(design, rods, pivot + upper, Motion.EquilibratorRod, axis: upper);
        }

        static void PoseEquilibrator(Part part, float pitch, ref Vector3 pivot, ref Quaternion traverse)
        {
            var hinge = part.Gimbal.Hinge;
            var upper = hinge + Quaternion.AngleAxis(-pitch, Vector3.right) * EquilibratorLug;
            var foot = hinge - HowitzerHinge + EquilibratorFoot;
            var anchor = part.Motion == Motion.Equilibrator ? foot : upper;
            pivot = part.Gimbal.Root + traverse * anchor;
            traverse *= Quaternion.FromToRotation(hinge + EquilibratorLug - foot, upper - foot);
        }
    }
}
