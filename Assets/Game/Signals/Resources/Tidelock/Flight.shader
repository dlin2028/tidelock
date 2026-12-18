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
            #include "Assets/Game/Signals/FlightLights.hlsl"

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
                half3 scatter : TEXCOORD3;
            };

            Fragment FlightVert(Input v)
            {
                Fragment o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.particle.xy;
                o.style = float2(v.particle.z, frac(v.particle.w * .75487767) * 61.0);
                o.color = v.color;
                o.surface = v.position.xz;
                o.scatter = 0;
                if (v.particle.z >= 2.0 && v.particle.z < 2.75)
                {
                    // Puffs are in the camera plane. Project the sun onto that
                    // plane to keep the lit side consistent when the view turns.
                    o.surface = mul((float3x3)GetWorldToViewMatrix(), _MainLightPosition.xyz).xy;
                    o.scatter = FlightScatter(v.position);
                }
                else if (v.particle.z >= 5.0)
                {
                    o.surface = float2(abs(v.particle.x), saturate(_MainLightPosition.y));
                    o.scatter = FlightScatter(v.position);
                }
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

            float3 Eddies(float2 p)
            {
                const float2x2 twist = float2x2(1.63, 1.25, -1.25, 1.63);
                float coarse = FlightNoise(p);
                p = mul(twist, p) + 13.7 + coarse * float2(.88, -.73);
                float middle = FlightNoise(p);
                p = mul(twist, p) - 5.23 + middle * float2(-.63, .81);
                return float3(coarse, middle, FlightNoise(p));
            }

            half4 FlightFrag(Fragment i) : SV_Target
            {
                float2 p = float2(i.uv.x, i.uv.y * 2.0 - 1.0);
                float rr = dot(p, p);
                float mode = i.style.x;
                half3 tint = i.color.rgb;
                half luminance = dot(tint, half3(.2126,.7152,.0722));
                tint = lerp(tint, luminance.xxx, .16);
                half strength = saturate(i.color.a);
                if (mode < .75)
                {
                    // A short hot highlight over a very faint scattering tail.
                    float hot = exp2(-52.0 * rr);
                    float halo = .145 * (1.0 - smoothstep(0.0, .95, rr)) / (1.0 + 12.0 * rr);
                    half3 core = lerp(tint, luminance.xxx, .32 * hot);
                    return half4((tint * halo + core * (.71 * hot)) * strength, 0);
                }
                if (mode < 1.75)
                {
                    float core = exp2(-8.0 * p.x * p.x);
                    float profile = .72 * core + .28 * (1.0 - smoothstep(.08, 1.0, abs(p.x)));
                    return half4(lerp(tint, luminance.xxx, core * .18) * (strength * profile), 0);
                }
                float age = frac(mode) * 2.0;
                float2 offset = float2(i.style.y, i.style.y * .487);
                if (mode < 2.75)
                {
                    // Large eddies displace the mass while smaller ones break
                    // up its edges. Let the column thin as it entrains air.
                    float2 flow = p * (1.92 + .73 * age) + offset + float2(.41, -1.06) * age;
                    float3 noise = Eddies(flow) - .5;
                    float2 q = p + noise.xy * (.47 + .34 * age);
                    float column = .85 - dot(q, q) * 1.19 + dot(noise, float3(.79, .58, .37));
                    float boundary = (1.0 - p.x * p.x) * (1.0 - p.y * p.y);
                    float density = saturate(column - age * .22) * smoothstep(.025, .48, boundary);
                    half opacity = strength * (1.0 - exp2(-density * (3.4 - 1.75 * age)));
                    float sun = saturate(.52 + .57 * dot(q, i.surface) + .41 * noise.y);
                    half3 ash = lerp(tint, luminance.xxx, .24 + .4 * age);
                    half3 ambient = ash * (.62 + .56 * sun - .21 * density);
                    half3 bounce = half3(.082, .088, .096) * (1.0 - density);
                    half3 scattering = ambient + bounce + min(i.scatter, 1.5) * (.24 - .14 * density);
                    return half4(scattering * opacity, opacity);
                }
                if (mode > 3.75)
                {
                    if (mode >= 5.0)
                    {
                        // Interpolate distance and width separately so the two
                        // shoulders stay straight across the quad's diagonal.
                        float x = i.uv.x / max(.00001, i.surface.x);
                        float t = i.uv.y;
                        float travel = t - (mode - 5.0);
                        float3 eddy = Eddies(offset + float2(x * 2.25, travel * 4.5)) - .5;
                        float ridge = .59 + .24 * eddy.x + .12 * eddy.y;
                        float flank = abs(x) - ridge;
                        float density = 1.0 - smoothstep(.025, .37, abs(flank));
                        density *= saturate(.82 + .58 * eddy.y + .35 * eddy.z);
                        density *= (1.0 - smoothstep(.82, 1.0, abs(x))) *
                            smoothstep(0.0, .055, t) * (1.0 - smoothstep(.83, 1.0, t));
                        // A shaded inner face remains visible over sand. The
                        // outer rim and nearby flashes catch light over water.
                        half rim = smoothstep(-.16, .11, flank + .11 * eddy.z);
                        half3 vapor = tint * (.35 + rim * (.52 + .23 * i.surface.y));
                        vapor += half3(.08, .09, .10) + min(i.scatter, 1.5) * .21;
                        half opacity = strength * density;
                        return half4(vapor * opacity, opacity);
                    }
                    float foam = dot(Eddies(i.surface * 8.0), float3(.56, .29, .15));
                    float edge = abs(p.x + .52 * (foam - .5));
                    half density = strength * (1.0 - smoothstep(.08, .92, edge)) * smoothstep(.19, .76, foam);
                    return half4(tint * density, density);
                }
                float t = i.uv.y;
                float3 noise = Eddies(offset + float2(p.x * 2.6, t * 3.4 - age * 2.71)) - .5;
                float radius = .22 + .47 * smoothstep(0.0, .31, t);
                float lateral = abs(p.x + (.12 + .56 * t) * noise.x);
                float edge = lateral / (radius * (1.0 + noise.y * .63));
                float fade = 1.0 - smoothstep(.17, .92, t - noise.z * .45 - noise.y * .21);
                float plume = (1.0 - smoothstep(.09, 1.0, edge)) * fade;
                float core = exp2(-5.1 * edge * edge) * (1.0 - smoothstep(.11, .57, t));
                float border = (1.0 - smoothstep(.77, 1.0, abs(p.x))) * (1.0 - smoothstep(.83, 1.0, t));
                half3 flame = tint * plume * (1.01 + noise.z * .71) + half3(1, .91, .73) * (1.14 * core);
                return half4(flame * (strength * border), 0);
            }
            ENDHLSL
        }
    }
}
