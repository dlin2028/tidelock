using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void Ground(Design design, Spec d, int faction, int tier, Finish f)
        {
            switch (d.Role)
            {
                case Role.Ark:
                case Role.Behemoth:
                    Crawler(design, d, faction, f);
                    return;
            }

            GroundFrame frame = GroundFrame.For(d.Role, tier, faction);
            design.Width = frame.Axle + frame.Belt;
            design.Length = frame.Length;
            if (d.Layer == Layer.Hover) LiftPods(design, frame, faction, f);
            else if (d.Role == Role.Scout || d.Role == Role.Engineer) RoverWheels(design, frame, d, f);
            else Treads(design, frame, d, f);
            GroundDeck(design, frame, d, f);

            float deck = frame.Deck;
            switch (d.Role)
            {
                case Role.Engineer:
                    WorkCab(design, d, deck, f);
                    break;
                case Role.Scout:
                    Outrider(design, faction, deck, f);
                    break;
                case Role.Shield:
                case Role.Jammer:
                case Role.Stealth:
                case Role.Radar:
                    if (d.Id != "0.mobileshield2" || d.Capacity == 0) RelayRig(design, d, deck, f);
                    break;
                case Role.AA:
                    SkyMount(design, V(0, deck + .066f, -.055f), 0, f, true, tier, faction);
                    break;
                default:
                    bool heavy = d.Role == Role.Heavy;
                    bool siege = d.Role == Role.Artillery;
                    bool elite = heavy && tier == 3;
                    float size = heavy ? (elite ? .56f : .492f) :
                        siege ? (tier == 1 ? .336f : .426f) : tier == 2 ? .421f : .389f;
                    float length = siege ? 2.12f + .17f * tier : elite ? 1.98f : heavy ? 1.80f : tier == 2 ? 1.64f : 1.54f;
                    float bore = elite ? .081f : heavy ? .068f : siege ? .062f : .053f;
                    bool twin = elite && faction != 2;
                    GroundBattery(design, V(0, deck + .058f, siege ? -.398f : .056f), 0, size, length, bore,
                        f, twin, faction, siege, tier);
                    break;
            }
        }

        private static void CoolingSlots(Forge b, Vector3 start, Vector3 end, Vector3 startWidth, Vector3 endWidth, Vector3 lift)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt((end - start).magnitude * 13), 3, 8);
            Vector3 step = (end - start) / count;
            for (int index = 0; index < count; index++)
            {
                Vector3 across = Vector3.Lerp(startWidth, endWidth, (index + .5f) / count);
                Vector3 foot = start + step * (index + .1f) - lift * .12f;
                Vector3 crown = foot + step * .53f + lift;
                Vector3 back = foot + step * .72f;
                b.Quad(foot - across, foot + across, crown + across, crown - across, Steel, lift);
                b.Quad(crown - across, crown + across, back + across, back - across, Joint, lift);
            }
        }

        private static void DriveBlade(Forge b, Finish f, int side,
            params (float z, float x, float top, float width, float height)[] rails)
        {
            Vector3 At(int index, float across, float down)
            {
                var p = rails[index];
                return V(side * (p.x + across * p.width), p.top - p.height * down, p.z);
            }
            void Strip(int i, float x, float y, float endX, float endY, Alloy coat, Vector3 normal)
            {
                b.Quad(At(i, x, y), At(i + 1, x, y), At(i + 1, endX, endY), At(i, endX, endY), coat, normal);
            }
            for (int i = 0; i < rails.Length - 1; i++)
            {
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    Vector3 normal = Vector3.right * (edge * side);
                    Strip(i, edge * .36f, .055f, edge * .54f, 0, f.Edge, Vector3.up);
                    Strip(i, edge * .54f, 0, edge, .32f, i == 0 ? f.Stripe : f.Plate, normal + Vector3.up);
                    Strip(i, edge, .32f, edge * .92f, .71f, f.Carbon, normal);
                    Strip(i, edge * .92f, .71f, edge * .56f, 1, Joint, normal + Vector3.down);
                }
                Strip(i, -.56f, 1, .56f, 1, f.Carbon, Vector3.down);
                Strip(i, -.36f, .055f, .36f, .055f, f.Carbon, Vector3.up);
                if (i == 1 && rails[i].width > .08f)
                {
                    CoolingSlots(b, At(i, 0, .055f), At(i + 1, 0, .055f),
                        Vector3.right * (.34f * rails[i].width), Vector3.right * (.34f * rails[i + 1].width),
                        Vector3.up * (.11f * rails[i].height));
                }
                else Strip(i, -.25f, .039f, .25f, .039f, i == 0 ? Joint : f.Stripe, Vector3.up);
            }
            void End(int i, Vector3 normal)
            {
                b.Quad(At(i, -.54f, 0), At(i, .54f, 0), At(i, 1, .32f), At(i, -1, .32f), f.Edge, normal);
                b.Quad(At(i, -1, .32f), At(i, 1, .32f), At(i, .92f, .71f), At(i, -.92f, .71f), i == 0 ? Dark : Glass, normal);
                b.Quad(At(i, -.92f, .71f), At(i, .92f, .71f), At(i, .56f, 1), At(i, -.56f, 1), f.Carbon, normal);
            }
            End(0, Vector3.back);
            End(rails.Length - 1, Vector3.forward);
        }

        private void RoverWheels(Design design, GroundFrame frame, Spec d, Finish f)
        {
            design.Contact = (Plume.Tire, frame.Axle, frame.Belt);
            bool scout = d.Role == Role.Scout;
            int axles = scout || d.Tier == 1 ? 2 : 3;
            float tire = scout ? .209f : .235f;
            float hub = tire + .012f;
            Forge b = design.Hull;
            for (int row = 0; row < axles; row++)
            {
                float z = frame.Length * Mathf.Lerp(-.677f, .626f, (float)row / (axles - 1));
                float span = frame.Axle;
                b.Tube(V(-span, hub, z), V(span, hub, z), .058f, .058f, Joint, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    var wheels = new Forge();
                    float x = side * span, r = side * frame.Belt;
                    wheels.Tube(V(-r, 0, 0), V(r, 0, 0), tire, tire, Dark, 18);
                    wheels.Tube(V(r * .94f, 0, 0), V(r * 1.09f, 0, 0), tire * .86f, tire * .74f, Dark, 16);
                    wheels.Tube(V(r * 1.08f, 0, 0), V(r * 1.13f, 0, 0), tire * .72f, tire * .67f, Steel, 14, Joint);
                    wheels.Tube(V(r * 1.11f, 0, 0), V(r * 1.24f, 0, 0), tire * .55f, tire * .46f, f.Carbon, 8, f.Plate);
                    for (int i = 0; i < 20; i++)
                    {
                        float angle = i * Mathf.PI / 10;
                        Vector3 radial = V(0, Mathf.Sin(angle), Mathf.Cos(angle));
                        Vector3 pad = radial * (tire - .022f);
                        wheels.Tube(pad - Vector3.right * r, pad + Vector3.right * r, .022f, .022f, Joint.Shade(.66f), 4);
                        if (i % 4 == 0)
                        {
                            Vector3 spoke = V(r * 1.249f, 0, 0);
                            wheels.Tube(spoke + radial * .04f, spoke + radial * (tire * .54f), .016f, .009f, Steel, 4);
                        }
                    }
                    b.Tube(V(x * .48f, .30f, z - .15f), V(x * .87f, hub, z), .023f, .031f, Steel, 6);
                    float h = 2 * tire + .047f;
                    float w = frame.Belt * 1.26f;
                    float a = Mathf.Abs(x);
                    DriveBlade(b, f, side, (z - tire * 1.19f, a, h - .079f, w * .89f, .066f),
                        (z - tire * .54f, a, h + .04f, w, .078f),
                        (z + tire * .41f, a, h + .045f, w, .078f),
                        (z + tire * 1.21f, a, h - .072f, w * .86f, .061f));
                    b.Tube(V(x * .6f, frame.Deck - .062f, z), V(x - r * .71f, h, z), .024f, .018f, Joint, 5);
                    MountWheel(design, wheels, V(x, hub, z), r * 1.25f, f);
                }
            }
        }

        private void LiftPods(Design design, GroundFrame frame, int faction, Finish f)
        {
            Forge b = design.Hull;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * frame.Axle, w = frame.Belt * 1.52f, l = frame.Length, h = frame.Deck;
                b.Loft(x, Joint, f.Plate, .67f, (-l, h * .51f, w * .59f, h * .28f),
                    (-l * .68f, h * .57f, w, h * .51f), (-.1f, h * .51f, w * .9f, h * .45f),
                    (l * .54f, h * .51f, w * .81f, h * .43f), (l * .92f, h * .37f, w * .52f, h * .31f),
                    (l * 1.16f, h * .31f, .012f, .016f));
                b.Loft(x + side * .067f, f.Plate, f.Edge, .51f, (-l * .77f, .176f, .081f, .094f),
                    (-.31f, .17f, w * .731f, .151f), (.18f, .171f, .14f, .128f),
                    (l * .91f, .131f, .032f, .018f));
                b.Tube(V(x, h * .53f, -.72f * l), V(x, h * .53f, -1.023f * l), .143f, .106f, Steel, 12, Dark);
                b.Tube(V(x, h * .53f, -l), V(x, h * .53f, -1.027f * l), .076f, .062f, Joint, 10, f.Core);
                float a = frame.Axle + w * .61f;
                DriveBlade(b, f, side, (-l * 1.16f, a + .141f, .294f, w * .53f, .135f),
                    (-l * .67f, a + .071f, h + .063f, w * .82f, .22f),
                    (-l * .13f, a, h + .053f, w * .85f, .223f),
                    (l * .55f, a, h, w * .78f, .185f),
                    (l * 1.20f, a - .129f, .154f, .018f, .063f));
                b.Hull(Armor(faction), x, .314f, w * .51f, .526f, h * .66f, h + .027f, f.Plate, f.Stripe, .39f);
                GroundVent(design, V(x, h + .027f, -.56f * l), w * .759f, f);
            }
        }

        private void Treads(Design design, GroundFrame frame, Spec d, Finish f)
        {
            design.Contact = (Plume.Tread, frame.Axle, frame.Belt);
            Forge b = design.Hull;
            float belt = frame.Belt;
            float height = frame.Deck * .805f;
            float half = frame.Length - height * .44f;
            int rollers = d.Role == Role.Heavy ? 7 : 6;
            for (int side = -1; side <= 1; side += 2)
            {
                var shoes = new Forge();
                float x = side * frame.Axle, edge = side * belt;
                b.Box(x - edge * .38f, 0, belt * .56f, half, height * .214f, height * .93f, Dark);
                float outer = frame.Length;
                float run = Mathf.Floor((half - .191f) * 10) * .1f;
                for (int i = 0; i < rollers; i++)
                {
                    float z = Mathf.Lerp(-run + .056f, run - .056f, (float)i / (rollers - 1));
                    float r = Mathf.Min(height * .395f, (run - .056f) / (rollers - 1) * .96f);
                    float y = r + .039f;
                    b.Roller(design.Profile, V(x, y, z), V(x + edge * .874f, y, z), r, r, Dark, 12);
                    b.Roller(design.Profile, V(x + edge * .84f, y, z), V(x + edge * .91f, y, z), r * .817f, r * .727f, Steel, 10, f.Plate.Shade(.65f));
                    b.Roller(design.Profile, V(x + edge * .89f, y, z), V(x + edge * 1.012f, y, z), r * .385f, r * .32f, Joint, 8, Steel);
                }
                for (int i = -Mathf.RoundToInt(run * 10); i <= Mathf.RoundToInt(run * 10); i++)
                {
                    float z = i * .1f;
                    shoes.Box(x, z, belt, .042f, 0, .035f, Joint);
                    shoes.Box(x, z, belt * .861f, .026f, -.003f, .009f, Dark);
                }

                b.Box(x, 0, belt * .923f, run, .01f, .04f, Dark);
                b.Box(x, 0, belt, half, height - .039f, height, Dark);
                for (int end = -1; end <= 1; end += 2)
                {
                    float y = height * .616f;
                    float z = end * half;
                    b.Roller(design.Profile, V(x, y, z), V(x + edge * .95f, y, z), height * .29f, height * .29f, Joint, 12, Steel);
                    b.Roller(design.Profile, V(x + edge * .94f, y, z), V(x + edge, y, z), height * .19f, height * .173f, f.Plate, 10, Dark);
                    Vector3 prev = V(x, .011f, end * run);
                    for (int i = 0; i <= 9; i++)
                    {
                        float a = Mathf.Lerp(-1.18f, Mathf.PI * .5f, i / 9f);
                        Vector3 next = V(x, y + Mathf.Sin(a) * (height - y), end * (half + Mathf.Cos(a) * (outer - half)));
                        Vector3 step = next - prev;
                        Vector3 normal = V(0, -end * step.z, end * step.y).normalized;
                        Vector3 across = Vector3.right * belt;
                        Vector3 inset = normal * .034f;
                        b.Quad(prev - across, prev + across, next + across, next - across, Dark, normal);
                        b.Quad(prev + across * side, next + across * side, next + across * side - inset,
                            prev + across * side - inset, Joint, Vector3.right * side);
                        int bars = i == 0 ? 4 : 1;
                        for (int j = 0; j < bars; j++)
                        {
                            Vector3 cross = prev + step * ((j + .5f) / bars) + normal * .002f;
                            b.Tube(cross - across, cross + across, .014f, .014f, Joint, 4, Steel);
                        }
                        prev = next;
                    }
                }
                TrackArmor(b, x, side, frame, d, f);
                Articulate(design, shoes, Vector3.zero, Motion.Drive, side);
            }
        }

        private static void TrackArmor(Forge b, float x, int side, GroundFrame frame, Spec d, Finish f)
        {
            float y = frame.Deck, w = frame.Belt * 1.13f, l = frame.Length;
            bool heavy = d.Role == Role.Heavy;
            bool marine = d.Layer == Layer.Amphibious;
            float outset = d.Faction == 2 ? .1f : d.Faction == 1 ? .059f : 0;
            float width = w + outset;
            float tip = marine ? 1.081f : d.Faction == 2 ? 1.017f : .93f;
            float back = d.Faction == 1 ? 1.077f : .955f;
            float round = d.Faction == 3 ? .58f : d.Faction == 2 ? .46f : .28f;
            b.Loft(x, Joint, f.Plate, round,
                (-l * back, y * .826f, width * .74f, y * .09f),
                (-l * .76f, y * .874f, width, y * .143f),
                (-l * .346f, y * .845f, w, y * .195f),
                (l * .425f, y * .862f, w, y * .144f),
                (l * .742f, y * .855f, w, y * .129f),
                (l * tip, y * .771f, w * .706f, .027f));
            float edge = x + side * w * .976f;
            if (marine)
            {
                b.Loft(x + side * w * .74f, f.Plate, f.Edge, .773f,
                    (-l * .903f, y * .76f, .064f, .107f), (-.518f, y * .712f, .083f, .14f),
                    (.543f, y * .68f, .093f, .131f), (l * 1.075f, y * .73f, .056f, .055f));
                b.Tube(V(x, y * .712f, -.752f), V(x, y * .696f, -l * 1.029f), .098f, .087f, Steel, 10, Dark);
            }
            int sections = heavy ? 6 : 5;
            for (int i = 0; i < sections; i++)
            {
                float z = ((i + .5f) / sections - .5f) * l * 1.5f;
                float h = l * .719f / sections;
                float toe = y * (heavy ? .34f : .47f);
                float top = y + (d.Faction == 3 ? .061f - .018f * i : .011f);
                float lead = d.Faction == 1 ? .076f : d.Faction == 2 ? -.055f : .023f;
                Alloy face = i == 1 ? f.Stripe : f.Plate;
                Vector3 heel = V(edge, toe, z - h), c = V(edge - side * .031f, top - .023f, z + h + lead);
                b.Quad(heel, V(heel.x, toe, z + h), c, V(c.x, c.y, c.z - 2 * h), face.Shade(.834f), Vector3.right * side);
                b.Quad(V(c.x, c.y, c.z - 2 * h), c, V(x, top, z + h), V(x, top, z - h), face, Vector3.up);
                b.Box(x - side * .042f, z, .049f, h * .97f, y - .041f, top, f.Plate.Shade(.914f));
                float hinge = edge - side * .048f;
                b.Tube(V(hinge, top, z - .42f * h), V(hinge, top, z + .42f * h), .016f, .016f, Joint, 6, Steel);
            }
            float a = frame.Axle + w * .34f;
            if (heavy)
            {
                // Keep the hinged skirt close to the belt and expose the road wheels.
                float skirt = w * (d.Tier == 3 ? .28f : .21f);
                for (int i = 0; i < 3; i++)
                {
                    float z = (1 - i) * .463f * l;
                    float dx = edge + side * skirt * .31f;
                    b.Hull(Chamfer, dx, z, skirt, l * .223f, y * .43f, y * .942f,
                        f.Plate.Shade(.8f), f.Edge, .13f);
                    b.Tube(V(dx, y * .941f, z - .093f), V(dx, y * .941f, z + .093f),
                        .018f, .018f, Joint, 6, Steel);
                }
            }
            float r = w * (heavy ? 1.13f : 1.02f);
            float h0 = y + (heavy ? .081f : .062f);
            switch (d.Faction)
            {
                case 1:
                    // A removable drive cover sits directly over the rear sprocket.
                    b.Hull(Chamfer, x, -.817f * l, w, .18f * l, y * .85f, y + .066f, Joint, f.Plate);
                    b.Panel(x, -.817f * l, .63f * w, .114f * l, y + .07f, f);
                    b.Box(x, .797f * l, w * .67f, .035f, y * .935f, y + .013f, f.Edge);
                    break;
                case 0:
                    DriveBlade(b, f, side, (-l * 1.051f, a + .037f, h0 + .031f, r * .69f, .141f),
                        (-l * .69f, a + .049f, h0 + .071f, r * 1.063f, .208f),
                        (-l * .327f, a + .017f, h0, r, .209f),
                        (-l * .154f, a, y + .018f, r * .491f, .113f));
                    DriveBlade(b, f, side, (-l * .072f, a + .032f, y + .023f, r * .62f, .144f),
                        (l * .265f, a + .036f, h0, r, .184f),
                        (l * .821f, a, h0 - .018f, r, .216f),
                        (l * 1.136f, a - .034f, y - .062f, r * .59f, .129f));
                    break;
            }
        }

        private void GroundVent(Design design, Vector3 center, float radius, Finish f)
        {
            float x = center.x, y = center.y, z = center.z;
            design.Hull.Hull(Circle12, x, z, radius, radius, y - .086f, y + .055f, Steel, Dark, .08f);
            var fan = new Forge();
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60, radians = angle * Mathf.Deg2Rad;
                fan.Box(Mathf.Sin(radians) * radius * .46f, Mathf.Cos(radians) * radius * .46f, radius * .095f,
                    radius * .34f, .006f, .021f, i == 0 ? f.Core : f.Edge, angle + 24);
            }
            fan.Post(0, 0, 0, .035f, radius * .24f, f.Stripe);
            Articulate(design, fan, center + Vector3.up * .055f, Motion.Fan);
        }

        private void GroundDeck(Design design, GroundFrame frame, Spec d, Finish f)
        {
            Forge b = design.Hull;
            bool heavy = d.Role == Role.Heavy, siege = d.Role == Role.Artillery;
            bool marine = d.Role == Role.Tank && d.Tier == 2;
            float y = frame.Deck, l = frame.Length;
            float w = frame.Axle * (d.Role == Role.Scout ? .758f : .956f);
            float power = d.Faction == 3 ? .696f : d.Faction == 2 ? .589f : .389f;
            b.Loft(0, Dark, Steel, .458f, (-l * .905f, .512f * y, w * .741f, y * .237f),
                (-l * .506f, y * .472f, w * .96f, y * .298f), (l * .55f, y * .484f, w, y * .307f),
                (l * .893f, y * .55f, w * .766f, y * .165f));
            float front = marine ? l * 1.107f : l * .992f;
            b.Loft(0, f.Plate.Shade(.762f), f.Plate, power,
                (-l * .935f, y * .715f, w * .865f, y * .226f), (-l * .799f, y * .733f, w, y * .267f),
                (-l * .42f, y * .715f, w * 1.035f, y * .285f), (l * .412f, y * .69f, w * 1.023f, y * .31f),
                (l * .587f, y * .685f, w * .988f, y * .299f), (l * .893f, y * .621f, w * .936f, y * .165f),
                (front, y * .613f, w * (marine ? .454f : .783f), y * .054f));
            if (!siege && d.Role != Role.Engineer)
            {
                float peak = y + .026f;
                b.Loft(0, Joint, f.Plate, .353f, (l * .382f, y * .913f, w * .586f, .064f),
                    (l * .54f, y * .927f, w * .673f, peak - y * .927f),
                    (l * .918f, y * .721f, w * .745f, .039f), (front, y * .657f, w * .595f, .009f));
                b.Hull(Armor(d.Faction), -.115f, l * .525f, .101f, .088f, y - .014f, peak + .023f, f.Plate, Joint, .225f);
                b.Box(-.115f, l * .572f, .044f, .017f, peak + .019f, peak + .032f, Glass);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * w * .688f;
                b.Tube(V(x, y * .762f, -.709f * l), V(x, y * .752f, -l * .963f), .062f, .048f, Steel, 8, Dark);
                b.Hull(Chamfer, x, l * .779f, .069f, .082f, y * .723f, .879f * y, Joint, f.Edge, .121f, -s * 11);
                b.Box(x, l * .84f, .047f, .022f, y * .795f, .89f * y, f.Core, -s * 11);
                b.Tube(V(x, y * .682f, l * .84f), V(x * 1.019f, y * .539f, l), .018f, .018f, Joint, 6, Warning);
                if (marine)
                {
                    b.Loft(s * .274f, f.Plate, f.Edge, .438f, (.422f, y * .95f, .094f, .044f),
                        (.701f, y * .911f, .115f, .082f), (l, y * .754f, .096f, .059f),
                        (l * 1.128f, y * .694f, .016f, .016f));
                    b.Tube(V(x, y * .8f, -.681f), V(x * 1.21f, y + .214f, -l), .037f, .013f, Steel, 6, Lamp);
                }
                if (siege && d.Tier == 2)
                {
                    b.Tube(V(x, .277f, -.701f), V(s * .731f, .111f, -1.124f), .063f, .05f, Steel, 8);
                    b.Hull(Armor(d.Faction), s * .73f, -1.128f, .125f, .16f, .026f, .154f, Joint, f.Plate, .121f, -s * 21);
                    b.Hull(Wedge, s * .316f, .371f, .092f, .52f, y - .073f, y + .098f, f.Plate, f.Edge, .191f, -s * 6);
                }
                if (heavy || d.Role == Role.AA && d.Tier == 3)
                {
                    float h = d.Tier == 3 ? .14f : .073f;
                    float offset = s * frame.Axle;
                    b.Loft(offset, Joint, f.Plate, power,
                        (-l * .949f, y - .034f, .081f, .065f), (-l * .771f, y, .157f, h),
                        (-l * .566f, y, .171f, h), (-l * .223f, y * .94f, .116f, .062f));
                    b.Panel(offset, -l * .674f, .078f, .11f, y + h + .009f, f);
                    b.Tube(V(offset, y - .018f, -.775f * l), V(offset * 1.04f, y + .092f, -.983f * l), .052f, .039f, Steel, 8, Dark);
                    b.Hull(Armor(d.Faction), x * 1.22f, l * .615f, .135f, .341f, y * .628f, y + .047f, f.Plate, f.Plate, .174f, s * 12);
                    b.Box(x * 1.22f, l * .661f, .088f, .043f, y + .041f, y + .054f, f.Stripe, s * 12);
                }
            }
            if (d.Layer != Layer.Hover)
            {
                float z = siege ? l * .371f : -l * .74f;
                GroundVent(design, V(-.137f, y - .029f, z), .13f, f);
                b.Hull(Chamfer, .146f, z, .126f, .153f, y - .078f, y + .018f, Joint, f.Carbon);
                for (int slot = -2; slot <= 2; slot++)
                    b.Box(.146f, z + slot * .043f, .081f, .012f, y + .014f, y + .033f, Steel);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = .146f + s * .093f;
                    b.Box(x, z, .009f, .097f, y + .012f, y + .041f, f.Plate);
                    b.Box(x, z - .08f, .01f, .012f, y + .039f, y + .045f, Warning);
                }
            }
        }

        private void Outrider(Design design, int faction, float deck, Finish f)
        {
            Forge b = design.Hull;
            float power = faction == 2 ? .952f : .584f;
            b.Loft(0, f.Plate, f.Stripe, power, (-.494f, deck, .167f, .106f),
                (-.168f, deck + .054f, .286f, .141f), (.186f, deck, .269f, .164f),
                (.548f, deck - .023f, .173f, .079f), (.834f, deck - .063f, .052f, .021f));
            b.Loft(0, Glass, Glass, power, (-.294f, deck + .168f, .128f, .047f),
                (-.061f, deck + .146f, .206f, .116f), (.193f, deck + .102f, .18f, .119f),
                (.475f, deck + .054f, .131f, .019f));
            b.Hull(Armor(faction), 0, -.155f, .192f, .168f, deck + .155f, deck + .274f, Joint, f.Plate, .181f);
            b.Hull(Chamfer, 0, .44f, .116f, .236f, deck + .012f, deck + .097f, f.Carbon, Glass);
            b.Tube(V(-.135f, deck + .209f, .168f), V(.135f, deck + .209f, .168f), .023f, .023f, f.Core, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                float arc = faction == 2 ? .402f : faction == 1 ? .486f : .308f;
                DriveBlade(b, f, s, (-.987f, arc, deck + .308f, faction == 3 ? .087f : .023f, .111f),
                    (-.544f, .33f, deck + .188f, .11f, .189f),
                    (-.198f, .202f, deck + .183f, .077f, .13f),
                    (.352f, .175f, deck + .109f, .038f, .109f));
                if (faction == 3)
                    b.Tube(V(s * .211f, deck, -.367f), V(s * .345f, deck + .316f, -.797f), .063f, .044f, Joint, 9, Steel);
                if (faction == 1)
                    b.Hull(Wedge, s * .316f, -.435f, .147f, .679f, deck - .103f, deck + .19f, f.Plate, f.Edge, .36f, -s * 24);
                float angle = faction == 0 ? 3 : faction == 1 ? -23 : faction == 2 ? 16 : 29;
                b.Hull(Armor(faction), s * .278f, -.39f, .088f, .419f, deck - .052f, deck + .104f, Steel, f.Plate, .21f, s * angle);
                b.Tube(V(.209f * s, deck, .16f), V(.133f * s, deck - .054f, 1.031f), .029f, .01f, f.Plate, 6, Lamp);
            }
            var lens = new Forge();
            lens.Hull(Armor(faction), 0, 0, .095f, .097f, -.035f, .063f, Joint, f.Stripe);
            lens.Tube(V(0, .038f, .041f), V(0, .038f, .132f), .043f, .039f, Steel, 10, f.Core);
            Articulate(design, lens, V(0, deck + .279f, -.125f), Motion.Beacon);
        }

        private void WorkCab(Design design, Spec d, float deck, Finish f)
        {
            Forge b = design.Hull;
            Vector2[] shape = Armor(d.Faction);
            float power = d.Faction == 3 ? .743f : .476f;
            b.Loft(0, f.Carbon, f.Plate, power, (-.09f, deck + .065f, .203f, .092f),
                (.228f, deck + .102f, .325f, .151f), (.543f, deck + .122f, .309f, .137f),
                (.823f, deck + .054f, .244f, .068f), (.981f, deck + .016f, .137f, .04f));
            b.Shell(0, Glass, f.Carbon, .36f, (deck + .149f, .413f, .314f, .303f),
                (deck + .216f, .411f, .318f, .315f), (deck + .336f, .196f, .21f, .207f));
            b.Hull(shape, 0, .208f, .214f, .217f, deck + .327f, deck + .358f, Joint, f.Stripe, .14f);
            b.Hull(Pierced, 0, .222f, .112f, .19f, deck + .342f, deck + .372f, f.Carbon, f.Carbon);
            b.Box(0, .199f, .039f, .107f, deck + .369f, deck + .379f, f.Core);
            for (int side = -1; side <= 1; side += 2)
            {
                DriveBlade(b, f, side, (.012f, .227f, deck + .233f, .038f, .153f),
                    (.255f, .253f, deck + .277f, .069f, .116f),
                    (.715f, .231f, deck + .196f, .092f, .168f),
                    (d.Faction == 2 ? 1.074f : .978f, .168f, deck + .093f, .042f, .118f));
                b.Tube(V(side * .192f, deck + .185f, .714f), V(side * .026f, deck + .195f, .741f),
                    .017f, .026f, f.Core, 5);
            }
            if (d.Tier == 2)
            {
                b.Hull(shape, 0, -.516f, .309f, .187f, deck, deck + .259f, Steel, f.Plate);
                b.Panel(0, -.51f, .218f, .113f, deck + .276f, f);
                b.Shell(0, Joint, f.Plate, .655f, (deck + .19f, -.58f, .144f, .153f),
                    (deck + .286f, -.622f, .148f, .164f), (deck + .614f, -.77f, .071f, .076f));
                b.Hull(shape, 0, -.758f, .281f, .115f, deck + .56f, deck + .661f, f.Carbon, f.Edge);
                b.Box(0, -.659f, .181f, .019f, deck + .596f, deck + .626f, f.Core);
            }
            if (d.Tier == 3)
            {
                b.Post(0, -.16f, deck, deck + .364f, .128f, Joint);
                var head = new Forge();
                head.Hull(Circle8, 0, 0, .215f, .215f, -.038f, .104f, Steel, f.Stripe);
                head.Post(0, 0, .09f, .159f, .125f, f.Core);
                head.Box(0, 0, .055f, .212f, .097f, .131f, f.Plate, 25);
                Articulate(design, head, V(0, deck + .38f, -.16f), Motion.Pulse);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .429f;
                b.Post(x, -.176f, deck - .17f, deck + .213f, .118f, Joint);
                b.Post(x, -.176f, deck + .096f, deck + .22f, .13f, f.Conduit);
                if (side > 0 || d.Tier >= 2)
                    EngineerArm(design, V(x, deck + .225f, -.176f), .811f + d.Tier * .094f, f);
                else
                {
                    b.Post(x, -.176f, deck + .164f, deck + .449f, .082f, Steel);
                    b.Post(x, -.176f, deck + .441f, deck + .53f, .078f, f.Core);
                }
                switch (d.Faction)
                {
                    case 0:
                        b.Hull(Chamfer, side * .276f, -.671f, .134f, .217f, deck, deck + .325f, Joint, f.Plate);
                        b.Hull(Chamfer, side * .276f, -.674f, .105f, .17f, deck + .306f, deck + .352f, Steel, f.Carbon);
                        b.Box(side * .276f, -.674f, .036f, .127f, deck + .35f, deck + .361f, f.Core);
                        break;
                    case 1:
                        b.Hull(Wedge, side * .591f, -.463f, .229f, .702f, deck - .102f, deck + .461f, f.Plate, f.Edge, .265f, -side * 23);
                        b.Hull(Pierced, side * .591f, -.463f, .077f, .51f, deck + .366f, deck + .497f, f.Carbon, f.Conduit, .2f, -side * 23);
                        break;
                    case 2:
                        b.Tube(V(side * .154f, deck, -.385f), V(side * .517f, deck + .769f, -1.075f), .159f, .046f, f.Plate, 6, f.Core);
                        b.Tube(V(side * .167f, deck + .128f, -.467f), V(side * .24f, deck + .367f, -.87f), .071f, .044f, f.Stripe, 6);
                        break;
                }
                if (d.Tier == 3)
                {
                    float rear = side * .267f;
                    b.Tube(V(rear, deck + .126f, -.498f), V(rear, deck + .471f, -.755f), .081f, .083f, Warning, 8);
                    b.Hull(shape, rear, -.737f, .139f, .204f, deck + .355f, deck + .665f, f.Plate, f.Stripe, .164f);
                    b.Post(rear, -.747f, deck + .661f, deck + .706f, .081f, f.Core);
                }
                switch (d.MadeAt)
                {
                    case Branch.Naval:
                        b.Hull(Wedge, side * .735f, 0, .212f, 1.049f, .269f, deck + .225f, Steel, f.Stripe, .103f, side * 6);
                        b.Hull(Wedge, side * .76f, .12f, .167f, .813f, deck + .211f, deck + .27f, f.Plate, f.Edge, .17f, side * 6);
                        for (int i = -1; i <= 1; i++)
                            b.Box(side * (.888f + i * .037f), i * .356f, .047f, .061f, .354f, deck + .195f, Joint, side * 6);
                        b.Post(side * .69f, -.62f, deck + .08f, deck + .45f, .046f, Warning);
                        break;
                    case Branch.Air:
                        b.Hull(Pierced, side * .535f, -.486f, .233f, .609f, deck + .061f, deck + .263f, Steel, f.Stripe, .142f, -side * 51);
                        b.Hull(Pierced, side * .679f, -.608f, .118f, .403f, deck + .225f, deck + .332f, f.Plate, f.Edge, .18f, -side * 51);
                        b.Tube(V(side * .615f, deck + .245f, -.6f), V(side * .912f, deck + .582f, -.896f),
                            .098f, .024f, f.Plate, 5, Lamp);
                        break;
                    default:
                        b.Tube(V(x, .228f, .47f), V(x, .233f, .937f), .059f, .059f, Joint, 6);
                        b.Hull(Chamfer, side * .301f, 1.001f, .322f, .051f, .082f, deck - .091f, Steel, f.Plate, .104f, side * 12);
                        b.Box(side * .301f, 1.001f, .25f, .026f, deck - .098f, deck - .078f, f.Conduit, side * 12);
                        for (int i = 0; i < 3; i++)
                            b.Box(side * (.107f + .179f * i), 1.052f - .038f * i, .048f, .079f, .065f, .174f, f.Plate, side * 12);
                        break;
                }
            }
        }

        private void RelayRig(Design design, Spec d, float deck, Finish f)
        {
            Forge b = design.Hull;
            Vector2[] shape = Armor(d.Faction);
            b.Shell(0, f.Plate, Joint, .531f,
                (deck - .047f, -.055f, .382f, .647f), (deck + .078f, -.074f, .392f, .578f),
                (deck + .185f, -.034f, .309f, .474f), (deck + .223f, -.056f, .25f, .364f));
            b.Hull(shape, 0, -.056f, .24f, .324f, deck + .202f, deck + .249f, Joint, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Hull(shape, side * .296f, -.051f, .043f, .398f, deck + .082f, deck + .171f, Joint, f.Stripe);
                float splay = d.Faction == 1 ? .116f : d.Faction == 2 ? -.11f : .03f;
                DriveBlade(b, f, side, (-.744f, .35f + splay, deck + .223f, .033f, .145f),
                    (-.359f, .302f, deck + .231f, .098f, .159f),
                    (.311f, .293f, deck + .176f, .081f, .163f),
                    (.741f, .355f - splay, deck + .039f, .025f, .111f));
            }
            if (d.Role == Role.Radar)
            {
                b.Post(0, 0, deck + .147f, deck + .719f, .077f, Joint);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(V(s * .32f, deck + .125f, 0), V(s * .056f, deck + .655f, 0), .043f, .026f, f.Edge, 6);
                    b.Post(s * .417f, -.357f, deck, deck + .487f, .024f, f.Plate);
                }
                ScannerHead(design, V(0, deck + .698f, 0), .688f, f, false);
                return;
            }
            if (d.Faction == 3 && (d.Role == Role.Shield && d.Bubble == 0 || d.Role == Role.Jammer && d.Jamming == 0))
            {
                XebyllRecoveryPods(design, d.Role, deck, f);
                return;
            }
            if (d.Role == Role.Shield)
            {
                int count = d.Faction + 3;
                for (int i = 0; i < count; i++)
                {
                    float a = 360f * i / count, r = a * Mathf.Deg2Rad;
                    float x = Mathf.Sin(r), z = Mathf.Cos(r);
                    b.Tube(V(.321f * x, deck, .321f * z), V(.58f * x, deck + .54f, .58f * z), .081f, .053f, f.Plate);
                    b.Shell(.58f * x, f.Plate, f.Stripe, .854f, (deck + .408f, .58f * z, .093f, .085f),
                        (deck + .558f, .58f * z, .128f, .126f), (deck + .661f, .58f * z, .061f, .061f));
                    b.Post(.58f * x, .58f * z, deck + .654f, deck + .694f, .055f, f.Core);
                }
                ScannerHead(design, V(0, deck + .241f, 0), .501f, f, true);
                return;
            }

            var lattice = new Forge();
            for (int i = -2; i <= 2; i++)
            {
                float y = .884f - .195f * Mathf.Abs(i);
                lattice.Post(i * .199f, 0, .073f, y, .042f, Steel);
                lattice.Hull(shape, i * .199f, 0, .075f, .14f, y * .56f, y, f.Plate, f.Core, .16f);
                lattice.Box(i * .199f, .129f, .035f, .024f, y * .61f, y * .93f, f.Conduit);
            }
            lattice.Hull(Chamfer, 0, 0, .515f, .167f, -.047f, .145f, f.Plate, f.Stripe);
            Articulate(design, lattice, V(0, deck + .249f, 0), Motion.Beacon);
        }

        private void EngineerArm(Design design, Vector3 pivot, float reach, Finish f)
        {
            var arm = new Forge();
            Vector3 elbow = V(0, .342f, reach * .357f);
            Vector3 tip = V(0, .178f, reach);
            arm.Hull(Circle8, 0, 0, .132f, .128f, -.038f, .096f, Joint, Steel);
            arm.Tube(V(0, 0, -.047f), elbow, .071f, .052f, f.Plate, 8);
            arm.Tube(elbow, tip, .069f, .042f, Steel, 8);
            arm.Tube(elbow - Vector3.right * .118f, elbow + Vector3.right * .118f, .081f, .081f, Steel, 12, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pin = elbow + Vector3.right * (s * .095f);
                arm.Tube(V(s * .093f, .012f, .05f), pin, .034f, .022f, Warning, 6);
                arm.Tube(pin, tip + V(s * .067f, .032f, -.114f), .029f, .021f, f.Conduit, 6);
                arm.Tube(tip + V(s * .074f, 0, -.049f), tip + V(s * .152f, -.044f, .081f), .047f, .046f, Warning, 6);
                arm.Tube(tip + V(s * .152f, -.044f, .081f), tip + V(s * .081f, -.116f, .16f), .046f, .027f, Joint, 6, f.Core);
            }
            arm.Hull(Chamfer, 0, reach, .117f, .12f, .069f, .239f, f.Plate, f.Stripe);
            arm.Tube(tip, tip + V(0, -.059f, .142f), .072f, .049f, Steel, 8, f.Core);
            Articulate(design, arm, pivot, Motion.Tool, tip: tip + V(0, -.059f, .142f));
        }

        private static void EmitterCollar(Forge b, Vector3 tip, float depth, float width, float height,
            Alloy jacket, Alloy lens)
        {
            Vector3 lip = tip - Vector3.forward * (depth * .14f);
            Vector3 rear = tip - Vector3.forward * depth;
            Vector3 Edge(int i)
            {
                Vector2 q = Chamfer[i];
                return V(q.x * width, q.y * height, 0);
            }
            for (int i = 0; i < Chamfer.Length; i++)
            {
                Vector3 a = Edge(i), c = Edge((i + 1) % Chamfer.Length);
                Alloy side = i % 2 == 0 ? jacket : Steel;
                b.Quad(rear + a * .89f, rear + c * .89f, lip + c, lip + a, side, a + c);
                b.Quad(lip + a, lip + c, tip + c * .82f, tip + a * .82f, Steel, Vector3.forward);
                b.Quad(tip + a * .82f, tip + c * .82f, tip + c * .62f, tip + a * .62f, Joint, Vector3.forward);
                b.Face(tip, tip + a * .62f, tip + c * .62f, lens, Vector3.forward);
                b.Face(rear, rear + c * .89f, rear + a * .89f, Joint, Vector3.back);
            }
        }

        private static void BatteryCheek(Forge b, int side, int tier, float size, float depth, float rise, Finish f)
        {
            bool giant = tier == 4;
            float x = size * side * .771f;
            float w = size * (giant ? .418f : .348f);
            float top = rise * (giant ? 1.94f : 1.49f);
            b.Loft(x, Joint, f.Plate, .28f,
                (-depth * 1.03f, top * .60f, w * .66f, top * .187f),
                (-depth * .79f, top * .56f, w * .94f, top * .44f),
                (-depth * .18f, top * .55f, w, top * .45f),
                (depth * .34f, top * .492f, w * .855f, top * .306f),
                (depth * .612f, top * .399f, w * .481f, top * .162f));
            b.Box(x, -depth * .49f, w * .718f, depth * .274f, top * .94f, top * 1.02f, f.Carbon);
            for (int i = -2; i <= 2; i++)
                b.Box(x, depth * (-.49f + .11f * i), w * .664f, depth * .027f,
                    top * 1.015f, top * 1.067f, i == 2 ? Warning : Steel);
            b.Hull(Chamfer, x, depth * .071f, w * .787f, depth * .171f,
                top * .793f, top * .962f, f.Plate, f.Stripe, .11f);
            // Swept, open shoulder armor rides the turret, leaving the center clear for elevation.
            float crest = x + side * w * (giant ? 1.63f : 1.28f);
            StriderArch(b, V(x + side * w * .66f, top * .77f, depth * .22f),
                V(x + side * w * .53f, top * .71f, -depth * .83f),
                V(crest, top * (giant ? 1.72f : 1.48f), -depth * .97f),
                V(crest, top * 1.38f, -depth * (giant ? 1.73f : 1.46f)), w * .46f, f);
            if (!giant) return;
            float outside = x + side * w * .88f;
            b.Loft(outside, f.Carbon, f.Edge, .371f,
                (-depth * .89f, top * .49f, w * .26f, top * .22f),
                (-depth * .596f, top * .51f, w * .417f, top * .32f),
                (depth * .023f, top * .423f, w * .386f, top * .272f),
                (depth * .44f, top * .34f, w * .166f, top * .132f));
            for (int i = 0; i < 3; i++)
                b.Box(outside + side * w * .34f, -depth * (.103f + i * .197f), w * .112f, depth * .045f,
                    top * .299f, top * .614f, i == 0 ? f.Stripe : Steel);
        }

        private void Cannon(Design design, Vector3 pivot, int slot, float size, float length, float bore, Finish f, int tier,
            bool twin = false)
        {
            GroundBattery(design, pivot, slot, size, length, bore, f, twin, 0, false, tier, auxiliary: true);
        }

        private void GroundBattery(Design design, Vector3 pivot, int slot, float size, float length, float bore,
            Finish f, bool twin, int faction, bool siege, int tier, bool auxiliary = false, bool supergun = false)
        {
            var mount = new Forge();
            float rise = size * (siege ? .734f : .501f);
            float depth = size * (siege ? 1.325f : 1.196f);
            float contour = faction == 3 ? .846f : faction == 2 ? .681f : .396f;
            float tail = faction == 1 ? 1.503f : faction == 2 ? 1.218f : 1.153f;
            mount.Hull(Circle12, 0, 0, size * .722f, size * .722f, -.147f, .018f, Joint, Steel, .068f);
            mount.Loft(0, f.Plate.Shade(.71f), f.Plate, contour,
                (-depth * tail, rise * .548f, size * .531f, rise * .221f),
                (-depth * .825f, rise * .542f, size * .814f, rise * .394f),
                (-depth * .364f, rise * .493f, size, rise * .507f),
                (depth * .192f, rise * .449f, size * .947f, rise * .494f),
                (depth * .46f, rise * .456f, size * .59f, rise * .386f),
                (depth * .55f, rise * .499f, size * .377f, rise * .213f));
            mount.Hull(Armor(faction), 0, -depth * .185f, size * .683f, depth * .639f,
                rise * .684f, rise, f.Plate, f.Plate.Shade(1.057f), .141f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * size * .712f;
                float aft = faction == 1 ? 1.4f : faction == 2 ? .978f : 1.077f;
                float flare = faction == 1 ? 1.069f : faction == 3 ? .749f : .598f;
                float sweep = faction == 2 ? 1.22f : faction == 3 ? .701f : .848f;
                float tipWidth = faction == 3 ? .229f : faction == 0 ? .15f : .049f;
                if (tier >= 3)
                    BatteryCheek(mount, s, tier, size, depth, rise, f);
                else
                    DriveBlade(mount, f, s,
                        (-depth * aft, size * flare, rise * (faction == 1 ? 1.397f : .955f), size * tipWidth, rise * .491f),
                        (-depth * .615f, size * .766f, rise * 1.248f, size * .365f, rise * .961f),
                        (-depth * .126f, size * .824f, rise * 1.145f, size * .316f, rise * .889f),
                        (depth * .29f, size * .796f, rise, size * .261f, rise * .768f),
                        (depth * sweep, size * .647f, rise * .729f, size * tipWidth, rise * .428f));
                if (siege && tier >= 2)
                {
                    float spreadWidth = faction == 1 ? 1.62f : 1.45f;
                    float vane = faction == 3 ? .247f : .121f;
                    DriveBlade(mount, f, s,
                        (-depth * 1.61f, size * spreadWidth, rise * 2.03f, size * vane, rise * .346f),
                        (-depth * 1.19f, size * 1.272f, rise * 1.704f, size * .284f, rise * .813f),
                        (-depth * .513f, size * 1.071f, rise * 1.136f, size * .269f, rise * .654f),
                        (-depth * .114f, size * .941f, rise * .754f, size * .113f, rise * .389f));
                    mount.Tube(V(x, rise * .51f, -depth * .49f),
                        V(s * size * 1.27f, rise * 1.11f, -depth * 1.272f),
                        size * .205f, size * .129f, f.Carbon, 8, f.Conduit);
                }
                if (size < .328f) continue;
                mount.Hull(Armor(faction), x * .54f, -depth * .792f, size * .239f, depth * .321f,
                    rise * .524f, rise * 1.074f, f.Carbon, f.Carbon, .194f);
                for (int i = 0; i < (faction == 3 ? 5 : 3); i++)
                    mount.Box(x * .54f, depth * (-.962f + i * .092f), size * .169f, depth * .027f,
                        rise * 1.054f, rise * 1.107f, i == 0 ? f.Conduit : f.Edge, -s * 8);
                if (siege)
                {
                    mount.Tube(V(x, rise * .632f, -.167f), V(x * 1.225f, rise * 1.197f, -depth * 1.145f),
                        size * .131f, size * .079f, Steel, 8, Dark);
                    mount.Tube(V(x, rise * .489f, .025f), V(x * .564f, rise * .565f, depth * .733f),
                        size * .089f, size * .054f, Joint, 8, Warning);
                }
            }
            mount.Hull(Armor(faction), 0, -depth * .232f, size * .446f, depth * .717f, rise * .91f,
                rise * 1.155f, f.Plate, f.Carbon, .135f);
            float crown = rise * (siege ? 1.283f : 1.385f);
            mount.Shell(0, f.Carbon, Glass, contour, (rise * 1.112f, -.093f * depth, size * .328f, depth * .394f),
                (crown, -depth * .186f, size * .28f, depth * .299f));
            mount.Hull(Armor(faction), 0, -depth * .224f, size * .215f, depth * .239f,
                crown - .007f, crown + size * .024f, Joint, f.Stripe, .084f);
            mount.Box(0, depth * .154f, size * .212f, depth * .072f, rise * 1.146f, crown - size * .031f, Glass);
            mount.Hull(Pierced, 0, -depth * .654f, size * .103f, depth * .251f,
                rise * 1.076f, rise * 1.186f, f.Carbon, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * size * .317f;
                float top = crown + size * .039f;
                for (int foot = -1; foot <= 1; foot += 2)
                    mount.Post(x, depth * (-.242f + .218f * foot), rise * 1.07f, top, size * .027f, Joint);
                mount.Tube(V(x, top, -depth * .46f), V(x, top, -depth * .024f),
                    size * .024f, size * .024f, Steel, 5);
            }
            // Open the front of the housing around a pair of exposed trunnions.
            // The cradle stays level as the tubes elevate together between its sides.
            var hinge = V(0, rise * .905f, depth * .797f);
            var axle = Vector3.right * size * (twin ? .748f : .613f);
            mount.Tube(hinge - axle, hinge + axle, rise * .38f, rise * .38f, Joint, 12, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pin = hinge + axle * side;
                Vector3 outer = Vector3.right * (size * side);
                Vector3 heel = V(side * size * .654f, rise * .59f, depth * .21f);
                mount.Tube(heel, pin, size * .25f, size * .19f, f.Plate, 8);
                mount.Tube(pin - outer * .08f, pin + outer * .11f, size * .237f, size * .21f, f.Edge, 12, Joint);
                mount.Tube(pin + outer * .107f, pin + outer * .135f, size * .128f, size * .11f, Steel, 10, f.Stripe);
                if (supergun)
                {
                    // These long cheek braces travel with the turret instead of crossing its swept path.
                    Vector3 high = V(side * size * 1.18f, rise * (faction == 2 ? 1.95f : 1.49f), -depth * .61f);
                    SiteBus(mount, f, heel, high, Vector3.up, size * .175f);
                    SiteBus(mount, f, high, V(side * size * .57f, rise * .65f, -depth),
                        Vector3.up, size * .163f);
                }
            }
            if (!auxiliary)
            {
                switch (faction)
                {
                    case 0: GeuTurret(mount, tier, siege, size, f); break;
                    case 1: BrigadeTurret(mount, tier, siege, size, f); break;
                    case 2: IskurTurret(mount, tier, siege, size, f); break;
                    case 3: XebyllTurret(mount, tier, siege, size, f); break;
                }
            }
            if (!auxiliary)
            {
                Vector3 seat = hinge + Vector3.up * (.187f * size);
                TurretInstruments(mount, f, seat - axle, seat + axle, .302f * size, !supergun);
            }
            Articulate(design, mount, pivot, Motion.Traverse, slot);
            int count = twin ? 2 : 1;
            float span = length - hinge.z;
            float projection = tier >= 3 ? (slot == 0 ? .544f : .35f) : tier == 2 ? .164f : 0;
            Vector3 extension = Vector3.forward * (span * projection);
            // The breech, round and moving loading tray all use the same gauge.
            float authoredRadius = Mathf.Min(bore, size * .157f) * .68f;
            float widthLimit = size * (twin ? faction == 2 ? .11f : .127f : .22f);
            float r = Mathf.Min(widthLimit, authoredRadius * (tier == 4 ? 2.08f : tier == 3 ? 1.56f : tier == 2 ? 1.22f : 1));
            var tips = new Vector3[count * (faction == 1 ? 2 : 1)];
            for (int i = 0; i < count; i++)
            {
                var barrels = new Forge();
                int barrel = i;
                float x = ((count - 1) * .5f - i) * size * .627f;
                Vector3 At(float z) => V(x, 0, span * z);
                Vector3 Forward(float z) => At(z) + extension;
                barrels.Tube(At(0), At(.34f), r * 1.512f, r * 1.24f, Joint, 12, Steel);
                barrels.Tube(At(.323f), At(.525f), r * 1.097f, r * .843f, f.Plate, 12, Joint);
                barrels.Tube(At(.518f), Forward(faction == 1 ? .798f : .922f), r * .709f, r * .62f, f.Carbon, 12);
                float shroud = faction == 1 ? .734f : faction == 2 ? .494f : .656f;
                float crownHeight = tier == 4 ? 2.01f : tier == 3 ? 1.74f : 1.347f;
                barrels.Loft(x, f.Carbon, f.Plate, .348f,
                    (span * .049f, r * .255f, r * 1.322f, r * 1.209f),
                    (span * .14f, r * .345f, r * 1.528f, r * crownHeight),
                    (span * .402f, r * .298f, r * 1.469f, r * (crownHeight - .03f)),
                    (span * shroud, r * .127f, r * .957f, r * .821f));
                float roof = r * (crownHeight + .394f);
                barrels.Box(x, span * .26f, r * .82f, span * .173f, roof - r * .225f, roof, f.Carbon);
                for (int rib = 0; rib < 4; rib++)
                    barrels.Box(x, span * (.149f + rib * .072f), r * .624f, span * .018f, roof - r * .041f, roof + r * .052f, Steel);
                if (faction == 1)
                {
                    barrels.Tube(At(.236f), At(.856f), r * 1.161f, r * .953f, f.Plate, 6, Joint);
                    if (tier >= 2)
                        barrels.Tube(Forward(.734f), Forward(.871f), r * .986f, r * .904f, f.Edge, 8, Joint);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 spread = Vector3.right * (s * authoredRadius * .615f);
                        Vector3 opening = Forward(1) + spread;
                        if (tier >= 2)
                            barrels.Tube(At(.79f) + spread, Forward(.883f) + spread,
                                authoredRadius * .563f, authoredRadius * .502f, Steel, 8);
                        EmitterCollar(barrels, opening, span * .164f, authoredRadius * .582f, r * .639f, Steel, Dark);
                        tips[barrel + (s < 0 ? count : 0)] = opening;
                    }
                    barrels.Tube(At(.341f) + Vector3.up * r, At(.717f) + Vector3.up * r, r * .223f, r * .167f, f.Stripe, 5);
                }
                else if (faction == 2)
                {
                    tips[barrel] = Forward(.96f);
                    barrels.Tube(At(.475f), Forward(.901f), r * .726f, r * .634f, tier >= 3 ? Steel : f.Conduit, 10, f.Core);
                    if (tier >= 3)
                        barrels.Tube(Forward(.694f), Forward(.818f), r * .84f, r * .737f, f.Conduit, 10);
                    EmitterCollar(barrels, tips[barrel], span * .162f, r * .637f, r * 1.07f, f.Carbon, f.Core);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 fin = Vector3.right * (s * r * 1.139f);
                        barrels.Tube(At(.289f) + fin * .692f, At(.663f) + fin * 1.25f, r * .517f, r * .418f, f.Plate, 6);
                        barrels.Tube(At(.663f) + fin * 1.25f, Forward(1) + fin * .753f, r * .441f, r * .163f, f.Edge, 6, f.Core);
                    }
                }
                else
                {
                    bool plasma = faction == 3;
                    int ribs = plasma ? 5 : 2;
                    for (int n = 0; n < ribs; n++)
                    {
                        float z = .557f + n * .068f;
                        float w = plasma ? 1.427f - .093f * n : 1.143f;
                        barrels.Tube(At(z), At(z + .021f), r * w, r * w, n == 1 ? (plasma ? f.Conduit : Joint) : Steel, 10);
                    }
                    barrels.Tube(At(.632f), At(.874f), r * .819f, r * .706f, plasma ? f.Conduit : Steel, 8, Joint);
                    if (!plasma)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var rail = Vector3.right * side * r;
                            barrels.Tube(At(.486f) + rail, Forward(.942f) + rail * .872f,
                                r * .428f, r * .277f, f.Edge, 5, Joint);
                        }
                    if (tier >= 3)
                    {
                        barrels.Tube(At(.627f), At(.866f), r * 1.193f, r * 1.006f, f.Carbon, 10);
                        barrels.Tube(At(.707f), At(.758f), r * 1.243f, r * 1.179f, f.Stripe, 10);
                        barrels.Tube(At(.814f), Forward(.832f), r * .883f, r * .812f, Steel, 12);
                        barrels.Tube(Forward(.671f), Forward(.747f), r * 1.025f, r * .97f, Joint, 10);
                        if (plasma)
                            for (int band = 0; band < 3; band++)
                            {
                                float z = .462f + band * .072f;
                                barrels.Tube(Forward(z), Forward(z + .027f), r * .991f, r * .991f,
                                    band == 1 ? f.Conduit : f.Edge, 10);
                            }
                    }
                    tips[barrel] = Forward(1.002f);
                    float cap = r * (tier == 4 ? 1.439f : tier == 3 ? 1.247f : 1.028f);
                    EmitterCollar(barrels, tips[barrel], span * (tier >= 3 ? .223f : .123f), cap,
                        cap * (tier == 4 ? 1.209f : 1), f.Plate, plasma ? f.Conduit : Dark);
                }
                if (tier >= 3)
                {
                    // Keep the inner gap of a twin mount clear as each side recoils separately.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (twin && x * side < 0) continue;
                        float rail = side * r;
                        FlightRail(barrels, At(.28f) + V(rail, r * .69f, 0),
                            Forward(.26f) + V(rail * (tier == 4 ? 2.33f : 1.94f), r * .84f, 0),
                            Forward(.97f) + V(rail * 1.52f, r * .11f, 0), r * .63f, r * 1.03f, faction, f);
                        // Keep the guide rails behind the actual muzzle.
                        if (faction != 2) continue;
                        for (int fork = -1; fork <= 1; fork += 2)
                        {
                            Vector3 root = Forward(.59f) + V(rail * 1.86f, r * .41f, 0);
                            Vector3 jaw = Forward(.91f) + V(rail * 1.68f, r * fork * 1.03f, 0);
                            Vector3 tip = Forward(.943f) + V(rail * 1.16f, r * fork * 1.51f, 0);
                            StriderVane(barrels, root, jaw, tip, r * .48f, f.Plate, f.Conduit);
                            barrels.Tube(jaw, tip, r * .21f, r * .056f, f.Conduit, 6, f.Core);
                        }
                    }
                }
                Articulate(design, barrels, pivot + hinge, Motion.Gun, slot, axis: hinge, tips: tips,
                    barrel: twin ? barrel : -1);
            }
            if (world.SiegeRules && (supergun || siege && tier >= 3))
            {
                var frame = new Forge();
                BatteryLoader(design, frame, f, pivot, hinge, slot, count, size * .627f,
                    span * (1 + projection), r, r * 2.51f);
                Articulate(design, frame, pivot + hinge, Motion.Housing, slot, axis: hinge);
            }
        }

        private void SkyMount(Design design, Vector3 pivot, int slot, Finish f, bool radar, int tier, int faction, bool experimental = false)
        {
            var rack = new Forge();
            var pods = new Forge();
            Vector3 hinge = V(0, .283f + tier * .113f, .157f);
            var tips = new Vector3[2 * (tier + 1)];
            Vector2[] shape = Armor(faction);
            rack.Hull(Circle12, 0, 0, .421f, .421f, -.114f, .064f, Dark, Steel);
            rack.Hull(shape, 0, -.091f, .282f, .418f, .026f, .285f, Joint, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (.245f + .064f * tier);
                float top = .283f + tier * .113f;
                if (faction == 1)
                    rack.Hull(Wedge, x, -.36f, .137f, .449f, .189f, top + .217f, Joint, f.Stripe, .44f, -side * 18);
                if (faction == 2)
                    rack.Tube(V(x, .271f, -.365f), V(x * 1.52f, top + .213f, -.732f), .113f, .041f, f.Plate, 7, Lamp);
                float width = .144f + tier * .042f;
                float half = .394f + tier * .073f;
                rack.Tube(V(0, .165f, -.139f), V(x, .24f, -.139f), .143f, .133f, Steel, 8);
                rack.Loft(x, Joint, f.Plate, faction == 3 ? .776f : .439f,
                    (-half * 1.432f, .159f, width * .671f, .084f),
                    (-half * .893f, .236f, width, .149f),
                    (-.047f, .267f, width, top * .349f),
                    (hinge.z, top * .69f, width * .834f, .082f),
                    (hinge.z + .052f, top * .717f, width * .794f, .061f));
                rack.Hull(shape, x, -.179f, width * .516f, .168f, .201f, top * .801f, f.Plate, f.Stripe);
                if (tier >= 2)
                {
                    float outboard = x + side * width;
                    rack.Hull(shape, outboard, -.16f, width * .324f, half * .755f, .128f, top, Joint, f.Plate, .15f, side * 9);
                    for (int i = 0; i < tier; i++)
                        rack.Box(outboard + side * width * .25f, -.355f + .146f * i, .028f, .035f, .197f, top * .892f, f.Stripe, side * 9);
                }
                if (tier == 3)
                {
                    rack.Tube(V(x, .344f, -.28f), V(x * 1.33f, .68f, -.703f), .14f, .092f, Steel, 6, Lamp);
                    rack.Tube(V(x, .43f, -.306f), V(x * 1.239f, .73f, -.583f), .082f, .051f, f.Stripe, 6);
                }
                var joint = hinge + Vector3.right * x;
                rack.Tube(V(x, top * .59f, .082f), joint, .097f, .084f, Joint);
                var bearing = Vector3.right * (width + .017f);
                rack.Tube(joint - bearing, joint + bearing, .089f, .089f, Steel, 12, f.Stripe);
                pods.Hull(shape, x, .093f, width, .135f, -.074f, .076f, Joint, f.Plate);
                pods.Hull(Armor(faction), x, half * .396f, width * 1.09f, half * .47f,
                    .024f, .089f, f.Plate, f.Carbon, .12f);
                if (faction != 0)
                    SkyFairing(pods, f, x, side, width, half, tier, experimental);
                else if (tier >= 2)
                {
                    float topPlate = experimental ? .236f : tier == 3 ? .169f : .124f;
                    pods.Loft(x, f.Plate, f.Edge, .32f, (.008f, .064f, width * .571f, .037f),
                        (half * .216f, topPlate * .546f, width * .976f, topPlate * .454f),
                        (half * .567f, topPlate * .546f, width, topPlate * .454f),
                        (half * .811f, .069f, width * .903f, .019f));
                    pods.Box(x, half * .40f, width * .484f, half * .139f, topPlate - .021f, topPlate + .009f, f.Stripe);
                    for (int n = -1; n <= 1; n++)
                        pods.Box(x, half * (.394f + n * .082f), width * .342f, .009f,
                            topPlate + .005f, topPlate + .021f, Steel);
                }
                else pods.Hull(Pierced, x, half * .402f, width * .257f, half * .395f, .074f, .104f, f.Carbon, f.Core, .073f);
                if (faction == 0 && (tier >= 3 || experimental))
                {
                    float edge = x + side * width;
                    FlightRail(pods, V(edge, .045f, .026f), V(edge + side * .113f, .124f, half * .48f),
                        V(edge + side * .055f, .062f, half * 1.28f), .097f, .129f, faction, f);
                    pods.Hull(Chamfer, edge, -.06f, .081f, .148f, .051f, .271f, Joint, f.Plate, .13f);
                    pods.Box(edge, -.071f, .055f, .079f, .269f, .277f, f.Stripe);
                }
                for (int i = 0; i <= tier; i++)
                {
                    float offset = (i - .5f * tier) * .122f;
                    Vector3 seat = V(x + offset, 0, .118f);
                    Vector3 tip = V(x + offset, 0, half - .055f);
                    pods.Tube(seat, tip, .036f, .032f, Joint, 10, Dark);
                    pods.Tube(Vector3.Lerp(seat, tip, .627f), Vector3.Lerp(seat, tip, .798f),
                        .042f, .036f, f.Plate, 8);
                    int tube = side > 0 ? (tier - i) * 2 : i * 2 + 1;
                    tips[tube] = tip + Vector3.forward * .012f;
                    if (tier == 1) pods.Tube(tip, tips[tube], .026f, .024f, Steel, 8, f.Core);
                    else EmitterCollar(pods, tips[tube], half * .147f, .039f, experimental ? .056f : .041f, Joint, Dark);
                }
            }
            if (radar)
            {
                float h = .459f + tier * .086f;
                rack.Post(0, -.255f, .157f, h, .076f, Steel);
                rack.Hull(Armor(faction), 0, -.255f, .164f, .086f, h - .089f, h + .09f, f.Carbon, f.Stripe, .12f);
                rack.Box(0, -.175f, .123f, .014f, h - .037f, h + .038f, f.Core);
            }
            Articulate(design, rack, pivot, Motion.Traverse, slot);
            Articulate(design, pods, pivot + hinge, Motion.Gun, slot, axis: hinge, tips: tips);
        }

        private static void SkyFairing(Forge b, Finish f, float x, int side, float width, float length, int tier, bool experimental)
        {
            float height = experimental ? .44f : .135f + .059f * tier;
            Vector3 At(float u, float y, float z) => V(x + side * width * u, y, z * length);
            switch (f.Faction)
            {
                case 1:
                    // Segmented overlapping covers, narrow at the front.
                    for (int j = 0; j <= tier; j++)
                    {
                        float z = length * (.64f - .268f * j);
                        float h = height * (.51f + .44f * j / tier);
                        b.Hull(Wedge, x + side * j * .025f, z, width * (.84f + j * .097f),
                            length * .32f, .04f, h, j == 1 ? f.Edge : f.Carbon, f.Plate, .28f);
                    }
                    StriderVane(b, At(.88f, .054f, .545f), At(.46f, height * .65f, .046f),
                        At(1.1f + tier * .4f, height * 1.23f, -.26f * tier), .056f, f.Edge, f.Carbon);
                    break;
                case 2:
                    IskurSpar(b, f, At(-.78f, .107f, .758f), At(.43f, height, -.147f),
                        width * .661f, width * .42f, .048f);
                    IskurFork(b, f, At(.63f, .073f, .726f), At(1.18f + tier * .21f, height * .84f,
                        tier == 2 ? -.59f : .31f), At(.48f, height, -.11f), .084f);
                    if (tier == 3)
                        IskurSpar(b, f, At(.34f, .14f, .094f), At(1.62f, .469f, -.648f), .129f, .03f, .051f);
                    break;
                case 3:
                    b.Rib(At(0, .076f, .73f), At(.06f, height * 1.58f, .34f),
                        At(.68f, height * .53f, -.42f), width * 1.23f, .127f, f, f.Edge);
                    for (int j = 0; j < tier; j++)
                    {
                        float z = .54f - j * .31f;
                        b.Rib(At(.593f, .078f, z), At(1.52f, height, z - .113f),
                            At(1.32f + j * .23f, height * (1.13f + j * .23f), z - .458f),
                            .093f, .09f, f, j == 0 ? f.Stripe : f.Edge, Vector3.right * side);
                    }
                    break;
            }
        }

        private void AuxiliaryMounts(Design design, Spec spec, int count, Finish finish)
        {
            bool vehicle = spec.Role == Role.Heavy || spec.Role == Role.AA;
            var frame = GroundFrame.For(spec.Role, spec.Tier, spec.Faction);
            float height = spec.Role == Role.Walker ? 2.206f :
                spec.Role == Role.Ark || spec.Role == Role.Behemoth ? .963f :
                vehicle ? frame.Deck + .194f : .694f;
            for (int slot = 1; slot < count; slot++)
            {
                float side = (slot & 1) == 1 ? -1 : 1;
                Gun gun = spec.Guns[slot];
                if (gun.OffHand) continue; // Already built at the strider's elbow.
                if (gun.Kind == ShotKind.Torpedo || gun.Kind == ShotKind.AntiTorpedo)
                {
                    bool walker = spec.Role == Role.Walker;
                    Vector3 port = walker ? V(side * .101f, 1.225f, .409f) : V(side * .442f, .373f, 1.261f);
                    design.Hull.Tube(port - Vector3.forward * .531f, port, .102f, .079f, Steel, 10, Joint);
                    Socket(design, slot, port, Vector3.forward);
                    continue;
                }
                Vector3 pivot = vehicle
                    ? V(side * frame.Axle, height, -frame.Length * .757f)
                    : spec.Role == Role.Walker ? V(side * .726f, height, .307f)
                    : V(side * .52f, height, slot < 3 ? -.54f : .46f);
                if (vehicle)
                    design.Hull.Post(pivot.x, pivot.z, frame.Deck - .128f, height - .024f, .119f, Joint);
                if (gun.Kind == ShotKind.Rocket || gun.Kind == ShotKind.AntiMissile)
                {
                    var pod = new Forge();
                    pod.Hull(Circle8, 0, 0, .19f, .19f, -.08f, .05f, Joint, Steel);
                    pod.Shell(0, finish.Plate, finish.Edge, .41f, (.02f, .036f, .16f, .225f),
                        (.129f, .044f, .171f, .249f), (.211f, .016f, .123f, .196f));
                    pod.Box(0, .013f, .081f, .134f, .196f, .218f, finish.Carbon);
                    pod.Box(0, .013f, .031f, .106f, .212f, .226f, finish.Core);
                    var hinge = V(0, .162f, .208f);
                    pod.Tube(hinge - Vector3.right * .149f, hinge + Vector3.right * .149f, .061f, .061f, Steel, 8, finish.Edge);
                    Articulate(design, pod, pivot, Motion.Traverse, slot);
                    var tubes = new Forge();
                    var tips = new[] { V(.073f, 0, .193f), V(-.073f, 0, .193f) };
                    foreach (Vector3 tip in tips)
                        tubes.Tube(V(tip.x, 0, -.018f), tip, .049f, .044f, Steel, 8, Dark);
                    Articulate(design, tubes, pivot + hinge, Motion.Gun, slot, axis: hinge, tips: tips);
                }
                else
                {
                    Cannon(design, pivot, slot, .25f, .51f, .048f, finish, spec.Tier);
                }
            }
        }

    }
}
