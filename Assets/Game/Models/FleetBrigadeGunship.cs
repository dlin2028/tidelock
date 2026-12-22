using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeGunship(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            const float beam = .285f, height = .151f, nose = 1.104f, tail = 1.214f;
            const float fanX = .945f, fanZ = -.23f, fanRadius = .487f;
            design.Profile = V(.946f, .96f, 1.092f);
            design.Width = fanX + fanRadius;
            design.Length = (nose + tail) * .5f;

            b.Loft(0, f.Carbon, f.Plate, .43f,
                (-.986f, .031f, .088f, .039f), (-.704f, .019f, .211f, .105f),
                (-.355f, 0, beam, height), (.393f, 0, beam, height),
                (.815f, -.014f, .175f, .098f), (nose, -.036f, .075f, .047f));
            AirData(b, f, beam, height, nose, false);
            FlightCabin(b, d.Role, d.Tier, Mathf.Min(beam, .167f / d.Radius), height, nose, f);
            b.Chevrons(0, .353f, height + .003f, .066f, f.Badge, d.Tier);
            b.Hull(Chamfer, 0, .565f, .138f, .197f, -.185f, -.068f, f.Plate, Joint);
            BrigadeRack(design, d, 0, V(0, -.339f, .565f), .078f, f, -.184f);

            // The rear spars brace the ducts against the twin engine nacelles.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                LiftFan(design, side * fanX, fanZ, fanRadius, d.Faction, f);
                Airfoil(b, At(.146f, .025f, -.373f), At(.812f, .027f, -.587f),
                    At(.812f, .027f, -.698f), At(.146f, .025f, -.846f), .081f, .04f, f, false);
                FlightPod(b, side * .319f, .021f, -tail, .127f, 1.389f, d.Faction, f);
                BrigadeCooler(b, f, side, V(.147f, .155f, .436f), V(.177f, .186f, -.682f), .095f);
                Airfoil(b, At(.308f, .091f, -.623f), At(.584f, .296f, -1.071f),
                    At(.584f, .296f, -1.207f), At(.308f, .091f, -.984f), .032f, .011f, f, true);

                // Each forward arm hooks inward over its own three-tube launcher.
                Airfoil(b, At(.158f, .013f, .527f), At(.814f, .026f, .737f),
                    At(.814f, .026f, .165f), At(.158f, .013f, -.262f), .093f, .059f, f, true);
                DriveBlade(b, f, side,
                    (.148f, .897f, .101f, .103f, .147f),
                    (.306f, .847f, .152f, .158f, .218f),
                    (.683f, .797f, .166f, .172f, .246f),
                    (.866f, .724f, .133f, .136f, .191f),
                    (1.059f, .558f, .046f, .039f, .064f));
                float x = side * .797f;
                b.Hull(Chamfer, x, .718f, .156f, .142f, -.114f, .025f, Joint, f.Plate);
                BrigadeRack(design, d, side < 0 ? 1 : 2, V(x, -.239f, .718f), .061f, f, -.113f);
            }

            b.BeginCloseUp();
            b.Panel(0, -.194f, .071f, .137f, height + .006f, f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 lens = V(side * .558f, .013f, 1.059f);
                b.Tube(lens, lens + Vector3.forward * .018f, .026f, .021f, Steel, 8, f.Core);
                float rim = side * (fanX + fanRadius * .923f);
                b.Hull(Chamfer, rim, fanZ, .037f, .114f, .066f, .139f, f.Carbon, f.Edge);
                b.Box(rim, fanZ + .064f, .021f, .018f, .138f, .146f, f.Core);
                b.Box(rim, fanZ - .046f, .021f, .033f, .138f, .146f, f.Badge);
            }
        }
    }
}
