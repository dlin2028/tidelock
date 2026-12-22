using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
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

        private void XebyllWheels(Design design, GroundFrame frame, Spec d, Finish f)
        {
            design.Contact = (Plume.Tire, frame.Axle, frame.Belt);
            var b = design.Hull;
            bool scout = d.Role == Role.Scout;
            int axles = d.Tier + 1;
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
            b.Hull(Chamfer, 0, (bow - .076f) * l, w * .515f, .111f, .56f * deck, .716f * deck, Joint, FieldBronze);
            float front = (bow - .076f) * l + .11f;
            b.Box(0, front, w * .461f, .009f, deck * .599f, deck * .671f, Glass);
            int panes = 2 + tier;
            for (int i = 1; i < panes; i++)
                b.Box((i * 2f / panes - 1) * w * .461f, front + .009f, .005f, .005f,
                    deck * .584f, deck * .682f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * w;
                b.Box(x * .388f, front + .011f, .011f, .005f, deck * .617f, deck * .65f, Lamp);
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
                    b.Hull(Chamfer, 0, .94f * l, w * 1.09f, .144f, .058f, .242f, Steel, f.Plate);
                    for (int i = -2; i <= 2; i++)
                        b.Box(i * .117f, 1.077f * l, .042f, .068f, .046f, .097f, Joint);
                    BroodCell(b, V(0, deck + .041f, -.358f * l), .194f, .413f * l, .114f, f);
                    break;
                case Role.Tank:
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
                        float portZ = -.57f * l;
                        b.Post(frame.Axle, portZ, deck + .188f, deck + .263f, .073f, FieldBronze);
                        b.Post(frame.Axle, portZ, deck + .261f, deck + .278f, .051f, FieldGlass);
                        Socket(design, -1, V(frame.Axle, deck + .278f, portZ), Vector3.up);
                    }
                    break;
                case Role.Artillery:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (tier == 1)
                        {
                            // A pair of swept guards arches over the Seeder’s forward track runs.
                            Vector3 Guard(float offset, float height, float z) =>
                                V(s * (frame.Axle + offset), deck + height, z * l);
                            b.Rib(Guard(-.059f, -.041f, .798f), Guard(.353f, .213f, .573f),
                                Guard(.083f, .024f, -.166f), .139f, .084f, f, f.Stripe, blunt: .41f);
                            b.Rib(Guard(-.059f, .017f, .405f), Guard(.24f, .222f, .24f),
                                Guard(.056f, .012f, -.297f), .101f, .074f, f, f.Edge, blunt: .35f);
                        }
                        float x = s * (tier == 2 ? frame.Axle : .438f * w);
                        float radius = tier == 2 ? .243f : .151f;
                        b.Loft(x, Joint, f.Plate, .82f, (.182f * l, deck, .089f, .077f),
                            (.345f * l, deck, radius, .13f), (.663f * l, deck - .024f, radius, .115f),
                            (.778f * l, deck - .036f, .094f, .084f));
                        BroodCell(b, V(x, deck + .132f, .48f * l), radius * .798f, .242f * l, .087f, f);
                    }
                    break;
                case Role.Heavy when tier == 2:
                    BroodCell(b, V(w * .19f, deck + .046f, -.61f * l), w * .452f, l * .262f, .126f, f);
                    break;
                case Role.AA when tier == 1:
                case Role.AA when tier == 2:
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

        private void XebyllEngineer(Design design, int tier, Finish f, float deck, GroundFrame frame)
        {
            var b = design.Hull;
            float width = .602f * frame.Axle;
            float length = frame.Length;
            float roof = deck + .145f + .034f * tier;
            float z = -.428f * length;
            b.Shell(0, Joint, f.Plate, .547f,
                (deck - .101f, z, width * .797f, .451f * length),
                (deck + .056f, z, width * 1.114f, .486f * length),
                (roof - .033f, z, width, .448f * length),
                (roof, z, width * .832f, .405f * length));
            float chamberLength = length * .341f;
            BroodCell(b, V(0, roof + .028f, -.092f - chamberLength), width * .779f, chamberLength, .113f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * width;
                XebyllBundle(b, V(x * .939f, deck + .104f, -.083f), V(s * .169f, deck + .09f, .285f), .017f);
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
            b.Post(0, .291f, deck - .054f, deck + .134f, .194f, FieldBronze);
            float reach = .793f;
            EngineerArm(design, V(0, deck + .141f, .291f), reach + (tier - 1) * .141f, f);
        }

        private void XebyllRecoveryPods(Design design, Role role, float deck, Finish f)
        {
            var b = design.Hull;
            if (role == Role.Shield)
            {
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
                    Articulate(design, pump, V(x, deck + .268f, .367f), Motion.Pulse, s < 0 ? 0 : 1,
                        tip: s > 0 ? Vector3.up * .135f : default);
                }
                return;
            }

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
