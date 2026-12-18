using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // The missile magazine shares the forward end of the bridge gallery.
        const float BreakPulseGallery = .393f;

        static void BreakPulseLauncher(Forge b, Finish f, Vector3 root, float rise, float size)
        {
            float z = root.z, top = root.y + rise, shoulder = top - .3f * size;
            Deckhouse(b, f.Plate, Steel, (BreakPulseGallery, z - .039f, .134f, .174f),
                (shoulder, z, .103f, .106f));
            b.Hull(Chamfer, 0, z, .116f, .119f, shoulder - .018f, shoulder, Joint, f.Edge);
            b.Hull(Circle12, 0, z, .79f * size, .79f * size, shoulder, top, Steel, Joint);
        }

        private void BreakPulseSuperstructure(Design design, Finish f, float deck, float rail)
        {
            var b = design.Hull;
            float gallery = BreakPulseGallery, sill = gallery + .098f, roof = sill + .044f;
            Deckhouse(b, f.Plate, Steel, (deck - .009f, .047f, .166f, .617f),
                (gallery, .061f, .144f, .538f));
            b.Hull(Chamfer, 0, .061f, .171f, .555f, gallery - .019f, gallery, Joint, f.Edge);

            // Flared bridge wings give a view down both sides of the launcher.
            Deckhouse(b, f.Plate, Steel, (gallery, .082f, .134f, .167f),
                (sill, .087f, .165f, .139f));
            Deckhouse(b, Glass, Joint, (sill, .087f, .165f, .139f),
                (roof, .094f, .177f, .148f));
            b.Hull(Chamfer, 0, .094f, .189f, .16f, roof - .002f, roof + .013f, f.Edge, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .042f, sill, .226f), V(i * .045f, roof, .242f), .004f, .004f, Steel, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .163f, -.375f, .189f, gallery, rail);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .165f, sill, .087f + i * .051f),
                        V(s * .177f, roof, .094f + i * .054f), .004f, .004f, Steel, 4);
            }

            Deckhouse(b, f.Plate, Steel, (gallery, -.166f, .113f, .099f),
                (roof + .042f, -.197f, .071f, .066f));
            GeuForemast(design, f, V(0, roof + .042f, -.197f), .138f);

            // Swept twin exhaust ducts and a low aft steering station.
            Deckhouse(b, f.Plate, Steel, (deck - .007f, -.712f, .151f, .172f),
                (.443f, -.786f, .106f, .113f));
            b.Hull(Chamfer, 0, -.786f, .113f, .119f, .429f, .446f, f.Stripe, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .048f, -.786f, .041f, .09f, .446f, .458f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .048f, -.786f + i * .034f, .043f, .004f, .457f, .463f, Steel);
            }
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.983f, .129f, .107f),
                (.287f, -.983f, .111f, .091f));
            b.Hull(Chamfer, 0, -.983f, .11f, .09f, .287f, .319f, Glass, Joint);
            b.Hull(Chamfer, 0, -.983f, .122f, .098f, .319f, .331f, Steel, f.Edge);
        }

        // Break Pulse
        static void BrigadeBreakPulseDetails(Forge b, Finish f)
        {
            var shell = f.Plate.Shade(1.47f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Swept spray guards carry the foil bearings and their outboard trim rams.
                DriveBlade(b, f, side,
                    (.047f, .258f, .222f, .058f, .113f), (.275f, .317f, .254f, .108f, .157f),
                    (.536f, .346f, .234f, .112f, .17f), (.748f, .345f, .218f, .107f, .167f),
                    (1.095f, .3f, .177f, .064f, .119f), (1.472f, .217f, .133f, .021f, .054f));
                b.Box(side * .217f, 1.472f, .012f, .004f, .101f, .111f, Hot);
                DriveBlade(b, f, side,
                    (-1.522f, .313f, .173f, .035f, .081f), (-1.24f, .402f, .226f, .084f, .145f),
                    (-.916f, .418f, .251f, .086f, .152f), (-.73f, .414f, .254f, .081f, .173f),
                    (-.566f, .398f, .238f, .073f, .146f), (-.343f, .357f, .214f, .054f, .118f),
                    (-.227f, .275f, .163f, .035f, .079f));

                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * .731f;
                    float outer = end > 0 ? .455f : .501f;
                    float axle = end > 0 ? .084f : .108f;
                    Vector3 Hub(float x) => V(side * x, axle, z);
                    b.Tube(Hub(.194f), Hub(outer), .101f, .083f, Joint, 10, Dark);
                    b.Tube(Hub(outer - .022f), Hub(outer + .012f), .088f, .077f, shell, 10, f.Edge);
                    b.Tube(Hub(outer + .01f), Hub(outer + .019f), .054f, .049f, Steel, 10, f.Carbon);
                    b.Tube(Hub(outer + .018f), Hub(outer + .026f), .029f, .023f, Joint, 6, f.Badge);
                    float shoe = end > 0 ? .439f : .512f;
                    b.Hull(Chamfer, side * shoe, z, .053f, .079f, -.243f, -.197f, Joint, shell);
                    b.Box(side * shoe, z + .047f, .044f, .01f, -.199f, -.192f, Warning);
                    StriderPiston(b, V(side * (outer - .021f), axle - .047f, z),
                        V(side * shoe, -.206f, z), .029f);
                }

                float fin = side * .411f;
                b.Shell(fin, Joint, shell, .48f,
                    (.214f, -.706f, .052f, .161f), (.271f, -.734f, .047f, .139f),
                    (.357f, -.847f, .026f, .081f), (.407f, -.913f, .018f, .043f));
                b.Shell(fin, f.Stripe, f.Edge, .48f,
                    (.347f, -.834f, .03f, .091f), (.373f, -.868f, .026f, .072f),
                    (.382f, -.88f, .024f, .067f));
                b.Hull(Chamfer, fin, -.913f, .021f, .048f, .401f, .415f, f.Carbon, f.Edge);
                b.Box(fin, -.939f, .01f, .015f, .414f, .42f, f.Core);
            }

            b.Hull(Wedge, 0, .411f, .098f, .159f, .189f, .21f, Joint, f.Edge, .055f);
            b.Hull(Wedge, 0, .411f, .085f, .146f, .208f, .225f, f.Carbon, shell, .065f);
            b.Chevrons(0, .424f, .226f, .055f, f.Badge);
        }

        private void QuietThunderSuperstructure(Design design, Finish f, float deck, float rail)
        {
            var b = design.Hull;
            // The command deck spans the gap between the two raised launcher bases.
            float gallery = deck + .157f, sill = gallery + .088f, roof = sill + .052f;
            Deckhouse(b, f.Plate, Steel, (deck - .009f, -.252f, .238f, .437f),
                (gallery, -.231f, .197f, .375f));
            b.Hull(Chamfer, 0, -.219f, .221f, .371f, gallery - .016f, gallery + .008f, Joint, f.Edge);

            // Wrap the wheelhouse glazing around both wings for sightlines past the bow rack.
            Deckhouse(b, f.Plate, Steel, (gallery, -.047f, .19f, .178f), (sill, -.047f, .168f, .15f));
            Deckhouse(b, Glass, Joint, (sill, -.047f, .168f, .15f), (roof, -.04f, .18f, .159f));
            b.Hull(Chamfer, 0, -.04f, .196f, .174f, roof - .002f, roof + .016f, f.Edge, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .044f, sill, .103f), V(i * .048f, roof, .119f), .005f, .005f, f.Edge, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .214f, -.485f, .084f, gallery + .008f, rail);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .168f, sill, -.047f + i * .054f),
                        V(s * .18f, roof, -.04f + i * .057f), .005f, .005f, Steel, 4);
            }

            Deckhouse(b, f.Plate, Steel, (gallery, -.263f, .134f, .113f),
                (roof + .061f, -.288f, .081f, .067f));
            GeuForemast(design, f, V(0, roof + .061f, -.288f), .154f);

            // Aft-raked exhaust trunk with two louvred outlets.
            float lip = gallery + .109f;
            Deckhouse(b, f.Plate, Steel, (gallery, -.487f, .158f, .117f),
                (lip, -.55f, .127f, .092f));
            b.Hull(Chamfer, 0, -.55f, .132f, .096f, lip - .012f, lip + .006f, f.Stripe, Steel);
            b.Hull(Chamfer, 0, -.55f, .13f, .094f, lip + .005f, lip + .031f, Joint, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .057f, -.55f, .048f, .072f, lip + .03f, lip + .034f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .057f, -.55f + i * .027f, .049f, .004f, lip + .033f, lip + .041f, Steel);
            }
        }

        // Quiet Thunder
        static void BrigadeQuietThunderDetails(Forge b, Finish f)
        {
            // The tracked drives breathe through folding, spray-proof intakes on both pontoons.
            Alloy casing = f.Plate.Shade(1.43f);
            Alloy bronze = f.Edge.Shade(1.17f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .682f * s;
                b.Hull(Chamfer, x, -.452f, .185f, .289f, .421f, .572f, f.Plate, Steel);
                b.Hull(Chamfer, x, -.452f, .164f, .266f, .569f, .598f, Joint, f.Carbon);
                b.Shell(x, f.Plate, casing, .46f,
                    (.588f, -.456f, .148f, .243f), (.683f, -.472f, .159f, .227f),
                    (.809f, -.587f, .132f, .181f), (.899f, -.67f, .115f, .154f));
                b.Shell(x, bronze, f.Stripe, .46f,
                    (.779f, -.56f, .143f, .197f), (.789f, -.57f, .142f, .194f),
                    (.841f, -.617f, .133f, .179f));
                b.Hull(Chamfer, x, -.673f, .125f, .165f, .877f, .919f, f.Carbon, bronze, .085f);
                b.Hull(Chamfer, x, -.673f, .102f, .144f, .917f, .93f, Steel, f.Carbon);
                for (int i = -2; i <= 2; i++)
                {
                    float z = -.673f + .049f * i;
                    b.Box(x, z, .087f, .011f, .929f, .946f, i == 2 ? bronze : casing);
                    b.Box(x, z + .009f, .084f, .003f, .94f, .947f, Steel);
                }
                b.Box(x, -.83f, .056f, .009f, .889f, .907f, f.Core);
                for (int i = 0; i < 3; i++)
                {
                    float h = .698f + .026f * i;
                    b.Box(x, -.265f - .033f * i, .1f - i * .009f, .022f, h - .016f, h, Joint);
                    b.Box(x, -.246f - .033f * i, .097f - i * .009f, .004f, h - .011f, h, bronze);
                }

                Vector3 pin = V(s * .868f, .671f, -.443f);
                Vector3 axis = Vector3.right * s;
                b.Tube(pin - axis * .097f, pin + axis * .029f, .094f, .081f, Joint, 10, bronze);
                b.Tube(pin + axis * .028f, pin + axis * .037f, .062f, .057f, Steel, 10, f.Carbon);
                b.Tube(pin + axis * .036f, pin + axis * .046f, .032f, .028f, Steel, 6, f.Badge);
                b.Hull(Chamfer, .851f * s, -.019f, .069f, .109f, .414f, .531f, f.Plate, bronze);
                StriderPiston(b, V(.851f * s, .507f, -.034f), pin, .037f);
            }

            // The low wave deflector clears the three fixed tubes and the bow rack.
            b.Shell(0, f.Plate, casing, .38f,
                (.367f, 1.553f, .252f, .262f), (.466f, 1.536f, .248f, .226f),
                (.541f, 1.482f, .177f, .157f));
            b.Hull(Wedge, 0, 1.488f, .166f, .151f, .533f, .55f, bronze, f.Plate);
            b.Chevrons(0, 1.548f, .552f, .073f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(.151f * s, 1.773f, .061f, .029f, .407f, .455f, f.Carbon);
                b.Box(.151f * s, 1.801f, .044f, .006f, .42f, .441f, Lamp);
            }
        }

        // Silent Tender
        static void BrigadeSilentTenderDetails(Spec d, Forge b, Finish f)
        {
            // Port aircraft lift with twin outboard cable sheaves and a flush turntable.
            const float liftX = -.549f, liftZ = -.153f;
            float deck = World.AircraftDeckLevel(d);
            b.Hull(Chamfer, liftX, liftZ, .221f, .398f, .147f, deck - .049f, f.Plate, f.Carbon, .07f);
            b.Hull(Chamfer, liftX, liftZ, .224f, .391f, deck - .052f, deck - .019f, f.Edge, Dark, .034f);
            b.Hull(Chamfer, liftX, liftZ, .213f, .38f, deck - .024f, deck - .005f, Steel, f.Plate.Shade(1.32f), .028f);
            b.Tube(V(liftX, deck - .01f, liftZ), V(liftX, deck - .004f, liftZ), .194f, .194f, Dark, 24);
            b.Tube(V(liftX, deck - .006f, liftZ), V(liftX, deck - .002f, liftZ), .184f, .181f, Steel, 24, Joint);
            Vector3 Mark(float a, float r) => V(liftX + Mathf.Cos(a) * r, deck - .001f, liftZ + Mathf.Sin(a) * r);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8, c = a + Mathf.PI / 8;
                if (i % 4 == 0) a += .139f;
                if (i % 4 == 3) c -= .139f;
                b.Quad(Mark(a, .148f), Mark(c, .148f), Mark(c, .164f), Mark(a, .164f), f.Badge, Vector3.up);
            }
            b.Box(liftX, liftZ, .006f, .117f, deck - .001f, deck - .001f, f.Stripe);
            for (int end = -1; end <= 1; end += 2)
            {
                float Z(float offset) => liftZ + end * offset;
                b.Box(liftX, Z(.231f), .008f, .096f, deck - .004f, deck, f.Badge);
                b.Box(liftX + end * .142f, liftZ, .034f, .009f, deck - .001f, deck - .001f, f.Badge);
                for (int side = -1; side <= 1; side += 2)
                {
                    float track = liftX + side * .104f;
                    b.Box(track, Z(.274f), .021f, .086f, deck - .006f, deck - .003f, f.Carbon);
                    b.Box(track, Z(.274f), .007f, .081f, deck - .004f, deck - .001f, Steel);
                    b.Box(track, Z(.351f), .024f, .008f, deck - .005f, deck, Hot);
                }

                b.Hull(Chamfer, -.611f, Z(.497f), .169f, .112f, .117f, .251f, f.Plate, Joint);
                b.Tube(V(-.53f, .072f, Z(.459f)), V(-.735f, .159f, Z(.456f)), .055f, .039f, Steel, 6);
                b.Shell(-.691f, f.Plate, f.Edge, .39f,
                    (.235f, Z(.506f), .082f, .103f), (.325f, Z(.481f), .079f, .076f),
                    (.473f, Z(.439f), .058f, .048f), (.501f, Z(.434f), .042f, .034f));
                StriderPiston(b, V(-.692f, .236f, Z(.594f)), V(-.692f, .46f, Z(.465f)), .027f);
                b.Tube(V(-.646f, .46f, Z(.433f)), V(-.786f, .46f, Z(.433f)), .069f, .065f, f.Edge, 12, f.Carbon);
                b.Tube(V(-.785f, .46f, Z(.433f)), V(-.795f, .46f, Z(.433f)), .041f, .032f, Steel, 10, f.Stripe);
                b.Box(-.691f, Z(.433f), .024f, .014f, .519f, .534f, Hot);
                for (int s = -1; s <= 1; s += 2)
                    b.Post(-.691f + s * .032f, Z(.385f), .267f, .465f, .006f, Piston);

                b.Box(-.759f, Z(.376f), .024f, .041f, .237f, deck - .008f, Joint);
                b.Box(-.779f, Z(.37f), .007f, .032f, .254f, .269f, f.Core);
                for (int j = 0; j < 3; j++)
                    b.Box(-.738f, Z(.113f + .061f * j), .011f, .019f, deck - .004f, deck - .004f, Warning, -end * 29);
            }
        }

        private void FlickerwakeSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Wing stations flank a forward-raked wheelhouse under a projecting brow.
            const float sill = .447f, bridge = .151f, mast = -.167f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .031f, .209f, .364f),
                (sill - .012f, .019f, .17f, .301f));
            b.Hull(Chamfer, 0, bridge, .228f, .169f, sill - .027f, sill, f.Edge, Steel);
            Deckhouse(b, Glass, Joint, (sill, bridge, .169f, .129f), (.498f, bridge, .181f, .143f));
            b.Hull(Chamfer, 0, bridge, .194f, .157f, .497f, .516f, f.Edge, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .043f, sill, .28f), V(i * .046f, .499f, .294f), .005f, .005f, Steel, 4);
            SightHead(b, f, V(.093f, .516f, .188f), .071f);
            RadioWhip(b, V(-.093f, .516f, .144f), .221f, .031f);

            // Mount the tracking arrays on the sloping mast faces below the rotating scanner.
            Deckhouse(b, f.Plate, Steel, (.421f, mast, .158f, .133f), (.612f, mast, .098f, .098f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Panel(float y, float z, float offset) =>
                    V(s * (.158f - (y - .421f) * .06f / .191f + offset), y, mast + z);
                void Face(float bottom, float top, float span, float offset, Alloy material) =>
                    b.Quad(Panel(bottom, -span, offset), Panel(bottom, span, offset),
                        Panel(top, span, offset), Panel(top, -span, offset), material, Vector3.right * s);
                Face(.458f, .589f, .079f, .002f, Joint);
                Face(.47f, .577f, .068f, .004f, Steel);
                b.Box(s * .211f, bridge, .01f, .122f, sill, .471f, f.Plate);
            }
            GeuForemast(design, f, V(0, .612f, mast), .134f);

            // Split exhaust grilles on a swept funnel abaft the radar.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.552f, .164f, .199f),
                (.457f, -.641f, .128f, .126f));
            b.Hull(Chamfer, 0, -.641f, .129f, .127f, .456f, .481f, f.Stripe, Steel, 0);
            b.Hull(Chamfer, 0, -.641f, .132f, .129f, .48f, .507f, Joint, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .057f, -.641f, .047f, .095f, .506f, .511f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .057f, -.641f + i * .034f, .048f, .005f, .51f, .519f, Joint);
            }
        }

        // Flickerwake
        static void BrigadeFlickerwakeDetails(Forge b, Finish f)
        {
            // Paired sky-search panels share a transverse trunnion aft of the picket's gun.
            var shell = f.Plate.Shade(1.58f);
            var receiver = new Alloy(.117f, .217f, .261f, metal: .46f, roughness: .25f);
            b.Hull(Chamfer, 0, -.854f, .199f, .231f, .18f, .223f, Joint, f.Edge);
            b.Shell(0, f.Plate, shell, .47f,
                (.217f, -.854f, .181f, .208f), (.274f, -.853f, .152f, .166f),
                (.366f, -.821f, .081f, .082f));
            b.Tube(V(-.166f, .365f, -.824f), V(.166f, .365f, -.824f), .064f, .064f, Joint, 10, Steel);
            b.Hull(Wedge, 0, -.623f, .071f, .128f, .19f, .242f, f.Carbon, shell);
            b.Chevrons(0, -.599f, .244f, .037f, f.Badge);
            var outline = Outline(0, 0, .76f, 0, 1, .34f, 1, 1, .24f, 1, 0, .72f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 origin = V(s * .035f, .383f, -.754f);
                Vector3 span = V(s * .328f, .074f, -.127f);
                Vector3 rise = V(s * .057f, .189f, -.193f);
                Vector3 normal = s * Vector3.Cross(span, rise).normalized;
                Vector3 At(float u, float v, float depth) => origin + span * u + rise * v + normal * depth;
                Vector3 Rim(Vector2 p, float scale, float depth) =>
                    At(.5f + (p.x - .5f) * scale, .5f + (p.y - .5f) * scale, depth);
                var axle = V(s * .139f, .365f, -.824f);
                var shoe = At(.64f, .55f, -.056f);
                b.Tube(axle, shoe, .038f, .025f, Steel, 8);
                b.Tube(axle, Vector3.Lerp(axle, shoe, .53f), .049f, .044f, f.Edge, 8);
                b.Tube(At(.21f, .24f, -.054f), shoe, .031f, .027f, Joint, 6);
                b.Tube(axle, axle + Vector3.right * (s * .037f), .052f, .049f, f.Edge, 8, Dark);
                b.Tube(axle, axle + Vector3.right * (s * .042f), .024f, .022f, Steel, 6, f.Badge);
                for (int i = 0; i < outline.Length; ++i)
                {
                    var p = outline[i];
                    var q = outline[(i + 1) % outline.Length];
                    var outward = span * (q.y - p.y) - rise * (q.x - p.x);
                    var a = Rim(p, .88f, -.063f);
                    var c = Rim(q, .88f, -.063f);
                    var e = Rim(p, 1, -.017f);
                    var g = Rim(q, 1, -.017f);
                    var j = Rim(p, .81f, 0);
                    var k = Rim(q, .81f, 0);
                    b.Face(At(.5f, .5f, -.063f), a, c, f.Plate, -normal);
                    b.Quad(a, c, g, e, i == 2 ? f.Stripe : shell, outward);
                    b.Quad(e, g, k, j, i == 3 ? f.Badge : f.Edge, normal);
                    b.Face(At(.5f, .5f, 0), j, k, f.Carbon, normal);
                }
                for (int row = 0; row < 3; ++row)
                {
                    float v = .139f + row * .251f;
                    float left = row == 2 ? .283f : .138f;
                    float right = row == 0 ? .72f : .862f;
                    b.Quad(At(left, v, .002f), At(right, v, .002f), At(right, v + .197f, .002f),
                        At(left, v + .197f, .002f), receiver, normal);
                    b.Quad(At(left + .021f, v + .028f, .004f), At(left + .093f, v + .028f, .004f),
                        At(left + .093f, v + .164f, .004f), At(left + .021f, v + .164f, .004f),
                        row == 1 ? f.Core : f.Edge, normal);
                }
            }
        }

        private void CutwaterSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // A low, enclosed pilot house keeps the forward deck clear for the rocket mount.
            float sill = deck + .131f, top = sill + .049f;
            Deckhouse(b, f.Plate, Steel, (deck - .005f, .066f, .238f, .364f),
                (sill - .004f, .047f, .191f, .277f));
            b.Hull(Chamfer, 0, .165f, .235f, .174f, sill - .022f, sill, f.Edge, Steel);
            Deckhouse(b, Glass, Joint, (sill, .165f, .196f, .138f),
                (top, .177f, .196f, .145f));
            b.Hull(Chamfer, 0, .177f, .213f, .161f, top - .002f, top + .018f, f.Edge, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(.051f * i, sill, .303f), V(.051f * i, top, .322f), .005f, .005f, Steel, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Box(s * .196f, .17f + .09f * i, .005f, .006f, sill, top, f.Plate);
                b.Box(s * .223f, .166f, .009f, .029f, sill, sill + .012f, Lamp);
            }

            // Raked, watertight foremast housing behind the bridge.
            Deckhouse(b, f.Plate, f.Edge, (sill - .017f, -.097f, .142f, .124f),
                (top + .132f, -.148f, .065f, .069f));
            b.Hull(Chamfer, 0, -.148f, .079f, .08f, top + .123f, top + .144f, Joint, Steel);
            GeuForemast(design, f, V(0, top + .141f, -.148f), .116f);
            SightHead(b, f, V(0, top + .018f, .201f), .066f);

            // Paired exhaust shutters ahead of the aft radio room.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.505f, .181f, .191f),
                (deck + .151f, -.587f, .138f, .137f));
            b.Hull(Chamfer, 0, -.587f, .139f, .138f, deck + .15f, deck + .174f, f.Stripe, Steel);
            b.Hull(Chamfer, 0, -.587f, .135f, .133f, deck + .173f, deck + .195f, Joint, Dark);
            for (int s = -1; s <= 1; s += 2)
                for (int i = -2; i <= 2; i++)
                    b.Box(.062f * s, -.587f + i * .043f, .05f, .009f, deck + .194f, deck + .204f, Steel);
        }

        // Cutwater
        static void BrigadeCutwaterDetails(Forge b, Finish f)
        {
            // Armored shoulders isolate the two listening arrays from the moving tracks.
            Alloy shell = f.Plate.Shade(1.54f), brass = f.Edge.Shade(1.22f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .635f;
                b.Shell(x, Joint, Steel, .55f,
                    (.341f, -.028f, .124f, .66f), (.395f, -.028f, .179f, .778f),
                    (.434f, -.056f, .194f, .756f));
                b.Shell(x, f.Carbon, f.Carbon, .51f,
                    (.432f, -.056f, .183f, .739f), (.567f, -.094f, .183f, .687f));
                b.Shell(x, brass, f.Edge, .49f,
                    (.549f, -.089f, .192f, .724f), (.576f, -.106f, .201f, .709f),
                    (.59f, -.113f, .19f, .69f));
                b.Shell(x, f.Plate, shell, .49f,
                    (.585f, -.113f, .188f, .687f), (.637f, -.165f, .179f, .601f),
                    (.717f, -.268f, .124f, .423f), (.743f, -.301f, .087f, .316f));

                Vector3 outward = Vector3.right * s;
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 ear = V(s * .821f, .492f, -.085f + i * .137f);
                    b.Tube(ear - outward * .029f, ear, .059f, .055f, Joint, 10, brass);
                    b.Tube(ear - outward * .002f, ear + outward * .009f, .045f, .041f, Steel, 10, Glass);
                    b.Tube(ear + outward * .008f, ear + outward * .014f, .023f, .017f,
                        f.Carbon, 8, i == 0 ? f.Core : Piston);
                }

                b.Hull(Chamfer, x, -.314f, .063f, .244f, .737f, .753f, Steel, f.Carbon);
                b.Hull(Wedge, x, -.319f, .053f, .212f, .751f, .771f, brass, f.Stripe, .1f);
                b.Box(x, -.487f, .029f, .009f, .77f, .774f, f.Badge);
                b.Box(x, -.452f, .037f, .009f, .77f, .774f, f.Badge);
                b.Box(x, .1f, .046f, .023f, .709f, .745f, Joint);
                b.Box(x, .124f, .032f, .006f, .727f, .74f, f.Core);

                float hinge = .451f * s;
                b.Tube(V(hinge, .602f, -.49f), V(hinge, .602f, -.028f), .031f, .031f, Piston, 8);
                for (int j = 0; j < 3; j++)
                    b.Hull(Chamfer, hinge, -.456f + .196f * j, .046f, .049f, .481f, .646f, Joint, brass);
            }

            b.Shell(0, f.Plate, shell, .52f,
                (.349f, 1.478f, .248f, .202f), (.423f, 1.466f, .275f, .223f),
                (.509f, 1.413f, .241f, .196f), (.546f, 1.391f, .178f, .139f));
            b.Hull(Wedge, 0, 1.389f, .162f, .131f, .534f, .556f, brass, f.Plate);
            b.Chevrons(0, 1.421f, .558f, .082f, f.Badge, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .138f * s;
                b.Hull(Chamfer, x, 1.648f, .074f, .048f, .389f, .446f, f.Carbon, brass);
                b.Box(x, 1.696f, .051f, .006f, .405f, .426f, Lamp);
            }
        }

        private void WakehookSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Carry the lookout wings at the same level as the wheelhouse sill.
            const float sill = .562f, z = .108f, mast = -.121f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .012f, .237f, .339f),
                (sill - .019f, -.018f, .184f, .261f));
            b.Hull(Chamfer, 0, z, .241f, .187f, sill - .032f, sill, f.Edge, Steel, .04f);
            Deckhouse(b, Glass, Joint, (sill, z, .188f, .145f), (.617f, z, .2f, .157f));
            b.Hull(Chamfer, 0, z, .219f, .174f, .615f, .637f, f.Edge, f.Plate, .07f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .05f, sill, .253f), V(i * .053f, .619f, .265f), .005f, .005f, Steel, 4);

            SightHead(b, f, V(.1f, .637f, .167f), .071f);
            RadioWhip(b, V(-.1f, .637f, .127f), .221f, .031f);

            // Open tripod behind the pilothouse, with the stays meeting the radar post.
            b.Hull(Chamfer, 0, mast, .115f, .105f, .536f, .583f, Joint, f.Plate);
            b.Post(0, mast, .58f, .679f, .023f, Steel);
            GeuForemast(design, f, V(0, .674f, mast), .144f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .099f, .578f, mast - .059f), V(0, .727f, mast), .013f, .008f, f.Edge, 6);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(side * .188f, sill, z + .056f * i), V(side * .2f, .619f, z + .06f * i),
                        .005f, .005f, f.Plate, 4);
            }

            // Low raked funnel with two separate grilled outlets and a Brigade band.
            Deckhouse(b, f.Plate, Steel, (deck - .006f, -.544f, .177f, .178f),
                (.485f, -.637f, .141f, .123f));
            b.Hull(Chamfer, 0, -.637f, .144f, .125f, .482f, .51f, f.Stripe, f.Edge, 0);
            b.Hull(Chamfer, 0, -.637f, .145f, .126f, .509f, .535f, Joint, Steel, .05f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .065f;
                b.Box(x, -.637f, .055f, .096f, .534f, .54f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(x, -.637f + .036f * i, .057f, .005f, .538f, .548f, Joint);
            }
        }

        // Wakehook
        static void BrigadeWakehookDetails(Forge b, Finish f)
        {
            // A transverse torsion beam carries the swept arms of the two planing skids.
            var armor = f.Plate.Shade(1.56f);
            b.Hull(Chamfer, 0, .318f, .357f, .074f, .168f, .219f, Joint, Steel, .075f);
            b.Hull(Wedge, 0, .345f, .167f, .127f, .19f, .237f, f.Edge, armor, .09f);
            b.Chevrons(0, .372f, .239f, .067f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                float skid = s * .498f;
                Vector3 Bearing(float x) => V(s * x, .184f, .318f);
                b.Tube(Bearing(.263f), Bearing(.491f), .087f, .081f, Joint, 12, f.Edge);
                b.Tube(Bearing(.478f), Bearing(.503f), .069f, .064f, armor, 12, f.Carbon);
                b.Tube(Bearing(.501f), Bearing(.511f), .039f, .035f, Steel, 8, f.Badge);
                b.Tube(Bearing(.507f), Bearing(.514f), .016f, .016f, Joint, 6);
                b.Hull(Chamfer, s * .269f, .318f, .076f, .103f, .17f, .276f, f.Plate, armor);
                b.Box(s * .269f, .348f, .064f, .023f, .275f, .28f, f.Stripe);
                b.Box(s * .269f, .305f, .064f, .007f, .275f, .28f, f.Badge);

                DriveBlade(b, f, s,
                    (-.334f, .498f, .124f, .043f, .059f), (-.242f, .498f, .171f, .061f, .096f),
                    (.058f, .464f, .255f, .062f, .112f), (.224f, .432f, .289f, .074f, .124f),
                    (.327f, .418f, .254f, .051f, .12f));
                b.Loft(skid, f.Carbon, armor, .48f,
                    (-.866f, .033f, .026f, .028f), (-.733f, .027f, .059f, .059f),
                    (-.368f, .029f, .066f, .066f), (-.229f, .044f, .062f, .067f),
                    (-.128f, .085f, .041f, .043f), (-.083f, .118f, .021f, .017f));
                b.Hull(Wedge, skid, -.538f, .057f, .245f, .058f, .105f, f.Edge, armor, .105f, 180);
                b.Box(skid, -.431f, .042f, .033f, .104f, .11f, f.Stripe);
                b.Box(skid, -.486f, .044f, .008f, .104f, .11f, f.Badge);
                b.Box(skid, -.704f, .018f, .026f, .104f, .116f, Joint);
                b.Box(skid, -.709f, .015f, .013f, .115f, .12f, f.Core);

                Vector3 Pin(float x) => V(s * x, .098f, -.235f);
                b.Tube(Pin(.44f), Pin(.566f), .047f, .049f, Steel, 10, f.Edge);
                b.Tube(Pin(.565f), Pin(.573f), .033f, .03f, f.Carbon, 8, Joint);
                b.Tube(Pin(.571f), Pin(.577f), .014f, .012f, Steel, 6, Hot);
                b.Hull(Chamfer, .377f * s, -.287f, .036f, .064f, .049f, .161f, Joint, armor);
                b.Tube(V(.431f * s, .093f, -.598f), V(.52f * s, .093f, -.598f),
                    .037f, .032f, Steel, 8, f.Edge);
                StriderPiston(b, V(.393f * s, .129f, -.296f), V(.448f * s, .094f, -.598f), .022f);
            }
        }

        // Black Telegram
        static void BrigadeBlackTelegramDetails(Forge b, Finish f)
        {
            // Two armored magazines feed the single launch throat between them.
            const float port = .285f;
            Alloy shell = f.Plate.Shade(1.54f);
            Alloy bronze = f.Edge.Shade(1.12f);
            b.Tube(V(0, .234f, port), V(0, .254f, port), .173f, .164f, Joint, 14, f.Carbon);
            b.Tube(V(0, .253f, port), V(0, .264f, port), .16f, .15f, bronze, 14, f.Edge);
            for (int i = 0; i < 8; ++i)
            {
                float angle = 22.5f + i * 45f;
                float a = angle * Mathf.Deg2Rad;
                float x = Mathf.Sin(a), z = Mathf.Cos(a);
                b.Hull(Chamfer, x * .132f, port + z * .132f, .031f, .027f,
                    .252f, .284f, Steel, i % 2 == 0 ? bronze : shell, .22f, angle);
                b.Box(x * .129f, port + z * .129f, .019f, .004f, .283f, .286f, f.Carbon, angle);
            }

            var hatch = Outline(-.72f,-1, .72f,-1, 1,-.68f, 1,.39f, .71f,.84f, 0,1, -.71f,.84f, -1,.39f, -1,-.68f);
            for (int end = -1; end <= 1; end += 2)
            {
                float z = port + end * .311f;
                float turn = end > 0 ? 0 : 180;
                b.Hull(hatch, 0, z, .149f, .144f, .232f, .257f, Joint, f.Carbon, .07f, turn);
                b.Hull(hatch, 0, z, .137f, .132f, .256f, .272f, bronze, f.Stripe, .065f, turn);
                b.Hull(hatch, 0, z - end * .013f, .122f, .109f, .271f, .29f, f.Plate, shell, .13f, turn);
                b.Hull(Chamfer, 0, z - end * .018f, .037f, .076f, .289f, .295f, Steel, f.Carbon, .09f);
                b.Box(0, z - end * .042f, .019f, .04f, .294f, .3f, bronze);
                b.Box(0, z + end * .029f, .016f, .008f, .294f, .299f, f.Core);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .154f;
                    b.Tube(V(x, .255f, z - .084f), V(x, .255f, z + .084f), .016f, .016f, Piston, 8);
                    for (int pin = -1; pin <= 1; pin += 2)
                        b.Hull(Chamfer, x, z + pin * .074f, .023f, .02f, .235f, .277f, Joint, bronze);
                    b.Tube(V(x, .255f, z - .038f), V(x, .255f, z + .038f), .02f, .02f, f.Plate, 8);
                    b.Box(s * .071f, z - end * .027f, .005f, .039f, .289f, .292f, f.Badge);
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                // Swept fairwater planes carry the outboard hydrophones below the rotating scope.
                var foil = Outline(-s * .158f,-.05f, s * .121f,-.173f, s * .148f,-.161f,
                    s * .148f,-.057f, -s * .06f,.139f, -s * .158f,.183f);
                b.Hull(foil, s * .183f, -.665f, 1, 1, .284f, .322f, f.Edge, shell, .084f);
                b.Quad(V(s * .2f, .323f, -.764f), V(s * .24f, .323f, -.782f),
                    V(s * .24f, .323f, -.656f), V(s * .2f, .323f, -.618f), f.Stripe, Vector3.up);
                float tip = s * .317f;
                b.Loft(tip, f.Carbon, f.Plate, .68f,
                    (-.872f, .302f, .01f, .012f), (-.813f, .304f, .031f, .032f),
                    (-.724f, .304f, .031f, .032f), (-.682f, .303f, .019f, .019f));
                b.Tube(V(tip, .303f, -.685f), V(tip, .303f, -.672f), .022f, .018f, bronze, 8, Glass);
                b.Box(tip, -.741f, .012f, .019f, .332f, .339f, f.Core);
                b.Loft(s * .216f, Joint, shell, .66f,
                    (-.229f, .151f, .017f, .017f), (-.078f, .148f, .048f, .058f),
                    (.37f, .146f, .052f, .062f), (.66f, .149f, .041f, .05f),
                    (.801f, .143f, .009f, .012f));
                b.Hull(Chamfer, s * .228f, .146f, .021f, .171f, .19f, .212f, Joint, f.Carbon, .09f);
                for (int i = -2; i <= 2; ++i)
                    b.Box(s * .228f, .146f + i * .058f, .016f, .009f, .211f, .218f, i == 2 ? bronze : Steel, s * 21);
            }
        }

        // Echo Knot
        private void EchoKnotSuperstructure(Design design, Finish f, float floor, float deck)
        {
            var b = design.Hull;
            // A broad forward wheelhouse leaves the stern clear for array handling.
            float gallery = floor + .114f, roof = gallery + .094f;
            Deckhouse(b, f.Plate, Steel, (floor - .008f, .196f, .247f, .504f),
                (gallery, .196f, .206f, .451f));
            b.Hull(Chamfer, 0, .459f, .276f, .211f, gallery - .017f, gallery, Joint, f.Edge);
            GeuCab(b, f, 0, .462f, gallery, .248f, .176f, roof - gallery, .037f);
            Deckhouse(b, f.Plate, Steel, (gallery, .134f, .129f, .117f),
                (roof + .045f, .107f, .079f, .073f));
            GeuForemast(design, f, V(0, roof + .045f, .107f), .141f);

            // Paired outboard uptakes flank the aft-facing watch station.
            GeuCab(b, f, 0, -.326f, floor, .112f, .121f, .093f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .186f;
                b.Hull(Chamfer, x, -.331f, .059f, .123f, floor, gallery + .047f, f.Plate, Steel);
                b.Hull(Chamfer, x, -.331f, .061f, .125f, gallery + .047f, gallery + .068f, f.Stripe, Joint);
                b.Box(x, -.331f, .038f, .092f, gallery + .068f, gallery + .072f, Dark);
                RadioWhip(b, V(x, roof, .507f), .168f, .021f);
            }

            // Flush access covers over the bow transducer well.
            b.Hull(Chamfer, 0, 1.129f, .182f, .213f, deck, deck + .037f, Joint, Steel);
            for (int i = -1; i <= 1; i++)
                b.Box(0, 1.129f + i * .119f, .144f, .056f, deck + .037f, deck + .049f, f.Plate);
        }

        static void BrigadeEchoKnotDetails(Forge b, Finish f)
        {
            // Twin open davits pay out the hydrophones through the pontoon wells.
            Alloy shell = f.Plate.Shade(1.64f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .578f;
                Vector3 Axis(float offset, float y, float z) => V(x + side * offset, y, z);
                Vector3 Reel(float offset) => Axis(offset, .252f, -.205f);
                Vector3 Sheave(float offset) => Axis(offset, .418f, .272f);
                b.Hull(Chamfer, x, -.148f, .106f, .193f, .125f, .225f, Joint, shell);
                b.Tube(Reel(-.102f), Reel(.102f), .074f, .074f, f.Carbon, 12, f.Edge);
                b.Tube(Sheave(-.089f), Sheave(.089f), .052f, .052f, Steel, 12, f.Edge);

                for (int cheek = -1; cheek <= 1; cheek += 2)
                {
                    float rail = x + cheek * side * .062f;
                    b.Loft(rail, f.Plate, shell, .43f,
                        (-.298f, .225f, .029f, .049f), (-.205f, .257f, .037f, .076f),
                        (-.127f, .279f, .033f, .079f), (.111f, .391f, .026f, .055f),
                        (.257f, .417f, .023f, .052f), (.312f, .419f, .018f, .027f));
                    b.Tube(Reel(.099f * cheek), Reel(.113f * cheek), .068f, .063f, Steel, 12, f.Edge);
                    b.Tube(Reel(.112f * cheek), Reel(.12f * cheek), .047f, .039f, Joint, 8, f.Carbon);
                    b.Tube(Reel(.119f * cheek), Reel(.125f * cheek), .018f, .016f, Steel, 6, f.Badge);
                    b.Tube(Sheave(.087f * cheek), Sheave(.096f * cheek), .038f, .033f, f.Edge, 10, Joint);
                    b.Tube(Sheave(.095f * cheek), Sheave(.1f * cheek), .016f, .013f, Steel, 8, Hot);
                    void Band(float a, float c, Alloy paint)
                    {
                        Vector3 Ridge(float z, float sign) => V(rail + sign * .021f, .361f + (z + .127f) * .37f, z);
                        b.Quad(Ridge(a, -1), Ridge(a, 1), Ridge(c, 1), Ridge(c, -1), paint, Vector3.up);
                    }
                    Band(-.097f, -.041f, f.Stripe);
                    Band(-.029f, -.017f, f.Badge);
                }
                b.Tube(Axis(-.094f, .389f, .139f), Axis(.094f, .389f, .139f), .027f, .027f, Joint, 8, f.Badge);
                StriderPiston(b, V(x, .214f, .012f), V(x, .389f, .139f), .025f);
                b.Tube(V(x, .321f, -.226f), V(x, .466f, .257f), .009f, .009f, f.Edge);
                b.Tube(V(x, .418f, .324f), V(x, .28f, .324f), .009f, .009f, Piston);
                b.Tube(V(x, .259f, .324f), V(x, .277f, .324f), .077f, .064f, Steel, 12, f.Carbon);
                b.Tube(V(x, .276f, .324f), V(x, .313f, .324f), .04f, .024f, f.Plate, 8, f.Badge);
                b.Tube(V(x, .284f, .324f), V(x, .295f, .324f), .041f, .036f, f.Core, 8);
            }
            b.Tube(V(0, .393f, .329f), V(0, .426f, .329f), .118f, .096f, f.Edge, 16, f.Carbon);
            b.Tube(V(0, .424f, .329f), V(0, .439f, .329f), .072f, .06f, shell, 12, Steel);
            b.Tube(V(0, .438f, .329f), V(0, .443f, .329f), .027f, .022f, Joint, 10, f.Core);
        }

        // A fine trailing edge runs aft into the hull between the listening cases.
        static readonly Vector2[] BrigadeSailFoil = Outline(
            -.09f, -1, .09f, -1, .85f, -.2f, 1, .48f, .83f, .81f, .44f, 1,
            -.44f, 1, -.83f, .81f, -1, .48f, -.85f, -.2f);

        void BrigadeSailFittings(Design design, float h, float sail, Finish f)
        {
            Forge b = design.Hull;
            // Flush access hatch ahead of the periscope and a shorter radio mast aft.
            b.Post(0, sail + .088f, h + .138f, h + .144f, .026f, Steel);
            b.Post(0, sail + .088f, h + .143f, h + .146f, .021f, Joint);
            b.Post(0, sail - .074f, h + .138f, h + .205f, .006f, Joint);
            b.Post(0, sail + .012f, h + .138f, h + .162f, .016f, Joint);
            b.Post(0, sail + .012f, h + .16f, h + .226f, .009f, Steel);
            var scope = new Forge();
            scope.Hull(Chamfer, 0, .006f, .014f, .021f, -.008f, .016f, Joint, f.Edge);
            scope.Box(0, .027f, .01f, .002f, -.004f, .01f, Glass);
            Articulate(design, scope, V(0, h + .226f, sail + .012f), Motion.Sweep);
        }

        void BrigadeDrowseSail(Design design, float h, float sail, Finish f)
        {
            Forge b = design.Hull;
            b.Hull(BrigadeSailFoil, 0, sail, .078f, .256f, h - .036f, h + .041f, f.Plate, f.Plate, .36f);
            b.Hull(BrigadeSailFoil, 0, sail, .049f, .171f, h, h + .134f, f.Plate, f.Carbon, .08f);
            b.Hull(BrigadeSailFoil, 0, sail, .045f, .157f, h + .132f, h + .14f, f.Stripe, f.Carbon, .04f);
            BrigadeSailFittings(design, h, sail, f);

            // Fair the forward sonar array into the deck above the plane hinges.
            b.Loft(0, Joint, f.Plate, .56f,
                (.328f, .114f, .062f, .018f), (.514f, .126f, .102f, .036f),
                (.802f, .125f, .099f, .038f), (.95f, .109f, .052f, .016f));
        }

        // Drowse
        static void BrigadeDrowseDetails(Forge b, Finish f)
        {
            // Paired listening cases sweep aft from the shoulders, clear of the diving planes.
            var shell = f.Plate.Shade(1.58f);
            var stations = new (float z, float size)[]
            {
                (-.92f, .085f), (-.426f, 1), (.148f, 1), (.217f, .97f), (.238f, .94f), (.513f, .105f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = Vector3.right * side;
                Vector3 normal = (outward + Vector3.up).normalized;
                Vector3 Point(int i, float x, float y)
                {
                    var p = stations[i];
                    return V(side * Mathf.Lerp(.106f, x, p.size), Mathf.Lerp(.024f, y, p.size), p.z);
                }
                for (int i = 0; i < stations.Length - 1; ++i)
                {
                    void Panel(float x, float y, float u, float v, Alloy coat, Vector3 facing) =>
                        b.Quad(Point(i, x, y), Point(i + 1, x, y), Point(i + 1, u, v), Point(i, u, v), coat, facing);
                    Alloy band = i == 2 ? f.Stripe : i == 3 ? f.Badge : shell;
                    Panel(.104f, .087f, .152f, .143f, f.Plate, Vector3.up - outward);
                    Panel(.152f, .143f, .199f, .138f, band, Vector3.up);
                    Panel(.199f, .138f, .209f, .128f, i == 2 ? f.Stripe : f.Edge, normal);
                    Panel(.209f, .128f, .285f, .052f, i == 1 ? f.Carbon : band, normal);
                    Panel(.285f, .052f, .259f, -.036f, f.Plate, outward);
                    Panel(.259f, -.036f, .119f, -.051f, Joint, Vector3.down);
                }

                for (int i = 0; i < 4; ++i)
                {
                    Vector3 ear = V(side * .247f, .09f, -.347f + .132f * i);
                    b.Tube(ear - normal * .006f, ear + normal * .009f, .05f, .045f, Steel, 10, f.Edge);
                    b.Tube(ear + normal * .008f, ear + normal * .013f, .037f, .034f, Joint, 10, Glass.Shade(1.58f));
                    b.Tube(ear + normal * .012f, ear + normal * .016f, .016f, .014f, f.Carbon, 8, i == 3 ? f.Core : Steel);
                }
            }
        }

        void BrigadeKeeningKnifeSail(Design design, float h, float sail, Finish f)
        {
            Forge b = design.Hull;
            // A broader foil carries the plane roots. Keep the scope on its original axis.
            float center = sail - .092f;
            b.Hull(BrigadeSailFoil, 0, center, .091f, .295f, h - .042f, h + .043f, f.Plate, f.Plate, .34f);
            b.Hull(BrigadeSailFoil, 0, center, .063f, .205f, h, h + .134f, f.Plate, f.Carbon, .07f);
            b.Hull(BrigadeSailFoil, 0, center, .059f, .191f, h + .132f, h + .14f, f.Stripe, f.Carbon, .04f);
            BrigadeSailFittings(design, h, center, f);
        }

        // Keening Knife
        static void BrigadeKeeningKnifeDetails(Forge b, Finish f)
        {
            // Swept hydrophone cheeks tuck into the bow above the paired torpedo doors.
            var armor = f.Plate.Shade(1.52f);
            var cheeks = new (float z, float beam, float rise)[]
            {
                (.51f, .154f, .119f), (.734f, .278f, .192f), (.807f, .291f, .193f),
                (1.274f, .2328f, .1544f), (1.552f, .119f, .074f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Cheek(int i, float x, float y)
                {
                    var p = cheeks[i];
                    return V(side * p.beam * x, p.rise * y, p.z);
                }
                Vector3 outward = Vector3.right * side;
                for (int i = 0; i < cheeks.Length - 1; i++)
                {
                    void Skin(float x, float y, float u, float v, Alloy coat, Vector3 facing) =>
                        b.Quad(Cheek(i, x, y), Cheek(i + 1, x, y), Cheek(i + 1, u, v), Cheek(i, u, v), coat, facing);
                    Skin(.12f, .71f, .38f, 1, f.Plate, Vector3.up - outward);
                    Skin(.38f, 1, .67f, .91f, i == 1 ? f.Stripe : armor, Vector3.up);
                    Skin(.67f, .91f, .73f, .85f, f.Edge, Vector3.up);
                    Skin(.73f, .85f, 1, .36f, i == 2 ? f.Carbon : i == 1 ? f.Stripe : f.Plate, outward + Vector3.up);
                    Skin(1, .36f, .88f, -.11f, Joint, outward);
                    Skin(.88f, -.11f, .16f, -.22f, f.Carbon, Vector3.down);
                }

                Vector3 ArrayPoint(float t, float depth)
                {
                    var a = Vector3.Lerp(Cheek(2, .73f, .85f), Cheek(3, .73f, .85f), t);
                    var c = Vector3.Lerp(Cheek(2, 1, .36f), Cheek(3, 1, .36f), t);
                    return Vector3.Lerp(a, c, depth) + (outward + Vector3.up) * .0015f;
                }
                for (int slot = 0; slot < 5; slot++)
                {
                    float t = slot * .19f + .034f;
                    b.Quad(ArrayPoint(t, .12f), ArrayPoint(t + .167f, .12f),
                        ArrayPoint(t + .191f, .87f), ArrayPoint(t + .024f, .87f), Glass.Shade(1.57f), outward);
                    b.Tube(ArrayPoint(t, .06f), ArrayPoint(t + .027f, .93f), .005f, .004f, slot == 0 ? f.Edge : Steel, 6);
                }
                b.Tube(ArrayPoint(.844f, .27f), ArrayPoint(.928f, .27f), .006f, .006f, f.Core, 6);
            }

            const float hatch = -.343f;
            b.Tube(V(0, .142f, hatch), V(0, .171f, hatch), .074f, .067f, Joint, 12, f.Carbon);
            b.Tube(V(0, .17f, hatch), V(0, .178f, hatch), .057f, .054f, f.Edge, 12, f.Badge);
            b.Tube(V(0, .177f, hatch), V(0, .184f, hatch), .044f, .041f, Steel, 12, armor);
            b.Tube(V(-.03f, .18f, hatch - .05f), V(.03f, .18f, hatch - .05f), .009f, .009f, Joint, 8, f.Edge);
            b.Box(0, hatch, .026f, .006f, .183f, .192f, f.Edge);
            b.Post(0, hatch, .184f, .196f, .011f, Steel);
        }
    }
}
