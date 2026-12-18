#ifndef TIDE_FLIGHT_LIGHTS
#define TIDE_FLIGHT_LIGHTS
float _FlightLightCount;
float4 _FlightLights[6];
half4 _FlightRadiance[6];

// Finite source at the center, inverse-square attenuation outside it.
// The quartic window brings both value and slope to zero at the light's range.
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

// Scattering in smoke has no facing normal. Sample it on the four vertices
// of the puff so particle overdraw doesn't multiply the cost of the light loop.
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
