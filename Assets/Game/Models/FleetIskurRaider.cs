using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurRaider(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            design.Profile = V(.854f, .85f, 1.134f);
            const float span = .618f, fanRadius = .316f;
            design.Width = span + fanRadius;
            design.Length = 1.08f;

            b.Loft(0, f.Carbon, f.Edge, .42f,
                (-.861f, .218f, .158f, .086f), (-.456f, .205f, .252f, .122f),
                (.175f, .209f, .245f, .129f), (.646f, .222f, .122f, .065f));
            b.Loft(0, f.Edge, f.Plate, .48f,
                (-.819f, .277f, .177f, .059f), (-.48f, .295f, .249f, .108f),
                (.269f, .295f, .254f, .108f), (.648f, .253f, .135f, .05f));
            IskurNosePanels(b, f, .254f, .269f, .403f, .648f, .303f);
            IskurScanWindow(b, .102f, .269f, .403f, .648f, .303f);
            b.Panel(0, -.381f, .12f, .087f, .41f, f);
            IskurPort(b, f, 0, -.611f, .377f, .076f);

            // A small steering fan sits between the two prongs of the bow.
            IskurDuct(design, f, V(0, .192f, .88f), .246f, V(0, .216f, .562f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                IskurSpar(b, f, At(.185f, .255f, .31f), At(.254f, .201f, .873f),
                    .093f, .043f, .049f);
                IskurOptics(b, f, At(.254f, .203f, .854f), Vector3.forward, .034f);

                IskurDuct(design, f, At(span, .195f, -.585f), fanRadius, At(.15f, .221f, -.512f), true);
                var elbow = At(.81f, .221f, -.408f);
                IskurFork(b, f, At(.17f, .285f, .385f), elbow, At(.2f, .192f, -.133f), .126f);
                b.Tube(elbow - Vector3.up * .059f, elbow + Vector3.up * .038f,
                    .074f, .062f, f.Edge, 10, f.Badge);
                IskurSpar(b, f, elbow, At(.897f, .387f, -.953f),
                    .091f, .037f, .032f, Vector3.right * side);
                IskurSpar(b, f, At(.133f, .236f, -.782f), At(.456f, .189f, -.771f),
                    .082f, .045f, .04f);

                Vector3 Jet(float z) => At(.105f, .225f, z);
                b.Tube(Jet(-.737f), Jet(-.876f), .089f, .084f, f.Badge, 12);
                b.Tube(Jet(-.871f), Jet(-.936f), .088f, .072f, Steel, 12, f.Carbon);
                b.Tube(Jet(-.935f), Jet(-.942f), .056f, .052f, Joint, 12, f.Core);
            }

            b.Tube(V(0, .381f, .037f), V(0, .434f, .037f), .222f, .185f, f.Badge, 16, f.Edge);
            IskurBank(design, d, 0, f, V(0, .434f, .037f), .239f, .583f);
        }
    }
}
