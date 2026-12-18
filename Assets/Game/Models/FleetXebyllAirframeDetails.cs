using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // A replaceable optical cassette is buried in each wing. Its forward
        // window sits inside a copper bezel, beneath the ceramic upper lip.
        static void XebyllWingSensor(Forge b, Finish f, Vector3 front, float r, float length)
        {
            float x = front.x, y = front.y, z = front.z;
            b.Loft(x, Joint, f.Plate, .79f,
                (z - length, y, r * .29f, r * .19f),
                (z - length * .65f, y, r * .91f, r * .76f),
                (z - length * .31f, y, r * 1.12f, r * .85f),
                (z, y, r * .76f, r * .58f));
            b.Loft(x, BroodBronze, BroodBronze, .72f,
                (z - r * .16f, y, r * .84f, r * .62f), (z + r * .04f, y, r * .79f, r * .6f));
            b.Loft(x, Glass, FieldGlass, .69f,
                (z, y, r * .73f, r * .48f), (z + r * .23f, y - r * .09f, r * .63f, r * .41f));
            b.Tube(front + Vector3.forward * (r * .2f), front + Vector3.forward * (r * .29f),
                r * .34f, r * .28f, Joint, 10, BroodTeal);
            b.Hull(Carapace, x, z - .389f * length, r * .576f, .153f * length,
                y + .61f * r, y + .89f * r, BroodBronze, Glass);
            b.Box(x, z - .389f * length, r * .167f, .108f * length, y + .88f * r, y + .93f * r, BroodTeal);
        }

        // Brine Seer
        static void XebyllBrineSeerDetails(Forge b, Finish f)
        {
            // The two fixed listening arrays project from the wing shoulders.
            // Keep their dorsal covers below the rotating search antenna.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .894f;
                XebyllWingSensor(b, f, V(x, .046f, .422f), .104f, .617f);
                b.Rib(V(x, .052f, .339f), V(side * 1.128f, .084f, .184f),
                    V(side * 1.391f, .066f, -.103f), .081f, .037f, f, BroodBronze, blunt: .44f);
                b.Loft(x, Joint, FieldGlass, .82f,
                    (-.218f, .034f, .025f, .031f), (.058f, -.012f, .093f, .092f),
                    (.323f, -.021f, .088f, .073f), (.392f, .004f, .055f, .04f));
                for (int i = 0; i < 4; i++)
                    b.Box(x, .083f + i * .059f, .057f, .012f, -.107f, -.087f, BroodBronze);
            }
        }

        // Ember Kite
        static void XebyllEmberKiteDetails(Forge b, Finish f)
        {
            // Wingtip infrared cameras are small enough to sit on the fixed tips.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.404f;
                XebyllWingSensor(b, f, V(x, .102f, .185f), .065f, .315f);
                b.Rib(V(x, .117f, .032f), V(side * 1.456f, .154f, -.021f),
                    V(side * 1.471f, .194f, -.133f), .058f, .019f, f, BroodBronze, Vector3.right * side, .37f);
            }
        }

        // Ash Moth
        static void XebyllAshMothDetails(Forge b, Finish f)
        {
            // Flush multispectral windows follow the cranked leading edge.
            for (int side = -1; side <= 1; side += 2)
            {
                XebyllWingSensor(b, f, V(side * .831f, .041f, .264f), .084f, .498f);
                Vector3 inner = V(side * .358f, .019f, .378f);
                Vector3 outer = V(side * .825f, .042f, .143f);
                b.Rib(inner, V(side * .586f, .081f, .309f), outer, .109f, .047f,
                    f, BroodBronze, blunt: .65f);
                for (int i = 0; i < 5; i++)
                {
                    float t = (i + .5f) / 5;
                    Vector3 seat = Vector3.Lerp(inner, outer, t);
                    Vector3 axis = V(.388f * side, -.231f, .892f);
                    b.Tube(seat, seat + axis * .105f, .034f, .027f, Joint, 8, BroodTeal);
                }
            }
        }

        // Whelk
        static void XebyllWhelkDetails(Forge b, Finish f)
        {
            // Three sealed culture cartridges share the rear fairing. The
            // shallow inspection covers line up with the ventral release bay.
            b.Loft(0, Joint, f.Plate, .71f,
                (-.89f, .071f, .044f, .027f), (-.558f, .088f, .161f, .078f),
                (.063f, .096f, .205f, .077f), (.258f, .115f, .084f, .032f));
            for (int i = 0; i < 3; i++)
                BroodCell(b, V(0, .175f - i * .004f, .033f - i * .242f),
                    .158f - i * .013f, .102f, .042f, f);
        }

        // Pitch Comet
        static void XebyllPitchCometDetails(Forge b, Finish f)
        {
            // Each culture tank sits under three retaining bands. Short canted
            // stabilizers attach to the aft ends of the tank fairings.
            Alloy nacre = BroodBronze;
            Alloy pitch = BroodTeal;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float center = side * .139f;
                b.Loft(center, f.Carbon, FieldBronze, .68f,
                    (-.895f, .079f, .036f, .032f), (-.61f, .134f, .114f, .064f),
                    (-.336f, .135f, .133f, .077f), (.031f, .137f, .125f, .075f),
                    (.19f, .133f, .044f, .029f));
                b.Loft(center, Glass, pitch, 1f,
                    (-.687f, .163f, .042f, .027f), (-.49f, .193f, .094f, .079f),
                    (-.331f, .198f, .105f, .096f), (-.074f, .198f, .105f, .096f),
                    (.041f, .19f, .083f, .075f), (.139f, .154f, .046f, .039f));
                Vector3 vein = At(.139f, .19f, -.687f);
                foreach (var next in new[] { At(.139f, .272f, -.49f), At(.139f, .294f, -.331f),
                    At(.139f, .294f, -.074f), At(.139f, .265f, .041f), At(.139f, .193f, .139f) })
                {
                    b.Tube(vein, next, .006f, .006f, BroodVein, 6);
                    vein = next;
                }
                for (int row = -1; row <= 1; row++)
                {
                    float z = -.215f + row * .196f;
                    b.Rib(At(.257f, .171f, z + .065f), At(.139f, .444f - row * row * .036f, z),
                        At(.021f, .177f, z - .041f), .034f, .021f, f, row == 0 ? f.Plate : nacre, blunt: .68f);
                    Vector3 stud = At(.264f, .211f, z + .057f);
                    b.Tube(stud - Vector3.up * .052f, stud, .027f, .019f, FieldBronze, 8, row == 0 ? Hot : FieldGlass);
                }

                var fin = new[]
                {
                    (lead: At(.133f, .157f, -.497f), aft: At(.133f, .089f, -.878f), radius: .022f),
                    (lead: At(.219f, .237f, -.636f), aft: At(.219f, .202f, -.939f), radius: .017f),
                    (lead: At(.292f, .307f, -.772f), aft: At(.292f, .292f, -.993f), radius: .012f),
                    (lead: At(.311f, .325f, -.804f), aft: At(.311f, .314f, -1.01f), radius: .011f),
                    (lead: At(.378f, .381f, -.92f), aft: At(.378f, .381f, -1.057f), radius: .007f)
                };
                Vector3 inward = V(-side, 1, 0).normalized;
                for (int i = 0; i < fin.Length - 1; i++)
                {
                    var a = fin[i];
                    var c = fin[i + 1];
                    Alloy membrane = i == 2 ? f.Stripe : i == 3 ? FieldGlass : f.Plate;
                    Vector3 u = inward * (.48f * a.radius), v = inward * (.48f * c.radius);
                    b.Quad(a.lead + u, c.lead + v, c.aft + v, a.aft + u, membrane, inward);
                    b.Quad(a.lead - u, c.lead - v, c.aft - v, a.aft - u, membrane, -inward);
                    b.Quad(a.lead + u, c.lead + v, c.lead - v, a.lead - u, nacre, Vector3.forward);
                    b.Quad(a.aft + u, c.aft + v, c.aft - v, a.aft - u, f.Carbon, Vector3.back);
                    b.Tube(a.lead, c.lead, a.radius, c.radius, i == 2 ? nacre : FieldBronze, 8);
                    if (i == fin.Length - 2)
                        b.Quad(c.lead + v, c.aft + v, c.aft - v, c.lead - v, FieldBronze, Vector3.right * side);
                }
                b.Tube(fin[4].lead, fin[4].aft, .007f, .005f, nacre, 7, Hot);
            }
        }

        // Kiln Swift
        static void XebyllKilnSwiftDetails(Forge b, Finish f)
        {
            // Splitter plates run aft from the intake lips into the engine roots.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .211f;
                b.Loft(x, f.Plate, f.Edge, .284f, (-.287f, .011f, .165f, .084f),
                    (.294f, .006f, .121f, .081f), (.584f, -.038f, .075f, .039f));
                b.Box(x, .584f, .059f, .007f, -.069f, -.011f, Dark);
                b.Box(x - s * .053f, .573f, .005f, .049f, -.067f, .026f, Steel);
                b.Tube(V(s * .127f, -.038f, .749f), V(s * .155f, -.044f, .764f), .023f, .017f, Steel, 8, Glass);
            }
        }

        // Ember Wren
        static void XebyllEmberWrenDetails(Forge b, Finish f)
        {
            // The salvage tank sits between the four ducts. The paired
            // strainers lead aft to the intakes beneath the belly.
            b.Loft(0, Joint, f.Plate, .86f,
                (-1.056f, .053f, .058f, .041f), (-.72f, .089f, .194f, .079f),
                (-.419f, .096f, .232f, .117f), (-.128f, .102f, .231f, .094f),
                (.136f, .104f, .119f, .048f));
            BroodCell(b, V(0, .209f, -.319f), .141f, .298f, .084f, f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .317f;
                b.Loft(x, Joint, f.Plate, .77f,
                    (-.48f, -.011f, .041f, .044f), (-.184f, .041f, .142f, .09f),
                    (.133f, .048f, .149f, .104f), (.358f, .021f, .066f, .058f));
                XebyllHatch(b, V(x, .147f, .03f), .082f, .15f, .041f, f);
                b.Tube(V(x, .041f, -.166f), V(side * .169f, -.075f, -.403f),
                    .076f, .065f, BroodBronze, 10);
            }
        }

        // Sun Ash
        static void XebyllSunAshDetails(Forge b, Finish f)
        {
            // A pair of low culture reservoirs occupies the broad, fixed
            // inner panels, inside the hinge line and clear of the intakes.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .518f;
                b.Loft(x, f.Carbon, f.Plate, .86f,
                    (-.656f, .035f, .024f, .02f), (-.369f, .049f, .107f, .049f),
                    (-.144f, .057f, .142f, .063f), (.057f, .056f, .109f, .052f), (.279f, .043f, .03f, .036f));
                BroodCell(b, V(x, .119f, -.153f), .083f, .217f, .052f, f);
                for (int i = 0; i < 3; i++)
                    b.Rib(V(x + side * .067f, .08f, -.027f - i * .105f),
                        V(side * .706f, .102f, -.093f - i * .11f),
                        V(side * .816f, .057f, -.336f - i * .113f),
                        .044f, .023f, f, BroodBronze, blunt: .38f);
            }
        }

        // Pumice Finch
        static void XebyllPumiceFinchDetails(Forge b, Finish f)
        {
            // The forward arms tie into the stationary rim, leaving the fan
            // clear. Both downward-looking sensors sit ahead of the blades.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.119f, .081f, .393f), At(.461f, .134f, .557f),
                    At(.802f, .082f, .388f), .091f, .054f, f, BroodBronze, blunt: .61f);
                XebyllWingSensor(b, f, At(.828f, .089f, .514f), .061f, .167f);
            }
            BroodCell(b, V(0, .165f, -.23f), .118f, .314f, .063f, f);
        }

        // Brine Moth
        static void XebyllBrineMothDetails(Forge b, Finish f)
        {
            // Streamlined salt filters follow the low points of the gull wing.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .862f;
                b.Loft(x, Joint, f.Plate, .825f,
                    (-.344f, -.078f, .025f, .021f), (-.129f, -.071f, .116f, .063f),
                    (.137f, -.062f, .159f, .107f), (.313f, -.073f, .134f, .086f),
                    (.397f, -.083f, .094f, .051f));
                b.Loft(x, Dark, BroodBronze, .65f,
                    (.379f, -.083f, .093f, .047f), (.413f, -.083f, .084f, .046f));
                for (int vane = -2; vane <= 2; vane++)
                    b.Box(x + vane * .029f, .412f, .005f, .006f, -.115f, -.051f, Steel);
                XebyllHatch(b, V(x, .034f, .126f), .085f, .141f, .031f, f);
            }
            BroodCell(b, V(0, .153f, -.249f), .127f, .301f, .074f, f);
        }

        // Nacre Kite
        static void XebyllNacreKiteDetails(Forge b, Finish f)
        {
            // Downward receivers are recessed into the shoulders, outboard of
            // the intakes and clear of the paired torpedo bays.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .716f;
                XebyllWingSensor(b, f, V(x, .023f, .301f), .103f, .653f);
                b.Shell(x, Joint, BroodBronze, .76f,
                    (-.105f, .122f, .057f, .081f), (-.067f, .095f, .086f, .186f),
                    (.026f, .073f, .101f, .218f));
                b.Tube(V(x, -.097f, .122f), V(x, -.119f, .122f), .059f, .05f, Steel, 12, FieldGlass);
            }
            BroodCell(b, V(0, .126f, -.28f), .104f, .314f, .052f, f);
        }

        // Kelpwing
        static void XebyllKelpwingDetails(Forge b, Finish f)
        {
            // A swept load beam joins each sling bay to the rear duct wall.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.202f, .057f, -.726f), At(.48f, .127f, -.541f), At(.749f, .054f, -.337f),
                    .132f, .061f, f, BroodBronze, blunt: .73f);
                b.Tube(At(.261f, .084f, -.724f), At(.697f, .092f, -.321f),
                    .029f, .018f, BroodMuscle, 8, Steel);
                b.Tube(At(.233f, .084f, -.744f), At(.339f, .085f, -.652f), .039f, .034f, Steel, 8);
            }
            BroodCell(b, V(0, .218f, -.224f), .147f, .343f, .068f, f);
        }

        // Soot Whale
        static void XebyllSootWhaleDetails(Design design, Spec d, Forge b, Finish f)
        {
            // Each sling bay has a pair of load-bearing ribs and a glazed valve on the spine.
            Alloy nacre = FieldBronze;
            float ValveHeight(int i) => .367f - .011f * i * i - .006f * i;
            b.Loft(0, f.Carbon, FieldBronze.Shade(.74f), .78f,
                (-1.244f, .13f, .033f, .041f), (-.93f, ValveHeight(-2) - .125f, .142f, .125f),
                (-.67f, ValveHeight(-1) - .147f, .16f, .147f), (-.41f, ValveHeight(0) - .15f, .169f, .15f),
                (-.15f, ValveHeight(1) - .143f, .158f, .143f), (.11f, ValveHeight(2) - .116f, .14f, .116f),
                (.223f, .175f, .064f, .042f));
            for (int i = -2; i <= 2; i++)
            {
                float bay = i * design.Length * 1.137f / d.Capacity;
                float z = -.41f + i * .26f, y = ValveHeight(i);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Rib(V(s * .318f, -.068f, bay), V(s * (.543f - .019f * i * i), y + .073f, bay - .115f),
                        V(s * .094f, y - .061f, z), .079f, .034f, f, i == 1 ? BroodBronze : f.Plate,
                        V(s, .78f, 0), .62f);
                    b.Tube(V(s * .083f, y - .051f, z), V(s * .156f, y - .066f, z),
                        .041f, .034f, BroodBronze, 8, Joint);
                }
                b.Shell(0, Joint, BroodTeal, .89f, (y - .067f, z, .101f, .113f),
                    (y + .005f, z, .083f, .102f), (y + .026f, z, .059f, .084f));
                b.Tube(V(0, y + .026f, z + .058f), V(0, y + .026f, z - .056f), .013f, .004f, FieldTrim, 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .159f, .038f, 1.406f), V(s * .487f, .145f, 1.236f),
                    V(s * .319f, .019f, .887f), .105f, .083f, f, nacre, blunt: .29f);
                Vector3 lens = V(s * .304f, .048f, 1.286f);
                Vector3 axis = V(s * .72f, -.18f, .67f);
                b.Tube(lens - axis * .051f, lens + axis * .074f, .093f, .071f, FieldBronze, 12, Joint);
                b.Tube(lens + axis * .072f, lens + axis * .089f, .057f, .047f, Glass, 12, FieldGlass);
                b.Tube(lens + axis * .088f, lens + axis * .096f, .019f, .013f, nacre, 8, Hot);
            }
        }
    }
}
