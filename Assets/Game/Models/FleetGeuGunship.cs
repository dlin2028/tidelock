using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuGunship(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            design.Profile = V(.958f, .944f, 1.063f);
            design.Width = 1.526f;
            design.Length = 1.38f;
            design.Skids = true;

            b.Loft(0, f.Plate.Shade(.76f), f.Plate, .39f,
                (-1.133f, .043f, .115f, .047f), (-.935f, .029f, .239f, .126f),
                (-.622f, .018f, .314f, .188f), (-.163f, 0, .342f, .209f),
                (.413f, 0, .339f, .212f), (.731f, -.009f, .299f, .187f),
                (.985f, -.021f, .245f, .141f), (1.187f, -.029f, .18f, .091f),
                (1.289f, -.038f, .104f, .056f));
            GeuFoldedDeck(b, f, 0, .153f, .218f, .263f, .201f, -.768f, .604f, .127f, -.558f, .444f);
            b.Panel(0, -.271f, .091f, .184f, .268f, f);
            b.Chevrons(0, .287f, .266f, .123f, f.Stripe);

            // Split windscreen above the chin turret.
            b.Loft(0, f.Carbon, Glass, .48f,
                (.433f, .168f, .148f, .053f), (.592f, .163f, .203f, .099f),
                (.802f, .148f, .207f, .094f), (1.045f, .087f, .166f, .053f),
                (1.163f, .048f, .136f, .023f));
            b.Loft(0, Joint, f.Edge, .38f,
                (.415f, .248f, .019f, .016f), (.592f, .259f, .016f, .013f),
                (.802f, .24f, .013f, .011f), (1.045f, .139f, .012f, .009f),
                (1.169f, .065f, .011f, .011f));
            b.Tube(V(0, -.033f, 1.278f), V(0, -.033f, 1.32f), .059f, .042f, Joint, 12, Glass);
            b.Tube(V(0, -.033f, 1.318f), V(0, -.033f, 1.325f), .021f, .019f, Steel, 10, f.Core);
            GeuMount(design, d, f, 0, V(0, -.111f, 1.155f), .146f, .303f, inverted: true);

            for (int side = -1; side <= 1; side += 2)
            {
                // Each spar ends inside the duct wall, clear of the spinning blades.
                Airfoil(b, V(side * .21f, .021f, .799f), V(side * .778f, .012f, .606f),
                    V(side * .778f, .012f, .37f), V(side * .223f, .021f, -.091f),
                    .119f, .062f, f, true);
                LiftFan(design, side * 1.131f, .488f, .395f, 0, f);
                Airfoil(b, V(side * .19f, .031f, -.104f), V(side * .516f, .021f, -.542f),
                    V(side * .516f, .021f, -.722f), V(side * .179f, .031f, -.861f),
                    .099f, .058f, f, true);
                LiftFan(design, side * .817f, -.632f, .338f, 0, f);
                b.Tube(V(side * 1.514f, .04f, .488f), V(side * 1.541f, .04f, .488f),
                    .024f, .017f, Steel, 8, side < 0 ? Hot : Lamp);

                // Armored feed pods carry independent twin cannon mounts under the forward spar.
                float x = side * .557f;
                b.Loft(x, Joint, f.Plate, .39f,
                    (-.133f, .061f, .066f, .047f), (.052f, .041f, .111f, .091f),
                    (.409f, .023f, .149f, .129f), (.679f, .009f, .172f, .139f),
                    (.846f, .002f, .17f, .128f), (.959f, -.006f, .119f, .072f));
                b.Hull(Chamfer, x, .522f, .098f, .258f, .115f, .169f, Steel, f.Plate);
                b.Panel(x, .4f, .066f, .095f, .173f, f);
                b.Box(x, .687f, .091f, .046f, .168f, .174f, f.Stripe);
                b.Box(x, .607f, .091f, .011f, .168f, .174f, f.Badge);
                b.Hull(Circle12, x, .759f, .174f, .174f, -.131f, -.064f, f.Plate, Joint);
                GeuMount(design, d, f, side < 0 ? 1 : 2, V(x, -.113f, .759f), .273f, .789f, inverted: true);

                FlightPod(b, side * .228f, .16f, -1.129f, .119f, 1.21f, 0, f);
                FlightFin(b, side, .233f, .235f, -.813f, .346f, 0, f);
                for (int i = 0; i < 3; i++)
                    b.Box(side * .228f, -.496f + i * .067f, .057f, .016f, .28f, .289f, Joint);

                Vector3 brow = V(side * .176f, .227f, .802f);
                b.Tube(V(0, .246f, .802f), brow, .008f, .008f, f.Edge, 6);
                b.Tube(brow, V(side * .218f, .116f, .837f), .008f, .011f, f.Plate, 6);
                for (int end = -1; end <= 1; end += 2)
                    b.Tube(V(side * .161f, -.117f, end * .389f), V(side * .274f, -.316f, end * .457f),
                        .034f, .021f, Steel, 8);
                b.Tube(V(side * .274f, -.316f, -.684f), V(side * .274f, -.316f, .576f),
                    .023f, .023f, Joint, 8);
                b.Tube(V(side * .274f, -.316f, .574f), V(side * .274f, -.241f, .697f),
                    .023f, .014f, Joint, 8, Steel);
            }
        }
    }
}
