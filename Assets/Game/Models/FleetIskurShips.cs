using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void IskurCarrierKeels(Design design, Spec d, Finish f, float width, float deck)
        {
            Forge b = design.Hull;
            float spread = width + .114f;
            design.Width = spread + .123f;
            design.TwinKeels = P(0, spread);
            for (int s = -1; s <= 1; s += 2)
            {
                // Long Beam's hangar spans the gap between two wave-piercing
                // hulls. The inclined supports meet at the submerged foil roots.
                float x = s * spread;
                b.Loft(x, f.Carbon, f.Plate, .59f,
                    (-1.953f, 0, .078f, .113f), (-1.538f, 0, .117f, .154f),
                    (.644f, .002f, .123f, .168f), (1.467f, .018f, .093f, .135f),
                    (1.947f, .041f, .014f, .079f));
                MarineJet(b, x, -.022f, -1.971f, .06f, f.Edge);
                for (int i = -1; i <= 1; i++)
                {
                    float z = i * 1.236f;
                    IskurFork(b, f, V(s * .323f, deck + .024f, z + .237f), V(x, .102f, z),
                        V(s * .342f, deck + .021f, z - .266f), .093f);
                    IskurCover(b, f, x, z, .092f, .279f, .109f, .19f);
                    IskurHatch(b, f, x, z, .191f, .018f);
                    IskurDeckRail(b, x + s * .063f, .19f, z - .188f, z + .188f, d.Radius);
                }
            }
            for (int i = -1; i <= 1; i += 2)
            {
                // Deep transverse girders under the aircraft lifts carry the
                // deck load down to the two keels between the forked braces.
                float z = i * .692f;
                b.Hull(Chamfer, 0, z, spread + .016f, .112f, .101f, deck + .004f, Joint, f.Plate);
                b.Hull(Chamfer, 0, z, spread + .012f, .13f, deck - .019f, deck + .009f, f.Edge, f.Plate);
                b.Hull(Chamfer, 0, i * 1.184f, spread + .042f, .083f, -.154f, -.113f, Joint, f.Plate);
            }
        }

        private static void IskurStabilizers(Design design, Spec d, Finish f, float beam, float deck)
        {
            Forge b = design.Hull;
            // Keep the instrument floats clear of the bow tubes and the
            // cruiser's tracking pedestals. Hydroline needs a longer baseline.
            bool foil = d.Role == Role.Battlecruiser;
            bool sounder = d.Role == Role.Sonar;
            float spread = beam + (sounder ? .237f : foil ? .187f : d.Role == Role.Battleship ? .203f : .142f);
            float z = foil ? -.85f : sounder ? .196f : d.Role == Role.Cruiser ? -.995f : -.36f;
            float length = foil ? .918f : sounder ? .623f : d.Tier == 3 ? .691f : .464f;
            if (foil) design.TwinKeels = P(0, spread);
            design.Width = spread + .068f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * spread;
                b.Loft(x, Joint, f.Plate, .623f, (z - length, .018f, .026f, .047f),
                    (z - length * .54f, .026f, .062f, .094f),
                    (z + length * .31f, .029f, .068f, .087f),
                    (z + length, .059f, .011f, .041f));
                for (int end = -1; end <= 1; end += 2)
                {
                    float mount = z + end * length * .38f;
                    IskurSpar(b, f, V(s * (beam - .031f), deck - .053f, mount + .103f),
                        V(x, .081f, mount), .072f, .037f, .037f);
                }
                if (foil)
                {
                    b.Hull(Chamfer, s * .313f, -.961f, .112f, .241f, .067f, .118f, Joint, f.Plate);
                    MarineJet(b, x, .008f, z - length - .016f, .025f, f.Edge);
                }
                // Flush receivers face outboard through the dark acoustic window.
                float half = length * .235f;
                IskurCover(b, f, x, z, .057f, half * 1.46f, .079f, .146f);
                b.Hull(Chamfer, x, z, .038f, half, .144f, .152f, f.Edge, Glass);
                int sensors = sounder ? 7 : 3;
                for (int i = 0; i < sensors; i++)
                    b.Box(x, z + half * ((2f * i + 1) / sensors - 1), .028f, half * .51f / sensors,
                        .152f, .155f, i == 0 ? f.Core : f.Conduit);
            }
        }

        // The shroud meets the transom inside the hull. The dark mouth and
        // short centre boss are visible when the camera is low over the wake.
        private static void MarineJet(Forge b, float x, float y, float stern, float radius, Alloy shroud)
        {
            Vector3 At(float aft) => V(x, y, stern - radius * aft);
            b.Tube(At(-2.1f), At(-.36f), radius * 1.21f, radius, shroud, 12);
            b.Tube(At(-.38f), At(0), radius * 1.08f, radius, Steel, 12, Dark);
            b.Tube(At(-.02f), At(.21f), radius * .37f, radius * .22f, Joint, 8);
        }

        // Two short runs of lifeline leave a break for the transverse spars.
        // Larger decks get more stanchions rather than taller rails.
        private static void IskurDeckRail(Forge b, float x, float y, float start, float end, float radius)
        {
            float h = HandrailMetres * .1f / radius;
            int spans = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(end - start) * radius * 3), 2, 8);
            float post = h * .076f;
            for (int i = 0; i <= spans; i++)
                b.Post(x, Mathf.Lerp(start, end, (float)i / spans), y - .004f, y + h, post, Steel);
            b.Tube(V(x, y + h - post, start), V(x, y + h - post, end), post, post, Steel, 5);
            b.Tube(V(x, y + h * .51f, start), V(x, y + h * .51f, end), post * .69f, post * .69f, Joint, 5);
        }

        private void IskurFlotilla(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            void Outlets(int slot, Vector3 center, float r, bool up = false)
            {
                Vector3 direction = up ? Vector3.up : Vector3.forward;
                var tips = new Vector3[d.Guns[slot].Barrels];
                for (int i = 0; i < tips.Length; i++)
                {
                    var tip = center + Vector3.right * ((i - .5f * (tips.Length - 1)) * r * 2.6f);
                    b.Tube(tip - direction * (.26f + r), tip, r * 1.19f, r, Steel, 10, f.Carbon);
                    b.Tube(tip - direction * r, tip - direction * (r * .53f), r * 1.17f, r * 1.11f, f.Stripe, 10);
                    tips[i] = tip + direction * .006f;
                }
                Socket(design, slot, tips, direction);
            }

            if (d.Layer == Layer.Sub)
            {
                bool silo = d.Role == Role.MissileSub;
                bool pursuit = d.Tier == 2;
                float beam = silo ? .274f : pursuit ? .226f : .182f;
                float length = design.Length = silo ? 1.885f : pursuit ? 1.668f : 1.464f;
                if (d.HullLength > 0) design.Profile = V(.68f, .776f, 2 / length);
                float h = beam * .807f;
                float sail = silo ? .59f : .316f;
                float span = design.Width = silo ? .469f : pursuit ? .506f : .405f;
                // Ceramic control surfaces and sail against the rubber-clad pressure hull.
                var ceramic = new Finish(f.Faction, mobile: true, layer: Layer.Naval);
                b.Loft(0, f.Edge, f.Plate, .77f,
                    (-length + .084f, 0, h * .56f, h * .56f),
                    (-length * .78f, 0, beam * .58f, h * .71f),
                    (-length * .49f, 0, beam * .97f, h * .96f),
                    (-.16f, 0, beam, h), (length * .61f, 0, beam, h),
                    (length * .86f, 0, beam * .82f, h * .84f),
                    (length * .984f, 0, pursuit ? .171f : .123f, h * .59f));
                MarineJet(b, 0, 0, -length, .58f * h, f.Edge);
                b.Shell(0, f.Plate, f.Stripe, .62f,
                    (0, -.779f * length, .026f, .208f), (.223f, -.849f * length, .01f, .061f));
                var planes = new Forge();
                Vector3 hinge = V(0, .01f, .41f * length);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 At(float x, float y, float z) => V(x * s, y, z * length);
                    IskurSpar(b, ceramic, At(.06f, 0, -.76f), At(span * .74f, 0, -.84f), .089f, .05f, .018f);
                    IskurSpar(planes, ceramic, At(beam * .74f, .01f, .41f) - hinge, At(span, .01f, pursuit ? .17f : .35f) - hinge,
                        pursuit ? .19f : .083f, .046f, .021f);
                    for (int i = 0; i < 7; i++)
                    {
                        float z = (.437f + i * .022f) * length;
                        b.Box(s * beam * .937f, z, .019f, .005f, .071f * h, .36f * h, f.Carbon);
                    }
                    // A long, flush array for the passive picket, shorter fairings on the pursuit sled.
                    if (!silo)
                    {
                        float x = s * beam * .96f;
                        float reach = pursuit ? .31f : .58f;
                        b.Loft(x, f.Carbon, ceramic.Plate.Shade(.73f), .6f, (-reach, 0, .012f, .024f),
                            (-reach + .18f, 0, .047f, .073f), (.23f, 0, .048f, .071f), (.43f, 0, .016f, .028f));
                        b.Box(x, -.08f, .022f, reach * .52f, .064f, .076f, f.Stripe);
                    }
                }
                Articulate(design, planes, hinge, Motion.Flap);
                IskurHatch(b, f, 0, .484f * length, h, .071f / d.Radius);
                if (d.Id == "2.submarine1" || d.Id == "2.submarine2" || d.Id == "2.missilesub3")
                    IskurFoilSail(design, ceramic, h, sail, pursuit, d.Id == "2.missilesub3");
                else
                {
                    b.Shell(0, f.Plate, f.Edge, .56f,
                        (h * .79f, sail, .087f, .273f), (h + .038f, sail, .069f, .198f),
                        (h + .131f, sail - .034f, .042f, .094f));
                    var mast = new Forge();
                    mast.Post(0, 0, -.015f, .156f, .014f, Steel);
                    mast.Box(0, 0, .138f, .028f, .13f, .188f, f.Plate);
                    mast.Box(0, .027f, .116f, .007f, .142f, .174f, Glass);
                    IskurOptics(mast, f, V(.062f, .156f, .014f), Vector3.forward, .037f);
                    RadioWhip(b, V(0, h + .096f, sail + .052f), .247f, .033f);
                    Articulate(design, mast, V(0, h + .129f, sail - .034f), Motion.Sweep);
                }
                if (silo)
                {
                    IskurCover(b, f, 0, -.316f, .189f, .616f, .14f, h + .057f);
                    IskurPort(b, f, 0, -.539f, h + .058f, .103f);
                    Outlets(0, V(0, h + .072f, -.119f), .125f, true);
                }
                else if (pursuit) Outlets(1, V(0, h + .009f, -.579f), .062f, true);
                Outlets(silo ? 1 : 0, V(0, -.012f, length), .044f);
                return;
            }

            void Bank(int slot, float x, float y, float z, float r, float reach) =>
                IskurBank(design, d, slot, f, V(x, y, z), r, reach);

            // On the ships with all-round fire a low glazed bridge doubles as
            // a turret foundation. A mast here would mask the opposite end.
            void Bridge(float x, float z, float deck, float roof, float w)
            {
                b.Shell(x, f.Edge, f.Plate, .54f,
                    (deck - .031f, z, w, w * 1.72f),
                    (roof - .108f, z, w * .93f, w * 1.33f),
                    (roof - .073f, z, w * .79f, w * 1.12f));
                b.Hull(Chamfer, x, z, w * .91f, w * 1.19f, roof - .079f, roof - .022f, Glass, f.Carbon);
                b.Hull(Chamfer, x, z, w * .994f, w * 1.26f, roof - .026f, roof, Steel, f.Plate);
                int panes = Mathf.Clamp(Mathf.RoundToInt(w * d.Radius * 8), 3, 9);
                for (int j = 0; j <= panes; j++)
                {
                    float t = Mathf.Lerp(-.756f, .756f, (float)j / panes);
                    b.Box(x + w * t, z + w * 1.184f, .009f / d.Radius, .009f, roof - .077f, roof - .023f, Steel);
                }
            }

            // Each powered float has a waterjet aft, a service hatch, and two
            // load-bearing box spars joining it to the central deck.
            void Float(float x, float z, float width, float halfLength, float deck, float root)
            {
                design.Width = Mathf.Max(design.Width, Mathf.Abs(x) + width);
                float stern = z - halfLength;
                b.Loft(x, f.Edge, f.Plate, .61f,
                    (stern, -.011f, width * .6f, deck * .56f),
                    (z - .69f * halfLength, 0, width, deck * .86f),
                    (z + .36f * halfLength, .01f, width * .91f, deck * .88f),
                    (z + .77f * halfLength, .027f, width * .57f, deck * .79f),
                    (z + halfLength, .052f, .023f, .063f));
                MarineJet(b, x, -.014f, stern - .037f, width * .464f, f.Edge);
                for (int j = -1; j <= 1; j += 2)
                {
                    float station = z + halfLength * .44f * j;
                    IskurSpar(b, f, V(root, deck * .82f, station + .057f), V(x, deck * .71f, station),
                        .119f, .069f, .047f);
                }
                IskurCover(b, f, x, z, width * .89f, halfLength * .63f, .051f, deck);
                b.Panel(x, z - halfLength * .39f, width * .52f, halfLength * .093f, deck + .007f, f);
            }

            if (d.Role == Role.Carrier)
            {
                // Keep the entire working lane clear, with the bridge and
                // port battery carried directly over the twin hulls.
                float lane = World.AircraftDeckSide(d);
                float floor = World.AircraftDeckLevel(d);
                const float spread = .648f;
                design.Length = 1.968f;
                design.Width = .427f + Mathf.Abs(lane);
                design.TwinKeels = P(lane, spread);
                b.Hull(Chamfer, lane, 0, .427f, 1.943f, .11f, floor - .044f, f.Edge, f.Plate, .061f);
                Runway(b, lane, 0, .36f, 1.908f, floor, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = lane + s * spread;
                    Float(x, -.071f, .159f, 1.824f, .246f, lane + s * .33f);
                    b.Hull(Chamfer, lane + s * .5f, -.12f, .15f, .432f, .108f, .24f, f.Edge, f.Plate);
                    b.Box(lane + s * .463f, -.12f, .017f, .349f, .239f, .246f, f.Stripe);
                    IskurPort(b, f, x, s > 0 ? .617f : -.637f, .246f, .059f);
                    for (int end = -1; end <= 1; end += 2)
                        IskurDeckRail(b, lane + .396f * s, floor - .044f, end * .593f, end * 1.512f, d.Radius);
                }
                ShipIsland(design, V(lane + spread, .246f, -.177f), .125f, .169f, 2, f, true);
                Bank(0, lane - spread, .262f, .571f, .151f, .266f);
                return;
            }

            var (w, l, deckHeight) = d.Role switch
            {
                Role.Frigate => (.229f, 1.559f, .148f),
                Role.Destroyer => (.274f, 1.726f, .179f),
                Role.Cruiser => (.243f, 1.748f, .18f),
                Role.Battlecruiser => (.229f, 1.917f, .157f),
                Role.Battleship => (.355f, 1.919f, .234f),
                _ => (.189f, 1.299f, .154f)
            };
            design.Length = l;
            design.Width = w;
            ShipLines(b, w, l, deckHeight, 2, false, false, f);
            IskurHatch(b, f, 0, .694f * l, deckHeight, .072f / d.Radius);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w;
                MarineJet(b, x * .317f, -.009f, -l - .021f, w * .264f, f.Edge);
                b.Panel(x * .41f, -.839f * l, .205f * w, .081f, deckHeight + .012f, f);
                IskurDeckRail(b, x * .672f, deckHeight, -.821f * l, -.623f * l, d.Radius);
                IskurDeckRail(b, x * .706f, deckHeight, .321f * l, .536f * l, d.Radius);
                if (d.Role == Role.Destroyer)
                    ShipRadiator(b, x * .42f, -.553f, deckHeight, .073f, .177f, f);
                else if (d.Role == Role.Cruiser)
                    Float(side * .498f, -.156f, .134f, .998f, .187f, x * .71f);
                else if (d.Role == Role.Battlecruiser)
                    Float(side * .451f, -.758f, .11f, 1.084f, .169f, x * .71f);
                else if (d.Role == Role.Battleship)
                {
                    // The shield banks run parallel to the keel. Their insulated
                    // housings leave the elevated centreline mount free to turn.
                    float pod = side * .64f;
                    Float(pod, -.082f, .182f, 1.37f, .248f, x * .71f);
                    b.Shell(pod, f.Edge, f.Plate, .51f, (.202f, 0, .17f, .384f),
                        (.327f, 0, .161f, .327f), (.49f, -.054f, .114f, .251f));
                    b.Hull(Chamfer, pod, -.054f, .1f, .224f, .483f, .517f, Steel, Glass);
                    b.Box(pod, -.054f, .043f, .186f, .517f, .524f, f.Conduit);
                    b.Box(pod, .104f, .074f, .02f, .524f, .532f, f.Stripe);
                }
                else if (d.Role == Role.Sonar)
                {
                    float pod = side * .546f;
                    Float(pod, .029f, .096f, .793f, .146f, x * .71f);
                    b.Post(pod, .084f, .137f, .243f, .031f, Steel);
                    IskurOptics(b, f, V(pod, .242f, .051f), Vector3.forward, .062f);
                }
            }

            switch (d.Role)
            {
                case Role.Frigate:
                    // A low forecastle and a separate aft barbette leave both banks free to train.
                    Deckhouse(b, f.Edge, f.Plate, (deckHeight - .02f, .126f, .203f, .391f),
                        (.241f, .112f, .186f, .333f));
                    b.Hull(Chamfer, -.074f, .204f, .12f, .146f, .236f, .312f, Steel, f.Plate);
                    Bank(0, -.074f, .312f, .204f, .154f, .51f);
                    IskurPort(b, f, 0, .774f, deckHeight, .061f);
                    b.Hull(Chamfer, .097f, -.576f, .112f, .165f, .123f, .282f, f.Edge, f.Plate);
                    Bank(1, .097f, .282f, -.576f, .114f, .226f);
                    break;
                case Role.Destroyer:
                    ShipIsland(design, V(0, deckHeight, -.131f), .139f, .189f, 2, f, false);
                    Bank(0, 0, .194f, .561f, .184f, .871f);
                    Outlets(1, V(0, -.028f, l * .928f), .047f);
                    break;
                case Role.Cruiser:
                    Bridge(0, .31f, deckHeight, .426f, .179f);
                    Bank(0, 0, .426f, .31f, .202f, .384f);
                    Bank(1, -.498f, .206f, -.01f, .127f, .243f);
                    Outlets(2, V(.498f, -.022f, .846f), .041f);
                    IskurCover(b, f, .498f, -.298f, .141f, .213f, .159f, .365f);
                    Bank(3, .498f, .365f, -.298f, .157f, .415f);
                    IskurPort(b, f, 0, -.547f, deckHeight, .097f);
                    break;
                case Role.Battlecruiser:
                    Bridge(0, -.19f, deckHeight, .39f, .13f);
                    Bank(0, 0, .17f, .655f, .194f, .858f);
                    Outlets(1, V(0, -.036f, l * .928f), .045f);
                    Bank(2, 0, .39f, -.19f, .124f, .441f);
                    IskurPort(b, f, 0, -.914f, deckHeight, .083f);
                    break;
                case Role.Battleship:
                    IskurCover(b, f, 0, 0, .277f, .509f, .209f, .381f);
                    Bridge(0, 0, .381f, .572f, .195f);
                    Bank(0, 0, .586f, 0, .201f, .419f);
                    Bank(1, 0, .244f, .843f, .143f, .412f);
                    IskurCover(b, f, 0, -.883f, .198f, .261f, .208f, .444f);
                    Bank(2, 0, .444f, -.883f, .171f, .316f);
                    Outlets(3, V(.64f, -.019f, 1.295f), .044f);
                    break;
                case Role.Sonar:
                    ShipIsland(design, V(0, deckHeight, -.239f), .106f, .145f, 2, f, false);
                    IskurCover(b, f, 0, .266f, .118f, .182f, .149f, .219f);
                    Outlets(0, V(0, -.024f, l * .928f), .076f);
                    break;
            }
        }

        private static void IskurFleet(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                Vector3 side = Vector3.right * s;
                switch (d.Role)
                {
                    case Role.Frigate:
                        IskurFork(b, f, At(.17f, .074f, .211f), At(.498f, .084f, .814f),
                            At(.078f, .047f, 1.211f), .082f);
                        break;
                    case Role.Destroyer:
                        IskurFork(b, f, At(.173f, .098f, .369f), At(.578f, .112f, -.961f),
                            At(.209f, .041f, -1.2f), .117f);
                        IskurSpar(b, f, At(.523f, .1f, -.844f), At(.447f, .321f, -1.257f), .116f, .036f, .052f, side);
                        break;
                    case Role.Cruiser:
                        IskurFork(b, f, At(.229f, .103f, .386f), At(.644f, .307f, .221f),
                            At(.358f, .086f, -.661f), .123f);
                        IskurSpar(b, f, At(.627f, .269f, .181f), At(.404f, .474f, .046f), .172f, .081f, .049f, side);
                        break;
                    case Role.Battlecruiser:
                        IskurFork(b, f, At(.18f, .07f, -.14f), At(.562f, .139f, -1.489f),
                            At(.268f, .041f, -1.22f), .099f);
                        IskurSpar(b, f, At(.154f, .058f, .588f), At(.327f, .11f, 1.451f), .114f, .028f, .067f);
                        break;
                    case Role.Battleship:
                        IskurFork(b, f, At(.247f, .121f, 1.134f), At(.701f, .166f, -.26f),
                            At(.423f, .089f, -1.26f), .179f);
                        for (int i = 0; i < 3; i++)
                            IskurSpar(b, f, At(.321f, .151f, -.145f - .194f * i),
                                At(.536f, .546f - .063f * i, -.629f - .221f * i), .143f, .042f, .058f, side);
                        IskurOptics(b, f, At(.524f, .496f, -.611f), At(.65f, .15f, .745f), .092f);
                        break;
                    case Role.Sonar:
                        IskurFork(b, f, At(.407f, .086f, -.137f), At(.833f, .094f, -.214f),
                            At(.341f, .064f, -.864f), .104f);
                        b.Loft(s * .799f, f.Carbon, f.Plate, .82f,
                            (-.718f, .013f, .019f, .031f), (-.233f, .045f, .087f, .092f), (.257f, .033f, .032f, .044f));
                        IskurSpar(b, f, At(.779f, .093f, -.215f), At(.709f, .379f, -.145f),
                            .077f, .053f, .046f, side);
                        IskurOptics(b, f, At(.709f, .379f, -.145f), At(.22f, .12f, .968f), .136f);
                        break;
                    case Role.Carrier:
                        IskurFork(b, f, At(.432f, .173f, 1.139f), At(.876f, .211f, -.435f),
                            At(.366f, .158f, -1.412f), .176f);
                        IskurSpar(b, f, At(.39f, .178f, -.157f), At(.864f, .201f, -.407f), .311f, .122f, .083f);
                        break;
                    case Role.Submarine when tier == 1:
                        IskurSpar(b, f, At(.141f, .019f, -.22f), At(.52f, .087f, -.72f), .185f, .058f, .047f);
                        break;
                    case Role.Submarine:
                        IskurFork(b, f, At(.258f, .031f, .108f), At(.687f, -.014f, -.163f),
                            At(.302f, .031f, -.785f), .16f);
                        break;
                    case Role.MissileSub:
                        IskurFork(b, f, At(.208f, .093f, -.664f), At(.616f, .093f, -.063f),
                            At(.18f, .048f, 1.244f), .142f);
                        IskurSpar(b, f, At(.169f, .041f, -1.191f), At(.476f, .294f, -1.539f), .132f, .054f, .035f, side);
                        break;
                }
            }
        }
    }
}
