#ifndef TIDE_ESTUARY_COMMON
#define TIDE_ESTUARY_COMMON

#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
#include "Assets/Game/WorldArt/DepthAir.hlsl"

TEXTURE2D(_Grain);
SAMPLER(sampler_Grain);
TEXTURE2D(_Visibility);
SAMPLER(sampler_Visibility);
TEXTURE2D(_Scars);
SAMPLER(sampler_Scars);

half EstuaryScar(float2 xz)
{
    float2 uv = xz / _MapSize;
    if (any(uv < 0) || any(uv > 1)) return 0;
    // A previously surveyed area must not reveal new fighting through the fog.
    half sight = SAMPLE_TEXTURE2D_LOD(_Visibility, sampler_Visibility, uv, 0).r;
    return SAMPLE_TEXTURE2D_LOD(_Scars, sampler_Scars, uv, 0).r * smoothstep(.7, .98, sight);
}

Light EstuarySun(float3 world, bool transparent)
{
    float4 shadow = TransformWorldToShadowCoord(world, transparent);
    return GetMainLight(shadow, world, half4(1, 1, 1, 1), true, transparent);
}

float2 EstuaryRotate(float2 uv)
{
    return float2(uv.x * .866 - uv.y * .5, uv.x * .5 + uv.y * .866);
}

half3 EstuaryFog(half3 color, float3 world, half grain)
{
    color = TideAir(color, world);
    float2 position = world.xz;
    half fog = SAMPLE_TEXTURE2D(_Visibility, sampler_Visibility, (position + (grain - .5) * .72) / _MapSize).r;
    half surveyed = smoothstep(.012, .54, fog);
    half visible = smoothstep(.50, 1, fog);
    half luma = dot(color, half3(.28, .56, .16));
    half3 unknown = half3(.039, .076, .116) + color * half3(.35, .47, .56) + luma * .065;
    half3 memory = lerp(color * half3(.61, .69, .74), half3(luma, luma, luma) * .82, .23);
    half3 scene = lerp(lerp(unknown, memory, surveyed), color, visible);

    float2 outside = max(-position, position - _MapSize);
    half apron = smoothstep(6, 49, max(outside.x, outside.y));
    scene = lerp(scene, scene * half3(.53, .69, .81) + half3(.012, .025, .043), apron);
    #ifndef UNITY_COLORSPACE_GAMMA
        scene = SRGBToLinear(saturate(scene));
    #endif
    return scene;
}

#endif
