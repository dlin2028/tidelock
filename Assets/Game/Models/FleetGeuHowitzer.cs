using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuHowitzer(Design design, Spec d, Finish f)
        {
            design.Width = .81f;
            design.Length = 1.4f;
            const float axle = .596f;
            GeuBogies(design, f, axle, .568f, -.64f, .64f);
            Forge b = design.Hull;
            b.Loft(0, Dark, Joint, .31f, (-1.17f, .29f, .351f, .114f),
                (-.954f, .246f, .458f, .138f), (.858f, .246f, .458f, .138f),
                (1.252f, .327f, .342f, .037f));
            GeuFoldedDeck(b, f, 0, .28f, .374f, .47f, .52f, -1.188f, 1.282f,
                .473f, -1.116f, 1.062f);

            // A low driving cab and a separately vented power pack flank the travel rest.
            GeuCab(b, f, -.258f, .796f, .444f, .196f, .24f, .17f, ServiceHeight(d));
            b.Hull(Chamfer, .26f, .768f, .205f, .296f, .443f, .529f, Joint, f.Plate);
            GroundVent(design, V(.26f, .695f, .498f), .139f, f);
            b.Panel(.26f, .938f, .14f, .078f, .54f, f);
            b.Box(0, 1.203f, .285f, .058f, .337f, .42f, Joint);
            for (int i = -5; i <= 5; i++)
                b.Box(.048f * i, 1.244f, .01f, .028f, .349f, .427f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                GeuHowitzerFender(b, f, s, s * axle);
                b.Tube(V(.036f * s, .466f, 1.026f), V(.094f * s, .592f, 1.026f),
                    .028f, .018f, Steel, 8, Joint);
            }

            var pivot = V(0, .635f, -.395f);
            b.Hull(Circle12, 0, pivot.z, .513f, .513f, .433f, .55f, f.Plate, Steel, .09f);
            b.Hull(Circle12, 0, pivot.z, .452f, .452f, .547f, pivot.y, Joint, f.Edge, .045f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                b.Box(.45f * Mathf.Sin(a), pivot.z + .45f * Mathf.Cos(a), .02f, .012f,
                    .555f, .613f, i % 6 == 0 ? Warning : Steel, i * 15);
            }
            GeuHowitzerMount(design, f, pivot);
        }

        static void GeuHowitzerFender(Forge b, Finish f, int s, float x)
        {
            b.Loft(x, f.Plate.Shade(.75f), f.Plate, .29f,
                (-1.191f, .368f, .151f, .055f), (-1.058f, .418f, .191f, .074f),
                (-.229f, .418f, .191f, .074f), (-.077f, .377f, .12f, .037f));
            b.Loft(x, Joint, f.Plate, .32f, (.072f, .38f, .112f, .029f),
                (.246f, .412f, .179f, .072f), (.874f, .412f, .179f, .072f),
                (1.154f, .383f, .144f, .036f));
            GeuLightGuard(b, f, x, 1.154f, .407f);
            GeuCase(b, f, x, -.929f, .484f, .127f, .144f, .088f);
            b.Panel(x, -.49f, .129f, .171f, .505f, f);
            for (int i = 0; i < 2; i++)
                b.Box(x, .631f + .107f * i, .126f, .032f, .48f, .491f, f.Stripe, 22 * s);
            b.Tube(V(.465f * s, .392f, .157f), V(.741f * s, .434f, .157f),
                .05f, .043f, Steel, 10, Joint);

            // Split recoil spades stow above the ground behind the rear track runs.
            float blade = s * .492f;
            b.Tube(V(.326f * s, .234f, -1.08f), V(blade, .242f, -1.298f), .074f, .056f, Joint, 10);
            StriderPiston(b, V(x, .4f, -1.129f), V(blade, .318f, -1.304f), .031f);
            b.Shell(blade, f.Plate.Shade(.79f), f.Plate, .29f,
                (.092f, -1.342f, .275f, .036f), (.184f, -1.323f, .278f, .052f),
                (.348f, -1.29f, .221f, .047f), (.418f, -1.277f, .146f, .03f));
            b.Box(blade, -1.351f, .277f, .033f, .074f, .13f, Steel);
            for (int i = -1; i <= 1; i++)
            {
                float rib = blade + .138f * i;
                b.Tube(V(rib, .118f, -1.371f), V(rib, .35f, -1.327f), .021f, .016f, f.Edge, 6);
            }
        }

        private void GeuHowitzerMount(Design design, Finish f, Vector3 pivot)
        {
            var carriage = new Forge();
            carriage.Hull(Circle12, 0, 0, .42f, .42f, -.008f, .079f, Steel, f.Plate, .07f);
            for (int s = -1; s <= 1; s += 2)
            {
                HowitzerTrunnion(carriage, f, s, HowitzerHinge);
                // Paired ready racks leave the middle of the carriage open for the breech.
                float rack = s * .359f;
                carriage.Loft(rack, Joint, f.Plate, .26f,
                    (-.673f, .145f, .113f, .074f), (-.592f, .19f, .144f, .138f),
                    (-.324f, .19f, .144f, .139f), (-.126f, .131f, .108f, .082f));
                for (int i = -1; i <= 1; i++)
                {
                    float x = rack + .084f * i;
                    carriage.Tube(V(x, .342f, -.627f), V(x, .342f, -.328f),
                        .041f, .041f, f.Carbon, 10, Steel);
                    carriage.Tube(V(x, .342f, -.559f), V(x, .342f, -.533f),
                        .043f, .043f, Warning, 10);
                    carriage.Tube(V(x, .342f, -.33f), V(x, .342f, -.283f),
                        .04f, .019f, f.Edge, 10);
                }
                carriage.Box(rack, -.434f, .138f, .019f, .37f, .4f, Steel);
                for (int end = -1; end <= 1; end += 2)
                    carriage.Box(rack + .132f * end, -.434f, .011f, .019f, .291f, .391f, Steel);
            }
            HowitzerControls(carriage, f, HowitzerHinge);
            RadioWhip(carriage, V(.426f, .208f, -.214f), .49f, .26f);
            Articulate(design, carriage, pivot, Motion.Traverse);

            var cradle = new Forge();
            var slide = new Forge();
            var barrel = new Forge();
            Vector3 hinge = HowitzerHinge;
            HowitzerCradle(cradle, slide, f);
            Vector3 tip = GeuHowitzerBarrel(barrel, f);
            Articulate(design, cradle, pivot + hinge, Motion.Housing, axis: hinge);
            Articulate(design, slide, pivot + hinge, Motion.Rammer, axis: hinge, tip: Vector3.forward * .069f);
            Articulate(design, barrel, pivot + hinge, Motion.Gun, axis: hinge, tip: tip);
            HowitzerEquilibrators(design, pivot, hinge, f);
        }

        static Vector3 GeuHowitzerBarrel(Forge b, Finish f)
        {
            const float length = 3.4f, radius = .082f;
            Vector3 At(float z) => Vector3.forward * z;
            HowitzerBreech(b, f);
            b.Tube(At(.303f), At(.989f), .068f, .064f, Piston, 16);
            b.Tube(At(.962f), At(1.136f), .107f, .098f, Steel, 16, Joint);
            b.Tube(At(1.122f), At(2.177f), .093f, .076f, f.Plate, 16);
            b.Tube(At(2.156f), At(length - 4.3f * radius), .069f, .056f, f.Plate.Shade(.82f), 16);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(.091f * s, 0, 1.11f), V(.074f * s, 0, 2.16f), .014f, .012f, Steel, 6);
            for (int i = 0; i < 3; i++)
            {
                float z = 1.132f + i * .49f;
                float r = .105f - i * .008f;
                b.Tube(At(z), At(z + .069f), r, r, f.Carbon, 16, Steel);
                b.Tube(At(z + .011f), At(z + .033f), r + .002f, r + .002f, f.Stripe, 16);
            }
            b.Tube(At(2.826f), At(2.865f), .066f, .066f, f.Badge, 16);
            Vector3 tip = At(length);
            FieldMuzzleBrake(b, f, tip, radius);
            return tip;
        }
    }
}
