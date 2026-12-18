Shader "Tide/Fleet Trail"
{
    Properties
    {
        _Weather ("Turbulence", 2D) = "gray" {}
        _FleetState ("Kind / Opacity / Age / Seed", Vector) = (0,0,0,0)
        _FleetLivery ("Drive color / Thrust", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TrailVertex
            #pragma fragment TrailFragment
            #pragma multi_compile_instancing
            #pragma instancing_options forcemaxcount:128
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _FleetClock;
            TEXTURE2D(_Weather);
            SAMPLER(sampler_Weather);

            CBUFFER_START(UnityPerMaterial)
                float4 _FleetState;
                float4 _FleetLivery;
            CBUFFER_END

            #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(Trails)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FleetState)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FleetLivery)
            UNITY_INSTANCING_BUFFER_END(Trails)
            #endif

            struct Attributes
            {
                float3 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 state : TEXCOORD1;
                nointerpolation half4 drive : TEXCOORD2;
            };

            Varyings TrailVertex(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex);
                o.uv = float2(v.vertex.x, .5 - .5 * v.vertex.z);
                o.state = UNITY_ACCESS_INSTANCED_PROP(Trails, _FleetState);
                o.drive = UNITY_ACCESS_INSTANCED_PROP(Trails, _FleetLivery);
                return o;
            }

            half4 Exhaust(Varyings i)
            {
                float t = i.state.z;
                float x = abs(i.uv.x), z = i.uv.y;
                float2 flow = i.uv - float2(.01, .129) * t;
                half noise = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, flow * float2(.46,.91)).r;
                half grit = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, float2(flow.y, flow.x) * 1.71 + noise * .037).r;
                half power = i.state.y;
                half thrust = i.drive.a;
                half3 light = saturate(i.drive.rgb) * thrust;
                float center = abs(i.uv.x + (noise - .5) * z * .43);
                float pulse = .5 + .5 * cos(z * 29 - t * 9 + .43 * grit);
                float width = (.254 + .074 * pulse) * (1 - .76 * z);
                half core = 1 - smoothstep(.005, width, center);
                half sheath = 1 - smoothstep(width * .36, .52 - .31 * z, center);
                half haze = exp2(-5.6 * center * center) * (1 - smoothstep(.62,1,x));
                half taper = (1 - smoothstep(.09, .94, z)) * (.79 + .34 * grit);
                half heat = core * (.71 + .29 * pulse) * (1 - smoothstep(.08,.66,z));
                half3 plasma = light * (sheath * .23 + haze * .09) + heat * thrust * half3(.79,.834,.854);
                return half4(plasma, thrust * (.37 * core + .29 * sheath)) * (power * taper);
            }

            half4 Deposit(half3 tint, half opacity)
            {
                return half4(tint * opacity, opacity);
            }

            float Pad(float2 p, float2 extent, float bevel)
            {
                float2 d = abs(p) - extent;
                return max(max(d.x, d.y), (d.x + d.y + bevel) * .7071);
            }

            half4 Impression(float2 uv, float2 pixel, float kind, half grain, half grit)
            {
                float x = abs(uv.x);
                float z = uv.y;
                float aa = clamp(.5 * pixel.x + pixel.y, .018, .14);
                float chip = (grain - .5) * .16 + (grit - .5) * .091;
                half density = saturate(.60 + grain * .48 + grit * .28);
                half3 earth = half3(.092, .069, .048);
                half3 scuff = half3(.633, .538, .39);
                if (kind < 3.5)
                {
                    float toe = Pad(float2(x - .496, z * 2 - .45), float2(.375, .37), .16);
                    float heel = Pad(float2(x, z * 2 - 1.406), float2(.861, .513), .268);
                    float distance = min(toe, heel) + chip * 1.94;
                    half pad = 1 - smoothstep(-aa - .059, aa + .023, distance);
                    half rim = 1 - smoothstep(.009, aa + .073, abs(distance - .044));
                    half clumps = smoothstep(.292, .644, grain * .71 + grit * .29);
                    half contact = lerp(.45, 1, clumps) * (1 - smoothstep(.881, 1, max(x, abs(z * 2 - 1))));
                    float gap = min(abs(z - .185), min(abs(z - .31), abs(z - .71)));
                    half bars = (1 - smoothstep(.014, .023 + .4 * aa, gap)) * (1 - smoothstep(-.11, -.033, distance));
                    half sole = 1 - smoothstep(.046, .08 + aa, abs(x - .52));
                    half groove = max(bars, sole * smoothstep(.50, .56, z));
                    half pressure = pad * (.458 - groove * .25);
                    return Deposit(lerp(earth, scuff, rim * .52), max(pressure, rim * .152) * contact);
                }

                bool tire = kind > 6.5;
                float edge = x + chip;
                float spacing = tire ? 8.4 : 6;
                float phase = z * spacing - (tire ? x * .61 : .07 * smoothstep(.51, .74, x));
                float pixelPitch = pixel.y * spacing + (tire ? pixel.x * .61 : 0);
                half resolution = 1 - smoothstep(.24, .83, pixelPitch);
                float shoe = abs(frac(phase) - .5);
                half bar = lerp(.51, 1 - smoothstep(.206, .346, shoe), resolution);
                half cut = 1 - smoothstep(.051, .097 + aa, abs(x - .535));
                half rim = 1 - smoothstep(.012, .058 + aa, abs(edge - .905));
                half belt = 1 - smoothstep(.79 - aa, .902 + aa, edge);
                half compression = belt * (.179 + .212 * bar + .079 * cut);
                half endFade = smoothstep(0, .167, min(z, 1 - z));
                half edgeFade = 1 - smoothstep(.88, 1, x);
                half3 soil = lerp(earth, scuff, .57 * rim + .14 * (1 - bar));
                return Deposit(soil, max(compression, rim * .218) * density * endFade * edgeFade);
            }

            half4 SurfaceFoam(float2 uv, float kind, half age, half noise, half grit)
            {
                float x = abs(uv.x);
                half along = 1 - smoothstep(.09, .5, abs(uv.y - .5));
                half grain = smoothstep(.319, .706, .59 * noise + .41 * grit);
                half froth = smoothstep(.347, .679, grit + (noise - .5) * .43);
                half3 water = lerp(half3(.402, .539, .53), half3(.877, .899, .865), grain);
                float side = x + (noise - .5) * .41 + (grit - .5) * .16;
                half coverage;
                if (kind < .5)
                {
                    half crest = 1 - smoothstep(.02, .263 + age * .171, side);
                    half curl = 1 - smoothstep(.007, .196, abs(side - .43));
                    coverage = (.29 * crest + .095 * curl) * (.12 + .88 * froth);
                    coverage += .108 * grain * (1 - smoothstep(.12, .87, x));
                }
                else
                {
                    float width = .71 + .245 * uv.y;
                    half plume = 1 - smoothstep(.052, width, side);
                    half bubbles = 1 - smoothstep(.02, .241, abs(side - width * .53));
                    coverage = plume * (.045 + .255 * froth) + bubbles * grain * .089;
                    if (kind > 4.5)
                    {
                        water = lerp(half3(.208, .367, .431), half3(.533, .682, .708), grain);
                        coverage *= .73;
                    }
                }
                return Deposit(water, coverage * along * (1 - smoothstep(.78, 1, x)));
            }

            half4 TrailFragment(Varyings i) : SV_Target
            {
                float kind = i.state.x;
                if (kind > .5 && kind < 1.5) return Exhaust(i);

                bool imprint = (kind > 2.5 && kind < 3.5) || (kind > 5.5 && kind < 7.5);
                float2 seed = i.state.w * float2(3.147, 6.798);
                float2 offset = imprint ? float2(0, 0) : float2(.0027, -.0087) * _FleetClock;
                float2 uv = i.uv;
                half noise = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv * float2(.047, .089) + seed + offset).r;
                half grit = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, uv.yx * float2(.344, .175) + seed - offset + noise * .031).r;
                if (imprint) return Impression(uv, fwidth(uv), kind, noise, grit) * i.state.y;

                if (kind < .5 || (kind > 3.5 && kind < 5.5))
                    return SurfaceFoam(uv, kind, i.state.z, noise, grit) * i.state.y;

                bool mist = kind > 7.5;
                float2 radial = float2(uv.x, uv.y * 2 - 1);
                half shape = 1 - smoothstep(.023, .923, dot(radial, radial) * (.93 + .34 * noise));
                half vapor = smoothstep(.181, .773, noise * .64 + grit * .36);
                if (kind > 8.5)
                    return Deposit(lerp(half3(.19, .18, .17), half3(.48, .50, .52), i.state.z),
                        shape * (.09 + .26 * vapor) * i.state.y);
                half3 color = mist ? half3(.764, .791, .783) : lerp(half3(.551, .482, .37), half3(.874, .768, .603), noise);
                return Deposit(color, shape * (.266 + .734 * vapor) * (mist ? .174 : .323) * i.state.y);
            }
            ENDHLSL
        }
    }
}
