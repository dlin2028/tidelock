using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // GEU uses folded plate, replaceable field modules and canvas-coloured identification bars.
        private void GeuDesign(Design design, Spec d, int tier, Finish f)
        {
            if (!d.Building && !string.IsNullOrEmpty(d.ClassName)) return;
            Forge b = design.Hull;
            if (d.Building) GeuBase(b, d, tier, f);
            else if (d.Layer == Layer.Air) GeuAircraft(b, d.Role, tier, f);
            else if (d.Role == Role.Carrier && d.Factory == Branch.None) GeuTender(b, f, ServiceHeight(d, design.Profile.y));
            else if (d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Role == Role.Destroyer)
                GeuShip(b, d.Role, tier, f);
            else if (d.Role == Role.Behemoth || d.Role == Role.Ark) GeuFoundry(design, d, f);
            else
            {
                GroundFrame frame = GroundFrame.For(d.Role, tier, 0);
                if (d.Role == Role.Engineer) GeuEngineer(b, d.MadeAt, tier, frame.Deck, f);
                else if (d.Role == Role.Shield && d.Capacity > 0) GeuRecovery(b, frame.Deck, f);
                else GeuVehicle(b, d.Role, tier, frame, f);
            }
        }

        private static void GeuRecovery(Forge b, float y, Finish f)
        {
            // Offset operator cab, winch drum and the two cheeks of a raised towing yoke.
            GeuCab(b, f, -.179f, .48f, y - .016f, .248f, .25f, .181f);
            GeuCase(b, f, .247f, .437f, y - .031f, .145f, .314f, .203f);
            b.Tube(V(-.389f, y + .199f, -.167f), V(.389f, y + .199f, -.167f), .162f, .162f, Joint, 10);
            for (int i = -2; i <= 2; i++)
                b.Tube(V(.114f * i - .042f, y + .199f, -.167f), V(.114f * i + .041f, y + .199f, -.167f),
                    .179f, .179f, Steel, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .382f;
                GeuCase(b, f, s * .566f, -.543f, y - .114f, .142f, .396f, .276f);
                b.Hull(Chamfer, x, -.167f, .095f, .212f, y - .076f, y + .399f, f.Plate, f.Edge);
                b.Tube(V(x, y + .314f, -.18f), V(s * .147f, y + .642f, -1.17f), .062f, .043f, f.Plate, 6);
                b.Tube(V(x, y + .012f, -.802f), V(s * .221f, y + .533f, -.844f), .041f, .023f, Warning, 6);
                b.Tube(V(s * .147f, y + .612f, -1.17f), V(s * .147f, y + .252f, -1.17f), .009f, .009f, Steel, 5);
                b.Box(s * .298f, -1.224f, .053f, .134f, y + .164f, y + .278f, Warning);
                b.Hull(Chamfer, s * .373f, 1.018f, .39f, .066f, .073f, y + .039f, Steel, f.Plate, .069f, -s * 12);
            }
            b.Box(0, -1.17f, .233f, .112f, y + .539f, y + .741f, Joint);
            b.Box(0, -1.17f, .167f, .043f, y + .74f, y + .753f, Warning);
            b.Box(0, -1.17f, .298f, .056f, y + .184f, y + .268f, Steel);
        }

        // Field cases share a dark gasket, lid, two metal straps and an ID strip.
        private static void GeuCase(Forge b, Finish f, float x, float z, float y, float w, float l, float h)
        {
            b.Hull(Chamfer, x, z, w, l, y, y + h, f.Plate, Dark, .09f);
            float roof = y + h * 1.08f;
            b.Box(x, z, w * .92f, l * .93f, y + h * .98f, roof, f.Plate.Shade(1.09f));
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box(x, z + i * .62f * l, w * 1.015f, l * .041f, y + h * .12f, roof + .005f, Joint);
                b.Box(x + .55f * w, z + i * .62f * l, w * .13f, l * .073f, roof, roof + .012f, Steel);
            }
            b.Box(x, z, w * .79f, l * .106f, roof + .002f, roof + .002f, f.Stripe);
        }

        // Keep the window band independent of the height of the deckhouse.
        // Wider bridges subdivide into more panes rather than using one giant windshield.
        private static void GeuCab(Forge b, Finish f, float x, float z, float y, float w, float l, float h,
            float glazing = 0)
        {
            float glass = Mathf.Min(h * .44f, glazing > 0 ? glazing : .071f);
            float roof = y + h, lintel = roof - glass * .31f, sill = lintel - glass;
            b.Hull(Chamfer, x, z, w * .94f, l * .96f, y, sill, f.Plate, f.Edge, .08f);
            b.Shell(x, Glass, Glass, .32f, (sill - glass * .06f, z, .86f * w, .88f * l),
                (lintel + glass * .06f, z + .035f * l, .947f * w, .966f * l));
            b.Hull(Chamfer, x, z, w, l * 1.08f, lintel, roof, f.Plate, f.Edge, .063f);
            b.Box(x, z, w * .82f, l * .81f, roof - .004f, roof + .005f, f.Plate);
            int panes = Mathf.Clamp(Mathf.RoundToInt(w / glass), 3, 9);
            float frame = Mathf.Min(glass * .083f, .009f);
            for (int i = 1; i < panes; i++)
                b.Box(x + w * 1.65f * ((float)i / panes - .5f), z + .94f * l, frame, l * .08f,
                    sill - .003f, lintel + .003f, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(x + side * w * .902f, z, w * .067f, frame, sill - .003f, lintel + .003f, f.Plate);
                b.Box(x + side * w * .746f, z - l * .211f, frame, l * .314f, roof + .003f, roof + .012f, Steel);
            }
            float hatch = Mathf.Min(Mathf.Min(w, l) * .4f, glass * .81f);
            b.Hull(Chamfer, x - w * .16f, z - l * .15f, hatch, hatch * .78f, roof + .003f, roof + .014f, Joint, f.Plate);
            b.Box(x - w * .16f, z - l * .15f, hatch * .41f, hatch * .083f, roof + .012f, roof + .019f, Steel);
        }

        private static void GeuCatwalk(Forge b, float x, float rear, float front, float deck, float height)
        {
            float half = (front - rear) * .5f, rail = height * .058f;
            int bays = Mathf.Clamp(Mathf.CeilToInt(half / height), 2, 28);
            for (int i = 0; i <= bays; i++)
                b.Box(x, rear + 2 * half * i / bays, rail, rail, deck - rail, deck + height, Steel);
            b.Box(x, rear + half, rail, half, deck + height - 2 * rail, deck + height, Steel);
            b.Box(x, rear + half, rail, half, deck + height * .45f, deck + height * .518f, Joint);
        }

        private void GeuTorso(Forge b, bool walker, Finish f, float rail)
        {
            // One low command bridge spans the shoulders. The rotating scanner clears the rear lip.
            if (!walker)
            {
                b.Hull(Chamfer, 0, .272f, .408f, .282f, 1.916f, 2.065f, f.Plate, Steel);
                b.Box(0, .509f, .349f, .039f, 2.038f, 2.179f, Joint);
                b.Box(0, .55f, .306f, .011f, 2.097f, 2.143f, Glass);
                for (int i = -3; i <= 3; i++)
                    b.Box(i * .076f, .56f, .005f, .006f, 2.086f, 2.152f, f.Plate);
                b.Hull(Chamfer, 0, .244f, .421f, .348f, 2.159f, 2.301f, f.Plate, f.Plate, .116f);
                b.Panel(-.21f, .229f, .103f, .164f, 2.308f, f);
                b.Hull(Chamfer, .096f, .223f, .157f, .192f, 2.296f, 2.337f, Joint, f.Plate);
                b.Box(.096f, .188f, .122f, .018f, 2.336f, 2.342f, f.Stripe);
                GeuCatwalk(b, .36f, .06f, .346f, 2.301f, rail);
                GeuCatwalk(b, -.36f, .06f, .346f, 2.301f, rail);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .894f;
                b.Shell(x, f.Plate, f.Edge, .24f, (1.81f, -.011f, .038f, .159f),
                    (1.938f, .016f, .105f, .251f), (2.171f, -.033f, .134f, .341f),
                    (2.253f, -.056f, .084f, .282f));
                b.Box(x, -.055f, .043f, .13f, 2.25f, 2.264f, f.Stripe);
                b.Box(s * .72f, .207f, .079f, .011f, 2.25f, 2.257f, f.Badge);
                if (walker) continue;
                b.Box(s * .363f, .481f, .052f, .077f, 2.009f, 2.186f, f.Plate);
                // Recessed steps between the lift cylinders and the bridge.
                b.Box(s * .447f, .361f, .072f, .098f, 1.946f, 1.974f, Steel);
                b.Post(s * .499f, .397f, 1.97f, 2.098f, .008f, Warning);
                b.Tube(V(s * .499f, 2.098f, .397f), V(s * .499f, 2.148f, .212f), .008f, .008f, Warning, 6);
            }
            GeuCase(b, f, .648f, -.124f, 2.24f, .135f, .206f, .105f);
            b.Post(-.648f, -.124f, 2.19f, 2.36f, .093f, Joint);
            b.Hull(Chamfer, -.648f, -.124f, .146f, .151f, 2.326f, 2.459f, f.Plate, f.Edge);
            b.Box(-.648f, .026f, .109f, .013f, 2.361f, 2.42f, Glass);
            b.Box(-.72f, .04f, .021f, .006f, 2.371f, 2.407f, Lamp);
        }

        private void GeuTurret(Forge b, int tier, bool siege, float size, Finish f)
        {
            float top = size * (siege ? .734f : .501f);
            if (siege)
            {
                // Box-backed artillery cabin. The short version has a single cupola.
                float rear = tier == 1 ? -.429f : -.536f;
                float roof = top * (tier == 1 ? 1.62f : 1.81f);
                b.Hull(Chamfer, 0, rear, size * 1.08f, .24f, top * .47f, roof, f.Plate, f.Edge, .092f);
                b.Box(0, rear, size * .961f, .192f, roof - .007f, roof + .011f, f.Plate);
                b.Box(0, rear, size * .093f, .193f, roof + .01f, roof + .016f, f.Stripe);
                if (tier == 1) GeuCab(b, f, -.174f, rear, roof, .112f, .113f, .138f);
                else
                {
                    b.Panel(-.218f, rear, .142f, .153f, roof + .018f, f);
                    b.Panel(.218f, rear, .142f, .153f, roof + .018f, f);
                    b.Post(0, rear - .16f, roof, roof + .319f, .04f, Steel);
                    b.Box(0, rear - .16f, .158f, .057f, roof + .28f, roof + .361f, f.Plate);
                }
                return;
            }

            if (tier == 1)
            {
                GeuCab(b, f, -.209f, -.187f, .193f, .116f, .143f, .188f);
                GeuCase(b, f, .198f, -.296f, .182f, .087f, .135f, .112f);
                b.Tube(V(.231f, .263f, -.395f), V(.231f, .637f, -.485f), .016f, .005f, Steel, 5);
                return;
            }
            if (tier == 2 && size < .46f)
            {
                // Long sloping collar and twin air intakes on the amphibious chassis.
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .349f;
                    b.Loft(x, Joint, f.Plate, .36f, (-.649f, .233f, .131f, .137f),
                        (-.426f, .202f, .157f, .127f), (.147f, .148f, .126f, .103f),
                        (.471f, .101f, .033f, .052f));
                    b.Box(x, -.656f, .093f, .012f, .174f, .312f, Dark);
                    b.Box(x, -.494f, .107f, .041f, .325f, .351f, f.Stripe);
                }
                return;
            }
            if (tier == 2)
            {
                // Squared bustle and slab cheeks give Lockplate a low, broad planform.
                b.Hull(Chamfer, 0, -.56f, .503f, .173f, .107f, .303f, f.Plate, f.Edge, .09f);
                GeuCab(b, f, .234f, -.467f, .276f, .135f, .119f, .213f);
                b.Panel(-.18f, -.541f, .17f, .111f, .311f, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Hull(Chamfer, s * .474f, -.015f, .139f, .416f, .078f, .301f, Joint, f.Plate, .185f, -s * 14);
                    b.Box(s * .465f, .016f, .104f, .051f, .299f, .306f, f.Stripe, -s * 14);
                }
                return;
            }
            // Keep the rear corners open for the independent escorts.
            b.Hull(Chamfer, 0, -.496f, .251f, .244f, .216f, .473f, f.Plate, f.Edge);
            GeuCab(b, f, 0, -.501f, .46f, .19f, .124f, .194f);
            b.Box(0, -.501f, .084f, .034f, .66f, .663f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .166f, .608f, -.564f), V(s * .239f, .981f, -.646f), .021f, .007f, Steel, 5);
        }

        private static void GeuVehicle(Forge b, Role role, int tier, GroundFrame frame, Finish f)
        {
            float y = frame.Deck, l = frame.Length, edge = frame.Axle + frame.Belt;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * edge;
                switch (role)
                {
                    case Role.Scout:
                        // Open wheel wells, external roll cage and a raised rack.
                        b.Tube(V(s * .247f, y, .537f), V(s * .269f, y + .317f, .068f), .022f, .022f, Steel, 6);
                        b.Tube(V(s * .269f, y + .317f, .068f), V(s * .255f, y + .317f, -.422f), .022f, .022f, Steel, 6);
                        b.Post(s * .255f, -.422f, y, y + .317f, .022f, Steel);
                        GeuCase(b, f, s * .437f, 0, .259f, .144f, .212f, .198f);
                        break;
                    case Role.Tank when tier == 1:
                        b.Hull(Chamfer, x, .398f, .065f, .511f, y * .54f, y + .034f, f.Plate, f.Edge, .142f);
                        b.Box(x, .649f, .054f, .074f, y + .034f, y + .04f, f.Stripe);
                        GeuCase(b, f, s * frame.Axle, -.921f, y * .72f, .159f, .192f, .165f);
                        break;
                    case Role.Tank:
                        b.Loft(x + s * .068f, Joint, f.Plate, .45f,
                            (-l, .302f, .11f, .111f), (-.663f, .291f, .156f, .188f),
                            (.715f, .283f, .149f, .164f), (1.219f, .322f, .098f, .119f),
                            (1.493f, .378f, .029f, .034f));
                        b.Box(x + s * .068f, .822f, .095f, .115f, .429f, .454f, f.Stripe);
                        b.Hull(Chamfer, s * .313f, 1.214f, .36f, .056f, .214f, .452f, f.Plate, f.Edge, .19f, s * 13);
                        b.Box(s * .313f, 1.214f, .213f, .044f, .451f, .46f, f.Stripe, s * 13);
                        // The amphibious hull flares at the stern into two flotation cells.
                        b.Loft(s * .789f, Joint, f.Plate, .71f, (-1.487f, .329f, .143f, .077f),
                            (-1.132f, .31f, .233f, .171f), (-.622f, .293f, .147f, .149f));
                        b.Box(s * .82f, -1.124f, .129f, .049f, .471f, .487f, f.Stripe);
                        b.Hull(Chamfer, s * .227f, -1.067f, .205f, .371f, .242f, .46f, Joint, f.Plate);
                        b.Panel(s * .227f, -1.062f, .161f, .283f, .466f, f);
                        b.Box(s * .227f, -1.425f, .173f, .031f, .39f, .468f, Warning);
                        break;
                    case Role.Heavy:
                        for (int i = 0; i < (tier == 3 ? 5 : 4); i++)
                        {
                            float z = .817f - .446f * i;
                            b.Hull(Chamfer, x + s * .047f, z, .101f, .216f, .158f, y + .062f, f.Plate, f.Edge, .124f);
                            b.Box(x + s * .047f, z, .068f, .164f, y + .062f, y + .068f, f.Plate);
                            if (i == 1) b.Box(x + s * .144f, z, .006f, .036f, .226f, y - .087f, f.Stripe);
                        }
                        if (tier == 2)
                        {
                            // A squared-off skirt wraps around the forward track shoulders.
                            b.Hull(Chamfer, s * .508f, 1.054f, .246f, .216f, .231f, .501f, Joint, f.Plate, .228f, s * 11);
                            b.Box(s * .509f, 1.071f, .155f, .037f, .497f, .513f, f.Stripe, s * 11);
                            GeuCase(b, f, s * .684f, -.982f, .379f, .192f, .223f, .263f);
                        }
                        else
                        {
                            b.Hull(Chamfer, s * .58f, 1.026f, .218f, .245f, .29f, .536f, f.Plate, f.Edge);
                            GeuLightGuard(b, f, s * .58f, 1.254f, .466f);
                            b.Box(s * .58f, 1.077f, .135f, .053f, .535f, .545f, f.Stripe);
                        }
                        break;
                    case Role.Artillery:
                        float zFoot = tier == 1 ? -.849f : .881f;
                        b.Tube(V(x * .73f, .239f, zFoot * .64f), V(x * 1.304f, .154f, zFoot),
                            .081f, .057f, Joint, 6);
                        b.Hull(Chamfer, x * 1.304f, zFoot, .107f, .204f, .048f, .195f, Steel, f.Plate, .174f, -s * 19);
                        GeuCase(b, f, x, tier == 1 ? .442f : -.274f, .219f, .109f, .315f, .204f);
                        break;
                    case Role.AA:
                        if (tier == 1)
                        {
                            GeuCase(b, f, x, -.651f, .265f, .141f, .336f, .195f);
                            if (s == -1)
                            {
                                GeuCab(b, f, -.316f, .761f, .328f, .259f, .209f, .28f);
                                b.Box(-.32f, .759f, .134f, .043f, .611f, .621f, f.Stripe);
                            }
                            b.Hull(Chamfer, x, -.964f, .157f, .136f, .184f, .517f, Joint, f.Plate);
                            b.Post(x, -.968f, .487f, .734f, .046f, f.Edge);
                            b.Post(x, -.968f, .731f, .783f, .047f, Lamp);
                        }
                        else if (tier == 2)
                        {
                            b.Loft(x, Joint, f.Plate, .31f, (-.73f, .275f, .091f, .115f),
                                (.379f, .295f, .172f, .194f), (1.016f, .26f, .144f, .176f), (1.182f, .242f, .096f, .094f));
                            b.Panel(x, .644f, .098f, .213f, .481f, f);
                            GeuCase(b, f, x + s * .07f, -.796f, .213f, .212f, .39f, .24f);
                        }
                        else
                        {
                            b.Hull(Chamfer, x, .669f, .21f, .459f, .18f, .468f, Joint, f.Plate, .212f, s * 12);
                            b.Box(x, .669f, .157f, .069f, .465f, .474f, f.Stripe, s * 12);
                            b.Tube(V(x, .26f, -.21f), V(x * 1.417f, .159f, -.446f), .087f, .057f, Steel);
                            b.Post(x * 1.417f, -.446f, .078f, .367f, .099f, f.Plate);
                        }
                        break;
                    case Role.Shield:
                        // Open gap between the outboard cells and the track guards.
                        for (int i = -1; i <= 1; i += 2)
                        {
                            float cell = x + s * .275f, z = i * .589f;
                            b.Hull(Chamfer, x, z, .314f, .133f, .24f, .417f, Joint, f.Plate);
                            b.Hull(Circle8, cell, z, .217f, .217f, .127f, .569f, f.Plate, f.Edge);
                            b.Hull(Circle8, cell, z, .155f, .155f, .555f, .647f, Joint, f.Stripe);
                        }
                        b.Tube(V(x + s * .275f, .336f, -.497f), V(x + s * .275f, .336f, .497f), .072f, .072f, Joint, 8);
                        break;
                    case Role.Radar:
                        GeuCab(b, f, s * .285f, .714f, .447f, .167f, .201f, .166f);
                        GeuCase(b, f, s * .568f, -.71f, .317f, .15f, .231f, .263f);
                        b.Hull(Chamfer, x, -.069f, .189f, .401f, .224f, .58f, Joint, f.Plate, .183f);
                        b.Panel(x, -.068f, .126f, .241f, .59f, f);
                        b.Tube(V(x, .385f, -.161f), V(s * .891f, .139f, -.407f), .063f, .048f, Steel);
                        b.Hull(Chamfer, s * .891f, -.407f, .128f, .149f, .076f, .203f, Joint, f.Stripe);
                        break;
                    case Role.Jammer:
                        b.Hull(Chamfer, x + s * .108f, -.517f, .238f, .479f, .241f, .613f, f.Plate, f.Edge);
                        b.Panel(x + s * .108f, -.509f, .17f, .336f, .62f, f);
                        b.Post(x, -.719f, .583f, .956f, .046f, Joint);
                        b.Tube(V(x, .929f, -.719f), V(x, 1.417f, -.884f), .019f, .007f, Steel, 5);
                        break;
                }
            }
            if (role == Role.Scout)
            {
                b.Box(0, .068f, .275f, .021f, y + .29f, y + .334f, Joint);
                b.Box(0, .091f, .173f, .009f, y + .299f, y + .324f, Lamp);
            }
        }

        private static void GeuEngineer(Forge b, Branch branch, int tier, float y, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                if (branch == Branch.Land)
                {
                    float x = s * (.532f + .046f * tier);
                    GeuCase(b, f, x, -.708f, y - .026f, .162f, .326f, .16f + .054f * tier);
                    if (tier == 1)
                    {
                        // Compact workshop outriggers flank the tool racks.
                        b.Tube(V(x, y + .054f, -.528f), V(s * .837f, y + .056f, -.599f), .074f, .074f, Joint, 6);
                        b.Post(s * .837f, -.599f, .159f, y + .227f, .065f, Warning);
                        b.Box(s * .837f, -.599f, .109f, .111f, .122f, .173f, Steel);
                        continue;
                    }
                    // A continuous angled cutting edge, with one lift cylinder at each end.
                    b.Box(s * .463f, .939f, .074f, .219f, .213f, .305f, Joint);
                    StriderPiston(b, V(x, y, .55f), V(x, .326f, 1.184f), .043f);
                    b.Hull(Chamfer, s * .416f, 1.141f, .438f, .071f, .079f,
                        y * .893f, f.Plate, Warning, .107f, -s * 12);
                    b.Box(s * .416f, 1.16f, .438f, .077f, .063f, .123f, Steel, -s * 12);
                    if (tier == 3)
                    {
                        // Hydraulic rams support a stowed bridge section.
                        b.Box(x, -.291f, .34f, .091f, .31f, .437f, Joint);
                        b.Hull(Chamfer, x + s * .295f, -.257f, .103f, .401f, .19f, .52f, f.Plate, f.Edge);
                        b.Box(x + s * .295f, -.257f, .104f, .084f, .517f, .527f, Warning);
                        b.Post(x, -.835f, y + .236f, y + .591f, .076f, Steel);
                        b.Hull(Chamfer, x, -.835f, .115f, .131f, y + .529f, y + .703f, Joint, f.Plate);
                        b.Tube(V(x, y + .235f, -.438f), V(x, y + .629f, -.835f), .053f, .044f, Warning, 6);
                        if (s == 1) ServiceTruss(b, V(-x, y + .633f, -.888f), V(x, y + .633f, -.888f), .117f, 9, f);
                    }
                }
                else if (branch == Branch.Air)
                {
                    float x = s * .507f;
                    GeuCase(b, f, x, -.705f, y, .165f, .283f, .165f);
                    if (tier == 1)
                    {
                        b.Tube(V(s * .293f, .34f, -.921f), V(0, .283f, -1.287f), .049f, .049f, Steel, 6);
                        if (s > 0) b.Post(0, -1.287f, .199f, .372f, .059f, Warning);
                    }
                    else if (tier == 2)
                    {
                        // Flight-line hoist folds over the rear deck for travel.
                        b.Box(x, -.761f, .078f, .16f, y + .147f, y + .352f, f.Plate);
                        b.Tube(V(x, y + .287f, -.676f), V(s * .111f, y + .698f, -1.059f), .079f, .058f, Warning, 6);
                        StriderPiston(b, V(x, y + .167f, -.916f), V(s * .242f, y + .548f, -.919f), .043f);
                        if (s > 0)
                        {
                            b.Box(0, -1.059f, .164f, .09f, y + .622f, y + .779f, Joint);
                            b.Post(0, -1.059f, y + .222f, y + .641f, .023f, Steel);
                            b.Box(0, -1.059f, .104f, .066f, y + .181f, y + .281f, Warning);
                        }
                    }
                    else
                    {
                        b.Hull(Chamfer, x, -.776f, .111f, .139f, y + .135f, y + .882f, f.Plate, f.Edge);
                        StriderPiston(b, V(x, y + .121f, -.438f), V(x, y + .715f, -.716f), .057f);
                        if (s < 0) continue;
                        b.Box(0, -.776f, .647f, .102f, y + .777f, y + .929f, Warning);
                        b.Box(0, -.776f, .133f, .131f, y + .685f, y + .971f, Joint);
                        b.Post(0, -.776f, y + .31f, y + .693f, .028f, Steel);
                        b.Box(0, -.776f, .297f, .083f, y + .228f, y + .362f, f.Plate);
                    }
                }
                else
                {
                    float x = .774f * s;
                    GeuCase(b, f, x, -.61f, y, .154f, .314f, .235f);
                    b.Hull(Chamfer, x, .284f, .105f, .299f, y, y + .103f, Joint, f.Plate);
                    if (tier == 1)
                    {
                        b.Box(s * .44f, -.776f, .068f, .391f, y, y + .068f, Joint);
                        b.Post(s * .44f, -1.104f, y + .051f, y + .239f, .063f, Warning);
                        continue;
                    }
                    if (tier == 2)
                    {
                        // Rubber fenders span the broad, low amidships working deck.
                        b.Hull(Chamfer, x + s * .176f, -.064f, .161f, .728f, .416f, .598f, f.Plate, f.Edge);
                        b.Tube(V(x + s * .347f, .467f, -.678f), V(x + s * .347f, .467f, .549f), .091f, .091f, Dark, 8);
                        b.Box(x + s * .242f, -.079f, .041f, .316f, .598f, .608f, Warning);
                    }
                    else
                    {
                        b.Tube(V(x, y + .164f, -.713f), V(x * 1.22f, y + .672f, -1.062f), .087f, .069f, Steel);
                        b.Hull(Chamfer, x * 1.22f, -1.062f, .117f, .091f, y + .595f, y + .758f, f.Plate, Warning);
                        b.Tube(V(x * 1.22f, y + .611f, -1.062f), V(x * 1.22f, y + .303f, -1.062f), .026f, .026f, Warning, 6);
                        b.Box(x * 1.22f, -1.062f, .062f, .044f, y + .249f, y + .356f, Steel);
                    }
                }
            }
        }

        private void GeuFoundry(Design design, Spec d, Finish f)
        {
            bool marine = d.Role == Role.Ark;
            if (d.Id == "0.bastion4") FoundryHoist(design, f);
            var b = design.Hull;
            if (marine)
            {
                // Breakwater travels on the seabed and ashore. Run the belts
                // outboard of the pressure hulls, clear of the stern ramp.
                design.Width = 1.287f;
                design.Length = 1.592f;
                GeuBogies(design, f, 1.103f, .643f, -.683f, .683f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                if (marine)
                {
                    // The outer bows drop away under the landing gun's diagonal traverse.
                    b.Box(s * .936f, -.062f, .205f, .539f, .217f, .441f, Joint);
                    b.Loft(s * 1.103f, Joint, f.Plate, .65f, (-1.302f, .368f, .08f, .042f),
                        (-.862f, .395f, .148f, .091f), (.659f, .442f, .171f, .138f),
                        (1.302f, .365f, .152f, .114f), (1.818f, .407f, .024f, .05f));
                    b.Panel(s * 1.103f, .582f, .092f, .268f, .577f, f);
                    GeuCab(b, f, s * .922f, -.481f, .486f, .147f, .184f, .193f, glazing: .024f);
                    b.Box(s * 1.19f, .065f, .063f, .521f, .446f, .514f, f.Plate);
                    GeuCatwalk(b, s * 1.233f, -.443f, .573f, .514f, ServiceHeight(d));
                    ServiceDecks(design, d, b, f, s, 1.072f, -.736f, -.281f, .512f, 3);
                }
                else
                {
                    b.Hull(Chamfer, s * .858f, -.769f, .227f, .667f, .341f, .682f, f.Plate, f.Edge);
                    GeuCab(b, f, s * .873f, -.452f, .679f, .134f, .195f, .138f, glazing: .024f);
                    GeuCase(b, f, s * .873f, -.912f, .679f, .128f, .192f, .131f);
                    ServiceDecks(design, d, b, f, s, 1.087f, -1.333f, -.288f, .682f, 3);
                    // An open return from the outer gallery to the rear launch station.
                    b.Box(s * .768f, -1.347f, .346f, .018f, .66f, .682f, Steel);
                    int count = Mathf.CeilToInt(.092f * ScaleOf(d) / .019f);
                    for (int i = 0; i < count; ++i)
                        b.Box(s * (.332f + .09f * (i + .5f) / count), -1.347f, .045f / count, .02f,
                            .572f, .59f + .092f * (i + 1) / count, i % 5 == 0 ? Warning : Joint);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float x = s * .89f + i * .076f;
                        b.Box(x, -1.218f, .061f, .074f, .668f, 1.156f, Joint);
                        b.Box(x, -1.218f, .067f, .081f, 1.108f, 1.136f, f.Stripe);
                        b.Box(x, -1.218f, .045f, .059f, 1.151f, 1.161f, Dark);
                    }
                }
            }
        }
    }
}
