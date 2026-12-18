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

            // A folded steel casing with a clipped end and a recessed louvre bank.
            // Stand the vents outboard on vertical installations. The same pressing
            // with a solid cover protects the crane and outrigger linkages.
            void Case(Vector3 start, Vector3 end, float width, float height, bool vented = true)
            {
                Vector3 a = Place(start), d = Place(end);
                Vector3 axis = (d - a).normalized;
                Vector3 facing = axis.y > .71f ? Vector3.right * side : Vector3.up;
                Vector3 cross = Vector3.Cross(facing, axis).normalized;
                Vector3 normal = Vector3.Cross(axis, cross);
                Vector3 w = cross * (.88f * width), h = normal * height;
                Forge mesh = b;
                Finish coat = f;
                Vector3 At(float t, float x, float y) => Vector3.Lerp(a, d, t) + w * x + h * y;
                void Section(float t, float span, float rise, float next, float span2, float rise2, Alloy paint, bool grille = false)
                {
                    Vector3 P(float x, float y) => At(t, x * span, y * rise);
                    Vector3 Q(float x, float y) => At(next, x * span2, y * rise2);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 outboard = k * cross;
                        mesh.Quad(P(k, -.44f), Q(k, -.44f), Q(k, .41f), P(k, .41f), paint, outboard);
                        mesh.Quad(P(k, .41f), Q(k, .41f), Q(k * .63f, 1), P(k * .63f, 1), paint, normal + outboard);
                        mesh.Quad(P(k * .63f, 1), Q(k * .63f, 1), Q(k * .52f, .9f), P(k * .52f, .9f),
                            grille ? Steel : paint, normal - outboard);
                    }
                    mesh.Quad(P(-1, -.44f), P(1, -.44f), Q(1, -.44f), Q(-1, -.44f), coat.Carbon, -normal);
                    mesh.Quad(P(-.52f, .9f), P(.52f, .9f), Q(.52f, .9f), Q(-.52f, .9f),
                        grille ? Dark : paint, normal);
                    if (grille) CoolingSlots(mesh, P(0, .9f), Q(0, .9f), w * (.48f * span), w * (.48f * span2), h * .13f);
                }
                void Cap(float t, float span, float rise, Vector3 outward)
                {
                    Vector3 P(float x, float y) => At(t, x * span, y * rise);
                    mesh.Quad(P(-1, -.44f), P(1, -.44f), P(1, .41f), P(-1, .41f), Joint, outward);
                    mesh.Quad(P(-1, .41f), P(1, .41f), P(.52f, .9f), P(-.52f, .9f), coat.Plate, outward);
                    for (int k = -1; k <= 1; k += 2)
                        mesh.Face(P(k, .41f), P(k * .63f, 1), P(k * .52f, .9f), Steel, outward);
                }
                Cap(0, .8f, .7f, -axis);
                Section(0, .8f, .7f, .17f, 1, .94f, f.Plate);
                Section(.17f, 1, .94f, .22f, 1, .94f, vented ? f.Stripe : Joint);
                Section(.22f, 1, .94f, .82f, .87f, .8f, f.Plate, vented);
                Section(.82f, .87f, .8f, .92f, .74f, .69f, f.Edge);
                Section(.92f, .74f, .69f, 1, .63f, .52f, f.Plate);
                Cap(1, .63f, .52f, axis);
            }

            // A forged upper link carries a pin-mounted hydraulic jack.
            void Leg(Vector3 socket, Vector3 knee, Vector3 toe, float size)
            {
                Case(socket, knee, size * 1.08f, size * .79f, false);
                Vector3 axle = Vector3.right * (side * size);
                Vector3 hub = Place(knee), pin = Place(toe);
                Vector3 jack = Vector3.Lerp(hub, pin, .58f);
                b.Tube(hub, jack, size * .58f, size * .52f, f.Plate, 8);
                b.Tube(jack, pin, size * .31f, size * .31f, Piston, 8);
                b.Tube(Vector3.Lerp(hub, pin, .52f), jack, size * .6f, size * .59f, f.Edge, 8, Joint);
                b.Tube(pin - axle * .51f, pin + axle * .51f, size * .49f, size * .49f, Joint, 8, Steel);
                b.Tube(hub - axle * .7f, hub + axle * .81f, size * .69f, size * .69f, Joint, 10, f.Edge);
                b.Tube(hub + axle * .8f, hub + axle * .94f, size * .44f, size * .41f, Steel, 8, Dark);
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
                {
                    // A pair of raked heat exchangers bolts to the trunnions.
                    // The low return pipe ties each unit into the rear manifold.
                    BrigadeCooler(b, f, s, V(x, deck + .008f, .068f),
                        V(x + .277f, deck + .495f, -.713f), .186f);
                    b.Hull(Chamfer, s * (x + .059f), -.207f, .129f, .124f,
                        deck - .096f, deck + .125f, Joint, f.Plate);
                    b.Tube(V(s * .316f, 1.947f, -.302f), V(s * x, 2.085f, -.427f),
                        .051f, .046f, Joint);
                    b.Tube(V(s * x, 2.085f, -.427f), V(s * .712f, 2.362f, -.438f),
                        .047f, .047f, Steel);
                    b.Tube(V(s * .712f, 2.362f, -.438f), V(s * .772f, 2.453f, -.436f),
                        .066f, .059f, f.Edge);
                }
                Vector3 pivot = V(s * x, deck - .094f, -.207f);
                Vector3 axle = Vector3.right * (s * .207f);
                b.Tube(pivot - axle, pivot + axle, .078f, .078f, Joint, 10, Steel);
                b.Tube(pivot + axle, pivot + axle * 1.1f, .035f, .035f, Steel, 8, Dark);
                var anchor = walker ? V(s * (x + .166f), deck + .102f, -.629f)
                    : V(s * (x + .218f), deck + .307f, -.571f);
                StriderPiston(b, V(s * .214f, 1.844f, -.368f), anchor, .039f);
                b.Tube(pivot, anchor, .036f, .026f, Steel, 6);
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
