using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void BattleshipOutfit(Design design, Spec d, Forge b, Finish f)
        {
            // Earlier recordings used different bridges and turret positions.
            if (d.HullLength <= 0) return;
            switch (f.Faction)
            {
                case 0 when d.MainBattery != null: GeuBattleshipOutfit(b, f, ServiceHeight(d, design.Profile.y)); break;
                case 1: BrigadeBattleshipOutfit(design, b, f, ServiceHeight(d, design.Profile.y)); break;
                case 2: IskurBattleshipOutfit(b, f); break;
                case 3: XebyllBattleshipOutfit(design, b, f); break;
            }
        }

        static void GeuBattleshipOutfit(Forge b, Finish f, float rail)
        {
            // Cantilevered flag deck over the navigation bridge, with an
            // enclosed spotting station and a long-base optical rangefinder.
            const float bridge = -.146f;
            b.Hull(Chamfer, 0, bridge, .235f, .156f, .603f, .628f, Joint, Steel);
            b.Hull(Chamfer, 0, bridge, .361f, .154f, .626f, .647f, f.Plate, f.Edge);
            GeuCab(b, f, 0, bridge, .645f, .202f, .116f, .113f, .041f);
            b.Hull(Chamfer, 0, bridge, .157f, .09f, .757f, .782f, Joint, f.Edge);
            b.Post(0, bridge, .779f, .815f, .084f, Steel);
            b.Hull(Chamfer, 0, bridge, .109f, .074f, .806f, .895f, f.Plate, f.Edge);
            b.Tube(V(-.258f, .853f, bridge), V(.258f, .853f, bridge), .031f, .031f, Joint, 8);
            SightHead(b, f, V(0, .893f, bridge), .079f);

            // Yardarm coordinates on the existing GeuForemast. Keep the
            // signal halyards and aerials below the rotating search antenna.
            const float mast = HinterlandMast;
            for (int s = -1; s <= 1; s += 2)
            {
                float wing = s * .328f;
                b.Tube(V(s * .206f, .467f, bridge), V(wing, .635f, bridge), .021f, .015f, Steel, 6);
                GeuCatwalk(b, wing, -.262f, -.034f, .646f, rail);
                b.Box(s * .274f, -.03f, .054f, .014f, .645f, .707f, f.Plate);
                b.Box(s * .274f, -.015f, .042f, .004f, .682f, .697f, Glass);
                b.Box(s * .317f, -.024f, .015f, .011f, .703f, .716f, Lamp);
                float eye = s * .239f;
                b.Hull(Chamfer, eye, bridge, .046f, .043f, .809f, .898f, Steel, f.Plate);
                b.Tube(V(eye, .853f, -.11f), V(eye, .853f, -.083f), .032f, .029f, Dark, 10, Glass);
                b.Box(eye, -.102f, .035f, .027f, .884f, .894f, f.Edge);
                b.Box(s * .144f, bridge, .014f, .033f, .823f, .883f, f.Stripe);

                // Aerial downlead to a ceramic terminal on the outer bridge wing.
                Vector3 yard = V(s * .219f, .852f, mast);
                Vector3 lead = V(s * .28f, .716f, -.247f);
                b.Post(lead.x, lead.z, .644f, .681f, .016f, Joint);
                b.Post(lead.x, lead.z, .679f, lead.y, .011f, f.Badge);
                b.Tube(yard, lead, .003f, .003f, Dark, 5);

                // Flat antenna panels on braced outboard sponsons.
                // The centerline stays clear for the after gun director.
                float x = s * .47f;
                const float z = -.583f;
                b.Hull(Chamfer, x, z, .104f, .088f, .179f, .336f, Joint, f.Plate);
                b.Hull(Chamfer, x, z, .081f, .068f, .334f, .607f, f.Plate, Steel);
                b.Box(x, z, .094f, .072f, .601f, .622f, Steel);
                b.Box(x, z, .023f, .036f, .62f, .713f, Joint);
                b.Hull(Chamfer, x, z, .043f, .102f, .647f, .762f, f.Edge, f.Badge);
                b.Box(x + s * .043f, z, .005f, .089f, .656f, .746f, Dark);
                for (int tile = -1; tile <= 1; tile++)
                    b.Box(x + s * .049f, z + tile * .056f, .003f, .025f, .663f, .739f, Steel);
                b.Tube(V(s * .38f, .329f, z), V(x, .609f, z), .017f, .011f, Steel, 6);
                for (int i = 0; i < 4; i++)
                    b.Box(x + s * .081f, z, .008f, .042f,
                        .391f + .029f * i, .404f + .029f * i, Joint);

                // Suspended wire with an end insulator and a separate VHF whip.
                Vector3 tip = V(s * .547f, .899f, z);
                b.Post(tip.x, z, .616f, tip.y, .009f, Steel);
                RadioWhip(b, tip, s < 0 ? .18f : .123f);
                Vector3 bend = V(s * .389f, .81f, -.538f);
                Vector3 collar = Vector3.Lerp(bend, tip, .78f);
                b.Tube(yard, bend, .003f, .003f, Dark, 5);
                b.Tube(bend, tip, .003f, .003f, Dark, 5);
                b.Tube(collar, Vector3.Lerp(bend, tip, .91f), .008f, .008f, f.Badge, 6);

                // Enclosed life rafts in paired release cradles along each hull.
                for (int i = 0; i < 2; i++)
                {
                    float station = .025f + .226f * i;
                    b.Box(x, station, .056f, .092f, .19f, .231f, Steel);
                    Vector3 At(float offset) => V(x, .267f, station + offset);
                    b.Tube(At(-.087f), At(.087f), .049f, .049f, f.Badge, 10, f.Edge);
                    for (int end = -1; end <= 1; end += 2)
                        b.Tube(At(end * .047f), At(end * .059f), .052f, .052f, Joint, 10);
                }
            }
        }

        static void BrigadeBattleshipOutfit(Design design, Forge b, Finish f, float rail)
        {
            float water = design.Draft;
            Alloy bronze = f.Edge.Shade(1.17f);
            Alloy casing = f.Plate.Shade(1.35f);
            Vector3 At(float x, float y, float z) => V(x, water + y, z);

            // A second mast rises in the gap between the rotating foremast and the raked uptake.
            const float mast = -.389f;
            b.Shell(0, f.Plate, bronze, .43f,
                (water + .206f, mast, .137f, .084f), (water + .369f, mast, .095f, .061f),
                (water + .458f, mast, .058f, .047f));
            b.Hull(Chamfer, 0, mast, .117f, .069f, water + .451f, water + .469f, bronze, Steel);
            b.Tube(At(0, .465f, mast), At(0, .767f, mast), .022f, .007f, Joint, 8);
            b.Box(0, mast, .192f, .013f, water + .605f, water + .62f, casing);
            b.Box(0, mast, .104f, .009f, water + .704f, water + .717f, bronze);
            b.Post(0, mast, water + .744f, water + .781f, .013f, Steel);
            b.Post(0, mast, water + .78f, water + .796f, .01f, Hot);

            for (int s = -1; s <= 1; s += 2)
            {
                // Two glazed control levels overlook the tracked sponsons. The lower
                // gallery projects beyond the upper sill to give the lookouts a walkway.
                float x = s * .214f;
                b.Shell(x, f.Plate, casing, .42f,
                    (water + .194f, -.077f, .072f, .186f),
                    (water + .266f, -.079f, .076f, .156f));
                b.Hull(Chamfer, x, -.079f, .071f, .149f, water + .262f, water + .3f, Glass, Joint);
                b.Hull(Chamfer, x, -.079f, .097f, .17f, water + .298f, water + .314f, bronze, f.Plate);
                b.Hull(Chamfer, x, -.089f, .058f, .128f, water + .313f, water + .349f, f.Plate, f.Stripe);
                b.Hull(Chamfer, x, -.089f, .056f, .122f, water + .348f, water + .381f, Glass, Steel);
                b.Hull(Chamfer, x, -.089f, .067f, .135f, water + .379f, water + .393f, bronze, casing);
                for (int i = -2; i <= 2; ++i)
                {
                    float z = -.084f + i * .045f;
                    b.Box(s * .285f, z, .004f, .004f, water + .263f, water + .299f, Joint);
                    b.Box(s * .27f, z, .004f, .004f, water + .347f, water + .382f, f.Plate);
                }
                GeuCatwalk(b, s * .307f, -.202f, .043f, water + .314f, rail);
                b.Box(x, .045f, .022f, .004f, water + .381f, water + .391f, s < 0 ? Hot : f.Core);

                // Satellite terminals and paired bearing receivers above the bridge wings.
                b.Post(x, -.063f, water + .392f, water + .416f, .044f, Joint);
                b.Shell(x, casing, bronze, .95f,
                    (water + .413f, -.063f, .046f, .046f), (water + .45f, -.063f, .055f, .055f),
                    (water + .477f, -.063f, .044f, .044f), (water + .495f, -.063f, .021f, .021f));
                b.Post(x, -.063f, water + .426f, water + .435f, .054f, f.Stripe);
                b.Tube(At(.082f * s, .466f, mast), At(.012f * s, .694f, mast), .009f, .005f, Steel, 6);
                b.Tube(At(0, .515f, mast), At(.159f * s, .612f, mast), .008f, .005f, bronze, 5);
                b.Post(.175f * s, mast, water + .614f, water + .659f, .023f, Joint);
                b.Post(.175f * s, mast, water + .635f, water + .655f, .024f, bronze);
                RadioWhip(b, At(.096f * s, .716f, mast), s < 0 ? .136f : .094f, .05f);

                // Insulated aerials run from the yard ends down to the wing feedthroughs.
                b.Post(x, -.185f, water + .39f, water + .444f, .009f, Steel);
                Vector3 foot = At(x, .443f, -.185f);
                Vector3 end = At(.19f * s, .611f, mast);
                Vector3 previous = foot;
                for (int i = 1; i <= 6; ++i)
                {
                    float t = i / 6f;
                    Vector3 next = Vector3.Lerp(foot, end, t) + Vector3.down * (.088f * t * (1 - t));
                    b.Tube(previous, next, .0024f, .0024f, Dark, 5);
                    if (i == 2 || i == 6)
                        b.Tube(previous, Vector3.Lerp(previous, next, .48f), .005f, .005f, bronze, 6);
                    previous = next;
                }

                // Spray louvers and riser pipes on the outboard faces of the funnel.
                b.Hull(Chamfer, s * .155f, -.594f, .047f, .111f, water + .205f, water + .317f, f.Plate, casing);
                b.Box(s * .202f, -.594f, .003f, .076f, water + .227f, water + .304f, Joint);
                for (int i = 0; i < 4; ++i)
                {
                    float h = water + .235f + i * .018f;
                    b.Box(s * .207f, -.594f, .006f, .076f, h, h + .006f, bronze);
                }
                b.Tube(At(.162f * s, .316f, -.524f), At(.162f * s, .405f, -.587f), .015f, .015f, Steel, 8);
                b.Post(.162f * s, -.587f, water + .398f, water + .429f, .019f, bronze);
                b.Post(.162f * s, -.587f, water + .428f, water + .431f, .014f, Dark);
            }
        }

        private void PrizeAngleSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Seat the existing flag deck on the armored citadel.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.053f, .21f, .354f),
                (.232f, -.036f, .203f, .319f));

            // Navigation bridge above the flag deck, set back from the forward launcher.
            Deckhouse(b, f.Plate, Steel, (.303f, -.027f, .202f, .229f),
                (.432f, -.035f, .167f, .184f));
            b.Hull(Chamfer, 0, .025f, .212f, .14f, .42f, .441f, Joint, f.Edge);
            Deckhouse(b, Glass, Joint, (.441f, .025f, .174f, .115f), (.485f, .033f, .185f, .126f));
            b.Hull(Chamfer, 0, .033f, .198f, .14f, .484f, .5f, Steel, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .041f, .441f, .14f), V(i * .044f, .485f, .159f), .004f, .004f, f.Edge, 4);

            // The rotating director sits forward of the two shoulder arrays.
            const float mast = -.179f;
            Deckhouse(b, f.Plate, Steel, (.396f, -.154f, .135f, .108f), (.617f, mast, .083f, .071f));
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .09f, mast, .011f, .044f, .546f, .606f, Joint);
                RadioWhip(b, V(side * .155f, .498f, -.034f), .143f);
            }
            var director = new Forge();
            director.Hull(Chamfer, 0, 0, .089f, .044f, 0, .05f, f.Edge, f.Plate);
            director.Box(0, .044f, .062f, .004f, .009f, .041f, Glass);
            Articulate(design, director, V(0, .617f, mast), Motion.Sweep);

            // Aft-raked uptake between the aerial stays.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.523f, .161f, .197f),
                (.394f, -.563f, .121f, .123f));
            b.Hull(Chamfer, 0, -.563f, .126f, .13f, .388f, .423f, Joint, Steel);
            b.Box(0, -.563f, .096f, .098f, .422f, .426f, Dark);
            for (int i = -3; i <= 3; i++)
                b.Box(0, -.563f + i * .028f, .098f, .004f, .425f, .435f, Steel);
        }

        static void IskurBattleshipOutfit(Forge b, Finish f)
        {
            // Flag deck wraps the tapered lower story of the navigation bridge.
            // Stop short of the elevated air defence mount at z = .465.
            b.Hull(Chamfer, 0, -.008f, .246f, .303f, .229f, .248f, Steel, f.Plate);
            b.Hull(Chamfer, 0, -.008f, .212f, .286f, .247f, .288f, Glass, f.Carbon, .04f);
            b.Hull(Chamfer, 0, -.008f, .229f, .296f, .286f, .305f, f.Edge, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Box(i * .043f, .278f, .004f, .006f, .247f, .288f, Steel);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -4; i <= 4; i++)
                    b.Box(side * .212f, i * .045f, .005f, .004f, .247f, .288f, Steel);
                for (int i = -2; i <= 2; i++)
                    b.Post(side * .236f, i * .089f, .243f, .278f, .003f, Steel);
                b.Tube(V(side * .236f, .278f, -.178f), V(side * .236f, .278f, .178f), .003f, .003f, Steel, 5);

                // Twin stations on the deckhouse shoulders, between the rotating
                // foremast director and the uptake. The davits stay outboard.
                float x = side * .164f;
                const float mastZ = -.345f;
                b.Hull(Chamfer, x, -.317f, .054f, .083f, .198f, .332f, f.Edge, f.Plate);
                b.Hull(Chamfer, x, -.317f, .066f, .089f, .327f, .341f, f.Stripe, f.Plate);
                b.Hull(Chamfer, x, -.32f, .054f, .074f, .339f, .381f, Glass, f.Carbon);
                b.Hull(Chamfer, x, -.32f, .067f, .084f, .379f, .395f, Steel, f.Plate);
                for (int i = -1; i <= 1; i++)
                {
                    float z = -.318f + i * .037f;
                    b.Tube(V(x + side * .048f, .34f, z), V(x + side * .058f, .381f, z),
                        .004f, .004f, f.Edge, 5);
                    b.Box(x + side * .051f, z, .006f, .011f, .26f, .289f, f.Carbon);
                }

                Vector3 head = V(x, .559f, mastZ);
                for (int leg = -1; leg <= 1; leg += 2)
                    b.Tube(V(x + leg * .041f, .39f, -.276f), head, .011f, .007f, f.Edge, 6);
                b.Tube(V(x, .39f, -.379f), head, .019f, .012f, f.Plate, 8);
                b.Hull(Chamfer, x, mastZ, .091f, .019f, .54f, .559f, f.Edge, f.Badge);
                b.Post(x + side * .078f, mastZ, .555f, .579f, .008f, f.Core);

                // The insulated stays run past the sides of the funnel to
                // separate stanchions ahead of the stern secondary battery.
                float post = side * .181f;
                b.Post(post, -.753f, .193f, .331f, .011f, Steel);
                b.Post(post, -.753f, .323f, .341f, .014f, f.Badge);
                Vector3 start = V(x + side * .066f, .546f, mastZ);
                Vector3 end = V(post, .337f, -.753f);
                Vector3 Stay(float t) => Vector3.Lerp(start, end, t) + Vector3.down * (.102f * t * (1 - t));
                Vector3 previous = start;
                for (int i = 1; i <= 6; i++)
                {
                    Vector3 next = Stay(i / 6f);
                    b.Tube(previous, next, .003f, .003f, Joint, 5);
                    previous = next;
                }
                b.Tube(Stay(.84f), Stay(.91f), .008f, .008f, f.Badge, 6);

                b.Post(x, mastZ, .555f, .598f, .017f, Steel);
                if (side < 0)
                {
                    // Port air-search array with a segmented aperture and IFF bar.
                    b.Box(x, mastZ, .096f, .016f, .587f, .651f, f.Edge);
                    for (int i = -3; i <= 3; i++)
                        b.Box(x + i * .025f, -.327f, .011f, .004f, .594f, .644f, Glass);
                    b.Box(x, -.364f, .082f, .005f, .615f, .625f, Steel);
                    b.Post(x, mastZ, .649f, .672f, .008f, Steel);
                    b.Box(x, mastZ, .064f, .009f, .67f, .681f, f.Stripe);
                }
                else
                {
                    // Starboard satellite terminal under a faceted weather cover.
                    b.Post(x, mastZ, .578f, .597f, .053f, f.Badge);
                    b.Shell(x, f.Plate, f.Plate, 1f, (.596f, mastZ, .047f, .047f),
                        (.624f, mastZ, .061f, .061f), (.656f, mastZ, .053f, .053f),
                        (.678f, mastZ, .032f, .032f), (.685f, mastZ, .01f, .01f));
                }
            }
        }

        // Black Caldera. Keep the signal house to starboard of the aft battery
        // and step its forward wall back from the bridge's revolving scanner.
        static void XebyllBattleshipOutfit(Design design, Forge b, Finish f)
        {
            const float x = .218f, z = -.552f;
            float aspect = design.Profile.x / design.Profile.z;
            Vector3 At(float dx, float y, float dz = 0) => V(x + dx, y, z + dz);

            b.Shell(x, f.Plate, FieldBronze, .78f,
                (.214f, -.508f, .164f, .169f), (.331f, -.511f, .146f, .143f),
                (.414f, z, .117f, .085f), (.561f, z, .084f, .074f));

            // An aft-facing control room overlooks the diver bays. The upper
            // gallery carries a narrower bank of wraparound observation windows.
            for (int level = 0; level < 2; level++)
            {
                float y = .402f + level * .114f;
                float w = .144f - level * .03f;
                float depth = .101f - level * .022f;
                b.Hull(Chamfer, x, z, w, depth, y - .012f, y + .009f, Joint, FieldBronze);
                b.Hull(Chamfer, x, z, w * .9f, depth * .94f, y + .008f, y + .043f, f.Plate, Steel);
                b.Hull(Chamfer, x, z, w * .92f, depth * .96f, y + .042f, y + .072f, FieldGlass, Dark);
                b.Hull(Chamfer, x, z, w, depth, y + .071f, y + .085f, FieldBronze, f.Edge);
                for (int pane = -2; pane <= 2; pane++)
                    b.Box(x + pane * w * .29f, z - depth * .956f, .004f, .005f,
                        y + .039f, y + .074f, Steel);
                for (int side = -1; side <= 1; side += 2)
                    for (int pane = -1; pane <= 1; pane++)
                        b.Box(x + side * w * .916f, z + pane * depth * .42f, .005f, .004f,
                            y + .039f, y + .074f, f.Carbon);
            }

            // A raked, split mast carries the long-range array over the two
            // satellite terminals. Its bronze spines echo the diver-bay gills.
            b.Shell(x, f.Carbon, FieldBronze, .82f,
                (.596f, z, .074f, .051f), (.702f, z - .019f, .049f, .036f),
                (.833f, z - .041f, .025f, .021f));
            b.Hull(Chamfer, x, z - .041f, .128f, .025f, .793f, .868f, f.Plate, FieldBronze);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(At(.089f * s, .598f), At(.074f * s, .734f, -.031f),
                    At(.021f * s, .821f, -.04f), .018f, .014f, f, f.Stripe, Vector3.back, .58f);
                float face = z - .041f + s * .025f;
                b.Box(x, face, .098f, .003f, .801f, .858f, Dark);
                for (int column = -3; column <= 3; column++)
                    b.Box(x + column * .027f, face + s * .004f, .011f, .002f,
                        .807f, .852f, column == 0 ? f.Conduit : FieldGlass);

                float wing = s * .157f;
                b.Tube(At(.058f * s, .483f), At(wing, .563f), .016f, .011f, Joint, 6);
                b.Tube(At(.067f * s, .564f), At(.214f * s, .564f), .018f, .013f, FieldBronze, 6);
                b.Post(x + wing, z, .56f, .598f, .026f, Joint);
                b.Shell(x + wing, f.Edge, Steel, 1,
                    (.59f, z, .032f, .032f * aspect), (.611f, z, .043f, .043f * aspect),
                    (.635f, z, .039f, .039f * aspect), (.651f, z, .024f, .024f * aspect),
                    (.657f, z, .009f, .009f * aspect));

                // Insulated signal leads droop from the upper yard to the
                // outboard sockets, clear of the radome shoulders.
                Vector3 socket = At(.214f * s, .58f);
                b.Tube(At(.214f * s, .559f), socket, .01f, .008f, Steel, 6);
                Vector3 yard = At(.137f * s, .744f, -.029f);
                b.Tube(At(0, .739f, -.026f), yard, .011f, .006f, Steel, 6);
                Vector3 previous = yard;
                for (int k = 1; k <= 5; k++)
                {
                    float t = k * .2f;
                    Vector3 next = Vector3.Lerp(yard, socket, t) + V(s * .079f, -.047f, -.097f) * (t * (1 - t));
                    b.Tube(previous, next, .0028f, .0028f, k == 1 ? FieldBronze : FieldRubber, 5);
                    previous = next;
                }
                RadioWhip(b, yard, s > 0 ? .174f : .126f);
            }
            b.Post(x, z - .041f, .867f, .895f, .013f, Joint);
            b.Post(x, z - .041f, .894f, .909f, .01f, Hot);
        }
    }
}
