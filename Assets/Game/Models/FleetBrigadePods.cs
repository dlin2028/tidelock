using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Fixed outlets live in the hull in exactly the order used by the shot sequence.
        private static void BrigadePorts(Design design, Spec d, int slot, Vector3 tip, Vector3 direction,
            float radius, Finish f)
        {
            Forge b = design.Hull;
            var gun = d.Guns[slot];
            if (d.Layer == Layer.Air) radius *= .71f;
            var tips = new Vector3[gun.Barrels];
            for (int i = 0; i < tips.Length; i++)
            {
                Vector3 outlet = tip + Vector3.right * ((2 * i - tips.Length + 1) * radius * 1.47f);
                Vector3 step = direction * radius;
                b.Tube(outlet - step * 4, outlet - step * .64f, 1.09f * radius, .84f * radius, f.Plate, 8);
                b.Tube(outlet - step * 1.22f, outlet - step * 1.06f, radius * .945f, radius * .945f, f.Stripe, 8);
                b.Tube(outlet - step * .67f, outlet, radius * .91f, radius, Steel, 8, f.Carbon);
                tips[i] = outlet + step * .035f;
                b.Tube(outlet, tips[i], radius * .69f, radius * .62f, Joint, 8,
                    gun.Kind == ShotKind.Bomb ? Warning : gun.Kind == ShotKind.Torpedo ? Dark : Glass);
            }
            Socket(design, slot, tips, direction);
        }

        // A yaw bearing carries two cheek plates. The cross shaft is the
        // elevation axis of the whole bank, even when its sleeves kick separately.
        private void BrigadeRack(Design design, Spec d, int slot, Vector3 pivot, float r, Finish f,
            float deck, Forge support = null, float reach = 0)
        {
            var gun = d.Guns[slot];
            int count = gun.Barrels;
            // A narrower tube keeps its original reach without enlarging the
            // turntable. Direct-fire weapons have a long, exposed inner barrel.
            bool cannon = gun.Kind is ShotKind.Shell or ShotKind.Bolt;
            float lengthUnit = r;
            r *= d.Role == Role.Walker ? .53f : .653f;
            int columns = count > 3 && d.Id != "1.arty2" ? (count + 1) / 2 : count;
            bool tall = count > columns;
            float side = pivot.y < deck ? -1 : 1;
            float width = (columns * 1.31f + .39f) * r;
            float lip = gun.Kind switch
            {
                ShotKind.Shell => 9.56f,
                ShotKind.Bolt => 6.64f,
                ShotKind.Disruptor or ShotKind.Beam => 5.56f,
                _ => 4.88f
            };
            Vector3 hinge = V(0, side * (tall ? 3.14f : 2.1f) * r, reach);
            Vector3 root = pivot - hinge;
            float ring = Mathf.Max(1.21f * r, width * .578f);
            Vector3 up = Vector3.up * side * r;
            (support ?? design.Hull).Tube(V(root.x, deck, root.z) - up * .18f, root,
                ring * 1.12f, ring, f.Plate, 12, Joint);

            var frame = new Forge();
            frame.Tube(-.06f * up, .28f * up, ring, ring, Joint, 12, Steel);
            frame.Tube(.24f * up, .48f * up, ring, .84f * ring, f.Stripe, 12, f.Edge);
            if (reach > 0)
            {
                // Bridge the extended yoke with an armored spine and a short
                // counterweight behind the bearing.
                frame.Hull(Chamfer, 0, reach * .32f, width * .72f, reach * .59f,
                    -.31f * r, .86f * r, Joint, f.Plate);
                frame.Hull(Chamfer, 0, -reach * .17f, width * .85f, reach * .14f,
                    -.33f * r, 1.12f * r, f.Plate, f.Stripe);
            }
            frame.Tube(hinge - Vector3.right * width, hinge + Vector3.right * width,
                .57f * r, .57f * r, Joint, 10, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 outboard = Vector3.right * s;
                Vector3 pin = hinge + outboard * width;
                Vector3 heel = .19f * up + outboard * (.71f * ring);
                Vector3 elbow = .27f * up + outboard * width + Vector3.forward * reach;
                frame.Tube(heel, elbow, .64f * r, .53f * r, f.Plate, 8);
                frame.Tube(elbow, pin, .51f * r, .46f * r, f.Plate, 8);
                frame.Tube(pin - outboard * (.37f * r), pin + outboard * (.39f * r),
                    .814f * r, .792f * r, f.Plate, 10, Steel);
                frame.Tube(pin + outboard * (.38f * r), pin + outboard * (.51f * r),
                    .396f * r, .351f * r, Joint, 8, Warning);
            }
            if (d.Role == Role.AA && slot == 0)
            {
                // Keep the tracking head beside the bank, clear of the launchers
                // when they point straight up.
                float x = -width - .68f * r;
                frame.Box(x, 0, .37f * r, .54f * r, hinge.y - .42f * r, hinge.y + 1.7f * r, Steel);
                frame.Hull(Chamfer, x, 0, .75f * r, 1.07f * r,
                    hinge.y + 1.45f * r, hinge.y + 2.76f * r, f.Plate, f.Edge);
                frame.Box(x, 1.07f * r, .52f * r, .08f * r, hinge.y + 1.86f * r, hinge.y + 2.39f * r, Glass);
            }
            if (side > 0 && slot == 0 && d.Layer != Layer.Air)
            {
                Vector3 pin = hinge + Vector3.up * (.623f * r);
                frame.BeginCloseUp();
                if (d.Role != Role.AA) SightHead(frame, f, pin - Vector3.right * width, 1.91f * r);
                if (d.Layer != Layer.Naval && d.Role != Role.Walker)
                    RadioWhip(frame, pin + Vector3.right * width, 7.61f * r, .213f);
            }
            Articulate(design, frame, root, Motion.Traverse, slot);

            for (int i = 0; i < count; i++)
            {
                var tube = new Forge();
                float x = (i % columns - .5f * (columns - 1)) * r * 2.62f;
                float y = tall ? (i < columns ? 1.24f : -1.24f) * r : 0;
                float span = lip * lengthUnit * (cannon ? 1 : .894f) - Mathf.Abs(x) * .25f;
                Vector3 tip = V(x, y, span);
                // Keep the breech short so it can pivot down into the yoke.
                tube.Tube(V(x, y, -1.07f * r), V(x, y, span * .474f), 1.074f * r, .91f * r, f.Plate, 8, Steel);
                tube.Tube(V(x, y, .92f * r), V(x, y, 1.22f * r), r * 1.04f, r * 1.04f, f.Stripe, 8);
                float bore = r * (cannon ? .639f : .899f);
                tube.Tube(V(x, y, .46f * span), V(x, y, span - .37f * r), .779f * bore, bore * .68f, Joint, 8);
                tube.Tube(tip - Vector3.forward * (.48f * r), tip, .789f * bore, .9f * bore, Steel, 8, Dark);
                Vector3 face = tip + Vector3.forward * (.021f * r);
                tube.Tube(tip, face, .66f * bore, .57f * bore, Joint, 8,
                    gun.Kind is ShotKind.Disruptor or ShotKind.Beam ? f.Core : f.Carbon);
                tube.Box(x, .17f * span, r * .304f, .237f * span, y + r * .846f, y + r * 1.019f,
                    gun.Linked ? Warning : f.Edge);
                // A single sleeve owns every pulse. Only index the sleeves
                // when there are distinct meshes that can alternate.
                Articulate(design, tube, pivot, Motion.Gun, slot, hinge, face, barrel: count == 1 ? -1 : i);
            }
        }
    }
}
