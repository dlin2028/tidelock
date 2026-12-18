using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void BrigadeWaterjet(Forge b, float x, float y, float stern, float r)
        {
            Vector3 lip = V(x, y, stern - .037f);
            b.Tube(lip + Vector3.forward * .19f, lip, r * 1.18f, r, Joint, 12, Steel);
            b.Tube(lip, lip - Vector3.forward * .012f, r * .83f, r * .81f, Steel, 12, Dark);
        }

        private static void BrigadeSponsons(Design design, Spec d, Finish f, float beam, float deck, bool landing)
        {
            Forge b = design.Hull;
            bool carrier = d.Role == Role.Carrier;
            float outboard = beam + (landing ? .042f : carrier ? .063f : .137f);
            if (!landing && !carrier) design.TwinKeels = P(0, outboard);
            design.Width = outboard + .088f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * outboard;
                if (landing)
                {
                    // Shrouded crawler bogies under the amphibious hull. The belt
                    // wraps around the end rollers and runs beneath every wheel.
                    float axle = side * .238f;
                    b.Box(axle, -.13f, .059f, 1.379f, .014f, .139f, Dark);
                    b.Box(axle, -.13f, .074f, 1.379f, .002f, .017f, Joint);
                    b.Box(axle, -.13f, .074f, 1.379f, .125f, .14f, Joint);
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 hub = V(axle, .071f, -1.502f + i * .183f);
                        Vector3 rim = Vector3.right * (side * .073f);
                        if (i is 0 or 15) b.Tube(hub - rim, hub + rim, .069f, .069f, Joint, 12);
                        b.Tube(hub, hub + rim * 1.02f, .058f, .052f, Dark, 10, Steel);
                        b.Tube(hub + rim, hub + rim * 1.09f, .032f, .028f, Joint, 8, f.Plate);
                    }
                    b.Hull(Chamfer, side * beam, -.124f, .058f, 1.475f,
                        .103f, deck - .028f, f.Plate, Joint);
                }
                else
                {
                    // Paired swept box girders carry the outboard pumps. Keep a
                    // short solid platform under the battlecruiser's boat davits.
                    float nose = carrier ? 1.196f : d.Role == Role.Sonar ? .967f : .684f;
                    b.Loft(x, Joint, f.Plate, .46f,
                        (-1.769f, 0, .057f, .091f), (-1.15f, .008f, .078f, .118f),
                        (-.478f, .011f, .072f, .099f), (nose, .078f, .007f, .035f));
                    BrigadeWaterjet(b, x, -.011f, -1.752f, .042f);
                    for (int i = 0; i < 2; i++)
                        b.Box(side * (outboard - .095f), -.97f + i * .683f,
                            .136f, i == 0 ? .151f : .087f, .054f, .118f, f.Plate, side * 21);
                }

                // Low, aft-facing intakes share the folded louvers of Brigade's
                // ground vehicles. Stop aft of the rescue boat and elevator.
                float top = landing ? deck + .032f : carrier ? .196f : .182f;
                float stern = landing ? -1.519f : -1.725f;
                DriveBlade(b, f, side,
                    (stern, outboard + .009f, top - .046f, .047f, .076f),
                    (stern + .119f, outboard, top, .088f, .098f),
                    (stern + .482f, outboard - .008f, top - .018f, .078f, .087f),
                    (stern + .587f, outboard - .029f, top - .072f, .042f, .058f));
            }
        }

        private void BrigadeDiver(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool strategic = d.Role == Role.MissileSub;
            float length = design.Length = strategic ? 1.868f : tier == 2 ? 1.647f : 1.436f;
            if (d.HullLength > 0) design.Profile = V(.76f, .83f, 2 / length);
            float beam = strategic ? .263f : tier == 2 ? .196f : .172f;
            float h = beam * .83f;
            float span = design.Width = tier == 2 ? .449f : beam + .174f;
            b.Loft(0, f.Carbon, f.Plate, .89f,
                (-length, 0, .085f, .085f), (-.72f * length, 0, beam * .79f, h * .76f),
                (-.44f * length, 0, beam, h), (.49f * length, 0, beam, h),
                (.8f * length, 0, beam * .89f, h * .92f),
                (.954f * length, 0, .134f, .096f), (length, 0, .098f, .07f));
            BrigadeWaterjet(b, 0, 0, -length, .081f);
            b.Shell(0, f.Plate, f.Edge, .49f,
                (.014f, -.8f * length, .037f, .218f), (.259f, -.885f * length, .012f, .082f));
            b.Hull(Chamfer, 0, -.817f * length, span * .76f, .104f, -.019f, .018f, Steel, f.Plate);

            // Hard fairings keep the fleet finish above the anechoic tiles.
            var fairing = new Finish(f.Faction, mobile: true, layer: Layer.Naval);
            float sail = strategic ? -.574f : tier == 1 ? -.19f : .364f;
            if (d.Id == "1.submarine1")
                BrigadeDrowseSail(design, h, sail, fairing);
            else if (d.Id == "1.submarine2")
                BrigadeKeeningKnifeSail(design, h, sail, fairing);
            else if (d.Id == "1.missilesub3")
            {
                // Black Telegram's longer sail encloses both fairwater plane roots.
                // Keep the scope on its original axis aft of the missile deck.
                float center = sail - .092f;
                b.Hull(BrigadeSailFoil, 0, center, .098f, .354f, h - .044f, h + .038f, f.Plate, f.Plate, .32f);
                b.Hull(BrigadeSailFoil, 0, center, .066f, .247f, h, h + .134f, fairing.Plate, f.Carbon, .09f);
                b.Hull(BrigadeSailFoil, 0, center, .06f, .225f, h + .132f, h + .14f, f.Stripe, f.Carbon, .04f);
                BrigadeSailFittings(design, h, center, f);
            }
            else
            {
                b.Shell(0, f.Plate, f.Stripe, .54f,
                    (h * .67f, sail, .087f, .318f), (h + .078f, sail - .048f, .056f, .198f),
                    (h + .151f, sail - .093f, .041f, .136f));
                b.Post(0, sail - .08f, h + .149f, h + .226f, .011f, Steel);
                b.Post(0, sail - .179f, h + .146f, h + .206f, .006f, Joint);
                var scope = new Forge();
                scope.Hull(Chamfer, 0, .02f, .031f, .067f, -.009f, .031f, f.Plate, f.Edge);
                scope.Box(0, .087f, .023f, .004f, 0, .021f, Glass);
                Articulate(design, scope, V(0, h + .226f, sail - .08f), Motion.Sweep);

                if (tier == 1)
                    b.Shell(0, Joint, f.Plate, .794f, (.088f, .639f, .131f, .311f),
                        (.157f, .639f, .108f, .26f), (.194f, .639f, .064f, .151f));
            }
            var planes = new Forge();
            float root = tier == 2 ? .045f : beam * .84f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (root + span) * .5f;
                planes.Hull(Chamfer, x, 0, (span - root) * .5f, .098f, -.022f, .019f,
                    Joint, f.Plate, .17f);
                planes.Box(x, 0, .012f, .074f, .019f, .022f, fairing.Edge, s * 16);
                // The pump intakes slope into the narrowing hull behind the
                // sail. Keep the slots clear of the aft steering surfaces.
                float z = -length * (strategic ? .581f : .479f);
                float hood = s * beam * .54f;
                float y = h * (strategic ? .713f : .872f);
                b.Loft(hood, f.Carbon, fairing.Plate, .56f,
                    (z - .223f, y * .73f, .019f, .028f), (z - .087f, y * .891f, .049f, .041f),
                    (z + .112f, y, .055f, .038f), (z + .242f, y, .018f, .009f));
                CoolingSlots(b, V(hood, y * .891f + .041f, z - .087f), V(hood, y + .038f, z + .112f),
                    Vector3.right * .026f, Vector3.right * .031f, Vector3.up * .007f);
                // Flush flank arrays, longer on the hunter.
                float l = tier == 2 ? .824f : .526f;
                b.Loft(s * beam * .906f, Joint, f.Plate, .61f,
                    (-l, .018f, .018f, .024f), (-.76f * l, .02f, .047f, .057f),
                    (.522f * l, .019f, .043f, .05f), (l, .017f, .012f, .022f));
                b.Box(s * beam * .49f, -.376f, .012f, .239f, h * .79f, h * .935f, f.Stripe);
            }
            Vector3 hinge = tier == 2 ? V(0, h + .109f, sail - .061f) : V(0, 0, length * .511f);
            Articulate(design, planes, hinge, Motion.Flap);
            if (strategic)
            {
                b.Hull(Chamfer, 0, .286f, .207f, .49f, h * .63f, h + .023f, Joint, f.Plate);
                BrigadePorts(design, d, 0, V(0, h + .052f, .285f), Vector3.up, .136f, f);
            }
            BrigadePorts(design, d, strategic ? 1 : 0, V(0, -.012f, length + .022f), Vector3.forward, .056f, f);
        }

        // The engines sit in the catamaran hulls. Keep the cooling panels and
        // identification bars visible outboard of the working deck.
        private static void BrigadePontoon(Forge b, Finish f, float x, float length, float w)
        {
            b.Loft(x, f.Carbon, f.Plate, .42f,
                (-length, .007f, w * .76f, .099f), (-length * .76f, 0, w, .145f),
                (.31f * length, .014f, w, .132f), (.703f * length, .022f, w * .693f, .128f),
                (length, .076f, .013f, .066f));
            BrigadeWaterjet(b, x, -.008f, -length, w * .55f);
            b.Hull(Chamfer, x, -.503f * length, w * .88f, length * .376f, .094f, .19f, f.Plate, f.Plate);
            b.Panel(x, -.672f * length, w * .598f, length * .123f, .195f, f);
            b.Box(x, -.339f * length, w * .793f, .031f, .189f, .197f, f.Stripe);
            b.Hull(Wedge, x, .462f * length, w * .83f, length * .445f, .119f, .186f, f.Plate, f.Edge);
            b.Hull(Wedge, x, .468f * length, w * .67f, length * .371f, .183f, .197f, Joint, f.Plate);
            for (int i = 0; i < 3; i++)
                b.Box(x, (.408f + i * .062f) * length, w * (.358f - i * .046f), .007f,
                    .196f, .201f, i == 2 ? f.Stripe : Joint);
        }

        private void BrigadeFlightDeck(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            float deck = World.AircraftDeckLevel(d);
            float lane = World.AircraftDeckSide(d);
            bool twin = d.Tier == 4;
            float width = twin ? .636f : .492f;
            float gallery = width + (twin ? .181f : .042f);
            design.Width = gallery + .193f;
            float end = design.Length - .091f;
            b.Hull(Chamfer, 0, 0, width, end, .083f, deck - .018f, f.Plate, Steel, .043f);
            Runway(b, lane, 0, .245f, end - .059f, deck, f);
            if (twin) Runway(b, -lane, 0, .245f, end - .059f, deck, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = s * (width - .039f);
                if (twin) ServiceDecks(design, d, b, f, s, width, -.81f, .283f, deck - .127f, 2);
                BrigadeRail(b, d, edge, deck - .018f, -1.434f, -.784f);
                BrigadeRail(b, d, edge, deck - .018f, .991f, 1.412f);
                for (int i = 0; i < 6; i++)
                    b.Box(edge, -1.356f + i * .104f, .019f, .008f, deck - .019f, deck - .011f, Warning);
            }
            // Put the rack on a starboard gallery so even its rotating parts
            // stay outside the marked deck and the moving factory equipment.
            b.Hull(Chamfer, gallery, .677f, .193f, .269f, .096f, deck + .021f, f.Plate, Joint);
            BrigadeRack(design, d, 0, V(gallery, deck + .17f, .677f), .042f, f, deck + .021f);
            if (d.Id == "1.carrier4")
                BelowTheWakeIsland(design, d, f);
            else
            {
                float strip = twin ? 0 : .321f;
                ShipIsland(design, V(strip, deck - .023f, -.402f), twin ? .059f : .097f, .156f, 1, f, true);
                if (!twin)
                    b.Panel(strip, -1.112f, .097f, .276f, deck - .009f, f);
            }
        }

        private static void BrigadeHydrofoil(Design design, Finish f)
        {
            Forge b = design.Hull;
            design.Width = .621f;
            float l = design.Length;
            b.Loft(0, f.Carbon, f.Plate, .443f, (-l, .031f, .251f, .126f),
                (-.571f * l, .015f, .327f, .159f), (.227f * l, .026f, .259f, .147f),
                (.715f * l, .049f, .182f, .117f), (l, .041f, .094f, .084f));
            b.Hull(Chamfer, 0, -.252f, .224f, .974f, .127f, .193f, f.Plate, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                BrigadeWaterjet(b, s * .163f, -.004f, -l, .082f);
                b.Hull(Chamfer, s * .232f, -.838f, .107f, .454f, .125f, .241f, Joint, f.Plate);
                b.Panel(s * .232f, -.832f, .068f, .224f, .247f, f);
                b.Box(s * .232f, -.519f, .091f, .056f, .24f, .245f, f.Stripe);
                float z = s * .731f;
                b.Hull(Chamfer, 0, z, s > 0 ? .501f : .621f, .099f, -.255f, -.221f, Steel, f.Plate);
                for (int side = -1; side <= 1; side += 2)
                    b.Tube(V(side * .194f, .042f, z), V(side * .411f, -.241f, z), .067f, .043f, Steel, 6);
            }
        }

        private void BrigadeFlotilla(Design design, Spec d, int tier, Finish f)
        {
            if (d.Layer == Layer.Sub)
            {
                BrigadeDiver(design, d, tier, f);
                return;
            }
            Forge b = design.Hull;
            bool amphibious = d.Layer == Layer.Amphibious;
            bool cordon = d.Id == "1.battleship3";
            bool carrier = d.Role == Role.Carrier;
            bool listener = d.Role == Role.Sonar;
            bool foil = d.Role == Role.Battlecruiser;
            bool screen = d.Role == Role.Cruiser;
            float length = design.Length = d.Role switch
            {
                Role.Carrier => 1.942f, Role.Battlecruiser => 1.817f, Role.Sonar => 1.293f,
                Role.Destroyer => cordon ? 1.824f : 1.652f, _ => 1.583f
            };
            if (d.HullLength > 0) design.Profile.z = 2 / length;
            float deck = .193f;
            if (foil) BrigadeHydrofoil(design, f);
            else if (amphibious)
            {
                // Sealed landing hull between two driven tracks. The lower half
                // of the tracks and the keel ride below water when afloat.
                GroundFrame frame = GroundFrame.For(Role.Heavy, tier, 1);
                Treads(design, frame, d, f);
                design.Width = cordon ? .94f : frame.Axle + frame.Belt + .069f;
                design.Draft = .21f;
                deck = frame.Deck + .091f;
                float w = frame.Axle - .023f;
                b.Loft(0, Joint, f.Plate, .362f, (-length * .919f, .278f, w * .66f, .119f),
                    (-length * .646f, .31f, w, .199f), (length * .597f, .307f, w, .204f),
                    (length, .328f, w * .44f, .098f));
                b.Hull(Chamfer, 0, 0, w * .897f, length * .751f, .416f, deck, f.Plate, f.Plate);
                for (int s = -1; s <= 1; s += 2)
                {
                    BrigadeWaterjet(b, s * .177f, .214f, -length * .916f, .092f);
                    b.Panel(s * w * .659f, -.643f, .085f, .26f, deck + .009f, f);
                    if (!cordon) continue;
                    // Outboard buoyancy tanks support the heavier blockade deck.
                    b.Loft(.822f * s, Joint, f.Plate, .56f,
                        (-1.309f, .329f, .079f, .097f), (-.972f, .302f, .118f, .157f),
                        (.591f, .302f, .118f, .157f), (1.171f, .376f, .052f, .067f));
                    for (int end = -1; end <= 1; end += 2)
                        b.Hull(Chamfer, .693f * s, -.21f + end * .648f, .259f, .093f,
                            .416f, deck - .042f, f.Plate, end < 0 ? f.Stripe : f.Edge);
                    b.Hull(Chamfer, s * .469f, .48f, .152f, .615f, deck - .139f, deck + .043f, Joint, f.Plate);
                    for (int j = -1; j <= 1; j++)
                        b.Box(s * .469f, .48f + j * .312f, .119f, .142f, deck + .039f, deck + .068f, j == 1 ? f.Stripe : Steel);
                }
                if (cordon)
                    b.Hull(Circle12, 0, -.496f, .147f, .147f, deck - .013f, deck + .236f, f.Plate, f.Edge);
            }
            else
            {
                float x = d.Role switch
                {
                    Role.Sonar => .578f, Role.Carrier => tier == 4 ? .598f : .456f,
                    Role.Cruiser => .391f, _ => .279f
                };
                float w = carrier ? .151f : screen ? .139f : .106f;
                design.Width = x + w;
                design.TwinKeels = P(0, x);
                for (int s = -1; s <= 1; s += 2)
                {
                    BrigadePontoon(b, f, s * x, length, w);
                    if (listener)
                    {
                        b.Post(s * x, .324f, -.321f, .229f, .068f, Steel);
                        b.Tube(V(s * x, -.278f, .324f), V(s * x, -.366f, .324f), .12f, .092f, f.Plate, 10, Dark);
                        b.Hull(Circle8, s * x, .324f, .107f, .107f, .18f, .261f, f.Plate, f.Edge);
                    }
                    if (carrier) continue;
                    BrigadeRail(b, d, s * (x + .678f * w), .19f, -.743f * length, -.437f * length);
                    float z = s * length * .419f;
                    b.Hull(Chamfer, 0, z, x + w * .28f, listener ? .104f : .161f, .081f, .172f, Joint, f.Plate);
                }
                if (carrier) BrigadeFlightDeck(design, d, f);
                else
                {
                    float beam = listener ? .189f : screen ? .303f : .211f;
                    b.Loft(0, Joint, f.Plate, .416f, (-length * .839f, .064f, beam * .64f, .104f),
                        (-length * .552f, .106f, beam, .083f), (.54f * length, .11f, beam, .072f),
                        (.915f * length, .082f, beam * .415f, .101f));
                    b.Hull(Chamfer, 0, -.034f, beam, length * .696f, .13f, deck, f.Plate, f.Plate);
                }
            }
            if (!carrier)
            {
                // Offset the bridge on pickets with an all-around bow rack.
                float offset = screen ? -.367f : d.Role == Role.Frigate ? -.225f : 0;
                ShipIsland(design, V(offset, deck, listener ? -.324f : .009f),
                    amphibious ? .145f : screen ? .099f : .116f,
                    screen ? .27f : amphibious && !cordon ? .126f : .174f, 1, f, !screen);
            }
            if (screen)
            {
                // The port radome balances the independent starboard mount.
                b.Hull(Chamfer, -.316f, -.413f, .172f, .217f, .143f, .282f, f.Plate, Joint);
                b.Shell(-.316f, f.Plate, f.Edge, .94f, (.276f, -.413f, .141f, .141f),
                    (.398f, -.413f, .133f, .133f), (.481f, -.413f, .074f, .074f));
            }
            if (listener)
            {
                b.Hull(Circle12, 0, .329f, .202f, .202f, deck, deck + .046f, Steel, Joint);
                b.Shell(0, f.Plate, f.Edge, 1, (deck + .041f, .329f, .19f, .19f),
                    (deck + .167f, .329f, .161f, .161f), (deck + .226f, .329f, .076f, .076f));
            }
            for (int i = carrier ? 1 : 0; i < d.Guns.Length; i++)
            {
                if (d.Guns[i].Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo)
                {
                    bool forward = d.Guns[i].Kind == ShotKind.Torpedo;
                    float z = forward ? length + .016f : -.866f * length;
                    float y = amphibious ? .243f : .022f;
                    if (!amphibious)
                        b.Hull(Chamfer, 0, z * .845f, carrier ? .276f : .177f, .131f * length, -.065f, .138f, Joint, f.Plate);
                    BrigadePorts(design, d, i, V(0, y, z), forward ? Vector3.forward : Vector3.back, .062f, f);
                }
                else
                {
                    Vector3 pivot = i switch
                    {
                        0 => V(0, deck + (cordon ? .294f : .213f), length * .501f),
                        // Seat the side pods on the pontoon crossbeam and
                        // starboard hull, clear of the bow assembly's full turn.
                        1 when cordon => V(-.693f, deck + .407f, .438f),
                        1 when screen => V(.316f, deck + .209f, -.413f),
                        2 when cordon => V(0, deck + .469f, -.496f),
                        3 when screen => V(.391f, deck + .231f, .297f),
                        _ => V(.261f, deck + .24f, -length * .655f)
                    };
                    BrigadeRack(design, d, i, pivot, i > 0 ? .042f : .064f, f,
                        cordon && i == 2 ? deck + .236f : deck - .018f);
                }
            }
        }
    }
}
