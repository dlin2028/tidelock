using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void CommanderOutfit(Spec d, Forge b, Finish f)
        {
            // Keep the central cooling grille open and the rotating scanner clear.
            // The Brigade's shoulder braces leave room for a shorter two-tube bank.
            int count = d.Faction == 1 ? 2 : 3;
            float span = (count - 1) * .032f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .264f;
                b.Hull(d.Faction == 3 ? Carapace : Chamfer, x, -.466f, span + .039f,
                    .116f, 1.845f, 2.019f, f.Plate, f.Edge, .06f);

                // Rear driving camera and work light under a shared rain shield.
                b.Box(x, -.584f, .061f, .012f, 1.884f, 1.966f, Joint);
                b.Box(x, -.597f, .067f, .032f, 1.965f, 1.981f, f.Plate);
                var camera = V(x + side * .023f, 1.925f, -.593f);
                b.Tube(camera, camera + Vector3.back * .021f, .032f, .026f, Steel, 8, Glass);
                b.Box(x - side * .032f, -.598f, .016f, .005f, 1.907f, 1.943f, Lamp);

                // Fan the smoke dischargers aft, with a retaining collar at each cap.
                for (int i = 0; i < count; i++)
                {
                    float offset = i * .064f - span;
                    var foot = V(x + side * offset, 2.001f, -.528f);
                    var axis = V(side * offset * 3f, .808f, -.589f).normalized;
                    var end = foot + axis * (d.Faction == 2 ? .206f : .169f);
                    b.Tube(foot, end, .03f, .027f, Joint, 8, Dark);
                    b.Tube(end - axis * .035f, end - axis * .012f, .031f, .031f,
                        d.Faction == 3 ? FieldBronze : Steel, 8);
                }
            }
        }

        static void WalkerOutfit(Spec d, Forge b, Finish f)
        {
            if (CentralRack(d))
            {
                // A stern hydrophone strip between the coolers leaves the bow rack free to depress.
                b.Loft(0, Joint, f.Plate, .42f,
                    (-.941f, 1.687f, .205f, .055f), (-.892f, 1.687f, .283f, .098f),
                    (-.721f, 1.687f, .324f, .103f));
                b.Box(0, -.939f, .212f, .011f, 1.631f, 1.743f, Dark);
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * .058f;
                    b.Tube(V(x, 1.687f, -.946f), V(x, 1.687f, -.964f), .027f, .024f, Steel, 8, f.Carbon);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * .177f;
                    b.Tube(V(x, 1.747f, -.846f), V(x, 1.799f, -.806f), .019f, .019f, Joint, 6);
                    b.Tube(V(x, 1.799f, -.806f), V(x, 1.792f, -.664f), .019f, .019f, Joint, 6);
                }
                return;
            }

            // Caldera's angled sonar faces sit below the chest vents, inside the arm sweep.
            for (int side = -1; side <= 1; side += 2)
            {
                var seat = V(side * .239f, 1.761f, .271f);
                var axis = V(side * .058f, -.021f, .179f);
                b.Tube(seat, seat + axis * .73f, .082f, .105f, f.Plate, 10);
                b.Tube(seat + axis * .72f, seat + axis, .106f, .094f, FieldBronze, 10, Joint);
                b.Tube(seat + axis, seat + axis * 1.074f, .077f, .067f, Steel, 10, f.Carbon);
                var elbow = V(side * .136f, 1.728f, .362f);
                b.Tube(seat + axis * .51f, elbow, .021f, .021f, Joint, 8);
                b.Tube(elbow, V(side * .092f, 1.793f, .293f), .021f, .021f, Joint, 8);
            }
        }

        static void BehemothOutfit(Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (f.Faction == 0)
                {
                    // A pair of floodlights on each end of the bridge aims down the launch ramp.
                    float x = side * .583f;
                    b.Box(x, -1.306f, .117f, .044f, 1.185f, 1.226f, Steel);
                    b.Box(x, -1.354f, .112f, .027f, 1.169f, 1.25f, f.Plate);
                    for (int lamp = -1; lamp <= 1; lamp += 2)
                    {
                        Vector3 back = V(x + lamp * .054f, 1.213f, -1.372f);
                        Vector3 aim = V(-side * .012f, -.036f, -.056f);
                        b.Tube(back, back + aim, .042f, .05f, Joint, 8, Steel);
                        b.Tube(back + aim * .99f, back + aim * 1.08f, .039f, .038f, Dark, 8, Lamp);
                    }
                    // Protected power feed up the rear face of the crane pier.
                    float feed = side * .82f;
                    b.Tube(V(feed, .756f, -1.252f), V(feed, 1.116f, -1.315f), .017f, .017f, Dark);
                    b.Tube(V(feed, 1.116f, -1.315f), V(x, 1.2f, -1.327f), .017f, .017f, Dark);
                    continue;
                }

                // Furnace Coil vents through guarded exhaust fans beneath the rear armor.
                float center = side * .231f;
                Vector3 At(float z) => V(center, .368f, z);
                b.Tube(At(-1.431f), At(-1.545f), .18f, .166f, f.Plate, 12, FieldBronze);
                b.Tube(At(-1.542f), At(-1.554f), .144f, .144f, Steel, 12, Dark);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    Vector3 radial = V(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    Vector3 tangent = V(-radial.y, radial.x, 0);
                    Vector3 root = At(-1.556f) + radial * .031f;
                    Vector3 tip = At(-1.559f) + radial * .121f + tangent * .033f;
                    b.Quad(root, root + tangent * .023f, tip + tangent * .033f,
                        tip - tangent * .034f, Steel, Vector3.back);
                }
                b.Tube(At(-1.552f), At(-1.573f), .048f, .037f, Joint, 8, FieldBronze);
                for (int bar = -2; bar <= 2; bar++)
                {
                    float y = bar * .055f;
                    float reach = Mathf.Sqrt(.155f * .155f - y * y);
                    Vector3 middle = At(-1.582f) + Vector3.up * y;
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Vector3 edge = middle + Vector3.right * (end * reach);
                        b.Tube(middle, edge, .007f, .007f, FieldBronze, 6);
                        b.Tube(edge, edge + Vector3.forward * .043f, .007f, .009f, FieldBronze, 6);
                    }
                }
            }
        }

        static void ArkOutfit(Spec d, Forge b, Finish f)
        {
            // Independent stern winches guide launches down either side of the doors.
            bool naval = d.Factory == Branch.Naval;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .443f;
                const float drum = -1.218f;
                const float fairlead = -1.366f;
                b.Hull(Chamfer, x, drum, .112f, .19f, .33f, .524f, Joint, f.Plate);
                b.Box(x, drum, .112f, .182f, .52f, .539f, Steel);
                b.Tube(V(x - .096f, .606f, drum), V(x + .096f, .606f, drum),
                    .041f, .041f, Dark, 12);
                for (int i = -3; i <= 3; i++)
                {
                    float at = x + i * .014f;
                    b.Tube(V(at - .006f, .606f, drum), V(at + .006f, .606f, drum),
                        .048f, .048f, naval ? f.Edge : Steel, 12);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    float cheek = x + end * .058f;
                    b.Tube(V(cheek - .007f, .606f, drum), V(cheek + .007f, .606f, drum),
                        .062f, .062f, Joint, 12, f.Stripe);
                    b.Box(x + end * .084f, drum, .014f, .047f, .535f, .624f, f.Plate);
                    b.Post(x + end * .053f, fairlead, .537f, .617f, .016f, Steel);
                    b.Post(x + end * .053f, fairlead, .616f, .626f, .019f, Warning);
                }
                b.Tube(V(x - .051f, .563f, fairlead), V(x + .051f, .563f, fairlead),
                    .017f, .017f, Joint, 8);
                Vector3 guide = V(x, .588f, fairlead);
                b.Tube(V(x, .562f, drum), guide, .009f, .009f, Dark, 6);
                b.Tube(guide, V(x, .529f, -1.431f), .009f, .009f, Dark, 6);
                b.Box(x, -1.42f, .03f, .019f, .489f, .538f, Warning);
                b.Box(x, -1.406f, .045f, .017f, .473f, .519f, Joint);
            }
        }

        static void SupergunOutfit(Forge b, Finish f)
        {
            // Hydraulic accumulators for the powered loaders. Copper Rain has
            // two feed circuits per bank. Meridian's shorter pods sit inside the cage.
            bool twin = f.Faction == 0;
            float deck = twin ? .568f : .471f;
            float mid = twin ? .393f : .256f;
            float span = twin ? .161f : .074f;
            float width = twin ? .121f : .083f;
            float axis = deck + (twin ? .084f : .092f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (twin ? .862f : .907f);
                b.Hull(Chamfer, x, mid, width, span + .052f, deck - .026f, deck + .024f, Joint, Steel);
                b.Box(x, mid - span - .018f, width * .95f, .023f, deck + .018f, axis + .018f, f.Plate);
                for (int i = 0; i < (twin ? 2 : 1); i++)
                {
                    float line = x + (twin ? .055f * (2 * i - 1) : 0);
                    float radius = twin ? .048f : .061f;
                    Vector3 start = V(line, axis, mid - span);
                    Vector3 end = V(line, axis, mid + span);
                    b.Tube(start, end, radius, radius, f.Edge, 12);
                    b.Tube(end, end + Vector3.forward * .032f, radius, .024f, Steel, 12, Joint);
                    for (int band = -1; band <= 1; band += 2)
                    {
                        float z = mid + band * span * .61f;
                        b.Box(line, z, radius, .014f, deck + .02f, axis, Joint);
                        b.Tube(V(line, axis, z - .012f), V(line, axis, z + .012f),
                            radius + .005f, radius + .005f, band < 0 ? f.Stripe : Joint, 12);
                    }
                    b.Post(line, start.z - .018f, axis + .016f, axis + .041f, .013f, Steel);
                    b.Post(line, start.z - .018f, axis + .04f, axis + .051f, .023f, Warning);
                }
            }
        }

        static void ReactorOutfit(Forge b, Finish f)
        {
            // Seat a coolant accumulator between each pair of Living Hearth flutes.
            for (int i = 0; i < 3; i++)
            {
                float yaw = 60 + i * 120;
                float angle = yaw * Mathf.Deg2Rad;
                Vector3 radial = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 tank = radial * .995f;
                Vector3 At(float y) => tank + Vector3.up * y;
                b.Hull(Chamfer, radial.x * .87f, radial.z * .87f, .184f, .286f,
                    -.052f, .178f, Joint, Steel, .085f, yaw);
                b.Tube(At(.164f), At(.295f), .115f, .145f, f.Carbon, 12);
                b.Tube(At(.295f), At(.905f), .145f, .145f, f.Plate, 12);
                b.Tube(At(.905f), At(.987f), .145f, .108f, f.Edge, 12);
                b.Tube(At(.987f), At(1.028f), .108f, .049f, Steel, 12);
                for (int j = 0; j < 2; j++)
                {
                    float y = .365f + .472f * j;
                    b.Tube(At(y), At(y + .042f), .154f, .154f, FieldBronze, 12);
                    b.Tube(At(y) + radial * .122f, At(y) + radial * .193f, .038f, .038f, Joint, 8);
                }
                // Sight glass on the outer face and a flanged return to the fixed collar.
                Vector3 offset = radial * .175f;
                b.Tube(At(.365f) + offset, At(.837f) + offset, .023f, .023f, FieldGlass, 8);
                b.Tube(At(1.012f), At(1.182f), .041f, .041f, Steel, 8);
                b.Tube(At(1.059f), At(1.104f), .073f, .073f, f.Stripe, 10);
                Vector3 bend = radial * .882f + Vector3.up * 1.295f;
                b.Tube(At(1.166f), bend, .044f, .044f, Steel, 8);
                b.Tube(bend, radial * .368f + Vector3.up * 1.398f, .044f, .044f, Steel, 8);
            }
        }
    }
}
