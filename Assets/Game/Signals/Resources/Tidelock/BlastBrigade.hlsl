// A fuel-rich detonation. Cool, optically thick soot rolls over pockets of incandescent gas.
half4 BrigadeCloud(float3 n, float3 eye, float facing, float age, float seed, half4 color)
{
    float3 sun = normalize(float3(-.46, .83, -.32));
    float3 drift = seed + float3(.9, -5.3, 1.2) * age;
    float stepSize = facing * .2;
    float3 p = n - eye * (.5 * stepSize);
    float3 sum = 0;
    float transmission = 1;
    float fuel = 1 - smoothstep(.05, .54, age);
    [loop] for (int j = 0; j < 10; ++j)
    {
        float density = SmokeDensity(p, drift);
        if (density > .01)
        {
            float shadow = SmokeDensity(p + sun * .29, drift) + SmokeDensity(p + sun * .57, drift);
            float light = exp2(-2.8 * shadow);
            float3 soot = float3(.021, .018, .022) + light * float3(.32, .29, .275);
            float bubbles = Turbulence(p * 5.7 + drift * 1.5);
            float flame = fuel * smoothstep(.19, .76, bubbles + .17 * density - .39 * p.y - .27 * age);
            float3 burn = color.rgb * (2.12 * flame * flame) + float3(1, .63, .19) * pow(flame, 8);
            float opacity = 1 - exp2(-7.3 * stepSize * density);
            sum += (soot + burn) * (transmission * opacity);
            transmission *= 1 - opacity;
            if (transmission < .015) break;
        }
        p -= eye * stepSize;
    }
    return half4(sum, 1 - transmission) * color.a;
}

half4 BrigadeBlast(float3 n, float3 eye, float facing, float age, float seed, half4 color, float shell)
{
    if (shell == 4) return BrigadeCloud(n, eye, facing, age, seed, color);
    if (shell == 3) return PressureWave(n, facing, age, seed, color);

    // Layer hot veins at the boundaries of rolling cells. Outer fragments cool first.
    float3 q = n * (3.8 + age) + seed - float3(.26, 3.6, .45) * age;
    float cells = Turbulence(q);
    float swirl = Turbulence(2.4 * q + cells * 1.72);
    float knots = Turbulence(5.3 * q + swirl * 1.75);
    float sparks = Turbulence(15 * q + knots * 2.28);
    float detail = .37 * cells + .32 * swirl + .20 * knots + .11 * sparks;
    float veins = 1 - smoothstep(.012, .11, abs(.48 - (.65 * swirl + .35 * knots)));
    float heat = smoothstep(.25, .79, detail + .11 * veins + .14 * facing - .24 * age);
    if (shell == 1) heat = saturate(heat + .34 - .2 * age);
    float3 radiance = float3(.054, .014, .012) + color.rgb * (2.36 * heat * heat);
    radiance += float3(1.73, 1.24, .54) * pow(heat, 5) + float3(.58, .71, .8) * pow(heat, 13);
    float alpha = shell == 1 ? 1 : smoothstep(.28, .61, detail - .07 * age);
    alpha *= color.a * smoothstep(0, .23, facing);
    return half4(radiance * alpha, alpha);
}
