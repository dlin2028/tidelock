using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // A single continuous shell, from a dark joint to a mineralized ridge.
        // Sweep parallel sections to keep the inner surface of a bent rib from
        // folding back on itself. The tip can be narrow (fin) or broad (scute).
        private sealed partial class Forge
        {
            public void Rib(Vector3 root, Vector3 bend, Vector3 tip, float width, float depth,
                Finish f, Alloy ridge, Vector3 outward = default, float blunt = .07f)
            {
                const int sides = 8, steps = 6;
                Vector3 span = tip - root;
                Vector3 axis = span.normalized;
                // A curled outline can put the control point past the end cap.
                // Keep its lateral bow, but advance monotonically along the axis.
                float along = Vector3.Dot(bend - root, span) / span.sqrMagnitude;
                bend += span * (Mathf.Clamp(along, .1f, .9f) - along);
                if (outward == Vector3.zero) outward = Vector3.up;
                Vector3 cross = Vector3.Cross(outward, axis);
                if (cross.sqrMagnitude < .001f)
                    cross = Vector3.Cross(Mathf.Abs(axis.z) > .9f ? Vector3.up : Vector3.forward, axis);
                Vector3 lateral = cross.normalized;
                Vector3 dorsal = Vector3.Cross(axis, lateral);
                int first = vertices.Count;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float u = 1 - t;
                    Vector3 center = u * u * root + 2 * u * t * bend + t * t * tip;
                    float radius = (.72f + 2.18f * t) * u * (1 - .48f * t) + blunt * t * t;
                    float slope = 1.46f - 4.36f * t - .48f * (.72f + 2.92f * t - 6.54f * t * t) + 2 * blunt * t;
                    Vector3 tangent = 2 * (u * (bend - root) + t * (tip - bend));
                    for (int j = 0; j < sides; j++)
                    {
                        Vector2 p = Circle8[j];
                        Vector3 offset = lateral * (p.x * width) + dorsal * (p.y * depth);
                        Vector3 hoop = dorsal * (p.x * depth) - lateral * (p.y * width);
                        Vector3 normal = Vector3.Cross(hoop, tangent + offset * slope).normalized;
                        Alloy coat = j == 2 ? ridge : j > 4 ? f.Carbon : f.Plate;
                        if (k == steps && blunt < .2f && j <= 4) coat = f.Edge;
                        SmoothVertex(center + offset * radius, normal, coat);
                        if (k == 0) continue;
                        int a = first + sides * (k - 1) + j;
                        int b = first + sides * (k - 1) + (j + 1) % sides;
                        Triangle(a, b, a + sides);
                        Triangle(a + sides, b, b + sides);
                    }
                }
                int cap = vertices.Count;
                SmoothVertex(root, -axis, f.Carbon);
                SmoothVertex(tip, axis, f.Edge);
                for (int j = 0; j < sides; j++)
                {
                    int a = first + j, b = first + (j + 1) % sides;
                    Triangle(cap, b, a);
                    Triangle(cap + 1, a + steps * sides, b + steps * sides);
                }
            }
        }

        private void XebyllDesign(Design design, Spec d, int tier, Finish f)
        {
            if (!d.Building && !string.IsNullOrEmpty(d.ClassName)) return;
            Forge b = design.Hull;
            if (d.Building) XebyllSite(b, d, tier, f);
            else if (d.Layer == Layer.Air) XebyllFlight(design, d.Role, tier, f);
            else if (d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Role == Role.Destroyer)
                XebyllSea(design, d.Role, tier, f);
            // Legacy rosters already have a deck and their own moving assemblies.
            else if (d.Role == Role.Behemoth)
            {
                for (int s = -1; s <= 1; s += 2)
                    XebyllHatch(b, V(s * .677f, .901f, -.061f), .131f, .218f, .088f, f);
            }
            else
            {
                var frame = GroundFrame.For(d.Role, tier, 3);
                for (int s = -1; s <= 1; s += 2)
                    XebyllHatch(b, V(s * frame.Axle, frame.Deck + .053f, -.566f * frame.Length),
                        frame.Belt * .73f, .167f, .082f, f);
            }
        }

        private static void XebyllTorso(Forge b, bool walker, Finish f)
        {
            float shoulder = walker ? .812f : .654f;
            float height = walker ? 2.293f : 2.218f;
            float width = walker ? .241f : .19f;
            float length = walker ? .704f : .52f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * shoulder;
                // A split cowl encloses the muscle supply above the shoulder bearing.
                b.Loft(x, Joint, f.Plate, .618f,
                    (-1.15f * length, height - .088f, width * .515f, .056f),
                    (-.81f * length, height - .048f, width * .92f, .098f),
                    (-.39f * length, height - .032f, width * 1.044f, .112f),
                    (.123f * length, height - .083f, width, .108f),
                    (.726f * length, height - .218f, width * .49f, .032f));
                XebyllHatch(b, V(x, height + .069f, -.442f * length), width * .59f, length * .418f, .062f, f);
                // A fine stack of gill covers follows the slope ahead of the glass.
                int plates = walker ? 6 : 4;
                for (int i = 0; i < plates; i++)
                {
                    float t = (i + .5f) / plates;
                    float z = (.122f + .414f * t) * length;
                    float y = height + .026f - .14f * t;
                    b.Box(x, z, width * (.604f - .273f * t), .011f,
                        y - .024f, y + .007f, i == 0 ? f.Stripe : Joint);
                }
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float rail = edge * width;
                    b.Rib(V(x + rail * .395f, height - .189f, length * .62f),
                        V(x + rail * 1.62f, height + .322f, -.559f * length),
                        V(x + rail * .337f, height - .031f, -1.083f * length),
                        width * .157f, .041f, f, edge == s ? f.Stripe : FieldBronze, blunt: .41f);
                }
                // Paired muscle bundles tie the bronze shoulder collar to the elbow.
                for (int strand = -1; strand <= 1; strand++)
                {
                    float pin = x + .051f * strand;
                    b.Tube(V(pin, 1.95f, .147f), V(pin, ElbowHeight + .091f, ElbowReach + .081f),
                        .026f, .018f, strand == 0 ? FieldRubber : FieldRubber.Shade(.78f));
                    b.Tube(V(pin, 1.94f, -.133f), V(pin, 1.607f, -.129f), .023f, .016f, FieldRubber);
                }
                b.Tube(V(x - .121f, 1.599f, .237f), V(x + .121f, 1.599f, .237f), .059f, .059f, Joint, 10, FieldBronze);
                b.Tube(V(x, 2.029f, .123f), V(x * .61f, 1.858f, .301f), .057f, .039f, FieldRubber);
                b.Tube(V(x * .837f, 2.123f, -.395f), V(x * .41f, 1.729f, -.366f), .051f, .037f, FieldRubber);
                if (walker)
                {
                    b.Loft(x, Joint, FieldBronze, .428f,
                        (-.906f, 2.009f, .107f, .089f), (-.514f, 2.017f, .155f, .177f),
                        (-.182f, 2.021f, .109f, .152f));
                    b.Tube(V(x, 2.017f, -.739f), V(x, 2.017f, -.979f), .122f, .106f, Steel, 12, Dark);
                }
            }
        }

        private static void XebyllTurret(Forge b, int tier, bool siege, float size, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * size * .841f;
                float length = (siege ? 1.24f : 1.04f) * size;
                float radius = size * (.24f + .037f * tier);
                b.Loft(x, Joint, f.Plate, .543f,
                    (-length, size * .312f, radius * .74f, size * .213f),
                    (-length * .56f, size * .39f, radius, size * .327f),
                    (.26f * length, size * .365f, radius, size * .265f),
                    (.718f * length, size * .24f, radius * .75f, size * .115f));
                XebyllHatch(b, V(x, .672f * size, -.431f * length), radius * .687f, .45f * length, size * .099f, f);
            }
        }

        private static void XebyllFurnace(Forge b, Finish f)
        {
            // Four tracked bogies carry a stepped central deck. The tractor is
            // low in the bow, leaving the high central bank a view over it.
            b.Loft(0, Joint, f.Plate, .47f,
                (-1.511f, .36f, .483f, .184f), (-1.282f, .427f, .806f, .283f),
                (-.634f, .44f, .845f, .289f), (.348f, .44f, .851f, .288f),
                (1.129f, .426f, .798f, .252f), (1.562f, .381f, .478f, .146f));
            b.Hull(Chamfer, 0, .059f, .561f, .545f, .691f, .964f, Joint, f.Plate, .16f);
            b.Hull(Circle12, 0, .06f, .476f, .476f, .946f, .995f, FieldBronze, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .764f * s;
                b.Tube(V(.51f * s, .607f, -1.173f), V(.51f * s, .629f, 1.171f), .103f, .076f, FieldRubber);
                b.Loft(x, f.Carbon, f.Plate, .562f,
                    (-1.31f, .518f, .18f, .125f), (-.659f, .594f, .253f, .191f),
                    (.569f, .586f, .249f, .188f), (1.299f, .503f, .157f, .111f));
                for (int i = -2; i <= 2; i++)
                {
                    float z = i * .407f;
                    float y = .786f - .019f * i * i;
                    XebyllHatch(b, V(x, y, z), .109f, .164f, .049f, f);
                }
                b.Hull(Chamfer, .557f * s, 1.337f, .187f, .27f, .187f, .592f, Joint, f.Plate, .228f, s * -19);
                b.Box(.567f * s, 1.319f, .103f, .023f, .582f, .599f, f.Stripe, s * -19);
                b.Panel(.568f * s, 1.206f, .086f, .068f, .596f, f, s * -19);
            }
        }
    }
}
