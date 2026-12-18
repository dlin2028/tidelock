using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Blue Static
        static void BrigadeBlueStaticDetails(Forge b, Finish f)
        {
            // Three fixed antenna sectors share the fairing above the dorsal receiver.
            const float station = -.19f;
            b.Shell(0, Joint, f.Edge, 1,
                (.208f, station, .115f, .194f), (.237f, station, .342f, .342f),
                (.251f, station, .402f, .402f));
            b.Shell(0, Glass, f.Carbon, 1,
                (.25f, station, .394f, .394f), (.266f, station, .414f, .414f),
                (.296f, station, .414f, .414f), (.306f, station, .399f, .399f));
            b.Shell(0, f.Edge, f.Carbon, 1,
                (.303f, station, .408f, .408f), (.315f, station, .405f, .405f),
                (.333f, station, .37f, .37f), (.344f, station, .331f, .331f));
            var sector = Outline(-.27f,-1, .27f,-1, 1,-.18f, .91f,.28f, .55f,.79f,
                0,1, -.55f,.79f, -.91f,.28f, -1,-.18f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120;
                float radians = angle * Mathf.Deg2Rad;
                Vector3 radial = V(Mathf.Sin(radians), 0, Mathf.Cos(radians));
                Vector3 lateral = Vector3.Cross(Vector3.up, radial);
                Vector3 Point(float x, float z) => V(0, .363f, station) + radial * z + lateral * x;
                Vector3 center = Point(0, .188f);
                b.Hull(sector, center.x, center.z, .247f, .132f, .341f, .361f,
                    Steel, f.Plate.Shade(1.52f), .08f, angle);
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Quad(Point(0, .226f), Point(side * .181f, .16f),
                        Point(side * .171f, .205f), Point(0, .286f), f.Stripe, Vector3.up);
                    b.Face(Point(0, .191f), Point(side * .136f, .144f), Point(0, .21f), f.Badge, Vector3.up);
                }
            }
            b.Tube(V(0, .34f, station), V(0, .37f, station), .094f, .078f, f.Edge, 12, Dark);
            b.Tube(V(0, .368f, station), V(0, .379f, station), .053f, .035f, Steel, 10, f.Core);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(V(side * .315f, .124f, station), V(side * .204f, .237f, station),
                    .028f, .022f, Joint, 6);
                Vector3 lens = V(side * 1.54f, .055f, .842f);
                b.Tube(lens - Vector3.forward * .004f, lens + Vector3.forward * .005f,
                    .024f, .018f, f.Edge, 8, Hot);
            }
        }

        // Brisk
        static void BrigadeBriskDetails(Forge b, Finish f)
        {
            // Wide-baseline survey cameras sit at the two bends in the leading edge.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .354f;
                b.Loft(x, f.Carbon, f.Plate.Shade(1.6f), .5f,
                    (-.088f, .049f, .016f, .012f), (.064f, .061f, .076f, .07f),
                    (.222f, .061f, .087f, .07f), (.279f, .055f, .079f, .063f));
                b.Loft(x, f.Edge, f.Badge, .56f,
                    (.263f, .057f, .083f, .067f), (.296f, .054f, .08f, .063f));
                b.Loft(x, Glass.Shade(.65f), Glass.Shade(1.46f), .79f,
                    (.294f, .054f, .074f, .058f), (.325f, .049f, .072f, .056f),
                    (.35f, .045f, .058f, .045f));

                Vector3 eye = V(x + side * .015f, .045f, .35f);
                b.Tube(eye - Vector3.forward * .006f, eye + Vector3.forward * .006f,
                    .036f, .032f, Steel, 10, Dark);
                b.Tube(eye + Vector3.forward * .005f, eye + Vector3.forward * .01f,
                    .027f, .024f, f.Edge, 10, Glass);
                float lamp = x - side * .034f;
                b.Tube(V(lamp, .051f, .345f), V(lamp, .051f, .355f), .015f, .011f, Joint, 8, f.Core);

                Vector3 Mark(float dx, float z) => V(x + side * dx, .132f, z);
                b.Quad(Mark(-.035f, .217f), Mark(.035f, .169f), Mark(.035f, .116f),
                    Mark(-.035f, .154f), f.Stripe, Vector3.up);
                b.Face(Mark(-.035f, .138f), Mark(.035f, .101f), Mark(.035f, .074f), f.Badge, Vector3.up);
                b.Tube(V(side * 1.116f, .092f, .017f), V(side * 1.116f, .092f, .08f),
                    .013f, .009f, f.Edge, 6, Lamp);
            }
        }

        // Night Braid
        static void BrigadeNightBraidDetails(Forge b, Finish f)
        {
            // Canted relay arrays mount beyond the ends of the moving elevons.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.612f;
                b.Loft(x, Joint, f.Plate.Shade(1.35f), .58f,
                    (-.922f, .069f, .021f, .015f), (-.857f, .068f, .046f, .039f),
                    (-.731f, .066f, .063f, .054f), (-.594f, .066f, .058f, .042f),
                    (-.522f, .067f, .031f, .025f));
                b.Tube(V(x, .067f, -.536f), V(x, .067f, -.512f), .029f, .025f, f.Edge, 8, Glass);
                b.Tube(V(x, .067f, -.513f), V(x, .067f, -.507f), .014f, .011f, Glass, 8, f.Core);

                Vector3 Nose(float t) => V(side * (1.612f + .146f * t), .075f + .17f * t, -.556f - .372f * t);
                Vector3 Tail(float t) => Nose(t) - Vector3.forward * (.331f - .154f * t);
                Vector3 Panel(int face, float t, float chord, float lift = 0)
                {
                    float width = .047f - .029f * t;
                    float depth = Mathf.Lerp(.061f, .025f, t) + chord * (.211f - .085f * t);
                    return Nose(t) + V(side * face * (width + lift), 0, -depth);
                }
                for (int face = -1; face <= 1; face += 2)
                {
                    Vector3 outward = Vector3.right * (side * face);
                    Vector3 front = Panel(face, 0, 0), back = Panel(face, 0, 1);
                    Vector3 upper = Panel(face, 1, 0), lower = Panel(face, 1, 1);
                    b.Quad(Nose(0), front, upper, Nose(1), face < 0 ? f.Edge : f.Plate, Vector3.forward);
                    b.Quad(front, back, lower, upper, f.Plate.Shade(1.46f), outward);
                    b.Quad(back, Tail(0), Tail(1), lower, Joint, Vector3.back);
                    b.Quad(Nose(1), upper, lower, Tail(1), f.Badge, Vector3.up);
                    b.Quad(Nose(0), front, back, Tail(0), f.Carbon, Vector3.down);

                    void Band(float start, float end, float lead, float aft, float lift, Alloy paint)
                    {
                        b.Quad(Panel(face, start, lead, lift), Panel(face, start, aft, lift),
                            Panel(face, end, aft, lift), Panel(face, end, lead, lift), paint, outward);
                    }
                    Band(.29f, .85f, .08f, .91f, .002f, f.Carbon);
                    for (int row = 0; row < 3; row++)
                    {
                        float t = .315f + row * .18f;
                        Band(t, t + .147f, .13f, .77f, .004f, Glass.Shade(1.55f));
                        Band(t, t + .079f, .81f, .875f, .004f, row == 2 ? f.Core : f.Edge);
                    }
                    Band(.89f, .956f, 0, 1, .002f, f.Badge);
                }
            }

            b.Hull(Chamfer, 0, -.294f, .063f, .091f, .164f, .185f, f.Edge, f.Carbon);
            for (int row = 0; row < 3; row++)
            {
                float z = -.245f - .048f * row;
                b.Box(0, z, .045f - .007f * row, .017f, .183f, .194f, Steel);
                b.Box(0, z, .037f - .007f * row, .009f, .193f, .196f, row == 2 ? f.Core : Glass);
            }
        }

        // Cricket
        static void BrigadeCricketDetails(Forge b, Finish f)
        {
            // The low-flying Cricket draws air through broad dust separators ahead of the wing.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .369f;
                b.Loft(x, f.Carbon, f.Plate.Shade(1.56f), .43f,
                    (-.128f, .117f, .074f, .023f), (.094f, .132f, .121f, .075f),
                    (.325f, .136f, .151f, .071f), (.475f, .124f, .137f, .062f));
                b.Loft(x, f.Edge, f.Badge, .43f,
                    (.459f, .124f, .145f, .067f), (.5f, .124f, .149f, .068f));
                b.Loft(x, f.Carbon.Shade(.48f), Joint, .41f,
                    (.499f, .124f, .13f, .052f), (.506f, .124f, .125f, .048f));
                for (int vane = -1; vane <= 1; vane++)
                    b.Box(x + vane * .062f, .508f, .006f, .007f, .074f, .174f, vane == 0 ? f.Edge : Steel);
                b.Box(x, .501f, .032f, .004f, .061f, .07f, f.Core);

                Vector3 Flash(float across, float z) => V(x + side * across, .208f, z);
                b.Quad(Flash(-.081f, .316f), Flash(.08f, .241f), Flash(.08f, .171f),
                    Flash(-.081f, .219f), f.Stripe, Vector3.up);
                b.Face(Flash(-.081f, .194f), Flash(.08f, .15f), Flash(.08f, .111f), f.Badge, Vector3.up);
            }
        }

        // Seamripper
        static void BrigadeSeamripperDetails(Forge b, Finish f)
        {
            // Folded intake lips feed the buried engines from above the fixed wing.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3[] Section(float x, float lead, float height, float lip, float ridge, float aft) => new[]
                {
                    At(x, .047f, lead + .038f), At(x, .087f, lead),
                    At(x, height - .019f, lip - .016f), At(x, height, lip),
                    At(x, height - .009f, ridge), At(x, .047f, aft)
                };
                var root = Section(.47f, .174f, .145f, .079f, -.044f, -.352f);
                var bend = Section(.702f, .039f, .195f, -.053f, -.181f, -.454f);
                var outer = Section(1.106f, -.277f, .139f, -.343f, -.434f, -.612f);
                var tip = At(1.444f, .053f, -.695f);
                var throat = f.Carbon.Shade(.45f);
                var paint = new[] { Joint, throat, f.Badge, f.Plate.Shade(1.42f), f.Plate };
                for (int k = 0; k < paint.Length; k++)
                {
                    Vector3 normal = k == 2 ? Vector3.forward : Vector3.up;
                    b.Quad(bend[k], root[k], root[k + 1], bend[k + 1], paint[k], normal);
                    b.Quad(bend[k], outer[k], outer[k + 1], bend[k + 1], paint[k], normal);
                    b.Face(outer[k], tip, outer[k + 1], k == 1 ? f.Edge : paint[k], normal);
                }
                for (int k = 0; k < 4; k++)
                    b.Face(root[5], root[k], root[k + 1], Joint, Vector3.left * side);

                void Vanes(Vector3[] a, Vector3[] c, int count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        float t = i / (float)count;
                        float rake = i == 0 ? 0 : .27f / count;
                        b.Tube(Vector3.Lerp(a[1], c[1], t - rake), Vector3.Lerp(a[2], c[2], t + rake),
                            .007f, .012f, i == 0 ? f.Edge : Steel, 6);
                    }
                }
                Vanes(root, bend, 3);
                Vanes(bend, outer, 5);
                b.Tube(outer[1], outer[2], .007f, .012f, f.Edge, 6);

                Vector3 Flash(float t) => Vector3.Lerp(bend[3], outer[3], t) + Vector3.up * .002f;
                b.Face(Flash(.08f), Flash(.32f), bend[4] + Vector3.up * .002f, f.Edge, Vector3.up);
                b.Face(Flash(.38f), Flash(.48f), Vector3.Lerp(bend[4], outer[4], .23f) + Vector3.up * .002f,
                    f.Badge, Vector3.up);
                float x = side * .369f;
                b.Box(x, -.969f, .057f, .003f, .021f, .041f, f.Conduit);
                b.Box(x, -.972f, .046f, .002f, .027f, .035f, f.Core);
                for (int fin = -1; fin <= 1; fin++)
                    b.Box(x + .029f * fin, -.97f, .003f, .006f, .009f, .053f, Steel);
            }
        }

        // Breathknife
        static void BrigadeBreathknifeDetails(Forge b, Finish f)
        {
            // Forward-swept canards carry the pursuit optics at their reinforced roots.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Foil(float span, float chord, float rise = 0)
                {
                    float taper = 1 - .63f * span;
                    return V(side * (.07f + .36f * span), .016f + .064f * span + rise * taper,
                        .986f + .147f * span - .239f * chord * taper);
                }
                Vector3 lead = Foil(0, 0), tip = Foil(1, 0);
                Vector3 ridge = Foil(0, .28f, .029f), peak = Foil(1, .28f, .029f);
                Vector3 aft = Foil(0, 1), tail = Foil(1, 1);
                Vector3 keel = Foil(0, .28f, -.021f), lip = Foil(1, .28f, -.021f);
                b.Quad(lead, tip, peak, ridge, f.Edge, Vector3.up);
                b.Quad(ridge, peak, tail, aft, f.Plate.Shade(1.57f), Vector3.up);
                b.Quad(lead, tip, lip, keel, Steel, Vector3.down);
                b.Quad(keel, lip, tail, aft, f.Carbon, Vector3.down);
                b.Quad(tip, peak, tail, lip, f.Badge, side * Vector3.right);

                Vector3 Flash(float span, float chord) =>
                    Foil(span, chord, .029f * (1 - chord) / .72f) + Vector3.up * .002f;
                b.Quad(Flash(.64f, .28f), Flash(.85f, .28f), Flash(.93f, 1), Flash(.74f, 1), f.Stripe, Vector3.up);
                b.Face(Flash(.34f, .28f), Flash(.59f, .28f), Flash(.68f, .94f), f.Badge, Vector3.up);

                float x = side * .119f;
                b.Loft(x, Joint, f.Plate.Shade(1.35f), .57f,
                    (.728f, .026f, .018f, .017f), (.866f, .026f, .043f, .042f),
                    (.967f, .026f, .039f, .038f), (1.034f, .026f, .024f, .024f));
                b.Tube(V(x, .026f, 1.032f), V(x, .026f, 1.049f), .025f, .014f, f.Edge, 8, f.Core);
            }
        }

        // Black Stitch
        static void BrigadeBlackStitchDetails(Forge b, Finish f)
        {
            // Swept braces tie the tracking mast to each duct above the moving fan.
            var enamel = f.Plate.Shade(1.56f);
            b.Tube(V(0, .264f, 0), V(0, .313f, 0), .118f, .161f, f.Edge, 12);
            b.Tube(V(0, .311f, 0), V(0, .453f, 0), .158f, .143f, enamel, 12, Joint);
            b.Tube(V(0, .452f, 0), V(0, .486f, 0), .149f, .129f, Steel, 12, f.Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                (Vector3 lead, Vector3 ridge, Vector3 tail, Vector3 keel) Brace(
                    float x, float y, float z, float chord, float rise)
                {
                    Vector3 lead = V(side * x, y, z);
                    Vector3 spar = lead - Vector3.forward * (.32f * chord);
                    return (lead, spar + Vector3.up * rise, lead - Vector3.forward * chord,
                        spar - Vector3.up * (.71f * rise));
                }
                var root = Brace(.062f, .383f, .112f, .223f, .058f);
                var bend = Brace(.511f, .279f, .349f, .184f, .046f);
                var tip = Brace(1.169f, .12f, .259f, .081f, .021f);
                for (int segment = 0; segment < 2; segment++)
                {
                    var a = segment == 0 ? root : bend;
                    var c = segment == 0 ? bend : tip;
                    b.Quad(a.lead, c.lead, c.ridge, a.ridge, f.Edge, Vector3.up);
                    b.Quad(a.ridge, c.ridge, c.tail, a.tail, enamel, Vector3.up);
                    b.Quad(a.lead, c.lead, c.keel, a.keel, Joint, Vector3.down);
                    b.Quad(a.keel, c.keel, c.tail, a.tail, f.Carbon, Vector3.down);
                }
                Vector3 Mark(float span, float chord) => Vector3.Lerp(
                    Vector3.Lerp(bend.ridge, tip.ridge, span), Vector3.Lerp(bend.tail, tip.tail, span), chord)
                    + Vector3.up * .002f;
                b.Quad(Mark(.09f, 0), Mark(.29f, 0), Mark(.43f, 1), Mark(.23f, 1), f.Stripe, Vector3.up);
                b.Face(Mark(.34f, 0), Mark(.41f, 0), Mark(.48f, 1), f.Badge, Vector3.up);

                float lightX = side * 1.179f;
                b.Hull(Chamfer, lightX, .22f, .059f, .073f, .08f, .161f, f.Plate, f.Edge);
                b.Box(lightX, .293f, .04f, .008f, .095f, .138f, Glass);
                b.Box(lightX, .302f, .028f, .003f, .107f, .124f, f.Core);
            }
        }

        // Splinterwing
        static void BrigadeSplinterwingDetails(Forge b, Finish f)
        {
            // Each pair of adjacent lift ducts carries a swept panel of the radar veil.
            for (int side = -1; side <= 1; side += 2)
            for (int bay = -1; bay <= 1; bay += 2)
            {
                float z = bay * .4175f;
                float x = side * .723f;
                b.Hull(Chamfer, x, z, .117f, .142f, -.057f, .121f, Joint, f.Edge);
                b.Hull(Chamfer, x, z, .113f, .132f, .087f, .143f, f.Plate, f.Plate.Shade(1.54f));
                b.Hull(Wedge, x, z, .079f, .113f, .14f, .156f, Steel, f.Carbon, .085f);
                for (int cell = 0; cell < 3; cell++)
                {
                    float row = z - .065f + cell * .056f;
                    b.Box(x, row, .059f - cell * .008f, .021f, .154f, .163f, Glass.Shade(1.6f));
                }
                b.Box(x, z + .081f, .019f, .008f, .154f, .162f, f.Core);

                float reach = bay > 0 ? 1.164f : 1.254f;
                Vector3 Wing(float t, float chord, float rise)
                {
                    float front = Mathf.Lerp(.113f, -.157f, t);
                    float back = Mathf.Lerp(-.109f, -.219f, t);
                    float height = Mathf.Lerp(.044f, .14f, t) + rise * Mathf.Lerp(.063f, .0176f, t);
                    return V(side * Mathf.Lerp(.786f, reach, t), height, z + Mathf.Lerp(front, back, chord));
                }
                Vector3 lead = Wing(0, 0, 0), tip = Wing(1, 0, 0);
                Vector3 ridge = Wing(0, .34f, 1), peak = Wing(1, .34f, 1);
                Vector3 heel = Wing(0, 1, 0), tail = Wing(1, 1, 0);
                Vector3 keel = Wing(0, .34f, -.69f), baseTip = Wing(1, .34f, -.69f);
                b.Quad(lead, tip, peak, ridge, f.Edge, Vector3.up);
                b.Quad(ridge, peak, tail, heel, f.Plate.Shade(1.58f), Vector3.up);
                b.Quad(lead, tip, baseTip, keel, Joint, Vector3.down);
                b.Quad(keel, baseTip, tail, heel, f.Carbon, Vector3.down);
                b.Quad(tip, peak, tail, baseTip, f.Badge, side * Vector3.right);

                Vector3 Panel(float t, float chord) => Wing(t, chord, (1 - chord) / .66f) + Vector3.up * .002f;
                b.Quad(Panel(.15f, .4f), Panel(.64f, .4f), Panel(.54f, .87f), Panel(.09f, .87f), Glass, Vector3.up);
                b.Quad(Panel(.70f, .34f), Panel(.85f, .34f), Panel(.76f, 1), Panel(.59f, 1), f.Stripe, Vector3.up);
                b.Face(Panel(.89f, .34f), Panel(1, .34f), Panel(.79f, 1), f.Badge, Vector3.up);
            }
        }

        // Needle Rain
        static void BrigadeNeedleRainDetails(Forge b, Finish f)
        {
            // Overlapping hornet scales cover the spar joining the two canted stabilizers.
            b.Loft(0, Joint, f.Carbon, .59f,
                (-1.055f, .058f, .045f, .035f), (-.766f, .093f, .129f, .076f),
                (-.39f, .111f, .141f, .078f), (-.12f, .108f, .121f, .049f),
                (.115f, .089f, .065f, .025f));
            for (int i = 0; i < 3; i++)
            {
                float z = -.071f - i * .224f, y = i == 2 ? .104f : .122f;
                float w = i == 0 ? .12f : .142f;
                b.Loft(0, f.Plate, f.Plate.Shade(1.52f), .58f,
                    (z - .147f, y, .87f * w, .086f), (z - .084f, y, w, .103f),
                    (z + .072f, y - .012f, .89f * w, .068f),
                    (z + .136f, y - .031f, .69f * w, .025f));
                b.Loft(0, Joint, f.Edge, .58f, (z - .175f, y, .78f * w, .077f),
                    (z - .144f, y, .86f * w, .083f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 normal = V(-side * .29f, .372f, 0).normalized;
                Vector3 Fin(float t, float chord, float depth) =>
                    V(side * (.085f + .372f * t), .067f + .29f * t,
                        -.414f - .578f * t - chord * (.444f - .286f * t))
                    + normal * (depth * (.045f - .031f * t));
                Vector3 nose = Fin(0, 0, 0), tip = Fin(1, 0, 0);
                Vector3 heel = Fin(0, 1, 0), end = Fin(1, 1, 0);
                Vector3 ridge = Fin(0, .27f, 1), peak = Fin(1, .27f, 1);
                Vector3 keel = Fin(0, .27f, -.73f), lip = Fin(1, .27f, -.73f);
                b.Quad(nose, tip, peak, ridge, f.Edge, normal);
                b.Quad(ridge, peak, end, heel, f.Plate.Shade(1.65f), normal);
                b.Quad(nose, tip, lip, keel, f.Plate, -normal);
                b.Quad(keel, lip, end, heel, Joint, -normal);
                b.Quad(tip, peak, end, lip, f.Badge, Vector3.up);
                Vector3 Mark(float t, float c) => Fin(t, c, (1 - c) / .73f) + normal * .002f;
                b.Quad(Mark(.61f, .27f), Mark(.81f, .27f), Mark(.93f, 1), Mark(.75f, 1), f.Stripe, normal);
                b.Face(Mark(.51f, .27f), Mark(.57f, .27f), Mark(.69f, .94f), f.Badge, normal);

                float x = side * .124f;
                b.Loft(x, Joint, f.Plate.Shade(1.44f), .55f,
                    (.716f, .032f, .032f, .025f), (.883f, .021f, .066f, .061f),
                    (1.026f, .009f, .05f, .045f));
                Vector3 eye = V(x, .009f, 1.026f);
                b.Tube(eye - Vector3.forward * .003f, eye + Vector3.forward * .021f, .044f, .039f, f.Edge, 10, Glass);
                b.Tube(eye + Vector3.forward * .02f, eye + Vector3.forward * .029f, .024f, .018f, Glass, 8, f.Core);
            }
        }

        // Black Skimmer
        static void BrigadeBlackSkimmerDetails(Forge b, Finish f)
        {
            // Swept foreplanes carry a pair of low-altitude ranging optics at their roots.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Foil(float span, float chord, float lift)
                {
                    float taper = 1 - .625f * span;
                    return V(side * (.085f + .505f * span), .004f + .087f * span + lift * taper,
                        .948f - .408f * span - .248f * taper * chord);
                }
                void Skin(float start, float y0, float end, float y1, Alloy paint)
                {
                    b.Quad(Foil(0, start, y0), Foil(1, start, y0), Foil(1, end, y1), Foil(0, end, y1),
                        paint, end > start ? Vector3.up : Vector3.down);
                }
                Skin(0, 0, .14f, .021f, f.Edge);
                Skin(.14f, .021f, .4f, .027f, f.Plate.Shade(1.55f));
                Skin(.4f, .027f, 1, 0, f.Plate);
                Skin(1, 0, .26f, -.019f, f.Carbon);
                Skin(.26f, -.019f, 0, 0, Joint);
                Vector3 tip = Foil(1, .26f, -.019f), outward = Vector3.right * side;
                b.Face(tip, Foil(1, 0, 0), Foil(1, .14f, .021f), f.Badge, outward);
                b.Face(tip, Foil(1, .14f, .021f), Foil(1, .4f, .027f), Steel, outward);
                b.Face(tip, Foil(1, .4f, .027f), Foil(1, 1, 0), Steel, outward);

                Vector3 Flash(float span, float chord) =>
                    Foil(span, chord, .045f * (1 - chord)) + Vector3.up * .002f;
                b.Quad(Flash(.52f, .4f), Flash(.71f, .4f), Flash(.82f, .96f), Flash(.67f, .96f), f.Stripe, Vector3.up);
                b.Face(Flash(.74f, .4f), Flash(.82f, .4f), Flash(.85f, .96f), f.Badge, Vector3.up);

                float x = side * .149f;
                b.Loft(x, Joint, f.Plate.Shade(1.32f), .47f,
                    (.602f, .012f, .021f, .024f), (.724f, .019f, .055f, .052f),
                    (.849f, .017f, .048f, .045f), (.913f, .014f, .032f, .029f));
                b.Tube(V(x, .014f, .906f), V(x, .014f, .93f), .029f, .024f, f.Edge, 8, Glass);
                b.Tube(V(x, .014f, .929f), V(x, .014f, .937f), .014f, .009f, Glass, 8, f.Core);
            }
        }

        // Hookwing
        static void BrigadeHookwingDetails(Forge b, Finish f)
        {
            // The wingtip curls forward to brace the sonar fairing above the fixed wing.
            for (int side = -1; side <= 1; side += 2)
            {
                (Vector3 nose, Vector3 ridge, Vector3 tail, Vector3 keel) Section(
                    float x, float y, float z, float chord, float dx, float dy)
                {
                    Vector3 nose = V(side * x, y, z);
                    Vector3 spar = nose - Vector3.forward * (.27f * chord);
                    Vector3 offset = V(side * dx, dy, 0);
                    return (nose, spar + offset, nose - Vector3.forward * chord, spar - offset * .72f);
                }
                var hook = new[]
                {
                    Section(1.402f, .038f, -.19f, .274f, .018f, 0),
                    Section(1.482f, .198f, -.156f, .206f, .017f, .006f),
                    Section(1.361f, .283f, -.049f, .151f, -.002f, .016f),
                    Section(1.133f, .036f, .174f, .158f, -.019f, .012f)
                };
                for (int i = 0; i < 3; i++)
                {
                    var a = hook[i];
                    var c = hook[i + 1];
                    Vector3 normal = a.ridge - a.keel + c.ridge - c.keel;
                    b.Quad(a.nose, c.nose, c.ridge, a.ridge, i == 1 ? f.Badge : f.Edge, normal);
                    b.Quad(a.ridge, c.ridge, c.tail, a.tail, i == 1 ? f.Stripe : f.Plate.Shade(1.6f), normal);
                    b.Quad(a.nose, c.nose, c.keel, a.keel, Steel, -normal);
                    b.Quad(a.keel, c.keel, c.tail, a.tail, f.Carbon, -normal);
                }
                Vector3 lens = V(side * 1.133f, .01459f, .247f);
                b.Tube(lens - Vector3.forward * .009f, lens + Vector3.forward * .013f,
                    .039f, .032f, f.Edge, 10, Glass);
                b.Tube(lens + Vector3.forward * .012f, lens + Vector3.forward * .019f,
                    .018f, .011f, Glass, 10, f.Core);
            }
        }

        // Quickstow
        static void BrigadeQuickstowDetails(Forge b, Finish f)
        {
            // Paired sling winches sit between the fan ducts, directly above the cable pickups.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Drum(float z) => V(side * .576f, .051f, z);
                b.Tube(Drum(-.143f), Drum(.143f), .106f, .106f, Steel, 16);
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end * .191f;
                    b.Hull(Wedge, side * .418f, z, .076f, .264f, .008f, .213f,
                        f.Plate, f.Plate.Shade(1.48f), .22f, -side * 90);
                    b.Tube(Drum(end * .087f), Drum(end * .128f), .146f, .132f, f.Edge, 16, Joint);
                    b.Tube(Drum(end * .022f), Drum(end * .068f), .111f, .111f, f.Carbon, 16);
                    b.Box(side * .548f, z, .047f, .014f, .21f, .222f, end > 0 ? Lamp : f.Core);
                }
            }
        }

        // Pathfold
        static void BrigadePathfoldDetails(Forge b, Finish f)
        {
            // Five swept yokes carry the cradle's tie-downs up to a common load beam.
            b.Loft(0, f.Carbon, f.Stripe, .45f,
                (-1.032f, .077f, .038f, .034f), (-.871f, .193f, .087f, .066f),
                (-.535f, .216f, .104f, .069f), (.214f, .216f, .104f, .069f),
                (.518f, .193f, .087f, .066f), (.695f, .131f, .038f, .028f));
            for (int station = -2; station <= 2; station++)
            {
                float z = -.09f + station * .323f;
                bool end = Mathf.Abs(station) == 2;
                float crown = end ? .222f : .246f;
                b.Shell(0, f.Plate, end ? f.Edge : f.Plate.Shade(1.48f), .42f,
                    (-.024f, z, .351f, .042f), (.099f, z - .009f, .366f, .056f),
                    (.149f, z - .026f, .318f, .054f), (crown - .023f, z - .063f, .227f, .045f),
                    (crown, z - .087f, .089f, .038f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pivot = V(side * .358f, .093f, z - .009f);
                    Vector3 axis = Vector3.right * side;
                    b.Tube(pivot - axis * .046f, pivot + axis * .023f, .053f, .046f, Joint, 10, f.Edge);
                    if (end) b.Tube(pivot + axis * .022f, pivot + axis * .032f, .028f, .022f, Steel, 8, f.Carbon);
                }
                float roof = end ? .265f : .285f;
                b.Hull(Chamfer, 0, z - .087f, .073f, .042f, roof - .021f, roof + .012f, Steel, f.Carbon);
                b.Box(0, z - .087f, .034f, .01f, roof + .009f, roof + .017f, f.Core);
            }
        }
    }
}
