using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurLance(Design design, Spec d, Finish f)
        {
            design.Profile = V(.926f, .845f, 1.055f);
            float deck = IskurRoadDeck(design, d, f);
            Forge hull = design.Hull;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .545f;
                IskurCover(hull, f, x, -.68f, .204f, .567f, deck - .117f, deck + .121f);
                hull.Panel(x, -.939f, .117f, .122f, deck + .126f, f);
                IskurPort(hull, f, x, -.535f, deck + .121f, .107f);
                IskurCover(hull, f, x, .457f, .136f, .51f, deck - .134f, deck + .043f);
                hull.Box(x, .58f, .087f, .055f, deck + .043f, deck + .049f, f.Stripe);
                IskurOptics(hull, f, V(x, deck - .044f, .917f), Vector3.forward, .065f);
                IskurSpar(hull, f, V(s * .24f, deck + .02f, .013f),
                    V(x, deck + .054f, -.402f), .107f, .069f, .068f);
            }
            design.Width = .749f;
            IskurHatch(hull, f, -.183f, .494f, deck, .069f);

            Vector3 root = V(0, deck + .159f, -.192f);
            float aspect = design.Profile.x / design.Profile.z;
            hull.Shell(0, f.Edge, f.Plate, 1,
                (deck - .057f, root.z, .431f, .431f * aspect),
                (deck + .081f, root.z, .48f, .48f * aspect),
                (root.y, root.z, .407f, .407f * aspect));

            var yoke = new Forge();
            Vector3 hinge = V(0, .426f, .031f);
            yoke.Hull(Circle12, 0, 0, .381f, .381f, -.011f, .084f, Joint, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = s * Vector3.right;
                Vector3 pin = hinge + side * .334f;
                IskurFork(yoke, f, V(.268f * s, .053f, -.19f), pin,
                    V(.257f * s, .06f, .222f), .135f, side);
                yoke.Tube(hinge + side * .182f, pin, .086f, .089f, Joint, 12, Steel);
                yoke.Tube(pin - side * .024f, pin + side * .074f, .142f, .115f, f.Plate, 16, f.Edge);
                yoke.Tube(pin + side * .071f, pin + side * .093f, .079f, .068f, Steel, 12, f.Core);
            }
            TurretInstruments(yoke, f, hinge + V(-.344f, .104f, 0),
                hinge + V(.344f, .108f, 0), .135f, false);
            Articulate(design, yoke, root, Motion.Traverse);

            var lance = new Forge();
            Vector3 tip = Vector3.forward * 2.46f;
            IskurLanceEmitter(lance, f, tip);
            Articulate(design, lance, root + hinge, Motion.Gun, axis: hinge, tip: tip);
        }

        private static void IskurLanceEmitter(Forge b, Finish f, Vector3 tip)
        {
            Vector3 At(float z) => Vector3.forward * z;
            b.Loft(0, f.Edge, f.Plate, .52f,
                (-.536f, 0, .149f, .09f), (-.39f, 0, .245f, .168f),
                (.126f, 0, .239f, .168f), (.402f, 0, .179f, .131f));
            b.Tube(At(-.494f), At(-.607f), .111f, .082f, f.Carbon, 14, Glass);
            IskurPort(b, f, 0, -.178f, .168f, .122f);
            b.Tube(At(.379f), At(.56f), .136f, .079f, f.Carbon, 12, Steel);
            b.Tube(At(.543f), At(2.12f), .05f, .039f, f.Core, 10, structural: true);

            // The side spars carry the focusing rings around a single exposed optical path.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 knee = V(.335f * s, 0, .824f);
                IskurSpar(b, f, V(.15f * s, 0, .251f), knee, .117f, .086f, .104f);
                IskurSpar(b, f, knee, V(.112f * s, 0, 2.19f), .093f, .044f, .091f);
                b.Tube(knee - Vector3.up * .062f, knee + Vector3.up * .068f,
                    .085f, .078f, f.Edge, 10, f.Stripe);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = .824f + i * .49f;
                float span = .335f - i * .08f;
                b.Tube(V(-span, 0, z), V(span, 0, z), .03f, .03f, Steel, 8, structural: true);
                b.Tube(At(z - .074f), At(z + .063f), .097f, .087f, f.Edge, 14, f.Carbon);
                b.Tube(At(z - .029f), At(z + .013f), .105f, .098f, f.Plate, 14);
            }
            b.Tube(At(2.064f), At(2.295f), .081f, .153f, f.Plate, 14, Joint);
            EmitterCollar(b, tip, .187f, .153f, .135f, f.Edge, f.Core);
        }
    }
}
