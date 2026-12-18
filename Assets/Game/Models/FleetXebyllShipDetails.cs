using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // A shallow ceramic brow wraps around the forward windows. Two swept
        // stiffeners run back to the mast, leaving the centre free for optics.
        static void XebyllBridgeRoof(Forge b, Finish f, float z, float top, float w, float length, float depth)
        {
            b.Shell(0, FieldBronze, f.Plate, .55f,
                (top - depth - .002f, z, w * .97f, length * .97f),
                (top - depth * .56f, z + .005f, w, length * 1.02f),
                (top, z, w * .904f, length * .903f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * w * .76f, top - .005f, z - length * .72f),
                    V(s * w * .96f, top + .027f, z + length * .22f),
                    V(s * w * .31f, top - .005f, z + length * .91f),
                    .019f, .011f, f, BroodBronze, blunt: .59f);
            }
        }

        private void SmeltstormSuperstructure(Design design, Finish f, float deck, float rail)
        {
            var b = design.Hull;
            // Carry the launcher on the same armored deck as the bridge.
            const float gallery = BreakPulseGallery, sill = gallery + .084f, roof = sill + .039f;
            Deckhouse(b, f.Plate, Steel, (deck - .009f, -.086f, .167f, .764f),
                (gallery, -.051f, .145f, .671f));
            b.Hull(Chamfer, 0, -.051f, .165f, .686f, gallery - .016f, gallery, Joint, f.Edge);

            // Swept bridge wings and a bronze visor over the angled glazing.
            Deckhouse(b, f.Plate, Steel, (gallery, .014f, .141f, .224f),
                (sill, .033f, .166f, .174f));
            Deckhouse(b, FieldGlass, Joint, (sill, .033f, .166f, .174f),
                (roof, .042f, .171f, .183f));
            XebyllBridgeRoof(b, f, .042f, roof + .013f, .184f, .193f, .013f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .04f, sill, .207f), V(i * .041f, roof, .225f), .004f, .004f, Steel, 4);

            Deckhouse(b, f.Plate, Steel, (gallery, -.247f, .115f, .139f),
                (roof + .025f, -.29f, .069f, .071f));
            GeuForemast(design, f, V(0, roof + .025f, -.29f), .129f);

            // Raked exhaust casing with separate port and starboard grilles.
            float lip = gallery + .069f;
            Deckhouse(b, f.Plate, Steel, (gallery, -.535f, .131f, .161f),
                (lip, -.598f, .114f, .121f));
            b.Hull(Chamfer, 0, -.598f, .119f, .125f, lip - .014f, lip, FieldBronze, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .157f, -.604f, -.17f, gallery, rail);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .166f, sill, .033f + i * .061f),
                        V(s * .171f, roof, .042f + i * .065f), .004f, .004f, Steel, 4);
                b.Box(s * .051f, -.598f, .043f, .095f, lip, lip + .005f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .051f, -.598f + i * .036f, .044f, .005f, lip + .005f, lip + .012f, Steel);
            }

            Deckhouse(b, f.Plate, Steel, (deck - .007f, -.902f, .146f, .179f),
                (deck + .079f, -.911f, .119f, .124f));
            b.Hull(Chamfer, 0, -.911f, .119f, .124f, deck + .079f, deck + .108f, FieldGlass, Joint);
            b.Hull(Chamfer, 0, -.911f, .134f, .134f, deck + .108f, deck + .12f, FieldBronze, f.Edge);
        }

        // Smeltstorm
        static void XebyllSmeltstormDetails(Forge b, Finish f)
        {
            // A pair of swept hydrofoils carries the pursuit hull on webbed, mineralized ribs.
            Alloy nacre = FieldBronze;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                var rays = new[]
                {
                    (root: At(.239f, .118f, .386f), bend: At(.638f, .328f, -.042f), tip: At(.629f, .043f, -.968f)),
                    (root: At(.263f, .106f, .114f), bend: At(.455f, .314f, -.212f), tip: At(.472f, .054f, -.821f)),
                    (root: At(.266f, .085f, -.05f), bend: At(.318f, .204f, -.32f), tip: At(.296f, .066f, -.976f))
                };
                Vector3 Web(int ray, int step, float face)
                {
                    float t = step / 6f, u = 1 - t;
                    var r = rays[ray];
                    return u * u * r.root + 2 * u * t * r.bend + t * t * r.tip
                        + Vector3.up * (face * (.005f + .013f * u));
                }
                for (int j = 0; j < 3; j++)
                {
                    var r = rays[j];
                    b.Rib(r.root, r.bend, r.tip, j == 0 ? .076f : .045f, j == 0 ? .068f : .043f,
                        f, j == 0 ? nacre : j == 1 ? FieldBronze : f.Stripe, blunt: .29f);
                    if (j == 2) break;
                    for (int i = 0; i < 6; i++)
                    {
                        Alloy skin = i == 3 ? f.Stripe : i == 5 ? f.Carbon : FieldGlass.Shade(.76f + .15f * j);
                        b.Quad(Web(j, i, 1), Web(j, i + 1, 1), Web(j + 1, i + 1, 1), Web(j + 1, i, 1), skin, Vector3.up);
                        b.Quad(Web(j, i, -1), Web(j, i + 1, -1), Web(j + 1, i + 1, -1), Web(j + 1, i, -1), f.Carbon, Vector3.down);
                    }
                    b.Quad(Web(j, 6, 1), Web(j + 1, 6, 1), Web(j + 1, 6, -1), Web(j, 6, -1), FieldBronze, Vector3.back);
                    for (int i = 3; i <= 5; i++)
                        b.Tube(Web(j, i, 1), Web(j + 1, i, 1), .011f, .006f, i == 3 ? nacre : FieldTrim, 6);
                }

                for (int k = -1; k <= 1; k++)
                {
                    float z = -1.001f + .109f * k;
                    b.Rib(At(.271f, .112f, z + .09f), At(.247f, .333f, z + .064f),
                        At(.149f - .029f * k * k, .427f, z), .057f, .055f, f,
                        k == 0 ? nacre : FieldBronze, Vector3.right * side, .48f);
                }
                b.Tube(At(.213f, .269f, -1.001f), At(.273f, .294f, -1.001f), .05f, .037f, Joint, 10, FieldGlass);
                b.Tube(At(.266f, .291f, -1.001f), At(.279f, .297f, -1.001f), .022f, .015f, FieldBronze, 8, Hot);
            }
        }

        private void BlackCalderaSuperstructure(Design design, Finish f, float deck, float rail)
        {
            var b = design.Hull;
            // The armored citadel joins the two raised secondary gun platforms.
            float gallery = deck + .151f, sill = gallery + .111f, roof = sill + .044f;
            Deckhouse(b, f.Plate, Steel, (deck - .008f, -.294f, .221f, .568f),
                (gallery, -.299f, .194f, .511f));
            b.Hull(Chamfer, 0, -.299f, .213f, .522f, gallery - .012f, gallery + .009f, Joint, f.Edge);

            // Forward-sloping bridge glass, with an overhanging visor and wing walks.
            Deckhouse(b, f.Plate, Steel, (gallery, -.022f, .174f, .197f),
                (sill, -.033f, .154f, .167f));
            Deckhouse(b, FieldGlass, Joint, (sill, -.033f, .154f, .167f),
                (roof, -.026f, .164f, .176f));
            XebyllBridgeRoof(b, f, -.026f, roof + .014f, .178f, .189f, .014f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .039f, sill, .134f), V(i * .042f, roof, .15f), .004f, .004f, Steel, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuCatwalk(b, s * .207f, -.681f, .098f, gallery + .009f, rail);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(s * .154f, sill, -.033f + i * .06f),
                        V(s * .164f, roof, -.026f + i * .063f), .004f, .004f, Steel, 4);
            }

            // One radar mast serves both the bridge and the aft observation slit.
            Deckhouse(b, f.Plate, Steel, (gallery, -.294f, .143f, .139f),
                (roof + .054f, -.316f, .078f, .071f));
            GeuForemast(design, f, V(0, roof + .054f, -.316f), .118f);
            b.Hull(Chamfer, 0, -.737f, .132f, .068f, gallery + .007f, gallery + .049f, f.Plate, Steel);
            b.Hull(Chamfer, 0, -.737f, .128f, .067f, gallery + .048f, gallery + .076f, FieldGlass, Joint);
            b.Hull(Chamfer, 0, -.737f, .14f, .075f, gallery + .075f, gallery + .086f, FieldBronze, f.Edge);

            // Twin exhaust channels share a raked casing between the stations.
            float lip = gallery + .157f;
            Deckhouse(b, f.Plate, Joint, (gallery, -.546f, .157f, .111f),
                (lip, -.581f, .124f, .081f));
            b.Hull(Chamfer, 0, -.581f, .129f, .086f, lip - .014f, lip + .004f, f.Stripe, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .055f, -.581f, .047f, .065f, lip + .003f, lip + .009f, Dark);
                for (int i = -2; i <= 2; i++)
                    b.Box(s * .055f, -.581f + i * .025f, .048f, .004f, lip + .008f, lip + .015f, Steel);
            }
        }

        // Black Caldera
        static void XebyllBlackCalderaDetails(Design design, Forge b, Finish f)
        {
            // Five swept gill covers protect each diver bay. The amber pressure ports
            // follow the shoulder of the shell, leaving the inspection glass exposed.
            var nacre = FieldBronze;
            var amber = Steel;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Rib(At(.51f, .118f, .736f), At(.791f, .285f, .136f), At(.617f, .117f, -1.126f),
                    .083f, .085f, f, FieldBronze, Vector3.up, .42f);
                for (int i = -2; i <= 2; i++)
                {
                    float x = .69f - .011f * i * i;
                    float z = -.178f - .226f * i;
                    float lift = .337f - .039f * i * i;
                    float rake = .311f - .024f * i * i;
                    float y = .154f + lift;
                    Alloy band = i == -1 ? f.Stripe : nacre;
                    b.Shell(side * x, f.Carbon, f.Plate.Shade(1.31f), .782f,
                        (.062f, z + .019f, .09f, .081f),
                        (.154f, z, .113f, .113f),
                        (.154f + .33f * lift, z - .135f * rake, .103f, .116f),
                        (.154f + .71f * lift, z - .466f * rake, .071f, .086f),
                        (y - .029f, z - .81f * rake, .044f, .057f));
                    b.Shell(side * x, FieldBronze, band, .81f,
                        (y - .048f, z - .74f * rake, .051f, .066f),
                        (y - .024f, z - .84f * rake, .047f, .058f),
                        (y, z - rake, .027f, .034f),
                        (y + .014f, z - 1.09f * rake, .011f, .012f));
                    b.Tube(At(x + .102f, .154f + .33f * lift, z - .135f * rake),
                        At(x + .07f, .154f + .71f * lift, z - .466f * rake), .017f, .006f, band, 6);
                    b.Roller(design.Profile, At(x + .075f, .165f, z), At(x + .13f, .165f, z),
                        .073f, .061f, FieldBronze, 12, Dark);
                    b.Roller(design.Profile, At(x + .127f, .165f, z), At(x + .136f, .165f, z),
                        .042f, .031f, Glass, 10, i == 0 ? amber : FieldGlass);
                }
                b.Rib(At(.466f, .159f, .916f), At(.661f, .359f, .521f), At(.692f, .269f, .218f),
                    .102f, .079f, f, nacre, Vector3.up, .38f);
            }

            // The offset return vent forms a dark crater with a ring of curled vanes.
            const float cx = .195f, cz = -.916f;
            float aspect = design.Profile.x / design.Profile.z;
            Vector3 Lip(float angle, float radius, float y) =>
                V(cx + Mathf.Cos(angle) * radius, y, cz + Mathf.Sin(angle) * radius * aspect);
            b.Loft(cx, Joint, f.Plate, .726f,
                (-1.355f, .22f, .086f, .035f), (-1.136f, .242f, .162f, .08f),
                (cz, .251f, .191f, .11f), (-.654f, .237f, .152f, .094f), (-.44f, .217f, .069f, .042f));
            b.Shell(cx, f.Carbon, FieldBronze, 1,
                (.248f, cz, .144f, .107f), (.326f, cz, .185f, .185f * aspect),
                (.403f, cz, .152f, .152f * aspect));
            b.Hull(Circle12, cx, cz, .146f, .146f * aspect, .39f, .412f, FieldBronze, amber, .07f);
            b.Hull(Circle12, cx, cz, .106f, .106f * aspect, .405f, .421f, Joint, Dark, .04f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * .2f;
                b.Rib(Lip(a, .158f, .27f), Lip(a + .27f, .249f, .405f), Lip(a + .57f, .127f, .454f),
                    .049f, .031f, f, i % 5 == 0 ? f.Stripe : nacre, V(Mathf.Cos(a), .31f, Mathf.Sin(a)), .52f);
            }
            b.Hull(Circle8, cx, cz, .058f, .058f * aspect, .417f, .433f, FieldBronze, Glass);
            b.Hull(Circle8, cx, cz, .027f, .027f * aspect, .428f, .437f, Glass, amber);
        }

        // Soot Brood
        static void XebyllSootBroodDetails(Forge b, Finish f)
        {
            // Each cultivation cell drains into a hooded gill below the flight deck.
            var nacre = FieldBronze;
            var lagoon = FieldGlass;
            for (int i = -2; i <= 2; i++)
            {
                float z = i * .386f;
                float x = -.628f + .011f * i * i;
                b.Loft(x, Joint, f.Carbon, .76f,
                    (z - .187f, .124f, .053f, .057f), (z - .113f, .135f, .095f, .083f),
                    (z + .056f, .135f, .111f, .086f), (z + .178f, .143f, .047f, .052f));
                b.Rib(V(-.488f, .159f, z + .145f), V(x - .174f, .256f, z + .057f),
                    V(x - .073f, .096f, z - .18f), .068f, .047f, f, FieldBronze, Vector3.left, .58f);
                b.Tube(V(-.527f, .219f, z + .071f), V(x, .224f, z + .027f), .029f, .035f, FieldRubber);
                b.Hull(Carapace, x, z - .027f, .063f, .127f, .192f, .244f, FieldBronze, lagoon, .16f, 13);
                b.Rib(V(-.505f, .205f, z + .148f), V(x - .092f, .382f, z + .057f),
                    V(x - .064f, .217f, z - .178f), .054f, .039f, f, i == 0 ? f.Stripe : nacre,
                    V(-.44f, 1, 0), .44f);
                for (int j = 0; j < 3; j++)
                {
                    float aft = z - j * .051f;
                    b.Tube(V(x + .041f, .242f, aft + .009f), V(x - .04f, .248f, aft - .022f),
                        .011f, .007f, j == 0 ? nacre : FieldBronze, 6);
                }
                b.Tube(V(-.531f, .16f, z - .137f), V(-.546f, .251f, z - .137f),
                    .023f, .016f, Dark, 8, Hot);
            }

            // Raked landing-control gallery with a hooded light array facing the approach.
            const float island = .426f;
            b.Shell(island, f.Carbon, f.Plate, .83f,
                (.161f, -.926f, .164f, .392f), (.268f, -.932f, .137f, .322f),
                (.374f, -.988f, .094f, .212f), (.444f, -1.046f, .106f, .155f));
            b.Hull(Carapace, island, -1.027f, .15f, .214f, .403f, .437f, FieldBronze, nacre, .061f);
            b.Hull(Carapace, island, -1.027f, .139f, .198f, .433f, .483f, lagoon, Glass, .039f);
            b.Hull(Carapace, island, -1.027f, .154f, .218f, .478f, .502f, Joint, f.Plate, .056f);
            b.Loft(island, FieldBronze, f.Plate, .8f, (-1.234f, .497f, .054f, .013f),
                (-1.146f, .506f, .107f, .047f), (-1.037f, .498f, .12f, .058f),
                (-.839f, .487f, .04f, .019f));
            for (int i = 0; i < Carapace.Length; i++)
            {
                Vector2 point = Carapace[i];
                b.Post(island + .138f * point.x, -1.027f + .197f * point.y, .432f, .487f, .005f, FieldBronze);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Rib(V(island + side * .089f, .192f, -.633f), V(island + side * .159f, .371f, -.752f),
                    V(island + side * .101f, .422f, -1.013f), .047f, .039f, f, nacre, V(side, 1, 0), .65f);
                b.Rib(V(island + side * .026f, .487f, -.858f), V(island + side * .152f, .619f, -1.124f),
                    V(island + side * .058f, .513f, -1.257f), .034f, .032f, f, nacre, Vector3.up, .46f);
                b.Tube(V(island + side * .083f, .243f, -1.188f), V(island + side * .074f, .418f, -1.178f),
                    .03f, .019f, FieldBronze);
                b.Box(island + side * .031f, -1.111f, .012f, .04f, .53f, .558f, f.Stripe, -side * 22);
            }
            b.Hull(Chamfer, island, -1.23f, .068f, .032f, .401f, .493f, FieldBronze, nacre, .1f);
            b.Box(island, -1.261f, .056f, .007f, .411f, .478f, Dark);
            for (int row = -1; row <= 1; row++)
                b.Box(island, -1.27f, row == 0 ? .047f : .026f, .006f,
                    .438f + row * .021f, .45f + row * .021f, row == 0 ? f.Core : FieldTrim);
        }

        private void CoilbackSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Broad bridge wings overlook the forward battery. The tracking
            // faces have their own outboard mounts aft of the mast.
            float sill = deck + .157f, roof = sill + .058f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .037f, .201f, .349f),
                (sill, .016f, .164f, .293f));
            b.Hull(Chamfer, 0, .159f, .232f, .162f, sill - .023f, sill, f.Edge, Steel);
            Deckhouse(b, FieldGlass, Joint, (sill, .159f, .196f, .135f),
                (roof, .172f, .206f, .145f));
            XebyllBridgeRoof(b, f, .172f, roof + .018f, .219f, .158f, .018f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .049f, sill, .294f), V(i * .051f, roof, .317f), .005f, .005f, FieldBronze, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .196f, sill, .159f + i * .085f),
                        V(side * .206f, roof, .172f + i * .085f), .005f, .005f, FieldBronze, 4);
                RadioWhip(b, V(side * .174f, roof + .018f, .095f), .144f);
            }
            SightHead(b, f, V(0, roof + .018f, .231f), .065f);
            Deckhouse(b, f.Plate, Steel, (sill - .005f, -.119f, .132f, .138f),
                (roof + .098f, -.162f, .075f, .078f));
            GeuForemast(design, f, V(0, roof + .098f, -.162f), .181f);

            // Twin exhaust trunks share a low intake casing between the arrays.
            b.Hull(Chamfer, 0, -.671f, .171f, .329f, deck - .006f, deck + .074f, f.Plate, Steel);
            for (int i = 0; i < 2; i++)
            {
                float z = -.503f - i * .305f, lip = deck + .214f - i * .036f;
                Deckhouse(b, f.Plate, Steel, (deck + .07f, z, .147f, .135f),
                    (lip, z - .066f, .116f, .091f));
                b.Hull(Chamfer, 0, z - .066f, .121f, .096f, lip - .011f, lip + .006f, f.Stripe, Steel);
                b.Hull(Chamfer, 0, z - .066f, .119f, .094f, lip + .005f, lip + .036f, Joint, Dark);
                for (int j = -2; j <= 2; j++)
                    b.Box(0, z - .066f + j * .031f, .099f, .005f, lip + .035f, lip + .042f, Steel);
            }
        }

        // Coilback
        static void XebyllCoilbackDetails(Forge b, Finish f)
        {
            // Spiral scutes shield the coolant jackets below the two raised swivels.
            void Jacket(float x, float z, float r, float height)
            {
                float Level(float t) => .183f + height * t;
                b.Shell(x, f.Carbon, FieldGlass, 1,
                    (.17f, z, 1.06f * r, 1.06f * r), (Level(.19f), z, 1.1f * r, 1.1f * r),
                    (Level(.41f), z, 1.055f * r, 1.055f * r), (Level(.87f), z, 1.055f * r, 1.055f * r));
                b.Shell(x, FieldBronze, f.Plate, 1,
                    (Level(.82f), z, 1.046f * r, 1.046f * r), (Level(.9f), z, 1.08f * r, 1.08f * r),
                    (Level(1), z, .957f * r, .957f * r));
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + .5f) * Mathf.PI * .25f;
                    Vector3 radial = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Vector3 tangent = V(radial.z, 0, -radial.x);
                    Vector3 At(float t, float reach, float offset) =>
                        V(x, Level(t), z) + r * (reach * radial + offset * tangent);
                    b.Rib(At(.82f, .97f, -.18f), At(.53f, 1.4f, -.06f), At(.13f, 1, .355f),
                        .331f * r, .134f * r, f, i % 4 == 0 ? f.Stripe : f.Badge, radial, .235f);
                    if (i % 2 == 0)
                        b.Tube(At(.52f, .98f, .406f), At(.63f, .98f, .406f),
                            .033f * r, .022f * r, Hot, 6);
                }
            }
            Jacket(.094f, .767f, .262f, .319f);
            Jacket(-.189f, -.899f, .215f, .145f);

            // The heat exchanger sweeps aft along the open starboard passage.
            const float sail = .216f;
            b.Hull(Carapace, sail, -.552f, .116f, .258f, .166f, .241f, Joint, FieldBronze);
            b.Shell(sail, FieldGlass, FieldGlass, .94f,
                (.228f, -.535f, .083f, .197f), (.303f, -.515f, .069f, .176f),
                (.485f, -.564f, .043f, .127f), (.628f, -.661f, .025f, .088f),
                (.678f, -.736f, .011f, .029f));
            b.Rib(V(sail, .226f, -.36f), V(sail, .616f, -.37f), V(sail, .683f, -.757f),
                .058f, .047f, f, f.Badge, Vector3.forward, .26f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 outside = Vector3.right * s;
                for (int i = 0; i < 3; i++)
                {
                    float z = -.418f - i * .114f;
                    b.Rib(V(sail + s * .071f, .22f, z), V(sail + s * .096f, .48f - i * .044f, z + .032f),
                        V(sail + s * .014f, .642f - i * .071f, -.636f - i * .026f),
                        .049f, .025f, f, i == 1 ? f.Stripe : FieldBronze, outside, .247f);
                }
                b.Tube(V(sail + s * .092f, .238f, -.493f), V(sail + s * .09f, .245f, -.462f),
                    .009f, .007f, f.Core, 6);
            }
        }

        private void BlackSpumeSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // Armored command deck with a reverse-raked wheelhouse above the gun deck.
            float sill = deck + .151f, top = sill + .051f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .316f, .179f, .346f),
                (sill - .009f, .304f, .148f, .271f));
            b.Hull(Chamfer, 0, .436f, .193f, .163f, sill - .025f, sill, f.Edge, Steel);
            Deckhouse(b, FieldGlass, Joint, (sill, .436f, .158f, .129f),
                (top, .448f, .167f, .136f));
            XebyllBridgeRoof(b, f, .448f, top + .017f, .18f, .15f, .017f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .041f, sill, .565f), V(i * .043f, top, .584f), .005f, .005f, FieldBronze, 4);
            for (int side = -1; side <= 1; side += 2)
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .158f, sill, .436f + i * .08f),
                        V(side * .167f, top, .448f + i * .08f), .005f, .005f, FieldBronze, 4);
            SightHead(b, f, V(.072f, top + .017f, .49f), .071f);
            RadioWhip(b, V(-.072f, top + .017f, .46f), .221f, .031f);

            Deckhouse(b, f.Plate, Steel, (sill - .02f, .172f, .129f, .121f),
                (top + .082f, .137f, .067f, .069f));
            GeuForemast(design, f, V(0, top + .082f, .137f), .181f);

            // Two separately ducted uptakes step down aft of the radio room.
            for (int i = 0; i < 2; i++)
            {
                float z = -.49f - i * .347f, cap = deck + .21f - i * .043f;
                Deckhouse(b, f.Plate, Steel, (deck - .005f, z, .151f, .16f),
                    (cap, z - .073f, .103f, .098f));
                b.Hull(Chamfer, 0, z - .073f, .108f, .103f, cap - .012f, cap + .009f, f.Stripe, Steel);
                b.Hull(Chamfer, 0, z - .073f, .106f, .101f, cap + .008f, cap + .037f, Joint, Dark);
                for (int j = -2; j <= 2; j++)
                    b.Box(0, z - .073f + j * .032f, .09f, .005f, cap + .036f, cap + .043f, Steel);
            }
        }

        // Black Spume
        static void XebyllBlackSpumeDetails(Design design, Forge b, Finish f)
        {
            // The salvage press hangs from three shell arches above the open stern conveyor.
            b.Loft(0, FieldBronze, f.Plate, .79f,
                (-.875f, .385f, .041f, .029f), (-.749f, .442f, .086f, .056f),
                (-.561f, .522f, .103f, .064f), (-.372f, .602f, .103f, .064f),
                (-.262f, .613f, .053f, .041f), (-.223f, .58f, .026f, .018f));
            b.Rib(V(0, .628f, -.278f), V(0, .722f, -.382f), V(0, .433f, -.836f),
                .049f, .032f, f, f.Badge, blunt: .39f);
            for (int i = 0; i < 3; i++)
            {
                float z = -.372f - .1885f * i;
                float y = .602f - .08f * i;
                b.Tube(V(0, y - .029f, z), V(0, y - .11f, z), .081f, .068f, Joint, 10);
                b.Roller(design.Profile, V(-.119f, y - .116f, z), V(.119f, y - .116f, z),
                    .063f, .063f, FieldGlass, 10, FieldBronze);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 At(float x, float h, float offset) => V(s * x, h, z + offset);
                    b.Rib(At(.385f, .168f, .162f), At(.462f, y + .034f, .125f), At(.042f, y, 0),
                        .083f, .058f, f, i == 1 ? f.Stripe : f.Badge, V(s * .68f, .78f, 0), .58f);
                    b.Rib(At(.37f, .233f, .15f), At(.359f, y - .038f, .035f), At(.108f, y - .116f, 0),
                        .036f, .031f, f, FieldTrim, blunt: .66f);
                    b.Roller(design.Profile, At(.349f, .216f, .156f), At(.453f, .216f, .156f),
                        .104f, .083f, FieldBronze, 12, Dark);
                    b.Roller(design.Profile, At(.448f, .216f, .156f), At(.466f, .216f, .156f),
                        .062f, .044f, Steel, 10, FieldGlass);
                    b.Roller(design.Profile, At(.46f, .216f, .156f), At(.471f, .216f, .156f),
                        .02f, .014f, Joint, 8, Hot);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Axle(float x) => V(s * x, .428f, -1.112f);
                b.Roller(design.Profile, Axle(.076f), Axle(.208f), .064f, .064f, FieldRubber, 12);
                for (int i = 0; i < 4; i++)
                {
                    float x = .077f + .04f * i;
                    b.Roller(design.Profile, Axle(x), Axle(x + .012f), .08f, .075f,
                        i == 0 ? f.Badge : FieldBronze, 12);
                }
                b.Roller(design.Profile, Axle(.215f), Axle(.308f), .091f, .083f, f.Plate, 12, f.Stripe);
                b.Roller(design.Profile, Axle(.306f), Axle(.322f), .055f, .049f, Joint, 10, FieldGlass);
                b.Rib(V(s * .378f, .193f, -.706f), V(s * .38f, .447f, -.979f), Axle(.254f),
                    .056f, .042f, f, f.Badge, blunt: .64f);
            }
        }

        // Siltfin
        private void SiltfinSuperstructure(Design design, Finish f, float deck)
        {
            var b = design.Hull;
            // The bridge wings and their stays in FrigateOutfit meet the sill and lower yard.
            const float sill = .562f, bridge = .448f, mast = .219f;
            Deckhouse(b, f.Plate, Steel, (deck - .006f, .319f, .241f, .348f),
                (sill - .018f, .302f, .184f, .268f));
            b.Hull(Chamfer, 0, bridge, .246f, .179f, sill - .027f, sill, f.Edge, Steel, .04f);
            Deckhouse(b, FieldGlass, Joint, (sill, bridge, .196f, .131f),
                (.616f, bridge + .009f, .207f, .143f));
            XebyllBridgeRoof(b, f, bridge + .009f, .636f, .222f, .158f, .02f);
            for (int i = -3; i <= 3; i++)
                b.Tube(V(i * .051f, sill, .579f), V(i * .054f, .616f, .6f), .005f, .005f, FieldBronze, 4);
            SightHead(b, f, V(.1f, .636f, .507f), .071f);
            RadioWhip(b, V(-.1f, .636f, .467f), .221f, .031f);

            Deckhouse(b, f.Plate, Steel, (.535f, .195f, .126f, .104f), (.66f, mast, .063f, .066f));
            GeuForemast(design, f, V(0, .66f, mast), .181f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .147f, .54f, .104f), V(0, .78f, mast), .016f, .007f, Steel, 6);
                for (int i = -1; i <= 1; i++)
                    b.Tube(V(side * .196f, sill, bridge + i * .078f),
                        V(side * .207f, .616f, bridge + .009f + i * .085f), .005f, .005f, FieldBronze, 4);
            }

            // A common intake trunk feeds two stepped, aft-raked funnels.
            Deckhouse(b, f.Plate, Steel, (deck - .005f, -.607f, .216f, .422f),
                (.415f, -.636f, .182f, .385f));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                {
                    float vent = -.353f - i * .105f;
                    b.Tube(V(side * .214f, deck + .012f, vent), V(side * .185f, .409f, vent - .046f),
                        .016f, .012f, FieldBronze, 4);
                }
            for (int i = 0; i < 2; i++)
            {
                float z = -.526f - i * .341f, lip = .559f - i * .054f;
                Deckhouse(b, f.Plate, Joint, (.41f, z + .075f, .167f, .146f),
                    (lip, z, .122f, .091f));
                b.Hull(Chamfer, 0, z, .125f, .094f, lip - .004f, lip + .02f, f.Stripe, Steel, 0);
                b.Hull(Chamfer, 0, z, .129f, .097f, lip + .019f, lip + .046f, Joint, Dark, .06f);
                for (int j = -2; j <= 2; j++)
                    b.Box(0, z + j * .031f, .112f, .004f, lip + .045f, lip + .052f, Steel);
            }
        }

        static void XebyllSiltfinDetails(Design design, Forge b, Finish f)
        {
            // Paired sonar fans fold back from the waterline, clear of both swivels.
            var nacre = FieldBronze;
            void Collar(float x, float z, float r, float y)
            {
                b.Hull(Circle12, x, z, r, r, y - .041f, y + .023f, FieldBronze, nacre, .043f);
                b.Hull(Circle12, x, z, r + .003f, r + .003f, y - .016f, y + .005f, FieldGlass, nacre, .035f);
            }
            Collar(-.082f, .632f, .249f, .248f);
            Collar(-.101f, -.76f, .198f, .294f);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                b.Loft(s * .296f, f.Carbon, FieldBronze, .86f,
                    (-.713f, .11f, .015f, .026f), (-.482f, .117f, .056f, .075f),
                    (.044f, .127f, .068f, .092f), (.265f, .12f, .06f, .077f), (.389f, .113f, .015f, .025f));

                Vector3 Foot(int i) => At(.305f, .148f, .276f - .171f * i);
                Vector3 Crest(int i) => At(.46f - .033f * i, .437f - .057f * i, -.193f - .099f * i);
                Vector3 Bow(int i) => At(.381f - .016f * i, .424f - .058f * i, .152f - .151f * i);
                Vector3 RayPoint(int i, float t)
                {
                    float u = 1 - t;
                    return u * u * Foot(i) + 2 * u * t * Bow(i) + t * t * Crest(i);
                }

                Vector3 upper = At(-.85f, .54f, 0);
                for (int i = 0; i <= 4; i++)
                {
                    float r = i == 0 ? .045f : .019f;
                    b.Rib(Foot(i), Bow(i), Crest(i), r, .83f * r, f,
                        i == 0 ? nacre : FieldTrim, Vector3.up, .34f);
                    if (i == 4) break;
                    for (int j = 0; j < 3; j++)
                    {
                        float a = j / 3f, c = (j + 1) / 3f;
                        Vector3 p = RayPoint(i, a), q = RayPoint(i, c);
                        Vector3 v = RayPoint(i + 1, a), w = RayPoint(i + 1, c);
                        Alloy skin = j == 2 && i == 1 ? f.Stripe : FieldGlass.Shade(1.31f - .17f * j);
                        b.Quad(p, q, w, v, skin, upper);
                        b.Quad(p, q, w, v, skin.Shade(.86f), -upper);
                    }
                    b.Tube(Crest(i), Crest(i + 1), .012f, .008f, i < 2 ? nacre : FieldBronze, 6);
                }
                for (int i = 0; i < 3; i++)
                {
                    Vector3 socket = At(.339f, .119f, .215f - .217f * i);
                    Vector3 rim = socket + At(.041f, .012f, 0);
                    b.Roller(design.Profile, socket, rim, .055f, .04f, FieldBronze, 10, Glass);
                    b.Roller(design.Profile, rim - At(.004f, 0, 0), rim + At(.009f, .003f, 0),
                        .028f, .019f, Dark, 8, i == 0 ? Hot : FieldTrim);
                }
            }
        }

        // Ash Borough
        static void XebyllAshBoroughDetails(Forge b, Finish f)
        {
            // Four pairs of flush cooling ports flank the launch vault.
            var nacre = BroodBronze;
            var lagoon = BroodTeal;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Side(float x, float y, float z) => V(s * x, y, z);
                for (int i = 0; i < 4; ++i)
                {
                    float z = .085f - .243f * i;
                    float x = .329f * s;
                    b.Hull(Carapace, x, z, .091f, .12f, .162f, .253f, FieldBronze, f.Carbon, .17f);
                    b.Hull(Carapace, x, z, .061f, .088f, .25f, .26f, Joint, lagoon, .085f);
                    b.Rib(Side(.223f, .289f, z + .14f), Side(.381f, .33f, z + .057f),
                        Side(.427f, .132f, z - .059f), .042f, .028f, f, nacre, Side(.72f, 1, 0), .58f);
                }
                b.Rib(Side(.114f, .277f, .321f), Side(.387f, .496f, -.186f), Side(.136f, .252f, -.698f),
                    .061f, .057f, f, nacre, blunt: .37f);
                b.Rib(Side(.111f, .224f, 1.318f), Side(.277f, .359f, .919f), Side(.113f, .27f, .283f),
                    .084f, .066f, f, FieldBronze, blunt: .39f);
                b.Loft(s * .259f, Dark, lagoon, .91f,
                    (.741f, .206f, .033f, .027f), (.932f, .212f, .068f, .05f),
                    (1.086f, .201f, .046f, .038f), (1.161f, .184f, .016f, .019f));
                b.Rib(Side(.161f, .235f, -.606f), Side(.318f, .339f, -.862f), Side(.083f, .166f, -1.361f),
                    .077f, .066f, f, FieldBronze, blunt: .34f);
                for (int j = 0; j < 2; ++j)
                {
                    float z = .007f - .389f * j;
                    for (int k = -1; k <= 1; ++k)
                    {
                        float x = (k == 0 ? .17f : .123f) * s;
                        float latch = z + k * .118f;
                        float angle = k * s * -45;
                        b.Hull(Chamfer, x, latch, .036f, .023f, .346f, .38f, Dark, FieldBronze, .2f, angle);
                        b.Box(x, latch, .022f, .009f, .378f, .384f, k == 0 ? f.Stripe : nacre, angle);
                    }
                }
            }
            b.Shell(0, Joint, f.Plate, .96f, (.36f, -.382f, .122f, .122f),
                (.383f, -.382f, .111f, .106f), (.401f, -.382f, .081f, .081f));
            b.Hull(Carapace, 0, -.382f, .046f, .073f, .395f, .41f, Dark, FieldGlass);
            b.Tube(V(0, .41f, -.434f), V(0, .41f, -.329f), .009f, .003f, FieldTrim, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Carapace, s * .063f, -.189f, .029f, .034f, .349f, .372f, Joint, Dark);
                b.Post(s * .063f, -.189f, .37f, .379f, .014f, f.Core);
            }
        }

        // Tide Ear
        private void TideEarSuperstructure(Design design, Finish f, float floor, float deck)
        {
            var b = design.Hull;
            float gallery = floor + .126f;
            Deckhouse(b, f.Plate, Steel, (floor - .007f, .207f, .244f, .498f),
                (gallery, .19f, .196f, .449f));
            b.Hull(Chamfer, 0, .444f, .261f, .215f, gallery - .021f, gallery, Joint, f.Edge);
            GeuCab(b, f, 0, .456f, gallery, .232f, .176f, .098f, .042f);
            SightHead(b, f, V(.118f, gallery + .098f, .51f), .071f);
            RadioWhip(b, V(-.118f, gallery + .098f, .51f), .19f);

            // An open tripod carries the scanner above the bridge and its receiver panels.
            float platform = gallery + .188f;
            b.Tube(V(0, gallery, -.172f), V(0, platform, .023f), .034f, .021f, Steel, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .152f, gallery, .188f), V(side * .055f, platform, .074f),
                    .029f, .019f, f.Plate, 6);
                b.Box(side * .104f, .05f, .009f, .057f, platform - .017f, platform + .04f, Joint);
                b.Box(side * .114f, .05f, .003f, .047f, platform - .008f, platform + .031f, Steel);
            }
            b.Hull(Chamfer, 0, .05f, .104f, .086f, platform - .012f, platform + .012f, f.Plate, f.Edge);
            GeuForemast(design, f, V(0, platform + .012f, .05f), .181f);

            // A short exhaust trunk leaves the sonobuoy rack accessible from aft.
            Deckhouse(b, f.Plate, Joint, (floor, -.419f, .164f, .121f),
                (gallery + .041f, -.454f, .126f, .092f));
            for (int i = -2; i <= 2; i++)
                b.Box(0, -.454f + i * .029f, .096f, .01f, gallery + .041f, gallery + .048f, Dark);

            // Recessed transducer well with a split service hatch.
            b.Hull(Chamfer, 0, 1.129f, .157f, .225f, deck, deck + .031f, Joint, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(side * .064f, 1.129f, .061f, .173f, deck + .031f, deck + .042f, f.Plate);
                b.Box(side * .028f, 1.129f, .009f, .043f, deck + .042f, deck + .048f, Joint);
            }
        }

        static void XebyllTideEarDetails(Forge b, Finish f)
        {
            // Coiled resonators on the floats feed a line of waterline hydrophones.
            var nacre = FieldBronze;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 normal = At(.76f, .65f, 0);
                Vector3 down = At(.65f, -.76f, 0);
                Vector3 Ear(float depth) => At(.552f, .218f, -.092f) + normal * depth;
                b.Tube(Ear(-.122f), Ear(-.044f), .077f, .153f, f.Carbon, 16);
                b.Tube(Ear(-.046f), Ear(.027f), .153f, .18f, f.Plate, 16, FieldBronze);
                b.Tube(Ear(.026f), Ear(.054f), .171f, .154f, FieldBronze, 16, FieldGlass);
                b.Tube(Ear(.053f), Ear(.069f), .028f, .022f, Glass, 10, Hot);
                Vector3 Coil(float i)
                {
                    float angle = (i - 19) * Mathf.PI / 7;
                    float radius = .038f + .0061f * i;
                    return Ear(.057f) + radius * (Mathf.Cos(angle) * down + Mathf.Sin(angle) * Vector3.forward);
                }
                for (int i = 0; i < 22; i++)
                {
                    float r = .011f + .00088f * i;
                    Alloy shell = i < 6 ? FieldTrim : i == 12 || i == 17 ? f.Stripe : nacre;
                    b.Tube(Coil(i - .155f), Coil(i + 1.155f), r, r + .001f, shell, 7);
                }
                b.Rib(Coil(22), At(.699f, .198f, .312f), At(.525f, .062f, .564f),
                    .057f, .052f, f, nacre, normal, .39f);
                b.Rib(Ear(-.029f), At(.503f, .294f, -.417f), At(.517f, .061f, -.573f),
                    .081f, .049f, f, f.Stripe, Vector3.up, .41f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 socket = At(.586f, .045f, .324f - i * .092f);
                    b.Tube(socket, socket + normal * .068f, .05f, .042f, FieldBronze, 10, nacre);
                    b.Tube(socket + normal * .067f, socket + normal * .081f,
                        .034f, .028f, Glass, 10, i == 0 ? FieldTrim : FieldGlass);
                }
                b.Rib(At(.058f, .169f, .897f), At(.182f, .285f, .562f), At(.065f, .176f, .238f),
                    .057f, .045f, f, nacre, Vector3.up, .51f);
            }
        }

        // The sail narrows aft between the two rows of scutes.
        static readonly Vector2[] EelFoil = Outline(
            -.07f, -1, .07f, -1, .74f, -.29f, 1, .27f, .94f, .72f, .46f, 1,
            -.46f, 1, -.94f, .72f, -1, .27f, -.74f, -.29f);

        void XebyllEelSail(Design design, float h, float sail, Finish f, bool longSail)
        {
            Forge b = design.Hull;
            float roof = h + .14f;
            // The longer fairing houses a second communications mast aft.
            float length = longSail ? 1.25f : 1f;
            b.Hull(EelFoil, 0, sail - .034f, .081f, .256f * length, h - .038f, h + .036f, FieldBronze, f.Plate, .33f);
            b.Hull(EelFoil, 0, sail, .048f, .163f * length, h + .004f, roof, f.Plate, f.Carbon, .095f);
            b.Hull(EelFoil, 0, sail, .044f, .148f * length, roof - .002f, roof + .006f, f.Stripe, f.Carbon, .045f);
            if (longSail)
            {
                b.Hull(EelFoil, 0, sail - .105f, .011f, .022f, roof, roof + .038f, Joint, Steel, .24f);
                b.Post(0, sail - .101f, roof + .036f, roof + .078f, .004f, Steel);
            }

            // Forward escape hatch, radio mast and the periscope's sealed collar.
            b.Post(0, sail + .082f, roof + .004f, roof + .011f, .025f, FieldBronze);
            b.Post(0, sail + .082f, roof + .01f, roof + .013f, .02f, Joint);
            b.Post(0, sail - .058f, roof, roof + .064f, .006f, Joint);
            float scopeZ = sail + .013f;
            b.Post(0, scopeZ, roof, roof + .022f, .015f, FieldBronze);
            b.Post(0, scopeZ, roof + .019f, roof + .089f, .008f, Steel);
            var scope = new Forge();
            scope.Hull(Chamfer, 0, .005f, .014f, .02f, -.007f, .019f, Joint, FieldBronze);
            scope.Box(0, .025f, .01f, .002f, -.002f, .013f, FieldGlass);
            Articulate(design, scope, V(0, roof + .086f, scopeZ), Motion.Sweep);
        }

        // Gutter Eel
        static void XebyllGutterEelDetails(Forge b, Finish f)
        {
            // Swept gill covers shelter the Eel's paired listening organs ahead of the dive planes.
            var nacre = BroodBronze;
            b.Loft(0, f.Carbon, BroodBronze, .94f,
                (.553f, .118f, .072f, .044f), (.797f, .131f, .157f, .103f),
                (1.076f, .127f, .179f, .098f), (1.246f, .098f, .157f, .067f),
                (1.374f, .064f, .077f, .024f));
            b.Loft(0, f.Carbon, f.Stripe, .87f,
                (.648f, .174f, .006f, .022f), (.797f, .22f, .044f, .023f),
                (1.076f, .212f, .026f, .022f), (1.256f, .15f, .005f, .016f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Cheek(float x, float y, float z) => V(side * x, y, z);
                b.Loft(side * .181f, Glass, FieldGlass.Shade(1.33f), .91f,
                    (.712f, .067f, .041f, .046f), (.803f, .058f, .122f, .114f),
                    (1.018f, .053f, .105f, .105f), (1.165f, .055f, .078f, .087f),
                    (1.294f, .028f, .039f, .037f));
                b.Rib(Cheek(.084f, .026f, 1.375f), Cheek(.31f, -.091f, 1.125f),
                    Cheek(.284f, -.009f, .757f), .058f, .037f, f, nacre, Vector3.right * side, .34f);
                for (int i = 0; i < 3; i++)
                {
                    float z = 1.136f - .096f * i;
                    b.Rib(Cheek(.082f, .173f, z), Cheek(.332f + .028f * i, .234f, z - .041f),
                        Cheek(.248f + .008f * i, -.012f, z - .187f),
                        .037f, .039f, f, i == 2 ? f.Stripe : nacre, Cheek(.8f, 1, 0), .39f);
                }
                // A hydrophone strip follows the narrowing forebody.
                b.Loft(side * .173f, FieldBronze, BroodTeal, .62f,
                    (1.073f, .132f, .042f, .029f), (1.179f, .104f, .063f, .032f),
                    (1.313f, .053f, .022f, .019f));
                b.Rib(Cheek(.068f, .072f, 1.364f), Cheek(.171f, .232f, 1.197f),
                    Cheek(.248f, .153f, 1.068f), .038f, .029f, f, nacre, blunt: .35f);
            }
            b.Shell(0, FieldGlass.Shade(.86f), FieldGlass.Shade(1.39f), .85f,
                (.084f, -.974f, .055f, .355f), (.169f, -1.045f, .046f, .305f),
                (.26f, -1.171f, .034f, .18f), (.298f, -1.29f, .018f, .053f));
            b.Rib(V(0, .117f, -.646f), V(0, .278f, -.866f), V(0, .295f, -1.338f),
                .057f, .034f, f, nacre, blunt: .32f);
        }

        // Glass Eel
        static void XebyllGlassEelDetails(Forge b, Finish f)
        {
            // A rippling lateral line carries the hydrophones aft of the diving planes.
            var nacre = FieldBronze;
            var ribbon = new[]
            {
                V(.249f, .103f, .427f), V(.407f, .157f, .276f), V(.489f, .169f, .071f),
                V(.523f, .106f, -.159f), V(.511f, .041f, -.389f), V(.46f, .066f, -.627f),
                V(.36f, .145f, -.841f), V(.164f, .087f, -1.054f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 Rim(int i) => At(ribbon[i].x, ribbon[i].y, ribbon[i].z);
                Vector3 Root(int i) => At(.131f, ribbon[i].y, ribbon[i].z + .4f * (ribbon[i].x - .131f));
                Vector3 skin = Vector3.up * .011f;
                for (int i = 1; i < ribbon.Length; i++)
                {
                    Vector3 a = Rim(i - 1), c = Rim(i), u = Root(i - 1), v = Root(i);
                    Alloy membrane = i == 2 ? f.Stripe : FieldGlass.Shade(.72f + .09f * i);
                    b.Quad(u + skin, a + skin, c + skin, v + skin, membrane, Vector3.up);
                    b.Quad(u - skin, a - skin, c - skin, v - skin, Glass, Vector3.down);
                    b.Quad(a + skin, a - skin, c - skin, c + skin, FieldBronze, Vector3.right * side);
                    b.Tube(a, c, .022f, .022f, i < 4 ? nacre : FieldBronze, 8);
                    if (i < ribbon.Length - 1)
                        b.Tube(v + skin, c + skin, .017f, .006f, i <= 2 ? nacre : FieldTrim, 6);
                }

                b.Loft(side * .214f, f.Carbon, f.Plate, .9f,
                    (.766f, .09f, .028f, .027f), (.995f, .097f, .093f, .081f),
                    (1.154f, .106f, .109f, .098f), (1.306f, .081f, .081f, .067f),
                    (1.412f, .029f, .018f, .018f));
                b.Rib(At(.109f, .123f, 1.359f), At(.216f, .337f, 1.16f), At(.259f, .105f, .787f),
                    .061f, .041f, f, nacre, blunt: .26f);
                b.Loft(side * .281f, FieldBronze, BroodTeal, .58f,
                    (.979f, .087f, .017f, .038f), (1.101f, .107f, .059f, .051f),
                    (1.186f, .103f, .049f, .048f), (1.305f, .069f, .02f, .026f));
                for (int i = 0; i < 3; i++)
                {
                    float z = 1.097f - i * .068f;
                    b.Rib(At(.237f, .19f - .011f * i, z), At(.333f - .008f * i, .195f - .009f * i, z),
                        At(.304f - .008f * i, .074f, z - .06f), .032f, .021f, f,
                        i == 0 ? nacre : FieldBronze, At(.9f, .7f, 0), .38f);
                }
            }
        }
    }
}
