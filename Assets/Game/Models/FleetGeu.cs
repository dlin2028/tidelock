using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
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
                if (d.Role == Role.Engineer) GeuEngineer(b, tier, frame.Deck, f);
                else if (d.Role == Role.Shield && d.Capacity > 0) GeuRecovery(b, frame.Deck, f);
                else GeuVehicle(b, d.Role, tier, frame, f);
            }
        }

        private static void GeuRecovery(Forge b, float y, Finish f)
        {
            // Offset driving cab and a lower engine cowl on its right.
            const float cab = -.137f;
            b.Shell(cab, f.Plate, f.Plate, .31f, (y - .053f, .533f, .303f, .405f),
                (y + .065f, .557f, .335f, .416f), (y + .143f, .493f, .324f, .338f));
            b.Shell(cab, Glass, Glass, .31f, (y + .139f, .493f, .319f, .336f),
                (y + .269f, .445f, .288f, .267f));
            b.Shell(cab, f.Plate, f.Plate, .31f, (y + .264f, .445f, .303f, .285f),
                (y + .285f, .445f, .306f, .282f), (y + .311f, .438f, .252f, .236f));
            b.Tube(V(cab, y + .128f, .839f), V(cab, y + .28f, .701f), .013f, .012f, f.Plate, 6);
            b.Loft(.322f, Joint, f.Plate, .34f, (.076f, y + .063f, .118f, .086f),
                (.176f, y + .092f, .134f, .114f), (.583f, y + .092f, .139f, .114f),
                (.931f, y + .034f, .124f, .058f));
            b.Loft(0, Joint, Steel, .39f, (.943f, y - .08f, .585f, .062f),
                (1.048f, y - .094f, .614f, .089f), (1.116f, y - .082f, .523f, .057f));

            // Split winch drum and a pair of hydraulic booms carrying the sheaves.
            float drum = y + .17f, head = y + .697f;
            b.Tube(V(-.373f, drum, -.184f), V(.373f, drum, -.184f), .086f, .086f, Joint, 12);
            b.Tube(V(-.362f, head, -1.17f), V(.362f, head, -1.17f), .038f, .038f, Steel, 10, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(cab + s * .274f, y + .13f, .791f), V(cab + s * .243f, y + .279f, .682f),
                    .022f, .019f, f.Plate, 6);
                b.Loft(s * .508f, Joint, f.Plate, .34f, (.086f, y - .031f, .111f, .046f),
                    (.318f, y - .008f, .133f, .063f), (.832f, y - .008f, .133f, .063f),
                    (1.048f, y - .047f, .101f, .045f));
                b.Loft(s * .509f, f.Plate, f.Plate, .34f, (-1.066f, y - .013f, .105f, .056f),
                    (-.907f, y + .024f, .142f, .09f), (-.219f, y + .024f, .142f, .09f),
                    (-.032f, y, .12f, .064f));
                float x = s * .36f;
                b.Shell(x, f.Plate, Steel, .36f, (y - .047f, -.215f, .103f, .243f),
                    (drum, -.177f, .077f, .158f), (drum + .118f, -.195f, .061f, .086f));
                b.Tube(V(s * .073f, drum, -.184f), V(s * .285f, drum, -.184f), .13f, .13f, Steel, 12);
                Vector3 pivot = V(x, drum + .067f, -.195f), end = V(s * .316f, head, -1.17f);
                b.Tube(pivot, Vector3.Lerp(pivot, end, .59f), .089f, .073f, f.Plate, 8, Joint);
                b.Tube(Vector3.Lerp(pivot, end, .58f), end, .056f, .047f, Steel, 8);
                StriderPiston(b, V(x, y + .008f, -.922f), Vector3.Lerp(pivot, end, .53f), .052f);
                b.Tube(V(s * .164f, head, -1.17f), V(s * .277f, head, -1.17f), .084f, .084f, Joint, 12);
                b.Tube(V(s * .221f, drum + .116f, -.126f), V(s * .221f, head + .075f, -1.132f),
                    .012f, .012f, Steel, 6);
            }
        }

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

        private static void GeuTorso(Forge b, Finish f)
        {
            // The armored cab sits down between the shoulder bearings, clear of the aft scanner.
            b.Shell(0, Joint, f.Plate, .66f,
                (1.827f, .236f, .219f, .202f), (1.932f, .25f, .336f, .327f),
                (2.021f, .254f, .407f, .386f), (2.143f, .236f, .369f, .339f));
            b.Shell(0, f.Plate, f.Edge, .56f,
                (2.127f, .24f, .372f, .351f), (2.16f, .236f, .364f, .34f));
            b.Shell(0, Glass, Glass, .56f,
                (2.158f, .232f, .345f, .328f), (2.306f, .19f, .296f, .286f));
            b.Shell(0, f.Plate, f.Plate.Shade(1.09f), .61f,
                (2.297f, .199f, .319f, .314f), (2.33f, .191f, .321f, .313f),
                (2.384f, .167f, .285f, .274f), (2.408f, .146f, .236f, .223f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .144f, 2.15f, .555f), V(s * .124f, 2.31f, .47f),
                    .012f, .009f, Joint, 6);
                b.Tube(V(s * .303f, 2.143f, .52f), V(s * .258f, 2.308f, .437f),
                    .027f, .022f, f.Plate, 8);
                b.Shell(s * .294f, f.Plate, f.Plate, .58f,
                    (2.104f, .077f, .095f, .199f), (2.198f, .078f, .07f, .176f),
                    (2.334f, .081f, .033f, .136f));
            }
        }

        private static void GeuShoulder(Forge b, Finish f, float x, int side)
        {
            b.Loft(x, f.Plate.Shade(.83f), f.Plate, .67f,
                (-.479f, 2.028f, .097f, .066f), (-.3f, 2.106f, .181f, .152f),
                (-.225f, 2.122f, .203f, .159f), (-.064f, 2.122f, .217f, .159f),
                (.173f, 2.067f, .177f, .126f), (.323f, 2.006f, .112f, .064f));
            b.Hull(Chamfer, x, -.142f, .089f, .079f, 2.265f, 2.285f, Joint, Dark);
            for (int i = -2; i <= 2; i++)
                b.Box(x, -.142f + i * .028f, .073f, .007f, 2.283f, 2.293f, Steel);

            // Leave the centerline open for the rotating beacon between the two exhausts.
            float duct = side * .354f;
            b.Shell(duct, Joint, f.Plate, .68f,
                (1.621f, -.33f, .074f, .108f), (1.87f, -.357f, .134f, .164f),
                (2.079f, -.381f, .149f, .184f), (2.228f, -.433f, .124f, .144f),
                (2.316f, -.498f, .09f, .101f));
            var heel = V(duct, 2.25f, -.464f);
            var axis = V(0, .84f, -.54f);
            b.Tube(heel, heel + axis * .164f, .083f, .069f, Steel, 12, Dark);
            b.Tube(heel + axis * .139f, heel + axis * .173f, .077f, .075f, Joint, 12, Dark);
            b.Tube(heel + axis * .169f, heel + axis * .176f, .056f, .056f, Joint, 12, f.Carbon);
        }

        private void GeuTurret(Forge b, int tier, bool siege, float size, Finish f)
        {
            float top = size * (siege ? .734f : .501f);
            if (siege)
            {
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

        private static void GeuEngineer(Forge b, int tier, float y, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (.532f + .046f * tier);
                if (tier == 1)
                {
                    float locker = s * .511f;
                    b.Loft(locker, f.Plate.Shade(.82f), f.Plate, .48f,
                        (-1.035f, y + .029f, .12f, .046f), (-.866f, y + .071f, .151f, .094f),
                        (-.583f, y + .071f, .151f, .094f), (-.395f, y + .034f, .119f, .053f));
                    b.Box(locker, -.714f, .092f, .017f, y + .154f, y + .17f, f.Stripe);

                    // The jack retracts behind the folding pontoon.
                    float jack = s * .783f;
                    const float stern = -.951f;
                    b.Tube(V(locker, y + .061f, -.866f), V(jack, y + .014f, stern), .092f, .057f, Joint);
                    b.Tube(V(jack, .295f, stern), V(jack, y + .098f, stern), .047f, .061f, f.Plate, 10, Steel);
                    b.Post(jack, stern, .271f, .315f, .055f, Warning);
                    b.Post(jack, stern, .191f, .28f, .031f, Piston);
                    b.Shell(jack, Joint, Steel, .7f, (.145f, stern, .091f, .071f),
                        (.169f, stern, .091f, .071f), (.209f, stern, .044f, .034f));
                    continue;
                }
                if (tier == 2)
                {
                    float cover = s * .507f;
                    b.Loft(cover, f.Plate.Shade(.84f), f.Plate, .44f,
                        (-1.044f, y + .044f, .108f, .058f), (-.919f, y + .086f, .147f, .109f),
                        (-.681f, y + .086f, .147f, .109f), (-.498f, y + .061f, .148f, .084f),
                        (-.388f, y + .022f, .113f, .043f));
                    b.Box(cover, -.86f, .108f, .021f, y + .178f, y + .199f, f.Stripe);

                    // A rolled moldboard with swept wings and a replaceable cutting edge.
                    var profile = new (float height, float depth)[]
                    {
                        (.046f, 1.276f), (.127f, 1.198f), (.211f, 1.147f), (.308f, 1.123f),
                        (.404f, 1.133f), (.485f, 1.158f), (.53f, 1.184f)
                    };
                    for (int wing = 0; wing <= 1; wing++)
                    {
                        float inner = wing == 0 ? 0 : .54f, outer = wing == 0 ? .54f : .847f;
                        Vector3 Blade(float span, int row)
                        {
                            var p = profile[row];
                            return V(s * span, p.height, p.depth + Mathf.Max(0, span - .54f) * .35f);
                        }
                        Vector3 back = Vector3.back * .034f;
                        for (int i = 1; i < profile.Length; i++)
                        {
                            Vector3 a = Blade(inner, i - 1), c = Blade(outer, i - 1);
                            Vector3 u = Blade(inner, i), v = Blade(outer, i);
                            b.Quad(a, c, v, u, i == 1 ? Steel : f.Plate, Vector3.forward);
                            b.Quad(a + back, c + back, v + back, u + back, Joint, Vector3.back);
                            if (wing == 1) b.Quad(c, c + back, v + back, v, Steel, Vector3.right * s);
                            if (i == 1) b.Quad(a, c, c + back, a + back, Piston, Vector3.down);
                            if (i == profile.Length - 1) b.Quad(u, v, v + back, u + back, f.Edge, Vector3.up);
                        }
                    }

                    b.Loft(s * .299f, Joint, f.Plate, .35f, (.815f, .286f, .046f, .053f),
                        (1.043f, .237f, .058f, .043f), (1.119f, .235f, .041f, .066f));
                    Vector3 basePin = V(x, y + .071f, .742f), liftPin = V(x, .387f, 1.086f);
                    b.Shell(x, Joint, f.Plate, .38f, (y - .029f, .739f, .061f, .101f),
                        (y + .095f, .742f, .05f, .039f));
                    b.Shell(x, Joint, f.Plate, .38f, (.219f, 1.128f, .052f, .029f),
                        (.385f, 1.106f, .051f, .055f), (.462f, 1.14f, .035f, .018f));
                    Vector3 pin = Vector3.right * .066f;
                    b.Tube(basePin - pin, basePin + pin, .041f, .041f, Steel, 10, Joint);
                    b.Tube(liftPin - pin, liftPin + pin, .036f, .036f, Steel, 10, Joint);
                    StriderPiston(b, basePin, liftPin, .033f);
                    continue;
                }
                b.Loft(s * .55f, Joint, f.Plate, .41f, (-1.037f, y + .067f, .091f, .082f),
                    (-.917f, y + .127f, .127f, .141f), (-.487f, y + .129f, .128f, .153f),
                    (-.347f, y + .062f, .094f, .071f));
                b.Box(s * .463f, .939f, .074f, .219f, .213f, .305f, Joint);
                StriderPiston(b, V(x, y, .55f), V(x, .326f, 1.184f), .043f);
                b.Hull(Chamfer, s * .416f, 1.141f, .438f, .071f, .079f,
                    y * .893f, f.Plate, Warning, .107f, -s * 12);
                b.Box(s * .416f, 1.16f, .438f, .077f, .063f, .123f, Steel, -s * 12);
                if (tier == 3)
                {
                    // Stow the jacks aft of the swinging pontoons.
                    float jack = s * .832f;
                    const float stern = -1.092f;
                    b.Loft(s * .439f, Joint, f.Plate, .27f,
                        (-1.155f, .413f, .371f, .056f), (stern, .417f, .408f, .085f),
                        (-.978f, .421f, .289f, .092f));
                    b.Tube(V(jack, .27f, stern), V(jack, .594f, stern), .07f, .062f, f.Plate, 10, Steel);
                    b.Post(jack, stern, .17f, .279f, .043f, Piston);
                    b.Hull(Circle8, jack, stern, .123f, .096f, .136f, .192f, Joint, Steel);

                    float pier = s * .59f, axle = y + .458f;
                    b.Shell(pier, f.Plate, f.Edge, .4f, (y + .238f, -.826f, .094f, .184f),
                        (axle - .062f, -.854f, .068f, .111f), (axle + .039f, -.856f, .058f, .056f));
                    StriderPiston(b, V(pier, y + .269f, -.456f), V(pier, axle, -.856f), .041f);
                    if (s == 1)
                        b.Tube(V(-.691f, axle, -.856f), V(.691f, axle, -.856f), .062f, .062f, Steel, 12, Joint);

                    float lane = s * .316f;
                    for (int edge = -1; edge <= 1; edge += 2)
                    {
                        float rail = lane + edge * .132f;
                        ServiceTruss(b, V(rail, axle, -1.041f), V(rail, axle, -.515f), .119f, 6, f);
                    }
                    b.Loft(lane, f.Plate, f.Edge, .22f,
                        (-1.196f, axle + .043f, .111f, .017f), (-1.041f, axle + .133f, .171f, .035f),
                        (-.515f, axle + .133f, .171f, .035f), (-.374f, axle + .043f, .111f, .017f));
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
                design.Width = 1.287f;
                design.Length = 1.592f;
                GeuBogies(design, f, 1.103f, .643f, -.683f, .683f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                if (marine)
                {
                    float chine = s * 1.103f;
                    b.Loft(s * .936f, Joint, Steel, .49f, (-.954f, .374f, .116f, .044f),
                        (-.582f, .349f, .183f, .109f), (.482f, .351f, .213f, .104f),
                        (1.032f, .387f, .124f, .066f), (1.339f, .416f, .074f, .041f));
                    b.Loft(chine, Joint, f.Plate, .53f,
                        (-1.356f, .351f, .119f, .046f), (-1.19f, .377f, .17f, .095f),
                        (-.723f, .403f, .181f, .109f), (.102f, .414f, .182f, .098f),
                        (.344f, .424f, .181f, .111f), (.854f, .416f, .178f, .119f),
                        (1.299f, .397f, .168f, .117f), (1.532f, .426f, .119f, .104f),
                        (1.697f, .509f, .045f, .046f));
                    b.Panel(chine, .598f, .087f, .225f, .537f, f);
                    b.Loft(s * 1.211f, Steel, f.Plate, .38f, (-.749f, .46f, .057f, .031f),
                        (-.568f, .486f, .072f, .031f), (.597f, .486f, .072f, .031f),
                        (.906f, .481f, .056f, .029f));
                    GeuCatwalk(b, s * 1.257f, -.566f, .593f, .517f, ServiceHeight(d));

                    float cabin = s * .924f;
                    b.Shell(cabin, f.Plate, Steel, .48f, (.427f, -.402f, .186f, .404f),
                        (.528f, -.419f, .16f, .348f), (.66f, -.467f, .143f, .215f),
                        (.685f, -.467f, .126f, .174f));
                    b.Shell(cabin, Glass, Glass, .49f, (.683f, -.467f, .122f, .171f),
                        (.711f, -.46f, .131f, .18f));
                    b.Shell(cabin, Joint, f.Plate, .47f, (.71f, -.461f, .141f, .189f),
                        (.72f, -.461f, .14f, .188f), (.734f, -.473f, .107f, .134f));
                    for (int pane = -2; pane <= 2; pane++)
                    {
                        float x = cabin + pane * .033f;
                        b.Tube(V(x, .681f, -.296f), V(x, .713f, -.281f), .003f, .003f, Steel, 5);
                    }
                    ServiceDecks(design, d, b, f, s, 1.072f, -.736f, -.281f, .512f, 3);
                }
                else
                {
                    float x = s * .858f;
                    b.Loft(x, f.Plate.Shade(.83f), f.Plate, .46f,
                        (-1.443f, .439f, .137f, .068f), (-1.321f, .512f, .218f, .16f),
                        (-1.067f, .516f, .236f, .156f), (-.371f, .526f, .234f, .146f),
                        (-.209f, .494f, .199f, .114f), (-.051f, .418f, .095f, .047f));
                    b.Hull(Chamfer, x, -.809f, .232f, .547f, .641f, .682f, Steel, f.Plate);
                    b.Loft(x, f.Plate, f.Edge, .51f,
                        (-.602f, .704f, .127f, .031f), (-.53f, .722f, .153f, .053f),
                        (-.403f, .721f, .147f, .054f), (-.254f, .66f, .109f, .041f));
                    b.Shell(x, Glass, Glass, .52f, (.761f, -.454f, .127f, .11f),
                        (.795f, -.467f, .11f, .079f));
                    b.Shell(x, f.Edge, f.Plate, .47f, (.793f, -.467f, .121f, .088f),
                        (.805f, -.475f, .102f, .074f));
                    b.Tube(V(x, .761f, -.343f), V(x, .796f, -.388f), .006f, .005f, Steel, 5);
                    b.Loft(x, Steel, Joint, .48f, (-1.021f, .69f, .133f, .03f),
                        (-.852f, .714f, .142f, .049f), (-.734f, .69f, .124f, .027f));
                    CoolingSlots(b, V(x, .722f, -1.012f), V(x, .764f, -.852f),
                        Vector3.right * .094f, Vector3.right * .101f, Vector3.up * .009f);
                    ServiceDecks(design, d, b, f, s, 1.087f, -1.333f, -.288f, .682f, 3);
                    b.Box(s * .768f, -1.347f, .346f, .018f, .66f, .682f, Steel);
                    int count = Mathf.CeilToInt(.092f * ScaleOf(d) / .019f);
                    for (int i = 0; i < count; ++i)
                        b.Box(s * (.332f + .09f * (i + .5f) / count), -1.347f, .045f / count, .02f,
                            .572f, .59f + .092f * (i + 1) / count, i % 5 == 0 ? Warning : Joint);
                }
            }
        }
    }
}
