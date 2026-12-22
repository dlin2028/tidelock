using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeMissileShip(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            const float beam = .30f, deck = .16f;
            design.Length = 2;
            DisplacementHull(b, f, beam, deck, 0, false, false);
            BrigadeSponsons(design, d, f, beam, deck, false);

            Deckhouse(b, f.Plate, Steel, (deck - .009f, -.624f, .228f, .677f),
                (.258f, -.621f, .195f, .604f));
            ShipIsland(design, V(0, .258f, -.431f), .172f, .272f, f.Faction, f, false);
            b.Hull(Wedge, 0, 1.466f, .167f, .304f, deck - .012f, .207f, Joint, f.Plate);
            b.Chevrons(0, 1.503f, .21f, .091f, f.Badge);
            b.Hull(Chamfer, 0, -1.621f, .205f, .302f, deck - .008f, .197f, Joint, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                // Raised, vented shoulders taper into a pair of bronze-edged bow blades.
                DriveBlade(b, f, s, (-1.411f, .415f, .165f, .054f, .096f),
                    (-1.071f, .412f, .334f, .104f, .234f), (-.526f, .383f, .346f, .121f, .263f),
                    (-.207f, .352f, .271f, .105f, .174f), (.099f, .263f, .202f, .068f, .112f));
                DriveBlade(b, f, s, (.141f, .272f, .204f, .061f, .115f),
                    (.363f, .379f, .256f, .089f, .15f), (.721f, .399f, .228f, .082f, .13f),
                    (1.236f, .327f, .182f, .055f, .095f), (1.571f, .202f, .168f, .023f, .058f));
                b.Box(s * .202f, 1.574f, .014f, .004f, .133f, .149f, Hot);
                b.Tube(V(s * .221f, .122f, .641f), V(s * .386f, .154f, .525f),
                    .052f, .045f, Steel, 8);

                float stack = s * .091f;
                b.Shell(stack, f.Plate, Steel, .36f, (.25f, -.964f, .09f, .182f),
                    (.393f, -1.073f, .081f, .145f), (.423f, -1.088f, .077f, .138f));
                b.Hull(Chamfer, stack, -1.088f, .081f, .143f, .407f, .439f, f.Stripe, f.Edge);
                b.Panel(stack, -1.088f, .059f, .111f, .443f, f);
                b.Panel(stack, -1.64f, .074f, .202f, .204f, f);
                BrigadeWaterjet(b, s * .109f, -.035f, -1.961f, .064f);
            }

            BrigadeMissileShipRack(design, d.Guns[0], f, deck);
            b.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                BrigadeRail(b, d, s * .266f, deck, -1.617f, -.258f);
                BrigadeRail(b, d, s * .255f, deck, 1.037f, 1.392f);
                LifeRafts(b, d, s * .231f, -1.034f, deck);
                LifeRafts(b, d, s * .231f, -.699f, deck);
                RadioWhip(b, V(s * .163f, .253f, -.737f), .328f);
                BowAnchor(b, f, s, 0, beam, deck + .018f, 1.658f, 1.766f, .501f);
            }
        }

        private void BrigadeMissileShipRack(Design design, Gun gun, Finish f, float deck)
        {
            Vector3 root = V(0, .254f, .722f);
            Vector3 hinge = V(0, .297f, 0);
            design.Hull.Hull(Circle12, 0, root.z, .289f, .289f, deck - .005f, root.y, f.Plate, Steel);
            var yoke = new Forge();
            yoke.Hull(Circle12, 0, 0, .238f, .238f, -.006f, .042f, Joint, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pin = hinge + Vector3.right * (s * .354f);
                yoke.Tube(V(s * .155f, .018f, 0), V(s * .353f, .091f, 0), .059f, .048f, Joint, 8);
                yoke.Shell(pin.x, f.Plate, Steel, .43f, (.047f, 0, .046f, .121f),
                    (.146f, 0, .039f, .102f), (.334f, 0, .035f, .062f));
                yoke.Tube(pin - Vector3.right * (s * .065f), pin + Vector3.right * (s * .049f),
                    .077f, .071f, f.Edge, 12, Joint);
                yoke.Tube(pin + Vector3.right * (s * .048f), pin + Vector3.right * (s * .063f),
                    .046f, .039f, Steel, 8, f.Badge);
            }
            Articulate(design, yoke, root, Motion.Traverse);

            // Four stepped double tubes share a trunnion. Fire across the top row, then the lower row.
            var rack = new Forge();
            var tips = new Vector3[gun.Barrels];
            int columns = tips.Length / 2;
            rack.Box(0, 0, .315f, .077f, -.104f, .104f, Joint);
            for (int i = 0; i < columns; i++)
            {
                float offset = i - (columns - 1) * .5f;
                float x = offset * .156f;
                float end = .435f - Mathf.Abs(offset) * .094f;
                rack.Loft(x, Joint, f.Plate, .28f, (-.153f, 0, .064f, .123f),
                    (-.088f, 0, .075f, .146f), (end, 0, .075f, .141f));
                rack.Loft(x, f.Stripe, f.Edge, .28f, (end - .086f, 0, .077f, .144f),
                    (end - .042f, 0, .077f, .144f));
                rack.Panel(x, .041f, .047f, .099f, .151f, f);
                for (int row = 0; row < 2; row++)
                {
                    Vector3 At(float z) => V(x, row == 0 ? .068f : -.068f, z);
                    rack.Tube(At(-.143f), At(-.169f), .054f, .049f, Steel, 8, Dark);
                    rack.Tube(At(end - .005f), At(end + .092f), .063f, .059f, Steel, 10);
                    rack.Tube(At(end + .057f), At(end + .082f), .065f, .065f, f.Edge, 10);
                    Vector3 tip = At(end + .097f);
                    rack.Tube(At(end + .091f), tip, .052f, .049f, Joint, 10, f.Carbon);
                    tips[row * columns + i] = tip;
                }
            }
            Articulate(design, rack, root + hinge, Motion.Gun, axis: hinge, tips: tips);
        }
    }
}
