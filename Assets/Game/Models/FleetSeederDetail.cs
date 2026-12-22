using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void SeederDetail(Forge body, Forge mount, Forge cradle, Forge barrel, Finish f, float length, float r)
        {
            // A louvered return manifold fills the bare quarter of the rear service deck.
            body.Hull(Carapace, .183f, -.837f, .134f, .16f, .397f, .483f, f.Carbon, BroodBronze);
            body.Panel(.183f, -.837f, .076f, .106f, .49f, f);
            body.Tube(V(.273f, .458f, -.884f), V(.362f, .527f, -.718f), .024f, .02f, f.Conduit);
            body.Tube(V(.358f, .524f, -.725f), V(.38f, .486f, -.561f), .021f, .024f, f.Conduit);

            for (int s = -1; s <= 1; s += 2)
            {
                SeederGuardPlates(body, f, s);

                // The pivot carries a concentric bearing and a flexible line up from the turntable.
                Vector3 Hub(float x) => V(s * x, .338f, .032f);
                mount.Tube(Hub(.266f), Hub(.286f), .056f, .052f, f.Carbon, 12, FieldBronze);
                mount.Tube(Hub(.282f), Hub(.297f), .035f, .027f, BroodBronze, 10, Joint);
                mount.Tube(Hub(.292f), Hub(.301f), .018f, .016f, Steel, 6, BroodVein);
                Vector3 elbow = V(s * .281f, .193f, .126f);
                Vector3 foot = V(s * .201f, .057f, .161f);
                mount.Tube(foot, elbow, .025f, .019f, f.Conduit);
                mount.Tube(elbow, Hub(.246f), .02f, .023f, f.Conduit);
                mount.Tube(foot, Vector3.Lerp(foot, elbow, .36f), .034f, .029f, BroodBronze, 8, Steel);
            }

            // A low, armored bridge over the moving piston. Its forward end stops at the collar.
            cradle.Loft(0, f.Carbon, f.Plate, .67f, (-.13f, .069f, .043f, .036f),
                (.047f, .106f, .077f, .057f), (.104f * length, .09f, .051f, .043f),
                (.163f * length, .072f, .027f, .023f));
            cradle.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 line = V(s * .094f, .087f, .069f);
                Vector3 bend = V(s * .115f, .078f, .097f * length);
                Vector3 end = V(s * r * 1.31f, -.044f, .16f * length);
                cradle.Tube(V(s * .041f, .097f, -.078f), line, .023f, .018f, BroodBronze);
                cradle.Tube(line, bend, .019f, .017f, BroodTeal);
                cradle.Tube(bend, end, .018f, .016f, BroodTeal);
                cradle.Tube(Vector3.Lerp(bend, end, .76f), end, .024f, .028f, BroodBronze, 8, Joint);
            }
            for (int i = 0; i < 4; i++)
            {
                float height = .171f - .009f * i;
                cradle.Box(0, .078f + .088f * i, .038f - .004f * i, .015f, height - .028f, height, f.Conduit);
            }

            // A hooded optic on one side follows elevation, independent of the barrel slide.
            Vector3 Lens(float z) => V(.159f, .127f, z);
            cradle.Tube(V(.044f, .119f, .045f), Lens(.122f), .027f, .02f, FieldBronze, 7);
            cradle.Tube(V(.048f, .089f, .311f), Lens(.256f), .025f, .018f, f.Carbon, 7);
            cradle.Tube(Lens(.089f), Lens(.144f), .029f, .048f, Joint, 10);
            cradle.Tube(Lens(.142f), Lens(.258f), .049f, .057f, f.Plate, 12, BroodBronze);
            cradle.Tube(Lens(.253f), Lens(.286f), .063f, .054f, BroodBronze, 12, Joint);
            cradle.Tube(Lens(.282f), Lens(.291f), .042f, .037f, Steel, 12, FieldGlass);
            cradle.Tube(Lens(.29f), Lens(.298f), .029f, .022f, BroodTeal, 12, f.Core);

            // Brace the undersides of the swept vanes without closing the air gaps.
            Vector3 At(float t) => Vector3.forward * (length * t);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 web = At(.264f + .068f * i) + V(s * (2.57f - .366f * i), 2.31f - .324f * i, 0) * r;
                    Vector3 root = At(.304f + .067f * i) + V(s * .79f, .578f, 0) * r;
                    barrel.Tube(root, web, .365f * r, .224f * r, i == 0 ? BroodBronze : f.Carbon, 7);
                }
                Vector3 vein = V(s * .71f, .693f, 0) * r;
                barrel.Tube(At(.536f) + vein * .92f, At(.893f) + vein * .602f,
                    .181f * r, .106f * r, BroodVein, 7);
            }
            barrel.Tube(At(.267f), At(.282f), r * 1.52f, r * 1.465f, Joint, 12, FieldBronze);
            barrel.Tube(At(.348f), At(.366f), r * 1.25f, r * 1.173f, f.Carbon, 12, BroodBronze);
            for (int i = 0; i < 3; i++)
            {
                float t = .548f + .025f * i;
                float width = r * (1.169f - i * .065f);
                barrel.Tube(At(t), At(t + .018f), width, width - r * .088f, i == 0 ? BroodBronze : f.Plate, 12, Joint);
            }
            barrel.Tube(At(.884f), At(.905f), r * .947f, r * .842f, BroodBronze, 12, FieldBronze);
            barrel.Tube(At(.951f), At(.964f), r * .72f, r * .688f, f.Conduit, 12, FieldBronze);
        }

        static void SeederGuardPlates(Forge body, Finish f, int side)
        {
            // Stations along the arched track guard. Each plate folds over its outer edge,
            // leaving the original teal ridge visible along the inside.
            Vector3 outboard = Vector3.right * side;
            void Plate(Vector3 front, float frontWidth, Vector3 rear, float rearWidth)
            {
                // Follow the guard's changing cross-section between stations. The small
                // gap at each end exposes a dark seam beneath the bronze retaining clip.
                Vector3 Rim(float t, float lateral, float height)
                {
                    var p = Vector3.Lerp(front, rear, t);
                    float w = Mathf.Lerp(frontWidth, rearWidth, t);
                    return V(side * (p.x + lateral * w), p.y + height * w,
                        p.z + (.13f * lateral + .059f * (height + .604f)) * w);
                }
                Vector3 a = Rim(.025f, .13f, -.131f);
                Vector3 b = Rim(.965f, .13f, -.131f);
                Vector3 c = Rim(.965f, .701f, -.092f);
                Vector3 d = Rim(.025f, .701f, -.092f);
                Vector3 e = Rim(.025f, 1.067f, -.549f);
                Vector3 g = Rim(.965f, 1.067f, -.549f);
                Vector3 h = Rim(.965f, .671f, -.859f);
                Vector3 j = Rim(.025f, .671f, -.859f);
                body.Quad(a, b, c, d, f.Plate, Vector3.up);
                body.Quad(d, c, g, e, f.Plate.Shade(.86f), outboard);
                body.Quad(e, g, h, j, f.Carbon, outboard);
                body.Quad(a, d, e, j, BroodBronze, Vector3.forward);
                body.Quad(b, c, g, h, Joint, Vector3.back);
                body.Tube(d, e, .011f, .009f, FieldBronze, 6);
            }
            Vector3 nose = V(.467f, .577f, .799f), rise = V(.548f, .626f, .666f);
            Vector3 crest = V(.591f, .644f, .501f), shoulder = V(.595f, .632f, .304f);
            Vector3 tail = V(.562f, .595f, .074f);
            Plate(nose, .117f, rise, .119f);
            Plate(rise, .119f, crest, .11f);
            Plate(crest, .11f, shoulder, .094f);
            Plate(shoulder, .094f, tail, .075f);
        }
    }
}
