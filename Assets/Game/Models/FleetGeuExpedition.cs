using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuRotor(Design design, Finish f, float z, float height, float radius, int direction,
            int blades, bool tail = false, bool upper = false)
        {
            Vector3 axis = tail ? Vector3.right : Vector3.up;
            Vector3 hub = V(tail ? .097f : 0, height, z);
            float size = tail ? .31f : 1;
            if (tail)
                design.Hull.Tube(V(0, height, z), hub, .043f, .024f, Joint, 8);
            else
            {
                if (!upper)
                    design.Hull.Shell(0, f.Plate, Joint, .45f, (.039f, z, .175f, .26f),
                        (height - .16f, z, .119f, .198f), (height - .096f, z, .085f, .094f));
                design.Hull.Post(0, z, height - .111f, height, .044f, Steel);
            }
            var rotor = new Forge();
            rotor.Tube(-axis * (.031f * size), axis * (.034f * size), .096f * size, .081f * size, Joint, 10, f.Edge);
            for (int i = 0; i < blades; i++)
            {
                Vector3 span = Quaternion.AngleAxis((i + direction * .5f) * 360 / blades, axis) * Vector3.forward;
                Vector3 chord = Vector3.Cross(axis, span) * (direction == 0 ? size : -size);
                rotor.Tube(span * (.067f * size), span * (.173f * size), .027f * size, .021f * size, Steel, 6);
                void Blade(float from, float to, float width, float endWidth, Alloy material)
                {
                    Vector3 Point(float u, float w) => span * (radius * u) + chord * (w - u * u * .047f)
                        + axis * (size * (u * .017f + w * .18f));
                    Vector3 a = Point(from, -width), b = Point(to, -endWidth);
                    Vector3 c = Point(to, endWidth), d = Point(from, width);
                    rotor.Quad(a, b, c, d, material, axis);
                    rotor.Quad(a, b, c, d, material, -axis);
                }
                Blade(.145f * size / radius, .929f, .036f * size, .027f * size, Dark);
                Blade(.929f, 1, .027f * size, .022f * size, Warning);
            }
            Articulate(design, rotor, hub, Motion.Rotor, direction, axis);
        }

        private void GeuAirGroup(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            bool lift = d.Role == Role.Transport;
            bool chopper = d.Role == Role.Gunship;
            bool tanker = d.Id == "0.airscout3";
            design.Length = 1.33f;
            if (lift || chopper)
            {
                if (tier == 4)
                {
                    design.Width = 1.447f;
                    design.Length = 1.593f;
                    b.Loft(0, f.Plate.Shade(.79f), f.Plate, .82f,
                        (-1.419f, .113f, .203f, .046f), (-1.31f, .099f, .271f, .087f),
                        (-1.081f, .045f, .341f, .164f), (-.803f, -.009f, .366f, .221f),
                        (-.517f, -.012f, .37f, .234f), (.524f, -.012f, .37f, .234f),
                        (.862f, -.008f, .354f, .218f), (1.093f, -.013f, .313f, .176f),
                        (1.291f, -.031f, .246f, .129f), (1.467f, -.044f, .168f, .086f),
                        (1.568f, -.049f, .092f, .051f), (1.601f, -.051f, .033f, .022f));
                    FlightCabin(b, d.Role, tier, .266f, .236f, 1.601f, f);
                    GeuAircraft(b, d.Role, tier, f);
                    for (int j = -1; j <= 1; j++)
                    {
                        float z = j * .791f;
                        float span = j == 0 ? 1.127f : .905f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            // Carry the spar into the fixed duct, clear of the rotating blades.
                            float tip = s * (span - .286f);
                            float root = z - j * .093f;
                            Airfoil(b, V(s * .249f, .032f, root + .26f), V(tip, .021f, z + .107f),
                                V(tip, .021f, z - .115f), V(s * .249f, .032f, root - .274f),
                                .112f, .057f, f, false);
                            LiftFan(design, span * s, z, .32f, 0, f);
                        }
                    }
                    return;
                }
                float w = chopper ? .171f : tier == 1 ? .224f : .303f;
                float h = chopper ? .13f : .185f;
                float bow = chopper ? 1.28f : 1.349f;
                FlightBody(b, w, h, bow, true, 0, f);
                if (tier != 1) FlightCabin(b, d.Role, tier, Mathf.Min(w, .204f), h, bow, f);
                design.Skids = true;
                bool tandem = lift && tier == 2;
                if (tandem)
                {
                    design.Width = 1.086f;
                    b.Loft(0, f.Plate.Shade(.82f), f.Plate, .81f,
                        (-1.298f, .114f, .16f, .042f), (-1.243f, .099f, .224f, .089f),
                        (-.945f, .016f, .289f, .206f), (-.73f, -.005f, .314f, .224f),
                        (.513f, -.005f, .314f, .224f), (.738f, -.009f, .298f, .192f),
                        (.921f, -.023f, .27f, .154f), (1.137f, -.033f, .207f, .11f),
                        (1.29f, -.054f, .121f, .06f));

                    // The inclined ramp closes against the rising underside of the tail.
                    b.Loft(0, Joint, f.Plate, .41f, (-1.266f, .049f, .146f, .056f),
                        (-1.233f, .039f, .177f, .067f), (-.941f, -.161f, .202f, .059f),
                        (-.886f, -.176f, .172f, .042f));
                    b.Shell(0, f.Plate.Shade(.88f), f.Plate, .78f,
                        (.105f, -.809f, .235f, .439f), (.228f, -.853f, .19f, .357f),
                        (.348f, -.884f, .134f, .241f), (.412f, -.866f, .096f, .138f));
                    b.Loft(0, f.Plate, f.Plate, .85f,
                        (-.694f, .207f, .119f, .091f), (-.421f, .212f, .084f, .045f),
                        (.349f, .212f, .084f, .045f), (.622f, .195f, .129f, .077f));
                    GeuRotor(design, f, .637f, .408f, design.Width, 0, 3);
                    GeuRotor(design, f, -.855f, .519f, design.Width, 1, 3);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Loft(s * .267f, f.Plate.Shade(.8f), f.Plate, .76f,
                            (-.65f, .128f, .044f, .038f), (-.518f, .13f, .082f, .068f),
                            (.082f, .13f, .082f, .068f), (.246f, .123f, .026f, .032f));
                        for (int j = 0; j < d.Capacity; j++)
                        {
                            float z = .495f - j * 1.22f / Mathf.Max(1, d.Capacity - 1);
                            b.Tube(V(s * .302f, .019f, z), V(s * .32f, .019f, z),
                                .042f, .032f, Joint, 10, Glass);
                        }
                    }
                }
                else
                {
                    design.Width = 1.313f;
                    GeuRotor(design, f, .089f, .341f, design.Width, 0, chopper ? 3 : 4);
                    b.Loft(0, Joint, f.Plate, .47f, (-1.583f, .174f, .038f, .036f),
                        (-1.141f, .139f, .075f, .081f), (-.439f, .029f, .159f, .111f));
                    b.Shell(0, f.Plate, f.Stripe, .3f, (.115f, -1.343f, .038f, .179f),
                        (.487f, -1.532f, .017f, .084f));
                    b.Hull(Chamfer, 0, -1.12f, .393f, .092f, .138f, .183f, Joint, f.Plate);
                    if (chopper)
                    {
                        GeuRotor(design, f, .089f, .447f, design.Width, 1, 3, upper: true);
                        GeuAircraft(b, d.Role, tier, f);
                        GeuMount(design, d, f, 0, V(0, -.111f, 1.07f), .139f, .362f, true);
                    }
                    else
                    {
                        GeuRotor(design, f, -1.494f, .362f, .219f, 1, 4, tail: true);
                        b.Loft(0, f.Plate.Shade(.78f), f.Plate, .87f,
                            (-.824f, .019f, .124f, .095f), (-.523f, -.019f, .217f, .176f),
                            (-.147f, -.014f, .25f, .223f), (.298f, -.012f, .248f, .224f),
                            (.67f, -.009f, .226f, .214f), (.939f, -.017f, .201f, .157f),
                            (1.161f, -.053f, .152f, .094f), (1.328f, -.056f, .056f, .034f));
                        b.Loft(0, Glass.Shade(.7f), Glass, .86f,
                            (.64f, .092f, .147f, .092f), (.762f, .089f, .193f, .128f),
                            (.968f, .076f, .179f, .121f), (1.127f, .048f, .145f, .094f),
                            (1.238f, .018f, .092f, .043f), (1.27f, .008f, .054f, .019f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            // Longitudinal rails support the sliding cargo sling below the cabin floor.
                            b.Loft(side * .091f, Joint, Steel, .65f,
                                (-.611f, -.158f, .014f, .017f), (-.383f, -.206f, .039f, .044f),
                                (-.11f, -.222f, .04f, .043f), (.344f, -.218f, .04f, .042f),
                                (.611f, -.184f, .016f, .026f));
                        }
                    }
                }
                const float skidY = -.32f + .019f;
                for (int s = -1; s <= 1; s += 2)
                {
                    FlightPod(b, s * (w + .038f), tandem ? .147f : .062f, -.651f, .083f, .826f, 0, f);
                    for (int end = -1; end <= 1; end += 2)
                        b.Tube(V(s * w * .56f, -.058f, end * .426f), V(s * w, skidY, end * .459f), .022f, .018f, Steel, 6);
                    b.Tube(V(s * w, skidY, -.613f), V(s * w, skidY, .701f), .019f, .019f, Joint, 8);
                    b.Tube(V(s * w, skidY, .698f), V(s * w, -.223f, .797f), .019f, .012f, Joint, 6, Steel);
                }
                return;
            }

            bool fighter = d.Role == Role.Fighter, wing = d.Id == "0.bomber3";
            float beam = tanker ? .196f : wing ? .298f : d.Role == Role.Scout ? .091f : fighter ? .147f : .161f;
            float nose = tanker ? 1.607f : fighter ? 1.538f : wing ? 1.139f : 1.386f;
            float height = tanker ? .18f : d.Role == Role.Scout ? .084f : fighter ? .098f : .121f;
            design.Length = (nose + (tanker ? 1.713f : 1.14f)) * .5f;
            FlightBody(b, beam, height, nose, false, 0, f);
            if (!wing)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 seat = V(s * beam * .41f, -.027f, nose * .79f);
                    Vector3 bend = seat + V(s * .031f, -.007f, .038f);
                    b.Tube(seat, bend, .011f, .007f, f.Edge, 6);
                    b.Tube(bend, bend + Vector3.forward * .123f, .006f, .003f, Piston, 5);
                }
                b.Shell(0, f.Plate, Joint, .36f, (height, .115f, .009f, .051f),
                    (height * 1.44f + .075f, .051f, .005f, .019f));
                if (d.Role != Role.Radar)
                    b.Shell(0, Joint, f.Plate, .4f, (height, -.251f, .009f, .039f),
                        (height * 1.39f + .044f, -.295f, .005f, .018f));
            }
            FlightCabin(b, tanker ? Role.Transport : d.Role, tier, Mathf.Min(.157f, beam), height, nose, f);
            GeuWing(design, d.Role, tier, beam, nose, f, tanker);
            if (!tanker) GeuAircraft(b, d.Role, tier, f);
            if (tanker)
            {
                b.Loft(0, f.Plate.Shade(.83f), f.Plate, .96f,
                    (.805f, -.017f, .168f, .17f), (1.037f, -.008f, .146f, .145f),
                    (1.207f, -.015f, .129f, .124f), (1.349f, -.036f, .113f, .1f),
                    (1.509f, -.043f, .083f, .073f), (1.594f, -.047f, .036f, .031f),
                    (1.611f, -.048f, .008f, .007f));

                // The magnetic anomaly detector extends aft of the fin, clear of the engines.
                b.Loft(0, f.Plate.Shade(.81f), f.Plate, 1,
                    (-1.713f, .054f, .009f, .009f), (-1.676f, .054f, .021f, .021f),
                    (-1.299f, .053f, .023f, .023f), (-1.104f, .046f, .046f, .047f),
                    (-.906f, .032f, .111f, .107f), (-.641f, .015f, .152f, .14f));
                b.Shell(0, f.Plate, f.Edge, .92f,
                    (.054f, -.822f, .046f, .354f), (.151f, -.898f, .038f, .286f),
                    (.211f, -.995f, .032f, .205f), (.51f, -1.163f, .019f, .127f),
                    (.534f, -1.182f, .012f, .103f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Airfoil(b, V(0, .492f, -.991f), V(s * .686f, .54f, -1.265f),
                        V(s * .686f, .54f, -1.368f), V(0, .492f, -1.32f), .024f, .009f, f, false);

                    b.Loft(s * .308f, Joint, f.Plate, .94f,
                        (-.462f, -.001f, .014f, .012f), (-.341f, -.022f, .052f, .051f),
                        (-.148f, -.024f, .056f, .063f), (.061f, -.011f, .023f, .018f));
                    float x = s * .674f;
                    Vector3 Axis(float z) => V(x, -.164f, z);
                    b.Shell(x, f.Plate, f.Plate, .84f,
                        (-.097f, .178f, .046f, .192f), (-.053f, .133f, .033f, .181f),
                        (.033f, .029f, .023f, .157f));
                    b.Loft(x, f.Plate.Shade(.83f), f.Plate, 1,
                        (-.098f, -.164f, .074f, .081f), (.064f, -.164f, .102f, .114f),
                        (.204f, -.164f, .119f, .133f), (.382f, -.164f, .12f, .134f),
                        (.474f, -.164f, .111f, .124f));
                    b.Tube(Axis(.47f), Axis(.49f), .117f, .111f, Steel, 16, Joint);
                    b.Tube(Axis(.489f), Axis(.492f), .099f, .097f, Joint, 16, Dark);
                    b.Tube(Axis(.491f), Axis(.508f), .026f, .01f, Steel, 10);
                    b.Tube(Axis(-.076f), Axis(-.197f), .072f, .051f, Joint, 12, Dark);
                    b.Exhaust(Axis(-.197f), .051f);
                }
            }
            for (int slot = 0; slot < d.Guns.Length; slot++)
            {
                if (fighter && d.Guns[slot].Kind == ShotKind.Bolt)
                {
                    b.Loft(0, f.Plate, Joint, .61f, (nose - .215f, -.052f, .079f, .064f),
                        (nose - .071f, -.053f, .064f, .061f), (nose + .012f, -.068f, .035f, .038f));
                    GeuMount(design, d, f, slot, V(0, -.102f, nose), .11f, .322f, true);
                    continue;
                }
                int count = d.Guns[slot].Barrels;
                var tips = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float x = (i - (count - 1) * .5f) * (fighter ? .321f : .153f);
                    float z = fighter ? .338f : .062f;
                    float y = fighter ? -.139f : -.198f;
                    b.Box(x, z, .018f, .131f, y, .012f, Joint);
                    if (fighter)
                    {
                        tips[i] = V(x, y, z + .231f);
                        b.Tube(V(x, y, z - .167f), tips[i], .021f, .017f, Steel, 8, Dark);
                    }
                    else
                    {
                        b.Hull(Chamfer, x, z, .068f, .241f, y, y + .077f, Joint, Steel);
                        tips[i] = V(x, y - .009f, z);
                        b.Tube(V(x, y + .012f, z), tips[i], .059f, .054f, Steel, 10, Dark);
                    }
                }
                Socket(design, slot, tips, fighter ? Vector3.forward : Vector3.down);
            }
        }

        private static void GeuKeel(Forge b, Finish f, float x, float rear, float bow, float w, bool ramp = false)
        {
            float l = bow - rear;
            // A landing ramp needs the full transom. Other sterns taper into the waterjet.
            float transom = w * (ramp ? .922f : .616f);
            float quarter = w * (ramp ? .987f : .821f);
            float shoulder = w * (ramp ? .89f : .966f);
            b.Loft(x, f.Plate.Shade(.66f), f.Plate, .51f,
                (rear, .019f, transom, .118f), (rear + l * .049f, -.008f, quarter, .145f),
                (rear + l * .148f, -.036f, w, .174f), (rear + l * .64f, -.044f, w, .182f),
                (rear + l * .757f, -.049f, shoulder, .187f), (rear + l * .855f, -.039f, w * .712f, .179f),
                (rear + l * .929f, -.016f, w * .369f, .161f), (rear + l * .981f, .049f, w * .122f, .104f),
                (bow, .133f, w * .026f, .041f));
            b.Loft(x, f.Edge, f.Plate, .33f,
                (rear, .137f, transom, .027f), (rear + l * .049f, .137f, quarter, .027f),
                (rear + l * .148f, .137f, w, .027f), (rear + l * .64f, .137f, w, .027f),
                (rear + l * .757f, .137f, shoulder, .027f), (rear + l * .855f, .137f, w * .74f, .027f),
                (rear + l * .929f, .141f, w * .398f, .027f), (bow, .166f, w * .033f, .025f));
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = x + s * w;
                b.Box(edge - s * .009f, rear + l * .395f, .012f, l * .247f, .039f, .054f, Joint);
                b.Box(edge - s * .006f, rear + l * .62f, .011f, .037f, .036f, .068f, f.Stripe);
                b.Box(x + s * w * .86f, rear + l * .386f, .006f, l * .28f, .158f, .17f, f.Edge);
                for (int i = 0; i < 4; i++)
                    b.Box(edge, rear + l * .216f, .005f, i % 2 == 0 ? .024f : .013f,
                        .021f + i * .023f, .028f + i * .023f, f.Badge);
            }
            b.Tube(V(x, -.026f, rear + .06f), V(x, -.026f, rear - .072f), w * .45f, w * .37f, Steel, 12, Joint);
            b.Tube(V(x, -.026f, rear - .07f), V(x, -.026f, rear - .08f), w * .297f, w * .29f, Joint, 12, Dark);
            b.Chevrons(x, rear + l * .831f, .168f, w * .267f, f.Badge);
        }

        private void ListeningPostBridge(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            // The forward windows lean out over the sloping survey cabin.
            Deckhouse(b, f.Plate, Steel, (.186f, .304f, .248f, .495f),
                (.318f, .262f, .193f, .386f));
            b.Shell(0, Joint, f.Plate, .4f, (.314f, .262f, .198f, .393f),
                (.325f, .262f, .211f, .407f), (.333f, .262f, .204f, .398f));
            Deckhouse(b, f.Plate, Steel, (.33f, .398f, .196f, .245f),
                (.377f, .413f, .163f, .18f));
            Deckhouse(b, Glass, Joint, (.377f, .413f, .163f, .18f),
                (.432f, .434f, .181f, .198f));
            b.Shell(0, f.Edge, f.Plate, .395f, (.43f, .434f, .188f, .206f),
                (.44f, .437f, .198f, .214f), (.456f, .414f, .143f, .149f));
            for (int i = -2; i <= 2; i++)
                b.Tube(V(i * .063f, .376f, .593f), V(i * .071f, .434f, .632f), .004f, .004f, f.Edge, 5);

            float rail = ServiceHeight(d, design.Profile.y);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(s * .163f, .376f, .413f + i * .124f),
                        V(s * .181f, .434f, .434f + i * .139f), .004f, .004f, f.Edge, 5);
                GeuCatwalk(b, s * .291f, -.497f, .638f, .19f, rail);
                for (int i = 0; i < 6; i++)
                {
                    float z = .012f + i * .099f;
                    b.Quad(V(s * .22f, .257f, z), V(s * .22f, .257f, z + .065f),
                        V(s * .207f, .289f, z + .065f), V(s * .207f, .289f, z), Glass, s * Vector3.right);
                }
                float x = s * .127f;
                b.Loft(x, Steel, f.Plate, .44f, (-.091f, .333f, .032f, .012f),
                    (-.037f, .353f, .048f, .033f), (.069f, .353f, .048f, .033f),
                    (.151f, .33f, .037f, .009f));
                b.Box(x, .016f, .035f, .051f, .382f, .388f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(x, .016f + i * .02f, .035f, .003f, .387f, .392f, Steel);

                // Keep the towing frame and hydraulic rams visible at fleet scale.
                Vector3 heel = V(s * .286f, .343f, -1.012f);
                Vector3 head = V(s * .131f, .685f, -1.176f);
                Vector3 knuckle = Vector3.Lerp(heel, head, .55f);
                Vector3 anchor = V(s * .293f, .211f, -.636f);
                b.Tube(heel, head, .045f, .026f, f.Plate, 8);
                b.Shell(anchor.x, Joint, Steel, .56f, (.158f, anchor.z, .047f, .082f),
                    (.226f, anchor.z, .033f, .039f));
                b.Tube(anchor, Vector3.Lerp(anchor, knuckle, .62f), .026f, .026f, f.Plate);
                b.Tube(Vector3.Lerp(anchor, knuckle, .61f), knuckle, .018f, .015f, Piston);
                b.Tube(heel - Vector3.right * .071f, heel + Vector3.right * .071f,
                    .059f, .059f, Joint, 12, Steel);
            }
            b.Tube(V(-.16f, .685f, -1.176f), V(.16f, .685f, -1.176f), .034f, .034f, Steel, 10);
            b.Shell(0, f.Plate, Steel, .46f, (.328f, .176f, .094f, .161f),
                (.407f, .149f, .074f, .096f), (.477f, .105f, .049f, .054f));
            GeuForemast(design, f, V(0, .477f, .105f), .168f);
        }

        private void GeuWheelhouse(Design design, Spec d, Finish f, float z, float width, float height, float deck)
        {
            Forge b = design.Hull;
            float roof = deck + height;
            float glass = .088f / (d.Radius * design.Profile.y);
            b.Shell(0, f.Plate, f.Edge, .32f, (deck - .018f, z, width, width * 1.67f),
                (deck + height * .504f, z, width * .793f, width * 1.23f));
            b.Hull(Chamfer, 0, z, width * .984f, width * 1.29f, deck + height * .468f, deck + height * .531f, Joint, f.Edge);
            GeuCab(b, f, 0, z + width * .421f, deck + height * .522f, width * .804f, width * .751f,
                height * .478f, glass);
            for (int s = -1; s <= 1; s += 2)
                GeuCatwalk(b, s * width * .87f, z - .663f * width, z + .81f * width, deck + height * .53f, ServiceHeight(d, design.Profile.y));
            float mast = z - width * .822f;
            b.Shell(0, Joint, f.Plate, .38f, (deck + height * .431f, mast, width * .326f, width * .316f),
                (roof + .074f, mast - .041f, .041f, .044f));
            GeuForemast(design, f, V(0, roof + .069f, mast - .041f), width);
        }

        private void GeuForemast(Design design, Finish f, Vector3 foot, float width)
        {
            var b = design.Hull;
            Vector3 At(float x, float y, float z = 0) => foot + width * V(x, y, z);
            b.Tube(At(0, -.08f), At(0, 1.97f), width * .113f, width * .046f, Joint, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(At(s * .171f, -.049f, .113f), At(s * .061f, 1.53f), .008f, .004f, f.Edge, 5);
                b.Tube(At(0, .247f), At(s * .894f, .692f), .007f, .004f, Steel, 5);
                b.Tube(At(0, .976f), At(s * .592f, 1.28f), .006f, .004f, Steel, 5);
                RadioWhip(b, At(s * .937f, .703f), width * (s < 0 ? .734f : .501f), 0);
                RadioWhip(b, At(s * .62f, 1.31f), width * .462f, 0);
                float x = foot.x + s * width * .514f;
                float r = width * .138f;
                b.Shell(x, f.Plate, f.Edge, .84f, (At(0, .69f).y, foot.z, .71f * r, .71f * r),
                    (At(0, .819f).y, foot.z, r, r), (At(0, .927f).y, foot.z, r * .827f, r * .827f),
                    (At(0, .98f).y, foot.z, .376f * r, .376f * r));
            }
            b.Box(foot.x, foot.z, 1.003f * width, .015f, At(0, .644f).y, At(0, .71f).y, f.Plate);
            b.Box(foot.x, foot.z, .677f * width, .012f, At(0, 1.253f).y, At(0, 1.318f).y, Steel);
            b.Tube(At(0, 1.469f), At(0, 1.735f), .029f, .029f, f.Edge, 10, Dark);
            var radar = new Forge();
            radar.Box(0, 0, width * .758f, .013f, -.016f, .017f, f.Plate);
            radar.Box(0, .013f, width * .719f, .004f, -.009f, .012f, Joint);
            radar.Post(0, 0, .016f, width * .736f, .005f, Steel);
            radar.Post(0, 0, width * .724f, width * .788f, .008f, Hot);
            Articulate(design, radar, At(0, 1.952f), Motion.Sweep);
        }

        private static void GeuTubes(Design design, Spec d, int slot, float z, float spacing)
        {
            if (d.Guns.Length <= slot) return;
            var tips = new Vector3[d.Guns[slot].Barrels];
            for (int i = 0; i < tips.Length; i++)
            {
                float x = (i - (tips.Length - 1) * .5f) * spacing;
                tips[i] = V(x, -.025f, z);
                design.Hull.Tube(V(x, -.025f, z - .433f), tips[i], .043f, .026f, Steel, 10, Dark);
            }
            Socket(design, slot, tips, Vector3.forward);
        }

        private void GeuSubmersible(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            bool sounder = d.Id == "0.submarine1";
            bool strategic = d.Role == Role.MissileSub;
            bool twin = tier == 2;
            design.Length = strategic ? 1.714f : twin ? 1.494f : 1.327f;
            design.Width = twin ? .682f : strategic ? .572f : .399f;
            float l = design.Length;
            if (d.HullLength > 0) design.Profile.z = 2 / l;
            int bodies = twin ? 2 : 1;
            if (twin) design.TwinKeels = P(0, .245f);
            float w = strategic ? .315f : twin ? .174f : .199f;
            for (int i = 0; i < bodies; i++)
            {
                float x = (i - (bodies - 1) * .5f) * .49f;
                b.Loft(x, Joint, f.Plate, .95f, (-l, 0, .079f, .079f),
                    (-l * .663f, 0, w * .86f, w * .782f), (-l * .349f, 0, w, w * .86f),
                    (l * .651f, 0, w, w * .867f), (l * .87f, 0, w * .914f, w * .779f),
                    (l * .962f, 0, w * .676f, w * .578f), (l, 0, w * .43f, w * .329f));
                b.Tube(V(x, 0, -l + .086f), V(x, 0, -l - .071f), .083f, .105f, Joint, 12, Steel);
                b.Tube(V(x, 0, -l - .071f), V(x, 0, -l - .082f), .081f, .078f, Steel, 12, Dark);
                b.Shell(x, f.Plate, f.Plate, .59f, (.042f, -.776f * l, .033f, .214f),
                    (.133f, -.818f * l, .022f, .138f), (.264f, -.862f * l, .009f, .069f));
                float span = twin ? .231f : .316f;
                float stern = -l * .78f;
                for (int side = -1; side <= 1; side += 2)
                    Airfoil(b, V(x, 0, stern + .128f), V(x + side * span, 0, stern - .012f),
                        V(x + side * span, 0, stern - .093f), V(x, 0, stern - .114f), .025f, .009f, f, false);
                if (strategic) continue;
                b.Shell(x, f.Plate.Shade(.87f), f.Plate, .59f,
                    (w * .54f, 0, w * .732f, l * .712f), (w * .844f, 0, w * .549f, l * .621f),
                    (w * .91f, .021f, w * .364f, l * .534f));
                b.Box(x, l * .481f, w * .211f, .012f, w * .872f, w * .921f, f.Stripe);
            }
            if (sounder)
            {
                b.Shell(0, f.Plate, f.Plate.Shade(1.08f), .86f,
                    (.135f, -.475f, .126f, .395f), (.192f, -.492f, .086f, .312f),
                    (.213f, -.504f, .066f, .245f), (.236f, -.517f, .056f, .199f),
                    (.319f, -.528f, .051f, .163f), (.343f, -.531f, .047f, .146f),
                    (.352f, -.532f, .037f, .134f));
            }
            if (twin)
            {
                // The saddle carries the sail even when close-up fittings are culled.
                b.Loft(0, Joint, f.Plate, .86f,
                    (-1.035f, .027f, .159f, .017f), (-.864f, .056f, .224f, .105f),
                    (-.654f, .064f, .279f, .135f), (-.411f, .063f, .285f, .143f),
                    (-.172f, .057f, .247f, .122f), (.034f, .036f, .175f, .076f),
                    (.105f, .019f, .131f, .018f));
                GeuAttackSail(b, f, f.Plate.Shade(1.06f), .153f, .234f, .381f);
                b.Loft(0, Joint, f.Plate, .72f,
                    (.396f, .009f, .182f, .009f), (.509f, .018f, .198f, .049f),
                    (.591f, .021f, .213f, .047f), (.647f, .014f, .184f, .015f));
            }
            var scope = new Forge();
            if (d.Id == "0.missilesub3")
            {
                b.Post(0, -.599f, .468f, .498f, .019f, Joint);
                b.Post(0, -.599f, .496f, w + .281f, .009f, Steel);
                scope.Post(0, 0, -.014f, .024f, .016f, Joint);
                scope.Tube(V(0, .006f, .008f), V(0, .006f, .026f), .012f, .011f, Steel, 8, Glass);
                b.Post(0, -.507f, .468f, .538f, .012f, Steel);
                b.Post(0, -.507f, .536f, .554f, .016f, Joint);
                RadioWhip(b, V(0, .472f, -.451f), .151f, .024f);
            }
            else if (sounder || d.Id == "0.submarine2")
            {
                float baseHeight = sounder ? .346f : .375f;
                b.Post(0, -.599f, baseHeight, .387f, .019f, Joint);
                b.Post(0, -.599f, .385f, w + .281f, .009f, Steel);
                scope.Post(0, 0, -.014f, .024f, .016f, Joint);
                scope.Tube(V(0, .006f, .008f), V(0, .006f, .026f), .012f, .011f, Steel, 8, Glass);
                b.Post(0, -.507f, baseHeight, .432f, .014f, Steel);
                b.Post(0, -.507f, .428f, .452f, .018f, Joint);
                RadioWhip(b, V(0, baseHeight + .004f, -.437f), sounder ? .187f : .137f, .024f);
            }
            else
            {
                b.Shell(0, f.Plate, f.Edge, .49f, (w * .69f, -.404f, .088f, .224f),
                    (w + .147f, -.531f, .054f, .13f));
                b.Post(0, -.599f, w + .141f, w + .281f, .012f, Joint);
                b.Post(0, -.507f, w + .141f, w + .267f, .007f, Steel);
                b.Post(0, -.507f, w + .261f, w + .308f, .013f, Joint);
                RadioWhip(b, V(0, w + .142f, -.437f), .246f, .024f);
                scope.Hull(Chamfer, 0, .015f, .043f, .085f, -.024f, .031f, Joint, f.Plate);
                scope.Box(0, .098f, .037f, .008f, -.014f, .018f, Glass);
                scope.Box(0, -.021f, .035f, .014f, .03f, .035f, f.Stripe);
                scope.Tube(V(0, .003f, .096f), V(0, .003f, .112f), .015f, .012f, Steel, 8, Lamp);
            }
            Articulate(design, scope, V(0, w + .281f, -.599f), Motion.Sweep);
            var planes = new Forge();
            for (int side = -1; side <= 1; side += 2)
            {
                float root = twin ? .361f : w * .824f;
                float tip = side * design.Width;
                Airfoil(planes, V(side * root, 0, .074f), V(tip, 0, -.046f),
                    V(tip, 0, -.137f), V(side * root, 0, -.161f), .024f, .008f, f, false);
            }
            Articulate(design, planes, V(0, 0, l * .59f), Motion.Flap);
            if (strategic)
            {
                b.Shell(0, f.Plate.Shade(.82f), f.Plate, .66f,
                    (.112f, -.025f, .271f, 1.241f), (.195f, -.014f, .254f, 1.155f),
                    (.257f, -.012f, .219f, 1.07f), (.291f, .017f, .177f, .963f),
                    (.307f, .153f, .145f, .713f), (.311f, .316f, .132f, .469f));
                // Keep the sail under the masts even when close-up fittings are culled.
                b.Shell(0, f.Plate.Shade(.88f), f.Plate, .87f,
                    (.25f, -.496f, .163f, .502f), (.303f, -.485f, .117f, .425f),
                    (.332f, -.494f, .084f, .326f), (.366f, -.512f, .065f, .246f),
                    (.442f, -.535f, .055f, .197f), (.463f, -.537f, .05f, .179f),
                    (.474f, -.537f, .042f, .159f));
                const float silo = .368f;
                b.Tube(V(0, .304f, silo), V(0, .317f, silo), .131f, .121f, Steel, 16, Joint);
                b.Tube(V(0, .316f, silo), V(0, .326f, silo), .113f, .108f, f.Plate, 16);
                Socket(design, 0, V(0, .329f, silo), Vector3.up);
            }
            GeuTubes(design, d, strategic ? 1 : 0, l + .023f, twin ? .49f : .154f);
        }

        private void GeuFlotilla(Design design, Spec d, int tier, Finish f)
        {
            if (d.Layer == Layer.Sub)
            {
                GeuSubmersible(design, d, tier, f);
                return;
            }
            var b = design.Hull;
            bool barge = d.Role == Role.Battleship, patrol = d.Role == Role.Frigate;
            bool dock = d.Role == Role.Carrier, sonar = d.Role == Role.Sonar;
            bool fast = d.Role == Role.Battlecruiser;
            float l = dock || barge ? 1.748f : patrol ? 1.436f : sonar ? 1.127f : 1.606f;
            design.Length = l;
            if (d.HullLength > 0) design.Profile.z = 2 / l;
            design.Width = dock ? .885f : barge || fast ? .692f : .452f;
            if (barge || dock || sonar)
            {
                float x = barge || dock ? .472f : .276f;
                design.TwinKeels = P(0, x);
                for (int s = -1; s <= 1; s += 2)
                {
                    GeuKeel(b, f, s * x, -l, l, x * .424f);
                    b.Box(s * x * .718f, dock ? .44f : 0, x * .274f, dock ? .929f : l * .719f, .106f, .185f, Joint);
                }
                if (dock)
                {
                    b.Hull(Chamfer, 0, .572f, .542f, .903f, .089f, .316f, Joint, f.Plate);
                    bool fleetTender = d.Id == "0.carrier3";
                    GeuTender(b, f, ServiceHeight(d, design.Profile.y), fleetTender);
                    if (fleetTender) GeuForemast(design, f, V(0, .698f, .746f), .162f);
                    else GeuForemast(design, f, V(-.049f, .774f, 1.099f), .223f);
                    b.Post(.417f, -.821f, .807f, .831f, .047f, Steel);
                    b.Post(.417f, -.821f, .829f, .844f, .036f, f.Core);
                    Socket(design, -1, V(.417f, .844f, -.821f), Vector3.up);
                    GeuMount(design, d, f, 0, V(.002f, .616f, 1.183f), .123f, .265f, rise: .089f);
                    return;
                }
                b.Hull(Chamfer, 0, -.064f, x * 1.09f, l * .84f, .072f, .19f, Joint, f.Plate);
                if (sonar)
                {
                    ListeningPostBridge(design, d, f);
                    GeuShip(b, d.Role, tier, f);
                    b.Tube(V(0, .415f, -.426f), V(0, .351f, -1.025f), .017f, .017f, Dark, 6);
                    b.Tube(V(0, .193f, -1.277f), V(0, -.062f, -1.653f), .016f, .016f, Joint, 6);
                    b.Tube(V(0, -.062f, -1.645f), V(0, -.092f, -1.957f), .065f, .043f, Warning, 8);
                    return;
                }
            }
            else
            {
                GeuKeel(b, f, 0, -l, l, fast ? .236f : patrol ? .332f : .309f, ramp: patrol);
                if (d.Id != "0.cruiser2") GeuShip(b, d.Role, tier, f);
            }
            if (fast)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    float z = i * .779f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // The aft pair carries more area under the turbine housings.
                        float reach = i > 0 ? .596f : .671f;
                        float bearing = s * (reach - .176f);
                        Airfoil(b, V(0, -.249f, z + .093f), V(s * reach, -.217f, z - .084f),
                            V(s * reach, -.217f, z - .164f), V(0, -.249f, z - .104f), .024f, .009f, f, false);
                        b.Shell(bearing, Steel, Joint, .84f, (-.24f, z - .091f, .014f, .049f),
                            (-.08f, z - .058f, .018f, .067f), (.083f, z - .018f, .026f, .086f));
                        Airfoil(b, V(s * .158f, .072f, z + .151f), V(bearing, .077f, z + .049f),
                            V(bearing, .077f, z - .108f), V(s * .158f, .072f, z - .163f), .049f, .024f, f, false);
                        b.Tube(V(s * .178f, -.035f, z), V(bearing, -.207f, z - .079f),
                            .024f, .014f, Joint, 6);
                    }
                }
            }
            float rail = ServiceHeight(d, design.Profile.y);
            float zBridge = barge ? (d.MainBattery == null ? -1.025f : -.232f) : patrol ? .079f : -.097f;
            bool cutter = d.Id == "0.frigate1";
            if (cutter) CrossingGuardBridge(design, f);
            else if (d.Id == "0.destroyer2") StonewakeBridge(design, f);
            else if (d.Id == "0.battlecruiser3" && d.MainBattery != null)
                FortyFathomsBridge(design, f, rail);
            else if (d.Id == "0.cruiser2") ChannelBastionBridge(design, f);
            else if (d.Id == "0.battleship3" && d.MainBattery != null && d.HullLength > 0)
                HinterlandBridge(design, f, rail);
            else GeuWheelhouse(design, d, f, zBridge, barge ? .261f : .178f, barge ? .414f : patrol ? .188f : .254f, barge ? .19f : .164f);
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = barge ? .631f : fast ? .195f : patrol ? .285f : .266f;
                GeuCatwalk(b, edge * s, barge ? -.576f : -.157f, l * .433f, .162f, rail);
                if (!fast && !barge)
                    GeuCatwalk(b, edge * s, -l * .823f, -l * .411f, patrol ? .239f : .162f, rail);
            }
            if (d.MainBattery != null)
            {
                ShipBatteries(design, d, f, barge ? .19f : .164f, 0, 0, design.Width);
                if (!barge) return;
            }
            if (barge)
            {
                if (d.MainBattery == null)
                {
                    GeuMount(design, d, f, 0, V(0, .197f, 1.039f), .312f, .947f);
                    b.Hull(Circle12, 0, .193f, .315f, .315f, .172f, .421f, Steel, f.Plate);
                    GeuMount(design, d, f, 3, V(0, .43f, .193f), .317f, .917f);
                    b.Hull(Chamfer, 0, -.976f, .418f, .174f, .566f, .628f, Steel, f.Plate);
                    GeuMount(design, d, f, 1, V(-.246f, .624f, -.946f), .119f, .351f, rise: .12f);
                    GeuMount(design, d, f, 2, V(.246f, .624f, -.946f), .118f, .283f, rise: .12f);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 2; i++)
                        GeuCase(b, f, s * .477f, -.714f - i * .285f, .18f, .113f, .127f, .126f);
                    b.Hull(Chamfer, s * .477f, -1.346f, .118f, .213f, .158f, .352f, f.Plate, Joint);
                    b.Panel(s * .477f, -1.346f, .093f, .159f, .357f, f);
                    b.Box(s * .431f, .63f, .016f, .659f, .189f, .196f, Warning);
                }
                return;
            }
            if (d.Role == Role.Cruiser)
            {
                GeuMount(design, d, f, 0, V(0, .161f, .831f), .229f, .385f, rise: .274f);
                GeuMount(design, d, f, 1, V(0, .171f, -.562f), .139f, .232f);
                GeuTubes(design, d, 2, l + .021f, .18f);
                GeuMount(design, d, f, 3, V(0, .409f, .012f), .139f, .367f, rise: .224f);
                return;
            }
            if (cutter)
            {
                GeuMount(design, d, f, 0, V(0, .455f + .128f, .764f), .147f, .372f);
                GeuMount(design, d, f, 1, V(0, .347f + .056f, .187f), .109f, .253f);
                return;
            }
            if (patrol)
            {
                b.Shell(0, f.Plate, f.Edge, .38f, (.15f, .714f, .295f, .388f),
                    (.336f, .719f, .218f, .327f), (.459f, .764f, .173f, .187f));
                GeuMount(design, d, f, 0, V(0, .455f, .764f), .147f, .372f, rise: .128f);
                GeuMount(design, d, f, 1, V(0, .347f, .187f), .109f, .253f, rise: .056f);
                return;
            }
            GeuMount(design, d, f, 0, V(0, .174f, .764f), .204f, .594f);
            GeuTubes(design, d, 1, l - .013f, .159f);
            if (fast) GeuMount(design, d, f, 2, V(0, .18f, -.953f), .117f, .267f);
        }
    }
}
