#ifndef TIDE_DEPTH_AIR
#define TIDE_DEPTH_AIR

float3 TideAir(float3 color, float3 world)
{
    if (unity_OrthoParams.w > .5) return color;
    float3 toSurface = world - GetCameraPositionWS();
    float eyeDepth = -dot(UNITY_MATRIX_V[2].xyz, toSurface);
    float span = unity_OrthoParams.y;
    float focus = span * UNITY_MATRIX_P._m11;
    float path = max(0, eyeDepth - focus + span * .50);
    half amount = (1 - exp2(-.0036 * path)) * (1 - smoothstep(48, 106, span));
    half horizon = 1 - saturate(-normalize(toSurface).y);
    return lerp(color, float3(.647,.672,.681), amount * (.30 + horizon * horizon * 1.09));
}

#endif
