using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeSwarm(Design design, Spec d, Finish f)
        {
            const float axle = .56f, belt = .14f, rear = -.48f, nose = .69f;
            design.Width = axle + belt * 1.18f;
            design.Length = .94f;
            design.Contact = (Plume.Tire, axle, belt);
            Forge b = design.Hull;
            Alloy shell = f.Plate.Shade(1.32f);
            b.Loft(0, Joint, f.Plate, .44f,
                (-.77f, .34f, .15f, .09f), (-.45f, .36f, .285f, .185f),
                (.11f, .39f, .322f, .18f), (.41f, .445f, .233f, .102f));
            b.Hull(Wedge, 0, -.03f, .349f, .48f, .419f, .596f, f.Plate, shell);
            b.Hull(Circle12, 0, .048f, .216f, .216f, .564f, .646f, Joint, f.Stripe);
            b.Hull(Circle12, 0, .048f, .173f, .173f, .643f, .669f, Steel, Joint);
            BrigadeRack(design, d, 0, V(0, .854f, .048f), .108f, f, .669f);

            // The nose wheel runs between the two forward sensor arms.
            BrigadeSwarmWheel(design, f, 0, nose, .22f, .096f);
            b.Tube(V(-.232f, .232f, nose), V(.232f, .232f, nose), .042f, .042f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float fork = s * .237f;
                b.Loft(fork, Joint, shell, .38f,
                    (.088f, .392f, .082f, .117f), (.382f, .387f, .092f, .108f),
                    (nose, .244f, .063f, .08f), (.933f, .214f, .045f, .036f));
                b.Tube(V(fork, .232f, nose), V(s * .312f, .232f, nose), .067f, .062f, Joint, 10, f.Edge);
                b.Tube(V(s * .31f, .232f, nose), V(s * .325f, .232f, nose), .036f, .031f, Steel, 8, Dark);
                b.Box(fork, .935f, .032f, .006f, .202f, .229f, Lamp);
                b.Tube(V(s * .168f, .529f, .193f), V(s * .292f, .529f, .193f), .058f, .047f, Joint, 8, f.Edge);
                StriderPiston(b, V(fork, .529f, .193f), V(fork, .299f, nose), .032f);

                float x = s * axle;
                BrigadeSwarmWheel(design, f, x, rear, .27f, belt);
                Vector3 knuckle = V(s * .373f, .282f, rear);
                b.Tube(V(s * .17f, .307f, -.092f), knuckle, .103f, .064f, Joint);
                b.Tube(knuckle, V(x, .282f, rear), .076f, .061f, Steel);
                b.Tube(knuckle, V(s * .33f, .568f, -.271f), .061f, .052f, f.Plate);
                b.Tube(V(s * .214f, .475f, -.18f), V(x, .619f, -.427f), .058f, .039f, Joint);
                DriveBlade(b, f, s,
                    (-.91f, .61f, .52f, .092f, .074f), (-.603f, axle, .69f, .183f, .092f),
                    (-.33f, .523f, .671f, .18f, .081f), (.041f, .349f, .412f, .093f, .073f));
                b.Tube(V(s * .61f, .487f, -.903f), V(s * .61f, .487f, -.923f), .026f, .021f, Joint, 8, Hot);
            }

            b.Loft(0, Joint, f.Plate, .35f, (.24f, .524f, .154f, .065f), (.476f, .512f, .131f, .048f));
            b.Box(0, .478f, .111f, .011f, .479f, .549f, Glass);
            b.Box(0, .491f, .068f, .004f, .504f, .526f, Hot);
            b.Box(0, .426f, .142f, .075f, .55f, .571f, f.Edge);
            b.Hull(Chamfer, 0, -.559f, .181f, .179f, .395f, .537f, Joint, f.Stripe);
            b.Panel(0, -.562f, .132f, .123f, .545f, f);
            b.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .076f, .34f, -.736f), V(s * .076f, .34f, -.81f), .059f, .065f, Steel, 10, Dark);
                b.Tube(V(s * .076f, .34f, -.81f), V(s * .076f, .34f, -.816f), .047f, .043f, Joint, 8, f.Core);
                b.Box(s * .122f, -.272f, .079f, .024f, .594f, .601f, f.Badge, -s * 26);
            }
        }

        private void BrigadeSwarmWheel(Design design, Finish f, float x, float z, float radius, float width)
        {
            var tire = new Forge();
            Vector3 edge = Vector3.right * width;
            tire.Tube(-edge, edge, radius * .95f, radius * .95f, Dark, 20);
            for (int s = -1; s <= 1; s += 2)
            {
                if (x * s < 0) continue;
                Vector3 rim = edge * s;
                tire.Tube(rim * .97f, rim * 1.09f, radius * .86f, radius * .73f, Joint, 16, f.Plate);
                tire.Tube(rim * 1.08f, rim * 1.13f, radius * .61f, radius * .57f, f.Edge, 12, Dark);
                tire.Tube(rim * 1.12f, rim * 1.18f, radius * .31f, radius * .24f, Steel, 8, f.Stripe);
            }
            tire.BeginCloseUp();
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8;
                Vector3 lug = V(0, Mathf.Sin(a), Mathf.Cos(a)) * (radius * .93f);
                tire.Tube(lug - edge, lug + edge, radius * .07f, radius * .07f, f.Carbon, 4);
            }
            MountWheel(design, tire, V(x, radius + .012f, z), Mathf.Sign(x) * width * 1.18f, f);
        }
    }
}
