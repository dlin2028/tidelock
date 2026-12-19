#ifndef TIDE_FLIGHT_LIGHTS
#define TIDE_FLIGHT_LIGHTS
float _FlightLightCount;
float4 _FlightLights[6];
half4 _FlightRadiance[6];

float _BlastCloudCount;
float4 _BlastClouds[6];
float _BlastDensities[6];

half CloudTransmission(float3 world, float3 sun, half grain)
{
    float transmission = 1;
    [loop] for (int i = 0; i < (int)_BlastCloudCount; ++i)
    {
        // Distance from the ray toward the sun to the drifting center, in cloud radii.
        float3 d = (_BlastClouds[i].xyz - world) * _BlastClouds[i].w;
        float3 nearest = d - sun * max(0, dot(d, sun));
        float shadow = dot(nearest, nearest) + .39 * (grain - .5);
        float cover = 1 - smoothstep(.15, 1.64, shadow);
        transmission *= 1 - cover * _BlastDensities[i];
    }
    return transmission;
}

half FlashFalloff(half r2)
{
    half window = 1 - r2 * r2;
    return window * window / (1 + 16 * r2);
}

half3 FlightLight(float3 world, half3 normal)
{
    half3 result = 0;
    [loop] for (int i = 0; i < (int)_FlightLightCount; ++i)
    {
        float3 toLight = _FlightLights[i].xyz - world;
        float distanceSq = dot(toLight, toLight);
        float r2 = distanceSq * _FlightLights[i].w;
        if (r2 >= 1) continue;
        half lambert = saturate(dot(normal, toLight) * rsqrt(max(.0001, distanceSq)));
        result += _FlightRadiance[i].rgb * FlashFalloff(r2) * (.025 + .975 * lambert);
    }
    return result;
}

half3 FlightScatter(float3 world)
{
    half3 result = 0;
    [loop] for (int i = 0; i < (int)_FlightLightCount; ++i)
    {
        float3 toLight = _FlightLights[i].xyz - world;
        float r2 = dot(toLight, toLight) * _FlightLights[i].w;
        if (r2 < 1) result += _FlightRadiance[i].rgb * FlashFalloff(r2);
    }
    return result;
}
#endif
