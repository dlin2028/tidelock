// Integrate a coiling annulus inside the sphere. Its hollow center stays transparent
// even from directly overhead, exposing the seed and updraft below it.
half4 XebyllVortex(float3 n, float3 eye, float facing, float age, float seed, half4 color)
{
    const int samples = 22;
    float ds = (2.0 / samples) * facing;
    float3 p = n - eye * (.5 * ds);
    float3 sum = 0;
    float transmission = 1;
    float spin = 16 * age / (1 + 1.2 * age);
    float hot = 1 - smoothstep(.04, .33, age);
    float roll = spin * 1.7;
    float2 turn = float2(cos(roll), sin(roll));
    float2x2 tumble = float2x2(turn.x, -turn.y, turn.y, turn.x);

    [loop] for (int j = 0; j < samples; j++)
    {
        float r = length(p.xz);
        if (r > .13 && r < .98 && abs(p.y) < .52)
        {
            float angle = atan2(p.z, p.x);
            float curve = 3 * (angle - spin) + 8 * r;
            float2 tube = float2(r - .59 - .073 * cos(curve), p.y - .093 * sin(curve));
            float distanceSq = dot(tube, tube);
            if (distanceSq < .13)
            {
                // Rotate the cross-section of the plume as it rolls over itself.
                float2 uv = mul(tumble, tube);
                float3 q = float3(p.x + uv.x, uv.y, p.z - uv.x) * 4.2 + seed;
                float body = Turbulence(q);
                float fold = Turbulence(q * 2.73 + body * 1.4);
                float grain = Turbulence(q * 6.03 + fold);
                float roughness = body * .55 + fold * .32 + grain * .13 - .5;
                float plume = saturate(1.13 - 18 * distanceSq + 2.15 * roughness);
                float opacity = 1 - exp2(-6.2 * ds * plume);
                float strand = 1 - smoothstep(.015, .135, abs(roughness + .075 * sin(curve + 21 * uv.y)));
                float lamp = saturate(.48 + .46 * cos(curve + 6 * uv.y) + roughness);
                float3 soot = lerp(float3(.068,.028,.041), float3(.48,.21,.09),
                    saturate(.31 + tube.y * 1.8 + roughness));
                float3 amber = color.rgb * (.18 + 1.34 * lamp + 1.95 * strand);
                amber *= .52 + .86 * grain;
                float3 spore = float3(.54,1,.27) * strand * lamp;
                float3 light = lerp(soot + 1.67 * spore, amber + strand * lamp, hot);
                light += float3(.19, 1.7, .14) * strand * lamp * smoothstep(.02, .12, age) * hot;
                sum += transmission * opacity * light;
                transmission *= 1 - opacity;
                if (transmission < .012) break;
            }
        }
        p -= ds * eye;
    }
    return half4(sum, 1 - transmission) * color.a;
}

half4 XebyllBlast(float3 n, float3 eye, float facing, float age, float seed, half4 color, float shell)
{
    if (shell == 6) return XebyllVortex(n, eye, facing, age, seed, color);
    if (shell == 4) return Billow(n, eye, facing, age, seed, color);

    // The outer membrane opens along luminous branching seams.
    float3 q = n * 3.8 + seed - float3(.5, 2.1, .36) * age;
    float cells = Turbulence(q);
    float folds = Turbulence(2.43 * q + cells * 1.34);
    float veins = Turbulence(6.03 * q + folds);
    float grain = Turbulence(13.5 * q + veins);
    float membrane = .46 * cells + .28 * folds + .2 * veins + .06 * grain;
    float seam = 1 - smoothstep(.004, .06, abs(membrane - .45));
    float rim = pow(1 - facing, 3);
    float3 fire = color.rgb * (.23 + 2.2 * membrane * membrane + 2.1 * seam);
    fire += float3(1,.81,.33) * (rim + .54 * seam);
    if (shell == 1) fire += float3(1,.72,.36) * (.9 + facing - age * .7);
    float opacity = shell == 1 ? 1 : saturate(seam + smoothstep(.32, .68, membrane) - .37 * age);
    return half4(fire, 1) * (color.a * opacity);
}
