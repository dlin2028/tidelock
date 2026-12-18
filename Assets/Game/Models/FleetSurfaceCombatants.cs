using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // A four-unit hull keeps bows, wakes, berth positions and passage
        // clearance on the same scale. Dimensions here are half-beams.
        private void SurfaceCombatant(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            bool landing = d.Layer == Layer.Amphibious;
            bool flight = d.Role == Role.Carrier;
            bool capital = d.Tier == 3;
            bool heavy = capital && d.Role != Role.Battlecruiser;
            bool sonar = d.Role == Role.Sonar;
            bool hydroline = d.Id == "2.mobilesonar2";
            bool echoKnot = d.Id == "1.mobilesonar2";
            float beam = d.Role switch
            {
                Role.Carrier => .373f,
                Role.Sonar => .352f,
                Role.Battlecruiser => .214f,
                Role.Frigate => .323f,
                Role.Cruiser => .276f,
                _ when landing => .324f,
                _ when heavy => .299f,
                _ => .234f
            };
            float water = landing ? .116f : 0;
            float deck = water + (flight ? .209f : capital ? .136f : d.Tier == 2 ? .169f : .206f);
            design.Length = 2;
            design.Width = beam;
            design.Draft = water;
            DisplacementHull(b, f, beam, deck, water, landing, flight);
            if (landing)
            {
                // Recessed tracks under the sponsons support the ship on the beach.
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .238f;
                    b.Hull(Chamfer, x, -.127f, .062f, 1.484f, .002f, .146f, Dark, Joint);
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 hub = V(x, .071f, -1.504f + i * .183f);
                        b.Tube(hub, hub + Vector3.right * (s * .069f), .066f, .061f, Steel, 8, f.Plate);
                    }
                }
            }
            if (flight)
            {
                FlightIsland(design, d, f, deck);
                return;
            }
            bool trimaran = !landing && f.Faction == 1;
            if (trimaran || d.Role == Role.Battlecruiser && f.Faction == 2)
            {
                float x = beam + (trimaran ? .137f : .187f);
                design.Width = x + .068f;
                design.TwinKeels = P(0, x);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Loft(s * x, f.Plate, f.Edge, .476f,
                        (-1.769f, 0, .042f, .095f), (-1.15f, .008f, .068f, .118f),
                        (-.478f, .011f, .062f, .099f), (trimaran ? .684f : .068f, .078f, .007f, .035f));
                    b.Hull(Chamfer, s * (x + beam) * .48f, -.811f, .138f, .576f,
                        .052f, deck - .018f, f.Plate, f.Edge, .208f);
                }
            }
            bool smeltstorm = d.Id == "3.battlecruiser3";
            bool blackCaldera = d.Id == "3.battleship3";
            bool prizeAngle = d.Id == "2.battleship3";
            bool paleCurrent = d.Id == "2.battlecruiser3";
            bool breakPulse = d.Id == "1.battlecruiser3";
            bool quietThunder = d.Id == "1.battleship3";
            bool flickerwake = d.Id == "1.cruiser2";
            bool sextant = d.Id == "2.cruiser2";
            bool coilback = d.Id == "3.cruiser2";
            bool picket = d.Role == Role.Cruiser;
            float bridgeZ = sonar ? .47f : picket ? -.009f : f.Faction == 2 ? .249f : f.Faction == 1 ? .016f : .356f;
            if (d.MainBattery != null && capital) bridgeZ = -.015f;
            float width = beam * (f.Faction == 2 ? .716f : .794f);
            float height = d.Tier == 1 ? .307f : capital ? .199f : .255f;
            b.Hull(Chamfer, 0, -.185f, width * .987f, .911f, deck - .022f, deck + height * .369f, f.Plate, f.Edge);
            bool cutwater = d.Id == "1.destroyer2";
            bool blackSpume = d.Id == "3.destroyer2";
            bool shelfWalker = d.Id == "2.destroyer2";
            bool wakehook = d.Id == "1.frigate1";
            bool rillKnife = d.Id == "2.frigate1";
            bool siltfin = d.Id == "3.frigate1";
            float roof = deck + height * .369f;
            if (wakehook) WakehookSuperstructure(design, f, roof);
            else if (rillKnife) RillKnifeSuperstructure(design, f, roof);
            else if (siltfin) SiltfinSuperstructure(design, f, roof);
            else if (cutwater) CutwaterSuperstructure(design, f, roof);
            else if (blackSpume) BlackSpumeSuperstructure(design, f, roof);
            else if (shelfWalker) ShelfWalkerSuperstructure(design, f, roof);
            else if (flickerwake) FlickerwakeSuperstructure(design, f, roof);
            else if (coilback) CoilbackSuperstructure(design, f, roof);
            else if (sextant) SextantSuperstructure(design, f, roof);
            else if (smeltstorm) SmeltstormSuperstructure(design, f, roof);
            else if (blackCaldera) BlackCalderaSuperstructure(design, f, roof);
            else if (prizeAngle) PrizeAngleSuperstructure(design, f, roof);
            else if (paleCurrent) PaleCurrentSuperstructure(design, f, roof);
            else if (breakPulse) BreakPulseSuperstructure(design, f, roof);
            else if (quietThunder) QuietThunderSuperstructure(design, f, roof);
            else if (hydroline) HydrolineSuperstructure(design, f, roof, deck);
            else if (echoKnot) EchoKnotSuperstructure(design, f, roof, deck);
            else ShipBridge(design, f, 0, bridgeZ, deck + height * .353f, width, height);
            if (picket && !flickerwake)
            {
                // Separate the two tracking faces from the bridge mast.
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * beam;
                    b.Hull(Chamfer, x, -.38f, .081f, .298f, deck - .087f, roof, f.Plate, f.Edge);
                    b.Tube(V(x, roof, -.38f), V(x, roof + .286f, -.49f), .043f, .026f, Steel, 6);
                    b.Hull(Chamfer, x, -.489f, .073f, .104f, roof + .23f, roof + .389f, Joint, f.Plate);
                    b.Box(x + s * .073f, -.489f, .005f, .078f, roof + .25f, roof + .341f, Steel);
                    RadioWhip(b, V(x, roof + .382f, -.491f), .142f);
                }
                design.Width = Mathf.Max(design.Width, beam + .081f);
            }
            if (heavy)
            {
                // A second deckhouse, boat galleries and davits on capital ships.
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (beam + .026f);
                    b.Hull(Chamfer, x, -.185f, .073f, .781f, deck - .103f, deck + .005f, f.Plate, Steel);
                    b.Loft(x, Joint, f.Plate, .61f, (-.811f, deck + .042f, .038f, .039f),
                        (-.456f, deck + .042f, .063f, .057f), (-.255f, deck + .064f, .012f, .029f));
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -.689f + i * .289f;
                        b.Tube(V(x - s * .083f, deck, z), V(x, deck + .141f, z), .014f, .009f, f.Edge, 6);
                        b.Post(x, z, deck + .051f, deck + .14f, .005f, Dark);
                    }
                    RadioWhip(b, V(x, deck + .001f, -.84f), .276f);
                }
                design.Width = beam + .099f;
            }
            if (sonar)
            {
                // Twin sheaves and aft A-frame over the towed array.
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(V(s * .244f, deck, -1.362f), V(s * .217f, .533f, -1.757f), .023f, .019f, Steel, 6);
                    b.Tube(V(s * .226f, deck, -1.847f), V(s * .217f, .533f, -1.757f), .017f, .012f, f.Edge, 6);
                    b.Tube(V(s * .11f, deck + .109f, -1.407f), V(s * .139f, deck + .109f, -1.407f),
                        .126f, .126f, Joint, 12, f.Edge);
                }
                b.Tube(V(-.233f, .533f, -1.757f), V(.233f, .533f, -1.757f), .023f, .023f, Warning, 6);
                b.Tube(V(-.134f, deck + .109f, -1.407f), V(.134f, deck + .109f, -1.407f), .094f, .094f, Steel, 12);
                if (!echoKnot && !hydroline)
                    b.Shell(0, f.Plate, f.Edge, .93f, (deck, 1.129f, .154f, .154f),
                        (deck + .131f, 1.129f, .139f, .139f), (deck + .218f, 1.129f, .056f, .056f));
            }
            else if (!smeltstorm && !blackCaldera && !prizeAngle && !paleCurrent && !breakPulse && !quietThunder && !flickerwake && !coilback && !sextant && !cutwater && !blackSpume && !shelfWalker && !wakehook && !rillKnife && !siltfin)
            {
                // Split uptakes leave room between the exhausts for an aft director.
                int stacks = f.Faction == 3 && d.MainBattery == null ? 2 : 1;
                for (int i = 0; i < stacks; i++)
                {
                    float z = -.518f - i * .324f;
                    float h = roof + height * (i == 0 ? .982f : .848f);
                    float rake = f.Faction == 1 ? .115f : .05f;
                    b.Shell(0, f.Plate, Joint, .32f, (roof - .011f, z, width * .766f, .159f),
                        (h - .046f, z - rake, width * .622f, .107f), (h, z - rake, width * .582f, .107f));
                    b.Hull(Chamfer, 0, z - rake, width * .524f, .095f, h - .006f, h + .009f, Steel, Dark);
                    for (int j = -2; j <= 2; j++)
                        b.Box(0, z - rake + j * .034f, width * .455f, .004f, h + .008f, h + .014f, Joint);
                }
            }
            ShipBatteries(design, d, f, deck, roof, water, beam);
            // Smeltstorm and Black Caldera integrate the aft control station into the main deckhouse.
            if (!smeltstorm && !blackCaldera) FitEquipment(design, d, b, f);
            b.BeginCloseUp();
            DeckFittings(b, f, beam, deck, d);
        }

        // Keel, red oxide bottom, boot stripe, flared topsides and sheer.
        static void DisplacementHull(Forge b, Finish f, float beam, float deck, float water, bool landing, bool carrier)
        {
            var bottom = new Alloy(.322f, .162f, .132f, metal: .12f, roughness: .71f);
            float depth = landing ? .108f : carrier ? .171f : .142f;
            float forward = f.Faction == 3 ? .878f : f.Faction == 2 ? 1.191f : 1.348f;
            Vector3 Point(int side, int station, int level)
            {
                (float z, float w) = station switch
                {
                    0 => (-2, f.Faction == 1 ? .899f : .748f), 1 => (-1.48f, .981f),
                    2 => (-1, 1), 3 => (forward, 1), 4 => (1.608f, carrier ? .857f : .668f),
                    _ => (2, carrier ? .178f : .013f)
                };
                float prow = station == 5 ? 1 : station == 4 ? .38f : 0;
                float x = beam * w * side;
                return level switch
                {
                    0 => V(.53f * x, water - depth, z * .94f - .116f * prow),
                    1 => V(.876f * x, water - .022f, z - .099f * prow),
                    2 => V(.921f * x, water + .016f, z - .082f * prow),
                    3 => V(f.Faction == 2 ? x * 1.057f : .965f * x, deck - .044f, z - .019f * prow),
                    _ => V(x, deck + prow * .039f, z)
                };
            }
            for (int station = 0; station < 5; station++)
            {
                Vector3 A(int side, int level) => Point(side, station, level);
                Vector3 B(int side, int level) => Point(side, station + 1, level);
                b.Quad(A(-1, 4), B(-1, 4), B(1, 4), A(1, 4), f.Plate.Shade(.826f), Vector3.up);
                b.Quad(A(-1, 0), B(-1, 0), B(1, 0), A(1, 0), Dark, Vector3.down);
                for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 4; j++)
                {
                    Alloy paint = j == 0 ? bottom : j == 1 ? Dark : j == 2 ? f.Plate : f.Edge;
                    b.Quad(A(s, j), B(s, j), B(s, j + 1), A(s, j + 1), paint, Vector3.right * s);
                }
            }
            for (int end = -1; end <= 1; end += 2)
            for (int level = 0; level < 4; level++)
            {
                Vector3 P(int s, int j) => Point(s, end < 0 ? 0 : 5, j);
                b.Quad(P(-1, level), P(1, level), P(1, level + 1), P(-1, level + 1),
                    level == 0 ? bottom : level == 1 ? Dark : f.Plate, Vector3.forward * end);
            }
        }

        // Flat welded plates between two clipped rectangles. Shifting the top
        // station fore or aft gives the walls a rake without rounding the corners.
        static void Deckhouse(Forge b, Alloy walls, Alloy roof,
            (float y, float z, float w, float length) lower,
            (float y, float z, float w, float length) upper)
        {
            Vector3 Corner(int i, (float y, float z, float w, float length) r)
                => V(Chamfer[i].x * r.w, r.y, r.z + Chamfer[i].y * r.length);
            Vector3 center = V(0, upper.y, upper.z);
            for (int i = 0; i < Chamfer.Length; i++)
            {
                int j = (i + 1) % Chamfer.Length;
                Vector3 a = Corner(i, upper), c = Corner(j, upper);
                b.Quad(Corner(i, lower), Corner(j, lower), c, a, walls, (a + c) * .5f - center);
                b.Face(center, a, c, roof, Vector3.up);
                b.Face(V(0, lower.y, lower.z), Corner(i, lower), Corner(j, lower), walls, Vector3.down);
            }
        }

        private void ShipBridge(Design design, Finish f, float x, float z, float deck, float w, float h)
        {
            var b = design.Hull;
            float roof = deck + h;
            b.Shell(x, f.Plate, f.Edge, .283f, (deck - .017f, z, w, .308f),
                (roof - .073f, z + .018f, w * .765f, .225f));
            b.Hull(Chamfer, x, z + .091f, w, .173f, roof - .087f, roof - .059f, f.Edge, Steel);
            GeuCab(b, f, x, z + .091f, roof - .069f, .91f * w, .154f, .069f, .033f);
            float mast = z - .137f;
            b.Shell(x, f.Plate, Steel, .38f, (roof - .115f, mast, w * .631f, .11f),
                (roof + .067f, mast, w * .476f, .094f));
            if (f.Faction == 2)
            {
                // Integrated mast with inset planar arrays and a capped director.
                float top = roof + .274f;
                b.Shell(x, f.Plate, f.Edge, .315f, (roof + .053f, mast, .086f, .082f),
                    (top, mast - .035f, .061f, .048f));
                b.Hull(Chamfer, x, mast - .031f, .083f, .069f, top - .118f, top - .026f, Joint, f.Edge);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(x, mast - .031f + s * .068f, .055f, .003f, top - .105f, top - .041f, Steel);
                    RadioWhip(b, V(x + s * w * .721f, roof, z + .093f), .256f);
                }
                var dome = new Forge();
                dome.Shell(0, f.Plate, f.Edge, .842f, (-.009f, 0, .052f, .044f),
                    (.048f, 0, .073f, .065f), (.097f, 0, .024f, .028f));
                dome.Box(0, .061f, .021f, .007f, .012f, .048f, Glass);
                Articulate(design, dome, V(x, top, mast - .035f), Motion.Sweep);
            }
            else
            {
                GeuForemast(design, f, V(x, roof + .06f, mast), f.Faction == 3 ? .181f : .134f);
                if (f.Faction == 3)
                    for (int s = -1; s <= 1; s += 2)
                        b.Tube(V(x + s * w * .61f, roof, z + .023f), V(x, roof + .308f, mast), .008f, .004f, Joint, 5);
            }
            SightHead(b, f, V(x + w * .39f, roof, z + .151f), .071f);
            RadioWhip(b, V(x - w * .39f, roof, z + .111f), .221f, .031f);
        }

        private void SilentTenderIsland(Design design, Finish f, float x, float z, float floor)
        {
            var b = design.Hull;
            // A low landing-control station faces aft below the navigation bridge.
            b.Hull(Chamfer, x, z, .084f, .293f, floor - .012f, floor + .061f, f.Plate, Steel, .09f);
            b.Hull(Chamfer, x, z + .069f, .073f, .203f, floor + .058f, floor + .117f, f.Plate, f.Edge);
            GeuCab(b, f, x, z - .202f, floor + .061f, .081f, .078f, .065f);
            float bridge = z + .153f;
            b.Hull(Chamfer, x, bridge, .098f, .133f, floor + .102f, floor + .118f, Steel, f.Edge);
            GeuCab(b, f, x, bridge, floor + .118f, .091f, .114f, .068f);
            SightHead(b, f, V(x + .034f, floor + .19f, bridge + .035f), .055f);
            RadioWhip(b, V(x - .043f, floor + .19f, bridge), .15f, .017f);

            // Keep the mast between the two cabs so both ends overlook the deck.
            float mast = z - .048f;
            b.Hull(Chamfer, x, mast, .058f, .071f, floor + .115f, floor + .211f, f.Plate, Steel, .19f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(x + s * .059f, mast, .003f, .043f, floor + .14f, floor + .192f, Joint);
                b.Box(x + s * .063f, mast, .002f, .037f, floor + .146f, floor + .186f, Steel);
            }
            GeuForemast(design, f, V(x, floor + .211f, mast), .102f);
        }

        private void SootBroodIsland(Design design, Finish f, float x, float z, float floor)
        {
            var b = design.Hull;
            // The bridge projects over the forward end of a narrow armored casing.
            float bridge = z + .158f;
            b.Hull(Chamfer, x, z, .101f, .327f, floor - .018f, floor + .091f, f.Plate, Steel, .09f);
            b.Hull(Chamfer, x, bridge, .083f, .127f, floor + .089f, floor + .147f, f.Plate, f.Edge);
            b.Hull(Chamfer, x, bridge, .106f, .143f, floor + .141f, floor + .156f, FieldBronze, Steel);
            GeuCab(b, f, x, bridge, floor + .156f, .101f, .128f, .074f);
            SightHead(b, f, V(x + .043f, floor + .235f, bridge + .049f), .054f);
            RadioWhip(b, V(x - .054f, floor + .235f, bridge), .147f, .025f);

            // Separate the radar pedestal from the hot uptakes aft.
            float mast = z - .056f, stack = z - .217f;
            b.Hull(Chamfer, x, mast, .066f, .069f, floor + .089f, floor + .254f, f.Plate, Steel, .31f);
            GeuForemast(design, f, V(x, floor + .254f, mast), .105f);
            b.Hull(Chamfer, x, stack, .077f, .082f, floor + .089f, floor + .179f, f.Carbon, f.Edge);
            b.Hull(Chamfer, x, stack, .073f, .079f, floor + .176f, floor + .19f, FieldBronze, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(x + side * .033f, stack, .024f, .059f, floor + .19f, floor + .194f, Dark);
                for (int row = 0; row < 3; row++)
                {
                    float y = floor + .106f + row * .019f;
                    b.Box(x + side * .077f, stack, .006f, .054f, y, y + .009f, FieldBronze);
                }
            }
        }

        private void FlightIsland(Design design, Spec d, Finish f, float deck)
        {
            var b = design.Hull;
            float lane = World.AircraftDeckSide(d), floor = World.AircraftDeckLevel(d);
            float width = f.Faction == 1 ? .428f : f.Faction == 2 ? .486f : .455f;
            design.Width = width + .068f;
            b.Hull(Chamfer, 0, -.044f, width, 1.937f, deck - .019f, floor - .014f, f.Plate, Steel, .05f);
            Runway(b, lane, -.044f, .319f, 1.914f, floor, f);
            float tower = f.Faction == 1 ? -.801f : f.Faction == 2 ? -.243f : .072f;
            if (d.Id == "1.carrier3") SilentTenderIsland(design, f, width - .092f, tower, floor);
            else if (d.Id == "2.carrier3") LongBeamIsland(design, f, width - .106f, tower, floor);
            else if (d.Id == "3.carrier3") SootBroodIsland(design, f, width - .106f, tower, floor);
            else ShipBridge(design, f, width - .106f, tower, floor - .017f, .101f, .168f);
            b.Hull(Chamfer, width, 1.192f, .079f, .218f, deck - .029f, floor + .017f, f.Edge, f.Plate);
            GeuMount(design, d, f, 0, V(width, floor + .019f, 1.192f), .132f, .268f);
            FitEquipment(design, d, b, f);
            b.BeginCloseUp();
            // Starboard lifts, arresting cables, outriggers and landing lights.
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i < 0 ? -1.473f : .638f;
                b.Box(width - .078f, z, .099f, .182f, floor - .079f, floor, Joint);
                b.Box(width - .077f, z, .087f, .17f, floor, floor + .004f, f.Plate);
                for (int j = 0; j < 8; j++)
                {
                    float station = -1.61f + j * .426f;
                    b.Box(i * width, station, .022f, .114f, deck + .016f, floor - .029f, f.Edge);
                    b.Box(i * width, station, .011f, .014f, floor - .036f, floor - .021f, Lamp);
                }
            }
            for (int j = 0; j < 4; j++)
                b.Box(lane, -1.409f + .087f * j, .245f, .004f, floor + .005f, floor + .011f, Dark);
        }

        private void ShipBatteries(Design design, Spec d, Finish f, float deck, float roof, float water, float beam)
        {
            bool cruiser = d.Role == Role.Cruiser;
            for (int slot = 0; slot < d.Guns.Length; slot++)
            {
                var gun = d.Guns[slot];
                if (gun.Deck.Active)
                {
                    // Undo the hull profile here. GeuMount applies it separately
                    // to the fixed ring and to the rotating gun and its hinge.
                    DeckMount seat = gun.Deck;
                    bool rack = gun.Kind is ShotKind.Rocket or ShotKind.AntiMissile;
                    Vector3 profile = design.Profile;
                    float radius = seat.Size / profile.x;
                    float length = seat.Length / (profile.x * (rack ? 1.02f : 1.17f));
                    float pedestal = water + seat.Height / profile.y - radius * (rack ? .91f : .632f);
                    var root = V(0, deck, seat.Z / profile.z);
                    GeuMount(design, d, f, slot, root, radius / .72f, length, rise: pedestal - deck);
                    continue;
                }
                if (gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo)
                {
                    bool bow = gun.Kind == ShotKind.Torpedo;
                    if (d.Faction == 0)
                    {
                        GeuTubes(design, d, slot, design.Length + (bow ? -.013f : .021f), bow ? .159f : .18f);
                        continue;
                    }
                    float z = bow ? 1.912f : -2;
                    if (bow)
                        design.Hull.Hull(Chamfer, 0, 1.719f, .079f, .212f, water - .069f, water + .041f, f.Plate, Joint);
                    BrigadePorts(design, d, slot, V(0, water - .022f, z), bow ? Vector3.forward : Vector3.back, .023f, f);
                    continue;
                }
                bool main = slot == 0;
                float size = main ? d.Tier == 1 ? .213f : cruiser ? .157f : .195f : .105f;
                float reach = main ? gun.Kind == ShotKind.Rocket ? .389f : .642f : .23f;
                float zSeat = main ? 1.218f : slot == 1 ? -1.356f : .652f;
                if (d.Role == Role.Battlecruiser && !main) zSeat = -1.331f;
                float y = Mathf.Abs(zSeat) < 1 ? roof : deck;
                float x = slot == 3 ? beam * .41f : 0;
                GeuMount(design, d, f, slot, V(x, y + .006f, zSeat), size, reach, rise: main ? .032f : .036f);
            }
        }

        static void DeckFittings(Forge b, Finish f, float beam, float deck, Spec d)
        {
            // Rails stay at crew scale across a tenfold change in hull length.
            float rail = ServiceHeight(d);
            float w = beam * .959f;
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * w, -1.49f, .858f, deck, rail);
                for (int i = 0; i < 4; i++)
                {
                    float z = -.919f + .327f * i;
                    float x = s * (beam - .057f);
                    b.Box(x, z, .048f, .126f, deck, deck + .024f, Joint);
                    b.Tube(V(x, deck + .05f, z - .109f), V(x, deck + .05f, z + .109f),
                        .033f, .033f, f.Edge, 8, Steel);
                    for (int j = -1; j <= 1; j += 2)
                        b.Box(x, z + j * .063f, .036f, .006f, deck + .017f, deck + .084f, Joint);
                }
                for (int i = 0; i < 6; i++)
                    b.Box(s * beam * .967f, -.376f + i * .092f, .006f, .023f, deck - .086f, deck - .069f, Dark);
                BowAnchor(b, f, s, 0, beam, deck + .018f, 1.658f, 1.766f, .655f * beam / .392f);
            }
            if (d.Role == Role.Sonar) return;
            if (d.MainBattery == null || d.Tier < 3)
            {
                // The raised bow turret takes the old magazine hatch's place.
                b.Hull(Chamfer, 0, .884f, beam * .54f, .123f, deck - .007f, deck + .016f, Steel, Joint);
                for (int j = -1; j <= 1; j++)
                for (int i = -2; i <= 2; i++)
                    b.Box(i * beam * .193f, .884f + .071f * j, beam * .087f, .031f, deck + .013f, deck + .022f, f.Plate);
            }
            if (d.Tier < 3)
            {
                // Small patrol hulls carry a boat locker in place of a helipad.
                b.Hull(Chamfer, 0, -1.746f, beam * .674f, .162f, deck - .014f, deck + .037f, Joint, f.Plate);
                for (int i = -2; i <= 2; i++)
                    b.Box(i * beam * .206f, -1.746f, beam * .063f, .121f, deck + .036f, deck + .044f, Steel);
                return;
            }
            b.Hull(Chamfer, 0, -1.735f, beam * .717f, .204f, deck - .012f, deck + .009f, Steel, Joint);
            for (int j = -1; j <= 1; j += 2)
                b.Box(.062f * j, -1.735f, .009f, .093f, deck + .008f, deck + .012f, f.Edge);
            b.Box(0, -1.735f, .062f, .009f, deck + .008f, deck + .012f, f.Edge);
        }
    }
}
