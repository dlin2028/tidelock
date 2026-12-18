using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void GeuGroundTackle(Design design, Spec d, Forge b, Finish f)
        {
            // Each catamaran keeps its fairlead on the outside of its own bow.
            float keel = d.Role switch
            {
                Role.Battleship or Role.Carrier => .472f,
                Role.Sonar => .276f,
                _ => 0
            };
            float beam = keel > 0 ? keel * .424f :
                d.Role == Role.Battlecruiser ? .236f : d.Role == Role.Frigate ? .332f : .309f;
            float bow = design.Length;
            for (int s = -1; s <= 1; s += 2)
                BowAnchor(b, f, s, keel, beam, .17f, .761f * bow, .85f * bow, .678f * beam / (.29f * bow));
        }

        // Stockless anchor stowed against the flare. The two flukes lie along
        // the local hull tangent and the shank leads into a lined hawsepipe.
        static void BowAnchor(Forge b, Finish f, int side, float keel, float beam, float deck,
            float winchZ, float pipeZ, float taper)
        {
            float k = Mathf.Clamp(beam / .27f, .59f, 1.1f);
            float x = side * (keel + beam * .31f);
            Vector3 outboard = V(side, 0, taper).normalized;
            Vector3 along = V(-side * taper, 0, 1).normalized;
            Vector3 port = V(side * (keel + .407f * beam), deck - .046f * k, pipeZ);
            Vector3 head = port + outboard * (.017f * k);
            Vector3 crown = head - Vector3.up * (.079f * k) - along * (.013f * k);
            b.Tube(port - outboard * .036f, head, .04f * k, .032f * k, f.Edge, 10, Dark);
            b.Tube(head, crown, .011f * k, .015f * k, Joint, 6);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 heel = crown + along * (.034f * k * i);
                Vector3 tip = heel + Vector3.up * (.046f * k) + along * (.014f * k * i);
                b.Tube(crown, heel, .016f * k, .013f * k, Dark, 6);
                b.Tube(heel, tip, .017f * k, .003f * k, Joint, 5, Steel);
            }

            // Wildcat and brake drum. Raised studs pick out the links on deck.
            float top = deck + .048f * k;
            b.Post(x, winchZ, deck - .019f, deck + .014f * k, .039f * k, Steel);
            b.Post(x, winchZ, deck, top, .023f * k, Dark);
            b.Post(x, winchZ, top - .008f, top, .032f * k, f.Edge);
            b.Post(x, winchZ, top, top + .006f, .012f * k, Warning);
            Vector3 start = V(x, deck + .018f * k, winchZ);
            Vector3 end = V(side * (keel + .249f * beam), deck + .019f * k, pipeZ);
            b.Tube(start, end, .006f * k, .006f * k, Joint, 5);
            for (int i = 2; i < 6; i++)
            {
                Vector3 link = Vector3.Lerp(start, end, i / 6f);
                b.Box(link.x, link.z, .01f * k, .004f * k, link.y - .005f, link.y + .006f, Steel);
            }
            b.Tube(end, port, .014f * k, .021f * k, Joint, 8);
        }

        static void FrigateOutfit(Design design, Spec d, Forge b, Finish f)
        {
            bool cutter = d.Faction == 0;
            float bridge = d.Faction switch { 0 => .079f, 1 => .016f, 2 => .249f, _ => .356f };
            float wing = cutter ? .214f : d.Faction == 2 ? .252f : .277f;
            float floor = cutter ? .263f : .562f;
            float z = bridge + .092f;
            float mast = cutter ? -.108f : bridge - .137f;
            float yard = cutter ? .544f : d.Faction == 2 ? .738f : .78f;

            for (int side = -1; side <= 1; side += 2)
            {
                float x = wing * side;
                // Cantilevered lookouts with braced floors and shielded running lights.
                b.Hull(Chamfer, x, z, .063f, .103f, floor - .021f, floor, Steel, f.Edge);
                b.Tube(V(x * .62f, floor - .087f, z), V(x, floor - .012f, z), .013f, .009f, Joint, 5);
                float rim = x + side * .056f;
                b.Box(rim, z, .006f, .074f, floor, floor + .033f, f.Plate);
                b.Box(rim, z + .045f, .012f, .024f, floor + .012f, floor + .035f, Dark);
                b.Box(rim + side * .012f, z + .045f, .003f, .018f, floor + .016f, floor + .03f,
                    side < 0 ? Hot : Lamp);

                // Port satellite terminal and starboard searchlight on a fork mount.
                b.Post(x, z, floor, floor + .049f, .021f, Joint);
                if (side < 0)
                {
                    b.Shell(x, f.Edge, f.Edge, .91f, (floor + .036f, z, .031f, .031f),
                        (floor + .055f, z, .045f, .045f), (floor + .094f, z, .041f, .041f),
                        (floor + .112f, z, .021f, .021f));
                    b.Post(x, z, floor + .053f, floor + .06f, .046f, f.Stripe);
                }
                else
                {
                    for (int s = -1; s <= 1; s += 2)
                        b.Box(x + s * .03f, z, .006f, .011f, floor + .033f, floor + .079f, Steel);
                    b.Box(x, z, .036f, .011f, floor + .03f, floor + .04f, Steel);
                    Vector3 lens = V(x, floor + .074f, z);
                    b.Roller(design.Profile, lens - Vector3.forward * .035f, lens + Vector3.forward * .03f,
                        .021f, .032f, Joint, 8, Steel);
                    b.Roller(design.Profile, lens + Vector3.forward * .029f, lens + Vector3.forward * .035f,
                        .025f, .024f, f.Edge, 8, Lamp);
                }
                Vector3 eye = V(x, floor + .011f, z - .073f);
                b.Post(x, eye.z, floor, eye.y, .011f, Joint);
                b.Tube(eye, V(0, yard, mast), .0035f, .0025f, Steel, 5);
            }

            // Leave the cutter's engineer ramp clear. Other patrol hulls stow a
            // transverse rigid inflatable on chocks above the stern locker.
            if (cutter) return;
            const float stern = -1.746f;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .105f, stern, .014f, .092f, .243f, .274f, Joint);
                float rail = stern + side * .061f;
                Vector3 bow = V(.119f, .311f, rail);
                b.Tube(V(-.182f, .305f, rail), bow, .028f, .028f, Dark, 8, Steel);
                b.Tube(bow, V(.195f, .329f, stern), .028f, .022f, Dark, 8);
                b.Tube(V(-.102f, .3066f, rail), V(-.083f, .307f, rail), .03f, .03f, Warning, 8);
            }
            b.Hull(Chamfer, 0, stern, .171f, .066f, .264f, .301f, f.Plate, Joint);
            b.Box(.005f, stern, .015f, .052f, .3f, .325f, Steel);
            b.Box(.058f, stern, .016f, .031f, .299f, .346f, f.Plate);
            b.Box(.065f, stern, .007f, .028f, .345f, .363f, Glass);
            b.Box(-.174f, stern, .015f, .018f, .265f, .333f, Steel);
            b.Hull(Chamfer, -.183f, stern, .033f, .027f, .312f, .359f, Dark, f.Edge);
        }

        static void DestroyerOutfit(Design design, Spec d, Forge b, Finish f)
        {
            // The tier-three Brigade battleship also travels as a destroyer.
            if (d.Tier != 2) return;
            bool geu = f.Faction == 0;
            bool sealedMast = d.Layer == Layer.Amphibious;
            bool twinFunnel = f.Faction == 3;
            float floor = geu ? .332f : design.Draft + .169f + .255f * .369f;
            // Black Spume puts its radio room between the bridge and first uptake.
            float z = geu ? -.89f : twinFunnel ? -.166f : -.945f;
            float roof = floor + (sealedMast ? .097f : .132f);
            float yard = roof + (sealedMast ? .137f : .209f);

            bool angularTrunk = d.Id is "1.destroyer2" or "2.destroyer2";
            if (angularTrunk || d.Id == "3.destroyer2")
                Deckhouse(b, f.Plate, Steel, (floor - .012f, z, .153f, .114f),
                    (roof - .021f, z, .125f, .099f));
            else
                b.Shell(0, f.Plate, Steel, .28f, (floor - .012f, z, .153f, geu ? .081f : .123f),
                    (roof - .021f, z, .125f, .099f));
            b.Hull(Chamfer, 0, z, .146f, .113f, roof - .025f, roof, Joint, f.Edge);
            b.Box(0, z - .103f, .078f, .006f, roof - .072f, roof - .034f, Dark);
            for (int i = -2; i <= 2; i++)
                b.Box(.03f * i, z - .111f, .011f, .004f, roof - .066f, roof - .04f, Glass);

            // Cutwater and Shelf Walker carry the yard on a plated trunk.
            if (angularTrunk)
                Deckhouse(b, f.Plate, f.Edge, (roof, z, .085f, .076f), (yard, z, .044f, .042f));
            else if (sealedMast || f.Faction == 2)
                b.Shell(0, f.Plate, f.Edge, .4f, (roof, z, .085f, .076f),
                    (yard, z, .044f, .042f));
            else
                b.Tube(V(0, roof, z + .068f), V(0, yard, z), .024f, .016f, Steel, 6);
            b.Box(0, z, .202f, .016f, yard - .012f, yard + .005f, f.Edge);
            b.Hull(Circle12, 0, z, .079f, .079f, yard, yard + .024f, Joint, Steel);
            b.Shell(0, f.Edge, f.Edge.Shade(1.16f), .86f,
                (yard + .023f, z, .062f, .062f), (yard + .069f, z, .077f, .077f),
                (yard + .112f, z, .059f, .059f), (yard + .139f, z, .026f, .026f));

            for (int s = -1; s <= 1; s += 2)
            {
                if (!sealedMast && f.Faction != 2)
                    b.Tube(V(.094f * s, roof, z - .059f), V(0, yard, z), .014f, .009f, f.Edge, 6);
                b.Tube(V(.048f * s, roof, z), V(.17f * s, yard - .008f, z),
                    .01f, .006f, Steel, 5);
                var tip = V(.19f * s, yard, z);
                RadioWhip(b, tip, sealedMast ? .079f : .169f, 0);
                var stay = V(.112f * s, roof, z + .061f);
                b.Tube(stay, tip, .004f, .004f, Joint, 5);
                b.Tube(Vector3.Lerp(stay, tip, .68f), Vector3.Lerp(stay, tip, .81f),
                    .009f, .009f, f.Edge, 6);

                // Outward-canted chaff mortars on braced wings beside the radio room.
                float x = s * .192f;
                b.Hull(Chamfer, x, z, .069f, .089f, floor + .023f, floor + .042f, Steel, f.Plate);
                b.Tube(V(s * .136f, floor - .006f, z), V(s * .239f, floor + .026f, z),
                    .014f, .009f, Joint, 5);
                b.Box(x, z, .031f, .068f, floor + .042f, floor + .078f, Joint);
                for (int tube = -1; tube <= 1; tube++)
                {
                    var foot = V(x, floor + .063f, z + .045f * tube);
                    var muzzle = foot + V(.055f * s, .078f, 0);
                    b.Tube(foot, muzzle, .021f, .019f, f.Edge, 8, Dark);
                    b.Tube(Vector3.Lerp(foot, muzzle, .74f), Vector3.Lerp(foot, muzzle, .88f),
                        .021f, .021f, f.Stripe, 8);
                }
            }
        }

        static void CruiserOutfit(Design design, Spec d, Forge b, Finish f)
        {
            bool geu = f.Faction == 0;
            float rail = ServiceHeight(d, design.Profile.y);
            const float roof = .169f + .255f * .369f;
            for (int side = -1; side <= 1; side += 2)
            {
                // Outboard chaff and flare mortars clear the paired sensor housings.
                float x = side * (geu ? .306f : .276f);
                float deck = geu ? .271f : roof;
                float z = geu ? .319f : -.194f;
                b.Hull(Chamfer, x, z, .047f, .054f, deck - .004f, deck + .017f, Joint, Steel);
                b.Box(x, z, .032f, .045f, deck + .016f, deck + .039f, f.Plate);
                for (int row = 0; row < 2; row++)
                for (int col = -1; col <= 1; col++)
                {
                    Vector3 foot = V(x + side * (row * .031f - .016f), deck + .032f, z + col * .029f);
                    Vector3 axis = V(side * (.028f + row * .013f), .061f, 0);
                    b.Tube(foot, foot + axis, .014f, .013f, Steel, 8, Dark);
                    b.Tube(foot + axis * .72f, foot + axis * .84f, .014f, .014f, row == 0 ? f.Edge : Warning, 8);
                }

                if (geu)
                {
                    // Channel Bastion carries a centerline array. Brace its upper yard
                    // and run the feeder down the aft leg of the open radar gantry.
                    const float mast = -1.185f;
                    b.Tube(V(0, .912f, mast), V(side * .117f, .81f, mast), .003f, .003f, Joint, 5);
                    b.Tube(V(side * .106f, .747f, mast - .082f), V(side * .119f, .805f, mast),
                        .006f, .005f, Steel, 6);
                    b.Tube(V(side * .146f, .419f, mast - .103f), V(side * .146f, .228f, mast - .237f),
                        .009f, .009f, Dark, 6);
                    GeuCatwalk(b, side * .222f, mast - .235f, mast + .235f, .195f, rail);
                    continue;
                }

                // The raked tracking pedestals carry a service gallery below each face.
                const float center = -.489f;
                const float floor = roof + .194f;
                b.Hull(Chamfer, x, center, .081f, .124f, floor - .018f, floor, Joint, f.Edge);
                GeuCatwalk(b, x + side * .076f, center - .092f, center + .092f, floor, rail);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 foot = V(x + side * .048f, roof, center + .078f + end * .09f);
                    Vector3 head = V(x + side * .048f, floor - .008f, center + end * .084f);
                    b.Tube(foot, head, .012f, .008f, f.Edge, 6);
                    b.Tube(foot, V(x, floor - .009f, center), .006f, .005f, Steel, 5);
                }
                b.Tube(V(x, floor, center), V(x, roof + .239f, center), .051f, .051f, Steel, 10);
                b.Tube(V(x, floor + .012f, center), V(x, floor + .021f, center), .053f, .053f, f.Stripe, 10);

                // Tiled phased array, identification strip and aft cable trunk.
                for (int row = 0; row < 2; row++)
                for (int col = -1; col <= 1; col++)
                {
                    float y = roof + .255f + row * .042f;
                    b.Box(x + side * .079f, center + col * .049f, .002f, .022f,
                        y, y + .037f, row == 0 ? Dark : Joint);
                }
                b.Box(x + side * .073f, center, .003f, .055f, roof + .35f, roof + .361f, f.Stripe);
                b.Tube(V(x, roof + .29f, center - .1f), V(x, floor, center - .116f), .009f, .009f, Joint, 6);
                b.Tube(V(x, floor, center - .116f), V(x, roof, center - .12f), .009f, .009f, Joint, 6);

                // Signal halyards terminate on the bridge mast below the rotating antenna.
                Vector3 peak = V(0, f.Faction == 2 ? .76f : .738f, f.Faction == 2 ? -.177f : -.146f);
                Vector3 eye = V(x, roof + .388f, center + .057f);
                Vector3 bend = (peak + eye) * .5f - Vector3.up * .028f;
                b.Tube(peak, bend, .003f, .003f, Joint, 5);
                b.Tube(bend, eye, .003f, .003f, Joint, 5);
                b.Post(x, eye.z, eye.y - .005f, eye.y + .014f, .009f, Lamp);
            }
        }

        static void BattlecruiserOutfit(Design design, Spec d, Forge b, Finish f)
        {
            if (d.Id == "0.battlecruiser3" && d.MainBattery != null) return;
            if (d.Id == "1.battlecruiser3" || d.Id == "2.battlecruiser3")
            {
                OutriggerBoats(b, f);
                return;
            }
            bool foil = f.Faction == 0;
            float aft = -.928f / design.Profile.z;
            float forward = .465f / design.Profile.z;
            float deck = foil ? .164f : .209f;
            float rail = ServiceHeight(d, design.Profile.y);

            // Enclose the tall forward missile pedestal in a plotting room.
            b.Hull(Chamfer, 0, forward, .15f, .159f, deck - .012f, .286f, f.Plate, Joint);
            b.Hull(Chamfer, 0, forward, .157f, .163f, .284f, .299f, Steel, f.Edge);
            b.Shell(0, f.Plate, Steel, .53f, (.298f, forward, .126f, .131f),
                (.396f, forward, .093f, .104f));
            b.Hull(Circle12, 0, forward, .102f, .102f, .383f, .405f, Joint, f.Edge);

            if (foil)
            {
                // Funnel between the turbine intake hoods.
                b.Shell(0, f.Plate, Steel, .42f, (.142f, -.456f, .13f, .142f),
                    (.396f, -.496f, .094f, .085f));
                b.Hull(Chamfer, 0, -.496f, .099f, .09f, .38f, .409f, Joint, Steel);
                for (int i = -1; i <= 1; i += 2)
                    b.Post(.046f * i, -.496f, .406f, .422f, .039f, Dark);
            }

            // Aft steering station, open signal gallery and optical director.
            b.Hull(Chamfer, 0, aft, .146f, .137f, deck - .014f, .26f, f.Plate, Joint);
            b.Hull(Chamfer, 0, aft, .178f, .143f, .254f, .273f, Steel, f.Edge);
            GeuCab(b, f, 0, aft, .272f, .124f, .109f, .086f, .032f);
            b.Post(0, aft, .356f, .397f, .081f, Joint);
            b.Hull(Circle12, 0, aft, .092f, .092f, .389f, .407f, Steel, f.Edge);
            b.Hull(Chamfer, 0, aft, .073f, .061f, .403f, .476f, f.Plate, f.Edge);
            b.Tube(V(-.157f, .44f, aft), V(.157f, .44f, aft), .023f, .023f, Steel, 8);
            b.Shell(0, f.Edge, f.Edge, .92f, (.475f, aft, .042f, .042f),
                (.512f, aft, .055f, .055f), (.543f, aft, .042f, .042f),
                (.561f, aft, .019f, .019f));

            float mast = foil ? -.284f : -.152f;
            float yard = foil ? .609f : f.Faction == 2 ? .512f : f.Faction == 1 ? .558f : .59f;
            if (f.Faction == 2)
                b.Box(0, mast, .165f, .013f, yard - .01f, yard + .01f, Steel);

            for (int s = -1; s <= 1; s += 2)
            {
                // Paired end optics and signal halyards led outside the hot uptakes.
                float x = s * .146f;
                b.Hull(Chamfer, x, aft, .028f, .038f, .408f, .471f, f.Plate, f.Edge);
                b.Tube(V(x, .44f, aft - .035f), V(x, .44f, aft - .052f),
                    .021f, .018f, Joint, 8, Glass);
                GeuCatwalk(b, s * .166f, aft - .082f, aft + .082f, .273f, rail);
                float tip = s * (foil ? .174f : f.Faction == 1 ? .133f : .158f);
                var basePoint = V(x, .273f, aft + .067f);
                var head = V(x, .488f, aft + .067f);
                b.Tube(basePoint, head, .009f, .005f, Steel, 6);
                RadioWhip(b, head, .142f);
                var sag = V(s * .154f, .479f, (aft + mast) * .5f);
                b.Tube(head, sag, .003f, .003f, Dark, 4);
                b.Tube(sag, V(tip, yard, mast), .003f, .003f, Dark, 4);

                // Louvered cooling ducts and wing-mounted signal lamps.
                b.Box(s * .15f, forward, .006f, .076f, .222f, .276f, Dark);
                for (int i = 0; i < 3; i++)
                    b.Box(s * .157f, forward, .006f, .07f, .229f + i * .017f, .235f + i * .017f, Steel);
                float lamp = s * .135f;
                b.Post(lamp, forward, .298f, .34f, .01f, Joint);
                b.Tube(V(lamp, .342f, forward - .019f), V(lamp, .342f, forward + .022f),
                    .016f, .023f, Steel, 8, Lamp);
            }
            if (!foil && f.Faction != 3) OutriggerBoats(b, f);
        }

        static void OutriggerBoats(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // The outriggers carry rescue boats on cradles with two lifting falls.
                float boat = s * (f.Faction == 1 ? .341f : .38f);
                b.Loft(boat, Joint, f.Edge, .55f, (-1.131f, .251f, .038f, .046f),
                    (-.946f, .245f, .054f, .055f), (-.815f, .272f, .009f, .04f));
                b.Hull(Chamfer, boat, -.986f, .033f, .094f, .288f, .304f, Steel, Dark);
                for (int i = -1; i <= 1; i += 2)
                {
                    float z = -.977f + i * .081f;
                    b.Box(boat, z, .049f, .009f, .117f, .236f, Steel);
                    b.Box(boat, z, .04f, .012f, .302f, .311f, f.Plate);
                    b.Tube(V(boat - s * .091f, .117f, z), V(boat, .351f, z), .012f, .007f, f.Edge, 6);
                    b.Post(boat, z, .31f, .351f, .004f, Joint);
                }
            }
        }

        static void CarrierOutfit(Design design, Spec d, Forge b, Finish f)
        {
            if (f.Faction == 0)
            {
                TenderWinches(b, f);
                return;
            }

            float deck = World.AircraftDeckLevel(d);
            float lane = World.AircraftDeckSide(d);
            bool twin = d.Tier == 4;
            for (int i = 0; i < (twin ? 2 : 1); i++)
            {
                // Recessed catapult race and shuttle ahead of the assembly carriage.
                float x = (i == 0 ? lane : -lane) + (i == 0 ? -.055f : .055f);
                b.Box(x, 1.106f, .019f, .558f, deck, deck + .006f, Dark);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(x + s * .014f, 1.106f, .004f, .558f, deck + .006f, deck + .009f, Steel);
                b.Box(x, .606f, .023f, .041f, deck + .006f, deck + .013f, Warning);
                b.Box(x, .62f, .014f, .008f, deck + .013f, deck + .017f, Joint);
            }

            if (twin)
            {
                // Flush pressure hatches between the recovery lanes, with locking bars.
                for (int i = 0; i < 2; i++)
                {
                    float z = -1.47f + .362f * i;
                    b.Hull(Chamfer, 0, z, .068f, .153f, deck - .024f, deck, Joint, Dark);
                    b.Hull(Chamfer, 0, z, .059f, .144f, deck, deck + .01f, Steel, f.Plate);
                    for (int end = -1; end <= 1; end += 2)
                        b.Box(0, z + end * .092f, .063f, .011f, deck + .01f, deck + .017f, f.Edge);
                    b.Post(0, z, deck + .01f, deck + .023f, .036f, Joint);
                    b.Box(0, z, .007f, .029f, deck + .023f, deck + .028f, Warning);
                    float strip = i == 0 ? lane : -lane;
                    for (int line = 0; line < 3; line++)
                        b.Box(strip, -1.32f + .093f * line, .212f, .005f, deck + .007f, deck + .013f, Dark);
                }
                return;
            }

            float edge = design.Width - .068f;
            float tower = f.Faction == 1 ? -.801f : f.Faction == 2 ? -.243f : .072f;
            float xPod = edge - .032f;
            float zPod = tower - .397f;
            // Aft aviation control room with a projecting roof and satellite terminal.
            b.Hull(Chamfer, xPod, zPod, .082f, .149f, deck - .049f, deck + .092f, f.Plate, Steel);
            b.Hull(Chamfer, xPod, zPod, .09f, .138f, deck + .092f, deck + .14f, Glass, Joint);
            b.Hull(Chamfer, xPod, zPod, .098f, .146f, deck + .14f, deck + .157f, Steel, f.Edge);
            b.Post(xPod, zPod, deck + .157f, deck + .193f, .049f, Joint);
            b.Shell(xPod, f.Badge, f.Edge, .82f,
                (deck + .19f, zPod, .058f, .058f), (deck + .236f, zPod, .071f, .071f),
                (deck + .275f, zPod, .053f, .053f), (deck + .293f, zPod, .022f, .022f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(xPod + .036f * s, zPod - .138f, .004f, .005f, deck + .092f, deck + .14f, f.Edge);
                b.Tube(V(xPod + s * .067f, deck + .157f, zPod + .1f),
                    V(edge - .106f, deck + .204f, tower - .137f), .004f, .004f, Joint, 5);
            }

            // Port landing signal platform. The datum lamps face incoming aircraft.
            float port = -edge - .018f;
            b.Hull(Chamfer, port, -1.108f, .097f, .169f, deck - .087f, deck - .012f, Joint, f.Edge);
            b.Box(port, -1.108f, .076f, .023f, deck - .012f, deck + .071f, Steel);
            b.Box(port, -1.132f, .071f, .006f, deck, deck + .061f, Dark);
            for (int i = -2; i <= 2; i++)
                b.Box(port, -1.14f, .011f, .004f, deck + .027f + i * .011f,
                    deck + .035f + i * .011f, i == 0 ? Lamp : Warning);
            for (int s = -1; s <= 1; s += 2)
                b.Box(port + s * .043f, -1.14f, .024f, .004f, deck + .027f, deck + .035f, f.Core);

            // Liferaft canisters in deck-edge cradles, clear of both elevator openings.
            for (int i = 0; i < 4; i++)
            {
                float z = -.592f + .35f * i;
                b.Box(port, z, .059f, .132f, deck - .076f, deck - .056f, Joint);
                b.Tube(V(port, deck - .02f, z - .12f), V(port, deck - .02f, z + .12f),
                    .036f, .036f, f.Badge, 10, Steel);
                for (int s = -1; s <= 1; s += 2)
                {
                    float band = z + s * .074f;
                    b.Tube(V(port, deck - .02f, band - .008f), V(port, deck - .02f, band + .008f),
                        .039f, .039f, Joint, 10);
                }
            }
        }

        static void TenderWinches(Forge b, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .417f;
                // Towing wire feeds over a stern roller on each side of the open slip.
                b.Tube(V(x - .079f, .498f, -1.311f), V(x + .079f, .498f, -1.311f), .067f, .067f, Steel, 12);
                for (int side = -1; side <= 1; side += 2)
                {
                    float cheek = x + side * .079f;
                    b.Box(cheek, -1.311f, .012f, .077f, .421f, .498f, f.Plate);
                    b.Tube(V(cheek - .012f, .498f, -1.311f), V(cheek + .012f, .498f, -1.311f),
                        .084f, .084f, Joint, 12, Warning);
                    b.Box(cheek, -1.566f, .012f, .031f, .319f, .396f, f.Edge);
                }
                b.Tube(V(x - .074f, .389f, -1.566f), V(x + .074f, .389f, -1.566f), .026f, .026f, Steel);
                b.Tube(V(x, .552f, -1.346f), V(x, .416f, -1.566f), .009f, .009f, Dark, 6);
                float z = s < 0 ? .531f : -.821f;
                float kingpost = x - s * .058f;
                b.Post(kingpost, z, .804f, .965f, .016f, Steel);
                b.Post(kingpost, z, .957f, .982f, .021f, Hot);
                for (int end = -1; end <= 1; end += 2)
                    b.Tube(V(kingpost, .951f, z), V(x + s * (end < 0 ? -.215f : .421f), .794f, z),
                        .007f, .007f, Joint, 5);
            }
        }

        static void SonarOutfit(Spec d, Forge b, Finish f)
        {
            if (d.Building)
            {
                // Project the hydrophones beyond the flotation ring, clear of the scanner.
                bool deep = d.Tier == 2;
                float spread = deep ? .328f : .237f;
                float top = deep ? .493f : .384f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * spread;
                    Vector3 elbow = V(x, top, 1.083f);
                    b.Tube(V(x * .64f, top - .095f, .404f), elbow, .062f, .043f, f.Edge, 6);
                    b.Tube(V(x, .118f, .632f), elbow, .038f, .022f, Steel, 6);
                    b.Post(x, 1.083f, -.154f, top + .032f, .035f, Joint);
                    b.Post(x, 1.083f, top - .079f, top + .049f, .071f, f.Stripe);
                    b.Post(x, 1.083f, top + .049f, top + .064f, .042f, Lamp);
                    b.Post(x, 1.083f, -.19f, .203f, .084f, Dark);
                    for (int i = 0; i < (deep ? 4 : 2); i++)
                    {
                        float y = .184f - i * .078f;
                        b.Post(x, 1.083f, y - .027f, y, .092f, Steel);
                    }
                    // Separate signal lead with a service loop below the boom.
                    Vector3 bend = V(x * .81f, top - .172f, .843f);
                    b.Tube(V(x * .64f, top - .109f, .51f), bend, .014f, .014f, Dark, 5);
                    b.Tube(bend, elbow, .014f, .014f, Dark, 5);
                }
                return;
            }

            // GEU pays out over a low stern roller. The other vessels use a high gantry.
            bool catamaran = f.Faction == 0;
            float reelZ = catamaran ? -.423f : -1.407f;
            float axle = catamaran ? .337f : .278f;
            float radius = catamaran ? .111f : .099f;
            for (int i = -4; i <= 4; i++)
            {
                float x = i * .024f;
                b.Tube(V(x - .009f, axle, reelZ), V(x + .009f, axle, reelZ), radius, radius, Dark, 12);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float end = catamaran ? .216f : .161f;
                b.Tube(V(s * .134f, axle, reelZ), V(s * end, axle, reelZ), .051f, .051f, Steel, 8, Warning);
                if (catamaran)
                {
                    b.Tube(V(s * .259f, .185f, -.707f), V(s * .285f, .34f, -1.012f), .026f, .021f, Steel, 6);
                    continue;
                }
                b.Hull(Chamfer, s * .151f, reelZ, .012f, .067f, .164f, axle + .018f, f.Plate, Steel);
                b.Tube(V(s * .017f, .533f, -1.757f), V(s * .035f, .533f, -1.757f), .063f, .063f, Steel, 10);
            }
            if (catamaran) return;

            b.Tube(V(-.019f, .533f, -1.757f), V(.019f, .533f, -1.757f), .048f, .048f, Joint, 10);
            Vector3 crown = V(0, .58f, -1.757f);
            Vector3 guide = V(0, .545f, -1.805f);
            b.Tube(V(0, axle + .079f, reelZ + .062f), crown, .009f, .009f, Dark, 6);
            b.Tube(crown, guide, .009f, .009f, Dark, 6);
            b.Tube(guide, V(0, -.062f, -2.132f), .009f, .009f, Dark, 6);

            // Ready-use sonobuoy tubes and the operator's weatherproof console.
            b.Hull(Chamfer, 0, -.741f, .195f, .156f, .251f, .343f, Joint, f.Edge);
            int count = f.Faction == 2 ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * .089f;
                b.Post(x, -.804f, .34f, .426f, .039f, Steel);
                b.Post(x, -.804f, .417f, .437f, .042f, f.Stripe);
                b.Post(x, -.804f, .437f, .442f, .029f, Dark);
            }
            b.Box(0, -.664f, .149f, .047f, .339f, .404f, f.Plate);
            b.Box(0, -.712f, .111f, .004f, .361f, .388f, f.Conduit);
            RadioWhip(b, V(-.165f, .337f, -.656f), .242f);
        }

        static void SubmarineOutfit(Design design, Spec d, Forge b, Finish f)
        {
            bool attack = d.Tier == 2;
            float length = design.Length;
            // Route the towed sonar array through the upper rudder, clear of
            // the pump jet. Lockjaw carries the reel in its starboard hull.
            float x = f.Faction == 0 && attack ? .245f : 0;
            (float station, float height) = f.Faction switch
            {
                0 => (.862f, .264f),
                1 => (.885f, .259f),
                2 => (.849f, .223f),
                3 when !attack => (.909f, .298f),
                _ => (.869f, .224f)
            };
            float z = -length * station;
            float radius = attack ? .036f : .043f;
            var rim = f.Faction == 3 ? FieldBronze : Steel;
            b.Loft(x, Joint, f.Edge, .93f,
                (z - .154f, height, .026f, .026f),
                (z - .069f, height, radius, radius),
                (z + .072f, height, radius, radius),
                (z + .169f, height - .027f, .008f, .009f));
            b.Tube(V(x, height, z - .149f), V(x, height, z - .177f), .029f, .027f, rim);
            b.Tube(V(x, height, z - .176f), V(x, height, z - .181f), .018f, .018f, Joint, 8, f.Carbon);

            if (!attack) return;
            // Aft-firing acoustic decoys sit on the fixed stern planes.
            (float offset, float plane) = f.Faction switch
            {
                0 => (.382f, .78f),
                1 => (.227f, .817f),
                2 => (.237f, .805f),
                _ => (.286f, .794f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * offset;
                float pz = -plane * length;
                b.Loft(px, Joint, f.Plate, .89f,
                    (pz - .126f, .031f, .035f, .035f),
                    (pz, .031f, .046f, .046f),
                    (pz + .131f, .022f, .009f, .009f));
                b.Tube(V(px, .031f, pz - .101f), V(px, .031f, pz - .139f), .039f, .036f, rim, 8, f.Carbon);
                b.Tube(V(px, .031f, pz - .138f), V(px, .031f, pz - .143f), .024f, .024f, Joint, 8, f.Edge);
            }
        }

        private static void MissileSubOutfit(Design design, Forge b, Finish f)
        {
            // Seat the rescue bell on the curved foredeck, ahead of the sail or magazine.
            // The towed array pays out above the pump jet through the rudder cap.
            var (bow, deck, stern, fin) = f.Faction switch
            {
                0 => (1.23f, .272f, -.862f, .264f),
                1 => (1.17f, .216f, -.885f, .259f),
                2 => (1.25f, .219f, -.849f, .223f),
                _ => (1.00f, .287f, -.869f, .224f)
            };
            Alloy rim = f.Faction == 3 ? FieldBronze : Steel;
            b.Tube(V(0, deck - .044f, bow), V(0, deck + .013f, bow), .111f, .088f, f.Plate, 12, rim);
            b.Post(0, bow, deck + .012f, deck + .016f, .071f, Joint);
            b.Post(0, bow, deck + .015f, deck + .019f, .058f, f.Edge);
            b.Box(0, bow, .032f, .008f, deck + .018f, deck + .023f, Warning);
            b.Tube(V(-.034f, deck + .018f, bow - .052f), V(.034f, deck + .018f, bow - .052f),
                .009f, .009f, rim, 6);

            float z = stern * design.Length;
            float y = fin - .008f;
            b.Loft(0, Joint, f.Plate, .9f,
                (z - .155f, y, .032f, .032f), (z - .063f, y, .047f, .046f),
                (z + .057f, y, .045f, .044f), (z + .153f, y, .009f, .009f));
            b.Tube(V(0, y, z - .151f), V(0, y, z - .169f), .034f, .032f, rim, 10, f.Edge);
            b.Tube(V(0, y, z - .168f), V(0, y, z - .173f), .023f, .022f, Joint, 10, Dark);
        }
    }
}
