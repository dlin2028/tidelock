using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuPioneer(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            design.Profile = V(.86f, .82f, 1.065f);
            design.Width = .87f;
            design.Length = 1.339f;
            GeuBogies(design, f, .608f, .454f, -.506f, .506f);
            b.Loft(0, Joint, f.Plate, .36f, (-1.015f, .314f, .376f, .081f),
                (-.816f, .283f, .456f, .154f), (.704f, .279f, .455f, .155f),
                (.993f, .312f, .368f, .086f));
            b.Shell(0, f.Plate.Shade(.83f), f.Plate, .31f, (.304f, -.008f, .488f, .967f),
                (.382f, -.018f, .554f, 1.012f), (.485f, -.031f, .484f, .913f));

            // The turret sits aft of the arm pivots so the gun can traverse while they work.
            b.Shell(0, Joint, f.Plate, .51f, (.465f, -.438f, .414f, .406f),
                (.551f, -.438f, .368f, .362f), (.611f, -.438f, .313f, .308f));
            b.Post(0, -.438f, .605f, .665f, .295f, Steel);
            GeuMount(design, d, f, 0, V(0, .665f, -.438f), .313f, .521f);
            GeuCab(b, f, 0, .51f, .472f, .272f, .235f, .224f, .092f);
            b.Panel(0, .11f, .203f, .091f, .495f, f);
            GeuPioneerWinch(b, f);

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .608f;
                b.Loft(x, f.Plate.Shade(.79f), f.Plate, .32f, (-.979f, .377f, .129f, .028f),
                    (-.801f, .405f, .191f, .076f), (.511f, .405f, .196f, .076f),
                    (.892f, .401f, .172f, .061f), (.994f, .387f, .131f, .024f));
                GeuCase(b, f, x, -.304f, .471f, .148f, .212f, .108f);
                GroundVent(design, V(x, .447f, -.71f), .134f, f);
                GeuLightGuard(b, f, x, .967f, .423f);
                b.Tube(V(x, .457f, .321f), V(x, .568f, .321f), .186f, .149f, f.Plate, 12, Steel);
                b.Post(x, .321f, .557f, .632f, .132f, Joint);
                EngineerArm(design, V(x, .627f, .321f), .738f, f);
                GeuPioneerRake(b, f, s);
            }

            b.BeginCloseUp();
            EngineerOutfit(design, b, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .38f;
                b.Tube(V(x, .467f, .651f), V(x, .543f, .618f), .013f, .013f, Steel, 6);
                b.Tube(V(x, .543f, .618f), V(x, .543f, .287f), .013f, .013f, Warning, 6);
                b.Tube(V(x, .543f, .287f), V(x, .467f, .25f), .013f, .013f, Steel, 6);
                b.Tube(V(s * .408f, .421f, -.769f), V(s * .446f, .51f, -.98f),
                    .062f, .046f, Joint, 10, Dark);
            }
        }

        private static void GeuPioneerRake(Forge b, Finish f, int side)
        {
            float x = side * .493f;
            b.Tube(V(side * .282f, .219f, .864f), V(x, .168f, 1.151f), .067f, .058f, Joint);
            StriderPiston(b, V(side * .361f, .415f, .838f), V(x, .319f, 1.136f), .042f);
            b.Tube(V(x - .077f, .319f, 1.136f), V(x + .077f, .319f, 1.136f), .055f, .055f, Joint, 8, Steel);
            b.Shell(x, f.Plate, Steel, .26f, (.092f, 1.219f, .371f, .044f),
                (.175f, 1.163f, .371f, .059f), (.316f, 1.157f, .356f, .052f),
                (.39f, 1.186f, .334f, .038f));
            b.Box(x, 1.184f, .324f, .043f, .386f, .41f, Joint);
            for (int i = 0; i < 4; i++)
            {
                float tooth = x + (i - 1.5f) * .173f;
                b.Box(tooth, 1.184f, .044f, .036f, .409f, .414f, Warning, side * 24);
                b.Loft(tooth, Joint, Steel, .28f, (1.166f, .122f, .06f, .041f),
                    (1.248f, .091f, .072f, .038f), (1.339f, .055f, .049f, .012f));
            }
        }

        private static void GeuPioneerWinch(Forge b, Finish f)
        {
            Vector3 At(float x) => V(x, .435f, -1.086f);
            b.Tube(At(-.377f), At(.377f), .054f, .054f, Joint, 12, Steel);
            b.Tube(At(-.246f), At(.246f), .109f, .109f, Dark, 16);
            for (int i = -6; i <= 6; i++)
                b.Tube(At(.036f * i - .014f), At(.036f * i + .014f), .115f, .115f, Steel, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(At(s * .24f), At(s * .266f), .144f, .144f, f.Plate, 16, Warning);
                b.Loft(s * .321f, Joint, f.Plate, .37f, (-1.16f, .424f, .029f, .068f),
                    (-1.081f, .416f, .045f, .112f), (-.891f, .362f, .068f, .113f));
            }
        }
    }
}
