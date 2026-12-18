using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Air Snare
        static void BrigadeAirSnareDetails(Forge b, Finish f)
        {
            // Brass guards form a V around the Air Snare's narrow tracking window.
            b.Shell(0, Joint, f.Carbon, .27f, (.13f, .784f, .086f, .142f),
                (.183f, .779f, .111f, .137f), (.442f, .625f, .22f, .118f));
            b.Hull(Chamfer, 0, .667f, .223f, .136f, .415f, .477f, f.Plate, Steel);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .013f, .185f, .912f), V(s * .185f, .433f, .752f), .022f, .034f, f.Edge, 6);
            b.Box(0, .785f, .119f, .049f, .326f, .401f, f.Plate);
            b.Box(0, .834f, .099f, .011f, .339f, .387f, Glass);
            b.Box(0, .846f, .044f, .005f, .354f, .372f, f.Core);
        }

        // Wire Cage
        static void BrigadeWireCageDetails(Forge b, Finish f)
        {
            // The Wire Cage's five brass ribs protect a raked cooling intake below the turntable.
            b.Shell(0, f.Carbon, Joint, .28f, (.176f, .765f, .19f, .126f),
                (.231f, .765f, .19f, .126f), (.54f, .615f, .252f, .103f));
            b.Hull(Chamfer, 0, .827f, .202f, .104f, .165f, .241f, f.Plate, f.Edge);
            b.Hull(Chamfer, 0, .659f, .271f, .105f, .507f, .579f, f.Plate, f.Edge);
            for (int i = -2; i <= 2; i++)
            {
                float r = Mathf.Abs(i) == 2 ? .029f : .016f;
                b.Tube(V(i * .074f, .223f, .909f), V(i * .108f, .536f, .748f),
                    r, r * .87f, i == 0 ? f.Badge : f.Edge, 6);
            }
            b.Box(0, .687f, .107f, .046f, .572f, .599f, f.Carbon);
            b.Box(0, .699f, .066f, .015f, .596f, .606f, f.Core);
        }

        // Bright Needle
        static void BrigadeBrightNeedleDetails(Forge b, Finish f)
        {
            // A skyward optical triad nests between the forward buttresses.
            b.Hull(Wedge, 0, .705f, .278f, .184f, .378f, .688f, f.Plate, f.Edge, .16f);
            Vector3 axis = V(0, .42f, .908f), eye = V(0, .543f, .926f);
            b.Tube(eye - axis * .225f, eye - axis * .05f, .185f, .159f, Joint, 10);
            b.Tube(eye - axis * .056f, eye, .167f, .143f, f.Edge, 10, f.Badge);
            b.Tube(eye - axis * .006f, eye + axis * .018f, .121f, .112f, f.Carbon, 10, Glass);
            b.Tube(eye + axis * .016f, eye + axis * .03f, .048f, .037f, Steel, 8, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cheek = V(s * .206f, .557f, .836f), look = V(s * .38f, .45f, .808f);
                b.Tube(cheek - look * .143f, cheek, .078f, .065f, f.Edge, 6, f.Carbon);
                b.Tube(cheek - look * .005f, cheek + look * .013f, .053f, .046f, Joint, 6, Glass);
                Vector3 brow = V(s * .071f, .687f, .848f), tip = V(s * .343f, .785f, .656f);
                StriderVane(b, brow, V(s * .047f, .677f, .594f), tip, .024f, f.Plate, Joint);
                b.Tube(brow, tip, .025f, .009f, f.Badge, 6);
            }
        }

        // Aerie I
        static void BrigadeAerieIDetails(Spec d, Forge b, Finish f)
        {
            // Two banks of hexagonal launch lights wrap the Aerie's swept brow.
            float sill = d.FactoryRoof + .073f;
            b.Hull(Wedge, 0, -.215f, .441f, .151f, sill - .119f, sill, f.Plate, f.Edge, .055f);
            b.Hull(Wedge, 0, -.215f, .422f, .143f, sill - .005f, sill + .096f, Glass, f.Carbon, .024f);
            b.Hull(Wedge, 0, -.215f, .459f, .164f, sill + .091f, sill + .109f, f.Edge, Joint, .044f);
            b.Hull(Wedge, 0, -.215f, .451f, .157f, sill + .106f, sill + .158f, f.Plate, f.Plate, .153f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = .054f + i * .085f;
                    float z = -.072f - Mathf.Max(0, x - .101f) * .293f - Mathf.Max(0, x - .257f) * .627f;
                    float radius = .041f - i * .003f;
                    Vector3 lens = V(s * x, sill + .044f, z);
                    Vector3 axis = V(s * (i == 0 ? 0 : i == 3 ? .92f : .293f), 0, 1).normalized;
                    b.Tube(lens - axis * .017f, lens + axis * .012f, radius, radius, Joint, 6, f.Edge);
                    b.Tube(lens + axis * .011f, lens + axis * .017f, radius * .79f, radius * .68f,
                        f.Carbon, 6, i == 0 ? f.Core : i == 1 ? Lamp : Glass);
                }
                b.Quad(V(s * .012f, sill + .16f, -.114f), V(s * .303f, sill + .16f, -.261f),
                    V(s * .249f, sill + .16f, -.281f), V(s * .012f, sill + .16f, -.18f), f.Badge, Vector3.up);
            }
        }

        // Aerie HQ II
        static void BrigadeAerieHQIIDetails(Forge b, Finish f)
        {
            // A winged launch beacon straddles the two cable runs atop the truss.
            b.Hull(Chamfer, 0, .139f, .098f, .081f, .775f, .965f, Joint, f.Edge);
            b.Hull(Wedge, 0, .096f, .156f, .165f, .938f, 1.118f, f.Plate, f.Edge, .19f);
            Vector3 eye = V(0, 1.038f, .276f), axis = V(0, .24f, .97f);
            b.Tube(eye - axis * .127f, eye, .088f, .089f, f.Edge, 6, f.Badge);
            b.Tube(eye - axis * .004f, eye + axis * .017f, .076f, .067f, f.Carbon, 6, Glass);
            b.Tube(eye + axis * .015f, eye + axis * .029f, .035f, .026f, Steel, 6, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 brace = V(s * .358f, .858f, .141f);
                b.Hull(Chamfer, brace.x, brace.z, .043f, .061f, .829f, .891f, Joint, f.Edge);
                b.Tube(brace, V(s * .079f, .989f, .111f), .03f, .042f, Joint, 6, f.Edge);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 lip = V(s * .063f, .979f + .073f * i, .198f - .126f * i);
                    Vector3 heel = lip + V(0, .062f, -.106f);
                    Vector3 tip = V(s * (.469f + .181f * i), 1.046f + .177f * i, .128f - .33f * i);
                    Vector3 band = Vector3.Lerp(lip, tip, .67f);
                    StriderVane(b, lip, heel, tip, .029f, i == 0 ? f.Edge : f.Plate, Joint);
                    b.Tube(lip, band, .026f, .018f, i == 0 ? f.Plate : f.Edge, 6);
                    b.Tube(band, tip, .019f, .006f, f.Badge, 6);
                }
            }
        }

        // Aerie Annex II
        static void BrigadeAerieAnnexIIDetails(Spec d, Forge b, Finish f)
        {
            // A folded skylight spans the gap between the hall and the launch truss.
            Vector3 nose = V(0, 1.038f, .218f), eave = V(.536f, .894f, .064f);
            Vector3 sweep = V(0, .058f, -.387f), lip = V(0, -.035f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 edge = V(s * eave.x, eave.y, eave.z);
                b.Quad(nose, edge, edge + sweep, nose + sweep, Glass.Shade(1.8f), Vector3.up);
                b.Quad(nose + lip, edge + lip, edge + sweep + lip, nose + sweep + lip, f.Carbon, Vector3.down);
                b.Quad(nose, nose + lip, edge + lip, edge, f.Edge, Vector3.forward);
                b.Quad(nose + sweep, nose + sweep + lip, edge + sweep + lip, edge + sweep, Joint, Vector3.back);
                b.Quad(edge, edge + lip, edge + lip + sweep, edge + sweep, f.Plate, Vector3.right * s);
                b.Tube(V(edge.x, d.FactoryRoof, -.344f), edge + sweep, .052f, .036f, Joint, 6, f.Edge);
                b.Tube(V(edge.x, .748f, .141f), edge, .039f, .045f, Steel, 6);
                b.Tube(edge + sweep, edge, .039f, .047f, f.Plate, 6, f.Badge);
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 offset = sweep * (i / 3f);
                    b.Tube(edge + offset, nose + offset, .027f, .019f, i == 0 ? f.Edge : f.Plate, 6);
                }
            }
            b.Tube(nose + sweep, nose, .045f, .059f, f.Plate, 6, f.Edge);
            b.Tube(nose, nose + Vector3.forward * .016f, .036f, .028f, Joint, 6, f.Core);
        }

        // Aerie HQ III
        static void BrigadeAerieHQIIIDetails(Forge b, Finish f)
        {
            // Twin compound eyes on the Aerie lintel sight down the launch deck.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .207f;
                Vector3 eye = V(x, 1.168f, .187f);
                b.Tube(V(s * .308f, .916f, .14f), eye, .063f, .082f, Joint, 6);
                b.Tube(V(s * .82f, .979f, .144f), eye, .057f, .032f, f.Edge, 6);
                b.Hull(Wedge, x, .129f, .161f, .194f, 1.069f, 1.241f, f.Plate, Steel, .13f, 180);
                b.Hull(Wedge, x, .129f, .175f, .217f, 1.231f, 1.291f, f.Edge, f.Plate, .22f, 180);
                b.Box(x, .213f, .055f, .078f, 1.286f, 1.296f, f.Stripe);
                b.Box(x, .269f, .055f, .011f, 1.296f, 1.301f, f.Badge);
                b.Tube(eye, V(x, eye.y, .348f), .118f, .12f, Joint, 6, f.Edge);
                b.Tube(V(x, eye.y, .347f), V(x, eye.y, .36f), .101f, .094f, Steel, 6, Glass);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 lens = V(x + i * .052f, eye.y + (i == 0 ? .021f : -.018f), .357f);
                    float r = i == 0 ? .042f : .022f;
                    b.Tube(lens, lens + Vector3.forward * .017f, r, .82f * r, f.Carbon, 8, i == 0 ? f.Core : Lamp);
                }
            }
        }

        // Aerie Annex III
        static void BrigadeAerieAnnexIIIDetails(Forge b, Finish f)
        {
            // Three pairs of swept blast shutters fold back from the gantry spine.
            b.Hull(Chamfer, 0, .141f, .146f, .07f, .914f, 1.086f, Joint, Steel);
            b.Loft(0, f.Plate, f.Edge, .53f,
                (-.214f, 1.193f, .048f, .026f), (-.104f, 1.158f, .137f, .078f),
                (.143f, 1.095f, .171f, .087f), (.281f, 1.061f, .058f, .037f));
            b.Tube(V(0, 1.232f, -.118f), V(0, 1.18f, .141f), .017f, .029f, f.Edge, 6);
            b.Tube(V(0, 1.183f, .139f), V(0, 1.097f, .28f), .029f, .012f, f.Badge, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .506f, 1.026f, .14f), V(s * .423f, 1.15f, .099f), .026f, .019f, Steel, 6);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 hinge = V(s * .128f, 1.094f + .033f * i, .162f - .129f * i);
                    Vector3 tip = V(s * (.653f - .086f * i), 1.198f + .082f * i, .053f - .177f * i);
                    Vector3 lip = hinge + V(0, -.014f, .059f);
                    StriderVane(b, lip, hinge + V(0, .014f, -.059f), tip, .032f, f.Plate, f.Edge);
                    Vector3 band = Vector3.Lerp(lip, tip, .71f);
                    b.Tube(lip, band, .022f, .016f, f.Edge, 6);
                    b.Tube(band, tip, .017f, .006f, f.Stripe, 6);
                    b.Tube(hinge - V(s * .05f, 0, 0), hinge + V(s * .054f, 0, 0), .052f, .048f, Joint, 8, f.Badge);
                }
            }
        }

        // Wide Needle
        static void BrigadeWideNeedleDetails(Forge b, Finish f)
        {
            // A bank of hexagonal receivers looks up from the sloped apron ahead of the doors.
            Vector3 normal = V(0, .8f, .6f), slope = V(0, -.6f, .8f);
            b.Loft(0, f.Plate, f.Carbon, .23f,
                (.461f, .6055f, .331f, .125f), (.538f, .54775f, .394f, .125f),
                (.892f, .28225f, .394f, .125f), (.969f, .2245f, .331f, .125f));
            for (int i = -2; i <= 2; i++)
            {
                int count = 2 + Mathf.Abs(i) % 2;
                for (int j = 0; j < count; j++)
                {
                    Vector3 cell = V(i * .123f, .54f, .715f) + slope * ((j - .5f * (count - 1)) * .142f);
                    b.Tube(cell - normal * .036f, cell + normal * .029f, .08f, .077f, Joint, 6, f.Edge);
                    b.Tube(cell + normal * .027f, cell + normal * .038f, .064f, .059f, f.Plate, 6, Glass);
                    b.Tube(cell + normal * .037f, cell + normal * .046f, .024f, .017f, Steel, 6, i == 0 ? f.Core : f.Badge);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 rail = V(s * .374f, .517f, .715f);
                b.Tube(rail - slope * .266f, rail + slope * .266f, .036f, .028f, f.Plate, 6, f.Edge);
                b.Tube(rail - slope * .203f, rail - slope * .135f, .04f, .039f, f.Stripe, 6);
            }
        }

        // Brood Cell
        static void BrigadeBroodCellDetails(Spec d, Forge b, Finish f)
        {
            // The six brood wells feed a honeycomb manifold over the workshop doors.
            float lid = d.FactoryRoof + .243f;
            b.Hull(Circle6, 0, -.023f, .351f, .319f, d.FactoryRoof, lid - .104f, Joint, f.Edge, .071f);
            b.Hull(Circle6, 0, -.023f, .325f, .298f, lid - .115f, lid - .031f, f.Plate, f.Edge, .113f);
            b.Hull(Circle6, 0, -.023f, .272f, .251f, lid - .039f, lid, Steel, f.Carbon, .043f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                float x = .149f * Mathf.Cos(angle), z = -.023f + .149f * Mathf.Sin(angle);
                b.Hull(Circle6, x, z, .08f, .08f, lid - .007f, lid + .032f, f.Plate, f.Badge, .055f, 30);
                b.Hull(Circle6, x, z, .059f, .059f, lid + .027f, lid + .039f, Joint, Glass, .064f, 30);
            }
            b.Tube(V(0, lid, -.023f), V(0, lid + .052f, -.023f), .079f, .067f, f.Edge, 6, f.Carbon);
            b.Tube(V(0, lid + .049f, -.023f), V(0, lid + .061f, -.023f), .039f, .032f, Steel, 6, f.Core);
            for (int s = -1; s <= 1; s += 2)
            for (int i = -1; i <= 1; i++)
            {
                Vector3 port = V(s * .236f, lid - .089f, .083f * i);
                Vector3 well = V(s * .752f, lid - .161f, .086f + .083f * i);
                b.Tube(port, well, .036f, .032f, i == 0 ? f.Edge : Steel, 8);
                b.Tube(Vector3.Lerp(port, well, .39f), Vector3.Lerp(port, well, .54f), .041f, .041f, Joint, 8, f.Edge);
            }
        }

        // Flux Cache
        static void BrigadeFluxCacheDetails(Forge b, Finish f)
        {
            // A triangular copper bus ties the three capacitor terminals around the fan.
            for (int i = 0; i < 3; i++)
            {
                float angle = 60f + 120f * i;
                Vector3 post = Quaternion.Euler(0, angle, 0) * V(0, .946f, .533f);
                Vector3 next = Quaternion.Euler(0, 120f, 0) * post;
                b.Tube(post - Vector3.up * .12f, post, .101f, .067f, f.Carbon, 8);
                b.Hull(Circle6, post.x, post.z, .113f, .113f, .905f, .988f, f.Plate, f.Badge, .14f, angle);
                b.Tube(post + Vector3.up * .039f, post + Vector3.up * .065f, .075f, .055f, Joint, 8, f.Core);
                b.Tube(post, next, .024f, .024f, f.Edge);
                b.Tube(Vector3.Lerp(post, next, .425f), Vector3.Lerp(post, next, .575f), .039f, .039f, f.Stripe);
            }
        }

        // Matter Stitch
        static void BrigadeMatterStitchDetails(Forge b, Finish f)
        {
            // A horizontal take-up reel draws three strands off the lip of the press.
            Vector3 Axle(float x) => V(x, .438f, .777f);
            b.Tube(Axle(-.17f), Axle(.17f), .106f, .106f, f.Carbon, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Chamfer, s * .255f, .633f, .045f, .221f, .294f, .493f, f.Plate, Steel);
                b.Tube(Axle(s * .162f), Axle(s * .204f), .159f, .15f, Joint, 12, f.Edge);
                b.Tube(Axle(s * .197f), Axle(s * .319f), .052f, .045f, Steel, 6, f.Badge);
            }
            for (int i = -2; i <= 2; i++)
            {
                float x = .064f * i;
                b.Tube(Axle(x - .028f), Axle(x + .028f), .125f, .125f, f.Edge, 12);
                if (i % 2 == 0) b.Tube(V(x, .55f, .328f), V(x, .559f, .781f), .012f, .012f, f.Badge, 6);
            }
        }

        // Matter Loom
        static void BrigadeMatterLoomDetails(Forge b, Finish f)
        {
            // Two cantilevered wire reels feed the loom above the louvred side cells.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .898f;
                Vector3 Spindle(float y) => V(x, y, .085f);
                b.Hull(Chamfer, .733f * s, .085f, .231f, .093f, .796f, .883f, f.Plate, Steel);
                b.Tube(V(s * .594f, .635f, .085f), Spindle(.837f), .063f, .052f, Joint);
                b.Tube(Spindle(.862f), Spindle(.934f), .132f, .191f, f.Plate, 16, f.Edge);
                b.Tube(Spindle(.928f), Spindle(1.23f), .13f, .13f, f.Carbon, 16);
                for (int i = 0; i < 5; i++)
                {
                    float y = .945f + i * .056f;
                    b.Tube(Spindle(y), Spindle(y + .044f), .148f, .148f, f.Edge, 16);
                    b.Tube(V(x, y + .022f, .218f), V(s * .505f, y - .073f, .163f), .017f, .017f, f.Badge);
                }
                b.Tube(Spindle(1.215f), Spindle(1.266f), .193f, .185f, f.Plate, 16, f.Badge);
                b.Hull(Circle6, x, .085f, .156f, .156f, 1.26f, 1.288f, Steel, f.Carbon, .065f);
                b.Hull(Circle6, x, .085f, .096f, .096f, 1.282f, 1.329f, f.Plate, f.Stripe);
                b.Tube(Spindle(1.327f), Spindle(1.348f), .046f, .037f, Joint, 8, f.Core);
            }
        }

        // Flux Spindle I
        static void BrigadeFluxSpindleIDetails(Forge b, Finish f)
        {
            // Three bronze pole shoes turn the raised bus tips inward around the spindle.
            for (int i = 0; i < 3; i++)
            {
                float angle = 60 + 120 * i;
                Vector3 tip = Quaternion.Euler(0, angle, 0) * V(.27f, 0, .498f);
                Vector3 inward = -tip.normalized;
                Vector3 shoe = tip + inward * .065f;
                b.Hull(Wedge, shoe.x, shoe.z, .118f, .175f, .979f, 1.077f, f.Plate, f.Edge, .13f, angle + 208.5f);
                b.Hull(Wedge, shoe.x, shoe.z, .082f, .132f, 1.069f, 1.094f, f.Badge, f.Carbon, .08f, angle + 208.5f);
                b.Tube(tip + Vector3.up * 1.088f, tip + Vector3.up * 1.111f, .051f, .041f, f.Edge, 6, f.Core);
                b.Tube(shoe + inward * .111f + Vector3.up * 1.026f, shoe + inward * .208f + Vector3.up * 1.026f, .047f, .028f, f.Badge, 6, f.Conduit);
            }
        }

        // Flux Spindle II
        static void BrigadeFluxSpindleIIDetails(Forge b, Finish f)
        {
            // A triangular busbar joins the three swept terminals above the spindle.
            Vector3 Terminal(int i) => Quaternion.Euler(0, 60 + 120 * i, 0) * V(.27f, 1.284f, .498f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = Terminal(i), c = Terminal(i + 1);
                b.Tube(a - Vector3.up * .103f, a + Vector3.up * .042f, .083f, .091f, f.Plate, 8, f.Edge);
                b.Tube(a + Vector3.up * .038f, a + Vector3.up * .066f, .06f, .043f, f.Stripe, 8, f.Core);
                b.Tube(a, c, .033f, .033f, f.Edge, 8);
                b.Tube(Vector3.Lerp(a, c, .34f), Vector3.Lerp(a, c, .66f), .052f, .052f, f.Carbon, 8, Steel);
                b.Tube(Vector3.Lerp(a, c, .46f), Vector3.Lerp(a, c, .54f), .057f, .057f, f.Badge, 8);
            }
        }

        // Flux Spindle III
        static void BrigadeFluxSpindleIIIDetails(Forge b, Finish f)
        {
            // Three ribbed transformer bushings feed the swept terminals above the spindle.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 120 * i, 0);
                Vector3 Axis(float y) => turn * V(0, y, .726f);
                b.Tube(Axis(.384f), Axis(.481f), .114f, .145f, f.Plate, 6, Steel);
                b.Tube(Axis(.473f), Axis(.974f), .079f, .069f, f.Carbon, 10);
                for (int j = 0; j < 5; j++)
                {
                    float y = .517f + .09f * j;
                    float r = .135f - .005f * j;
                    b.Tube(Axis(y), Axis(y + .044f), r, r * .71f, f.Edge, 10, f.Badge);
                }
                b.Tube(Axis(.941f), Axis(1.029f), .112f, .092f, Steel, 6, f.Stripe);
                Vector3 elbow = turn * V(-.171f, 1.277f, .687f);
                Vector3 terminal = turn * V(-.2963f, 1.435f, .4828f);
                b.Tube(Axis(1.001f), elbow, .066f, .048f, f.Plate, 8);
                b.Tube(elbow, terminal, .049f, .035f, f.Edge, 8);
                b.Tube(elbow - Vector3.up * .053f, elbow + Vector3.up * .053f, .072f, .058f, Joint, 6, f.Stripe);
                b.Tube(terminal - Vector3.up * .045f, terminal + Vector3.up * .042f, .065f, .05f, f.Edge, 6, f.Core);
            }
        }

        // Riven Mortar
        static void BrigadeRivenMortarDetails(Forge b, Finish f)
        {
            // Each outboard buffer links the two stabilizer knees below the turntable.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Axle(float x) => V(s * x, .345f, 0);
                b.Tube(Axle(.565f), Axle(.965f), .266f, .225f, Joint, 16);
                b.Tube(Axle(.742f), Axle(.811f), .261f, .252f, f.Stripe, 16);
                b.Tube(Axle(.937f), Axle(1.019f), .243f, .243f, f.Edge, 16);
                b.Tube(Axle(1.013f), Axle(1.124f), .242f, .187f, f.Plate, 16, f.Carbon);
                b.Tube(Axle(1.12f), Axle(1.149f), .131f, .12f, Steel, 12, Joint);
                b.Tube(Axle(1.147f), Axle(1.169f), .073f, .065f, f.Edge, 6, f.Stripe);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    Vector3 bolt = V(0, .155f * Mathf.Cos(a), .155f * Mathf.Sin(a));
                    b.Tube(Axle(1.12f) + bolt, Axle(1.136f) + bolt, .017f, .016f, Joint, 6, f.Badge);
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 root = Axle(.89f) + V(0, .052f, .171f * j), knee = V(.979f * s, .563f, .639f * j);
                    Vector3 cuff = Vector3.Lerp(root, knee, .61f);
                    b.Tube(root, Vector3.Lerp(root, knee, .55f), .085f, .067f, f.Plate, 8);
                    b.Tube(Vector3.Lerp(root, knee, .51f), cuff, .077f, .071f, f.Edge, 8);
                    b.Tube(cuff, knee, .038f, .038f, Piston, 8);
                }
            }
        }

        // Headwater
        static void BrigadeHeadwaterDetails(Forge b, Finish f)
        {
            // A hexagonal inspection cap seals the fork where the intake feeds both turbines.
            Vector3 fork = V(0, .506f, .792f), axis = V(0, .8f, .6f);
            b.Tube(V(0, .123f, .792f), fork, .119f, .106f, Joint, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 feed = V(s * .327f, .467f, .425f);
                b.Tube(fork, feed, .077f, .067f, f.Edge, 10);
                b.Tube(Vector3.Lerp(fork, feed, .41f), Vector3.Lerp(fork, feed, .51f), .088f, .088f, f.Plate, 10, Steel);
            }
            b.Tube(fork - axis * .104f, fork + axis * .061f, .124f, .145f, f.Plate, 6, f.Badge);
            b.Tube(fork + axis * .059f, fork + axis * .078f, .118f, .111f, Joint, 6, f.Carbon);
            b.Tube(fork + axis * .075f, fork + axis * .103f, .072f, .057f, Steel, 6, f.Stripe);
        }

        // Break Needle
        static void BrigadeBreakNeedleDetails(Forge b, Finish f)
        {
            // A compound eye looks skyward between the forward claws.
            Vector3 eye = V(0, .405f, .772f), normal = V(0, .8f, .6f), slope = V(0, -.6f, .8f);
            b.Tube(eye - normal * .228f, eye, .221f, .202f, f.Plate, 18, f.Edge);
            b.Tube(eye - normal * .004f, eye + normal * .013f, .179f, .169f, Joint, 18, f.Carbon);
            b.Tube(eye, eye + normal * .037f, .073f, .062f, f.Badge, 12, Glass);
            b.Tube(eye + normal * .035f, eye + normal * .049f, .039f, .027f, Glass, 12, f.Core);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                Vector3 cell = eye + .118f * (Vector3.right * Mathf.Cos(angle) + slope * Mathf.Sin(angle));
                b.Tube(cell, cell + normal * .022f, .046f, .043f, Steel, 6, f.Edge);
                b.Tube(cell + normal * .02f, cell + normal * .031f, .035f, .031f, Joint, 6, Glass);
            }
        }

        // Dead Air
        static void BrigadeDeadAirDetails(Forge b, Finish f)
        {
            b.Hull(Circle6, 0, 0, .141f, .141f, .514f, 1.146f, f.Carbon, Joint, .08f);
            for (int i = 0; i < 3; i++)
            {
                float y = .604f + .172f * i, radius = .278f - .038f * i;
                b.Hull(Circle6, 0, 0, radius, radius, y, y + .072f, f.Edge, f.Plate, .18f);
                b.Hull(Circle6, 0, 0, .149f, .149f, y + .076f, y + .098f, f.Conduit, Joint, .06f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(.196f * s, .812f, 0), V(.861f * s, .759f, 0), .029f, .022f, f.Edge, 6);
                b.Tube(V(.71f * s, .771f, 0), V(.858f * s, .759f, 0), .042f, .061f, Joint, 6);
            }
        }

        // Assembly Den I
        static void BrigadeAssemblyDenIDetails(Forge b, Finish f)
        {
            // Twin counterbalance drums sit in swept bearing housings above the split doors.
            Vector3 spindle = V(0, .754f, .042f);
            b.Tube(spindle - Vector3.right * .429f, spindle + Vector3.right * .429f, .082f, .082f, f.Carbon, 16);
            b.Tube(spindle - Vector3.right * .029f, spindle + Vector3.right * .029f, .124f, .124f, f.Edge, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 axis = Vector3.right * s;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 turn = spindle + axis * (.049f + i * .037f);
                    b.Tube(turn - axis * .016f, turn + axis * .016f, .102f, .102f, Steel, 16, Joint);
                }
                b.Tube(spindle + axis * .252f, spindle + axis * .289f, .131f, .122f, f.Edge, 16, f.Badge);
                b.Loft(s * .409f, Joint, f.Plate, .41f,
                    (-.276f, .645f, .083f, .06f), (-.074f, .715f, .122f, .134f),
                    (.064f, .724f, .114f, .147f), (.189f, .705f, .067f, .063f));
                b.Tube(spindle + axis * .501f, spindle + axis * .554f, .088f, .079f, f.Edge, 8, f.Carbon);
                b.Tube(spindle + axis * .552f, spindle + axis * .566f, .046f, .042f, Steel, 6, f.Badge);
                b.Box(s * .409f, .191f, .056f, .009f, .675f, .735f, f.Carbon);
                b.Box(s * .409f, .201f, .039f, .004f, .697f, .714f, Lamp);
            }
        }

        // Assembly Den HQ II
        static void BrigadeAssemblyDenHQIIDetails(Spec d, Forge b, Finish f)
        {
            // Three overlapping chitin shutters shield the weld gantry, rising to a tier II crest.
            for (int i = 0; i < 3; i++)
            {
                float z = .146f - .152f * i, y = .985f - .046f * i, span = .624f - .033f * i;
                b.Hull(Wedge, 0, z, span, .158f, y - .117f, y - .052f, Joint, f.Carbon, .065f);
                b.Hull(Wedge, 0, z, span, .16f, y - .061f, y - .038f, f.Edge, f.Edge, .052f);
                b.Hull(Wedge, 0, z, span * .97f, .155f, y - .042f, y, f.Plate, f.Plate, .145f);
            }
            b.Hull(Circle6, 0, .134f, .183f, .141f, .976f, 1.012f, f.Edge, f.Badge, .05f);
            b.Hull(Circle6, 0, .134f, .151f, .116f, 1.008f, 1.021f, Joint, f.Carbon, .039f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .037f, .134f, .018f, .067f, 1.019f, 1.029f, f.Badge);
                Vector3 knee = V(s * .593f, .912f, .086f), foot = V(s * .821f, .779f, .141f);
                b.Tube(foot, knee, .051f, .041f, Steel, 6);
                b.Tube(foot, Vector3.Lerp(foot, knee, .53f), .067f, .062f, f.Plate, 6, f.Edge);
                b.Tube(knee, knee + Vector3.forward * .097f, .069f, .069f, Joint, 6, f.Edge);
                b.Tube(knee + Vector3.forward * .095f, knee + Vector3.forward * .111f, .044f, .037f, f.Carbon, 6, Lamp);
                b.Tube(V(s * .532f, d.FactoryRoof, -.25f), V(s * .51f, .842f, -.206f), .057f, .042f, Joint, 6);
                b.Box(s * .082f, .302f, .041f, .007f, .891f, .911f, Lamp);
            }
        }

        // Assembly Den Annex II
        static void BrigadeAssemblyDenAnnexIIDetails(Forge b, Finish f)
        {
            // Twin welding-wire reels feed the guides on the front gantry.
            Vector3 axle = V(0, .981f, -.119f);
            b.Tube(axle - Vector3.right * .461f, axle + Vector3.right * .461f, .057f, .057f, Steel);
            b.Tube(axle - Vector3.right * .034f, axle + Vector3.right * .034f, .154f, .154f, f.Plate, 14, Joint);
            b.Tube(axle - Vector3.right * .012f, axle + Vector3.right * .012f, .157f, .157f, f.Stripe, 14);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                b.Shell(s * .407f, Joint, f.Plate, .58f,
                    (.657f, -.108f, .089f, .162f), (.778f, -.113f, .063f, .143f),
                    (.981f, -.119f, .053f, .101f), (1.064f, -.119f, .046f, .065f));
                b.Tube(axle + side * .448f, axle + side * .486f, .082f, .072f, Steel, 8, f.Edge);
                b.Tube(axle + side * .484f, axle + side * .494f, .045f, .039f, Joint, 6, f.Carbon);
                b.Tube(axle + side * .029f, axle + side * .335f, .102f, .102f, f.Carbon, 14);
                b.Tube(axle + side * .032f, axle + side * .049f, .146f, .146f, f.Edge, 14);
                b.Tube(axle + side * .323f, axle + side * .351f, .146f, .151f, f.Edge, 14, f.Plate);
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 coil = axle + side * (.186f + i * .054f);
                    b.Tube(coil - side * .022f, coil + side * .022f, .115f, .115f, Steel, 14);
                }
                b.Tube(V(s * .186f, 1.065f, -.052f), V(s * .186f, .903f, .141f), .014f, .014f, f.Badge);
                b.Hull(Chamfer, s * .186f, .141f, .052f, .047f, .863f, .929f, f.Plate, f.Edge);
                b.Box(s * .186f, .187f, .026f, .005f, .886f, .901f, f.Core);
            }
        }

        // Assembly Den HQ III
        static void BrigadeAssemblyDenHQIIIDetails(Forge b, Finish f)
        {
            // The assembly foremen's gallery straddles the lintel above the moving weld heads.
            b.Hull(Carapace, 0, .153f, .561f, .179f, .994f, 1.096f, Joint, f.Stripe, .052f);
            b.Hull(Carapace, 0, .153f, .526f, .165f, 1.091f, 1.156f, Glass.Shade(1.72f), Steel, .024f);
            b.Hull(Carapace, 0, .153f, .648f, .219f, 1.151f, 1.174f, f.Edge, f.Edge, .055f);
            b.Hull(Carapace, 0, .153f, .635f, .213f, 1.169f, 1.219f, f.Plate, f.Plate, .15f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 bearing = V(s * .776f, .992f, .142f);
                b.Tube(bearing, V(s * .492f, 1.129f, .142f), .048f, .063f, Joint, 6);
                b.Tube(bearing, V(s * .776f, .992f, .252f), .056f, .056f, Steel, 6, f.Edge);
                b.Box(s * .136f, .319f, .011f, .013f, 1.087f, 1.16f, f.Plate);
                b.Box(s * .307f, .291f, .012f, .014f, 1.087f, 1.16f, f.Plate);
                b.Hull(Chamfer, s * .338f, .15f, .107f, .083f, 1.216f, 1.23f, Steel, f.Carbon);
                for (int j = -1; j <= 1; j++)
                    b.Box(s * .338f, .15f + .041f * j, .081f, .009f, 1.229f, 1.24f, f.Edge);
            }
            b.Hull(Circle6, 0, .153f, .19f, .173f, 1.214f, 1.247f, f.Edge, f.Edge, .06f);
            b.Hull(Circle6, 0, .153f, .163f, .148f, 1.244f, 1.252f, Joint, f.Carbon, .04f);
            for (int i = -1; i <= 1; i++)
                b.Box(i * .064f, .153f, .017f, .077f, 1.251f, 1.26f, f.Badge);
        }

        // Assembly Den Annex III
        static void BrigadeAssemblyDenAnnexIIIDetails(Spec d, Forge b, Finish f)
        {
            // Split extraction hood. The two ducts fold inward above the weld rails.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .426f;
                b.Hull(Wedge, x, -.164f, .147f, .143f, d.FactoryRoof, .897f, Joint, f.Edge);
                b.Shell(x, f.Plate, f.Edge, .52f,
                    (.876f, -.164f, .128f, .114f), (1.012f, -.161f, .102f, .099f),
                    (1.101f, -.119f, .147f, .121f));
                DriveBlade(b, f, s,
                    (-.233f, .426f, 1.142f, .126f, .113f),
                    (-.047f, .402f, 1.283f, .253f, .232f),
                    (.204f, .341f, 1.261f, .263f, .185f),
                    (.374f, .24f, 1.166f, .184f, .137f),
                    (.457f, .181f, 1.097f, .106f, .093f));
                Vector3 foot = V(s * .819f, .982f, .19f), pin = V(s * .584f, 1.164f, .204f);
                b.Tube(foot - Vector3.forward * .032f, foot + Vector3.forward * .063f, .058f, .056f, Joint, 6, f.Edge);
                b.Tube(foot, pin, .024f, .024f, Steel);
                b.Tube(foot, Vector3.Lerp(foot, pin, .54f), .048f, .042f, f.Plate);
                b.Tube(Vector3.Lerp(foot, pin, .5f), Vector3.Lerp(foot, pin, .58f), .049f, .048f, f.Edge);
                b.Tube(pin, pin + Vector3.right * (s * .053f), .06f, .054f, Joint, 6, f.Badge);
                b.Box(s * .181f, .458f, .073f, .007f, 1.033f, 1.068f, f.Carbon);
                b.Box(s * .181f, .465f, .053f, .004f, 1.042f, 1.059f, Lamp);
            }
        }

        // Hopper
        static void BrigadeHopperDetails(Forge b, Finish f)
        {
            // A lifting yoke spans each bank of three removable storage cells.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .821f;
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Hull(Circle6, x, end * .491f, .097f, .097f, .403f, .473f, Joint, f.Edge);
                    b.Tube(V(x, .455f, end * .491f), V(x, .617f, end * .352f), .068f, .043f, f.Badge, 6);
                    b.Tube(V(x, .609f, end * .328f), V(x, .609f, end * .392f), .056f, .056f, f.Plate, 8, Steel);
                }
                b.Tube(V(x, .609f, -.347f), V(x, .609f, .347f), .038f, .038f, f.Badge);
                b.Tube(V(x, .609f, -.138f), V(x, .609f, .138f), .049f, .049f, f.Carbon, 8, f.Edge);
            }
        }

        // Silt Tap I
        static void BrigadeSiltTapIDetails(Forge b, Finish f)
        {
            // A recessed pressure dial on each outrigger reads the load on its ram.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .759f;
                b.Hull(Wedge, x, .029f, .127f, .167f, .832f, .913f, f.Plate, f.Edge, .14f);
                b.Tube(V(x, .909f, 0), V(x, .93f, 0), .098f, .092f, Joint, 12, f.Badge);
                b.Tube(V(x, .929f, 0), V(x, .936f, 0), .076f, .076f, Steel, 12, f.Carbon);
                b.Box(x + .016f, .028f, .009f, .034f, .935f, .941f, f.Core, 30);
                b.Tube(V(x, .936f, 0), V(x, .945f, 0), .018f, .015f, Steel, 6, f.Badge);
            }
        }

        // Silt Tap II
        static void BrigadeSiltTapIIDetails(Forge b, Finish f)
        {
            // Three vented drill guards sit between the feed lines on the stationary collar.
            for (int angle = 72; angle < 360; angle += 120)
            {
                float x = Mathf.Sin(angle * Mathf.Deg2Rad), z = Mathf.Cos(angle * Mathf.Deg2Rad);
                b.Hull(Wedge, x * .346f, z * .346f, .117f, .054f, .974f, 1.102f, Joint, Steel, .09f, angle);
                b.Hull(Wedge, x * .416f, z * .416f, .163f, .124f, 1.084f, 1.202f, f.Plate, f.Edge, .15f, angle);
                b.Hull(Wedge, x * .406f, z * .406f, .112f, .079f, 1.193f, 1.211f, f.Edge, f.Carbon, .09f, angle);
                b.Box(x * .372f, z * .372f, .079f, .012f, 1.209f, 1.226f, f.Badge, angle);
                b.Box(x * .417f, z * .417f, .061f, .012f, 1.209f, 1.226f, f.Badge, angle);
            }
        }

        // Silt Tap III
        static void BrigadeSiltTapIIIDetails(Forge b, Finish f)
        {
            // Each three-leg bank shares a hydraulic manifold above the knee pins.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .937f;
                b.Tube(V(s * .79f, 1.081f, 0), V(x, 1.167f, 0), .073f, .092f, Joint, 8);
                b.Hull(Circle6, x, 0, .164f, .181f, 1.095f, 1.283f, f.Plate, f.Edge, .13f);
                b.Hull(Circle6, x, 0, .149f, .163f, 1.26f, 1.307f, f.Stripe, f.Badge, .08f);
                b.Hull(Circle6, x, 0, .115f, .126f, 1.303f, 1.317f, Steel, f.Carbon, .06f);
                for (int i = -1; i <= 1; i++)
                    b.Box(x, i * .047f, .088f - .013f * Mathf.Abs(i), .011f, 1.314f, 1.327f, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 knee = V(s * .789f, 1.081f, end * .521f);
                    Vector3 port = V(x, 1.207f, end * .098f);
                    b.Tube(knee, port, .047f, .064f, f.Edge, 8);
                    b.Tube(knee, Vector3.Lerp(knee, port, .24f), .065f, .068f, Joint, 8, f.Badge);
                    b.Tube(Vector3.Lerp(knee, port, .69f), port, .078f, .081f, Steel, 8);
                }
            }
        }

        // Throwing Hook
        static void BrigadeThrowingHookDetails(Forge b, Finish f)
        {
            // Canted purge vents flank the forward stabilizer below the rotating rack.
            Vector3 normal = V(0, .8f, .6f), slope = V(0, -.6f, .8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 rim = V(s * .328f, .364f, .797f);
                b.Tube(rim - normal * .254f, rim, .183f, .164f, f.Plate, 16, f.Edge);
                b.Tube(rim - normal * .006f, rim + normal * .013f, .137f, .13f, Joint, 16, f.Carbon);
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 rib = rim + normal * .019f + slope * (.063f * j);
                    Vector3 span = Vector3.right * (j == 0 ? .131f : .114f);
                    b.Tube(rib - span, rib + span, .016f, .016f, j == -1 ? f.Badge : Steel, 6);
                }
            }
        }

        // Deep Berth I
        static void BrigadeDeepBerthIDetails(Spec d, Forge b, Finish f)
        {
            // The berth's plate grab hangs from a stayed A-frame above the rear sill.
            float head = d.FactoryRoof + .496f;
            Vector3 Drum(float x) => V(x, head, -.253f);
            b.Tube(Drum(-.174f), Drum(.174f), .098f, .098f, Steel, 16);
            b.Hull(Chamfer, 0, -.166f, .106f, .06f, head - .267f, head - .174f, f.Plate, f.Edge);
            b.Box(0, -.106f, .068f, .007f, head - .24f, head - .201f, f.Carbon);
            b.Box(0, -.098f, .039f, .004f, head - .23f, head - .211f, f.Badge);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pin = Drum(s * .149f), stay = V(s * .202f, head - .399f, -.796f);
                b.Hull(Wedge, s * .367f, -.401f, .094f, .13f, head - .515f, head - .385f, Joint, f.Edge);
                SiteBus(b, f, V(s * .367f, head - .413f, -.401f), pin, Vector3.forward, .111f, .76f);
                b.Hull(Circle6, stay.x, stay.z, .069f, .069f, head - .466f, stay.y + .023f, f.Plate, f.Edge);
                b.Tube(stay, pin, .018f, .013f, Steel);
                b.Tube(stay, Vector3.Lerp(stay, pin, .36f), .046f, .033f, f.Plate, 8, f.Badge);
                b.Tube(Drum(s * .098f), Drum(s * .134f), .123f, .123f, f.Edge, 16, Joint);
                b.Tube(pin, Drum(s * .218f), .078f, .067f, Joint, 8, f.Badge);
                b.Tube(Drum(s * .217f), Drum(s * .23f), .041f, .036f, Steel, 6, f.Stripe);
                b.Tube(V(s * .062f, head, -.157f), V(s * .062f, head - .195f, -.157f), .013f, .013f, Joint);
                Vector3 jaw = V(s * .131f, head - .328f, -.166f);
                b.Tube(V(s * .059f, head - .24f, -.166f), jaw, .038f, .029f, f.Edge, 6);
                b.Tube(jaw, V(s * .057f, head - .388f, -.166f), .032f, .017f, Steel, 6);
                b.Tube(jaw - Vector3.forward * .037f, jaw + Vector3.forward * .037f, .039f, .039f, Joint, 8, f.Badge);
            }
        }

        // Deep Berth HQ II
        static void BrigadeDeepBerthHQIIDetails(Forge b, Finish f)
        {
            // Paired tide lights stand forward of the retracting gate pockets.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .902f;
                b.Hull(Chamfer, s * .816f, 1.186f, .184f, .084f, -.105f, .156f, Joint, Steel, .09f);
                b.Shell(x, f.Plate, f.Plate, .62f,
                    (.118f, 1.182f, .098f, .083f), (.193f, 1.177f, .103f, .089f),
                    (.368f, 1.106f, .056f, .064f), (.425f, 1.086f, .097f, .091f));
                Vector3 foot = V(s * .687f, .148f, 1.185f), collar = V(x, .411f, 1.086f);
                b.Tube(foot, collar, .044f, .031f, Steel, 6);
                b.Tube(foot, Vector3.Lerp(foot, collar, .53f), .057f, .05f, f.Edge, 6);
                b.Hull(Circle6, x, 1.086f, .135f, .128f, .401f, .451f, f.Edge, f.Carbon, .07f);
                b.Hull(Circle6, x, 1.086f, .097f, .097f, .448f, .546f, Glass, Joint, .03f);
                b.Hull(Circle6, x, 1.086f, .102f, .102f, .479f, .514f, s < 0 ? f.Core : Lamp, Steel, .025f);
                for (int j = 0; j < 6; j++)
                {
                    Vector2 rim = Circle6[j] * .104f;
                    b.Post(x + rim.x, 1.086f + rim.y, .443f, .556f, .012f, f.Edge);
                }
                b.Hull(Circle6, x, 1.086f, .137f, .137f, .539f, .566f, f.Badge, f.Edge, .06f);
                b.Hull(Wedge, x, 1.086f, .115f, .159f, .561f, .634f, f.Plate, f.Stripe, .47f, 180);
            }
        }

        // Deep Berth Annex II
        static void BrigadeDeepBerthAnnexIIDetails(Spec d, Forge b, Finish f)
        {
            // Paired ballast pumps turn their bronze discharge elbows down into the dock wall.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .178f, y = d.FactoryRoof + .324f;
                b.Hull(Wedge, x, -.622f, .127f, .245f, y - .303f, y - .074f, Joint, Steel, .12f);
                b.Tube(V(x, y, -.889f), V(x, y, -.354f), .134f, .144f, f.Plate, 16);
                b.Tube(V(x, y, -.904f), V(x, y, -.853f), .138f, .159f, f.Edge, 16);
                b.Tube(V(x, y, -.764f), V(x, y, -.686f), .151f, .151f, f.Stripe, 16);
                for (int i = -1; i <= 1; ++i)
                {
                    float h = y + (i == 0 ? .14f : .121f);
                    b.Box(x + .071f * i, -.553f, .014f, .128f, h - .018f, h + .009f, i == 0 ? f.Badge : Steel);
                }
                b.Tube(V(x, y, -.418f), V(x, y, -.344f), .166f, .156f, f.Edge, 16, f.Carbon);
                b.Tube(V(x, y, -.348f), V(x, y, -.315f), .11f, .098f, Steel, 12, f.Badge);
                Vector3 bend = V(s * .332f, y - .056f, -.196f);
                b.Tube(V(x, y, -.338f), bend, .056f, .052f, f.Edge, 10);
                b.Tube(bend + V(0, .034f, 0), V(s * .332f, y - .311f, -.328f), .053f, .049f, f.Edge, 10);
                Vector3 pin = Vector3.right * (s * .064f);
                b.Tube(bend - pin, bend + pin, .071f, .071f, Joint, 8, f.Badge);
                b.Hull(Chamfer, bend.x, -.312f, .083f, .072f, y - .39f, y - .268f, f.Plate, Steel);
            }
        }

        // Deep Berth HQ III
        static void BrigadeDeepBerthHQIIIDetails(Forge b, Finish f)
        {
            // Caged harbor lights mark the two pontoon tips beyond the gate pockets.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .716f;
                const float z = 1.192f;
                b.Hull(Wedge, x, 1.213f, .191f, .108f, -.106f, .129f, Joint, f.Edge, .084f);
                b.Hull(Wedge, x, 1.211f, .179f, .106f, .124f, .163f, f.Edge, f.Plate, .068f);
                b.Hull(Circle6, x, z, .113f, .092f, .157f, .348f, f.Plate, Joint, .31f);
                for (int k = -1; k <= 1; k += 2)
                    b.Tube(V(x + k * .143f, .143f, 1.168f), V(x + k * .071f, .358f, z), .036f, .024f, f.Edge, 6);
                b.Hull(Circle6, x, z, .131f, .127f, .333f, .375f, f.Stripe, f.Edge, .09f);
                b.Hull(Circle6, x, z, .095f, .095f, .373f, .472f, Glass, Joint, .025f);
                b.Hull(Circle6, x, z, .098f, .098f, .401f, .444f, Lamp, Steel, .02f);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 p = Circle6[i] * .099f;
                    b.Post(x + p.x, z + p.y, .37f, .48f, .011f, f.Edge);
                }
                b.Hull(Circle6, x, z, .135f, .135f, .469f, .497f, f.Edge, Joint, .063f);
                b.Hull(Circle6, x, z, .126f, .126f, .492f, .552f, f.Plate, f.Badge, .51f);
                b.Post(x, z, .551f, .573f, .027f, f.Core);
            }
        }

        // Deep Berth Annex III
        static void BrigadeDeepBerthAnnexIIIDetails(Forge b, Finish f)
        {
            // Mooring winches sit beyond the sliding gate pockets on both pontoon noses.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .69f * s;
                Vector3 axle = V(x, .224f, 1.216f);
                b.Hull(Chamfer, x, 1.183f, .198f, .08f, .016f, .106f, Joint, Steel);
                b.Tube(axle - Vector3.right * .143f, axle + Vector3.right * .143f, .068f, .068f, f.Carbon, 12);
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 turn = axle + Vector3.right * (i * .038f);
                    b.Tube(turn - Vector3.right * .016f, turn + Vector3.right * .016f, .079f, .079f, Steel, 12);
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 side = Vector3.right * j;
                    b.Tube(axle + side * .094f, axle + side * .122f, .107f, .101f, f.Badge, 12, f.Edge);
                    b.Hull(Wedge, x + j * .16f, 1.207f, .035f, .101f, .071f, .303f, f.Plate, f.Edge, .27f);
                    b.Tube(axle + side * .145f, axle + side * .207f, .057f, .051f, Joint, 8, f.Stripe);
                    b.Tube(axle + side * .206f, axle + side * .218f, .029f, .025f, Steel, 6, f.Badge);
                    b.Box(x + j * .16f, 1.214f, .014f, .034f, .301f, .312f, j == s ? Lamp : f.Core);
                }
            }

            // Hooded work lights cantilever over the outboard bearings, clear of the gate.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 bearing = At(.85f, .227f, 1.212f);
                Vector3 head = At(1.007f, .574f, 1.138f);
                b.Tube(bearing, head, .044f, .031f, f.Plate, 6);
                b.Tube(At(.873f, .104f, .922f), head, .048f, .027f, f.Edge, 6);
                b.Tube(At(.879f, .294f, 1.191f), At(.961f, .469f, 1.15f), .059f, .046f, f.Stripe, 6);
                b.Hull(Wedge, head.x, head.z, .111f, .139f, .491f, .553f, Joint, f.Carbon, .11f, side * 24);
                b.Hull(Wedge, head.x, head.z, .143f, .194f, .548f, .627f, f.Edge, f.Plate, .42f, side * 24);
                b.Hull(Wedge, head.x, head.z, .091f, .131f, .621f, .638f, f.Stripe, f.Badge, .22f, side * 24);
                for (int i = -1; i <= 1; i++)
                    b.Tube(At(.964f + i * .031f, .527f, 1.19f), At(.937f + i * .031f, .517f, 1.246f),
                        .016f, .016f, Steel, 8, Lamp);
            }
        }

        // Counterveil
        static void BrigadeCounterveilDetails(Forge b, Finish f)
        {
            // Each leg hinge carries a fixed compound eye below the sweeping petals.
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 hinge = V(.697f * side, .995f, .49f * end);
                Vector3 aim = V(.72f * side, .73f, .69f * end).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, aim).normalized;
                Vector3 rise = Vector3.Cross(aim, across);
                Vector3 At(float depth) => hinge + aim * depth;
                b.Tube(At(.05f), At(.173f), .082f, .115f, Steel);
                b.Tube(At(.151f), At(.289f), .112f, .183f, f.Plate.Shade(1.52f));
                b.Tube(At(.271f), At(.296f), .182f, .186f, f.Stripe);
                b.Tube(At(.293f), At(.332f), .188f, .162f, f.Edge, 14, f.Badge);
                b.Tube(At(.329f), At(.344f), .144f, .14f, f.Carbon, 14, Glass);
                for (int i = -1; i <= 1; i++)
                {
                    float r = i == 0 ? .077f : .044f;
                    Vector3 eye = At(.341f) + across * (i * .061f) + rise * (i == 0 ? .049f : -.065f);
                    b.Tube(eye, eye + .024f * aim, r, r * .91f, Joint, 8, f.Edge);
                    b.Tube(eye + .021f * aim, eye + .042f * aim, r * .78f, r * .58f, f.Conduit, 8, f.Core);
                }
            }
        }

        // Raster Spike
        static void BrigadeRasterSpikeDetails(Forge b, Finish f)
        {
            // The outriggers clamp a hexagonal receiver to the mast, with one eye per open bay.
            b.Hull(Circle6, 0, 0, .203f, .203f, 1.022f, 1.076f, f.Edge, Joint, .08f);
            b.Hull(Circle6, 0, 0, .213f, .213f, 1.068f, 1.251f, f.Plate, Steel, .055f);
            b.Hull(Circle6, 0, 0, .226f, .226f, 1.245f, 1.296f, f.Edge, f.Plate, .21f);
            for (int i = 0; i < 3; i++)
            {
                float angle = (60 + i * 120) * Mathf.Deg2Rad;
                Vector3 axis = V(Mathf.Sin(angle), .21f, Mathf.Cos(angle)).normalized;
                Vector3 eye = V(0, 1.124f, 0) + axis * .253f;
                b.Tube(eye - axis * .116f, eye, .092f, .084f, Joint, 6, f.Badge);
                b.Tube(eye - axis * .004f, eye + axis * .015f, .069f, .062f, f.Carbon, 6, Glass);
                b.Tube(eye + axis * .012f, eye + axis * .023f, .027f, .022f, Steel, 6, f.Core);
            }
        }

        // Wide Raster
        static void BrigadeWideRasterDetails(Forge b, Finish f)
        {
            // The hexagonal receiver clamps both stabilizer roots to the mast. Each eye looks between two stays.
            b.Hull(Circle6, 0, 0, .249f, .249f, 1.006f, 1.126f, f.Edge, Joint, .17f);
            b.Hull(Circle6, 0, 0, .222f, .222f, 1.084f, 1.281f, f.Plate, Joint, .07f);
            b.Hull(Circle6, 0, 0, .268f, .268f, 1.252f, 1.363f, f.Edge, f.Plate, .36f);
            for (int i = 0; i < 3; i++)
            {
                float a = (60 + 120 * i) * Mathf.Deg2Rad;
                Vector3 axis = V(Mathf.Sin(a), .21f, Mathf.Cos(a));
                Vector3 eye = V(0, 1.136f, 0) + axis * .269f;
                b.Tube(eye - axis * .106f, eye, .096f, .086f, f.Edge, 8, f.Carbon);
                b.Tube(eye - axis * .014f, eye + axis * .018f, .072f, .067f, Joint, 8, Glass);
                b.Tube(eye + axis * .013f, eye + axis * .027f, .023f, .018f, Dark, 6, f.Core);
            }
        }

        // Quiet Cover
        static void BrigadeQuietCoverDetails(Forge b, Finish f)
        {
            // Three raised capacitor cells close a hexagonal circuit between the existing shield pylons.
            for (int angle = 60; angle < 360; angle += 120)
            {
                float a = angle * Mathf.Deg2Rad;
                Vector3 radial = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 cell = radial * .626f + Vector3.up * .912f;
                for (int side = -1; side <= 1; side += 2)
                    b.Tube(cell, radial * .308f + V(radial.z, 0, -radial.x) * (.533f * side) + Vector3.up * .796f, .047f, .036f, f.Edge, 6);
                b.Hull(Circle6, cell.x, cell.z, .132f, .119f, .838f, .978f, f.Plate, f.Edge, .16f, angle);
                b.Hull(Circle6, cell.x, cell.z, .093f, .081f, .971f, .99f, Joint, f.Carbon, .09f, angle);
                b.Tube(cell + .075f * Vector3.up, cell + .092f * Vector3.up, .042f, .035f, Steel, 6, f.Core);
            }
        }

        // Silence Vault
        static void BrigadeSilenceVaultDetails(Forge b, Finish f)
        {
            // Three compound eyes sit in the open bays beneath the spinning crown.
            for (int i = -1; i <= 1; i++)
            {
                float angle = i == 0 ? 180f : i * 39f;
                Vector3 radial = V(Mathf.Sin(angle * Mathf.Deg2Rad), 0, Mathf.Cos(angle * Mathf.Deg2Rad));
                Vector3 across = V(radial.z, 0, -radial.x);
                Vector3 normal = radial * .8f + Vector3.up * .6f;
                Vector3 rise = Vector3.Cross(normal, across);
                Vector3 eye = radial * .738f + Vector3.up * .708f;
                Vector3 shoe = radial * .698f;
                b.Hull(Wedge, shoe.x, shoe.z, .174f, .148f, .102f, .294f, Joint, f.Plate, .19f, angle);
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(shoe + across * (.082f * s) + Vector3.up * .261f,
                        eye + across * (.169f * s) - rise * .122f - normal * .062f, .049f, .033f, f.Edge, 6);
                b.Tube(eye - normal * .44f, eye - normal * .071f, .183f, .256f, f.Plate, 14);
                b.Tube(eye - normal * .074f, eye, .259f, .223f, f.Edge, 14, f.Badge);
                b.Tube(eye - normal * .002f, eye + normal * .018f, .196f, .178f, f.Carbon, 14, Glass);
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 lens = eye + across * (.081f * j) + rise * (j == 0 ? .093f : -.047f);
                    b.Tube(lens, lens + normal * .037f, .077f, .068f, Joint, 6, f.Edge);
                    b.Tube(lens + normal * .035f, lens + normal * .051f, .053f, .041f, f.Carbon, 6, f.Core);
                }
            }
        }

        // Mute Silo
        static void BrigadeMuteSiloDetails(Forge b, Finish f)
        {
            // Swept exhaust louvers flank the pressure regulator ahead of the split hatch.
            b.Hull(Wedge, 0, .684f, .518f, .235f, .281f, .509f, f.Plate, f.Edge, .105f);
            b.Hull(Wedge, 0, .684f, .451f, .202f, .504f, .527f, Joint, f.Carbon, .043f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pin = V(s * .436f, .48f, .613f);
                b.Tube(V(s * .659f, .328f, .485f), pin, .053f, .042f, Steel, 6);
                b.Tube(pin - Vector3.up * .066f, pin + Vector3.up * .048f, .062f, .049f, Joint, 6, f.Badge);
                for (int i = 0; i < 4; i++)
                {
                    float span = .334f - i * .031f;
                    float x = .037f + span * .5f, z = .568f + i * .068f, top = .628f - .021f * i;
                    b.Box(s * x, z, span * .511f, .018f, .512f, top, f.Plate, s * 13);
                    b.Box(s * x, z, span * .512f, .019f, top - .009f, top + .004f, i == 0 ? f.Badge : Steel, s * 13);
                }
            }
            b.Hull(Wedge, 0, .686f, .072f, .213f, .518f, .644f, Joint, f.Edge, .105f);
            b.Tube(V(0, .586f, .776f), V(0, .668f, .776f), .115f, .102f, f.Plate, 6, f.Badge);
            b.Tube(V(0, .666f, .776f), V(0, .677f, .776f), .078f, .073f, Joint, 6, f.Carbon);
            for (int i = -1; i <= 1; i++)
                b.Box(i * .034f, .776f, .009f, .037f, .675f, .682f, i == 0 ? f.Core : f.Stripe);
        }

        // Echo Node
        static void BrigadeEchoNodeDetails(Forge b, Finish f)
        {
            // A pair of dipping probes hangs beneath the swept horns on bronze pivots.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pivot = V(s * 1.051f, .175f, .612f);
                Vector3 axis = V(s * .64f, .24f, .73f);
                b.Tube(V(s * .991f, .349f, .388f), pivot, .076f, .062f, Joint);
                b.Tube(pivot, V(s * 1.094f, -.145f, .686f), .092f, .039f, f.Carbon);
                b.Tube(pivot - axis * .083f, pivot + axis * .079f, .108f, .121f, f.Plate, 12, f.Edge);
                b.Tube(pivot + axis * .075f, pivot + axis * .097f, .097f, .084f, Joint, 12, Glass);
                b.Tube(pivot + axis * .093f, pivot + axis * .107f, .039f, .029f, f.Badge, 8, f.Core);
            }
        }

        // Echo Lattice
        static void BrigadeEchoLatticeDetails(Forge b, Finish f)
        {
            // Three forked stays pin the listening mast to the dome below the rotating head.
            b.Hull(Circle6, 0, 0, .236f, .236f, .856f, .969f, f.Edge, Joint, .12f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Vector3 radial = V(Mathf.Sin(a), 0, Mathf.Cos(a)), tangent = V(radial.z, 0, -radial.x);
                Vector3 pin = radial * .565f + Vector3.up * .624f;
                Vector3 hub = radial * .184f + Vector3.up * .913f;
                b.Tube(pin - tangent * .11f, pin + tangent * .11f, .045f, .045f, Joint, 8, f.Edge);
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(pin + tangent * (.083f * s), hub, .026f, .018f, f.Edge, 6);
                b.Tube(hub, Vector3.Lerp(hub, pin, .39f), .077f, .057f, f.Plate, 6, f.Badge);
                b.Tube(pin, pin + radial * .021f + Vector3.up * .053f, .034f, .022f, Steel, 6, f.Core);
            }
        }

        // Rooftop Berth I
        static void BrigadeRooftopBerthIDetails(Forge b, Finish f)
        {
            // Brass-flanged fuel reels feed hexagonal couplings on the runway shoulders.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .697f;
                Vector3 hub = V(x, .472f, -.176f), axle = Vector3.right * .071f;
                b.Tube(hub - axle, hub + axle, .072f, .072f, f.Carbon, 12);
                for (int j = -1; j <= 1; j += 2)
                    b.Tube(hub + j * .88f * axle, hub + j * 1.29f * axle, .089f, .085f, f.Edge, 10, f.Plate);
                b.Tube(hub - 1.41f * axle, hub + 1.41f * axle, .034f, .034f, Steel);
                b.Tube(V(x, .415f, -.174f), V(x, .415f, .103f), .024f, .024f, f.Carbon);
                b.Hull(Circle6, x, .106f, .077f, .082f, .385f, .447f, Joint, f.Edge);
                b.Tube(V(x, .44f, .106f), V(x, .459f, .106f), .049f, .044f, Steel, 8, Dark);
            }
        }

        // Rooftop Berth II
        static void BrigadeRooftopBerthIIDetails(Forge b, Finish f)
        {
            // Brass straps secure a fuel cylinder to each shoulder under the folding leg.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .762f;
                Vector3 aft = V(x, .478f, -.126f), fore = V(x, .478f, .148f);
                b.Tube(aft, fore, .101f, .101f, Steel, 16);
                b.Tube(aft, V(x, .478f, -.185f), .101f, .062f, f.Plate, 16, Joint);
                b.Tube(fore, V(x, .478f, .203f), .101f, .052f, f.Plate, 16, f.Badge);
                for (int j = -1; j <= 1; j += 2)
                {
                    float z = .011f + j * .094f;
                    b.Tube(V(x, .478f, z - .018f), V(x, .478f, z + .018f), .112f, .112f, f.Edge, 16);
                }
                b.Hull(Circle6, s * .716f, .263f, .064f, .071f, .344f, .421f, Joint, f.Edge);
                b.Tube(V(x, .478f, .185f), V(x, .478f, .248f), .029f, .029f, f.Carbon);
                b.Tube(V(x, .478f, .232f), V(s * .716f, .409f, .263f), .029f, .032f, f.Carbon);
            }
        }

        // Stitch Bay
        static void BrigadeStitchBayDetails(Forge b, Finish f)
        {
            // A transverse spool of welding wire sits below the two tool arms.
            Vector3 Spindle(float x) => V(x, .492f, .666f);
            b.Tube(Spindle(-.192f), Spindle(.192f), .087f, .087f, Joint, 16);
            var copper = new Alloy(.874f, .376f, .136f, metal: .57f, roughness: .35f);
            for (int i = -3; i <= 3; i++)
                b.Tube(Spindle(i * .044f - .019f), Spindle(i * .044f + .019f), .103f, .099f, copper, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(Spindle(.154f * s), Spindle(.183f * s), .132f, .125f, f.Badge, 16, f.Edge);
                b.Tube(V(.227f * s, .318f, .505f), Spindle(.227f * s), .083f, .054f, f.Plate, 6);
                b.Tube(Spindle(.179f * s), Spindle(.286f * s), .071f, .056f, Steel, 8, f.Carbon);
            }
        }

        // Loom Bay
        static void BrigadeLoomBayDetails(Forge b, Finish f)
        {
            // A shared wire drum feeds the three loom arms between the sloping cable trays.
            Vector3 Axle(float x) => V(x, .39f, .793f);
            b.Tube(Axle(-.188f), Axle(.188f), .114f, .114f, f.Carbon, 16);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * .048f;
                b.Tube(Axle(x - .02f), Axle(x + .02f), .126f, .126f, f.Edge, 16);
                if (i % 2 == 0)
                    b.Tube(V(x, .51f, .812f), V(x, .571f, .452f), .013f, .013f, f.Badge);
            }
            b.Hull(Chamfer, 0, .429f, .147f, .058f, .489f, .611f, f.Carbon, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(Axle(s * .169f), Axle(s * .196f), .157f, .151f, Steel, 16, f.Plate);
                b.Shell(s * .228f, f.Plate, f.Edge, .43f,
                    (.111f, .714f, .054f, .134f), (.381f, .793f, .049f, .08f), (.47f, .793f, .035f, .047f));
                b.Tube(Axle(s * .19f), Axle(s * .288f), .063f, .05f, Joint, 8, f.Badge);
            }
        }

        // Spindle Veil
        static void BrigadeSpindleVeilDetails(Forge b, Finish f)
        {
            // Two opposing sets of bronze windings pinch around the Veil's central mast.
            b.Hull(Circle6, 0, 0, .284f, .284f, .515f, .582f, f.Plate, f.Edge, .08f);
            b.Hull(Circle6, 0, 0, .284f, .284f, 1.118f, 1.181f, f.Edge, f.Plate, .08f);
            b.Tube(V(0, .575f, 0), V(0, 1.125f, 0), .098f, .098f, f.Carbon, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                float y = .85f + s * .084f;
                b.Tube(V(0, y - .018f, 0), V(0, y + .018f, 0), .105f, .105f, f.Conduit, 12);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = Circle6[i] * .224f;
                b.Post(p.x, p.y, .575f, .619f, .036f, Joint);
                b.Post(p.x, p.y, 1.081f, 1.125f, .036f, Joint);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 q = Circle6[(i + 6 + s * 2) % 6] * .224f;
                    b.Tube(V(p.x, .6f, p.y), V(q.x, 1.1f, q.y), .018f, .018f, s == 1 ? f.Badge : f.Edge, 6);
                }
            }
        }

        // Undertow Cell
        static void BrigadeUndertowCellDetails(Forge b, Finish f)
        {
            // Each pressure cell carries a swept intake vane outside the turbine's blade tips.
            for (int i = 0; i < 6; i++)
            {
                float a = 30f + 60f * i;
                Quaternion turn = Quaternion.Euler(0, a, 0);
                Vector3 seat = turn * V(0, .713f, .447f);
                b.Tube(turn * V(0, .482f, .533f), seat, .057f, .073f, f.Plate, 8);
                Vector3 vane = turn * V(.063f, 0, .447f);
                b.Hull(Wedge, vane.x, vane.z, .071f, .177f, .677f, .866f, f.Carbon, f.Edge, .22f, a + 90f);
            }
        }

        // Weed Hook
        static void BrigadeWeedHookDetails(Forge b, Finish f)
        {
            // Mirrored ballast intakes sit in the striped shoulders between the floats and scanner.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .746f;
                b.Hull(Circle6, x, .032f, .121f, .179f, .238f, .327f, f.Plate, f.Edge, .085f);
                b.Hull(Circle6, x, .032f, .099f, .149f, .324f, .335f, f.Edge, f.Carbon, .045f);
                for (int j = -1; j <= 1; j++)
                    b.Box(x, .032f + j * .069f, j == 0 ? .086f : .062f, .014f, .331f, .354f,
                        j == 1 ? f.Badge : Steel, s * 17f);
            }
        }

        // Sea Stitch
        static void BrigadeSeaStitchDetails(Forge b, Finish f)
        {
            // Five hydrophones follow the curve of the bow beneath a shared brow.
            b.Hull(Wedge, 0, .79f, .279f, .237f, -.098f, .311f, f.Carbon, Joint, .072f);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * .091f, z = 1.017f - .019f * i * i;
                b.Tube(V(x, -.053f, z), V(x, .287f, z), .041f, .039f, Steel, 8);
                b.Tube(V(x, .18f, z), V(x, .248f, z), .045f, .045f, Glass, 8);
            }
            b.Hull(Wedge, 0, .794f, .302f, .274f, .271f, .386f, f.Edge, f.Plate, .19f);
            b.Hull(Circle6, 0, .757f, .129f, .129f, .375f, .403f, f.Badge, f.Edge);
            b.Hull(Circle6, 0, .757f, .097f, .097f, .4f, .41f, Joint, f.Carbon);
            b.Box(0, .757f, .055f, .014f, .407f, .414f, f.Core);
        }

        // Rasp
        static void BrigadeRaspDetails(Forge b, Finish f)
        {
            // A low, twin-eyed sensor hood follows the slope below the Rasp's traverse ring.
            b.Loft(0, f.Plate, f.Carbon, .48f, (.492f, .344f, .194f, .069f),
                (.614f, .296f, .264f, .092f), (.753f, .211f, .214f, .051f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = V(s * .126f, .349f, .704f);
                Vector3 gaze = V(s * .24f, .62f, .747f);
                b.Tube(eye - gaze * .102f, eye, .087f, .079f, f.Edge, 8, f.Carbon);
                b.Tube(eye - gaze * .006f, eye + gaze * .013f, .064f, .056f, Joint, 10, Glass);
                b.Tube(eye + gaze * .01f, eye + gaze * .018f, .024f, .018f, Dark, 8, f.Core);
            }
        }

        // Razor Coil
        static void BrigadeRazorCoilDetails(Forge b, Finish f)
        {
            // Three overlapping chitin shutters protect the intake between the front braces.
            b.Hull(Wedge, 0, .70f, .286f, .179f, .188f, .334f, Joint, f.Carbon, .12f);
            b.Hull(Wedge, 0, .617f, .265f, .158f, .319f, .443f, f.Carbon, f.Carbon, .16f);
            for (int i = 0; i < 3; i++)
            {
                float z = .797f - .078f * i, y = .351f + .065f * i;
                float width = .212f + .048f * i;
                b.Hull(Wedge, 0, z, width, .132f, y - .042f, y - .023f, f.Edge, f.Edge, .05f);
                b.Hull(Wedge, 0, z, width, .129f, y - .025f, y, f.Plate, f.Plate, .105f);
                b.Box(0, z + .076f, .042f, .029f, y - .005f, y + .004f, i == 2 ? f.Badge : f.Stripe);
            }
        }

        // Meshwall
        static void BrigadeMeshwallDetails(Forge b, Finish f)
        {
            // Hexagonal anchor blocks tie the two raised crests back to the wall.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .575f;
                b.Hull(Circle6, x, -.019f, .112f, .126f, .746f, .921f, f.Plate, f.Edge, .16f);
                b.Tube(V(x, .914f, -.019f), V(x, .944f, -.019f), .065f, .057f, Joint, 6, Steel);
                Vector3 root = V(x, .854f, -.019f), crest = V(s * .935f, 1.082f, -.019f);
                b.Tube(root, crest, .026f, .026f, Piston);
                b.Tube(root, Vector3.Lerp(root, crest, .63f), .056f, .044f, f.Edge, 6, Joint);
            }
        }
    }
}
