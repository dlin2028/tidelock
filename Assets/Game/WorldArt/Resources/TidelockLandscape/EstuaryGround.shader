Shader "Tide/Estuary Ground"
{
    Properties
    {
        [HideInInspector] _Visibility("Visibility", 2D) = "white" {}
        [HideInInspector] _Scars("Impact scars", 2D) = "black" {}
        [HideInInspector] _Grain("Sediment grain", 2D) = "gray" {}
        [HideInInspector] _MapSize("Map size", Float) = 500
        [HideInInspector] _Alpine("Alpine", Float) = 0
        [HideInInspector] _Meadow("Meadow", 2D) = "gray" {}
        [HideInInspector] _MeadowNormal("MeadowNormal", 2D) = "gray" {}
        [HideInInspector] _Soil("Soil", 2D) = "gray" {}
        [HideInInspector] _SoilNormal("SoilNormal", 2D) = "gray" {}
        [HideInInspector] _Cliff("Cliff", 2D) = "gray" {}
        [HideInInspector] _CliffNormal("CliffNormal", 2D) = "gray" {}
        [HideInInspector] _Beach("Beach", 2D) = "gray" {}
        [HideInInspector] _BeachNormal("BeachNormal", 2D) = "gray" {}
        [HideInInspector] _Aridity("Aridity", Range(0, 1)) = 0
        [HideInInspector] _Strand("Strand", Color) = (0,0,0,0)
        [HideInInspector] _Lowland("Lowland", Color) = (0,0,0,0)
        [HideInInspector] _Highland("Highland", Color) = (0,0,0,0)
        [HideInInspector] _Summit("Summit", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Assets/Game/Signals/FlightLights.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _MapSize;
            float _Alpine;
            float _Aridity;
            float4 _Strand, _Lowland, _Highland, _Summit;
            float4 _Scars_TexelSize;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex GroundVertex
            #pragma fragment GroundFragment
            #pragma target 3.0
            #include_with_pragmas "EstuaryCommon.hlsl"

            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            TEXTURE2D(_MeadowNormal); SAMPLER(sampler_MeadowNormal);
            TEXTURE2D(_Soil); SAMPLER(sampler_Soil);
            TEXTURE2D(_SoilNormal); SAMPLER(sampler_SoilNormal);
            TEXTURE2D(_Cliff); SAMPLER(sampler_Cliff);
            TEXTURE2D(_CliffNormal); SAMPLER(sampler_CliffNormal);
            TEXTURE2D(_Beach); SAMPLER(sampler_Beach);
            TEXTURE2D(_BeachNormal); SAMPLER(sampler_BeachNormal);

            struct GroundInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 texcoord : TEXCOORD0;
            };

            struct GroundVarying
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half2 relief : TEXCOORD2;
            };

            GroundVarying GroundVertex(GroundInput v)
            {
                GroundVarying output;
                output.world = TransformObjectToWorld(v.vertex.xyz);
                output.pos = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(v.normal);
                output.relief = v.texcoord;
                return output;
            }

            struct Bedrock
            {
                half3 color;
                half3 relief;
            };

            Bedrock RockFace(float3 p, half3 up, half weather)
            {
                half3 mixAxis = up * up;
                mixAxis *= mixAxis;
                mixAxis /= mixAxis.x + mixAxis.y + mixAxis.z;
                p *= .115;
                p.y *= 1.23;
                half3 stone = SAMPLE_TEXTURE2D(_Cliff, sampler_Cliff, p.zy).rgb * mixAxis.x
                            + SAMPLE_TEXTURE2D(_Cliff, sampler_Cliff, p.xz).rgb * mixAxis.y
                            + SAMPLE_TEXTURE2D(_Cliff, sampler_Cliff, p.xy).rgb * mixAxis.z;
                half2 nx = SAMPLE_TEXTURE2D(_CliffNormal, sampler_CliffNormal, p.zy).rg * 2 - 1;
                half2 ny = SAMPLE_TEXTURE2D(_CliffNormal, sampler_CliffNormal, p.xz).rg * 2 - 1;
                half2 nz = SAMPLE_TEXTURE2D(_CliffNormal, sampler_CliffNormal, p.xy).rg * 2 - 1;
                Bedrock rock;
                rock.relief = half3(0, nx.y, nx.x) * mixAxis.x
                            + half3(ny.x, 0, ny.y) * mixAxis.y
                            + half3(nz, 0) * mixAxis.z;
                half luma = dot(stone, half3(.34, .48, .18));
                half3 strata = lerp(stone, luma.xxx, .68);
                half3 granite = half3(.963, .988, 1.021);
                half3 sandstone = half3(1.184, 1.01, .84);
                rock.color = strata * lerp(granite, sandstone, weather);
                return rock;
            }

            half4 GroundFragment(GroundVarying input) : SV_Target
            {
                float3 world = input.world;
                float2 xz = world.xz;
                half3 up = normalize(input.normal);
                half slope = saturate(1 - up.y);
                half hollow = input.relief.y;

                half4 basin = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, EstuaryRotate(xz) * .0038);
                half4 cover = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .028 + basin.ar * .17);
                half4 grit = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, EstuaryRotate(xz) * .275 + cover.ag * .077);
                float2 fieldUV = (xz + basin.ga * 3 + cover.ar * .18) * .079;
                float2 soilUV = (xz + basin.ra * .85) * .31;
                float2 sandUV = (xz + basin.gr * 3.4 + cover.ra * .63) * .37;
                if (_Aridity > .5)
                {
                    soilUV += (basin.ga * 5.3 + cover.ar * 2.6) * .31;
                    sandUV = EstuaryRotate(xz + basin.gr * 9.2 + cover.ar * 3.4) * .31;
                }
                half3 meadow = SAMPLE_TEXTURE2D(_Meadow, sampler_Meadow, fieldUV).rgb;
                half3 soil = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, soilUV).rgb;
                half3 sand = SAMPLE_TEXTURE2D(_Beach, sampler_Beach, sandUV).rgb;
                half2 grassBump = SAMPLE_TEXTURE2D(_MeadowNormal, sampler_MeadowNormal, fieldUV).rg * 2 - 1;
                half2 soilBump = SAMPLE_TEXTURE2D(_SoilNormal, sampler_SoilNormal, soilUV).rg * 2 - 1;
                half2 sandBump = SAMPLE_TEXTURE2D(_BeachNormal, sampler_BeachNormal, sandUV).rg * 2 - 1;

                // Break up the repetition of exposed wet sand on long riverbanks.
                float2 crossUV = EstuaryRotate(xz + basin.rg * 2.7) * .223;
                half blend = smoothstep(.2, .8, cover.b) * .67 + .18;
                sand = lerp(sand, SAMPLE_TEXTURE2D(_Beach, sampler_Beach, crossUV).rgb, blend);
                half2 crossBump = SAMPLE_TEXTURE2D(_BeachNormal, sampler_BeachNormal, crossUV).rg * 2 - 1;
                sandBump = lerp(sandBump, half2(.866 * crossBump.x + .5 * crossBump.y,
                    .866 * crossBump.y - .5 * crossBump.x), blend);

                half damp = smoothstep(.23, .74, basin.g * .58 + cover.r * .34 + grit.g * .08);
                half wear = cover.g * .59 + basin.r * .32 + grit.r * .09;
                half wash = saturate(hollow * .46 + slope * .95);
                half exposed = smoothstep(.492, .708, wear + (soil.g - .50) * .40 + wash * .20);
                half grass = saturate((meadow.g - meadow.b) * 6 - .32);
                half3 fieldTint = lerp(half3(1.41,1.275,1.025), half3(.928,1.087,1.112), damp);
                meadow *= lerp(half3(1.04,1.015,.965), fieldTint, grass);
                half grassLight = dot(meadow, half3(.28,.58,.14));
                meadow = lerp(meadow, grassLight.xxx, .39);
                meadow += (soil.g - .50) * .43;
                half3 loam = soil * lerp(half3(.984,.909,.798), half3(.602,.592,.549), damp);
                loam *= 1 - .29 * wash;
                half3 ground = lerp(meadow, loam, exposed);
                half2 bump = lerp(grassBump * 1.13 + soilBump * .32, soilBump, exposed);

                float bank = world.y + (cover.r - .5) * 1.3 + (grit.g - .5) * .37;
                half coast = 1 - smoothstep(.42, 1.63, bank);
                half wet = 1 - smoothstep(.035, .56, world.y + (grit.g - .5) * .14);
                half3 strand = sand * lerp(half3(1.38, 1.30, 1.13), half3(.87, .9, .85), wet);
                half3 dust = lerp(soil * half3(1.07, .90, .74), strand, damp);
                half2 duneBump = lerp(soilBump, sandBump * .52, damp);
                if (_Aridity > .5)
                {
                    half sandDetail = sand.g - SAMPLE_TEXTURE2D_LOD(_Beach, sampler_Beach, sandUV, 6).g;
                    half soilDetail = soil.g - SAMPLE_TEXTURE2D_LOD(_Soil, sampler_Soil, soilUV, 7).g;
                    half crust = smoothstep(.33, .64, wear + .18 * slope);
                    half3 earth = lerp(half3(.52, .338, .224), half3(.79, .623, .409), basin.r);
                    half3 drift = lerp(half3(.74, .531, .353), half3(.92, .784, .559), cover.r);
                    float crest = dot(xz, float2(.277, .129)) + basin.a * 6 + cover.a * 3.4 + cover.r * .71;
                    half wind = sin(crest);
                    half sandCover = smoothstep(.16, .84, .20 + damp * .65 + (crust - .5) * .39 + wind * .155);
                    half sunward = wind * .047 - .023 * sin(crest * 2);
                    dust = lerp(earth + soilDetail * 1.1, drift + sandDetail * 1.34 + sunward, sandCover);
                    dust *= .93 + (basin.g - .5) * .28 + (grit.b - .5) * .16;
                    strand = (drift + sandDetail * 1.19 + sunward * .57) * lerp(1.01, .68, wet);
                    half2 normalXZ = half2(.866 * sandBump.x + .5 * sandBump.y, .866 * sandBump.y - .5 * sandBump.x);
                    duneBump = lerp(soilBump, normalXZ * .57 + half2(.069, .031) * cos(crest), sandCover);
                }
                ground = lerp(lerp(ground, dust, _Aridity), strand, coast);
                bump = lerp(lerp(bump, duneBump, _Aridity), sandBump * .57, coast);

                half erosion = (cover.a - .5) * .098 + (grit.r - .5) * .046;
                half cliff = smoothstep(.037, .177, slope + erosion);
                if (_Alpine > .5)
                {
                    // Broad, cooler moss beds grade into warm grass and wind-scoured scree.
                    half4 zone = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .00179 + basin.ga * .047);
                    half lush = smoothstep(.36, .66, zone.g * .54 + basin.r * .32 + cover.g * .14);
                    half moss = smoothstep(.34, .71, cover.g * .47 + zone.r * .29 + grit.r * .24);
                    half3 turf = lerp(half3(1.21,1.10,.81), half3(.62,.94,.88), lush);
                    turf *= lerp(half3(.91,.93,.99), half3(1.07,1.03,.92), moss);
                    ground *= lerp(turf, half3(1.06,1.04,.97), coast);
                    // A second rotated sample breaks up repeated field patterns on large flats.
                    float2 humusUV = EstuaryRotate(xz + cover.rg * .12) * .42;
                    half3 humus = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, humusUV).rgb;
                    half2 gritBump = SAMPLE_TEXTURE2D(_SoilNormal, sampler_SoilNormal, humusUV).rg * 2 - 1;
                    half gravel = smoothstep(.38,.72, grit.a*.36 + cover.a*.42 + zone.b*.22);
                    half shingle = saturate(coast * (.24 + gravel*.94) + exposed*.29);
                    half3 pebble = humus * lerp(half3(.84,.79,.69),half3(.55,.62,.62),wet);
                    ground = lerp(ground + (humus.g-.52)*.25,pebble,.52*shingle);
                    bump += half2(.866*gritBump.x+.5*gritBump.y, .866*gritBump.y-.5*gritBump.x)*(.33+.56*shingle);
                    // Shallow, damp seams follow the waterline.
                    float contour = world.y * 14 + (cover.g-.5)*3 + (grit.r-.5)*1.52;
                    half tide = (1-smoothstep(.07,.81,abs(world.y))) * (.5+.5*cos(contour));
                    ground *= 1 - tide*.19;
                    cliff = max(cliff, smoothstep(.025,.117,slope+erosion*.65)*.77);
                }
                half summit = smoothstep(18, 35, world.y + (basin.r - .5) * 16 + grit.r);
                cliff = max(cliff, summit * .93);
                float3 strata = world + float3(basin.ar * 3, cover.g * .59).xzy;
                Bedrock rock = RockFace(strata, up, _Aridity);
                half mineral = saturate(rock.color.g - .39);
                cliff = saturate(cliff + cliff * (1 - cliff) * (mineral * 4 - .33));
                ground = lerp(ground, rock.color, cliff);
                half3 relief = lerp(half3(bump.x, 0, bump.y), rock.relief, cliff);
                if (_Alpine > .5)
                {
                    // Snow stays on shelves and in gullies. Near-vertical walls stay exposed.
                    float snowHeight = world.y + (basin.g-.5)*28 + (cover.g-.5)*12 + (grit.r-.5)*7
                                     + hollow*8 + (rock.color.r-.39)*10;
                    half ice = smoothstep(35,58,snowHeight) * smoothstep(.30,.82, up.y+.11*cover.a);
                    float bands = world.y*1.05 + dot(xz,float2(.095,-.037)) + basin.a*5.8 + cover.g*1.25;
                    half layer = cos(bands)*.048 + cos(bands*2.1)*.027;
                    half3 gneiss = rock.color * half3(.88,.98,1.12) * (.88+layer+.25*basin.g);
                    half3 frost = lerp(half3(.59,.73,.84), half3(.96,.98,1), saturate(.35+cover.g*.82-hollow*.22));
                    ground = lerp(lerp(ground,gneiss,cliff),frost,ice);
                    relief *= 1 - .68*ice;
                }
                if (_Lowland.a > .5)
                {
                    float elevation = world.y + (basin.g - .5) * 5 + (grit.a - .5) * 1.4;
                    half upland = smoothstep(3, 21, elevation) + slope * .44;
                    half3 rockTint = lerp(_Lowland.rgb, _Highland.rgb, saturate(upland));
                    rockTint = lerp(rockTint, _Summit.rgb, smoothstep(23, 62, elevation));
                    half3 tint = lerp(rockTint, _Strand.rgb, coast);
                    half detail = dot(ground, half3(.28,.58,.14));
                    ground = lerp(ground, tint * (.53 + detail * .95), .89);
                }
                half damage = EstuaryScar(xz) * smoothstep(.016, .14, world.y);
                if (damage > 0)
                {
                    // Disturbed earth, a broken lip and a charred bowl follow the terrain's own lighting.
                    half depthInScar = damage * (.79 + .42 * grit.b);
                    half disturbed = smoothstep(.015, .24, depthInScar);
                    half charred = smoothstep(.26, .64, depthInScar);
                    half3 dirt = soil * half3(.87, .67, .51) * (.78 + .44 * grit.g);
                    half3 ash = half3(.057, .048, .041) + rock.color * .14;
                    ground = lerp(ground, lerp(dirt, ash, charred), disturbed);
                    float2 uv = xz / _MapSize;
                    float2 stepUV = _Scars_TexelSize.xy;
                    half2 slopeXZ = half2(
                        SAMPLE_TEXTURE2D_LOD(_Scars, sampler_Scars, uv + float2(stepUV.x, 0), 0).r,
                        SAMPLE_TEXTURE2D_LOD(_Scars, sampler_Scars, uv + float2(0, stepUV.y), 0).r)
                        - half2(
                        SAMPLE_TEXTURE2D_LOD(_Scars, sampler_Scars, uv - float2(stepUV.x, 0), 0).r,
                        SAMPLE_TEXTURE2D_LOD(_Scars, sampler_Scars, uv - float2(0, stepUV.y), 0).r);
                    half lip = smoothstep(.14, .34, depthInScar);
                    half2 wall = clamp(slopeXZ * 2.7, -.65, .65) * (2 * lip - 1);
                    relief.xz = lerp(relief.xz, soilBump * .73 + wall, disturbed);
                    hollow += charred * .66;
                }
                half3 tangentRelief = relief - up * dot(up, relief);
                half3 normal = normalize(up + tangentRelief * lerp(1.32, 1.07, cliff));

                Light light = EstuarySun(world, false);
                half sun = saturate(dot(normal, light.direction));
                half skyAccess = (.515 + .485 * saturate(normal.y)) * (1 - saturate(hollow * .76) * .43);
                half crevice = saturate(dot(tangentRelief, tangentRelief) * 1.8);
                half3 sky = half3(.306, .374, .446) * skyAccess * (1 - crevice * .34);
                half backSlope = 1 - smoothstep(-.07, .27, dot(up, light.direction));
                half direct = sun * light.shadowAttenuation * (1 - backSlope * .85);
                half shade = 1 - saturate(hollow * .96) * .25 + saturate(-hollow * .76) * .124;
                shade *= 1.021 + (basin.a - .5) * .38 + (cover.b - .5) * .164;
                half exposure = smoothstep(.24,.73,basin.b * .72 + cover.r * .28);
                half3 overcast = lerp(half3(.78,.85,.956), half3(1.12,1.071,1.02), exposure);
                ground *= (sky + light.color * (1.013 * direct) * overcast) * shade;

                half3 view = GetWorldSpaceNormalizeViewDir(world);
                half grazing = 1 - saturate(dot(normal, view));
                half shine = saturate(dot(normal, SafeNormalize(view + light.direction)));
                half dampRock = cliff * (.26 + damp * .55);
                half sheen = saturate(wet * coast + dampRock + exposed * damp * .19);
                half specular = pow(shine, lerp(22, 87, sheen));
                ground += sheen * (light.color * specular * direct * .146 + sky * grazing * grazing * .32);
                if (_Alpine > .5)
                {
                    float2 skyUV = xz*.0011 + float2(.00068,-.00034)*_Time.y;
                    half cloud = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,skyUV+basin.rg*.016).r;
                    ground *= lerp(half3(1.1,1.07,1.02),half3(.71,.79,.88),smoothstep(.37,.76,cloud));
                    ground *= 1 - .16*saturate(hollow);
                }
                ground += FlightLight(world, normal) * (ground * .76 + .061);
                half depth = max(0, -world.y);
                half3 bed = half3(.058, .126, .146) + half3(.107, .135, .096) * basin.g;
                ground = lerp(ground, bed, 1 - exp2(-depth * .34));
                return half4(EstuaryFog(ground, world, cover.g), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
