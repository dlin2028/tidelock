using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuDeputy(Design design, Spec d, Finish f)
        {
            Strider(design, d, d.Faction, f, d.Guns[0].Barrels);
            design.Width = .91f;
            design.Length = .94f;

            // Carry the recovery equipment on the rotating waist, clear of both working arms.
            var pack = new Forge();
            GeuDeputyWinch(pack, f);
            GeuDeputyDerrick(pack, f);
            var mount = V(.654f, 2.398f, -.149f);
            pack.Tube(mount - Vector3.up * .173f, mount, .161f, .129f, f.Plate, 12, Steel);
            pack.Post(mount.x, mount.z, 2.34f, 2.38f, .153f, Joint);
            GeuMount(design, d, f, 1, mount, .211f, .38f);

            pack.Hull(Chamfer, 0, .172f, .221f, .181f, 2.391f, 2.433f, Joint, f.Stripe);
            pack.Box(0, .172f, .124f, .039f, 2.432f, 2.439f, f.Badge);
            pack.Box(0, .172f, .039f, .114f, 2.432f, 2.44f, f.Badge);
            pack.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .219f;
                pack.Hull(Chamfer, x, .44f, .091f, .077f, 2.283f, 2.358f, Joint, f.Plate);
                pack.Box(x, .514f, .067f, .009f, 2.302f, 2.334f, Lamp);
                pack.Box(x, .525f, .006f, .005f, 2.298f, 2.337f, Steel);
                pack.Tube(V(s * .32f, 2.254f, .216f), V(s * .24f, 2.429f, .213f),
                    .018f, .018f, Warning, 6);
            }
            Articulate(design, pack, Vector3.zero, Motion.Torso);
        }

        private static void GeuDeputyWinch(Forge b, Finish f)
        {
            b.Loft(0, Joint, f.Plate, .32f, (-.905f, 1.63f, .497f, .041f),
                (-.747f, 1.643f, .759f, .089f), (-.444f, 1.711f, .697f, .106f),
                (-.303f, 1.757f, .363f, .077f));
            Vector3 Axle(float x) => V(x, 1.914f, -.749f);
            b.Tube(Axle(-.47f), Axle(.47f), .068f, .068f, Joint, 12, Steel);
            b.Tube(Axle(-.284f), Axle(.284f), .151f, .151f, Dark, 16);
            for (int i = -6; i <= 6; i++)
                b.Tube(Axle(i * .043f - .018f), Axle(i * .043f + .018f), .161f, .161f, Steel, 12);

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .362f;
                b.Tube(Axle(s * .276f), Axle(s * .309f), .19f, .19f, f.Plate, 16, Warning);
                b.Shell(x, Joint, f.Edge, .34f, (1.678f, -.664f, .067f, .211f),
                    (1.909f, -.715f, .057f, .166f), (2.011f, -.75f, .043f, .084f));
                b.Loft(s * .61f, f.Plate.Shade(.78f), f.Plate, .37f,
                    (-.858f, 1.856f, .118f, .146f), (-.702f, 1.913f, .16f, .22f),
                    (-.417f, 1.958f, .148f, .19f), (-.186f, 1.931f, .11f, .097f));
                b.Box(s * .61f, -.859f, .079f, .009f, 1.892f, 1.962f, Joint);
                b.Box(s * .61f, -.87f, .063f, .006f, 1.914f, 1.941f, Hot);
                StriderPiston(b, V(s * .747f, 1.732f, -.754f), V(s * .783f, 2.113f, -.178f), .037f);
            }
            GeuCase(b, f, .612f, -.604f, 2.107f, .14f, .193f, .117f);
        }

        private static void GeuDeputyDerrick(Forge b, Finish f)
        {
            const float x = -.646f;
            Vector3 hinge = V(x, 2.374f, -.519f);
            Vector3 head = V(x, 2.631f, .759f);
            b.Hull(Chamfer, x, -.535f, .143f, .174f, 2.087f, 2.384f, f.Plate, Steel);
            b.Tube(hinge - Vector3.right * .152f, hinge + Vector3.right * .152f,
                .103f, .103f, Joint, 12, f.Edge);
            b.Loft(x, Warning, Warning, .31f, (-.613f, 2.362f, .094f, .079f),
                (-.398f, 2.409f, .105f, .117f), (.19f, 2.537f, .094f, .098f),
                (.345f, 2.566f, .081f, .08f));
            b.Loft(x, Joint, Steel, .28f, (.317f, 2.558f, .089f, .087f),
                (.381f, 2.573f, .089f, .087f), (.395f, 2.574f, .062f, .06f),
                (.755f, 2.631f, .059f, .057f));
            b.Tube(head - Vector3.right * .101f, head + Vector3.right * .101f,
                .084f, .084f, Joint, 12, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                float rail = x + s * .108f;
                StriderPiston(b, V(rail, 2.202f, -.169f), V(rail, 2.513f, .246f), .036f);
                b.Tube(V(rail, 2.513f, .246f), V(x, 2.513f, .246f), .04f, .04f, Steel);
                b.Tube(head + V(s * .036f, 0, .069f), V(x + s * .036f, 2.297f, .828f),
                    .011f, .011f, Steel, 6);
            }

            // Captive lifting hook parked above the welding claw.
            b.Hull(Chamfer, x, .828f, .076f, .045f, 2.226f, 2.323f, Warning, Steel);
            b.Box(x, .828f, .078f, .046f, 2.258f, 2.282f, Joint);
            Vector3 Hook(float dx, float y) => V(x + dx, y, .828f);
            b.Tube(Hook(0, 2.24f), Hook(-.031f, 2.138f), .024f, .028f, Joint);
            b.Tube(Hook(-.031f, 2.138f), Hook(.038f, 2.111f), .028f, .024f, Joint);
            b.Tube(Hook(.038f, 2.111f), Hook(.072f, 2.174f), .024f, .01f, Steel);
        }
    }
}
