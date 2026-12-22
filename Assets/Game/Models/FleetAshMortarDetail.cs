using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void AshMortarDetail(Forge bed, Forge mount, Forge cradle, Forge barrel, Finish f)
        {
            AshMuzzleBell(barrel, f);
            barrel.BeginCloseUp();
            AshReturnFittings(barrel, f);
            AshAnchorJackets(bed, f);

            // The two optical heads at the tips of the horns turn with the carriage.
            cradle.BeginCloseUp();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = V(.371f * s, .876f, -.163f);
                Vector3 axis = V(-s * .03f, .19f, .98f);
                mount.Tube(eye - axis * .041f, eye + axis * .063f, .048f, .063f, f.Plate, 10, Joint);
                mount.Tube(eye + axis * .059f, eye + axis * .078f, .052f, .043f, BroodBronze, 10, BroodVein);
                mount.Tube(eye + axis * .074f, eye + axis * .088f, .037f, .032f, Joint, 10, Glass);

                // Flexible lines run over the counterweights into the recuperator, clear of the rammer.
                Vector3 seat = V(.154f * s, .223f, -.393f);
                Vector3 elbow = V(.113f * s, .274f, -.329f);
                Vector3 inlet = V(.049f * s, .192f, -.24f);
                cradle.Tube(seat, elbow, .026f, .019f, BroodTeal, 8);
                cradle.Tube(elbow, inlet, .019f, .025f, BroodTeal, 8);
                cradle.Tube(seat, Vector3.Lerp(seat, elbow, .45f), .039f, .033f, FieldBronze, 8, f.Edge);
                cradle.Tube(inlet, Vector3.Lerp(inlet, elbow, .36f), .033f, .032f, FieldBronze, 8, Steel);
                Vector3 lockPin = V(.154f * s, .071f, -.496f);
                cradle.Tube(lockPin + Vector3.forward * .014f, lockPin - Vector3.forward * .01f,
                    .045f, .038f, Steel, 8, Joint);
                cradle.Tube(lockPin, lockPin - Vector3.forward * .017f, .024f, .022f, BroodBronze, 6);
            }
        }

        static void AshMuzzleBell(Forge b, Finish f)
        {
            // Keep the opening and bevel in the distant mesh. The cap is set back inside the bell.
            b.Tube(V(0, 0, 2.583f), V(0, 0, 2.827f), .081f, .153f, f.Plate, 16, Joint);
            b.Tube(V(0, 0, 2.812f), V(0, 0, 2.835f), .113f, .113f, Joint, 16, Dark);
            const int facets = 16;
            Vector3 Ray(int index)
            {
                float angle = index * (2 * Mathf.PI / facets);
                return V(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            }
            for (int i = 0; i < facets; i++)
            {
                Vector3 a = Ray(i), c = Ray(i + 1), radial = (a + c).normalized;
                void Strip(float z0, float r0, float z1, float r1, Alloy material, Vector3 facing)
                {
                    Vector3 p = Vector3.forward * z0, q = Vector3.forward * z1;
                    b.Quad(p + a * r0, p + c * r0, q + c * r1, q + a * r1, material, facing);
                }
                Strip(2.799f, .141f, 2.838f, .169f, BroodBronze, radial);
                Strip(2.838f, .169f, 2.899f, .169f, i % 4 == 0 ? Joint : BroodBronze, radial);
                Strip(2.899f, .169f, 2.92f, .155f, f.Edge, radial);
                Strip(2.92f, .155f, 2.92f, .127f, i % 4 == 0 ? Joint : FieldBronze, Vector3.forward);
                Strip(2.92f, .127f, 2.903f, .113f, FieldBronze, -radial);
                Strip(2.903f, .113f, 2.833f, .113f, i % 2 == 0 ? f.Carbon : Joint, -radial);
            }
        }

        static void AshReturnFittings(Forge b, Finish f)
        {
            // Follow the six spans of each curved return with an inset coolant line and two ferrules.
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f;
                Vector3 ray = V(Mathf.Sin(a), Mathf.Cos(a), 0);
                Vector3 Span(int k, bool outer = false)
                {
                    float t = k / 6f, u = 1 - t;
                    float radius = u * u * .087f + 2 * u * t * .393f + t * t * .068f;
                    float z = u * u * 1.025f + 2 * u * t * 1.308f + t * t * 2.513f;
                    if (outer) radius += .045f * ((.72f + 2.18f * t) * u * (1 - .48f * t) + .36f * t * t);
                    return Vector3.forward * z + ray * radius;
                }
                for (int k = 0; k < 6; k++)
                    b.Tube(Span(k, true), Span(k + 1, true), .014f, .012f, BroodVein, 6);
                for (int k = 2; k <= 4; k += 2)
                {
                    Vector3 center = Span(k);
                    Vector3 tangent = (Span(k + 1) - Span(k - 1)).normalized;
                    float r = k == 2 ? .061f : .05f;
                    b.Tube(center - tangent * .034f, center + tangent * .034f, r, r * .97f, Joint, 8, FieldBronze);
                    b.Tube(center - tangent * .014f, center + tangent * .014f, r + .004f, r + .004f, f.Edge, 8);
                }
                b.Tube(ray * .087f + Vector3.forward * 2.623f, ray * .143f + Vector3.forward * 2.813f,
                    .016f, .027f, FieldBronze, 8);
            }
        }

        static void AshAnchorJackets(Forge bed, Finish f)
        {
            // Louvered flanks under the curved carapace feed the exchanger at the front.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z);
                for (int i = -2; i <= 2; i++)
                {
                    float z = i * .118f - .04f;
                    float taper = .007f * i * i;
                    Vector3 foot = At(.87f - taper, .085f, z - .043f);
                    Vector3 lip = At(.931f - taper, .203f, z);
                    Vector3 neck = At(.864f - taper, .354f, z + .065f);
                    bed.Tube(foot, lip, .018f, .032f, FieldBronze, 6);
                    bed.Tube(lip, neck, .032f, .018f, i % 2 == 0 ? f.Edge : BroodBronze, 6);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 foot = At(.811f, .157f, .78f * end);
                    Vector3 knuckle = At(.88f, .33f, .597f * end);
                    // Sink the sloped lower rim fully into the horizontal anchor pad.
                    bed.Tube(foot - (knuckle - foot) * .31f, Vector3.Lerp(foot, knuckle, .27f),
                        .09f, .086f, BroodBronze, 8, Steel);
                    bed.Tube(Vector3.Lerp(foot, knuckle, .63f), knuckle, .081f, .088f, FieldBronze, 8);
                    Vector3 pivot = Vector3.right * s;
                    bed.Tube(knuckle, knuckle + pivot * .078f, .065f, .066f, Joint, 8, Steel);
                    bed.Tube(knuckle + pivot * .076f, knuckle + pivot * .093f, .037f, .032f, BroodBronze, 6, Joint);
                }
            }
        }
    }
}
