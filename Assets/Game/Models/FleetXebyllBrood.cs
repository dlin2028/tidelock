using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static readonly Alloy BroodBronze = new Alloy(.538f, .328f, .205f, metal: .51f, roughness: .46f);
        static readonly Alloy BroodTeal = new Alloy(.089f, .236f, .222f, emissive: .012f, metal: .25f, roughness: .212f);
        static readonly Alloy BroodMuscle = new Alloy(.356f, .087f, .079f, roughness: .36f, coating: Coating.Grown);
        static readonly Alloy BroodVein = new Alloy(.266f, .425f, .359f, emissive: .031f, roughness: .369f);

        static readonly Alloy FieldBronze = new Alloy(.393f, .371f, .308f, metal: .53f, roughness: .52f);
        static readonly Alloy FieldGlass = new Alloy(.102f, .211f, .214f, metal: .31f, roughness: .23f);
        static readonly Alloy FieldRubber = new Alloy(.208f, .215f, .192f, metal: .35f, roughness: .51f);
        static readonly Alloy FieldTrim = new Alloy(.511f, .53f, .46f, metal: .43f, roughness: .39f);

        static void BroodScute(Forge b, Vector3 top, float width, float length, float depth)
        {
            b.Loft(top.x, Joint, FieldBronze, .69f,
                (top.z - length, top.y - .78f * depth, width * .76f, .19f * depth),
                (top.z - .50f * length, top.y - .60f * depth, width * .96f, .43f * depth),
                (top.z + .54f * length, top.y - .50f * depth, width, .50f * depth),
                (top.z + length, top.y - .41f * depth, width * .78f, .26f * depth));
        }

        // Two ceramic lips carry the load around the observation glass. The
        // feeder branches follow its crown, leaving a clear view on either side.
        static void BroodCell(Forge b, Vector3 center, float width, float length, float depth, Finish f)
        {
            float x = center.x, y = center.y, z = center.z;
            b.Hull(Carapace, x, z, width * 1.13f, length * 1.11f, y - depth, y + .17f * depth, Joint, f.Plate, .13f);
            b.Hull(Carapace, x, z, width * .8f, length * .9f, y + .12f * depth, y + .26f * depth, Dark, Joint, .08f);
            float sill = y + depth * .24f;
            b.Loft(x, Glass, BroodTeal, .84f,
                (z - length * .802f, sill, width * .22f, depth * .08f),
                (z - length * .58f, sill, width * .502f, depth * .32f),
                (z, sill, width * .569f, depth * .32f),
                (z + length * .51f, sill, width * .496f, depth * .32f),
                (z + length * .817f, sill, width * .199f, depth * .07f));
            Vector3 At(float u, float v, float h) => V(x + u * width, y + h * depth, z + v * length);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(At(s * .327f, .95f, .072f), At(s * 1.222f, -.08f, .681f),
                    At(s * .373f, -.929f, .162f), width * .336f, depth * .29f, f, f.Plate, blunt: .49f);
                // Narrow pressure bands land on the ceramic lips.
                float rBand = Mathf.Min(.012f, length * .041f);
                b.Tube(At(-.816f, s * .373f, .523f), At(-.369f, s * .373f, .601f), rBand * 1.23f, rBand, BroodBronze, 6);
                b.Tube(At(-.369f, s * .373f, .601f), At(.369f, s * .373f, .601f), rBand, rBand, Joint, 6);
                b.Tube(At(.369f, s * .373f, .601f), At(.816f, s * .373f, .523f), rBand, rBand * 1.23f, BroodBronze, 6);
            }
            float r = Mathf.Min(.005f, width * .028f);
            b.Tube(At(-.09f, -.58f, .56f), At(.09f, .51f, .56f), r, r * .45f, BroodVein, 5);
            for (int i = 0; i < 4; i++)
            {
                float v = -.49f + .212f * i;
                float side = i % 2 == 0 ? 1 : -1;
                Vector3 fork = At(side * .209f, v + .129f, .549f);
                b.Tube(At(.165f * (v + .035f), v, .56f), fork, r * .75f, r * .57f, BroodVein, 5);
                b.Tube(fork, At(side * .371f, v + .18f, .502f), r * .57f, r * .18f, BroodVein, 5);
                b.Tube(fork, At(side * .266f, v + .315f, .535f), r * .46f, r * .14f, BroodVein, 5);
            }
        }

        // Recessed service hatch with two latches and a vented insert.
        static void XebyllHatch(Forge b, Vector3 center, float width, float length, float depth, Finish f)
        {
            float x = center.x, y = center.y, z = center.z;
            float rim = y + depth * .432f;
            b.Hull(Chamfer, x, z, width, length, y - depth, rim, Joint, f.Plate, .087f);
            b.Box(x, z, width * .804f, length * .809f, rim - .004f, rim + .004f, f.Carbon);
            for (int j = -4; j <= 4; j++)
                b.Box(x, z + length * .177f * j, width * .744f, length * .057f, rim + .003f, rim + .013f, Steel);
            for (int s = -1; s <= 1; s += 2)
                b.Box(x + s * width * .88f, z, width * .064f, length * .218f, rim - .013f, rim + .022f, f.Edge);
        }

        void XebyllMobile(Design design, Spec d, int tier, Finish f)
        {
            if (d.Layer == Layer.Air) XebyllFlier(design, d, tier, f);
            else if (d.Layer is Layer.Naval or Layer.Sub) XebyllSwimmer(design, d, tier, f);
            else XebyllCrawler(design, d, tier, f);
        }

        // One swivel per independently aimed bank. All ports on a bank pitch
        // together and keep the same firing order as their simulation slot.
        void XebyllMouth(Design design, Spec d, Finish f, int slot, Vector3 root, float size)
        {
            Gun gun = d.Guns[slot];
            int count = gun.Barrels;
            size *= .837f;
            float sign = root.y < 0 ? -1 : 1;
            Vector3 P(float x, float y, float z) => V(x, sign * y, z) * size;
            bool air = gun.Hits == Targets.Air || gun.Hits == Targets.None;
            bool ray = gun.Kind is ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor;
            bool alternate = count > 1 && !gun.Linked && !ray;
            float pitch = d.Role == Role.AA && d.Tier >= 2 ? .209f : count <= 2 ? .181f : .135f;
            float span = .148f + (count - 1) * pitch * .5f;
            var swivel = new Forge();
            // Clear the recoil stroke and the rotating back of the bank. The
            // inverted chin unit has a shallow cup to leave room for the gear.
            bool chin = sign < 0;
            float rise = chin ? .16f : d.Role == Role.Artillery ? .348f : .274f;
            Vector3 hinge = P(0, rise, .055f);
            float ring = Mathf.Min(span, .39f) * size;
            design.Hull.Tube(root + P(0, -.135f, 0), root + P(0, -.046f, 0), ring, ring * .92f, Joint, 12, Steel);
            swivel.Tube(P(0, -.047f, 0), P(0, .008f, 0), .88f * ring, .79f * ring, FieldBronze, 12, Dark);
            if (!chin && d.Role is Role.Tank or Role.Heavy or Role.Artillery or Role.AA)
            {
                // Tapered cheek plates follow the traverse ring, leaving the
                // central slot clear for elevation and independent recoil.
                float back = d.Role == Role.Artillery ? .526f : d.Role == Role.AA ? .252f : .394f;
                float w = (span + .122f) * size;
                swivel.Shell(0, f.Plate, BroodBronze, .597f,
                    (-.019f * size, -.076f * size, w * .82f, .224f * size),
                    (.072f * size, -.113f * size, w, .293f * size),
                    ((rise - .104f) * size, -.131f * size, w * .947f, .214f * size));
                swivel.Loft(0, Joint, f.Plate, .638f,
                    (-back * size, (rise - .104f) * size, w * .663f, .076f * size),
                    (-.221f * size, (rise - .117f) * size, w * .897f, .116f * size),
                    (-.118f * size, (rise - .121f) * size, w * .939f, .095f * size));
                for (int s = -1; s <= 1; s += 2)
                {
                    float outer = s * (span + .061f) * size;
                    swivel.Loft(outer, f.Carbon, f.Plate, .717f,
                        (-.296f * size, .147f * size, .042f * size, .052f * size),
                        (-.192f * size, (rise - .082f) * size, .078f * size, .097f * size),
                        (-.051f * size, (rise - .069f) * size, .081f * size, .113f * size),
                        (.119f * size, (rise - .085f) * size, .049f * size, .064f * size));
                    XebyllBundle(swivel, P(s * (span + .099f), .14f, -.252f),
                        P(s * (span + .125f), rise - .021f, .04f), .011f * size);
                }
            }
            // Alternating quills slide separately but all of their sockets
            // turn about the same axle, including the middle ones.
            if (alternate)
                swivel.Tube(hinge - P(span, 0, 0), hinge + P(span, 0, 0), .038f * size, .038f * size, Joint, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                Vector3 cheek = hinge + P(x + s * .052f, 0, 0);
                Vector3 seat = P(.39f * x, -.031f, -.044f);
                swivel.Tube(seat, P(x, .057f, -.063f), .076f * size, .066f * size, Joint);
                swivel.Tube(P(x, .057f, -.063f), cheek, .072f * size, .059f * size, f.Plate);
                swivel.Tube(P(.69f * x, .021f, -.073f), cheek + P(0, 0, -.059f),
                    .026f * size, .016f * size, FieldBronze);
                swivel.Tube(hinge + P((alternate ? .94f : .68f) * x, 0, 0), cheek + P(.045f * s, 0, 0),
                    .078f * size, .089f * size, Joint, 10, FieldBronze);
                swivel.Tube(cheek + P(.044f * s, 0, 0), cheek + P(.054f * s, 0, 0),
                    .052f * size, .046f * size, Dark, 8, Steel);
            }
            if (d.Role == Role.AA && slot == 0)
            {
                // The skyward sensor follows the swivel but stays level on elevation.
                float mast = -.364f * size;
                swivel.Tube(P(0, -.014f, -.092f), P(0, .104f, -.364f), .109f * size, .074f * size, Joint);
                swivel.Post(0, mast, .096f * size, .379f * size, .062f * size, FieldBronze);
                swivel.Hull(Chamfer, 0, mast, .77f * span * size, .068f * size,
                    .352f * size, .501f * size, Joint, f.Plate);
                swivel.Box(0, mast + .068f * size, .65f * span * size, .009f * size,
                    .379f * size, .439f * size, FieldGlass);
            }
            if (slot == 0 && !chin && d.Layer != Layer.Air)
                TurretInstruments(swivel, f, hinge + P(-span - .052f, .068f, 0), hinge + P(span + .052f, .068f, 0),
                    .138f * size, d.Layer != Layer.Naval);
            Articulate(design, swivel, root, Motion.Traverse, slot);
            var bank = new Forge();
            float depth = chin ? .055f : .078f;
            float top = sign * depth * size;
            float width = (alternate ? pitch * .49f : span) * size;
            var tips = new Vector3[count];
            float radius = size * (count == 1 ? .048f : count == 2 ? .037f : .029f);
            float extension = ray ? .512f : chin ? .376f : air ? .59f :
                d.Role == Role.Artillery ? (count == 1 ? 1.72f : 1.324f) : 1.207f;
            for (int i = 0; i < count; i++)
            {
                float x = pitch * (i - (count - 1) * .5f);
                if (alternate || i == 0)
                {
                    float center = alternate ? x * size : 0;
                    bank.Loft(center, Joint, f.Plate, .54f, (-depth * size, 0, .69f * width, depth * .56f * size),
                        (0, 0, width * .94f, depth * size), (.132f * size, 0, width * .92f, .95f * depth * size),
                        (.213f * size, 0, width * .82f, .68f * depth * size));
                    bank.Box(center, .047f * size, width * .58f, .017f * size, top - .008f * size, top + .008f * size, f.Stripe);
                }
                Vector3 tip = P(x, 0, extension);
                Vector3 inlet = P(x, 0, .084f);
                if (ray)
                {
                    // The focusing collar turns with the lens instead of
                    // projecting a beam sideways through the end of a tube.
                    BroodOptic(bank, inlet, tip, radius);
                    tips[i] = tip;
                    continue;
                }
                Vector3 collar = tip - Vector3.forward * (.053f * size);
                bank.Tube(inlet, collar, radius * 1.32f, radius * .81f, Joint, 10);
                bank.Tube(inlet, P(x, 0, extension * .59f), radius * 1.37f, radius * 1.18f, FieldBronze);
                bank.Tube(P(x, 0, extension * .58f), P(x, 0, extension * .62f),
                    radius * 1.19f, radius * 1.14f, Steel);
                bank.Tube(collar, tip, radius * .95f, radius, Steel, 10, Dark);
                tips[i] = tip + Vector3.forward * (.006f * size);
                bank.Tube(tip, tips[i], radius * .58f, radius * .55f, Joint, 10, f.Carbon);
                if (alternate)
                {
                    Articulate(design, bank, root + hinge, Motion.Gun, slot, axis: hinge, tips: tips, barrel: i);
                    if (i < count - 1) bank = new Forge();
                }
            }
            if (!alternate) Articulate(design, bank, root + hinge, Motion.Gun, slot, axis: hinge, tips: tips);
        }

        static void BroodOptic(Forge bank, Vector3 inlet, Vector3 tip, float radius)
        {
            var shoulder = Vector3.Lerp(inlet, tip, .48f);
            var rim = Vector3.Lerp(inlet, tip, .86f);
            bank.Tube(inlet, shoulder, radius, 1.36f * radius, Joint, 12);
            bank.Tube(shoulder, rim, 1.38f * radius, 1.15f * radius, FieldBronze, 12, Dark);
            bank.Tube(rim, tip, .91f * radius, .73f * radius, Glass, 12, FieldGlass);
        }

        static void XebyllVents(Design design, Spec d, Finish f, int slot, Vector3 root, Vector3 axis, float width)
        {
            int count = d.Guns[slot].Barrels;
            var tips = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 end = root + Vector3.right * (width * 2.8f * (i - (count - 1) * .5f));
                design.Hull.Tube(end - axis * (width * 4), end, 1.25f * width, width, FieldBronze, 12, Dark);
                design.Hull.Tube(end - axis * (.02f * width), end + axis * (.16f * width),
                    .69f * width, .53f * width, Joint, 10, f.Carbon);
                tips[i] = end + axis * (.16f * width);
            }
            Socket(design, slot, tips, axis);
        }

        void XebyllFeelers(Design design, Finish f, float y, int count, float reach, float z = 0)
        {
            design.Hull.Post(0, z, y - .125f, y + .21f, .078f, Joint);
            var array = new Forge();
            array.Hull(Chamfer, 0, 0, reach, .064f, -.054f, .066f, f.Plate, FieldBronze, .1f);
            array.Box(0, .063f, reach * .94f, .009f, -.033f, .049f, Dark);
            float pitch = 1.8f * reach / count;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * pitch;
                array.Box(x, .073f, pitch * .41f, .006f, -.017f, .031f, FieldGlass);
                array.Box(x, -.057f, pitch * .23f, .024f, -.028f, .049f, Joint);
                array.Box(x, 0, pitch * .095f, .059f, .058f, .071f, f.Stripe);
            }
            Articulate(design, array, V(0, y + .238f, z), Motion.Sweep);
        }

        void XebyllCrawler(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            if (d.Role == Role.Behemoth)
            {
                design.Profile = V(.93f, .88f, 1.16f);
                design.Width = 1.21f;
                design.Contact = (Plume.Tread, .96f, .204f);
                design.Length = 1.56f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var tracks = new Forge();
                    FoundryTracks(design, tracks, s * .96f, -.76f, s, f);
                    FoundryTracks(design, tracks, s * .96f, .76f, s, f);
                    Articulate(design, tracks, Vector3.zero, Motion.Drive, s);
                }
                XebyllFurnace(b, f);
                for (int side = -1; side <= 1; side += 2)
                    ServiceDecks(design, d, b, f, side, 1.019f, -.738f, .641f, .613f, 3);
                // The forward mount sits beyond the front armor. Offset the dorsal
                // air defense to sight past the four-port siege bank.
                b.Loft(0, Joint, FieldBronze, .58f, (1.13f, .535f, .314f, .118f),
                    (1.52f, .493f, .236f, .128f), (1.943f, .485f, .145f, .096f));
                XebyllMouth(design, d, f, 0, V(0, .599f, 1.808f), .847f);
                XebyllMouth(design, d, f, 1, V(0, 1.001f, .06f), 1.27f);
                b.Shell(.588f, Joint, f.Plate, .58f, (.59f, -1.04f, .286f, .348f),
                    (.957f, -1.061f, .255f, .276f), (1.096f, -1.091f, .24f, .239f));
                XebyllMouth(design, d, f, 2, V(.588f, 1.162f, -1.091f), .84f);
                return;
            }

            GroundFrame frame = GroundFrame.For(d.Role, tier, 3);
            design.Width = frame.Axle + frame.Belt;
            design.Length = frame.Length;
            bool rover = d.Role is Role.Engineer or Role.Scout or Role.Shield || d.Role == Role.AA && tier == 1;
            // Keep wheel hubs at their authored radius. Tracked machines can sit
            // lower with a longer tread run, especially the wide heavy frames.
            design.Profile = rover ? V(.91f, 1, 1.12f) :
                d.Role == Role.Heavy ? V(.89f, .86f, 1.18f) : V(.92f, .89f, 1.11f);
            if (rover) XebyllWheels(design, frame, d, f);
            else Treads(design, frame, d, f);
            float deck = frame.Deck + .08f;
            XebyllGround(design, d, frame, deck, rover, f);
            XebyllEquipment(b, f, d, frame, deck);
            // The sensor carriers and the sower already have a recessed bow
            // array. Keep their exposed forward culture windows unobstructed.
            if (d.Role is Role.Tank or Role.Heavy or Role.Engineer || d.Role == Role.Artillery && tier == 2)
                VisionBlocks(b, f, V(-.175f, deck - .016f, frame.Length * .648f), .124f);
            RadioWhip(b, V(-frame.Axle * .59f, deck - .056f, -.663f * frame.Length),
                Mathf.Min(.612f, .425f / ScaleOf(d)), .187f);
            switch (d.Role)
            {
                case Role.Scout:
                    XebyllFeelers(design, f, deck, 3, .246f, .59f);
                    break;
                case Role.Engineer:
                    XebyllEngineer(design, d.MadeAt, tier, f, deck, frame);
                    break;
                case Role.Shield:
                case Role.Jammer:
                    XebyllRecoveryPods(design, d.Role, deck, f);
                    break;
                case Role.Radar:
                    b.Post(0, 0, deck + .023f, deck + .646f, .101f, FieldBronze);
                    b.Post(0, 0, deck + .379f, deck + .698f, .078f, Joint);
                    for (int s = -1; s <= 1; s += 2)
                        b.Tube(V(s * .204f, deck + .067f, -.191f), V(s * .069f, deck + .57f, 0), .025f, .013f, Steel);
                    XebyllFeelers(design, f, deck + .712f, 7, .836f);
                    break;
                case Role.Heavy when tier == 2:
                    // Mire Ox's two independent banks used to face across the
                    // same plane. Put the larger one on a raised rear saddle.
                    b.Shell(-.296f, Joint, f.Plate, .62f, (deck - .083f, -.043f, .264f, .331f),
                        (deck + .17f, -.093f, .196f, .246f), (deck + .244f, -.093f, .191f, .189f));
                    XebyllMouth(design, d, f, 0, V(-.296f, deck + .297f, -.093f), 1.02f);
                    XebyllMouth(design, d, f, 1, V(.303f, deck + .076f, .475f), .736f);
                    break;
                case Role.Heavy:
                    // Both the rear fan and the acid volley need clearance
                    // above the paired growth cradles on the track guards.
                    b.Hull(Circle12, 0, .377f, .418f, .418f, deck - .047f,
                        deck + .124f, Joint, f.Plate, .14f);
                    b.Shell(0, Joint, f.Plate, .58f, (deck - .05f, -.614f, .291f, .358f),
                        (deck + .294f, -.633f, .198f, .248f), (deck + .36f, -.633f, .19f, .19f));
                    XebyllMouth(design, d, f, 0, V(0, deck + .189f, .377f), 1.15f);
                    XebyllMouth(design, d, f, 1, V(0, deck + .402f, -.633f), .71f);
                    break;
                case Role.AA when tier == 3:
                    // Coal Wasp's independent close-range optic must see over
                    // the sensor bar when both mounts face forward.
                    b.Shell(0, Joint, f.Plate, .53f,
                        (deck - .081f, -.811f, .333f, .317f), (deck + .174f, -.853f, .258f, .259f),
                        (deck + .518f, -.873f, .153f, .153f));
                    b.Post(0, -.873f, deck + .498f, deck + .627f, .156f, FieldBronze);
                    XebyllMouth(design, d, f, 0, V(0, deck + .085f, .238f), 1.16f);
                    XebyllMouth(design, d, f, 1, V(0, deck + .644f, -.873f), .806f);
                    break;
                default:
                    if (d.Guns.Length == 0) break;
                    bool siege = d.Role == Role.Artillery;
                    float z = siege ? -.351f : .197f;
                    float size = siege ? 1.15f : d.Role == Role.AA ? .88f : .96f;
                    XebyllMouth(design, d, f, 0, V(0, deck + .076f, z), size);
                    if (d.Guns.Length > 1)
                        XebyllMouth(design, d, f, 1, V(0, deck + .069f, -.602f), .71f);
                    break;
            }
        }
    }
}
