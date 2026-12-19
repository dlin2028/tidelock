// The fireball rolls upward at the equator and folds back toward its axis at the cap.
half4 GeuBlast(float3 n, float3 eye, float facing, float age, float seed, half4 color, float shell)
{
    if (shell == 4)
    {
        half4 cloud = Billow(n, eye, facing, age, seed, color);
        // Residual light leaks through the underside after the outside cools.
        float heat = (1 - smoothstep(.17, .56, age)) * saturate(.36 - n.y);
        float sky = smoothstep(-.25, .9, n.y) * smoothstep(.19, .54, age);
        cloud.rgb += cloud.a * (float3(.81,.21,.027) * heat + float3(.16,.15,.14) * sky);
        return cloud;
    }
    if (shell == 3)
    {
        float mist = Turbulence(9 * n + seed - age * 4);
        float rim = 1 - smoothstep(.025, .55, facing);
        float edge = exp2(-abs(facing - .18 - .075 * mist) * 25);
        float veil = .025 + (.11 + .51 * mist) * rim + .26 * edge;
        float opacity = color.a * veil * smoothstep(0, .07, n.y);
        return half4(color.rgb * opacity * 1.8, opacity);
    }

    float3 flow = float3(n.x * n.y, n.y * n.y - 1, n.z * n.y);
    float3 q = n * (3.6 + 2.3 * age) + flow * (2.8 * age) + seed;
    float broad = Turbulence(q);
    float curl = Turbulence(q.yzx * 2.21 + broad * 1.5 - age);
    float fold = Turbulence(q.zxy * 4.77 + curl * 1.82 + 2 * age);
    float fine = Turbulence(q * 12.87 + fold * 2.13);
    float soot = .38 * broad + .31 * curl + .22 * fold + .09 * fine;
    float seams = saturate(1 - abs(2 * fold - 1) * 4) * fine;
    float core = shell == 1 ? 1 : 0;
    float temperature = saturate(1.11 - soot + .21 * seams + .21 * facing
        + .24 * core - .46 * age - .12 * n.y);
    float3 light = lerp(float3(.045,.012,.005), float3(1.18,.39,.025), smoothstep(.12,.56,temperature));
    light += color.rgb * smoothstep(.43,.78,temperature);
    light += float3(1.57,1.34,1.15) * smoothstep(.68,1,temperature);
    // Hot cracks stay translucent so the much brighter inner sphere shows through.
    float skin = (.12 + .81 * smoothstep(.29,.68,soot)) * smoothstep(0,.23,facing);
    float opacity = color.a * lerp(skin, 1, core);
    return half4(light * opacity, opacity);
}
