using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Dimensions are local to the host. Keep the insulator buried slightly in
        // its mounting plate, and taper the steel rod down to its flexible tip.
        static void RadioWhip(Forge b, Vector3 foot, float height, float rake = .14f)
        {
            Vector3 At(float t) => foot + V(0, t, -rake * t * t) * height;
            b.Tube(At(-.035f), At(.082f), height * .051f, height * .036f, Joint, 6);
            b.Tube(At(.08f), At(.135f), height * .032f, height * .025f, Steel, 6);
            b.Tube(At(.13f), At(.58f), height * .015f, height * .009f, Dark, 5);
            b.Tube(At(.575f), At(1), height * .009f, height * .004f, Joint, 5);
        }

        // A recessed thermal lens and smaller daylight optic share a sunshade.
        // Fit these on the stationary cheek of a pitching gun or a cab roof.
        static void SightHead(Forge b, Finish f, Vector3 foot, float h)
        {
            Vector3 At(float x, float y, float z) => foot + V(x, y, z) * h;
            b.Tube(At(0, -.08f, 0), At(0, .18f, 0), .34f * h, .27f * h, Joint, 8);
            b.Tube(At(0, .17f, 0), At(0, .54f, 0), .194f * h, .151f * h, Steel, 8);
            b.Hull(Chamfer, foot.x, foot.z, .54f * h, .36f * h, foot.y + .41f * h, foot.y + .94f * h, Joint, f.Plate);
            b.Box(foot.x, foot.z + .344f * h, .452f * h, .039f * h, foot.y + .47f * h, foot.y + .87f * h, Dark);
            b.Box(foot.x, foot.z + .063f * h, .514f * h, .42f * h, foot.y + .924f * h, foot.y + h, f.Plate);
            b.Tube(At(-.178f, .68f, .36f), At(-.178f, .68f, .431f), .199f * h, .168f * h, Steel, 10, Glass);
            b.Tube(At(.216f, .68f, .36f), At(.216f, .68f, .419f), .116f * h, .097f * h, Joint, 8, Warning);
        }

        // The trunnions turn with the turret and stay level during recoil.
        static void TurretInstruments(Forge cradle, Finish f, Vector3 left, Vector3 right, float height, bool aerial)
        {
            cradle.BeginCloseUp();
            SightHead(cradle, f, left, height);
            if (aerial) RadioWhip(cradle, right, 3.46f * height);
        }
    }
}
