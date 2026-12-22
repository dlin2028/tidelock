using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurSniper(Design design, Spec d, Finish f)
        {
            design.Profile = V(StriderWidth(false), 1, 1);
            design.Width = 1.035f;
            design.Length = .92f;
            Forge b = design.Hull;
            b.Shell(0, Joint, f.Plate, .51f, (Hip - .161f, .062f, .184f, .193f),
                (Hip - .037f, 0, .302f, .289f), (Hip + .086f, -.029f, .402f, .331f),
                (Hip + .201f, -.047f, .339f, .292f));
            b.Tube(V(-.357f, Hip, 0), V(.357f, Hip, 0), .124f, .124f, Steel, 12);
            IskurOptics(b, f, V(0, Hip + .028f, .228f), Vector3.forward, .09f);
            for (int s = -1; s <= 1; s += 2)
            {
                StriderLeg(design, s, d.Faction, false, f);
                Vector3 hip = V(HipSocket(false) * s, Hip, 0);
                Vector3 pin = hip + Vector3.right * (.14f * s);
                b.Tube(pin, pin + Vector3.right * (.04f * s), .123f, .096f, f.Plate, 12, f.Edge);
                IskurSpar(b, f, V(.21f * s, Hip + .143f, -.152f), pin, .093f, .07f, .078f);
            }

            Vector3 root = V(0, Hip + .252f, 0);
            Vector3 hinge = V(0, .392f, 0);
            b.Hull(Circle12, 0, 0, .314f, .28f, Hip + .162f, root.y, f.Carbon, Steel);
            var yoke = new Forge();
            yoke.Hull(Circle12, 0, 0, .333f, .333f, -.016f, .068f, f.Edge, f.Plate);
            yoke.Hull(Circle12, 0, 0, .292f, .292f, .063f, .084f, Joint, Steel);
            yoke.Tube(hinge - Vector3.right * .421f, hinge + Vector3.right * .421f, .089f, .089f, Joint, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .298f;
                Vector3 pin = hinge + Vector3.right * x;
                IskurFork(yoke, f, V(.23f * s, .04f, -.189f), pin,
                    V(.222f * s, .048f, .188f), .128f, Vector3.right * s);
                yoke.Tube(pin, V(.432f * s, hinge.y, 0), .126f, .114f, f.Edge, 12, f.Plate);
                yoke.Tube(V(.431f * s, hinge.y, 0), V(.451f * s, hinge.y, 0), .071f, .062f, Steel, 12, f.Badge);

                // The two ends of the optical rangefinder turn with the cradle.
                float eye = .904f * s;
                IskurFork(yoke, f, V(x, .21f, -.101f), V(eye, .278f, -.421f),
                    V(x, .352f, .028f), .116f);
                IskurSpar(yoke, f, V(x, .164f, .086f), V(eye, .264f, .029f), .079f, .063f, .057f);
                yoke.Loft(eye, f.Edge, f.Plate, .52f, (-.797f, .317f, .055f, .049f),
                    (-.494f, .297f, .122f, .129f), (-.09f, .281f, .131f, .14f),
                    (.127f, .275f, .108f, .108f));
                yoke.Box(eye, -.216f, .077f, .028f, .414f, .43f, f.Stripe);
                IskurOptics(yoke, f, V(eye, .275f, .091f), Vector3.forward, .116f);
                StriderChannel(yoke, V(eye, .373f, -.681f), V(eye, .427f, -.319f),
                    Vector3.up, .053f, f);
            }
            RadioWhip(yoke, V(-.904f, .38f, -.567f), .394f, .35f);
            Articulate(design, yoke, root, Motion.Traverse);
            IskurSniperEmitter(design, f, root, hinge);
        }

        private void IskurSniperEmitter(Design design, Finish f, Vector3 root, Vector3 hinge)
        {
            var beam = new Forge();
            Vector3 Axis(float z) => Vector3.forward * z;
            beam.Loft(0, f.Carbon, f.Plate, .43f,
                (-.942f, .013f, .098f, .076f), (-.696f, .032f, .206f, .147f),
                (-.312f, .022f, .214f, .174f), (.21f, .014f, .196f, .182f),
                (.488f, .006f, .145f, .121f), (.648f, 0, .108f, .094f));
            IskurPort(beam, f, 0, -.061f, .196f, .139f);
            StriderChannel(beam, V(0, .178f, -.699f), V(0, .196f, -.316f), Vector3.up, .103f, f);
            beam.Tube(Axis(-.924f), Axis(-.956f), .072f, .065f, Steel, 12, Dark);
            beam.Tube(Axis(.551f), Axis(2.187f), .082f, .052f, f.Carbon, 12, Steel);
            for (int i = 0; i < 5; i++)
            {
                float z = .69f + i * .301f;
                float r = .102f - i * .008f;
                beam.Tube(Axis(z), Axis(z + .067f), r, r, f.Edge, 12, Joint);
                beam.Tube(Axis(z + .012f), Axis(z + .035f), r + .003f, r + .003f, f.Conduit, 12);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = V(.244f * s, .03f, .97f);
                IskurSpar(beam, f, V(.131f * s, .018f, .293f), elbow, .091f, .066f, .104f);
                IskurSpar(beam, f, elbow, V(.074f * s, 0, 2.174f), .066f, .026f, .057f);
                beam.Tube(V(.071f * s, 0, 1.025f), elbow, .036f, .048f, Steel, 8);
                beam.Tube(V(.14f * s, .013f, -.751f), V(.168f * s, .028f, -.161f),
                    .047f, .069f, f.Edge, 10, Joint);
            }
            Vector3 tip = Axis(2.343f);
            EmitterCollar(beam, tip, .246f, .119f, .097f, f.Plate, f.Core);
            Articulate(design, beam, root + hinge, Motion.Gun, axis: hinge, tip: tip);
        }
    }
}
