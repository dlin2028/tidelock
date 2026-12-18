using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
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
                    b.Loft(x, Joint, f.Plate, .59f,
                        (z - tire * 1.22f, top - .103f, frame.Belt * .85f, .022f),
                        (z - tire * .54f, top, frame.Belt * 1.19f, .033f),
                        (z + tire * .39f, top + .018f, frame.Belt * 1.22f, .032f),
                        (z + tire * 1.29f, top - .093f, frame.Belt * .71f, .023f));
                    b.Box(x, z, frame.Belt * .82f, .021f, top + .031f, top + .051f, f.Stripe);
                    b.Tube(V(x * .64f, top - .075f, z), V(x, top, z), .046f, .043f, FieldRubber);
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
                b.Rib(V(x * .537f, .617f * deck, .933f * l), V(x, 1.296f * deck, .138f * l),
                    V(x * .79f, .832f * deck, -.891f * l), w * .162f, .061f, f, f.Stripe, blunt: .32f);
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
                    b.Box(rail, -.321f * l, frame.Belt * .724f, .044f, deck + .026f, deck + .068f, f.Stripe);
                    b.Panel(rail, -.588f * l, frame.Belt * .58f, .124f, deck + .076f, f);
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
                    b.Hull(Chamfer, cradle, -.559f * l, .207f, .459f, deck - .138f, deck + .13f, Joint, f.Plate);
                    if (s > 0 && d.Guns.Length > 2)
                    {
                        XebyllHatch(b, V(cradle, deck + .15f, -.693f * l), .137f, .185f, .079f, f);
                        XebyllVents(design, d, f, 2, V(cradle, deck + .218f, -.414f * l), Vector3.up, .081f);
                    }
                    else XebyllHatch(b, V(cradle, deck + .15f, -.559f * l), .137f, .363f, .079f, f);
                }
                if (d.Role == Role.Heavy && tier == 2)
                {
                    b.Hull(Chamfer, x * .81f, .803f * l, .251f, .247f, deck * .335f, deck + .032f,
                        Joint, f.Plate, .197f, s * 11);
                    b.Box(x * .827f, .867f * l, .139f, .023f, deck + .022f, deck + .04f, f.Stripe, s * 11);
                }
            }

            switch (d.Role)
            {
                case Role.Scout:
                    // A low, serrated scoop remains visible during the burrow transition.
                    b.Hull(Chamfer, 0, .94f * l, w * 1.09f, .144f, .058f, .242f, Steel, f.Plate);
                    for (int i = -2; i <= 2; i++)
                        b.Box(i * .117f, 1.077f * l, .042f, .068f, .046f, .097f, Joint);
                    XebyllHatch(b, V(0, deck, -.543f * l), .165f, .276f, .085f, f);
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
                    XebyllHatch(b, V(0, deck + .013f, -.543f * l), w * .532f, l * .298f, .104f, f);
                    if (marine)
                    {
                        // The diving salvage rig carries the collected material in
                        // two pressure vessels over the aft halves of its tracks.
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float x = s * frame.Axle;
                            b.Loft(x, Joint, f.Plate, .819f,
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
                        b.Loft(x, Joint, FieldRubber, .82f, (.182f * l, deck, .089f, .077f),
                            (.345f * l, deck, radius, .13f), (.663f * l, deck - .024f, radius, .115f),
                            (.778f * l, deck - .036f, .094f, .084f));
                        XebyllHatch(b, V(x, deck + .101f, .48f * l), radius * .778f, .247f, .045f, f);
                    }
                    break;
                case Role.Heavy when tier == 2:
                case Role.AA when tier == 1:
                    XebyllHatch(b, V(0, deck + .016f, -.59f * l), w * .482f, l * .266f, .092f, f);
                    break;
                case Role.AA when tier == 2:
                    b.Hull(Chamfer, 0, -.613f, .577f, .277f, deck - .096f, deck + .132f, Joint, f.Plate);
                    for (int s = -1; s <= 1; s += 2)
                        XebyllHatch(b, V(s * .273f, deck + .142f, -.637f), .168f, .201f, .063f, f);
                    break;
                case Role.AA:
                case Role.Radar:
                    b.Hull(Chamfer, 0, 0, .306f, .388f, deck - .066f, deck + .079f, Joint, f.Plate);
                    XebyllHatch(b, V(0, deck - .015f, .613f * l), .189f, .221f, .079f, f);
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
            b.Hull(Chamfer, 0, z, width, .46f * length, deck - .101f, roof, Joint, f.Plate);
            float chamberLength = shore && tier == 3 ? .222f : length * .341f;
            XebyllHatch(b, V(0, roof + .017f, -.092f - chamberLength), width * .695f, chamberLength, .073f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * width;
                b.Tube(V(x, deck + .059f, -.083f), V(s * .134f, deck + .107f, .285f), .039f, .051f, FieldRubber);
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
                        b.Hull(Chamfer, mount, aft, .105f, .199f, roof - .083f, roof + .076f, FieldBronze, f.Stripe);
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
                        b.Hull(Chamfer, rack, at, half, .146f, deck - .041f, roof + .026f, Joint, f.Plate);
                        b.Box(rack, at, half * .827f, .023f, roof + .018f, roof + .036f, f.Stripe);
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
                    b.Hull(Chamfer, s * .515f, -.978f, .096f, .336f, deck - .034f, roof + .076f, Joint, f.Stripe);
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
                XebyllHatch(b, V(0, deck + .074f, -.381f), .282f, .453f, .135f, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .237f;
                    b.Tube(V(x, deck + .046f, -.345f), V(x, deck + .107f, .367f), .054f, .07f, FieldRubber);
                    b.Post(x, .367f, deck - .097f, deck + .229f, .176f, Joint);
                    var pump = new Forge();
                    pump.Post(0, 0, -.166f, .049f, .127f, FieldGlass);
                    pump.Hull(Circle12, 0, 0, .151f, .151f, .03f, .128f, f.Plate, FieldBronze);
                    pump.Box(0, 0, .096f, .035f, .126f, .134f, f.Badge);
                    pump.Box(0, 0, .035f, .096f, .127f, .135f, f.Badge);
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
            XebyllHatch(chamber, V(0, .092f, 0), .204f, .546f, .106f, f);
            Articulate(design, chamber, V(0, deck + .284f, -.061f), Motion.Pulse,
                tip: Vector3.up * .16f);
        }
    }
}
