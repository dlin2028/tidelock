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
                // Leave the upper coaxial shaft exposed above the first hub.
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
                float w = chopper ? .171f : tier == 1 ? .224f : tier == 2 ? .303f : .357f;
                float h = chopper ? .13f : tier == 4 ? .201f : .185f;
                float bow = chopper ? 1.28f : tier == 4 ? 1.601f : 1.349f;
                FlightBody(b, w, h, bow, true, 0, f);
                FlightCabin(b, d.Role, tier, Mathf.Min(w, tier == 4 ? .162f : .204f), h, bow, f);
                if (tier == 4)
                {
                    design.Width = 1.447f;
                    design.Length = 1.593f;
                    GeuAircraft(b, d.Role, tier, f);
                    b.Hull(Chamfer, 0, -.199f, .377f, 1.169f, -.246f, .184f, f.Plate, Joint);
                    for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 8; i++)
                    {
                        float z = .883f - .251f * i;
                        b.Box(s * .376f, z, .007f, .092f, .086f, .126f, Steel);
                        b.Box(s * .383f, z, .003f, .063f, .097f, .118f, Glass);
                    }
                    for (int j = -1; j <= 1; j++)
                    {
                        float z = j * .791f;
                        float span = j == 0 ? 1.127f : .905f;
                        // Tie each duct into the cargo spine without crossing the rotor.
                        b.Hull(Chamfer, 0, z, span - .265f, .136f, -.052f, .063f, Joint, f.Plate);
                        for (int s = -1; s <= 1; s += 2) LiftFan(design, span * s, z, .32f, 0, f);
                    }
                    return;
                }
                design.Skids = true;
                bool tandem = lift && tier == 2;
                if (tandem)
                {
                    design.Width = 1.086f;
                    b.Hull(Chamfer, 0, -.163f, .306f, .984f, -.212f, .193f, f.Plate, f.Edge);
                    GeuRotor(design, f, .637f, .408f, design.Width, 0, 3);
                    GeuRotor(design, f, -.855f, .519f, design.Width, 1, 3);
                    b.Hull(Chamfer, 0, -1.136f, .252f, .141f, -.209f, .081f, Joint, f.Plate);
                    b.Box(0, -1.277f, .216f, .009f, -.198f, -.17f, Warning);
                    for (int s = -1; s <= 1; s += 2)
                    for (int j = 0; j < d.Capacity; j++)
                    {
                        float z = .497f - j * .32f;
                        b.Box(s * .304f, z, .012f, .047f, .014f, .081f, Glass);
                        b.Box(s * .296f, z, .014f, .032f, -.172f, -.117f, Joint);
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
                        // Place the chin swivel far enough forward to swing behind
                        // either skid without putting the muzzle through the strut.
                        GeuMount(design, d, f, 0, V(0, -.111f, 1.07f), .139f, .362f, true);
                    }
                    else
                    {
                        GeuRotor(design, f, -1.494f, .362f, .219f, 1, 4, tail: true);
                        // Twin load hooks and a shallow sling frame between skids.
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float z = s * .281f;
                            b.Tube(V(-.164f, -.204f, z), V(.164f, -.204f, z), .045f, .045f, Steel, 8, Warning);
                            b.Hull(Chamfer, 0, z, .092f, .073f, -.291f, -.237f, Warning, Joint);
                        }
                    }
                }
                // The skid tube's outer surface meets the same contact plane
                // as the wheels on the other aircraft.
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
            // Flush pitot bases on the forebody, a swept dorsal radio blade
            // and a second, shorter transponder aft of it.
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
                b.Shell(0, f.Plate, f.Stripe, .34f, (.035f, -.81f, .065f, .292f), (.497f, -1.072f, .031f, .154f));
                b.Hull(Chamfer, 0, -1.026f, .723f, .132f, .432f, .484f, Joint, f.Plate);
                b.Tube(V(0, -.113f, -.613f), V(0, -.21f, -1.341f), .061f, .039f, Joint, 8);
                b.Tube(V(0, -.21f, -1.334f), V(0, -.248f, -1.713f), .032f, .024f, Steel, 8, Warning);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Hull(Chamfer, s * .716f, .091f, .061f, .308f, -.151f, .073f, Joint, f.Plate);
                    FlightPod(b, s * .716f, -.126f, -.353f, .126f, .819f, 0, f);
                    for (int i = 0; i < 6; i++)
                        b.Box(s * beam * .94f, .443f - i * .119f, .009f, .021f, .039f, .068f, Glass);
                    // The refuelling hose reels sit outboard, clear of the engines.
                    b.Loft(s * 1.254f, Joint, f.Plate, .88f, (-.47f, -.027f, .051f, .052f),
                        (-.219f, -.03f, .086f, .093f), (.193f, .018f, .037f, .034f));
                    b.Tube(V(s * 1.254f, -.027f, -.446f), V(s * 1.254f, -.139f, -.869f), .016f, .011f, Joint, 6);
                    b.Tube(V(s * 1.254f, -.139f, -.864f), V(s * 1.254f, -.168f, -.981f), .018f, .077f, Steel, 8, Warning);
                }
            }
            for (int slot = 0; slot < d.Guns.Length; slot++)
            {
                if (fighter && d.Guns[slot].Kind == ShotKind.Bolt)
                {
                    // Vigil tracks a separate close contact with the swivelling
                    // nose cannon. Its underwing missile rails remain fixed.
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

        private static void GeuKeel(Forge b, Finish f, float x, float rear, float bow, float w)
        {
            float l = bow - rear;
            b.Loft(x, f.Plate.Shade(.76f), f.Plate, .38f, (rear, -.012f, w * .879f, .146f),
                (rear + l * .136f, -.037f, w, .172f), (rear + l * .659f, -.046f, w, .181f),
                (rear + l * .855f, -.025f, w * .73f, .162f), (bow, .032f, w * .052f, .129f));
            // A broad transom for deck work, a narrow raised nose and a rubbing
            // strip along each side. Twin-hull barges use two of these modules.
            b.Loft(x, f.Edge, f.Plate, .24f,
                (rear, .137f, w * .89f, .027f), (rear + l * .136f, .137f, w, .027f),
                (rear + l * .659f, .137f, w, .027f), (rear + l * .855f, .137f, w * .74f, .027f),
                (bow, .153f, w * .064f, .028f));
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = x + s * w;
                b.Box(edge, rear + l * .409f, .011f, l * .266f, .063f, .087f, Dark);
                b.Box(edge, rear + l * .62f, .014f, .054f, .053f, .104f, f.Stripe);
                b.Box(x + s * w * .86f, rear + l * .373f, .008f, l * .28f, .161f, .17f, f.Edge);
                // The rubbing strip and loading marks break up the slab sides at water level.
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
            // The survey cabin ends short of the cable drum. A rear window overlooks the tow.
            Deckhouse(b, f.Plate, Steel, (.186f, .264f, .222f, .435f),
                (.318f, .264f, .211f, .427f));
            b.Box(0, -.162f, .127f, .006f, .253f, .298f, Glass);
            b.Box(0, -.168f, .006f, .004f, .25f, .301f, f.Edge);
            b.Hull(Chamfer, 0, .264f, .236f, .445f, .317f, .337f, Joint, f.Edge);

            // Forward-raked glazing beneath the projecting sun visor.
            Deckhouse(b, f.Plate, Steel, (.336f, .496f, .182f, .178f),
                (.381f, .496f, .178f, .176f));
            Deckhouse(b, Glass, Joint, (.381f, .496f, .178f, .176f),
                (.446f, .506f, .192f, .186f));
            b.Hull(Chamfer, 0, .506f, .213f, .202f, .445f, .468f, f.Plate, f.Edge);
            for (int i = -2; i <= 2; i++)
                b.Tube(V(i * .071f, .38f, .672f), V(i * .077f, .447f, .692f), .005f, .005f, f.Edge, 4);

            float rail = ServiceHeight(d, design.Profile.y);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(s * .178f, .38f, .496f + i * .117f),
                        V(s * .192f, .447f, .506f + i * .124f), .005f, .005f, f.Edge, 4);
                GeuCatwalk(b, s * .231f, -.102f, .623f, .337f, rail);
                GeuCatwalk(b, s * .291f, -.497f, .638f, .19f, rail);
                for (int i = 0; i < 5; i++)
                    b.Box(s * .217f, .197f + i * .088f, .006f, .033f, .257f, .294f, Glass);

                // Paired louvred intakes flank the mast on the aft gallery.
                b.Hull(Chamfer, s * .132f, .026f, .048f, .088f, .336f, .412f, Steel, f.Plate);
                b.Box(s * .132f, .026f, .034f, .069f, .411f, .415f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .132f, .026f + i * .026f, .034f, .004f, .415f, .422f, f.Edge);
            }
            Deckhouse(b, Joint, f.Plate, (.336f, .198f, .081f, .104f),
                (.476f, .164f, .049f, .053f));
            GeuForemast(design, f, V(0, .476f, .164f), .182f);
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

        // Open lattice carries two levels of antennas. Keep both yardarms
        // below the sweep of the rotating surface-search antenna.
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
                b.Shell(x, f.Plate, f.Stripe, .34f, (.042f, -.776f * l, .026f, .187f),
                    (.264f, -.862f * l, .012f, .072f));
                b.Hull(Chamfer, x, -l * .78f, twin ? .231f : .316f, .095f, -.026f, .023f, Steel, f.Plate);
                b.Hull(Chamfer, x, .013f, w * .572f, l * .631f, w * .613f, w * .908f, Joint, f.Plate);
                b.Box(x, l * .481f, w * .423f, .029f, w * .907f, w * .919f, f.Stripe);
                if (!sounder) b.Panel(x, -l * .458f, w * .358f, .12f, w * .927f, f);
                for (int j = 0; j < 4; j++)
                    b.Box(x, l * (.542f + .021f * j), w * .256f, .005f, w * .905f, w * .926f, Joint);
            }
            if (twin)
            {
                b.Hull(Chamfer, 0, -.296f, .261f, .511f, -.087f, .168f, Joint, f.Plate);
                b.Hull(Chamfer, 0, .655f, .265f, .143f, -.054f, .102f, Joint, f.Plate);
            }
            var scope = new Forge();
            if (d.Id == "0.missilesub3")
            {
                // Telescoping optic, induction head and radio aerial along the sail spine.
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
                // Keep the rotating optic clear of the adjacent induction mast.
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
                float x = side * (root + design.Width) * .5f;
                planes.Hull(Chamfer, x, -.051f, (design.Width - root) * .5f, .112f, -.023f, .02f, Joint, f.Plate, .126f, side * 14);
                planes.Box(x + side * .069f, -.068f, .021f, .086f, .019f, .025f, f.Stripe, side * 14);
            }
            Articulate(design, planes, V(0, 0, l * .59f), Motion.Flap);
            if (strategic)
            {
                b.Hull(Chamfer, 0, .346f, .233f, .504f, .223f, .3f, Joint, f.Plate);
                b.Hull(Circle12, 0, .368f, .18f, .18f, .296f, .322f, Steel, Joint);
                b.Box(0, .368f, .125f, .029f, .32f, .329f, Warning);
                Socket(design, 0, V(0, .329f, .368f), Vector3.up);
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
                    // Box girders connect the deck to both hulls.
                    b.Box(s * x * .718f, dock ? .44f : 0, x * .274f, dock ? .929f : l * .719f, .106f, .185f, Joint);
                }
                if (dock)
                {
                    b.Hull(Chamfer, 0, .572f, .542f, .903f, .089f, .316f, Joint, f.Plate);
                    bool fleetTender = d.Id == "0.carrier3";
                    GeuTender(b, f, ServiceHeight(d, design.Profile.y), fleetTender);
                    if (fleetTender) GeuForemast(design, f, V(0, .698f, .746f), .162f);
                    else GeuForemast(design, f, V(-.049f, .774f, 1.099f), .223f);
                    // Fleet repairs originate at the head of the aft crane.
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
                GeuKeel(b, f, 0, -l, l, fast ? .236f : patrol ? .332f : .309f);
                if (d.Id != "0.cruiser2") GeuShip(b, d.Role, tier, f);
            }
            if (fast)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    float z = i * .779f;
                    b.Hull(Chamfer, 0, z, .671f, .122f, -.267f, -.215f, Joint, f.Edge);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Tube(V(s * .164f, .062f, z), V(s * .497f, -.248f, z), .059f, .036f, Steel, 6);
                        b.Hull(Chamfer, s * .224f, z, .059f, .156f, -.041f, .122f, Joint, f.Plate);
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
                // The independent close-defense head needs an unobstructed
                // forward line above the bridge wings.
                GeuMount(design, d, f, 3, V(0, .409f, .012f), .139f, .367f, rise: .224f);
                return;
            }
            if (cutter)
            {
                // The folded gun deck carries both turntables at their original pivot heights.
                GeuMount(design, d, f, 0, V(0, .455f + .128f, .764f), .147f, .372f);
                GeuMount(design, d, f, 1, V(0, .347f + .056f, .187f), .109f, .253f);
                return;
            }
            if (patrol)
            {
                // The cutter fires through a full circle, so step the forecastle
                // above the low wheelhouse and its close-defense rack.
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
