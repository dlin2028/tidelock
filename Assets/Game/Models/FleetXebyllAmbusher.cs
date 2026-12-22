using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllAmbusher(Design design, Spec d, Finish f)
        {
            // The short crawler frame leaves room for the digging stroke ahead of the tracks.
            GroundFrame frame = GroundFrame.For(Role.Tank, 1, d.Faction);
            design.Profile = V(1, .92f, 1);
            design.Width = frame.Axle + frame.Belt;
            design.Length = frame.Length;
            Treads(design, frame, d, f);

            Forge b = design.Hull;
            b.Loft(0, Dark, Joint, .54f,
                (-1.04f, .25f, .244f, .083f), (-.686f, .226f, .437f, .152f),
                (.635f, .226f, .433f, .152f), (1.077f, .231f, .234f, .068f));
            b.Loft(0, f.Carbon, f.Plate, .73f,
                (-1.164f, .322f, .113f, .06f), (-.933f, .356f, .38f, .123f),
                (-.587f, .39f, .514f, .147f), (.162f, .402f, .532f, .162f),
                (.628f, .362f, .447f, .156f), (.998f, .307f, .305f, .084f),
                (1.108f, .268f, .205f, .043f));
            BroodCell(b, V(0, .508f, -.766f), .174f, .29f, .102f, f);
            XebyllHatch(b, V(0, .43f, -.998f), .119f, .084f, .055f, f);

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                for (int i = 0; i < 3; i++)
                {
                    float z = -.688f + i * .23f;
                    b.Rib(P(.204f, .488f, z), P(.495f, .69f, z - .105f),
                        P(.664f, .349f, z - .287f), .157f, .073f, f, i == 1 ? f.Stripe : f.Edge,
                        blunt: .32f);
                }
                b.Rib(P(.399f, .481f, -.214f), P(.815f, .621f, .238f),
                    P(.417f, .373f, .927f), .16f, .082f, f, f.Stripe, blunt: .23f);
                XebyllBundle(b, P(.507f, .515f, -.122f), P(.73f, .373f, .357f), .022f);
                b.Rib(P(.337f, .479f, .532f), P(.345f, .481f, .87f),
                    P(.044f, .334f, 1.104f), .087f, .061f, f, f.Edge);
                for (int eye = 0; eye < 3; eye++)
                {
                    float x = .048f + .069f * eye;
                    Vector3 lens = P(x, .341f, 1.096f - eye * .017f);
                    b.Tube(P(x, .303f, .982f), lens, .045f, .032f, Joint, 8, BroodBronze);
                    b.Tube(lens, lens + V(0, .006f, .017f), .026f, .02f, Glass, 8, f.Core);
                }
                XebyllAmbusherClaw(design, f, s, P(.746f, .352f, .367f));
            }
            XebyllAmbusherSpines(design, f, d.Guns[0].Barrels);
        }

        private void XebyllAmbusherClaw(Design design, Finish f, int side, Vector3 pivot)
        {
            Vector3 P(float x, float y, float z) => V(side * x, y, z);
            design.Hull.Tube(pivot + P(-.162f, 0, 0), pivot, .126f, .114f, Joint, 12);
            var claw = new Forge();
            claw.Tube(P(-.045f, 0, 0), P(.108f, 0, 0), .145f, .131f, BroodBronze, 12, f.Plate);
            claw.Tube(P(.107f, 0, 0), P(.128f, 0, 0), .09f, .086f, Joint, 12, f.Stripe);
            claw.Tube(P(.126f, 0, 0), P(.141f, 0, 0), .042f, .037f, Steel, 6, Dark);

            Vector3 bend = P(.531f, .043f, .845f);
            Vector3 tip = P(-.39f, -.033f, 1.215f);
            claw.Rib(Vector3.zero, bend, tip, .162f, .123f, f, f.Edge);
            claw.Rib(P(.017f, .079f, .014f), bend + P(.053f, .166f, 0),
                tip + P(.061f, .014f, -.027f), .064f, .041f, f, f.Stripe);
            for (int tooth = 0; tooth < 3; tooth++)
            {
                float t = .52f + tooth * .125f;
                Vector3 root = 2 * t * (1 - t) * bend + t * t * tip;
                Vector3 point = root + P(-.339f + tooth * .028f, -.044f, -.068f);
                Vector3 collar = Vector3.Lerp(root, point, .54f);
                claw.Tube(root, collar, .083f, .062f, f.Carbon, 7, BroodBronze, structural: true);
                claw.Tube(collar, point, .061f, .009f, f.Badge, 7, f.Edge, structural: true);
            }
            Articulate(design, claw, pivot, Motion.Flap, side < 0 ? 0 : 3);
        }

        private void XebyllAmbusherSpines(Design design, Finish f, int count)
        {
            Vector3 root = V(0, .57f, .077f);
            Vector3 hinge = V(0, .183f, .05f);
            design.Hull.Post(0, root.z, .495f, root.y, .309f, Joint);
            var swivel = new Forge();
            swivel.Shell(0, BroodBronze, f.Plate, .76f,
                (-.017f, 0, .298f, .288f), (.067f, -.05f, .388f, .313f),
                (.128f, -.112f, .327f, .213f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                swivel.Rib(P(.088f, .104f, -.284f), P(.476f, .29f, -.274f),
                    P(.39f, .139f, .156f), .122f, .095f, f, f.Stripe, blunt: .48f);
                swivel.Tube(hinge + P(.286f, 0, 0), hinge + P(.432f, 0, 0),
                    .079f, .082f, Joint, 10, BroodBronze);
                swivel.Tube(hinge + P(.43f, 0, 0), hinge + P(.452f, 0, 0),
                    .055f, .048f, f.Carbon, 8, f.Core);
            }
            Articulate(design, swivel, root, Motion.Traverse);

            var bank = new Forge();
            var tips = new Vector3[count];
            bank.Loft(0, Joint, f.Plate, .56f,
                (-.162f, 0, .202f, .063f), (-.042f, .009f, .337f, .105f),
                (.109f, 0, .33f, .094f), (.179f, 0, .278f, .063f));
            for (int i = 0; i < count; i++)
            {
                float x = .24f * (i - (count - 1) * .5f);
                float reach = .85f - Mathf.Abs(x) * .84f;
                Vector3 At(float z) => V(x, 0, z);
                bank.Loft(x, f.Carbon, f.Edge, .84f,
                    (-.063f, .024f, .073f, .094f), (.122f, .013f, .102f, .112f),
                    (.259f, 0, .088f, .087f), (.36f, 0, .065f, .065f));
                bank.Tube(At(.34f), At(reach), .062f, .041f, Joint, 10, structural: true);
                for (int j = 0; j < 3; j++)
                {
                    float z = .307f + .077f * j;
                    bank.Tube(At(z), At(z + .053f), .084f - .008f * j, .072f - .006f * j,
                        j == 1 ? f.Stripe : BroodBronze, 10, f.Carbon);
                }
                bank.Tube(At(reach - .09f), At(reach), .053f, .063f, f.Edge, 10, Joint, structural: true);
                tips[i] = At(reach + .009f);
                bank.Tube(At(reach), tips[i], .043f, .036f, BroodTeal, 10, Dark);
            }
            Articulate(design, bank, root + hinge, Motion.Gun, axis: hinge, tips: tips);
        }
    }
}
