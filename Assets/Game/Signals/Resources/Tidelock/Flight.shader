Shader "Tidelock/Flight"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+41" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FlightVert
            #pragma fragment FlightFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 position : POSITION;
                float4 particle : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float2 style : TEXCOORD1;
                half4 color : COLOR;
                float2 surface : TEXCOORD2;
            };

            Fragment FlightVert(Input v)
            {
                Fragment o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.particle.xy;
                // Orbs and beams carry an animation phase in place of the particle seed.
                o.style = float2(v.particle.z, v.particle.z >= 5.0 ? v.particle.w : frac(v.particle.w * .75487767) * 61.0);
                o.color = v.color;
                o.surface = v.position.xz;
                return o;
            }

            float FlightNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                float4 x = cell.x + float4(0, 1, 0, 1);
                float4 y = cell.y + float4(0, 0, 1, 1);
                x = frac(x * .1031);
                y = frac(y * .11369);
                float4 z = (x + y) * (x + y + 33.33) + x * y;
                float4 values = frac((x + z) * (y + z) * 2.0);
                float2 rows = lerp(values.xz, values.yw, t.x);
                return lerp(rows.x, rows.y, t.y);
            }

            float Eddies(float2 p)
            {
                const float2x2 twist = float2x2(1.63, 1.25, -1.25, 1.63);
                float coarse = FlightNoise(p);
                p = mul(twist, p) + 13.7;
                float middle = FlightNoise(p);
                p = mul(twist, p) - 5.23;
                return .56 * coarse + .29 * middle + .15 * FlightNoise(p);
            }

            half4 FlightFrag(Fragment i) : SV_Target
            {
                float2 p = float2(i.uv.x, i.uv.y * 2.0 - 1.0);
                float rr = dot(p, p);
                float mode = i.style.x;
                half3 tint = i.color.rgb;
                half strength = i.color.a;
                if (mode < .75)
                {
                    float halo = exp2(-5.6 * rr) * .41 + exp2(-32.0 * rr);
                    halo *= 1.0 - smoothstep(.48, 1.0, rr);
                    return half4(tint * (strength * halo), 0);
                }
                if (mode < 1.75)
                {
                    float across = saturate(1.0 - p.x * p.x);
                    float profile = across * across * (.30 + .70 * across * across);
                    return half4(tint * (strength * profile), 0);
                }
                float age = frac(mode) * 2.0;
                float2 offset = float2(i.style.y, i.style.y * .487);
                if (mode < 2.75)
                {
                    float2 flow = p * 3.25 + offset + float2(.36, -1.19) * age;
                    float billow = Eddies(flow);
                    float radius = sqrt(rr);
                    float envelope = 1.0 - smoothstep(.38, 1.0, radius);
                    float mass = saturate(.89 - radius + (billow - .46) * 1.16);
                    half opacity = saturate(strength * envelope * mass * 1.52);
                    float lighting = .74 + p.y * .26 - p.x * .12 + billow * .46;
                    half3 scattering = tint * lighting + half3(.10, .097, .09) * (1.0 - mass);
                    return half4(scattering * opacity, opacity);
                }
                if (mode >= 8.0)
                {
                    // An opaque shadow hides the far half of the tilted accretion disk.
                    float r = sqrt(rr);
                    float2 disc = float2(dot(p, float2(.94, .34)), dot(p, float2(-.34, .94)));
                    float ring = length(disc * float2(1, 3.7));
                    float noise = FlightNoise(float2(ring * 15.0 - i.style.y, disc.x * 4.0));
                    float shadow = 1.0 - smoothstep(.348, .38, r);
                    float band = exp2(-31.0 * (ring - .62) * (ring - .62)) * (.43 + noise);
                    band *= (1.0 - shadow * smoothstep(-.14, -.07, disc.y)) * (1.0 - smoothstep(.81, .99, r));
                    float rim = exp2(-490.0 * (r - .38) * (r - .38));
                    half3 light = (tint + .16) * (band + rim) + rim * rim * .7;
                    return half4(light * strength, shadow * strength);
                }
                if (mode >= 7.0)
                {
                    // Use the depth of a sphere to bend the moving bands under its bright limb.
                    float r = sqrt(rr);
                    float depth = sqrt(saturate(1.0 - rr / .74));
                    float limb = exp2(-283.0 * (r - .84) * (r - .84));
                    float phase = depth * 16.0 - i.style.y + p.y * 2.0;
                    float band = .5 + .5 * sin(phase + FlightNoise(p * 5.0 + i.style.y * .13) * 2.4);
                    float face = 1.0 - smoothstep(.82, .88, r);
                    half3 light = tint * ((.13 + .31 * band) * face + limb) + .36 * limb * limb;
                    return half4(light * strength, face * strength * .27);
                }
                if (mode >= 6.0)
                {
                    // Counter-rotating strands around an irregular, white-hot channel.
                    float phase = i.style.y;
                    float travel = i.uv.y * 24.0 - phase;
                    float noise = FlightNoise(float2(travel, p.x * 3.2 + phase * .36)) - .5;
                    float x = p.x + noise * .16;
                    float wave = .56 * sin(travel * .76 + noise * .38);
                    float strand = abs(abs(x) - abs(wave));
                    float filaments = exp2(-175.0 * strand * strand);
                    float core = exp2(-36.0 * x * x);
                    float envelope = 1.0 - smoothstep(.62, 1.0, abs(p.x));
                    half3 light = tint * (.65 * filaments + .24 + noise * .32) + core;
                    return half4(light * (strength * envelope), 0);
                }
                if (mode >= 5.0)
                {
                    float phase = i.style.y;
                    float2 axis = float2(cos(phase), sin(phase));
                    float2 spun = float2(dot(p, axis), dot(p, float2(-axis.y, axis.x)));
                    float noise = FlightNoise(spun * 4.0 + phase * .4) - .5;
                    float r = sqrt(rr) + .08 * noise;
                    float corona = exp2(-150.0 * (r - .71) * (r - .71));
                    float filament = spun.y + .24 * sin(spun.x * 6.0 + phase) + .12 * noise;
                    float core = exp2(-9.0 * rr);
                    float face = 1.0 - smoothstep(.62, .77, r);
                    half3 energy = tint * (.26 * face + corona + .9 * exp2(-91.0 * filament * filament));
                    energy += (tint + half3(.77, .84, 1)) * core;
                    return half4(energy * (strength * (1.0 - smoothstep(.78, 1.0, r))), .93 * face * strength);
                }
                if (mode > 3.75)
                {
                    float foam = Eddies(i.surface * 8.0);
                    float edge = abs(p.x + .52 * (foam - .5));
                    half density = strength * (1.0 - smoothstep(.08, .92, edge)) * smoothstep(.19, .76, foam);
                    return half4(tint * density, density);
                }
                float t = i.uv.y;
                float2 flow = offset + float2(p.x * 3.7, t * 5.1 - age * 2.71);
                float turbulence = Eddies(flow) - .5;
                float radius = .16 + .56 * smoothstep(0.0, .48, t);
                float lateral = abs(p.x + turbulence * .32 * t);
                float edge = lateral / max(.08, radius + turbulence * (.09 + .37 * t));
                float fade = 1.0 - smoothstep(.17, 1.0, t - turbulence * .33);
                float plume = (1.0 - smoothstep(.04, 1.0, edge)) * fade;
                float core = exp2(-6.5 * edge * edge) * (1.0 - smoothstep(.08, .68, t));
                float heat = plume * (1.17 + turbulence * .91) + core * 1.21;
                half3 light = lerp(tint, half3(1, .98, .94), core * .84);
                return half4(light * (strength * heat * (1.0 - smoothstep(.86, 1.0, t))), 0);
            }
            ENDHLSL
        }
    }
}
