using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed partial class Signals
    {
        sealed class FlightLights
        {
            const int Limit = 6;
            static readonly int CountId = Shader.PropertyToID("_FlightLightCount");
            static readonly int PositionsId = Shader.PropertyToID("_FlightLights");
            static readonly int RadianceId = Shader.PropertyToID("_FlightRadiance");
            readonly Vector4[] positions = new Vector4[Limit];
            readonly Vector4[] radiance = new Vector4[Limit];
            static readonly int CloudCountId = Shader.PropertyToID("_BlastCloudCount");
            static readonly int CloudsId = Shader.PropertyToID("_BlastClouds");
            static readonly int DensitiesId = Shader.PropertyToID("_BlastDensities");
            readonly Vector4[] clouds = new Vector4[Limit];
            readonly float[] densities = new float[Limit];
            int count, cloudCount;

            public void Clear() => count = cloudCount = 0;

            // One soft shadow per cloud, independent of the short-lived light budget.
            public void Cloud(Vector3 center, float radius, float density)
            {
                if (density < .01f || radius <= .001f || cloudCount == Limit) return;
                clouds[cloudCount] = new Vector4(center.x, center.y, center.z, 1 / radius);
                densities[cloudCount++] = density;
            }

            public void Add(Vector3 point, Color color, float radius, float intensity)
            {
                if (intensity < .01f || radius <= .001f) return;
                float luminance = .2126f * color.r + .7152f * color.g + .0722f * color.b;
                float weight = radius * intensity * luminance;
                color = Color.Lerp(color, new Color(luminance, luminance, luminance), .24f);
                int index = count;
                if (count < Limit) count++;
                else
                {
                    index = 0;
                    for (int i = 1; i < Limit; i++)
                        if (radiance[i].w < radiance[index].w) index = i;
                    if (radiance[index].w >= weight) return;
                }
                positions[index] = new Vector4(point.x, point.y, point.z, 1 / (radius * radius));
                radiance[index] = new Vector4(color.r * intensity, color.g * intensity, color.b * intensity, weight);
            }

            public void Bind()
            {
                Shader.SetGlobalInt(CloudCountId, cloudCount);
                if (cloudCount > 0)
                {
                    Shader.SetGlobalVectorArray(CloudsId, clouds);
                    Shader.SetGlobalFloatArray(DensitiesId, densities);
                }
                Shader.SetGlobalInt(CountId, count);
                if (count == 0) return;
                Shader.SetGlobalVectorArray(PositionsId, positions);
                Shader.SetGlobalVectorArray(RadianceId, radiance);
            }

            public static void Disable()
            {
                Shader.SetGlobalInt(CountId, 0);
                Shader.SetGlobalInt(CloudCountId, 0);
            }
        }

        void BindLights(ScriptableRenderContext context, Camera camera)
        {
            if (camera == guideCamera) guideFrame.Lights.Bind();
            else if (lastFrame == Time.frameCount && cameras.TryGetValue(camera, out var frame)) frame.Lights.Bind();
            else FlightLights.Disable();
        }
    }
}
