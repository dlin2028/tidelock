// A rotating magnetic field. All turbulent detail travels with the surface.
half4 IskurBlast(float3 n, float3 eye, float facing, float age, float seed, half4 color, float shell)
{
    if (shell == 4)
    {
        half4 cloud = Billow(n, eye, facing, age, seed, color);
        // Keep the remnants translucent and ice blue as they lose their charge.
        cloud.rgb = cloud.rgb * half3(.41, .82, 1.16) + half3(.012, .053, .13) * cloud.a;
        cloud.rgb /= 1 + .44 * cloud.rgb;
        return cloud;
    }
    float grazing = 1 - saturate(facing);
    if (shell == 3)
    {
        float haze = Turbulence(n * 8 + seed - age * 3);
        float ripple = Turbulence(n * 23 + 2 * haze + seed - age * 5);
        float rim = exp2(-10 * facing * facing);
        float band = n.y + .075 * (haze - .5) - .13;
        float skirt = exp2(-240 * band * band);
        float density = (.09 + .67 * rim + .46 * skirt) * (.24 + .73 * ripple);
        float a = color.a * density * smoothstep(0, .07, n.y);
        return half4((color.rgb + float3(.22, .34, .43) * rim) * a * 1.68, a * .65);
    }

    // The plasma twists more rapidly at the poles, shearing the filaments.
    float axis = dot(n, normalize(float3(.18, .94, .31)));
    float angle = seed + age * (shell == 1 ? 4 : -3) + axis * 2;
    float sn, cs;
    sincos(angle, sn, cs);
    float3 p = float3(n.x * cs + n.z * sn, n.y, n.z * cs - n.x * sn);
    float drift = Turbulence(3 * p + seed - age * 2);
    float curl = Turbulence(8 * p + drift * 2.3 + age * 2);
    float knots = Turbulence(18 * p + curl * 1.7 + seed);
    float veins = .5 - abs(.66 * curl + .34 * knots - .5);
    float strand = smoothstep(.4, .492, veins);
    float fresnel = grazing * grazing * grazing;
    if (shell == 1)
    {
        float density = saturate(.48 * drift + .31 * curl + .21 * knots);
        float core = smoothstep(.24, .82, density + .17 * facing);
        float3 plasma = lerp(float3(.015, .052, .54), color.rgb, core);
        plasma += float3(.55, .94, 1) * (strand * .47 + .76 * fresnel);
        plasma += float3(.92, 1.14, 1.85) * core * core * core;
        return half4(plasma, 1) * color.a;
    }

    // Semi-transparent threads bend over the equator of the outer shell.
    float flux = axis + .46 * (drift - .5) + .19 * (curl - .5) + .054 * (knots - .5);
    float belt = exp2(-18 * flux * flux);
    float aurora = sin(flux * 35 - age * 13);
    float lines = smoothstep(.57, .98, aurora) * (.15 + .85 * belt);
    float field = (.07 + .28 * strand + .58 * lines) * (.34 + drift) + .78 * fresnel;
    float3 light = lerp(color.rgb, float3(.11, .94, 1.3), belt) + .65 * lines;
    return half4(light * field, saturate(field * .66)) * color.a;
}
