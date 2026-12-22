using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void FieldGunCheeks(Forge b, Finish f, bool kiln)
        {
            if (f.Faction == 1)
            {
                // An offset blast plate shelters the sight on the port side.
                b.Shell(-.257f, f.Plate, f.Edge, .21f,
                    (.067f, .231f, .074f, .047f), (.219f, .196f, .131f, .049f),
                    (.479f, .141f, .126f, .042f), (.548f, .129f, .054f, .037f));
                b.Tube(V(-.369f, .208f, .191f), V(-.228f, .199f, -.111f), .028f, .017f, Steel, 8);
                b.Tube(V(.234f, .339f, .033f), V(.317f, .339f, .033f), .114f, .089f, Joint, 8, f.Edge);
                return;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cheek = V(.214f * s, .338f, .032f);
                if (f.Faction == 0)
                {
                    Vector3 foot = V(.251f * s, .067f, .144f);
                    b.Tube(foot, cheek, .034f, .024f, Piston, 10);
                    b.Tube(foot, Vector3.Lerp(foot, cheek, .64f), .048f, .042f, f.Plate, 10, Steel);
                    b.Loft(.182f * s, Joint, f.Plate, .25f,
                        (-.328f, .194f, .036f, .052f), (-.281f, .197f, .068f, .076f),
                        (-.141f, .186f, .063f, .072f));
                }
                else if (kiln)
                {
                    b.Loft(.267f * s, f.Carbon, f.Plate, .85f,
                        (-.413f, .289f, .042f, .062f), (-.262f, .309f, .146f, .217f),
                        (-.057f, .303f, .166f, .227f), (.147f, .253f, .124f, .16f),
                        (.216f, .174f, .054f, .072f));
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -.27f + .136f * i;
                        b.Rib(V(.217f * s, .472f, z), V(.513f * s, .533f, z), V(.393f * s, .224f, z + .08f),
                            .067f, .051f, f, f.Stripe, Vector3.right * s, .41f);
                    }
                }
                else
                {
                    b.Rib(V(.17f * s, .112f, -.179f), V(.391f * s, .372f, -.138f), cheek,
                        .083f, .067f, f, f.Stripe, Vector3.right * s, .62f);
                    b.Tube(cheek, cheek + Vector3.right * (.058f * s), .093f, .063f, BroodBronze, 12, f.Conduit);
                }
            }
        }

        static void BarrowTube(Forge b, Finish f, float length, float r)
        {
            Vector3 At(float t) => V(0, 0, t * length);
            b.Tube(At(.265f), At(.353f), r * 1.24f, r * 1.13f, f.Plate, 16, Joint, structural: true);
            b.Tube(At(.345f), At(.364f), r * 1.18f, r * 1.12f, Steel, 16, Joint, structural: true);
            b.Tube(At(.361f), At(.929f), r, r * .78f, f.Plate, 16);
            b.Tube(At(.699f), At(.716f), r * .96f, r * .96f, f.Carbon, 16, Steel);
            FieldMuzzleBrake(b, f, At(1), r);
        }

        static void ShrapnelKiteTube(Forge b, Finish f, float length, float r)
        {
            Vector3 At(float t) => V(0, 0, t * length);
            b.Tube(At(.265f), At(.922f), r * 1.06f, r * .74f, Steel, 12);
            // The two longitudinal strips join five stamped ribs into a vented jacket.
            for (int i = 0; i < 5; i++)
            {
                float t = .266f + .077f * i;
                b.Tube(At(t), At(t + .029f), 1.77f * r, 1.77f * r, i % 4 == 0 ? f.Edge : f.Plate, 8, Joint);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * 1.49f * r;
                b.Box(0, .432f * length, .86f * r, .162f * length, y - r * .29f, y + r * .29f, f.Plate);
            }
            // A deep lower lip gives the brake a single raked side opening.
            b.Tube(At(.857f), At(.901f), r * .88f, r * 1.25f, Joint, 8, f.Edge);
            b.Loft(0, Steel, f.Plate, .26f, (.886f * length, r, r, r * .29f),
                (.922f * length, r * 1.44f, r * 1.17f, r * .32f),
                (.984f * length, r * 1.01f, r, r * .31f));
            b.Loft(0, f.Carbon, f.Edge, .24f, (.886f * length, -r, r, r * .37f),
                (.953f * length, -r * 1.59f, r * 1.21f, r * .41f),
                (.997f * length, -r, r, r * .32f));
            b.Tube(At(.972f), At(.988f), r * 1.39f, r * 1.29f, f.Plate, 8, Steel, structural: true);
            MuzzleCrown(b, At(1), r * 1.29f, r * .76f, length * .012f, f.Plate, Steel, 12);
        }

        static void SporeSeederTube(Forge b, Finish f, float length, float r)
        {
            Vector3 At(float t) => V(0, 0, t * length);
            b.Tube(At(.266f), At(.952f), r * 1.23f, r * .52f, f.Plate, 16);
            b.Tube(At(.26f), At(.36f), r * 1.49f, r * 1.18f, BroodBronze, 12);
            // Long swept vanes over a narrow, continuous bore.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(At(.551f) + V(s * r * .69f, 0, 0), At(.367f) + V(s * r * 2.3f, r * 2.68f, 0),
                    At(.162f) + V(s * r * 3, r * 2.44f, 0), r * .61f, r * .85f, f, f.Stripe);
                b.Rib(At(.896f) + Vector3.right * (s * r * .45f), At(.847f) + V(s * r, -.8f * r, 0),
                    At(.758f) + V(s * r * 1.27f, -1.53f * r, 0), .42f * r, .51f * r, f, f.Edge);
            }
            b.Tube(At(.881f), At(.987f), r * .89f, r * .538f, f.Carbon, 12, structural: true);
            MuzzleCrown(b, At(1), r * .658f, r * .51f, length * .013f, BroodBronze, f.Edge, 12);
        }

        static void CloudKilnTube(Forge b, Finish f, float length, float r)
        {
            Vector3 At(float t) => V(0, 0, t * length);
            b.Tube(At(.261f), At(.934f), r * 1.29f, r * 1.01f, f.Conduit, 16);
            for (int i = 0; i < 6; i++)
            {
                float t = .262f + .084f * i;
                float width = r * (2.32f - .146f * i);
                b.Tube(At(t), At(t + .019f), width * .855f, width, BroodBronze, 12, Joint);
                b.Tube(At(t + .018f), At(t + .061f), width, width * .744f, f.Plate, 12, f.Carbon);
            }
            b.Rib(At(.289f) + Vector3.up * (r * 1.7f), At(.411f) + Vector3.up * (r * 5.44f),
                At(.741f) + Vector3.up * r, r * .91f, r * .655f, f, f.Stripe, blunt: .67f);
            b.Tube(At(.829f), At(.899f), r * 1.13f, r * 1.86f, f.Plate, 12);
            b.Tube(At(.892f), At(.954f), r * 1.91f, r * 1.94f, f.Carbon, 12, Joint);
            b.Tube(At(.946f), At(.98f), r * 1.98f, r * 1.443f, BroodBronze, 12, Steel);
            MuzzleCrown(b, At(1), r * 1.443f, r * 1.02f, length * .02f, BroodBronze, f.Edge);
        }
    }
}
