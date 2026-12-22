using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllDeputy(Design design, Spec d, Finish f)
        {
            Strider(design, d, d.Faction, f, d.Guns[0].Barrels);
            design.Width = 1.21f;
            design.Length = .96f;

            var mantle = new Forge();
            mantle.Loft(0, f.Carbon, f.Plate, .82f,
                (-1.029f, 2.098f, .119f, .072f), (-.856f, 2.036f, .303f, .183f),
                (-.634f, 1.979f, .362f, .229f), (-.375f, 1.914f, .263f, .205f));
            mantle.Hull(Carapace, 0, -.764f, .267f, .267f, 2.102f, 2.227f, Joint, BroodBronze);
            mantle.Loft(0, f.Plate, f.Edge, .79f,
                (-.098f, 2.215f, .106f, .039f), (.148f, 2.227f, .226f, .108f),
                (.392f, 2.207f, .19f, .073f), (.545f, 2.182f, .06f, .031f));
            mantle.Rib(V(0, 2.187f, .499f), V(0, 2.461f, .24f), V(0, 2.422f, -.115f),
                .091f, .081f, f, f.Stripe);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Side(float x, float y, float z) => V(s * x, y, z);
                XebyllBundle(mantle, Side(.23f, 2.139f, -.704f), Side(.551f, 2.242f, -.475f), .022f);
                mantle.Rib(Side(.133f, 1.834f, -.449f), Side(.467f, 1.851f, -.759f),
                    Side(.269f, 2.142f, -.854f), .089f, .083f, f, BroodBronze, blunt: .52f);
                mantle.Rib(Side(.189f, 2.164f, .386f), Side(.449f, 2.406f, .039f),
                    Side(.399f, 2.518f, -.298f), .084f, .066f, f, BroodBronze);

                // The outer gill spines sweep back around the exposed shoulder cells.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 root = Side(.789f - .052f * i, 2.086f + .073f * i, .131f - .246f * i);
                    Vector3 bend = Side(1.114f - .036f * i, 2.32f + .081f * i, -.102f - .253f * i);
                    Vector3 tip = Side(1.219f - .232f * i, 2.244f + .073f * i, -.465f - .316f * i);
                    StriderVane(mantle, root, root + Side(-.092f, .055f, -.295f),
                        tip, .046f, BroodTeal, BroodVein);
                    mantle.Rib(root, bend, tip, .106f, .071f, f, i == 1 ? f.Stripe : BroodBronze);
                }
            }
            Articulate(design, mantle, Vector3.zero, Motion.Torso);

            var gland = new Forge();
            BroodCell(gland, Vector3.zero, .21f, .222f, .148f, f);
            Articulate(design, gland, V(0, 2.304f, -.764f), Motion.Pulse);
        }
    }
}
