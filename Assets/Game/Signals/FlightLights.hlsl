#ifndef TIDE_FLIGHT_LIGHTS
#define TIDE_FLIGHT_LIGHTS
float _FlightLightCount;
float4 _FlightLights[6];
half4 _FlightRadiance[6];

half3 FlightLight(float3 world, half3 normal)
{
    half3 result = 0;
    [loop] for (int i = 0; i < (int)_FlightLightCount; ++i)
    {
        float3 toLight = _FlightLights[i].xyz - world;
        float distanceSq = dot(toLight, toLight);
        half r2 = saturate(distanceSq * _FlightLights[i].w);
        half lambert = saturate(dot(normal, toLight) * rsqrt(max(.0001, distanceSq)));
        half falloff = (1 - r2) * (1 - r2) / (1 + 9 * r2);
        result += _FlightRadiance[i].rgb * falloff * (.085 + .915 * lambert);
    }
    return result;
}
#endif
