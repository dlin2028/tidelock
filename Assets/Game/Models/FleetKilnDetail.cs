using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void KilnDetail(Forge body, Forge mount, Forge cradle, Forge barrel, Finish f, float length, float r)
        {
            KilnHeatExchanger(body, f);
            cradle.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                KilnGills(body, f, s);

                // The three raised ribs on each cheek drain into a capped return header.
                Vector3 Header(float z) => V(s * .396f, .216f, z);
                mount.Tube(Header(-.267f), Header(.135f), .046f, .038f, FieldBronze, 10, f.Carbon);
                mount.Tube(Header(-.283f), Header(-.235f), .052f, .055f, Joint, 8, Steel);
                mount.Tube(Header(.105f), Header(.148f), .05f, .042f, f.Edge, 10, Joint);
                for (int j = 0; j < 3; j++)
                {
                    float z = -.19f + j * .136f;
                    mount.Tube(Header(z - .021f), Header(z + .021f), .052f, .052f, f.Carbon, 8, BroodBronze);
                }
                mount.Tube(Header(-.16f), V(.231f * s, .091f, -.109f), .036f, .044f, f.Conduit, 8);

                // Two closed recuperators elevate with the carriage, clear of the moving jacket.
                Vector3 Ram(float t) => V(s * .082f, .064f, t * length);
                cradle.Tube(Ram(.015f), Ram(.074f), .039f, .039f, f.Carbon, 10, Steel);
                cradle.Tube(Ram(.072f), Ram(.14f), .025f, .025f, Piston, 8);
                cradle.Tube(Ram(.129f), Ram(.151f), .036f, .033f, BroodBronze, 8, Joint);
                cradle.Tube(Ram(.145f), V(s * .049f, .022f, .162f * length), .031f, .036f, f.Plate, 8);
            }

            // A hooded thermal sight, offset to the left of the swept breech.
            mount.Hull(Carapace, -.262f, -.064f, .089f, .131f, .461f, .564f, Joint, f.Plate);
            mount.Hull(Carapace, -.262f, -.082f, .078f, .113f, .557f, .601f, f.Plate, f.Edge);
            mount.Tube(V(-.262f, .567f, -.025f), V(-.262f, .567f, .079f), .048f, .056f, f.Carbon, 12, Steel);
            mount.Tube(V(-.262f, .567f, .077f), V(-.262f, .567f, .087f), .042f, .039f, FieldBronze, 12, Glass);

            KilnJacket(barrel, f, length, r);
        }

        static void KilnHeatExchanger(Forge b, Finish f)
        {
            // A low axial impeller between the two outboard heat reservoirs.
            Vector3 Hub(float y) => V(0, y, .383f);
            b.Tube(Hub(.546f), Hub(.629f), .212f, .191f, f.Carbon, 16, Joint);
            for (int i = 0; i < 16; i++)
            {
                Vector3 Radius(int step) => V(Mathf.Cos(step * Mathf.PI / 8), 0, Mathf.Sin(step * Mathf.PI / 8));
                Vector3 left = Radius(i), right = Radius(i + 1);
                Vector3 Rim(Vector3 radial, float radius, float y) => Hub(y) + radial * radius;
                b.Quad(Rim(left, .191f, .629f), Rim(right, .191f, .629f),
                    Rim(right, .18f, .653f), Rim(left, .18f, .653f), BroodBronze, left);
                b.Quad(Rim(left, .18f, .653f), Rim(right, .18f, .653f),
                    Rim(right, .16f, .653f), Rim(left, .16f, .653f), i % 4 == 0 ? f.Edge : Steel, Vector3.up);
                b.Quad(Rim(left, .16f, .653f), Rim(right, .16f, .653f),
                    Rim(right, .16f, .629f), Rim(left, .16f, .629f), f.Carbon, -left);
            }
            b.Tube(Hub(.628f), Hub(.669f), .069f, .048f, f.Plate, 10, FieldBronze);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * .2f;
                Vector3 Radial(float angle, float radius, float y) =>
                    Hub(y) + V(Mathf.Cos(a + angle) * radius, 0, Mathf.Sin(a + angle) * radius);
                var root = Radial(0, .059f, .639f);
                var tip = Radial(.214f, .154f, .646f);
                b.Quad(root, tip, Radial(.498f, .152f, .628f), Radial(.39f, .059f, .628f),
                    FieldBronze, Vector3.up);
                b.Quad(root, tip, Radial(.214f, .154f, .627f), Radial(0, .059f, .627f),
                    f.Carbon, V(Mathf.Sin(a), 0, -Mathf.Cos(a)));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 inlet = V(s * .138f, .586f, .491f);
                Vector3 bend = V(s * .269f, .612f, .613f);
                Vector3 seat = V(s * .408f, .665f, .631f);
                b.Tube(inlet, bend, .043f, .038f, f.Conduit, 8);
                b.Tube(bend, seat, .038f, .039f, f.Conduit, 8);
                b.Tube(Vector3.Lerp(inlet, bend, .83f), Vector3.Lerp(bend, seat, .19f),
                    .049f, .048f, BroodBronze, 8, Joint);
                b.Tube(Vector3.Lerp(bend, seat, .51f), seat, .059f, .066f, Joint, 8);
            }
        }

        static void KilnGills(Forge b, Finish f, int side)
        {
            // Staggered exhaust shutters overlap the outside of the track guards.
            Vector3 outward = Vector3.right * side;
            for (int i = 0; i < 4; i++)
            {
                float z = -.744f + .299f * i;
                float y = .563f - .027f * i;
                Vector3 At(float x, float dy, float dz) => V(side * x, y + dy, z + dz);
                var a = At(.689f, .048f, -.099f);
                var c = At(.689f, .048f, .157f);
                var lipA = At(.811f, .035f, -.13f);
                var lipB = At(.811f, .035f, .139f);
                var u = At(.841f, .004f, -.137f);
                var v = At(.841f, .004f, .134f);
                var p = At(.821f, -.132f, -.167f);
                var q = At(.821f, -.132f, .095f);
                b.Quad(a, lipA, lipB, c, f.Plate, Vector3.up);
                b.Quad(lipA, u, v, lipB, BroodBronze, outward);
                b.Face(a, lipA, u, f.Carbon, Vector3.back);
                b.Face(c, lipB, v, BroodBronze, Vector3.forward);
                b.Quad(u, p, q, v, Joint, outward);
                b.Quad(p, q, At(.739f, -.132f, .095f), At(.739f, -.132f, -.167f), f.Carbon, Vector3.down);
                b.Quad(a, u, p, At(.739f, -.132f, -.167f), f.Carbon, Vector3.back);
                b.Quad(c, v, q, At(.739f, -.132f, .095f), BroodBronze, Vector3.forward);
                for (int j = 0; j < 3; j++)
                {
                    float dz = .02f - j * .073f;
                    var crest = At(.863f, -.023f, dz + .043f);
                    var heel = At(.846f, -.108f, dz - .014f);
                    b.Face(crest, At(.834f, -.023f, dz + .022f), At(.834f, -.018f, dz + .087f), f.Edge, Vector3.up);
                    b.Face(heel, At(.82f, -.108f, dz - .037f), At(.819f, -.122f, dz + .031f), f.Carbon, Vector3.down);
                    b.Quad(crest, heel, At(.819f, -.122f, dz + .031f), At(.834f, -.018f, dz + .087f),
                        f.Plate, outward);
                    b.Quad(crest, heel, At(.82f, -.108f, dz - .037f), At(.834f, -.023f, dz + .022f),
                        f.Edge, outward);
                }
            }
        }

        static void KilnJacket(Forge b, Finish f, float length, float r)
        {
            // Two tension bands follow the decreasing radii of the six jacket sections.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 radial = V(s * .936f, -.352f, 0);
                Vector3 Boss(int i) => Vector3.forward * (length * (.281f + .084f * i))
                    + radial * (r * (2.32f - .146f * i));
                b.Tube(Boss(0), Boss(5), .014f, .011f, FieldBronze, 8);
                for (int i = 0; i < 6; i++)
                {
                    var anchor = Boss(i);
                    b.Tube(anchor - .033f * radial, anchor + .019f * radial,
                        .041f, .028f, f.Carbon, 6, f.Edge);
                }
            }

            // Slotted bronze vanes bridge the dark waist behind the muzzle lip.
            Vector3 At(float t) => Vector3.forward * (length * t);
            b.Tube(At(.823f), At(.842f), r * 1.28f, r * 1.33f, FieldBronze, 12, Joint);
            b.Tube(At(.882f), At(.899f), r * 1.96f, r * 2.021f, Steel, 14, Joint);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Vector3 outward = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                Vector3 half = V(-outward.y, outward.x, 0) * (r * .199f);
                Vector3 root = At(.89f) + outward * (r * 1.83f);
                Vector3 rear = At(.901f) + outward * (r * 2.195f);
                Vector3 fore = At(.944f) + outward * (r * 2.11f);
                Vector3 end = At(.958f) + outward * (r * 1.81f);
                b.Quad(root - half, rear - half, rear + half, root + half, BroodBronze, outward);
                b.Quad(rear - half, fore - half, fore + half, rear + half, f.Edge, outward);
                b.Quad(fore - half, end - half, end + half, fore + half, BroodBronze, outward);
                b.Quad(root - half, rear - half, fore - half, end - half, Joint, -half);
                b.Quad(root + half, rear + half, fore + half, end + half, Joint, half);
            }
        }
    }
}
