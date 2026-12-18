using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Each coating reserves two units of TEXCOORD1.x. The fractional part
        // remains the team paint weight. Negative values belong to scenery.
        private enum Coating { Standard, Field, Chitin, Ceramic, Grown }

        private readonly struct Alloy
        {
            public readonly Color Color;
            public readonly Vector4 Mark;

            public Alloy(float r, float g, float b, float livery = 0, float emissive = 0, float metal = .14f,
                float roughness = .53f, Coating coating = Coating.Standard)
            {
                Color = new Color(r, g, b);
                Mark = new Vector4(2 * (int)coating + livery, emissive, metal, roughness);
            }

            private Alloy(Color color, Vector4 mark)
            {
                Color = color;
                Mark = mark;
            }

            public Alloy Shade(float value) => new Alloy(new Color(Color.r * value, Color.g * value, Color.b * value), Mark);
        }

        internal static Color PowerColor(int faction) => faction switch
        {
            1 => new Color(1, .156f, .037f),
            2 => new Color(.5f, .185f, 1),
            3 => new Color(1, .65f, .034f),
            _ => new Color(.032f, .789f, 1)
        };

        private readonly struct Finish
        {
            public readonly Alloy Plate, Edge, Stripe, Badge, Carbon, Conduit, Core;
            public readonly int Faction;

            public Finish(int faction, bool mobile = false, Layer layer = default)
            {
                Faction = faction;
                Carbon = new Alloy(.091f, .099f, .102f, 0, 0, .09f, .73f);
                // Keep the same fabrication and service markings ashore, afloat
                // and in flight. Exposed fittings use the darker edge finishes.
                bool marine = mobile && layer == Layer.Naval;
                bool air = mobile && layer == Layer.Air;
                bool submerged = mobile && layer == Layer.Sub;
                switch (faction)
                {
                    case 1:
                        // Graphite armour with folded seams and worn ochre edges.
                        Plate = new Alloy(.234f, .261f, .288f, metal: .26f, roughness: .55f, coating: Coating.Chitin);
                        if (marine) Plate = Plate.Shade(1.34f);
                        if (air) Plate = Plate.Shade(1.1f);
                        Edge = new Alloy(.597f, .424f, .212f, metal: .38f, roughness: .51f);
                        Badge = new Alloy(.817f, .578f, .24f);
                        Stripe = new Alloy(.397f, .365f, .296f, .37f);
                        Core = new Alloy(.648f, .346f, .131f, emissive: mobile ? .14f : 1.71f, roughness: .18f);
                        Conduit = new Alloy(.335f, .277f, .212f, metal: .42f, roughness: .45f);
                        break;
                    case 2:
                        // Pearl composite on dark titanium spars. The optical
                        // coating is confined to the instruments and glazing.
                        Plate = new Alloy(.72f, .739f, .728f, metal: .14f, roughness: .46f, coating: Coating.Ceramic);
                        if (marine) Plate = Plate.Shade(.91f);
                        Edge = new Alloy(.308f, .34f, .398f, metal: .52f, roughness: .39f);
                        Badge = new Alloy(.199f, .207f, .282f);
                        Stripe = new Alloy(.326f, .393f, .443f, .38f);
                        Core = new Alloy(.382f, .373f, .592f, emissive: mobile ? .16f : 1.72f, roughness: .166f);
                        Conduit = new Alloy(.269f, .277f, .351f, metal: .41f, roughness: .35f);
                        break;
                    case 3:
                        // Fired copper shells on a blackened frame. Inspection
                        // windows share the blue-green tint of the culture cells.
                        Plate = new Alloy(.464f, .251f, .201f, metal: .19f, roughness: .52f, coating: Coating.Grown);
                        if (marine) Plate = new Alloy(.398f, .256f, .231f, metal: .21f, roughness: .57f, coating: Coating.Grown);
                        if (air) Plate = new Alloy(.481f, .267f, .211f, metal: .18f, roughness: .53f, coating: Coating.Grown);
                        Edge = new Alloy(.615f, .38f, .246f, metal: .41f, roughness: .46f);
                        Carbon = new Alloy(.139f, .108f, .106f, metal: .37f, roughness: .54f);
                        Badge = new Alloy(.737f, .604f, .465f);
                        Stripe = new Alloy(.132f, .347f, .325f, .32f);
                        Core = new Alloy(.102f, .455f, .399f, emissive: mobile ? .18f : 1.78f, roughness: .165f);
                        Conduit = new Alloy(.122f, .266f, .235f, metal: .32f, roughness: .35f);
                        break;
                    default:
                        Core = new Alloy(.197f, .516f, .615f, emissive: mobile ? 1.67f : 1.81f, roughness: .185f);
                        Conduit = new Alloy(.176f, .317f, .38f, metal: .26f, roughness: .45f);
                        Plate = new Alloy(.403f, .443f, .353f, .012f, 0, .17f, .616f, Coating.Field);
                        Edge = new Alloy(.605f, .593f, .489f, 0, 0, .31f, .556f);
                        Stripe = new Alloy(.315f, .454f, .385f, .42f);
                        Badge = new Alloy(.91f, .89f, .75f);
                        if (air || marine || submerged)
                        {
                            // Low-visibility aircraft paint, haze grey topsides and a dark submarine coating.
                            Plate = layer switch
                            {
                                Layer.Sub => new Alloy(.195f, .219f, .235f, metal: .08f, roughness: .71f),
                                Layer.Naval => new Alloy(.529f, .567f, .594f, metal: .12f, roughness: .59f),
                                _ => new Alloy(.406f, .455f, .505f, metal: .19f, roughness: .54f)
                            };
                            Edge = Plate.Shade(1.18f);
                            Stripe = new Alloy(.32f, .356f, .393f, .35f);
                            Badge = new Alloy(.74f, .759f, .766f);
                        }
                        return;
                }
                // Anechoic tiles cover the pressure hull. Keep the faction's
                // exposed trim on the sail, sensors and control planes.
                if (submerged)
                {
                    Plate = new Alloy(.154f, .181f, .199f, metal: .08f, roughness: .74f);
                    Edge = Edge.Shade(.74f);
                }
            }
        }

        private static readonly Alloy Dark = new Alloy(.102f, .112f, .119f, 0, 0, .06f, .77f);
        private static readonly Alloy Steel = new Alloy(.376f, .394f, .402f, 0, 0, .85f, .285f);
        // Oil-polished slides stay smooth under the articulated machine tools.
        private static readonly Alloy Piston = new Alloy(.63f, .659f, .662f, metal: .96f, roughness: .213f);
        private static readonly Alloy Joint = new Alloy(.195f, .213f, .221f, 0, 0, .65f, .49f);
        private static readonly Alloy Warning = new Alloy(.774f, .495f, .186f);
        private static readonly Alloy Glass = new Alloy(.049f, .119f, .144f, .038f, .015f, .18f, .153f);
        private static readonly Alloy Lamp = new Alloy(.71f, .759f, .734f, .19f, .41f, .06f, .21f);
        private static readonly Alloy Hot = new Alloy(.957f, .612f, .26f, .045f, .68f, .09f, .23f);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float x, float z) => new Vector2(x, z);
        private static Vector2[] Outline(params float[] xz)
        {
            var outline = new Vector2[xz.Length / 2];
            for (int i = 0; i < outline.Length; i++) outline[i] = P(xz[2 * i], xz[2 * i + 1]);
            return outline;
        }

        private static readonly Vector2[] Rectangle = Outline(-1,-1, 1,-1, 1,1, -1,1);
        private static readonly Vector2[] Chamfer = Outline(-.84f,-1, .84f,-1, 1,-.84f, 1,.84f, .84f,1, -.84f,1, -1,.84f, -1,-.84f);
        private static readonly Vector2[] Wedge = Outline(-.70f,-1, .70f,-1, 1,-.38f, .61f,.68f, .24f,1, -.24f,1, -.61f,.68f, -1,-.38f);
        private static readonly Vector2[] Pierced = Outline(-.58f,-1, .58f,-1, 1,-.16f, .68f,.68f, 0,1, -.68f,.68f, -1,-.16f);
        private static readonly Vector2[] Carapace = Outline(-.47f,-1, .47f,-1, .83f,-.72f, 1,.02f, .80f,.66f, .38f,1, -.38f,1, -.80f,.66f, -1,.02f, -.83f,-.72f);
        private static readonly Vector2[] Circle6 = Circle(6);
        private static readonly Vector2[] Circle8 = Circle(8);
        private static readonly Vector2[] Circle12 = Circle(12);

        private static Vector2[] Circle(int count)
        {
            var points = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI * 2 * i / count;
                points[i] = P(Mathf.Cos(a), Mathf.Sin(a));
            }
            return points;
        }

        private static Vector2[] Armor(int faction)
        {
            switch (faction)
            {
                case 1: return Wedge;
                case 2: return Pierced;
                case 3: return Carapace;
                default: return Chamfer;
            }
        }

        // Bake proportions once, before uploading meshes. Instance matrices stay
        // uniform, so a rotating wheel or a sweeping arm cannot shear as it turns.
        private static void ApplyHullProfile(Design design)
        {
            Vector3 scale = design.Profile;
            if (scale == Vector3.one) return;
            design.Hull.Reshape(scale);
            design.Width *= scale.x;
            design.Length *= scale.z;
            design.Draft *= scale.y;
            var contact = design.Contact;
            design.Contact = (contact.Kind, contact.Axle * scale.x, contact.Belt * scale.x);
            for (int i = 0; i < design.Fixed.Count; i++)
            {
                var socket = design.Fixed[i];
                for (int j = 0; j < socket.Tips.Length; j++)
                    socket.Tips[j] = Vector3.Scale(socket.Tips[j], scale);
                design.Fixed[i] = (socket.Slot, socket.Tips, Vector3.Scale(socket.Direction, scale).normalized);
            }
        }

        private static void ApplyPartProfile(Forge part, Motion motion, Vector3 scale, ref Vector3 pivot,
            ref Vector3 axis, ref Vector3 tip, Vector3[] tips, int barrel)
        {
            // The hinge offset belongs to the turntable, while the base rides the hull.
            Vector3 local = motion switch
            {
                Motion.Wheel => V(scale.x, scale.y, scale.y),
                Motion.Auger => V(scale.y, scale.y, scale.z),
                Motion.Gun or Motion.Housing or Motion.Rammer or Motion.Traverse or Motion.Fan or Motion.Sweep or Motion.Beacon =>
                    V(scale.x, scale.y, scale.x),
                Motion.Rotor => Vector3.one * scale.x,
                _ => scale
            };
            if (motion is Motion.Gun or Motion.Housing or Motion.Rammer)
            {
                Vector3 root = Vector3.Scale(pivot - axis, scale);
                axis = Vector3.Scale(axis, local);
                pivot = root + axis;
            }
            else
            {
                pivot = Vector3.Scale(pivot, scale);
                if (motion == Motion.Aileron) axis = Vector3.Scale(axis, local).normalized;
                if (motion == Motion.Fabricator) axis = Vector3.Scale(axis, scale);
                if (motion == Motion.Ramp) axis.z *= scale.z;
            }
            part.Reshape(local);
            tip = Vector3.Scale(tip, local);
            if (tips == null) return;
            // Independently moving sleeves populate one shared array in sequence.
            if (barrel >= 0) tips[barrel] = Vector3.Scale(tips[barrel], local);
            else for (int i = 0; i < tips.Length; i++) tips[i] = Vector3.Scale(tips[i], local);
        }

        private sealed partial class Forge
        {
            public List<(Vector3 Point, float Radius)> Exhausts;
            public void Exhaust(Vector3 point, float radius) =>
                (Exhausts ??= new List<(Vector3, float)>()).Add((point, radius));

            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<Vector4> marks = new List<Vector4>();
            private readonly List<Vector2> panels = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            readonly List<(int Start, int End)> trim = new List<(int, int)>();

            // Append fittings in the same mesh so all distances use one draw.
            // The intermediate view retains the new silhouette on the compact
            // chassis. Below 14 px radius we use just the compact chassis.
            int closeUpStart = -1;
            public void BeginCloseUp() => closeUpStart = indices.Count;

            public void Reshape(Vector3 scale)
            {
                Vector3 inverse = V(1 / scale.x, 1 / scale.y, 1 / scale.z);
                for (int i = 0; i < vertices.Count; i++)
                {
                    vertices[i] = Vector3.Scale(vertices[i], scale);
                    normals[i] = Vector3.Scale(normals[i], inverse).normalized;
                }
                if (Exhausts == null) return;
                for (int i = 0; i < Exhausts.Count; i++)
                {
                    var vent = Exhausts[i];
                    Exhausts[i] = (Vector3.Scale(vent.Point, scale), vent.Radius * Mathf.Min(scale.x, scale.y));
                }
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, Alloy alloy, Vector3 expected)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, expected) < 0)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                    normal = -normal;
                }
                int i = vertices.Count;
                panels.Add(P(.5f, .5f));
                panels.Add(P(.5f, 0));
                panels.Add(P(.5f, 0));
                Vertex(a, normal, alloy);
                Vertex(b, normal, alloy);
                Vertex(c, normal, alloy);
                indices.Add(i);
                indices.Add(i + 1);
                indices.Add(i + 2);
            }

            private void Vertex(Vector3 pos, Vector3 normal, Alloy alloy)
            {
                vertices.Add(pos);
                normals.Add(normal);
                colors.Add(alloy.Color);
                marks.Add(alloy.Mark);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Alloy alloy, Vector3 expected)
            {
                // At centimetre scale a valid face on a large hull can fall below
                // Unity's normalization epsilon. Scale the edges before crossing.
                Vector3 normal = Vector3.Cross((b - a) * 100, (c - a) * 100).normalized;
                int i = vertices.Count;
                if (Vector3.Dot(normal, expected) < 0)
                {
                    Vector3 swap = b;
                    b = d;
                    d = swap;
                    normal = -normal;
                }
                if (alloy.Mark.y > 1)
                {
                    float across = (b - a).sqrMagnitude;
                    float along = (d - a).sqrMagnitude;
                    float span = Mathf.Sqrt(Mathf.Max(across, along));
                    if (span > .135f)
                    {
                        if (across > along) (a, b, c, d) = (d, a, b, c);
                        int fins = Mathf.Clamp(Mathf.RoundToInt(span * 22), 4, 28);
                        alloy = new Alloy(.252f, .265f, .251f, .115f, -fins, .58f, .46f);
                    }
                }
                Vertex(a, normal, alloy);
                Vertex(b, normal, alloy);
                Vertex(c, normal, alloy);
                Vertex(d, normal, alloy);
                panels.Add(Vector2.zero);
                panels.Add(Vector2.right);
                panels.Add(Vector2.one);
                panels.Add(Vector2.up);
                indices.Add(i);
                indices.Add(i + 1);
                indices.Add(i + 2);
                indices.Add(i);
                indices.Add(i + 2);
                indices.Add(i + 3);
            }

            public void Hull(Vector2[] shape, float x, float z, float sx, float sz, float bottom, float top,
                Alloy side, Alloy face, float inset = .14f, float rotation = 0)
            {
                float angle = rotation * Mathf.Deg2Rad;
                float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
                int start = indices.Count;
                // Folded plate has a straight skirt and a narrow shoulder.
                if (shape == Chamfer || shape == Rectangle) inset *= .69f;
                float seam = Mathf.Lerp(bottom, top, shape == Chamfer || shape == Rectangle ? .76f : .54f);
                Vector3 At(int i, float y, float size)
                {
                    Vector2 p = shape[i] * size;
                    p.x *= sx;
                    p.y *= sz;
                    return V(x + c * p.x + s * p.y, y, z - s * p.x + c * p.y);
                }

                Vector3 center = Vector3.zero;
                for (int i = 0; i < shape.Length; i++) center += At(i, top, 1 - inset);
                center /= shape.Length;
                Vector3 underside = V(center.x, bottom, center.z);
                for (int i = 0; i < shape.Length; i++)
                {
                    int j = (i + 1) % shape.Length;
                    Vector3 a = At(i, bottom, 1 - inset * .52f), b = At(j, bottom, 1 - inset * .52f);
                    Vector3 u = At(i, seam, 1), v = At(j, seam, 1);
                    Vector3 m = At(i, top, 1 - inset), n = At(j, top, 1 - inset);
                    Vector3 outward = (u + v) * .5f - V(center.x, seam, center.z);
                    float tint = .98f + ((i * 3 + 1) % 5) * .009f;
                    Quad(a, b, v, u, side.Shade(tint * .81f), outward);
                    Quad(u, v, n, m, side.Shade(tint), outward);
                    Face(center, m, n, face, Vector3.up);
                    Face(underside, a, b, side.Shade(.58f), Vector3.down);
                }
                if (sx * sz < .012f && top - bottom < .25f && face.Mark.y == 0)
                    trim.Add((start, indices.Count));
            }

            public void Box(float x, float z, float sx, float sz, float bottom, float top, Alloy color, float rotation = 0)
            {
                float angle = rotation * Mathf.Deg2Rad;
                float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
                if (Mathf.Approximately(bottom, top))
                {
                    Quad(Corner(0, top), Corner(1, top), Corner(2, top), Corner(3, top), color, Vector3.up);
                    return;
                }
                if (sx > .068f && sz > .068f && top - bottom > .078f)
                {
                    float bevel = Mathf.Min(.012f, Mathf.Min(sx, sz) * .12f);
                    float shoulder = top - Mathf.Min(bevel, (top - bottom) * .16f);
                    Vector3 Rim(int i, float y, float inset)
                    {
                        var corner = Rectangle[(i % 8) / 2];
                        bool alongX = ((i + 1) & 2) == 0;
                        float u = corner.x * (sx - inset - (alongX ? 0 : bevel * 1.45f));
                        float v = corner.y * (sz - inset - (alongX ? bevel * 1.45f : 0));
                        return V(x + c * u + s * v, y, z - s * u + c * v);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 a = Rim(i, shoulder, 0), b = Rim(i + 1, shoulder, 0);
                        Vector3 ap = Rim(i, top, bevel), bp = Rim(i + 1, top, bevel);
                        Vector3 low = Rim(i, bottom, 0), next = Rim(i + 1, bottom, 0);
                        Vector3 outward = (a + b) * .5f - V(x, shoulder, z);
                        Quad(low, next, b, a, color.Shade(.91f), outward);
                        Quad(a, b, bp, ap, color, outward + Vector3.up);
                        Face(V(x, top, z), ap, bp, color, Vector3.up);
                        Face(V(x, bottom, z), next, low, color.Shade(.65f), Vector3.down);
                    }
                    return;
                }
                Vector3 Corner(int i, float y)
                {
                    Vector2 p = Rectangle[i];
                    return V(x + c * p.x * sx + s * p.y * sz, y, z - s * p.x * sx + c * p.y * sz);
                }
                Quad(Corner(0, top), Corner(1, top), Corner(2, top), Corner(3, top), color, Vector3.up);
                int first = indices.Count - 6;
                Quad(Corner(0, bottom), Corner(1, bottom), Corner(2, bottom), Corner(3, bottom), color.Shade(.65f), Vector3.down);
                for (int i = 0; i < Rectangle.Length; i++)
                {
                    int j = (i + 1) % Rectangle.Length;
                    Vector3 a = Corner(i, bottom), b = Corner(j, bottom);
                    Quad(a, b, Corner(j, top), Corner(i, top), color.Shade(.84f), (a + b) * .5f - V(x, bottom, z));
                }
                if (sx * sz < .008f && top - bottom < .20f && color.Mark.y == 0)
                    trim.Add((first, indices.Count));
            }

            public void Loft(float x, Alloy skin, Alloy crown, float power,
                params (float z, float y, float halfWidth, float halfHeight)[] stations)
                => Skin(x, skin, crown, power, false, stations);

            public void Shell(float x, Alloy skin, Alloy crown, float power,
                params (float y, float z, float halfWidth, float halfLength)[] stations)
                => Skin(x, skin, crown, power, true, stations);

            void Skin(float x, Alloy skin, Alloy crown, float power, bool vertical,
                (float along, float center, float width, float radius)[] stations)
            {
                const int sides = 16;
                // Square off fabricated casings while preserving round fuselages.
                if (power < 1) power *= Mathf.Lerp(.68f, 1, Mathf.InverseLerp(.48f, 1, power));
                static float Curve(float t, float exponent) =>
                    Mathf.Abs(t) < .00001f ? 0 : Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), exponent);

                Vector3 Point(int k, float s, float t)
                {
                    var ring = stations[k];
                    float offset = ring.center + ring.radius * t;
                    float px = x + ring.width * s;
                    return vertical ? V(px, ring.along, offset) : V(px, offset, ring.along);
                }

                int first = vertices.Count;
                int last = stations.Length - 1;
                for (int j = 0; j < sides; j++)
                {
                    float a = 2 * Mathf.PI * j / sides;
                    float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    float s = Curve(cos, power), t = Curve(sin, power);
                    float nx = Curve(cos, 2 - power), ny = Curve(sin, 2 - power);
                    for (int k = 0; k <= last; k++)
                    {
                        var ring = stations[k];
                        Vector3 p = Point(k, s, t);
                        Vector3 span = Point(Mathf.Min(last, k + 1), s, t) - Point(Mathf.Max(0, k - 1), s, t);
                        float radial = ny / ring.radius;
                        Vector3 n = V(nx / ring.width, vertical ? 0 : radial, vertical ? radial : 0);
                        if (vertical) n.y = -Vector3.Dot(span, n) / span.y;
                        else n.z = -Vector3.Dot(span, n) / span.z;
                        bool upper = vertical ? k * 3 >= last * 2 : t >= .55f;
                        SmoothVertex(p, n.normalized, upper ? crown : skin);
                    }
                }

                Vector3 axis = vertical ? Vector3.up : Vector3.forward;
                int stride = stations.Length;
                int lower = vertices.Count;
                SmoothVertex(Point(0, 0, 0), -axis, skin);
                SmoothVertex(Point(last, 0, 0), axis, vertical ? crown : skin);
                for (int j = 0; j < sides; j++)
                {
                    int i = first + j * stride;
                    SmoothVertex(vertices[i], -axis, skin);
                    SmoothVertex(vertices[i + last], axis, vertical ? crown : skin);
                }
                for (int j = 0; j < sides; j++)
                {
                    int a = vertical ? (j + 1) % sides : j;
                    int b = vertical ? j : (j + 1) % sides;
                    for (int k = 0; k < last; k++)
                    {
                        int i = first + a * stride + k, next = first + b * stride + k;
                        Triangle(i, next, next + 1);
                        Triangle(i, next + 1, i + 1);
                    }
                    Triangle(lower, lower + 2 + b * 2, lower + 2 + a * 2);
                    Triangle(lower + 1, lower + 3 + a * 2, lower + 3 + b * 2);
                }
            }

            void SmoothVertex(Vector3 p, Vector3 normal, Alloy alloy)
            {
                Vertex(p, normal, alloy);
                panels.Add(P(.5f, .5f));
            }

            void Triangle(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }

            public void Tube(Vector3 from, Vector3 to, float start, float end, Alloy side, int count = 8, Alloy? cap = null)
            {
                Vector3 span = to - from;
                float length = span.magnitude;
                if (length < .00001f || start + end <= 0) return;
                int first = indices.Count;
                Vector3 axis = span / length;
                Vector3 across = Vector3.Cross(axis, Mathf.Abs(axis.y) > .95f ? Vector3.forward : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(axis, across);
                if (side.Mark.x >= 0 && Mathf.Max(start, end) > .09f) count = Mathf.Max(count, 14);
                Alloy baseColor = side.Shade(.7f), tipColor = cap ?? side;
                int origin = vertices.Count;
                SmoothVertex(from, -axis, baseColor);
                SmoothVertex(to, axis, tipColor);
                // UV0 outside the panel range marks the end of an optical
                // tube or a dark port. Side walls keep their usual projection.
                bool port = cap.HasValue && end > 0 && (tipColor.Mark.y > .25f ||
                    (tipColor.Mark.w < .19f && tipColor.Mark.z < .4f) ||
                    (tipColor.Mark.w > .67f && tipColor.Mark.z < .105f));
                bool curved = port && (tipColor.Mark.y > .25f || tipColor.Mark.w < .19f);
                if (port) panels[origin + 1] = P(3, 0);
                for (int i = 0; i < count; i++)
                {
                    float a = Mathf.PI * 2 * i / count;
                    Vector3 r = across * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vector3 n = (r * length + axis * (start - end)).normalized;
                    Vector3 u = from + r * start, v = to + r * end;
                    SmoothVertex(u, n, side);
                    SmoothVertex(v, n, side);
                    SmoothVertex(u, -axis, baseColor);
                    SmoothVertex(v, curved ? (axis + .47f * r).normalized : axis, tipColor);
                    if (port) panels[panels.Count - 1] = P(3 + Mathf.Cos(a), Mathf.Sin(a));
                    int p = origin + 2 + 4 * i, q = origin + 2 + 4 * ((i + 1) % count);
                    if (start > 0)
                    {
                        Triangle(p, q, q + 1);
                        Triangle(origin, q + 2, p + 2);
                    }
                    if (end > 0)
                    {
                        Triangle(p, q + 1, p + 1);
                        Triangle(origin + 1, p + 3, q + 3);
                    }
                }
                if (Mathf.Max(start, end) < .097f && length < .435f && side.Mark.y == 0)
                    trim.Add((first, indices.Count));
            }

            // Track rollers are part of the fixed hull. Keep their circular
            // cross sections round when the tread run is stretched.
            public void Roller(Vector3 profile, Vector3 from, Vector3 to, float start, float end,
                Alloy side, int count, Alloy? cap = null)
            {
                int first = vertices.Count;
                Tube(from, to, start, end, side, count, cap);
                if (profile.y == profile.z) return;
                float factor = profile.y / profile.z;
                for (int i = first; i < vertices.Count; i++)
                {
                    Vector3 v = vertices[i], n = normals[i];
                    v.z = from.z + (v.z - from.z) * factor;
                    n.z /= factor;
                    vertices[i] = v;
                    normals[i] = n.normalized;
                }
            }

            public void Post(float x, float z, float lower, float upper, float radius, Alloy color)
                => Tube(V(x, lower, z), V(x, upper, z), radius, radius * .86f, color, 6);

            public void Panel(float x, float z, float width, float length, float y, Finish finish, float rotation = 0)
            {
                Box(x, z, width, length, y - .025f, y, Dark, rotation);
                float angle = rotation * Mathf.Deg2Rad;
                float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
                for (int i = -2; i <= 2; i++)
                {
                    float offset = i * length * .30f;
                    Box(x + s * offset, z + c * offset, width * .79f, length * .072f, y - .003f, y + .011f, finish.Edge.Shade(.71f), rotation);
                }
            }

            public void Chevrons(float x, float z, float y, float size, Alloy alloy, int count = 2)
            {
                for (int i = 0; i < count; i++)
                {
                    float pz = z - i * size;
                    Box(x - size * .42f, pz, size * .11f, size * .67f, y, y, alloy, 48);
                    Box(x + size * .42f, pz, size * .11f, size * .67f, y, y, alloy, -48);
                }
            }

            void BakeOcclusion()
            {
                if (vertices.Count < 40) return;
                const int width = 32;
                var top = new float[width * width];
                Array.Fill(top, float.NegativeInfinity);
                int Cell(float p) => Mathf.Clamp(Mathf.RoundToInt(p * 10 + 15.5f), 1, width - 2);
                float[] lit = null;
                Color light = Color.black;
                for (int i = 0; i < vertices.Count; i++)
                {
                    var p = vertices[i];
                    int cell = Cell(p.z) * width + Cell(p.x);
                    top[cell] = Mathf.Max(top[cell], p.y);
                    if (marks[i].y < 1 || Mathf.Max(Mathf.Abs(p.z), Mathf.Abs(p.x)) > 1.5f) continue;
                    if (lit == null)
                    {
                        lit = new float[top.Length];
                        Array.Fill(lit, float.NegativeInfinity);
                    }
                    lit[cell] = Mathf.Max(lit[cell], p.y);
                    light = colors[i];
                }
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 p = vertices[i] + normals[i] * .046f;
                    int cell = Cell(p.z) * width + Cell(p.x);
                    float shade = 0, spill = 0;
                    for (int z = -width; z <= width; z += width)
                    for (int x = -1; x <= 1; x++)
                    {
                        int n = cell + z + x;
                        shade += Mathf.Clamp01((top[n] - p.y) * 5);
                        if (lit != null) spill += Mathf.Clamp01(1 - Mathf.Abs(lit[n] - p.y) * 6);
                    }
                    Color c = colors[i];
                    if (spill > 0 && marks[i].y == 0)
                        c += light * (.009f * Mathf.Min(4, spill));
                    c.a = 1 - shade * (marks[i].x < 0 ? .022f : .041f);
                    colors[i] = c;
                }
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                if (vertices.Count > ushort.MaxValue) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                BakeOcclusion();
                mesh.SetColors(colors);
                mesh.SetUVs(0, panels);
                mesh.SetUVs(1, marks);
                mesh.SetTriangles(indices, 0);
                int end = closeUpStart >= 0 ? closeUpStart : indices.Count;
                if ((indices.Count > 600 && trim.Count > 0) || end < indices.Count)
                {
                    int compact = 0, first = 0;
                    foreach (var range in trim)
                    {
                        if (range.Start >= end) break;
                        for (int i = first; i < range.Start; i++) indices[compact++] = indices[i];
                        first = range.End;
                    }
                    for (int i = first; i < end; i++) indices[compact++] = indices[i];
                    if (compact > 0 && (compact < indices.Count * .85f || end < indices.Count))
                    {
                        bool middle = end < indices.Count && compact < end * .85f;
                        mesh.subMeshCount = middle ? 3 : 2;
                        mesh.SetTriangles(indices, 0, compact, mesh.subMeshCount - 1, false);
                        if (middle)
                        {
                            for (int i = end; i < indices.Count; i++) indices[compact++] = indices[i];
                            mesh.SetTriangles(indices, 0, compact, 1, false);
                        }
                    }
                }
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
