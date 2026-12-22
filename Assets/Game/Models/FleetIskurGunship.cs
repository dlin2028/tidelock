using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void IskurGunship(Design design, Spec d, Finish f)
        {
            design.Profile = IskurLiftProfile;
            design.Width = 1.44f;
            design.Length = 1.21f;
            Forge b = design.Hull;
            b.Loft(0, f.Edge, f.Plate, .61f,
                (-1.142f, .026f, .051f, .042f), (-.711f, .014f, .178f, .144f),
                (-.356f, 0, .317f, .211f), (.19f, 0, .298f, .211f),
                (.522f, -.009f, .259f, .176f), (.748f, -.026f, .19f, .153f),
                (.986f, -.047f, .106f, .086f), (1.075f, -.054f, .082f, .059f));
            FlightCabin(b, d.Role, d.Tier, .298f, .211f, 1.075f, f);
            IskurOptics(b, f, V(0, -.059f, 1.05f), V(0, -.6f, .8f), .059f);
            IskurHatch(b, f, 0, .173f, .211f, .055f);

            // A stepped prism occupies the center of the four lift ducts.
            const float prism = -.152f;
            b.Hull(Circle6, 0, prism, .239f, .207f, .17f, .233f, f.Badge, f.Carbon);
            b.Hull(Circle6, 0, prism, .185f, .154f, .23f, .253f, f.Conduit, f.Plate);
            b.Hull(Circle6, 0, prism, .141f, .117f, .252f, .297f, Glass, f.Core, .38f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                Airfoil(b, At(.153f, .031f, .086f), At(.45f, .023f, -.309f),
                    At(.45f, .023f, -.83f), At(.113f, .017f, -.774f), .099f, .045f, f, false);
                IskurNacelle(b, f, s * .367f, .027f, -1.137f, -.221f, .126f);
                FlightFin(b, s, .367f, .103f, -.837f, .325f, d.Faction, f);
                IskurSpar(b, f, At(.159f, .203f, prism), At(.354f, .128f, -.52f),
                    .077f, .044f, .037f);

                IskurDuct(design, f, At(1, .052f, -.216f), .44f, At(.18f, .044f, .161f), true);
                IskurDuct(design, f, At(.615f, .034f, .555f), .278f, At(.194f, .039f, .339f));
                IskurSpar(b, f, At(.364f, .054f, -.747f), At(.772f, .061f, -.502f),
                    .133f, .068f, .059f);
                IskurSpar(b, f, At(.778f, .059f, .391f), At(1.149f, .086f, .107f),
                    .092f, .116f, .055f);
                IskurSpar(b, f, At(.154f, .047f, .739f), At(.42f, .062f, .702f),
                    .11f, .059f, .044f);
                IskurOptics(b, f, At(.419f, .059f, .708f), At(.11f, -.42f, .9f), .039f);
                IskurFork(b, f, At(1.336f, .099f, -.019f), At(1.419f, .282f, -.634f),
                    At(1.302f, .109f, -.449f), .078f, Vector3.right * s);
            }
            IskurGunshipLaser(design, f);
        }

        private void IskurGunshipLaser(Design design, Finish f)
        {
            Vector3 root = V(0, -.197f, .637f);
            Vector3 hinge = V(0, -.18f, 0);
            design.Hull.Hull(Circle12, 0, root.z, .199f, .166f, root.y, -.123f, f.Edge, f.Plate);
            var yoke = new Forge();
            yoke.Hull(Circle12, 0, 0, .181f, .181f, -.043f, .006f, Joint, Steel);
            yoke.Tube(hinge - Vector3.right * .178f, hinge + Vector3.right * .178f, .044f, .044f, Steel, 12);
            var laser = new Forge();
            laser.Loft(0, f.Carbon, f.Plate, .49f,
                (-.087f, 0, .072f, .067f), (.027f, 0, .131f, .095f),
                (.216f, 0, .119f, .084f), (.322f, 0, .073f, .06f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Vector3.right * s;
                Vector3 pin = hinge + side * .171f;
                IskurFork(yoke, f, V(.135f * s, -.023f, -.082f), pin,
                    V(.135f * s, -.029f, .087f), .073f, side);
                yoke.Tube(pin - side * .022f, pin + side * .048f, .068f, .051f, f.Edge, 12, f.Stripe);
                IskurSpar(laser, f, V(.083f * s, 0, .181f), V(.079f * s, 0, .762f),
                    .049f, .027f, .067f);
            }
            Articulate(design, yoke, root, Motion.Traverse);

            Vector3 Axis(float z) => Vector3.forward * z;
            laser.Tube(Axis(.29f), Axis(.739f), .054f, .043f, Glass, 12);
            for (int ring = 0; ring < 3; ring++)
            {
                float z = .347f + ring * .125f;
                laser.Tube(Axis(z), Axis(z + .043f), .067f, .067f, Steel, 12, Joint);
                laser.Tube(Axis(z + .01f), Axis(z + .026f), .069f, .069f, f.Conduit, 12);
            }
            Vector3 tip = Axis(.842f);
            EmitterCollar(laser, tip, .147f, .101f, .085f, f.Plate, f.Core);
            Articulate(design, laser, root + hinge, Motion.Gun, axis: hinge, tip: tip);
        }
    }
}
