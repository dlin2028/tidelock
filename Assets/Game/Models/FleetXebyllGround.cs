using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // The three fibres terminate in a common crimp at each end. Both
        // anchors belong to the same assembly, including on traversing mounts.
        private static void XebyllBundle(Forge b, Vector3 foot, Vector3 head, float radius)
        {
            Vector3 axis = head - foot;
            Vector3 offset = Vector3.Cross(axis, Vector3.up).normalized * (radius * 1.94f);
            for (int i = -1; i <= 1; i++)
                b.Tube(foot + offset * i, head + offset * i, radius, radius * .87f,
                    i == 0 ? BroodMuscle : BroodMuscle.Shade(.74f), 6);
            b.Tube(foot - axis * .029f, foot + axis * .124f, radius * 3.68f, radius * 3.21f, Joint, 8, BroodBronze);
            b.Tube(head + axis * .034f, head - axis * .142f, radius * 3.42f, radius * 3.09f, Joint, 8, BroodBronze);
        }

        // Sealed wheel motors and exposed flexures keep the little scouts low
        // enough to settle into the soil. Heavier workshops share an extra axle.
        private void XebyllWheels(Design design, GroundFrame frame, Spec d, Finish f)
        {
            design.Contact = (Plume.Tire, frame.Axle, frame.Belt);
            var b = design.Hull;
            bool scout = d.Role == Role.Scout;
            int axles = d.Tier + (d.MadeAt == Branch.Air && d.Tier > 1 ? 0 : 1);
            float tire = scout ? .167f : d.Tier == 3 ? .206f : .181f;
            float y = tire + .012f;
            for (int i = 0; i < axles; i++)
            {
                float z = frame.Length * Mathf.Lerp(-.65f, .631f, i / (axles - 1f));
                for (int s = -1; s <= 1; s += 2)
                {
                    var wheels = new Forge();
                    float x = frame.Axle * s;
                    float edge = s * frame.Belt;
                    Vector3 Rim(float offset) => V(edge * offset, 0, 0);
                    wheels.Tube(Rim(-1), Rim(1), tire, tire, Dark, 16);
                    wheels.Tube(Rim(.98f), Rim(1.11f), tire * .89f, tire * .74f, Joint, 14, FieldBronze);
                    wheels.Tube(Rim(1.1f), Rim(1.16f), tire * .414f, tire * .322f, Steel, 10, f.Carbon);
                    for (int pad = 0; pad < 16; pad++)
                    {
                        float a = pad * Mathf.PI / 8;
                        Vector3 radial = V(0, Mathf.Sin(a), Mathf.Cos(a));
                        Vector3 tread = radial * (tire - .009f);
                        wheels.Tube(Rim(-.94f) + tread, Rim(.94f) + tread, .009f, .009f, Joint, 4);
                        if (pad % 4 == 0)
                            wheels.Tube(Rim(1.107f) + tread * .55f, Rim(1.107f) + tread * .73f, .014f, .013f, Dark, 5);
                    }
                    b.Tube(V(x * .5f, y + .08f, z), V(x, y, z), .063f, .081f, Joint);
                    float top = 2 * tire + .054f;
                    b.Loft(x, Joint, f.Plate, .751f,
                        (z - tire * 1.24f, top - .083f, frame.Belt * .62f, .028f),
                        (z - tire * .66f, top + .007f, frame.Belt * 1.16f, .04f),
                        (z - tire * .106f, top + .039f, frame.Belt * 1.26f, .054f),
                        (z + tire * .52f, top + .009f, frame.Belt * 1.17f, .046f),
                        (z + tire * 1.17f, top - .081f, frame.Belt * .57f, .024f));
                    b.Tube(V(x * .64f, top + .016f, z), V(x, top + .027f, z), .034f, .031f, Joint);
                    b.Tube(V(x + edge * .89f, top + .036f, z), V(x + edge * 1.29f, top + .036f, z),
                        .037f, .028f, BroodBronze, 8, Joint);
                    if (i == axles - 1)
                        XebyllBundle(b, V(x * .722f, (frame.Deck + .08f) * .924f, .18f * frame.Length),
                            V(x, top + .041f, z - tire * .22f), .013f);
                    MountWheel(design, wheels, V(x, y, z), edge * 1.16f, f);
                }
            }
        }

        private static void XebyllGround(Design design, Spec d, GroundFrame frame, float deck, bool rover, Finish f)
        {
            var b = design.Hull;
            int tier = d.Tier;
            float w = frame.Axle * (rover ? .74f : 1.03f);
            float l = frame.Length;
            bool marine = d.Layer == Layer.Amphibious;
            float bow = marine ? 1.091f : 1.012f;
            b.Loft(0, Joint, Dark, .44f,
                (-.91f * l, deck * .56f, .76f * w, .16f * deck),
                (-.64f * l, deck * .46f, w, .29f * deck),
                (.61f * l, deck * .47f, w, .29f * deck),
                (.94f * l, deck * .54f, .69f * w, .15f * deck));
            b.Loft(0, f.Carbon, f.Plate, .56f,
                (-.945f * l, deck * .68f, w * .75f, .16f * deck),
                (-.74f * l, deck * .73f, w, .25f * deck),
                (-.413f * l, deck * .72f, w * 1.04f, .28f * deck),
                (.395f * l, deck * .719f, w, .281f * deck),
                (.742f * l, deck * .661f, w * .857f, .19f * deck),
                (bow * l, deck * .59f, (marine ? .32f : .526f) * w, .087f * deck));
            // The forward optical bench stays above the intake and below the swept bank.
            b.Hull(Chamfer, 0, (bow - .076f) * l, w * .515f, .111f, .56f * deck, .716f * deck, Joint, FieldBronze);
            float front = (bow - .076f) * l + .11f;
            b.Box(0, front, w * .461f, .009f, deck * .599f, deck * .671f, Glass);
            // Several small panes across the bow give the largest hulls a
            // repeatable scale instead of a single bright face-sized stripe.
            int panes = 2 + tier;
            for (int i = 1; i < panes; i++)
                b.Box((i * 2f / panes - 1) * w * .461f, front + .009f, .005f, .005f,
                    deck * .584f, deck * .682f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * w;
                b.Box(x * .388f, front + .011f, .011f, .005f, deck * .617f, deck * .65f, Lamp);
                // The forward shell laps over the seam in the narrower aft
                // panel. Both stop short of the sights and rotating banks.
                b.Rib(V(x * .87f, .913f * deck, .079f * l), V(x * 1.03f, 1.171f * deck, -.518f * l),
                    V(x * .719f, .786f * deck, -.923f * l), w * .235f, .074f, f, f.Plate, blunt: .47f);
                b.Rib(V(x * .49f, .628f * deck, .986f * l), V(x * 1.114f, 1.211f * deck, .414f * l),
                    V(x * .85f, 1.031f * deck, -.166f * l), w * .291f, .079f, f, f.Plate, blunt: .55f);
                if (marine)
                {
                    b.Tube(V(x * .687f, .653f * deck, -.744f * l), V(x * .698f, deck * .639f, -.983f * l),
                        .083f, .072f, FieldBronze, 10, Dark);
                }
                if (!rover)
                {
                    float rail = s * frame.Axle;
                    b.Loft(rail, Joint, f.Plate, .61f,
                        (-.89f * l, deck - .057f, frame.Belt * .738f, .051f),
                        (-.52f * l, deck - .024f, frame.Belt, .096f),
                        (.116f * l, deck - .065f, frame.Belt * .937f, .085f),
                        (.881f * l, deck - .127f, frame.Belt * .62f, .063f));
                    b.Box(rail, -.321f * l, frame.Belt * .724f, .031f, deck + .026f, deck + .068f, f.Stripe);
                    // Narrow stanchions support a continuous grip along the outboard service panels.
                    float handrail = rail + s * frame.Belt * .49f;
                    Vector3 PostTop(float z) => V(handrail, deck + .112f - .135f * z, z * l);
                    b.Tube(PostTop(-.162f), PostTop(.534f), .009f, .009f, Steel, 5);
                    for (int i = 0; i <= 3; i++)
                    {
                        Vector3 cap = PostTop(-.162f + .232f * i);
                        b.Tube(cap - Vector3.up * .144f, cap, .012f, .008f, Joint, 5);
                    }
                }
                if (d.Role == Role.Heavy && tier == 3)
                {
                    // Red Caldera's newer dorsal effect comes from the starboard
                    // cradle. Keep both growth cells on earlier replay models.
                    float cradle = x * .94f;
                    b.Loft(cradle, Joint, f.Plate, .69f,
                        (-.963f * l, deck, .103f, .079f), (-.788f * l, deck + .025f, .19f, .109f),
                        (-.37f * l, deck + .025f, .21f, .11f), (-.189f * l, deck, .129f, .054f));
                    if (s > 0 && d.Guns.Length > 2)
                    {
                        BroodCell(b, V(cradle, deck + .15f, -.693f * l), .137f, .185f, .079f, f);
                        XebyllVents(design, d, f, 2, V(cradle, deck + .218f, -.414f * l), Vector3.up, .081f);
                    }
                    else BroodCell(b, V(cradle, deck + .15f, -.559f * l), .158f, .377f, .09f, f);
                }
                if (d.Role == Role.Heavy && tier == 2)
                {
                    b.Loft(x * .81f, Joint, f.Plate, .52f,
                        (.47f * l, deck * .689f, .179f, .221f * deck),
                        (.68f * l, deck * .701f, .27f, .353f * deck),
                        (.887f * l, deck * .669f, .249f, .327f * deck),
                        (1.013f * l, deck * .596f, .178f, .173f * deck));
                    b.Rib(V(x * .53f, deck * .66f, .947f * l), V(x * 1.122f, deck * 1.216f, .832f * l),
                        V(x * 1.033f, deck * .874f, .513f * l), .106f, .056f, f, f.Edge, blunt: .443f);
                }
            }

            switch (d.Role)
            {
                case Role.Scout:
                    // A shallow skid protects the forward optics on rough ground.
                    b.Hull(Chamfer, 0, .94f * l, w * 1.09f, .144f, .058f, .242f, Steel, f.Plate);
                    for (int i = -2; i <= 2; i++)
                        b.Box(i * .117f, 1.077f * l, .042f, .068f, .046f, .097f, Joint);
                    BroodCell(b, V(0, deck + .041f, -.358f * l), .194f, .413f * l, .114f, f);
                    break;
                case Role.Tank:
                    // Fenjaw recesses the forward roller inside its bow.
                    float roller = 1.037f * l + (marine ? 0 : .233f);
                    float width = w * (marine ? .567f : .756f);
                    b.Hull(Chamfer, 0, roller - .207f, width + .066f, .236f, .101f, .264f, f.Plate, Joint);
                    for (int s = -1; s <= 1; s += 2)
                        b.Tube(V(s * .651f * w, .264f, .803f * l), V(s * width, .153f, roller),
                            .073f, .105f, FieldBronze);
                    b.Tube(V(-width, .153f, roller), V(width, .153f, roller), .077f, .077f, Steel);
                    for (int i = -2; i <= 2; i++)
                        b.Tube(V(.336f * i * width - .023f, .153f, roller), V(.336f * i * width + .023f, .153f, roller),
                            .086f, .086f, Joint);
                    BroodCell(b, V(0, deck + .051f, -.553f * l), w * .551f, l * .334f, .134f, f);
                    if (marine)
                    {
                        // The diving salvage rig carries the collected material in
                        // two pressure vessels over the aft halves of its tracks.
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float x = s * frame.Axle;
                            b.Loft(x, Joint, f.Plate, .904f,
                                (-1.015f * l, deck, .113f, .091f), (-.812f * l, deck + .041f, .195f, .165f),
                                (-.323f * l, deck + .036f, .181f, .159f), (.016f * l, deck - .026f, .118f, .07f));
                            for (int band = 0; band < 3; band++)
                            {
                                float z = (-.737f + .167f * band) * l;
                                b.Tube(V(x, deck + .041f, z - .016f), V(x, deck + .041f, z + .016f),
                                    .194f - .005f * band, .194f - .005f * band, FieldBronze);
                            }
                            b.Tube(V(x, deck, -.94f * l), V(x, deck, -1.051f * l), .112f, .097f, Steel, 10, Dark);
                        }
                        // Collection and delivery share the same transfer port.
                        float portZ = -.57f * l;
                        b.Post(frame.Axle, portZ, deck + .188f, deck + .263f, .073f, FieldBronze);
                        b.Post(frame.Axle, portZ, deck + .261f, deck + .278f, .051f, FieldGlass);
                        Socket(design, -1, V(frame.Axle, deck + .278f, portZ), Vector3.up);
                    }
                    break;
                case Role.Artillery:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // The mobile kiln stores its reserve in two long insulated
                        // banks, outboard of the triple swivel's swept volume.
                        float x = s * (tier == 2 ? frame.Axle : .438f * w);
                        float radius = tier == 2 ? .243f : .151f;
                        b.Loft(x, Joint, f.Plate, .82f, (.182f * l, deck, .089f, .077f),
                            (.345f * l, deck, radius, .13f), (.663f * l, deck - .024f, radius, .115f),
                            (.778f * l, deck - .036f, .094f, .084f));
                        BroodCell(b, V(x, deck + .132f, .48f * l), radius * .798f, .242f * l, .087f, f);
                    }
                    break;
                case Role.Heavy when tier == 2:
                    // The offset traverse leaves the starboard half of the deck free.
                    BroodCell(b, V(w * .19f, deck + .046f, -.61f * l), w * .452f, l * .262f, .126f, f);
                    break;
                case Role.AA when tier == 1:
                case Role.AA when tier == 2:
                    // The sensors are mounted on the two edges of this rear
                    // saddle. The culture can be replaced between their pivots.
                    b.Loft(0, Joint, f.Plate, .533f,
                        (-.928f * l, deck, w * .68f, .079f),
                        (-.726f * l, deck + .023f, w, .125f),
                        (-.447f * l, deck + .027f, w, .126f),
                        (-.262f * l, deck, w * .72f, .066f));
                    BroodCell(b, V(0, deck + .166f, -.608f * l), w * .418f, .246f * l, .09f, f);
                    break;
                case Role.AA:
                case Role.Radar:
                    b.Hull(Carapace, 0, 0, .306f, .388f, deck - .066f, deck + .079f, Joint, f.Plate);
                    BroodCell(b, V(0, deck - .015f, .621f * l), .189f, .201f * l, .091f, f);
                    break;
            }
        }

        private void XebyllEngineer(Design design, Branch branch, int tier, Finish f, float deck, GroundFrame frame)
        {
            var b = design.Hull;
            bool light = branch == Branch.Air;
            bool shore = branch == Branch.Naval;
            float width = (light ? .45f : shore ? .68f : .602f) * frame.Axle;
            float length = frame.Length;
            float roof = deck + (light ? .086f : .145f) + .034f * tier;
            float z = -.428f * length;
            b.Shell(0, Joint, f.Plate, .547f,
                (deck - .101f, z, width * .797f, .451f * length),
                (deck + .056f, z, width * 1.114f, .486f * length),
                (roof - .033f, z, width, .448f * length),
                (roof, z, width * .832f, .405f * length));
            float chamberLength = shore && tier == 3 ? .222f : length * .341f;
            BroodCell(b, V(0, roof + .028f, -.092f - chamberLength), width * .779f, chamberLength, .113f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * width;
                XebyllBundle(b, V(x * .939f, deck + .104f, -.083f), V(s * .169f, deck + .09f, .285f), .017f);
                if (shore)
                {
                    // A sealed sonar housing runs down each side of the littoral
                    // survey rig. Longer arrays carry more submerged transducers.
                    float housing = s * (frame.Axle + .167f);
                    float aft = tier == 1 ? -.178f : tier == 2 ? -.812f : -1.314f;
                    float fore = tier == 1 ? .954f : 1.074f;
                    float radius = tier == 1 ? .098f : .133f;
                    float y = deck + .077f;
                    design.Width = Mathf.Abs(housing) + radius;
                    b.Loft(housing, Joint, f.Plate, .641f,
                        (aft, y + .024f, .074f, .096f), (aft + .178f, y + .041f, radius, .153f),
                        (fore - .327f, y + .024f, radius, .152f), (fore, y - .063f, .093f, .132f));
                    for (int i = 0; i <= tier; i++)
                    {
                        float at = Mathf.Lerp(aft + .179f, fore - .321f, i / (float)tier);
                        b.Tube(V(x * .842f, deck - .012f, at), V(housing, y, at), .052f, .065f, Joint);
                        b.Hull(Circle12, housing, at, radius * .77f, .10f, y + .102f, y + .204f, Steel, FieldGlass);
                    }
                    b.Tube(V(housing, y - .048f, fore - .171f), V(housing, y - .066f, fore + .021f),
                        .078f, .074f, Joint, 10, Glass);
                }
                else if (light)
                {
                    // Slung under transports, these light frames have raised
                    // pickup rails. A second crossbeam supports the heavier bed.
                    float rail = s * frame.Axle * .704f;
                    float y = roof + (tier == 1 ? .322f : .243f);
                    float aft = -.814f * length;
                    float fore = tier == 1 ? -.072f : .165f;
                    b.Tube(V(rail, deck - .076f, aft), V(rail, y, z), .049f, .036f, FieldBronze);
                    b.Tube(V(rail, deck - .048f, fore), V(rail, y, z), .054f, .036f, Steel);
                    b.Tube(V(rail, y, z), V(0, y, z), .045f, .045f, Joint);
                    b.Hull(Chamfer, rail, z, .064f, .132f, y - .045f, y + .061f, Joint, f.Stripe);
                    if (tier == 1)
                    {
                        // Single-point pickup. Keep the sling clear of the boom.
                        b.Tube(V(rail, y, z), V(0, y + .149f, z), .035f, .039f, Steel);
                        b.Tube(V(rail, deck - .063f, -.22f), V(s * frame.Axle, deck - .075f, -.655f),
                            .067f, .052f, FieldBronze);
                    }
                    if (tier >= 2)
                    {
                        float mount = s * frame.Axle;
                        b.Tube(V(mount, deck, aft), V(mount, roof, aft), .085f, .061f, Steel);
                        b.Tube(V(mount, roof, aft), V(rail, y, z), .041f, .041f, Joint);
                        b.Tube(V(mount, roof, aft), V(0, roof, aft), .056f, .056f, f.Plate);
                        b.Hull(Carapace, mount, aft, .113f, .199f, roof - .083f, roof + .076f, Joint, f.Plate);
                        b.Box(mount, aft, .087f, .024f, roof + .073f, roof + .08f, f.Stripe);
                        for (int pin = -1; pin <= 1; pin += 2)
                            b.Post(mount, aft + .108f * pin, roof + .065f, roof + .091f, .029f, BroodBronze);
                    }
                    if (tier == 3)
                    {
                        b.Loft(rail, Joint, f.Plate, .56f,
                            (-.759f, deck, .136f, .105f), (-.411f, deck + .045f, .176f, .16f),
                            (.161f, deck + .032f, .129f, .113f));
                        XebyllHatch(b, V(rail, deck + .175f, -.324f), .112f, .213f, .054f, f);
                    }
                }
                else
                {
                    // Standard mobile workshops carry progressively larger stock
                    // cassettes. The highest tier also has a broad grading blade.
                    for (int i = 0; i < tier; i++)
                    {
                        float at = -.163f - i * .315f;
                        float half = tier == 1 ? .078f : tier == 2 ? .151f : .207f;
                        float rack = x + s * (half - .037f);
                        b.Shell(rack, Joint, f.Plate, .682f, (deck - .041f, at, half * .82f, .128f),
                            (roof - .038f, at, half, .153f), (roof + .026f, at, half * .82f, .119f));
                        b.Box(rack, at, half * .798f, .016f, roof + .018f, roof + .036f, i == 0 ? f.Stripe : BroodBronze);
                        b.Panel(rack, at - .069f, half * .65f, .039f, roof + .031f, f);
                        b.Post(rack, at + .067f, roof + .024f, roof + .043f, .022f, f.Carbon);
                    }
                    if (tier == 3)
                    {
                        b.Tube(V(x, .319f, .656f), V(s * .628f, .235f, 1.212f), .066f, .086f, Joint);
                        b.Hull(Chamfer, s * .423f, 1.279f, .441f, .106f, .085f, .429f, FieldBronze, Steel, .148f, -s * 9);
                        b.Box(s * .413f, 1.367f, .431f, .051f, .074f, .147f, Joint, -s * 9);
                    }
                }
            }
            if (shore && tier == 3)
            {
                // A broad cable winch mounts between the aft rails.
                b.Tube(V(-.493f, roof, -.978f), V(.493f, roof, -.978f), .248f, .248f, Joint, 12, Steel);
                for (int i = -4; i <= 4; i++)
                {
                    float x = i * .096f;
                    b.Tube(V(x - .039f, roof, -.978f), V(x + .039f, roof, -.978f), .261f, .261f, FieldRubber);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(V(s * .393f, roof, -.978f), V(s * .498f, roof, -.978f),
                        .292f, .295f, f.Plate, 12, FieldBronze);
                    b.Hull(Carapace, s * .515f, -.978f, .096f, .336f, deck - .034f, roof + .076f, Joint, f.Plate);
                }
            }
            b.Post(0, .291f, deck - .054f, deck + .134f, .194f, FieldBronze);
            float reach = shore ? 1.157f : light ? .683f : .793f;
            EngineerArm(design, V(0, deck + .141f, .291f), reach + (tier - 1) * .141f, f);
        }

        private void XebyllRecoveryPods(Design design, Role role, float deck, Finish f)
        {
            var b = design.Hull;
            if (role == Role.Shield)
            {
                // The nurse circulates repair medium through two reciprocating pumps.
                // A separate return filter sits behind the high-pressure rack.
                BroodCell(b, V(0, deck + .052f, -.788f), .215f, .184f, .117f, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .237f;
                    XebyllBundle(b, V(x * .827f, deck + .089f, -.345f), V(x, deck + .123f, .216f), .018f);
                    b.Post(x, .367f, deck - .097f, deck + .229f, .176f, Joint);
                    var pump = new Forge();
                    pump.Post(0, 0, -.166f, .049f, .127f, FieldGlass);
                    pump.Shell(0, Joint, f.Plate, 1, (.03f, 0, .128f, .128f),
                        (.06f, 0, .165f, .165f), (.112f, 0, .132f, .132f));
                    pump.Tube(V(0, .108f, 0), V(0, .127f, 0), .091f, .082f, BroodBronze, 12, Joint);
                    pump.Tube(V(0, .124f, 0), V(0, .135f, 0), .059f, .054f, Glass, 10, BroodTeal);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3;
                        pump.Post(.108f * Mathf.Cos(a), .108f * Mathf.Sin(a), .104f, .12f, .011f, Steel);
                    }
                    // One pump supplies the visible flow, the other is the return.
                    Articulate(design, pump, V(x, deck + .268f, .367f), Motion.Pulse, s < 0 ? 0 : 1,
                        tip: s > 0 ? Vector3.up * .135f : default);
                }
                return;
            }

            // Keep the grazer's moving chamber inside its seat at full extension
            // and clear of both insulated shells throughout the stroke.
            b.Hull(Chamfer, 0, -.065f, .414f, .773f, deck - .124f, deck + .143f, Joint, f.Carbon);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .518f * s;
                b.Loft(x, Joint, f.Plate, .67f,
                    (-.82f, deck + .056f, .096f, .116f), (-.49f, deck + .132f, .205f, .194f),
                    (.271f, deck + .163f, .213f, .239f), (.667f, deck + .088f, .091f, .094f));
                b.Box(x, .141f, .1f, .054f, deck + .365f, deck + .397f, f.Stripe);
                b.Hull(Chamfer, .483f * s, -.966f, .151f, .193f, .216f, deck + .253f, Joint, f.Plate);
            }
            b.Hull(Chamfer, 0, -1.118f, .47f, .142f, .184f, deck + .074f, FieldBronze, Joint);
            b.Box(0, -1.264f, .375f, .024f, .367f, deck, Dark);
            var chamber = new Forge();
            chamber.Hull(Carapace, 0, 0, .292f, .686f, -.224f, .063f, FieldRubber, FieldBronze);
            BroodCell(chamber, V(0, .092f, 0), .231f, .547f, .116f, f);
            Articulate(design, chamber, V(0, deck + .284f, -.061f), Motion.Pulse,
                tip: Vector3.up * .16f);
        }
    }
}
