using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurDisruptor(Design design, Spec d, Finish f)
        {
            design.Profile = V(.9f, .85f, 1.08f);
            design.Width = 1.12f;
            design.Length = 1.24f;
            var b = design.Hull;
            b.Loft(0, f.Carbon, f.Edge, .45f,
                (-1.045f, .213f, .241f, .066f), (-.65f, .217f, .405f, .139f),
                (.17f, .211f, .395f, .14f), (.566f, .213f, .171f, .056f));
            b.Loft(0, f.Edge, f.Plate, .47f,
                (-1.067f, .291f, .232f, .066f), (-.723f, .353f, .369f, .108f),
                (-.31f, .359f, .435f, .122f), (.302f, .359f, .415f, .122f),
                (.586f, .274f, .21f, .064f));
            IskurDuct(design, f, V(0, .2f, .91f), .386f, V(0, .232f, .46f), illuminatedHub: true);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                IskurDuct(design, f, At(.78f, .201f, -.51f), .34f, At(.316f, .248f, -.563f));
                IskurSpar(b, f, At(.305f, .299f, .212f), At(.733f, .228f, -.251f),
                    .157f, .091f, .101f);
                IskurSpar(b, f, At(.193f, .264f, -.985f), At(.739f, .221f, -.772f),
                    .126f, .061f, .062f);
                IskurSpar(b, f, At(.337f, .31f, .193f), At(.29f, .22f, .73f),
                    .119f, .064f, .076f);
                b.Loft(.487f * s, f.Edge, f.Plate, .48f,
                    (-.276f, .277f, .057f, .044f), (-.137f, .309f, .129f, .111f),
                    (.135f, .309f, .123f, .111f), (.357f, .278f, .051f, .051f));
                b.Panel(s * .487f, -.048f, .069f, .082f, .425f, f);
                b.Box(.487f * s, .097f, .081f, .022f, .415f, .425f, f.Stripe);
                b.Tube(At(.124f, .249f, -.971f), At(.124f, .249f, -1.113f),
                    .098f, .081f, Steel, 12, f.Carbon);
                b.Tube(At(.124f, .249f, -1.109f), At(.124f, .249f, -1.122f),
                    .055f, .048f, Joint, 12, f.Core);
            }

            IskurCover(b, f, 0, -.625f, .279f, .25f, .37f, .516f);
            IskurHatch(b, f, 0, -.68f, .516f, .083f / d.Radius);
            IskurNosePanels(b, f, .393f, .302f, .481f, .586f, .338f);
            IskurScanWindow(b, .156f, .302f, .481f, .586f, .338f);
            var pivot = V(0, .54f, -.015f);
            b.Hull(Circle12, 0, pivot.z, .36f, .30f, .412f, pivot.y, f.Plate, f.Edge);
            b.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                IskurPort(b, f, s * .149f, -.62f, .516f, .044f);
                IskurOptics(b, f, V(.487f * s, .281f, .323f), Vector3.forward, .048f);
                b.Tube(V(s * .253f, .37f, -.792f), V(s * .515f, .237f, -.694f),
                    .023f, .017f, Piston);
            }
            IskurDisruptorEmitter(design, f, pivot);
        }

        private void IskurDisruptorEmitter(Design design, Finish f, Vector3 pivot)
        {
            var yoke = new Forge();
            Vector3 axis = V(0, .279f, .026f);
            yoke.Hull(Circle12, 0, 0, .309f, .309f, -.021f, .064f, Joint, f.Edge);
            yoke.Tube(axis - Vector3.right * .337f, axis + Vector3.right * .337f,
                .068f, .068f, Steel, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                Vector3 pin = axis + side * .305f;
                IskurFork(yoke, f, V(s * .21f, .035f, -.166f), pin, V(s * .21f, .035f, .144f), .121f, side);
                yoke.Tube(pin - side * .045f, pin + side * .052f, .114f, .096f, f.Plate, 14, f.Edge);
                yoke.Tube(pin + side * .051f, pin + side * .063f, .066f, .052f, Joint, 10, f.Stripe);
            }
            TurretInstruments(yoke, f, axis + V(-.311f, .087f, 0), axis + V(.311f, .087f, 0), .107f, true);
            Articulate(design, yoke, pivot, Motion.Traverse);

            var gun = new Forge();
            Vector3 Bore(float z) => Vector3.forward * z;
            gun.Loft(0, f.Edge, f.Plate, .53f,
                (-.269f, 0, .124f, .063f), (-.133f, 0, .208f, .122f),
                (.137f, 0, .219f, .122f), (.318f, 0, .119f, .087f));
            IskurPort(gun, f, 0, 0, .122f, .078f);
            gun.Tube(Bore(.306f), Bore(1.12f), .064f, .044f, f.Core, 12);
            for (int i = 0; i < 3; i++)
            {
                float z = .401f + i * .221f;
                gun.Tube(Bore(z), Bore(z + .076f), .106f, .124f, f.Conduit, 14, f.Edge);
                gun.Tube(Bore(z + .049f), Bore(z + .069f), .122f, .13f, f.Stripe, 14);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = V(s * .329f, 0, .612f);
                IskurSpar(gun, f, V(s * .157f, 0, .097f), elbow, .109f, .077f, .086f);
                IskurSpar(gun, f, elbow, V(s * .079f, 0, 1.138f), .083f, .041f, .061f);
                gun.Shell(elbow.x, f.Badge, f.Plate, .74f,
                    (-.076f, elbow.z, .065f, .093f), (0, elbow.z, .092f, .129f),
                    (.073f, elbow.z, .062f, .094f));
                gun.Tube(elbow + Vector3.up * .071f, elbow + Vector3.up * .088f,
                    .051f, .042f, f.Edge, 10, f.Core);
            }
            Vector3 tip = Bore(1.248f);
            EmitterCollar(gun, tip, .189f, .116f, .095f, f.Plate, f.Core);
            Articulate(design, gun, pivot + axis, Motion.Gun, axis: axis, tip: tip);
        }
    }
}
