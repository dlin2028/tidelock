using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeDeputy(Design design, Spec d, Finish f)
        {
            // The Strider carries the rocket gauntlet and the articulated construction arm.
            Strider(design, d, d.Faction, f, d.Guns[0].Barrels);
            design.Width = .99f;
            design.Length = 1.35f;

            var rig = new Forge();
            rig.Loft(0, Joint, f.Plate, .42f,
                (.018f, 2.216f, .137f, .05f), (.238f, 2.243f, .256f, .095f),
                (.439f, 2.234f, .294f, .076f), (.552f, 2.219f, .188f, .04f));
            StriderChannel(rig, V(0, 2.341f, .238f), V(0, 2.313f, .434f), Vector3.up, .065f, f);

            // A braced spindle behind the shoulders leaves the hand tools free to swing.
            const float mast = -.864f;
            rig.Loft(0, f.Carbon, f.Plate, .53f,
                (-1.033f, 1.992f, .124f, .077f), (mast, 1.977f, .232f, .156f),
                (-.582f, 1.914f, .269f, .206f), (-.367f, 1.879f, .217f, .153f));
            rig.Hull(Circle6, 0, mast, .237f, .237f, 2.019f, 2.149f, f.Plate, f.Edge);
            rig.Tube(V(0, 2.14f, mast), V(0, 2.48f, mast), .108f, .091f, f.Carbon, 12);
            rig.Hull(Circle6, 0, mast, .211f, .211f, 2.387f, 2.441f, Steel, Joint);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = .185f * side;
                Vector3 eye = V(x, 2.215f, .535f);
                rig.Tube(eye - Vector3.forward * .102f, eye, .082f, .073f, f.Edge, 10, Joint);
                rig.Tube(eye, eye + Vector3.forward * .016f, .058f, .052f, Steel, 10, Glass);
                rig.Tube(eye + Vector3.forward * .015f, eye + Vector3.forward * .025f,
                    .032f, .024f, Joint, 8, f.Core);
                Vector3 brow = V(side * .212f, 2.273f, .312f);
                Vector3 bend = V(side * .303f, 2.436f, .163f);
                rig.Tube(brow, bend, .044f, .031f, f.Plate, 8, f.Edge);
                rig.Tube(bend, V(side * .38f, 2.634f, -.091f), .026f, .012f, f.Edge, 6, f.Core);

                Vector3 axle = V(x, 2.026f, mast);
                rig.Tube(axle, axle + Vector3.right * (side * .105f), .091f, .074f, Joint, 10, f.Badge);
                StriderPiston(rig, V(side * .254f, 1.696f, -.327f), axle, .048f);
                rig.Tube(V(side * .419f, 2.053f, -.236f), axle, .065f, .044f, f.Plate, 8);
                rig.Tube(V(0, 2.271f + side * .049f, mast), V(0, 2.301f + side * .049f, mast),
                    .114f, .114f, f.Core, 12);
            }
            for (int i = 0; i < Circle6.Length; i++)
            {
                Vector2 p = Circle6[i] * .176f;
                Vector2 q = Circle6[(i + 1) % Circle6.Length] * .156f;
                rig.Tube(V(p.x, 2.143f, mast + p.y), V(q.x, 2.398f, mast + q.y),
                    .019f, .016f, i % 2 == 0 ? f.Badge : f.Conduit, 6);
            }
            Articulate(design, rig, Vector3.zero, Motion.Torso);

            var array = new Forge();
            array.Hull(Circle12, 0, 0, .172f, .172f, -.057f, .062f, Joint, f.Stripe);
            array.Hull(Circle6, 0, 0, .116f, .116f, .059f, .115f, f.Plate, f.Edge);
            array.Tube(Vector3.up * .111f, Vector3.up * .13f, .075f, .06f, f.Carbon, 12, f.Core);
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, i * 120, 0);
                Vector3 socket = turn * V(.057f, .033f, .291f);
                array.Tube(turn * V(-.051f, 0, .076f), socket, .079f, .065f, f.Plate, 8, structural: true);
                array.Tube(turn * V(.107f, 0, .082f), socket, .023f, .018f, f.Edge, 6);
                BrigadeReceiver(array, f, socket, turn * V(.29f, .77f, .566f).normalized, .162f);
            }
            Articulate(design, array, V(0, 2.488f, mast), Motion.Sweep);
        }
    }
}
