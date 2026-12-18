using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // The Brigade fits interchangeable hard shells over dark, exposed linkages.
        // All coordinates below describe the starboard half in model space.
        private readonly partial struct Beetle
        {
            readonly Forge b;
            readonly Finish f;
            readonly int side;

            public Beetle(Forge body, Finish finish, int side)
            {
                b = body;
                f = finish;
                this.side = side;
            }

            Vector3 Place(Vector3 p) => V(side * p.x, p.y, p.z);

            // A beetle wing case. The folding ridge, sloping flanks and black
            // underside use the same sections, even on a steeply canted plate.
            void Case(Vector3 start, Vector3 end, float width, float height, bool band = true)
            {
                Vector3 a = Place(start), d = Place(end);
                Vector3 axis = (d - a).normalized;
                Vector3 cross = Vector3.Cross(Mathf.Abs(axis.y) > .998f ? Vector3.forward : Vector3.up, axis).normalized;
                Vector3 normal = Vector3.Cross(axis, cross);
                Vector3 w = cross * width, h = normal * height;
                Forge mesh = b;
                Finish coat = f;
                void Section(float t, float span, float rise, float next, float span2, float rise2, Alloy top)
                {
                    Vector3 p = Vector3.Lerp(a, d, t), q = Vector3.Lerp(a, d, next);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 outboard = k * w;
                        Vector3 i = p + outboard * span, j = q + outboard * span2;
                        Vector3 m = p + .44f * span * outboard + rise * h;
                        Vector3 n = q + .44f * span2 * outboard + rise2 * h;
                        mesh.Quad(i, j, n, m, top, normal + k * cross);
                        mesh.Quad(m, n, q + 1.16f * rise2 * h, p + 1.16f * rise * h,
                            top.Shade(1.19f), normal);
                        mesh.Quad(i, p - rise * h * .57f, q - rise2 * h * .57f, j,
                            coat.Carbon, k * cross - normal);
                    }
                }
                void Cap(Vector3 p, float span, float rise, Vector3 facing)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 lip = p + k * span * w;
                        Vector3 ridge = p + .44f * k * span * w + rise * h;
                        Vector3 low = p - rise * h * .57f;
                        mesh.Quad(low, lip, ridge, p + 1.16f * rise * h, coat.Edge, facing);
                    }
                }
                Cap(a, .5f, .41f, -axis);
                Section(0, .5f, .41f, .23f, .965f, 1, f.Plate);
                Section(.23f, .965f, 1, .34f, 1, 1, band ? f.Stripe : f.Edge);
                Section(.34f, 1, 1, .72f, .735f, .76f, f.Plate);
                Section(.72f, .735f, .76f, 1, .071f, .114f, band ? f.Edge : f.Plate);
                Cap(d, .071f, .114f, axis);
            }

            // Hinged stabilizer with a visible bearing between the two spars.
            void Leg(Vector3 socket, Vector3 knee, Vector3 toe, float size)
            {
                Case(socket, knee, size * 1.22f, size * .77f);
                Case(knee, toe, size * .87f, size * .60f, false);
                Vector3 axle = Vector3.right * (side * size);
                Vector3 hub = Place(knee);
                b.Tube(hub - axle * .65f, hub + axle * .79f, size * .69f, size * .69f, Joint, 6, f.Edge);
                b.Tube(hub + axle * .78f, hub + axle * .87f, size * .397f, size * .39f, Dark, 6, Warning);
            }

            void Antenna(Vector3 socket, Vector3 bend, Vector3 tip, float gauge)
            {
                b.Tube(Place(socket), Place(bend), gauge, gauge * .54f, f.Edge, 6);
                b.Tube(Place(bend), Place(tip), gauge * .49f, gauge * .28f, Joint, 6, f.Core);
                b.Tube(Place(Vector3.Lerp(bend, tip, .83f)), Place(tip), gauge * .62f, gauge * .63f, Warning, 6, f.Core);
            }

            // Faceted optical blisters with three recessed lenses on each side.
            void Eye(Vector3 p, float r)
            {
                Vector3 axis = V(side * .46f, .42f, .78f).normalized;
                Vector3 cross = Vector3.Cross(Vector3.up, axis).normalized * r;
                Vector3 up = Vector3.Cross(axis, cross);
                Vector3 center = Place(p);
                b.Tube(center - axis * r * .8f, center, r * 1.1f, r, f.Edge, 8, Glass);
                for (int j = 0; j < 3; ++j)
                {
                    Vector3 q = center + cross * ((j - 1) * .44f) + up * (j == 1 ? .31f : -.25f);
                    b.Tube(q, q + axis * (.09f * r), .298f * r, .25f * r, Joint, 6, j == 1 ? f.Core : Hot);
                }
            }
        }

        // Swept housings keep the louvred intake out of the deck spray.
        // The centre of each duct is open to view from the overhead camera.
        private static void BrigadeCooler(Forge b, Finish f, int side, Vector3 root, Vector3 end, float width)
        {
            Vector3 back = Vector3.Lerp(root, end, .83f);
            Vector3 front = Vector3.Lerp(root, end, .22f);
            DriveBlade(b, f, side,
                (end.z, end.x, end.y, width * .46f, width * .56f),
                (back.z, back.x, back.y + width * .31f, width * .88f, width * 1.13f),
                (front.z, front.x, front.y + width * .28f, width, width * 1.19f),
                (root.z, root.x, root.y, width * .72f, width * .96f));
            // A replaceable ochre lip on each duct, outside the team band.
            Vector3 tip = V(end.x * side, end.y + .003f, end.z);
            Vector3 seam = V(back.x * side, back.y + width * .31f + .003f, back.z);
            Vector3 span = Vector3.right * width;
            b.Quad(tip - span * .23f, tip + span * .23f, seam + span * .33f, seam - span * .33f, Warning, Vector3.up);
        }

        // A continuous handrail gives decks and service platforms a common
        // scale. More stanchions fit on the larger machines.
        private static void BrigadeRail(Forge b, Spec d, float x, float deck, float from, float to)
        {
            float h = ServiceHeight(d);
            int bays = Mathf.Clamp(Mathf.CeilToInt((to - from) / (2.25f * h)), 2, 10);
            for (int i = 0; i <= bays; i++)
            {
                float z = Mathf.Lerp(from, to, (float)i / bays);
                b.Box(x, z, h * .062f, h * .066f, deck - .009f, deck + h, Joint);
            }
            float center = (from + to) * .5f, run = (to - from) * .5f;
            b.Box(x, center, h * .074f, run, deck + h * .9f, deck + h, Steel);
            b.Box(x, center, h * .044f, run, deck + h * .46f, deck + h * .53f, Joint);
        }

        private static void BrigadeTorso(Forge b, bool walker, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = walker ? .81f : .587f;
                float deck = walker ? 2.29f : 2.216f;
                if (walker)
                    BrigadeCooler(b, f, s, V(x, deck, .153f), V(x + .251f, deck + .313f, -1.083f), .164f);
                else
                    b.Hull(Chamfer, s * (x + .057f), -.436f, .143f, .224f,
                        deck - .207f, deck + .032f, Joint, f.Plate);
                Vector3 pivot = V(s * x, deck - .094f, -.207f);
                Vector3 axle = Vector3.right * (s * .207f);
                b.Tube(pivot - axle, pivot + axle, .078f, .078f, Joint, 10, Steel);
                b.Tube(pivot + axle, pivot + axle * 1.1f, .035f, .035f, Steel, 8, Dark);
                float anchor = deck + (walker ? .102f : -.022f);
                StriderPiston(b, V(s * .214f, 1.844f, -.368f), V(s * (x + .166f), anchor, -.629f), .039f);
                b.Tube(V(s * x, deck - .094f, -.207f), V(s * (x + .149f), anchor - .033f, -.61f),
                    .036f, .026f, Steel, 6);
            }
        }

        private static void BrigadeTurret(Forge b, int tier, bool siege, float size, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
                BrigadeCooler(b, f, s, V(.776f, .65f, .42f) * size,
                    V(.922f, .807f + tier * .067f, siege ? -1.58f : -1.19f) * size, .279f * size);
        }

        private void BrigadeDesign(Design design, Spec d, int tier, Finish f)
        {
            if (!d.Building && !string.IsNullOrEmpty(d.ClassName)) return;
            for (int s = -1; s <= 1; s += 2)
            {
                var beetle = new Beetle(design.Hull, f, s);
                if (d.Building) beetle.Structure(d, tier);
                else if (d.Layer == Layer.Air) beetle.Air(d.Role, tier);
                else if (d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Role == Role.Destroyer)
                    beetle.Sea(d.Role, tier, design.Length);
            }
        }
    }
}
