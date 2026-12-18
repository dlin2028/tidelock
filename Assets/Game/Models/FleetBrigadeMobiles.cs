using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeMobile(Design design, Spec d, int tier, Finish f)
        {
            if (d.Layer == Layer.Air) BrigadeFlight(design, d, tier, f);
            else if (d.Layer is Layer.Naval or Layer.Sub || d.Role == Role.Destroyer)
                BrigadeFlotilla(design, d, tier, f);
            else if (d.Role == Role.Walker) BrigadeWalker(design, d, f);
            else BrigadeVehicle(design, d, tier, f);
        }

        // Light escorts share the relay rover's axles. Heavy loads and the
        // slower littoral crews get continuous belts for soft ground.
        private static bool BrigadeWheeled(Spec d) => d.Role switch
        {
            Role.Scout or Role.Radar or Role.Jammer => true,
            Role.Tank or Role.Artillery => d.Tier == 1,
            Role.AA => d.Tier < 3,
            Role.Engineer => d.MadeAt == Branch.Air || d.MadeAt == Branch.Land && d.Tier == 1,
            _ => false
        };

        private void BrigadeVehicle(Design design, Spec d, int tier, Finish f)
        {
            GroundFrame frame = GroundFrame.For(d.Role, tier, 1);
            bool wheels = BrigadeWheeled(d);
            // The pack shares a low centre of gravity. Allow more beam under
            // the battery and elevated receivers, and length for the pier gear.
            design.Profile = d.Role switch
            {
                Role.Engineer when d.MadeAt == Branch.Naval => V(.808f, .833f, 1.113f),
                Role.Engineer => V(.85f, .86f, 1.084f),
                Role.Heavy => V(.819f, .752f, 1.104f),
                Role.AA or Role.Artillery => V(.89f, .84f, 1.052f),
                Role.Tank when !wheels => V(.888f, .821f, 1.051f),
                _ => V(.879f, .861f, 1.067f)
            };
            if (wheels) RoverWheels(design, frame, d, f);
            else Treads(design, frame, d, f);

            float length = frame.Length;
            float deck = frame.Deck + (wheels ? .113f : .074f);
            float beam = frame.Axle - (wheels ? frame.Belt * .85f : .046f);
            design.Length = length;
            design.Width = frame.Axle + frame.Belt;
            var b = design.Hull;
            bool marine = d.Layer == Layer.Amphibious;
            bool blade = d.Role == Role.Engineer && d.MadeAt == Branch.Land;
            float bow = length * (marine && !blade ? 1.185f : 1.096f);
            b.Loft(0, Joint, f.Plate, .36f,
                (-length * .989f, deck - .145f, beam * .77f, .088f),
                (-length * .724f, deck - .162f, beam, .159f),
                (length * .474f, deck - .164f, beam, .164f),
                (length * .827f, deck - .148f, beam * .96f, .113f),
                (bow, deck - .117f, beam * (marine ? .492f : .73f), .055f));
            b.Hull(Chamfer, 0, -.06f * length, beam, .71f * length, deck - .099f, deck, f.Plate, f.Plate);
            // The wedge follows the falling bow, with a shallow vision slot
            // and two narrow identification strips along its shoulders.
            b.Loft(0, Joint, f.Plate, .38f,
                (.417f * length, deck - .016f, beam * .56f, .024f),
                (.684f * length, deck - .014f, beam * .69f, .063f),
                (.773f * length, deck - .016f, beam * .65f, .056f),
                (1.014f * length, deck - .076f, beam * .48f, .013f));
            b.Box(0, .766f * length, beam * .46f, .017f, deck + .034f, deck + .069f, Joint);
            b.Box(0, .766f * length + .017f, beam * .395f, .005f, deck + .046f, deck + .061f, Glass);
            // Two recovery pins pass through the lower glacis clear
            // of the spray guard and the Threaders' working blades.
            if (d.Role != Role.Engineer && !(d.Role == Role.Tank && marine))
            {
                float span = beam * (marine ? .338f : .49f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * span, y = deck - .12f;
                    b.Box(x, bow - .025f, .037f, .061f, y - .049f, y + .029f, Joint);
                    b.Tube(V(x - .044f, y, bow + .027f), V(x + .044f, y, bow + .027f),
                        .021f, .021f, Steel, 6, Warning);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * beam * .747f;
                float z = length * .706f;
                b.Hull(Chamfer, x, z, beam * .205f, .149f, deck - .12f, deck + .014f, Joint, f.Plate);
                b.Box(x, z, beam * .087f, .117f, deck + .012f, deck + .019f, f.Stripe);
                b.Box(x, z + .15f, .031f, .006f, deck - .042f, deck - .023f, Lamp);
                b.Panel(x * .54f, -.642f * length, beam * .24f, .105f, deck + .009f, f);
                if (marine)
                {
                    Vector3 stern = V(x * .72f, deck - .19f, -length);
                    b.Tube(stern + Vector3.forward * .34f, stern, .088f, .072f, f.Plate, 10, Steel);
                    b.Tube(stern, stern - Vector3.forward * .018f, .057f, .052f, Joint, 10, Dark);
                }
            }

            VisionBlocks(b, f, V(-beam * .233f, deck + .023f, length * .569f), .132f);
            if (d.Role is Role.Engineer or Role.Heavy or Role.Scout or Role.Shield)
                RadioWhip(b, V(-beam * .802f, deck, -.422f * length), ServiceHeight(d, design.Profile.y) * 3.8f, .224f);
            switch (d.Role)
            {
                case Role.Engineer:
                    BrigadeThreader(design, d, tier, deck, bow, f);
                    return;
                case Role.Scout:
                case Role.Radar:
                case Role.Jammer:
                case Role.Shield:
                    BrigadeRelay(design, d, deck, f);
                    return;
                case Role.Heavy:
                    BrigadeHeavy(b, d, deck, frame.Axle, f);
                    break;
                default:
                    BrigadeFenders(b, d, f, frame, deck);
                    break;
            }
            for (int i = 0; i < d.Guns.Length; i++)
            {
                // Stagger the smaller mount outboard. The rear air screen
                // must also clear the top of the broad three-port bank.
                (float x, float z, float lift, float size) = d.Role switch
                {
                    Role.Artillery when tier == 2 => (0, -.16f, .498f, .114f),
                    Role.Artillery => (0, -.039f, .381f, .106f),
                    Role.AA when i == 1 => (.497f, .674f, .38f, .059f),
                    Role.AA => (0, -.174f, .376f + tier * .084f, .074f + tier * .007f),
                    Role.Heavy when i == 1 && tier == 3 => (-.281f, -.661f, .698f, .071f),
                    Role.Heavy when i == 1 || i == 2 => (i == 1 ? -.51f : .51f, -.499f, .449f, .071f),
                    Role.Heavy => (0, .342f, .438f, .103f),
                    _ => (0, .089f, .322f, .087f)
                };
                lift *= .82f;
                float radius = size * (i > 0 ? 1.708f : tier == 1 ? 2.05f : 2.456f);
                float seat = deck + lift * (i > 0 ? .5f : .36f);
                b.Shell(x, f.Plate, Joint, .57f, (deck - .068f, z, radius * 1.1f, radius * 1.32f),
                    (deck + .029f, z, radius * 1.06f, radius * 1.19f),
                    (seat, z, radius * .89f, radius * .89f));
                if (lift > .44f)
                {
                    for (int s = -1; s <= 1; s += 2)
                        b.Tube(V(x + s * radius * .55f, deck, z - radius * 1.52f),
                            V(x + s * radius * .42f, seat, z - radius * .68f), .023f, .014f, Steel, 5);
                }
                BrigadeRack(design, d, i, V(x, deck + lift, z), size, f, seat);
            }
        }

        // Swing-out radiator cassettes. The forward end beds into the guard,
        // the tapered aft end rises above it to exhaust behind the wheel.
        private static void BrigadeRadiator(Forge b, Finish f, int side, Vector3 front, Vector3 aft, float width)
        {
            Vector3 across = Vector3.right * (side * width);
            Vector3 At(float t, float u, float depth = 0)
            {
                Vector3 p = Vector3.Lerp(front, aft, t);
                return V(side * p.x, p.y - width * depth, p.z) + across * (u * (1 - .31f * t));
            }
            void Section(float a, float z, Alloy face, Alloy skirt)
            {
                b.Quad(At(a, -.59f), At(z, -.59f), At(z, .59f), At(a, .59f), face, Vector3.up);
                for (int e = -1; e <= 1; e += 2)
                {
                    Vector3 normal = Vector3.right * (side * e);
                    b.Quad(At(a, e * .59f), At(z, e * .59f), At(z, e, .32f), At(a, e, .32f),
                        skirt, normal + Vector3.up);
                    b.Quad(At(a, e, .32f), At(z, e, .32f), At(z, e * .82f, .94f), At(a, e * .82f, .94f),
                        f.Plate, normal);
                }
            }
            Section(0, .105f, f.Plate, f.Plate);
            Section(.105f, .17f, f.Stripe, f.Stripe);
            Section(.17f, .813f, Dark, f.Plate.Shade(1.24f));
            Section(.813f, 1, Warning, Warning);
            CoolingSlots(b, At(.18f, 0), At(.804f, 0), across * .494f, across * .393f, Vector3.up * (.092f * width));
            b.Quad(At(0, -.82f, .94f), At(1, -.82f, .94f), At(1, .82f, .94f), At(0, .82f, .94f), Joint, Vector3.down);
            for (int end = 0; end <= 1; end++)
            {
                Vector3 facing = end == 0 ? Vector3.forward : Vector3.back;
                b.Quad(At(end, -.59f), At(end, .59f), At(end, 1, .32f), At(end, -1, .32f), f.Edge, facing);
                b.Quad(At(end, -1, .32f), At(end, 1, .32f), At(end, .82f, .94f), At(end, -.82f, .94f), Joint, facing);
            }
        }

        private static void BrigadeHeavy(Forge b, Spec d, float deck, float axle, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * axle;
                if (d.Tier == 2)
                {
                    // Ghost Ram screens the pack, with a broad sloped glacis
                    // and a stand-off panel over each track.
                    b.Loft(x, Joint, f.Plate, .35f,
                        (-1.204f, deck - .042f, .146f, .097f), (-.613f, deck, .183f, .131f),
                        (.608f, deck, .197f, .131f), (1.277f, deck - .071f, .16f, .084f));
                    b.Hull(Chamfer, x, .279f, .146f, .304f, deck + .092f, deck + .148f, Joint, f.Plate);
                    b.Box(x, .43f, .13f, .041f, deck + .147f, deck + .154f, f.Stripe);
                    // Keep the intakes aft of both escort turntables.
                    BrigadeRadiator(b, f, s, V(axle, deck + .125f, -.694f), V(axle + .051f, deck + .19f, -1.21f), .136f);
                    BrigadeRail(b, d, x + .101f * s, deck + .148f, .026f, .318f);
                    b.Hull(Chamfer, x * .69f, 1.133f, .353f, .106f, .201f, deck, Joint, f.Plate, .23f, s * 15);
                }
                else
                {
                    // Each of Raker's three closed cargo bays spans the hull.
                    // Paired side doors leave the centreline clear for both mounts.
                    for (int i = -1; i <= 1; i++)
                    {
                        float z = i * .793f;
                        b.Shell(x, f.Plate, f.Plate, .31f, (deck - .207f, z, .201f, .336f),
                            (deck - .153f, z, .225f, .372f), (deck + .042f, z, .225f, .386f),
                            (deck + .139f, z - .025f, .172f, .312f));
                        b.Box(x + s * .223f, z, .009f, .295f, deck - .141f, deck + .029f, Joint);
                        for (int j = -1; j <= 1; j += 2)
                        {
                            b.Box(x + s * .232f, z + j * .142f, .006f, .134f, deck - .127f, deck + .012f, f.Plate);
                            b.Box(x + s * .239f, z + j * .033f, .006f, .009f, deck - .089f, deck - .035f, Steel);
                        }
                        b.Box(x, z + .176f, .127f, .033f, deck + .138f, deck + .145f, f.Stripe);
                        BrigadeRadiator(b, f, s, V(axle - .058f, deck + .163f, z + .086f),
                            V(axle - .009f, deck + .224f, z - .308f), .109f);
                        BrigadeRail(b, d, x + .106f * s, deck + .139f, z - .256f, z + .094f);
                    }
                }
            }
        }

        private void BrigadeThreader(Design design, Spec d, int tier, float deck, float bow, Finish f)
        {
            var b = design.Hull;
            // Rear cab leaves the operator a sight line along the working booms.
            float cab = GeuCabHeight(design, d);
            float sill = deck + .119f, roof = sill + cab * .59f;
            b.Shell(0, Joint, f.Plate, .33f, (deck - .064f, -.41f, .298f, .407f),
                (deck + .061f, -.426f, .278f, .361f), (sill, -.449f, cab * 1.09f, cab * 1.22f));
            b.Shell(0, Glass, Glass, .25f, (sill - .003f, -.45f, cab, cab * 1.15f),
                (roof, -.45f - cab * .123f, cab * .88f, cab * 1.02f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .49f * cab, sill, -.45f + cab * 1.15f),
                    V(s * .49f * cab, roof, -.45f + cab * .9f), .008f, .008f, f.Plate, 5);
                b.Tube(V(s * cab, sill, -.45f), V(s * .88f * cab, roof, -.45f),
                    .009f, .009f, f.Plate, 5);
            }
            b.Hull(Chamfer, 0, -.45f - cab * .102f, cab, cab * 1.12f, roof - .009f, roof + .019f, f.Plate, f.Plate);
            b.Box(0, -.45f - cab * .629f, cab * .85f, cab * .091f, roof + .018f, roof + .023f, f.Stripe);
            b.Panel(0, -.452f, cab * .509f, cab * .42f, roof + .024f, f);
            b.Hull(Chamfer, 0, .241f, .21f * tier, .205f, deck - .091f, deck + .106f, Joint, f.Plate);
            bool dock = d.MadeAt == Branch.Naval;
            if (dock) BrigadeDockGear(design, tier, deck, f);
            if (d.MadeAt == Branch.Air && tier == 3)
            {
                // The larger tug carries a tow beam between its rear lugs.
                b.Hull(Chamfer, 0, -1.273f, .649f, .104f, deck - .243f, deck - .077f, Joint, Warning);
                b.Box(0, -1.273f, .409f, .073f, deck - .082f, deck - .065f, f.Plate);
            }
            for (int i = 0; i < tier; i++)
            {
                float x = (i - (tier - 1) * .5f) * .421f;
                b.Post(x, .241f, deck + .081f, deck + .144f, .163f, Steel);
                b.Post(x, .241f, deck + .141f, deck + .164f, .148f, Warning);
                b.Post(x, .241f, deck + .163f, deck + .21f, .119f, Joint);
                EngineerArm(design, V(x, deck + .201f, .241f), (dock ? 1.014f : .782f) + tier * .082f, f);
            }
            if (dock) return;
            for (int s = -1; s <= 1; s += 2)
            {
                if (d.MadeAt == Branch.Air)
                {
                    // A compact ground tug with visible rear recovery points.
                    b.Hull(Chamfer, .386f * s, -.538f, .128f, .422f, deck - .126f, deck + .09f,
                        Joint, f.Plate, .14f, -s * 10);
                    BrigadeRadiator(b, f, s, V(.313f, deck + .109f, -.085f),
                        V(.507f, deck + .192f, -1.126f), .131f);
                    b.Tube(V(.26f * s, deck - .14f, -.913f), V(.26f * s, deck - .16f, -1.281f),
                        .074f, .043f, Steel, 8, Warning);
                }
                else
                {
                    // The triple boom needs a wider clearing blade and more
                    // counterweight behind the cabin.
                    bool heavy = tier == 3;
                    float reach = heavy ? 1.412f : bow + .067f;
                    float span = heavy ? .422f : .33f;
                    float aft = heavy ? -.758f : -.434f;
                    b.Hull(Chamfer, .457f * s, aft, .164f, heavy ? .574f : .371f,
                        deck - .112f, deck + .117f, f.Plate, f.Plate);
                    BrigadeRadiator(b, f, s, V(.389f, deck + .147f, heavy ? -.201f : -.096f),
                        V(.459f, deck + .224f, heavy ? -.76f : -.694f), .11f);
                    BrigadeRail(b, d, .562f * s, deck + .117f, aft - .249f, aft + .249f);
                    b.Tube(V(.322f * s, .278f, .614f), V(.491f * s, .173f, reach), .051f, .041f, Joint);
                    b.Hull(Chamfer, span * s, reach, span + .014f, .048f, .071f, heavy ? .401f : .334f,
                        Steel, Warning, .11f, s * 8);
                    if (!heavy)
                    {
                        b.Hull(Chamfer, span * s, reach, span, .063f, .062f, .124f, Joint, Steel, .12f, s * 8);
                        for (int i = -1; i <= 1; i++)
                            b.Box(s * (span + .206f * i), reach + .046f - .029f * i, .013f, .014f,
                                .117f, .31f, Joint, s * 8);
                    }
                }
            }
        }

        private static void BrigadeDockGear(Design design, int tier, float deck, Finish f)
        {
            var b = design.Hull;
            // The single boom only needs short flotation tanks. The longer
            // outboard pontoons carry the twin rig and the heavy lifting frame.
            float span = tier == 1 ? .603f : tier == 2 ? .742f : .865f;
            float width = tier == 1 ? .119f : .159f;
            float length = tier == 1 ? .714f : 1.279f;
            design.Width = span + width;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                b.Loft(x, Joint, f.Plate, .55f, (-length, .349f, width * .67f, .109f),
                    (-.61f * length, .379f, width, .214f), (.47f * length, .379f, width, .214f),
                    (1.08f * length, .454f, width * .43f, .072f));
                b.Box(x, -.051f, width * .62f, .449f * length, .576f, .607f, f.Plate);
                BrigadeRadiator(b, f, s, V(span - .033f, .629f, .581f * length),
                    V(span + .036f, .682f, .038f * length), width * .798f);
                b.Post(x, -.31f * length, .57f, .691f, .038f, Steel);
                b.Post(x, -.31f * length, .688f, .712f, .051f, Warning);
                if (tier == 1) continue;
                for (int end = -1; end <= 1; end += 2)
                    b.Box(.703f * x, .433f * end, .335f * span, .083f, deck - .125f, deck + .013f, Steel);
                if (tier == 2)
                {
                    b.Tube(V(.337f * s, deck - .065f, -.781f), V(.289f * s, deck + .012f, -1.186f),
                        .072f, .056f, Joint);
                    b.Tube(V(.251f * s, deck, -1.186f), V(.312f * s, deck, -1.186f), .131f, .131f, Warning, 10);
                }
                else
                {
                    b.Tube(V(x, deck - .068f, -.128f), V(.742f * x, deck + .77f, -.128f),
                        .079f, .061f, f.Plate, 6);
                    StriderPiston(b, V(x, deck, -.782f), V(.792f * x, deck + .603f, -.128f), .054f);
                }
            }
            if (tier == 2)
                b.Tube(V(-.27f, deck, -1.186f), V(.27f, deck, -1.186f), .096f, .096f, Steel, 12);
            if (tier == 3)
            {
                b.Hull(Chamfer, 0, -.128f, .739f, .089f, deck + .693f, deck + .801f, f.Plate, Warning);
                b.Box(0, -.128f, .594f, .049f, deck + .8f, deck + .818f, Joint);
                b.Hull(Chamfer, .163f, -.128f, .106f, .123f, deck + .652f, deck + .845f, Steel, f.Stripe);
            }
        }

        private void BrigadeRelay(Design design, Spec d, float deck, Finish f)
        {
            var b = design.Hull;
            bool scout = d.Role == Role.Scout;
            float height = d.Role switch
            {
                Role.Radar => .88f,
                Role.Shield => .488f,
                Role.Jammer => .349f,
                _ => .241f
            };
            b.Shell(0, f.Plate, f.Plate, .46f, (deck - .041f, -.156f, .278f, .431f),
                (deck + .074f, -.163f, .241f, .36f), (deck + .103f, -.163f, .188f, .277f));
            b.Post(0, -.156f, deck + .092f, deck + height, scout ? .062f : .078f, Steel);
            b.Post(0, -.156f, deck + .098f, deck + height * .65f, scout ? .083f : .1f, Joint);
            b.Box(0, .051f, .141f, .022f, deck + .102f, deck + .109f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                // Set the heat exchangers between the mast bases on False
                // Flag, behind the hydrophones on Latch, and along the tracks
                // below the full-size scanner or field coils.
                bool jammer = d.Role == Role.Jammer;
                float fore = scout ? -.306f : jammer ? .287f : -.028f;
                float aft = jammer ? -.309f : -.98f;
                b.Hull(Chamfer, s * .372f, (fore + aft) * .5f, .119f, (fore - aft) * .45f,
                    deck - .117f, deck + .109f, Joint, f.Plate, .16f, -s * 10);
                BrigadeRadiator(b, f, s, V(.33f, deck + .126f, fore), V(.458f, deck + .194f, aft), .126f);
                if (d.Role == Role.Shield)
                {
                    // Tie the central coil journal into the suspension beam.
                    Vector3 pivotSeat = V(s * .677f, deck + .639f, 0);
                    b.Tube(V(s * .513f, deck - .036f, 0), pivotSeat, .079f, .054f, f.Plate, 8);
                    b.Tube(V(s * .637f, deck + .47f, 0), pivotSeat, .061f, .059f, f.Edge, 8);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float z = .563f * end;
                        Vector3 top = V(s * .677f, deck + .329f, z);
                        b.Tube(V(.26f * s, deck - .037f, z), top, .073f, .041f, Joint, 8);
                        StriderPiston(b, V(.329f * s, deck - .079f, z - .12f), top - Vector3.forward * .09f, .031f);
                        b.Hull(Chamfer, top.x, z, .102f, .236f, top.y - .072f, top.y + .066f, f.Plate, f.Edge);
                        b.Box(top.x, z, .032f, .148f, top.y + .063f, top.y + .071f, f.Conduit);
                    }
                }
                else if (d.Role == Role.Jammer)
                {
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float x = s * .459f, z = end * .462f;
                        b.Tube(V(s * .223f, deck - .033f, z), V(x, deck + .13f, z),
                            .041f, .019f, Steel, 6);
                        b.Post(x, z, deck - .071f, deck + .479f, .032f, Joint);
                        b.Hull(Chamfer, x, z, .059f, .096f, deck + .245f, deck + .492f, f.Plate, f.Edge);
                        b.Box(x, z + .095f, .032f, .009f, deck + .297f, deck + .331f, f.Stripe);
                        b.Post(x, z, deck + .49f, deck + .603f, .007f, Steel);
                    }
                }
                else
                {
                    b.Tube(V(.222f * s, deck + .082f, -.339f), V(s * .061f, deck + height - .063f, -.156f),
                        .032f, .023f, Joint, 6);
                }
            }
            Vector3 pivot = V(0, deck + height, -.156f);
            if (d.Role == Role.Shield) ScannerHead(design, pivot, .391f, f, true);
            else
            {
                // The scout's relay and the tall radar use the same flat array.
                float span = d.Role == Role.Radar ? .748f : scout ? .291f : .22f;
                var head = new Forge();
                head.Hull(Circle8, 0, 0, .088f, .088f, -.037f, .048f, Joint, f.Stripe);
                head.Hull(Chamfer, 0, 0, span, .053f, .041f, .162f, f.Plate, f.Edge);
                head.Box(0, .053f, span * .868f, .006f, .048f, .139f, Glass);
                for (int i = -2; i <= 2; i++)
                    head.Box(span * .298f * i, .059f, .006f, .004f, .049f, .145f, Steel);
                for (int s = -1; s <= 1; s += 2)
                    head.Box(span * .91f * s, 0, .014f, .059f, .045f, .16f, Warning);
                Articulate(design, head, pivot, Motion.Sweep);
            }
        }

        // Night Estuary keeps the pressure hull clear of the seabed. Broad pads
        // provide a four-point stance on shore and each diagonal pair lifts together.
        private static readonly Vector3 EstuaryHip = V(.479f, .887f, .531f);
        private static readonly Vector3 EstuaryKnee = V(1.267f, 1.013f, .896f);
        private static readonly Vector3 EstuaryFoot = V(1.33f, .142f, 1.116f);
        private static readonly float EstuaryReach = (EstuaryKnee - EstuaryHip).magnitude + (EstuaryFoot - EstuaryKnee).magnitude;
        private const float EstuaryStride = .354f, EstuaryLift = .263f, EstuaryPadWidth = .206f, EstuaryPadLength = .32f;

        // Project the swept footprint at both extremes of lift. Fitting the
        // complete stride keeps the inspector camera still as the pads move.
        private static float EstuaryViewSpan(Quaternion inverse, Vector3 center, float distance, float aspect)
        {
            float span = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            for (int raised = 0; raised <= 1; raised++)
            {
                Vector3 corner = V(side * (EstuaryFoot.x + EstuaryPadWidth),
                    raised * (EstuaryFoot.y + EstuaryLift + .036f),
                    end * (EstuaryFoot.z + EstuaryPadLength + EstuaryStride));
                Vector3 p = inverse * corner - center;
                float edge = Mathf.Max(Mathf.Abs(p.x) / aspect, Mathf.Abs(p.y));
                span = Mathf.Max(span, edge * distance / (distance + p.z));
            }
            return span;
        }

        private void PoseBrigadeLeg(Part part, Unit u, float movement, float travel,
            ref Vector3 pivot, ref Quaternion local)
        {
            Vector3 corner = part.Axis;
            Leg pad;
            if (u != null)
            {
                if (!tracks.TryGetValue(u, out var track) || track.Estuary == null) return;
                int index = (corner.x == corner.z ? 0 : 2) + (corner.x > 0 ? 1 : 0);
                pad = track.Estuary.Pads[index];
            }
            else
            {
                // The studio walks on a level treadmill without a persistent unit.
                if (movement <= 0) return;
                float cycle = Mathf.Repeat(travel / (4 * EstuaryStride) + (corner.x == corner.z ? 0 : .5f), 1);
                float swing = Mathf.Min(1, cycle * 2);
                float lift = Mathf.Sin(Mathf.PI * swing);
                pad = new Leg { Sole = Quaternion.identity, Foot = Vector3.Scale(EstuaryFoot, corner)
                    + V(0, lift * lift * EstuaryLift, (4 * Mathf.SmoothStep(0, 1, swing) - 1 - 4 * cycle) * EstuaryStride) };
                BendEstuaryLeg(corner, ref pad);
            }
            if (part.Index == 0) local = pad.Thigh;
            else if (part.Index == 1)
            {
                pivot = pad.Knee;
                local = pad.Shin;
            }
            else
            {
                pivot = pad.Foot;
                local = pad.Sole;
            }
        }

        private static void BendEstuaryLeg(Vector3 corner, ref Leg pad)
        {
            Vector3 rest = Vector3.Scale(EstuaryFoot, corner);
            Vector3 hip = Vector3.Scale(EstuaryHip, corner);
            Vector3 knee = Vector3.Scale(EstuaryKnee, corner);
            // A steep bank can lift a pad clear of the ground. Keep the
            // two rigid links connected and suppress its footprint there.
            Vector3 leg = pad.Foot - hip;
            if (leg.sqrMagnitude > EstuaryReach * EstuaryReach || leg.sqrMagnitude < .01f)
            {
                pad.Touch = -1;
                leg = leg.sqrMagnitude < .01f ? Vector3.down * .10f : leg.normalized * EstuaryReach;
                pad.Foot = hip + leg;
            }
            float length = leg.magnitude;
            Vector3 axis = leg / length;
            float upper = (knee - hip).sqrMagnitude;
            float lower = (rest - knee).sqrMagnitude;
            float along = (upper - lower + length * length) / (2 * length);
            Vector3 bend = Vector3.ProjectOnPlane(knee - hip, axis).normalized;
            pad.Knee = hip + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, upper - along * along));
            pad.Thigh = Quaternion.FromToRotation(knee - hip, pad.Knee - hip);
            pad.Shin = Quaternion.FromToRotation(rest - knee, pad.Foot - pad.Knee);
        }

        // One folded splash guard per ram, open below the wiper seal so
        // the polished lower piston can run all the way into the ankle.
        static void EstuaryGreave(Forge shin, Vector3 ankle, int side, int end, Finish f)
        {
            Vector3 down = ankle.normalized;
            Vector3 face = V(.76f * side, 0, .65f * end);
            Vector3 across = Vector3.Cross(down, face).normalized;
            face = Vector3.Cross(across, down);
            Vector3 At(float t, float u, float h) =>
                t * ankle + (across * u + face * h) * (1.08f - t * .37f);

            void Guard(float start, float stop, Alloy coat)
            {
                shin.Quad(At(start, -.081f, .158f), At(start, .081f, .158f),
                    At(stop, .081f, .158f), At(stop, -.081f, .158f), coat, face);
                for (int s = -1; s <= 1; s += 2)
                {
                    shin.Quad(At(start, .081f * s, .158f), At(stop, .081f * s, .158f),
                        At(stop, .143f * s, .084f), At(start, .143f * s, .084f), coat, face + across * s);
                    shin.Quad(At(start, .143f * s, .084f), At(stop, .143f * s, .084f),
                        At(stop, .106f * s, -.006f), At(start, .106f * s, -.006f), Joint, across * s);
                }
            }
            Guard(.149f, .223f, f.Edge);
            Guard(.223f, .512f, f.Plate);
            Guard(.512f, .534f, f.Badge);
            for (int i = 0; i <= 1; i++)
            {
                float t = i == 0 ? .149f : .534f;
                Vector3 normal = i == 0 ? -down : down;
                shin.Quad(At(t, -.081f, .158f), At(t, .081f, .158f),
                    At(t, .143f, .084f), At(t, -.143f, .084f), Joint, normal);
                shin.Quad(At(t, -.143f, .084f), At(t, .143f, .084f),
                    At(t, .106f, -.006f), At(t, -.106f, -.006f), Dark, normal);
            }
            // Pressed stiffeners follow the taper of the guard.
            for (int s = -1; s <= 1; s += 2)
                shin.Tube(At(.241f, s * .061f, .159f), At(.496f, s * .061f, .159f), .009f, .007f, Joint, 5);
        }

        static readonly Alloy EstuarySkin = new Alloy(.256f, .283f, .316f, metal: .24f, roughness: .51f);

        static void EstuaryBow(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            const float bore = .097f, face = 1.187f, y = .873f;
            var tips = new Vector3[d.Guns[2].Barrels];
            for (int i = 0; i < tips.Length; i++)
            {
                float x = (2 * i - tips.Length + 1) * bore * 1.47f;
                tips[i] = V(x, y, face + bore * .035f);
                b.Tube(V(x, y, .981f), V(x, y, 1.049f), bore, bore * .62f, Joint, 8, Dark);
            }
            Socket(design, 2, tips, Vector3.forward);
            b.Box(0, 1.002f, .341f, .012f, .751f, 1.027f, Dark);
            b.Box(0, 1.094f, .019f, .092f, .772f, .976f, Joint);
            b.Loft(0, Joint, EstuarySkin, .24f, (.488f, .692f, .402f, .078f),
                (.766f, .706f, .44f, .079f), (face, .757f, .316f, .037f));
            b.Loft(0, Joint, EstuarySkin, .21f, (.436f, 1.057f, .446f, .101f),
                (.691f, 1.032f, .47f, .106f), (face, .99f, .337f, .039f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .313f * s;
                b.Loft(x, EstuarySkin, EstuarySkin, .25f, (.52f, .88f, .211f, .22f),
                    (.783f, .906f, .188f, .195f), (face, .879f, .044f, .125f));
                b.Loft(x, Joint, f.Plate, .48f, (-1.325f, .862f, .104f, .087f),
                    (-1.136f, .885f, .167f, .178f), (-.729f, .939f, .117f, .19f));
                for (int i = 0; i < 5; i++)
                    b.Box(x, -1.119f + i * .068f, .087f, .014f, 1.011f, 1.087f + i * .013f, i == 0 ? f.Edge : Joint);
                // Narrow identification band inset from the chine.
                Vector3 Deck(float u, float z) => V(s * (u - .139f * (z - .691f)),
                    1.141f - .109f * (z - .691f) / (face - .691f), z);
                b.Quad(Deck(.21f, .702f), Deck(.268f, .702f), Deck(.268f, .931f),
                    Deck(.21f, .931f), f.Edge, Vector3.up);
                b.Quad(Deck(.207f, .945f), Deck(.267f, .945f), Deck(.267f, .969f),
                    Deck(.207f, .969f), f.Edge, Vector3.up);
                b.Quad(Deck(.34f, .699f), Deck(.348f, .699f), Deck(.348f, 1.144f),
                    Deck(.34f, 1.144f), Joint, Vector3.up);
                var grip = Deck(.254f, 1.104f);
                b.Box(grip.x, grip.z, .039f, .025f, grip.y - .025f, grip.y + .009f, Joint);
                b.Tube(grip + V(-.026f, .013f, 0), grip + V(.026f, .013f, 0), .009f, .009f, Steel, 6);
            }
        }

        private void BrigadeWalker(Design design, Spec d, Finish f)
        {
            design.Width = 1.49f;
            design.Length = 1.39f;
            design.Contact = (Plume.Step, EstuaryFoot.x, EstuaryPadWidth);
            var b = design.Hull;
            EstuaryBow(design, d, f);
            b.Loft(0, Joint, f.Plate, .46f, (-1.345f, .849f, .236f, .109f),
                (-.736f, .902f, .546f, .261f), (.619f, .881f, .529f, .25f), (.995f, .899f, .346f, .134f));
            ServiceGallery(b, d, 1.207f, .581f);
            b.Hull(Circle12, 0, 0, .449f, .459f, 1.079f, 1.316f, Steel, f.Plate);
            b.Hull(Circle12, 0, 0, .456f, .466f, 1.227f, 1.271f, f.Stripe, Joint);
            for (int s = -1; s <= 1; s += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 corner = V(s, 1, end);
                Vector3 hip = Vector3.Scale(EstuaryHip, corner);
                Vector3 knee = Vector3.Scale(EstuaryKnee, corner);
                Vector3 foot = Vector3.Scale(EstuaryFoot, corner);
                Vector3 pin = Vector3.forward * end;
                b.Tube(hip - pin * .161f, hip + pin * .161f, .18f, .18f, Joint, 10, f.Edge);
                var thigh = new Forge();
                thigh.Tube(Vector3.zero, knee - hip, .151f, .128f, f.Plate, 8);
                StriderChannel(thigh, V(s * .131f, .142f, end * .078f),
                    knee - hip + V(0, .088f, 0), Vector3.up, .062f, f);
                for (int ram = -1; ram <= 1; ram += 2)
                    StriderPiston(thigh, pin * (.145f * ram), knee - hip + pin * (.131f * ram), .037f);
                thigh.Tube(knee - hip - pin * .143f, knee - hip + pin * .143f, .154f, .154f, Joint, 12, Steel);
                thigh.Tube(knee - hip + pin * .14f, knee - hip + pin * .161f, .129f, .111f, f.Edge, 12, Joint);
                thigh.Tube(knee - hip + pin * .16f, knee - hip + pin * .175f, .047f, .043f, Steel, 8, Warning);
                for (int bolt = 0; bolt < 10; ++bolt)
                {
                    float angle = bolt * Mathf.PI * .2f;
                    Vector3 at = knee - hip + .077f * V(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    thigh.Tube(at + pin * .16f, at + pin * .167f, .007f, .007f, Joint, 6, Steel);
                }
                Articulate(design, thigh, hip, Motion.BrigadeLeg, 0, corner);

                var shin = new Forge();
                Vector3 ankle = foot - knee;
                shin.Tube(Vector3.zero, ankle, .103f, .081f, Piston, 12);
                shin.Tube(Vector3.zero, ankle * .59f, .126f, .104f, f.Plate, 8, Joint);
                shin.Tube(ankle * .552f, ankle * .594f, .114f, .11f, Joint, 12, Dark);
                shin.Tube(ankle * .852f, ankle, .096f, .112f, Joint, 12);
                StriderPiston(shin, V(-s * .121f, 0, 0), ankle + V(-s * .065f, 0, 0), .037f);
                // Hoses and their split collars stay in the articulated shin frame.
                for (int line = -1; line <= 1; line += 2)
                {
                    Vector3 socket = V(.123f * s, 0, line * .032f);
                    Vector3 feed = ankle * .89f + V(.089f * s, 0, line * .032f);
                    shin.Tube(socket, feed, .009f, .009f, Dark, 6);
                    for (int ring = 1; ring <= 4; ++ring)
                    {
                        Vector3 at = Vector3.Lerp(socket, feed, ring * .2f);
                        shin.Tube(at - Vector3.up * .01f, at + Vector3.up * .01f, .018f, .018f, f.Edge, 6);
                    }
                }
                EstuaryGreave(shin, ankle, s, end, f);
                Articulate(design, shin, knee, Motion.BrigadeLeg, 1, corner);

                var pad = new Forge();
                pad.Hull(Chamfer, 0, 0, EstuaryPadWidth, EstuaryPadLength, -.14f, -.064f, Dark, Steel);
                pad.Hull(Chamfer, 0, 0, .187f, .26f, -.066f, .036f, Joint, f.Plate);
                pad.Tube(-pin * .119f, pin * .119f, .091f, .091f, Steel, 10, Joint);
                for (int j = -1; j <= 1; j++)
                    pad.Box(s * .16f, j * .126f, .045f, .048f, -.082f, -.037f, Joint);
                for (int lug = -1; lug <= 1; lug += 2)
                {
                    float z = lug * .167f;
                    pad.Hull(Chamfer, 0, z, .164f, .057f, -.035f, .069f, f.Plate, f.Plate);
                    pad.Tube(V(0, 0, z), V(0, 0, z + lug * .067f), .083f, .071f, Steel, 10, f.Edge);
                    pad.Box(0, lug * .268f, .142f, .022f, -.077f, -.05f, Warning);
                }
                Articulate(design, pad, foot, Motion.BrigadeLeg, 2, corner);
            }
            var upper = new Forge();
            upper.Hull(Circle12, 0, 0, .351f, .351f, 1.281f, 1.599f, Joint, Steel);
            upper.Shell(0, Joint, f.Plate, .37f, (1.546f, 0, .426f, .43f), (1.588f, -.117f, .606f, .756f),
                (1.774f, -.166f, .568f, .682f), (1.85f, -.143f, .426f, .581f));
            upper.Hull(Chamfer, 0, .527f, .294f, .114f, 1.635f, 1.742f, Joint, f.Plate);
            for (int j = -5; j <= 5; j++)
                upper.Box(j * .041f, .638f, .018f, .007f, 1.676f, 1.699f, Glass);
            upper.Box(0, .638f, .241f, .018f, 1.699f, 1.708f, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                upper.Panel(.155f * s, -.419f, .109f, .149f, 1.858f, f);
                BrigadeRail(upper, d, .331f * s, 1.85f, -.452f, -.145f);
                ServiceDecks(design, d, upper, f, s, .605f, -.37f, .069f, 1.599f, 2);
                BrigadeCooler(upper, f, s, V(.498f, 1.689f, .112f), V(.799f, 2.019f, -1.13f), .171f);
                StriderPiston(upper, V(.422f * s, 1.55f, -.395f), V(.707f * s, 1.876f, -.754f), .058f);
            }
            RadioWhip(upper, V(-.261f, 1.839f, -.537f), .716f);
            RadioWhip(upper, V(.268f, 1.839f, -.534f), .493f, .21f);
            SightHead(upper, f, V(-.307f, 1.841f, .043f), .164f);
            // The main pod can depress over the visor. The lower optic
            // travels around the waist on its own ring, clear of the hull.
            BrigadeRack(design, d, 0, V(0, 2.072f, .472f), .097f, f, 1.813f, upper);
            BrigadeRack(design, d, 1, V(0, 1.544f, 1.227f), .072f, f, 1.31f, upper, 1.227f);
            ModelDetails(design, d, upper, f);
            Articulate(design, upper, Vector3.zero, Motion.Torso);
        }
    }
}
