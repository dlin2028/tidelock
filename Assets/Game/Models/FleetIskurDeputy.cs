using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurDeputy(Design design, Spec d, Finish f)
        {
            Strider(design, d, d.Faction, f, d.Guns[0].Barrels);
            design.Width = 1.29f;
            design.Length = .98f;

            var yoke = new Forge();
            IskurCover(yoke, f, 0, -.523f, .248f, .179f, 1.58f, 2.061f);
            for (int row = 0; row < 5; row++)
            {
                float y = 1.714f + .057f * row;
                yoke.Box(0, -.696f, .162f, .019f, y, y + .031f, f.Edge);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                Vector3 hub = At(.946f, 2.34f, -.633f);
                Vector3 bearing = hub - Vector3.up * .144f;
                Vector3 root = At(.192f, 1.904f, -.577f);
                IskurFork(yoke, f, At(.687f, 2.147f, .039f), bearing, root, .127f);
                StriderPiston(yoke, At(.183f, 1.705f, -.584f), bearing, .047f);
                IskurSpar(yoke, f, At(.419f, 2.137f, -.498f), hub, .089f, .054f, .056f);
                yoke.Tube(root, At(.468f, 1.922f, -.745f), .036f, .037f, f.Conduit);
                yoke.Tube(At(.468f, 1.922f, -.745f), bearing, .037f, .036f, f.Conduit);

                yoke.Hull(Circle6, hub.x, hub.z, .223f, .223f, 2.103f, 2.227f, Joint, f.Edge, .067f, 30);
                yoke.Hull(Circle6, hub.x, hub.z, .336f, .336f, 2.206f, 2.316f, f.Plate, f.Edge, .077f, 30);
                yoke.Tube(hub - Vector3.up * .03f, hub, .267f, .251f, f.Badge, 18, IskurFilter);
                IskurDeputyIris(design, f, hub, s);
            }
            Articulate(design, yoke, Vector3.zero, Motion.Torso);
        }

        private void IskurDeputyIris(Design design, Finish f, Vector3 hub, int side)
        {
            var iris = new Forge();
            iris.Tube(V(0, -.036f, 0), V(0, .064f, 0), .143f, .132f, Steel, 12, f.Carbon);
            iris.Tube(V(0, .06f, 0), V(0, .11f, 0), .111f, .089f, f.Conduit, 12, f.Core);
            iris.Tube(V(0, .108f, 0), V(0, .122f, 0), .058f, .041f, Glass, 12, Lamp);
            for (int blade = 0; blade < 3; blade++)
            {
                Quaternion turn = Quaternion.Euler(0, blade * 120, 0);
                Vector3 At(float x, float y, float z) => turn * V(side * x, y, z);
                Vector3 wrist = At(.047f, .069f, .213f);
                IskurSpar(iris, f, At(-.084f, .029f, .09f), wrist, .069f, .058f, .036f);
                IskurSpar(iris, f, wrist, At(.251f, .117f, .093f), .065f, .032f, .034f);
                iris.Tube(wrist - Vector3.up * .047f, wrist + Vector3.up * .044f,
                    .045f, .039f, f.Edge, 8, f.Core);
            }
            Articulate(design, iris, hub, Motion.Beacon, side);
        }
    }
}
