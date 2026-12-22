using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurAttackSub(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            var ceramic = new Finish(f.Faction, mobile: true, layer: Layer.Naval);
            design.Length = 2;
            design.Width = .56f;
            design.Profile = V(.68f, .776f, 1);
            b.Loft(0, f.Edge, f.Plate, .79f,
                (-1.88f, 0, .114f, .113f), (-1.56f, 0, .161f, .147f),
                (-.84f, 0, .254f, .201f), (-.45f, 0, .272f, .216f),
                (.72f, 0, .272f, .216f), (1.19f, 0, .222f, .184f),
                (1.65f, 0, .163f, .145f), (1.91f, 0, .101f, .096f));
            MarineJet(b, 0, 0, -1.978f, .102f, f.Edge);
            IskurFoilSail(design, ceramic, .216f, .205f, pursuit: true, missile: false);

            Vector3 Tube(float x, float z, float radius)
            {
                Vector3 At(float depth) => V(x, 0, z - radius * depth);
                b.Tube(At(2.5f), At(.31f), radius * 1.36f, radius * 1.13f, f.Badge, 16, structural: true);
                b.Tube(At(1.01f), At(.72f), radius * 1.27f, radius * 1.25f, f.Stripe, 16);
                b.Tube(At(.37f), At(.09f), radius * 1.17f, radius * 1.08f, Steel, 16, Joint);
                b.Tube(At(.12f), At(0), radius * .92f, radius * .89f, f.Edge, 16, f.Carbon);
                return At(-.04f);
            }

            var tubes = new Vector3[d.Guns[0].Barrels];
            var planes = new Forge();
            Vector3 hinge = V(0, 0, -1.38f);
            const float offset = .418f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                float pod = s * offset;
                b.Loft(pod, f.Carbon, ceramic.Plate, .68f,
                    (-.42f, 0, .021f, .028f), (-.15f, 0, .084f, .076f),
                    (.19f, 0, .105f, .103f), (1.1f, 0, .105f, .103f),
                    (1.42f, 0, .079f, .084f), (1.52f, 0, .073f, .074f));
                IskurSpar(b, ceramic, At(.173f, .037f, -.59f), At(offset, 0, -.031f), .147f, .075f, .064f);
                IskurSpar(b, ceramic, At(.148f, 0, 1.28f), At(offset, 0, .813f), .113f, .067f, .056f);
                tubes[s < 0 ? 0 : 1] = Tube(pod, 1.602f, .059f);

                IskurSpar(b, ceramic, At(.085f, .056f, -1.47f), At(.204f, .322f, -1.845f),
                    .139f, .052f, .032f, s * Vector3.right);
                b.Tube(At(.11f, 0, hinge.z), At(.242f, 0, hinge.z), .053f, .046f, f.Edge, 12, Steel);
                IskurSpar(planes, ceramic, At(.183f, 0, 0), At(.544f, 0, -.192f), .142f, .032f, .038f);
            }
            Socket(design, 0, tubes, Vector3.forward);
            Socket(design, 1, Tube(0, design.Length, .076f), Vector3.forward);
            Articulate(design, planes, hinge, Motion.Flap);

            b.BeginCloseUp();
            IskurCover(b, f, 0, .724f, .129f, .286f, .162f, .247f);
            IskurPort(b, ceramic, 0, .658f, .247f, .068f);
            IskurHatch(b, ceramic, 0, -.364f, .216f, .047f);
            IskurCover(b, f, 0, -.824f, .108f, .316f, .151f, .232f);
            b.Panel(0, -.88f, .064f, .161f, .233f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float pod = offset * s;
                b.Hull(Chamfer, pod, .64f, .048f, .386f, .09f, .109f, f.Edge, f.Carbon);
                b.Box(pod, .976f, .038f, .036f, .108f, .114f, f.Stripe);
                Vector3 side = Vector3.right * s;
                for (int i = 0; i < 7; i++)
                {
                    float z = .316f + i * .091f;
                    b.Box(pod, z, .025f, .033f, .108f, .113f, i == 6 ? f.Core : f.Conduit);
                    Vector3 ear = V(pod, 0, z) + side * .1f;
                    b.Tube(ear, ear + side * .011f, .038f, .035f, Steel, 10, f.Carbon);
                    b.Tube(ear + side * .01f, ear + side * .016f, .026f, .024f, Joint, 10, Glass);
                }
            }
        }
    }
}
