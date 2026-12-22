Shader "Tide/Estuary Water"
{
    Properties
    {
        [HideInInspector] _Visibility("Visibility", 2D) = "white" {}
        [HideInInspector] _Grain("Sediment grain", 2D) = "gray" {}
        [HideInInspector] _MapSize("Map size", Float) = 500
        [HideInInspector] _Alpine("Alpine", Float) = 0
        [HideInInspector] _TerrainHeight("Coastal heights", 2D) = "black" {}
        [HideInInspector] _ShoreColor("Shore color", Color) = (0,0,0,0)
        [HideInInspector] _Deep("Deep", Color) = (0,0,0,0)
        [HideInInspector] _Shelf("Shelf", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-125" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _MapSize;
                float _Alpine;
                float4 _Deep, _Shelf, _ShoreColor, _TerrainHeight_TexelSize;
            CBUFFER_END
            #include_with_pragmas "EstuaryCommon.hlsl"
            #include "Assets/Game/Signals/FlightLights.hlsl"

            TEXTURE2D(_TerrainHeight);
            SAMPLER(sampler_TerrainHeight);

            half3 ReflectedShore(float2 xz, float3 ray, half3 sky, half light)
            {
                float2 texel = _TerrainHeight_TexelSize.xy;
                half3 color = sky;
                half hit = 0;
                float reach = .55;
                // Exponentially spaced samples approximate the rough, blurred silhouette.
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float2 uv = (xz + ray.xz * reach) / _MapSize;
                    float h = SAMPLE_TEXTURE2D_LOD(_TerrainHeight, sampler_TerrainHeight, uv * (1 - texel) + texel * .5, 0).r;
                    float y = max(.02, ray.y * reach);
                    half cover = smoothstep(-.043, .172, h - y / (y + 12)) * smoothstep(0,.1,h);
                    half3 stone = lerp(_ShoreColor.rgb, half3(.28,.32,.36), h);
                    color = lerp(color, stone * (.78 + .31 * light), saturate(cover - hit));
                    hit = max(hit, cover);
                    reach *= 1.96;
                }
                return lerp(sky, color, .58);
            }

            struct WaterInput
            {
                float4 vertex : POSITION;
                float4 texcoord : TEXCOORD0;
            };

            struct WaterVarying
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 shelf : TEXCOORD1;
            };

            WaterVarying WaterVertex(WaterInput v)
            {
                WaterVarying output;
                output.world = TransformObjectToWorld(v.vertex.xyz);
                output.pos = TransformWorldToHClip(output.world);
                output.shelf = v.texcoord.xyz;
                return output;
            }

            half4 WaterFragment(WaterVarying input) : SV_Target
            {
                float depth = input.shelf.x;
                clip(depth);
                float2 xz = input.world.xz;
                float t = _Time.y;
                float footprint = max(length(ddx(xz)), length(ddy(xz)));
                half nearField = 1 - smoothstep(.055, .26, footprint);
                half ripples = 1 - smoothstep(.16, .68, footprint);
                half waves = 1 - smoothstep(.52, 2.8, footprint);

                float2 wind = EstuaryRotate(xz);
                half4 basin = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .0064);
                half4 swell = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, wind * float2(.036, .016) - t * float2(.045, .004));
                half4 chop = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * float2(.115, .052) + swell.ag * .045 - t * float2(.043, -.009));
                half4 cap = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, wind.yx * float2(.121, .287) + chop.rg * .023 + t * float2(.012, -.061));
                half4 spray = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .53 + chop.ar * .079 - t * float2(.022, .042));

                float swellAngle = wind.x * .94 + basin.a * 21 + swell.r * 5.47 + sin(wind.y * .59 + t * .8) * 1.65 - t * 1.27;
                float chopAngle = dot(xz, float2(3.14, .82)) + swell.g * 6.5 + chop.r * 3 - t * 2.51;
                half crest = sin(swellAngle);
                half shoal = smoothstep(.03, 1.45, depth);
                half windStrength = smoothstep(.19, .82, .58 * basin.r + .42 * swell.a);
                half steepness = .084 + .042 * windStrength + .034 * crest;
                float2 slope = float2(.866, -.5) * (steepness * .67 * cos(swellAngle)) + (swell.ga - .5) * .316;
                slope = slope * waves + ((chop.ag - .5) * .427 + float2(.061, .016) * cos(chopAngle)) * ripples;
                slope += ((cap.rg - .5) * .28 + (spray.gb - .5) * .115) * nearField;
                slope *= lerp(.39, .94, shoal);
                float3 normal = normalize(float3(slope.x, 1, slope.y));
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                Light light = EstuarySun(input.world, true);
                half attenuation = min(light.shadowAttenuation, input.shelf.z) * CloudTransmission(input.world, light.direction, basin.r);

                // Express breaking distance in horizontal units, even at a steep bank.
                float beachRun = depth / max(.19, input.shelf.y);
                float column = lerp(depth, min(depth, .49 * beachRun), _Shelf.a * .76);
                half path = column / max(.36, view.y);
                half shallows = exp2(-path * .44);
                half estuary = exp2(-path * .183);
                half silt = smoothstep(.21, .78, basin.g * .61 + swell.a * .17 + basin.a * .22);
                half3 deep = half3(.049, .126, .161);
                half3 shelf = lerp(half3(.088, .261, .309), half3(.205, .335, .325), silt);
                half3 sediment = lerp(half3(.32, .385, .29), half3(.51, .471, .322), silt);
                if (_Alpine > .5)
                {
                    deep = half3(.042, .114, .177);
                    shelf = lerp(half3(.082, .285, .332), half3(.231, .41, .42), silt);
                    sediment = lerp(half3(.235, .367, .338), half3(.423, .473, .417), silt);
                }
                if (_Deep.a > .5)
                {
                    half4 current = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, EstuaryRotate(xz) * .00183 + basin.ag * .038);
                    deep = _Deep.rgb * (.72 + .49 * current.a);
                    shelf = _Shelf.rgb * (.73 + .27 * basin.g + .24 * silt);
                    sediment = lerp(half3(.53,.607,.49), _Shelf.rgb, .55 + .26 * silt);
                    estuary = exp2(-path * (.186 + .08 * current.r));
                    shallows = exp2(-path * .81);
                }
                half3 color = lerp(lerp(deep, shelf, estuary), sediment, shallows);
                color *= 1 + (basin.r - .5) * .24 + ((swell.a - .5) * .18 + .046 * crest) * ripples;
                half caustic = saturate(1 - 5 * abs(chop.g - cap.r + (cap.a - .5) * .62));
                color += half3(.109, .112, .074) * caustic * caustic * caustic * ripples * shallows;
                half sunlight = saturate(dot(normal, light.direction));
                color *= .58 + attenuation * (.135 + .49 * sunlight);

                float3 skyRay = reflect(-view, normal);
                half grazing = 1 - saturate(dot(normal, view));
                half haze = 1 - smoothstep(.04, .92, skyRay.y);
                half3 sky = lerp(half3(.254, .35, .469), half3(.843, .832, .774), haze);
                float2 cloudUV = (xz + 61 * skyRay.xz / max(.19, skyRay.y)) * .00132
                    + _Time.y * float2(.00042, -.00021);
                half4 clouds = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, cloudUV);
                half cloud = smoothstep(.49, .72, clouds.r * .72 + clouds.g * .28);
                sky = lerp(sky, half3(.853,.893,.91), cloud * .61);
                if (_ShoreColor.a > .5 && footprint < .64 && skyRay.y < .94)
                {
                    half3 reflection = ReflectedShore(xz, skyRay, sky, attenuation);
                    sky = lerp(reflection, sky, max(smoothstep(.41,.64,footprint), smoothstep(.71,.94,skyRay.y)));
                }
                half horizon = grazing * grazing * grazing * grazing * grazing;
                half fresnel = saturate(.055 + .157 * haze + .67 * horizon);
                sky *= .74 + attenuation * .26;
                color = lerp(color, sky, fresnel);
                float highlight = saturate(dot(skyRay, light.direction));
                half glint = exp2((highlight - 1) * lerp(222, 1060, nearField)) * ripples;
                half halo = exp2((highlight - 1) * 41) * waves;
                half sparkle = glint * lerp(.23, 1.05, nearField) + .092 * halo;
                color += half3(1, .928, .808) * light.color * attenuation * sparkle;

                half froth = smoothstep(.34, .69, .39 * chop.g + .26 * cap.b + .35 * spray.b);
                half lace = smoothstep(.34, .67, .46 * spray.r + .34 * cap.g + .20 * chop.b);
                float wash = sqrt(max(0, column)) + .28 * (swell.a - .5) + .18 * (chop.r - .5);
                float surge = wash * 6.2 + t * 1.78 + 3.7 * swell.r + 1.9 * basin.a;
                half swash = 1 - smoothstep(.034, .31, wash + .087 * sin(surge));
                half breaker = smoothstep(.67, 1.02, cos(surge) + (cap.g - .5) * .72)
                    * (1 - smoothstep(.31, 1.26, wash));
                half margin = 1 - smoothstep(.07, .92, column);
                half foam = swash * (.23 + .61 * froth) + breaker * (.16 + .54 * lace) * (.4 + .6 * froth);
                foam += margin * (.07 + .23 * lace) * froth;
                half peak = crest * .36 + sin(chopAngle) * .14 + chop.a * .59 + cap.b * .23
                    + (swell.a - .5) * .55;
                half whitecap = smoothstep(1.12, 1.32, peak) * froth * ripples * shoal;
                foam = saturate(lerp(.15 * margin, foam, waves) + whitecap * (.19 + .28 * windStrength));
                // Aerated water follows the bank. The retreating film splits into
                // fine cells in close views, then resolves to a soft white edge.
                float run = min(beachRun, depth * 4.3);
                float front = run + (basin.g - .5) * .75 + (swell.g - .5) * .61 + (chop.g - .5) * .51;
                float pulse = 3.41 * front + t * 1.49 + 2.17 * swell.r;
                half foamEdge = 1 - smoothstep(.03, .48 + .43 * footprint, front + sin(pulse) * .12);
                half curl = smoothstep(.48,1,cos(pulse)) * (1 - smoothstep(.25,2.75,front));
                half cells = smoothstep(.018,.16,abs(cap.r - spray.g + (chop.b - .5) * .37));
                half surf = foamEdge * (.27 + .39 * cells) + curl * (.15 + .5 * lace) * (.36 + .64 * cells) * ripples;
                foam = saturate(foam * .79 + _Shelf.a * surf * (.61 + .51 * froth));
                half3 spume = lerp(half3(.784, .82, .798), .68 + _Shelf.rgb * .36, _Shelf.a * .65);
                color = lerp(color, spume * (.65 + attenuation * .35), foam);
                // The flash catches the wave crests and breaks up in the ripples.
                color += FlightLight(input.world, normal) * (.041 + .085 * foam + .09 * cap.g);
                half alpha = min(.966, .868 - shallows * .59 + foam * .86 + glint * .27 + horizon * .49);
                alpha *= smoothstep(0, .031, depth);
                return half4(EstuaryFog(color, input.world, basin.g), alpha);
            }
            ENDHLSL
        }
    }
}
