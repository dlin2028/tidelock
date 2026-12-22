using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeSaturation(Design design, Spec d, Finish f)
        {
            GroundFrame frame = GroundFrame.For(Role.Heavy, d.Tier, d.Faction);
            design.Profile = V(.89f, .82f, 1.065f);
            design.Length = frame.Length;
            design.Width = frame.Axle + frame.Belt;
            Treads(design, frame, d, f);

            Forge hull = design.Hull;
            float deck = frame.Deck + .074f;
            BrigadeFenders(hull, d, f, frame, deck);
            hull.Loft(0, Joint, f.Plate, .31f,
                (-1.345f, deck - .154f, .409f, .112f), (-1.102f, deck - .153f, .565f, .153f),
                (.958f, deck - .153f, .544f, .153f), (1.416f, deck - .194f, .316f, .071f));
            hull.Hull(Chamfer, 0, .818f, .394f, .294f, deck - .099f, deck + .091f, Joint, f.Plate);
            VisionBlocks(hull, f, V(0, deck + .091f, .923f), .178f);
            hull.Chevrons(0, .755f, deck + .094f, .093f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * frame.Axle;
                hull.Loft(x, Joint, f.Plate, .35f, (.096f, deck - .028f, .167f, .081f),
                    (.42f, deck + .014f, .21f, .116f), (.965f, deck + .014f, .21f, .116f),
                    (1.314f, deck - .081f, .142f, .059f));
                hull.Panel(x, .608f, .122f, .139f, deck + .137f, f);
                hull.Box(x, .851f, .133f, .04f, deck + .129f, deck + .136f, f.Stripe);
                hull.Box(x, 1.308f, .096f, .021f, deck - .118f, deck - .043f, Joint);
                hull.Box(x, 1.332f, .074f, .006f, deck - .094f, deck - .066f, Lamp);
                BrigadeRail(hull, d, x + s * .148f, deck + .13f, .462f, .832f);
                EquipmentRack(hull, f, s * .212f, -1.048f, deck, .182f, .186f);
                hull.Box(s * .309f, -1.346f, .058f, .012f, deck - .139f, deck - .104f, Warning);
            }

            Vector3 root = V(0, deck + .112f, -.386f);
            hull.Hull(Circle12, 0, root.z, .439f, .439f, deck - .023f, root.y, f.Plate, Steel, .19f);
            Vector3 hinge = V(0, .468f, 0);
            var turret = new Forge();
            turret.Hull(Circle12, 0, 0, .347f, .347f, -.008f, .043f, Joint, Steel);
            turret.Hull(Circle12, 0, 0, .341f, .341f, .038f, .074f, f.Stripe, f.Plate);
            turret.Loft(0, Joint, f.Plate, .26f, (-.273f, .12f, .109f, .061f),
                (-.113f, .28f, .136f, .223f), (.074f, .307f, .136f, .254f),
                (.251f, .166f, .105f, .112f));
            turret.Tube(hinge - Vector3.right * .21f, hinge + Vector3.right * .21f, .107f, .107f, Steel, 12);
            SightHead(turret, f, V(0, .543f, .064f), .185f);
            Articulate(design, turret, root, Motion.Traverse);

            // The two four-cell magazines elevate together around the central trunnion.
            var pods = new Forge();
            const float center = .39f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = center * s;
                pods.Loft(x, f.Carbon, f.Plate, .25f, (-.322f, 0, .201f, .194f),
                    (-.246f, 0, .238f, .228f), (.542f, 0, .238f, .228f), (.702f, 0, .216f, .21f));
                pods.Loft(x, f.Edge, f.Stripe, .25f, (.423f, 0, .242f, .232f), (.493f, 0, .242f, .232f));
                pods.Hull(Chamfer, x, .037f, .159f, .241f, .213f, .257f, Joint, f.Plate);
                pods.Panel(x, -.008f, .105f, .135f, .261f, f);
                pods.Box(x, .196f, .093f, .018f, .256f, .266f, Warning);
                Vector3 axle = Vector3.right * s;
                pods.Tube(axle * .619f, axle * .661f, .128f, .116f, f.Plate, 12, Joint);
                pods.Tube(axle * .659f, axle * .68f, .079f, .061f, Steel, 8, f.Badge);
                for (int i = 0; i < 3; i++)
                    pods.Box(s * .63f, .203f + i * .066f, .009f, .018f, -.098f, .098f, f.Edge);
            }
            Articulate(design, pods, root + hinge, Motion.Housing, axis: hinge);

            // Alternate banks, firing the inner pair of columns before the outer pair.
            for (int i = 0; i < d.Guns[0].Barrels; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                bool outer = i >= 4;
                float x = side * (center + (outer ? .104f : -.104f));
                float y = i % 4 < 2 ? .098f : -.098f;
                Vector3 At(float z) => V(x, y, z);
                var tube = new Forge();
                tube.Tube(At(-.309f), At(-.348f), .089f, .078f, Steel, 8, Dark);
                float muzzle = outer ? .883f : 1.031f;
                tube.Tube(At(.68f), At(.762f), .096f, .087f, f.Edge, 10, Joint);
                tube.Tube(At(.754f), At(muzzle - .046f), .082f, .082f, Joint, 10);
                tube.Tube(At(muzzle - .078f), At(muzzle - .053f), .086f, .086f, Warning, 10);
                MuzzleCrown(tube, At(muzzle), .091f, .067f, .054f, Steel, f.Edge, 10);
                Articulate(design, tube, root + hinge, Motion.Gun, axis: hinge, tip: At(muzzle), barrel: i);
            }
        }
    }
}
