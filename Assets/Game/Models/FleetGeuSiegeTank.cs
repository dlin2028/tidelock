using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuSiegeTank(Design design, Spec d, Finish f)
        {
            design.Profile = V(.874f, .786f, 1.043f);
            design.Width = .96f;
            design.Length = 1.32f;
            const float axle = .7f;
            GeuBogies(design, f, axle, .565f, -.69f, .69f);

            Forge b = design.Hull;
            b.Loft(0, Dark, Joint, .32f, (-1.21f, .282f, .452f, .08f),
                (-.969f, .229f, .54f, .138f), (.84f, .229f, .54f, .138f),
                (1.16f, .302f, .476f, .06f));
            b.Shell(0, f.Plate.Shade(.76f), f.Plate, .36f,
                (.223f, -.035f, .509f, 1.11f), (.34f, -.038f, .635f, 1.196f),
                (.409f, -.038f, .64f, 1.19f), (.525f, -.175f, .555f, .95f));
            b.Hull(Chamfer, 0, -.979f, .443f, .249f, .462f, .537f, Joint, f.Plate);
            GroundVent(design, V(0, .49f, -1.004f), .147f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * axle;
                // The front track guards project past the recessed glacis.
                b.Loft(x, f.Plate.Shade(.79f), f.Plate, .33f,
                    (.095f, .371f, .126f, .058f), (.29f, .429f, .223f, .113f),
                    (.87f, .428f, .25f, .114f), (1.154f, .409f, .26f, .133f),
                    (1.32f, .336f, .174f, .062f));
                b.Box(x, .912f, .187f, .065f, .531f, .546f, f.Stripe, structural: true);
                b.Box(x, 1.015f, .187f, .014f, .531f, .547f, f.Badge);
                GeuLightGuard(b, f, x, 1.263f, .413f);

                b.Loft(x, Joint, f.Plate, .32f, (-1.27f, .358f, .169f, .061f),
                    (-1.114f, .427f, .226f, .109f), (-.39f, .427f, .226f, .109f),
                    (-.125f, .372f, .121f, .039f));
                b.Panel(x, -.778f, .142f, .272f, .541f, f);
                b.Panel(s * .282f, -1.013f, .097f, .146f, .543f, f);
                b.Tube(V(x, .398f, -1.155f), V(x, .422f, -1.31f), .094f, .071f, Steel, 12, Dark);

                // Separate skirt plates leave the suspension between the two bogies exposed.
                for (int end = -1; end <= 1; end += 2)
                for (int i = 0; i < 3; i++)
                {
                    float z = end * (.365f + i * .331f);
                    b.Shell(s * .892f, f.Plate.Shade(.79f), f.Plate, .31f,
                        (.185f, z, .037f, .126f), (.328f, z, .066f, .156f),
                        (.426f, z, .057f, .156f), (.464f, z, .032f, .124f));
                    b.Tube(V(s * .945f, .404f, z - .072f), V(s * .945f, .404f, z + .072f),
                        .015f, .015f, Joint, 8, Steel);
                }
                b.Hull(Chamfer, s * .344f, .917f, .186f, .249f, .297f, .482f,
                    f.Plate.Shade(.82f), f.Plate, .24f, -s * 12);
                b.Box(s * .309f, 1.139f, .05f, .077f, .269f, .353f, Joint);
                b.Tube(V(s * .227f, .309f, 1.197f), V(s * .391f, .309f, 1.197f),
                    .025f, .025f, Steel, 8);
            }

            Vector3 root = V(0, .586f, -.12f);
            b.Tube(root - Vector3.up * .094f, root, .55f, .529f, Joint, 20, Steel);
            GeuSiegeTankTurret(design, f, root);

            b.BeginCloseUp();
            float cab = GeuCabHeight(design, d);
            b.Hull(Circle12, -.212f, .604f, .139f, .107f, .502f, .546f, Joint, f.Plate);
            for (int pane = -1; pane <= 1; pane++)
            {
                float x = -.212f + .057f * pane;
                b.Box(x, .665f, .026f, .023f, .541f, .547f + cab * .33f, Joint, pane * 13);
                b.Box(x, .688f, .021f, .005f, .548f, .543f + cab * .33f, Glass, pane * 13);
            }
        }

        private void GeuSiegeTankTurret(Design design, Finish f, Vector3 root)
        {
            var turret = new Forge();
            Vector3 hinge = V(0, .292f, .316f);
            turret.Hull(Circle12, 0, 0, .512f, .512f, -.009f, .102f, Steel, Joint);
            GeuFoldedDeck(turret, f, 0, .053f, .218f, .362f, .561f,
                -.67f, .232f, .465f, -.59f, -.074f);
            turret.Hull(Chamfer, 0, -.63f, .401f, .157f, .117f, .342f, Joint, f.Plate);
            turret.Panel(0, -.65f, .258f, .076f, .352f, f);
            turret.Hull(Circle12, -.286f, -.337f, .14f, .14f, .352f, .408f, Joint, f.Plate);
            turret.Tube(hinge - Vector3.right * .618f, hinge + Vector3.right * .618f,
                .096f, .096f, Joint, 14);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .432f * s;
                turret.Loft(x, f.Plate.Shade(.79f), f.Plate, .34f,
                    (-.572f, .206f, .084f, .092f), (-.248f, .237f, .177f, .14f),
                    (.042f, .256f, .238f, .188f), (.317f, .256f, .216f, .188f),
                    (.594f, .224f, .145f, .091f));
                turret.Box(x, .145f, .156f, .054f, .431f, .449f, f.Stripe, structural: true);
                turret.Box(x, .236f, .156f, .012f, .432f, .449f, f.Badge);
                Vector3 pin = Vector3.right * s;
                turret.Tube(hinge + pin * .582f, hinge + pin * .69f, .149f, .115f, f.Plate, 14, Joint);
                turret.Tube(hinge + pin * .687f, hinge + pin * .707f, .078f, .062f, Steel, 12, f.Edge);
            }
            turret.BeginCloseUp();
            SightHead(turret, f, V(.29f, .359f, -.334f), .158f);
            RadioWhip(turret, V(-.409f, .34f, -.501f), .452f);
            turret.Chevrons(0, -.261f, .364f, .103f, f.Badge);
            Articulate(design, turret, root, Motion.Traverse);

            var housing = new Forge();
            var barrel = new Forge();
            Vector3 At(float z) => Vector3.forward * z;
            housing.Loft(0, Joint, f.Plate, .37f, (-.245f, 0, .191f, .139f),
                (.122f, 0, .218f, .189f), (.353f, 0, .193f, .159f), (.481f, 0, .138f, .139f));
            housing.Tube(At(.463f), At(.569f), .15f, .143f, Steel, 16, Joint);
            // The two rods move with the gun and slide into the fixed recoil cylinders.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .177f;
                housing.Tube(V(x, 0, .141f), V(x, 0, .604f), .069f, .054f, f.Plate, 12, Steel);
                barrel.Tube(V(x, 0, .49f), V(x, 0, .898f), .032f, .032f, Piston, 10);
                barrel.Tube(V(x, 0, .896f), V(x * .6f, 0, .896f), .058f, .058f, Joint, 10, Steel);
            }
            barrel.Tube(At(.356f), At(.949f), .119f, .117f, Piston, 16);
            barrel.Tube(At(.836f), At(.963f), .151f, .149f, f.Plate, 16, Steel);
            barrel.Tube(At(.945f), At(1.737f), .125f, .098f, Steel, 16);
            barrel.Tube(At(1.147f), At(1.233f), .126f, .124f, f.Stripe, 16);
            Vector3 muzzle = At(2.29f);
            FieldMuzzleBrake(barrel, f, muzzle, .115f);
            Articulate(design, housing, root + hinge, Motion.Housing, axis: hinge);
            Articulate(design, barrel, root + hinge, Motion.Gun, axis: hinge, tip: muzzle);
        }
    }
}
