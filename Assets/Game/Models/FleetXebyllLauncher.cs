using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllLauncher(Design design, Spec d, Finish f)
        {
            GroundFrame frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
            design.Width = frame.Axle + frame.Belt;
            design.Length = frame.Length;
            design.Profile = V(.94f, .89f, 1.11f);
            Treads(design, frame, d, f);
            float deck = frame.Deck + .08f;
            XebyllGround(design, d, frame, deck, false, f);

            Forge hull = design.Hull;
            Vector3 root = V(0, deck + .143f, -.29f);
            hull.Shell(0, Joint, f.Plate, .78f,
                (deck - .101f, root.z, .518f, .589f),
                (deck + .061f, root.z, .486f, .538f),
                (root.y - .039f, root.z, .413f, .423f));
            hull.Post(0, root.z, root.y - .041f, root.y, .389f, BroodBronze);
            XebyllHatch(hull, V(0, deck + .021f, -.995f), .24f, .162f, .097f, f);

            // Paired reservoirs feed the turntable from behind the track guards.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * frame.Axle;
                hull.Loft(x, f.Carbon, f.Plate, .81f,
                    (-1.293f, deck - .078f, .095f, .059f),
                    (-1.031f, deck + .016f, .212f, .144f),
                    (-.783f, deck + .035f, .227f, .156f),
                    (-.453f, deck - .012f, .152f, .098f));
                BroodCell(hull, V(x, deck + .176f, -.891f), .161f, .321f, .107f, f);
                XebyllBundle(hull, V(x, deck + .12f, -.618f), V(s * .346f, deck + .087f, -.327f), .021f);
                for (int j = 0; j < 3; j++)
                {
                    float z = .935f - .368f * j;
                    hull.Rib(V(x, deck - .078f, z), V(.966f * s, deck + .226f, z - .243f),
                        V((1.033f - .055f * j) * s, deck + .036f, z - .667f),
                        .115f, .066f, f, j == 1 ? f.Stripe : f.Edge);
                }
            }

            var saddle = new Forge();
            Vector3 hinge = V(0, .432f, .027f);
            saddle.Hull(Circle12, 0, 0, .372f, .372f, -.004f, .076f, Joint, f.Plate);
            saddle.Tube(hinge - Vector3.right * .493f, hinge + Vector3.right * .493f, .084f, .084f, Joint, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .455f;
                Vector3 axle = hinge + Vector3.right * x;
                saddle.Tube(V(s * .23f, .045f, 0), V(x, .161f, 0), .119f, .088f, Joint, 10);
                saddle.Loft(x, f.Carbon, f.Plate, .78f,
                    (-.281f, .133f, .044f, .063f), (-.094f, .235f, .076f, .193f),
                    (.035f, .29f, .079f, .237f), (.181f, .222f, .046f, .106f));
                XebyllBundle(saddle, V(x, .119f, -.211f), axle + V(.073f * s, 0, 0), .023f);
                saddle.Tube(axle, axle + V(.108f * s, 0, 0), .116f, .098f, BroodBronze, 12, Joint);
                saddle.Tube(axle + V(.106f * s, 0, 0), axle + V(.124f * s, 0, 0), .066f, .051f, Steel, 10, f.Stripe);
            }
            Articulate(design, saddle, root, Motion.Traverse);

            var cradle = new Forge();
            cradle.Loft(0, Joint, f.Plate, .72f,
                (-.24f, .012f, .21f, .082f), (-.126f, .044f, .359f, .162f),
                (.079f, .043f, .387f, .207f), (.337f, .017f, .32f, .128f));
            BroodCell(cradle, V(0, .228f, .019f), .187f, .208f, .091f, f);
            Articulate(design, cradle, root + hinge, Motion.Housing, axis: hinge);

            // The middle horn rises clear of the outer pair and projects past both lips.
            var tips = new Vector3[d.Guns[0].Barrels];
            for (int i = 0; i < tips.Length; i++)
            {
                int side = i - 1;
                var horn = new Forge();
                tips[i] = XebyllLauncherHorn(horn, f, side);
                Articulate(design, horn, root + hinge, Motion.Gun, axis: hinge, tips: tips, barrel: i);
            }
        }

        private static Vector3 XebyllLauncherHorn(Forge horn, Finish f, int side)
        {
            float length = side == 0 ? 2.097f : 1.543f;
            Vector3 At(float t) => V(side * .265f, side == 0 ? .149f : -.027f, t * length);
            horn.Tube(At(.04f), At(.33f), .119f, .132f, BroodMuscle, 12);
            horn.Tube(At(.32f), At(.62f), .133f, .089f, BroodTeal, 12);
            horn.Tube(At(.614f), At(.827f), .091f, .083f, BroodBronze, 12);
            horn.Tube(At(.823f), At(.964f), .083f, .144f, f.Plate, 12);
            horn.Tube(At(.961f), At(.99f), .145f, .129f, BroodBronze, 12, Joint);
            horn.Tube(At(.989f), At(1), .093f, .079f, BroodVein, 12, Dark);
            for (int i = 0; i < 3; i++)
            {
                float t = .317f + i * .133f;
                float r = .145f - i * .018f;
                horn.Tube(At(t), At(t + .027f), r, r - .004f, i == 0 ? f.Stripe : f.Carbon, 12, Steel);
            }
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.PI * i / 3;
                Vector3 radial = V(Mathf.Sin(angle), Mathf.Cos(angle), 0);
                horn.Rib(At(.133f) + .104f * radial, At(.326f) + .192f * radial,
                    At(.648f) + .086f * radial, .045f, .024f, f, f.Edge, radial);
                horn.Rib(At(.741f) + .071f * radial, At(.879f) + .157f * radial,
                    At(.982f) + .14f * radial, .032f, .022f, f, BroodBronze, radial);
            }
            return At(1);
        }
    }
}
