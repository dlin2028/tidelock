using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void ZenithDetail(Forge bed, Forge mount, Forge cradle, Forge barrel, Finish f)
        {
            // The sealed service hatch follows the centerline of the rear apron.
            IskurHatch(bed, f, 0, -.736f, .373f, .121f);
            // A segmented steel skirt closes the gap under the overhanging deck.
            bed.Hull(Circle6, 0, 0, .57f, .631f, -.184f, -.003f, Joint, f.Edge, .045f);
            bed.Hull(Circle6, 0, 0, .615f, .681f, .002f, .069f, f.Edge, Steel, .043f);
            for (int i = 0; i < Circle6.Length; i++)
            {
                Vector2 a = Circle6[i], b = Circle6[(i + 1) % Circle6.Length];
                Vector3 Point(float t, float y, float radius)
                {
                    Vector2 q = Vector2.Lerp(a, b, t);
                    return V(q.x * radius, y, q.y * radius * 1.108f);
                }
                Vector3 normal = Point(.5f, 0, 1);
                bed.Quad(Point(.082f, -.136f, .56f), Point(.918f, -.136f, .56f),
                    Point(.952f, -.077f, .592f), Point(.048f, -.077f, .592f), f.Edge, normal);
                bed.Quad(Point(.048f, -.077f, .592f), Point(.952f, -.077f, .592f),
                    Point(.918f, -.029f, .557f), Point(.082f, -.029f, .557f), Steel, normal);
                Vector3 tangent = Point(1, 0, 1) - Point(0, 0, 1);
                bed.Face(Point(.082f, -.136f, .56f), Point(.048f, -.077f, .592f),
                    Point(.082f, -.029f, .557f), f.Carbon, -tangent);
                bed.Face(Point(.918f, -.136f, .56f), Point(.952f, -.077f, .592f),
                    Point(.918f, -.029f, .557f), f.Carbon, tangent);
            }
            cradle.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                ZenithLevelingJack(bed, f, s, .976f, .877f, .193f, V(.867f * s, .206f, .482f));
                ZenithLevelingJack(bed, f, s, 1.237f, -.671f, .371f, V(1.111f * s, .337f, -.41f));
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 foot = V(.384f * s, .056f, .326f * j);
                    Vector3 head = V(.49f * s, .205f, .392f * j);
                    bed.Tube(foot, head, .051f, .033f, f.Edge, 6);
                    bed.Tube(Vector3.Lerp(foot, head, .49f), head, .053f, .062f, f.Plate, 6);
                }

                // The two ends of the transverse rangefinder sit on the swept cheek supports.
                float x = .411f * s;
                mount.Hull(Chamfer, x, -.295f, .058f, .112f, .802f, .906f, f.Edge, f.Plate, .23f);
                mount.Box(x, -.288f, .034f, .058f, .905f, .913f, f.Conduit);
                Vector3 pivot = V(s * .459f, .855f, -.315f);
                mount.Tube(pivot, pivot + Vector3.right * (s * .012f), .035f, .032f, Steel, 10, f.Plate);
                mount.Tube(pivot, pivot + Vector3.right * (s * .013f), .021f, .016f, Joint, 8, f.Conduit);
                Vector3 Eye(float z) => V(x, .852f, z);
                mount.Tube(Eye(-.218f), Eye(-.172f), .056f, .048f, f.Plate, 10, Joint);
                mount.Tube(Eye(-.179f), Eye(-.162f), .036f, .033f, f.Edge, 10, Glass);
                mount.Tube(Eye(-.164f), Eye(-.158f), .016f, .011f, Glass, 8, f.Core);
                mount.Tube(Eye(-.369f), V(.339f * s, .669f, -.152f), .014f, .012f, f.Conduit, 6);

                // Vents taper with the buffer housing, inside the struts' sweep.
                float x0 = s * .106f;
                cradle.Box(x0, .379f, .013f, .142f, -.137f, -.061f, f.Carbon, -s * 6);
                for (int i = -2; i <= 2; i++)
                {
                    float z = .379f + i * .053f;
                    cradle.Box(x0 + s * (.011f - .0056f * i), z, .012f, .012f,
                        -.133f, -.065f, f.Plate, -s * 6);
                }
                Vector3 rail = V(s * .087f, -.013f, .26f);
                Vector3 seat = V(s * .072f, -.012f, .747f);
                cradle.Tube(rail, seat, .018f, .013f, Piston, 8);
                cradle.Tube(rail, Vector3.Lerp(rail, seat, .52f), .027f, .022f, f.Edge, 8, Steel);
                cradle.Tube(seat, seat + Vector3.forward * .037f, .024f, .023f, f.Plate, 8, Joint);

                ZenithCeramicPanels(barrel, f, s);
            }

            // Focus rings on the elevation sight and a hood around its glass.
            Vector3 Sight(float z) => V(-.242f, .164f, z);
            cradle.Tube(Sight(.039f), Sight(.125f), .041f, .042f, f.Plate, 12, Joint);
            cradle.Tube(Sight(.266f), Sight(.318f), .061f, .059f, f.Edge, 12, Joint);
            cradle.Tube(Sight(.312f), Sight(.328f), .045f, .04f, f.Conduit, 12, Glass);
            cradle.Tube(Sight(.325f), Sight(.333f), .023f, .018f, Glass, 12, f.Core);

            // The probe collar and index marks travel with the recoiling tube.
            Vector3 Tip(float z) => V(0, 0, z);
            barrel.Tube(Tip(2.786f), Tip(2.841f), .073f, .062f, f.Conduit, 12, Steel);
            barrel.Tube(Tip(2.837f), Tip(2.912f), .058f, .044f, Piston, 12);
            barrel.Tube(Tip(3.141f), Tip(3.158f), .042f, .042f, f.Plate, 12);
            barrel.Tube(Tip(3.198f), Tip(3.248f), .044f, .061f, f.Conduit, 12, Steel);
        }

        static void ZenithLevelingJack(Forge b, Finish f, int side, float x, float z, float seat, Vector3 brace)
        {
            x *= side;
            Vector3 Axis(float y) => V(x, y, z);
            b.Tube(Axis(.07f), Axis(.099f), .089f, .084f, f.Edge, 10, Steel);
            if (seat > .3f)
            {
                b.Tube(Axis(.11f), Axis(.179f), .088f, .084f, f.Plate, 10, Joint);
                b.Tube(Axis(seat - .112f), Axis(seat - .067f), .081f, .087f, f.Carbon, 10);
            }

            // Inclined tie rods connect the foot clevises to the underside of each cantilever.
            Vector3 toe = Axis(.08f) + V(-side * .044f, 0, -Mathf.Sign(z) * .105f);
            Vector3 pin = Vector3.right * .046f;
            b.Tube(toe - pin, toe + pin, .029f, .029f, f.Edge, 8, Steel);
            b.Tube(toe, brace, .018f, .019f, Piston, 8);
            b.Tube(Vector3.Lerp(toe, brace, .39f), brace, .033f, .038f, f.Conduit, 8, Steel);
            b.Tube(Vector3.Lerp(toe, brace, .41f), Vector3.Lerp(toe, brace, .54f),
                .037f, .038f, f.Plate, 8);
            for (int i = -1; i <= 1; i++)
                b.Box(x + .074f * i, z + (i == 0 ? .073f : 0), .009f, .014f,
                    seat + .129f, seat + .136f, f.Plate);
        }

        static void ZenithCeramicPanels(Forge b, Finish f, int side)
        {
            // Follow the tapered spar in ZenithTube. Wrap the tiles beneath it to leave
            // the recessed dorsal strip and the central return lines exposed.
            Vector3 root = V(side * .101f, .037f, 1.041f), nose = V(side * .038f, 0, 2.76f);
            Vector3 axis = (nose - root).normalized;
            Vector3 outer = Vector3.Cross(Vector3.up, axis).normalized * side;
            Vector3 top = Vector3.Cross(axis, outer) * side;
            Vector3 Point(float t, int edge, float lip)
            {
                float w = Mathf.Lerp(.105f, .023f, t), h = .112f * Mathf.Lerp(1, .55f, t);
                (float x, float y) = edge switch
                {
                    0 => (.19f * w, -h - lip),
                    1 => (.68f * w + .57f * lip, -h - lip),
                    2 => (w + lip, .1f * h),
                    3 => (.69f * w + .57f * lip, h + lip),
                    _ => (.22f * w, h + lip)
                };
                return Vector3.Lerp(root, nose, t) + outer * x + top * y;
            }

            void Tile(float start, float end, float thickness, Alloy face)
            {
                for (int edge = 0; edge < 4; edge++)
                {
                    Vector3 normal = edge == 0 ? -top : edge == 3 ? top : outer;
                    Vector3 a = Point(start, edge, thickness), d = Point(start, edge + 1, thickness);
                    Vector3 c = Point(end, edge + 1, thickness), p = Point(end, edge, thickness);
                    b.Quad(a, p, c, d, edge == 2 ? face.Shade(.83f) : face, normal);
                    b.Quad(a, d, Point(start, edge + 1, -.003f), Point(start, edge, -.003f), f.Edge, -axis);
                    b.Quad(p, c, Point(end, edge + 1, -.003f), Point(end, edge, -.003f), Steel, axis);
                    if (edge == 0)
                        b.Quad(a, p, Point(end, edge, -.003f), Point(start, edge, -.003f), f.Carbon, -outer);
                    if (edge == 3)
                        b.Quad(d, c, Point(end, edge + 1, -.003f), Point(start, edge + 1, -.003f), f.Carbon, -outer);
                }
            }
            Tile(.044f, .184f, .021f, f.Plate);
            Tile(.205f, .434f, .014f, f.Plate.Shade(.87f));
            Tile(.453f, .689f, .012f, f.Plate);
            Tile(.706f, .754f, .01f, f.Stripe);
            Tile(.77f, .951f, .008f, f.Plate);

            // Recessed optical datum strip on the outboard lower facet.
            Vector3 Datum(float t, float u) => Vector3.Lerp(Point(t, 1, .023f), Point(t, 2, .023f), u);
            b.Quad(Datum(.061f, .22f), Datum(.166f, .22f), Datum(.166f, .84f),
                Datum(.061f, .84f), f.Carbon, outer);
            for (int i = 0; i < 4; i++)
            {
                float t = .074f + i * .024f;
                Vector3 Offset(float dt, float u) => Datum(t + dt, u) + outer * .003f;
                b.Quad(Offset(0, .32f), Offset(.011f, .32f), Offset(.015f, .74f),
                    Offset(.004f, .74f), i == 0 ? f.Core : Steel, outer);
            }
        }
    }
}
