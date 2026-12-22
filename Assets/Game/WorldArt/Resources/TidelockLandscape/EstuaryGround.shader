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
        [HideInInspector] _Biome("Biome", Float) = 0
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
            float _Biome;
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

            // Matches Biome in Core/Types.cs. Zero retains the authored chart materials.
            static const float Temperate = 1, Desert = 2, Volcanic = 3, Frozen = 4, Tropical = 5, Lunar = 6;

            struct GroundInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 texcoord : TEXCOORD0;
            };

            struct GroundVarying
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 relief : TEXCOORD2;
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

            // Neighbouring triangles share the same texture transforms along their
            // common edge. Interpolate the samples, never the UVs or mip gradients.
            struct Patches
            {
                float4 a, b, c;
                half3 weights;
                half contrast;
                float2 dx, dy;
            };

            float2 Turn(float2 p, float2 axis)
            {
                return float2(axis.x * p.x - axis.y * p.y, axis.y * p.x + axis.x * p.y);
            }

            float4 PatchTransform(float2 id, float2 uv)
            {
                float3 h = frac(id.xyx * float3(.1031, .1030, .0973));
                h += dot(h, h.yzx + 33.33);
                float3 seed = frac((h.xxy + h.yzz) * h.zyx);
                float2 axis;
                sincos(seed.z * 6.2831853, axis.y, axis.x);
                return float4(Turn(uv, axis) + seed.xy, axis);
            }

            Patches SurfacePatches(float2 uv)
            {
                float2 lattice = float2(uv.x - .57735027 * uv.y, 1.15470054 * uv.y) * 1.52;
                float2 cell = floor(lattice);
                float2 f = frac(lattice);
                float flip = step(1, f.x + f.y);
                float2 sides = lerp(f, 1 - f, flip);
                float3 w = float3(1 - sides.x - sides.y, sides);
                w *= w;
                Patches p;
                p.weights = w / (w.x + w.y + w.z);
                // Mixing independent samples lowers variance between patch centres.
                p.contrast = rsqrt(dot(p.weights, p.weights));
                p.a = PatchTransform(cell + flip, uv);
                p.b = PatchTransform(cell + float2(1 - flip, flip), uv);
                p.c = PatchTransform(cell + float2(flip, 1 - flip), uv);
                p.dx = ddx(uv);
                p.dy = ddy(uv);
                return p;
            }

            half4 PatchSample(TEXTURE2D_PARAM(tex, samp), Patches p, float4 transform, bool normalMap)
            {
                half4 value = SAMPLE_TEXTURE2D_GRAD(tex, samp, transform.xy,
                    Turn(p.dx, transform.zw), Turn(p.dy, transform.zw));
                if (normalMap)
                    value.xy = Turn(value.xy * 2 - 1, float2(transform.z, -transform.w));
                return value;
            }

            half4 BlendPatches(TEXTURE2D_PARAM(tex, samp), Patches p, bool normalMap)
            {
                return PatchSample(TEXTURE2D_ARGS(tex, samp), p, p.a, normalMap) * p.weights.x
                     + PatchSample(TEXTURE2D_ARGS(tex, samp), p, p.b, normalMap) * p.weights.y
                     + PatchSample(TEXTURE2D_ARGS(tex, samp), p, p.c, normalMap) * p.weights.z;
            }

            half4 GroundNoise(float2 uv)
            {
                half4 grain;
                if (_Biome == 0)
                    grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv);
                else
                {
                    Patches p = SurfacePatches(uv);
                    grain = BlendPatches(TEXTURE2D_ARGS(_Grain, sampler_Grain), p, false);
                    grain = saturate(.5 + (grain - .5) * p.contrast);
                }
                return grain;
            }

            // Rotate the diffuse and normal together, then return the normal to the
            // original tangent frame. Centre contrast correction on each scan's mean RGB.
            void GroundLayer(TEXTURE2D_PARAM(diffuse, diffuseSampler), TEXTURE2D_PARAM(normals, normalSampler),
                float2 uv, half3 mean, out half3 color, out half2 bump)
            {
                if (_Biome == 0)
                {
                    color = SAMPLE_TEXTURE2D(diffuse, diffuseSampler, uv).rgb;
                    bump = SAMPLE_TEXTURE2D(normals, normalSampler, uv).xy * 2 - 1;
                }
                else
                {
                    Patches p = SurfacePatches(uv);
                    half3 albedo = BlendPatches(TEXTURE2D_ARGS(diffuse, diffuseSampler), p, false).rgb;
                    color = saturate(mean + (albedo - mean) * p.contrast);
                    bump = BlendPatches(TEXTURE2D_ARGS(normals, normalSampler), p, true).xy * p.contrast;
                }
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

            // A raised impact rim and a shallower inner bowl. Keep each rim inside
            // its jittered cell so neighboring cells need no additional texture reads.
            half Impact(float2 uv, half grit, inout half2 bump)
            {
                float2 cell = floor(uv);
                float3 f = frac(cell.xyx * float3(.1031, .1030, .0973));
                f += dot(f, f.yzx + 33.33);
                float3 mark = frac((f.xxy + f.yzz) * f.zyx);
                float radius = .075 + .256 * mark.z * mark.z;
                float2 delta = frac(uv) - lerp(.5, mark.xy, .72 - 1.91 * radius);
                float d = length(delta);
                half r = d / radius + (grit - .5) * .13;
                half rim = 1 - smoothstep(.02, .34, abs(r - .87));
                half bowl = 1 - smoothstep(.41, .83, r);
                half wall = smoothstep(.28, .67, r) * (1 - smoothstep(.67, .91, r));
                half lip = smoothstep(.85, 1, r) * (1 - smoothstep(1, 1.21, r));
                float2 footprint = fwidth(uv);
                half scale = 1 - smoothstep(.12, .65, max(footprint.x, footprint.y) / radius);
                bump += delta / max(.001,d) * (.29 * lip - .62 * wall) * scale;
                return (rim * .118 - bowl * .078) * scale;
            }

            half4 GroundFragment(GroundVarying input) : SV_Target
            {
                float3 world = input.world;
                float2 xz = world.xz;
                half3 up = normalize(input.normal);
                half slope = saturate(1 - up.y);
                half outcrop = input.relief.y < -1.5 ? 1 : 0;
                half hollow = lerp(input.relief.y, 0, outcrop);

                half4 basin = GroundNoise(EstuaryRotate(xz) * .0038);
                half4 cover = GroundNoise(xz * .028 + basin.ar * .17);
                // The seabed is nearly opaque at depth. Avoid shading a second
                // landscape underneath the open ocean.
                if (_Biome > 0 && world.y < -8)
                {
                    half3 floorColor = half3(.132,.228,.241) * (.87 + .29 * basin.r) * exp2(world.y * .127);
                    return half4(EstuaryFog(floorColor, world, cover.g), 1);
                }
                half4 grit = GroundNoise(EstuaryRotate(xz) * .275 + cover.ag * .077);
                float2 fieldUV = (xz + basin.ga * 3 + cover.ar * .18) * .079;
                float2 soilUV = (xz + basin.ra * .85) * .31;
                float2 sandUV = (xz + basin.gr * 3.4 + cover.ra * .63) * .37;
                if (_Aridity > .5 && _Biome != Volcanic)
                {
                    soilUV += (basin.ga * 5.3 + cover.ar * 2.6) * .31;
                    sandUV = EstuaryRotate(xz + basin.gr * 9.2 + cover.ar * 3.4) * .31;
                }
                half3 meadow, soil, sand;
                half2 grassBump, soilBump, sandBump;
                GroundLayer(TEXTURE2D_ARGS(_Meadow, sampler_Meadow), TEXTURE2D_ARGS(_MeadowNormal, sampler_MeadowNormal),
                    fieldUV, half3(.314,.308,.110), meadow, grassBump);
                GroundLayer(TEXTURE2D_ARGS(_Soil, sampler_Soil), TEXTURE2D_ARGS(_SoilNormal, sampler_SoilNormal),
                    soilUV, half3(.554,.505,.388), soil, soilBump);
                GroundLayer(TEXTURE2D_ARGS(_Beach, sampler_Beach), TEXTURE2D_ARGS(_BeachNormal, sampler_BeachNormal),
                    sandUV, half3(.495,.462,.392), sand, sandBump);
                if (_Biome == 0)
                {
                    float2 crossUV = EstuaryRotate(xz + basin.rg * 2.7) * .223;
                    half blend = smoothstep(.2, .8, cover.b) * .67 + .18;
                    sand = lerp(sand, SAMPLE_TEXTURE2D(_Beach, sampler_Beach, crossUV).rgb, blend);
                    half2 crossBump = SAMPLE_TEXTURE2D(_BeachNormal, sampler_BeachNormal, crossUV).rg * 2 - 1;
                    sandBump = lerp(sandBump, Turn(crossBump, float2(.866,-.5)), blend);
                }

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
                if (_Aridity > .5 && _Biome != Volcanic)
                {
                    half sandDetail = sand.g - (_Biome == Desert ? .462 : SAMPLE_TEXTURE2D_LOD(_Beach, sampler_Beach, sandUV, 6).g);
                    half soilDetail = soil.g - (_Biome == Desert ? .505 : SAMPLE_TEXTURE2D_LOD(_Soil, sampler_Soil, soilUV, 7).g);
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
                if (_Alpine > .5 && _Biome == 0)
                {
                    half4 zone = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .00179 + basin.ga * .047);
                    half lush = smoothstep(.36, .66, zone.g * .54 + basin.r * .32 + cover.g * .14);
                    half moss = smoothstep(.34, .71, cover.g * .47 + zone.r * .29 + grit.r * .24);
                    half3 turf = lerp(half3(1.21,1.10,.81), half3(.62,.94,.88), lush);
                    turf *= lerp(half3(.91,.93,.99), half3(1.07,1.03,.92), moss);
                    ground *= lerp(turf, half3(1.06,1.04,.97), coast);
                    float2 humusUV = EstuaryRotate(xz + cover.rg * .12) * .42;
                    half3 humus = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, humusUV).rgb;
                    half2 gritBump = SAMPLE_TEXTURE2D(_SoilNormal, sampler_SoilNormal, humusUV).rg * 2 - 1;
                    half gravel = smoothstep(.38,.72, grit.a*.36 + cover.a*.42 + zone.b*.22);
                    half shingle = saturate(coast * (.24 + gravel*.94) + exposed*.29);
                    half3 pebble = humus * lerp(half3(.84,.79,.69),half3(.55,.62,.62),wet);
                    ground = lerp(ground + (humus.g-.52)*.25,pebble,.52*shingle);
                    bump += half2(.866*gritBump.x+.5*gritBump.y, .866*gritBump.y-.5*gritBump.x)*(.33+.56*shingle);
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
                if (_Alpine > .5 && _Biome == 0)
                {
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
                half ember = 0;
                if (_Biome > 0)
                {
                    // A second footprint keeps the scanned surfaces readable when their
                    // fine layers have mipmapped down to a uniform colour.
                    float2 reachUV = EstuaryRotate(xz + basin.ga * 8 + cover.gr * .57) * .0127;
                    half3 deposit;
                    half2 furrow;
                    GroundLayer(TEXTURE2D_ARGS(_Soil, sampler_Soil), TEXTURE2D_ARGS(_SoilNormal, sampler_SoilNormal),
                        reachUV, half3(.554,.505,.388), deposit, furrow);
                    furrow = Turn(furrow, float2(.866,-.5));
                    half4 zone = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .00167 + basin.ga * .06);
                    half moisture = smoothstep(.32, .71, zone.g * .37 + basin.g * .34 + cover.a * .19
                        + grit.a * .10 + hollow * .11);
                    half fleck = (deposit.g - .502) * .71 + (soil.g - .502) * .32;
                    half scoured = cover.g * .29 + basin.r * .29 + zone.r * .24 + grit.r * .18
                        + (deposit.r - .55) * .38 + (soil.g - .5) * .25;
                    exposed = smoothstep(.552, .72, scoured + .07 * wash - .035 * moisture);
                    half weather = saturate(moisture * .85 + wash * .27);
                    half3 grassTone = lerp(half3(.44,.429,.239), half3(.239,.339,.156), weather);
                    if (_Biome == Tropical) grassTone = lerp(half3(.42,.492,.181), half3(.134,.313,.129), weather);
                    half3 turf = grassTone + (meadow - half3(.314,.308,.11)) * .86 + fleck * .38;
                    half3 earth = soil * lerp(half3(1.18,1.08,.94), half3(.645,.579,.472), moisture) + fleck * .57;
                    half3 terrain = lerp(turf, earth, exposed);
                    half2 grainNormal = lerp(grassBump * 1.13 + soilBump * .26, soilBump, exposed);
                    half shingle = smoothstep(.43, .72, scoured + slope * .7 + hollow * .19);
                    half3 beach = sand * _Strand.rgb * 2.12 + fleck * .81;
                    beach = lerp(beach, earth * .91, shingle * .75);
                    beach *= lerp(half3(1,1,1), half3(.53,.62,.66), wet);
                    coast = 1 - smoothstep(.53, 1.66, bank + fleck * 3 + (basin.g - .5) * 1.95);
                    if (_Biome == Desert)
                    {
                        // Slip faces run across the wind, broken by rocky ground.
                        float crest = dot(xz, float2(.377, .195)) + basin.g * 5 + basin.a * 12 + cover.r * .43;
                        half drift = smoothstep(.29,.67, basin.r * .65 + cover.r * .35) * (1 - wash);
                        half lee = smoothstep(.44,.99,sin(crest));
                        half ripple = sin(crest * 23 + grit.a * 1.6) * (1 - smoothstep(.041,.33,fwidth(crest)));
                        terrain = lerp(dust, half3(.817,.639,.404) + (sand.g - .46) * .61, drift * .68);
                        terrain += fleck * .56 - drift * (.083 * lee + .019 * ripple);
                        grainNormal = duneBump + half2(.894,.447) * drift * (.23 * cos(crest) + .066 * ripple);
                    }
                    if (_Biome == Volcanic || _Biome == Lunar)
                    {
                        half oxide = smoothstep(.32, .69, scoured + moisture * .12 + fleck * .53);
                        half3 ash = _Biome == Volcanic ? lerp(half3(.193,.171,.162),half3(.527,.275,.158),oxide)
                            : lerp(half3(.27,.269,.314),half3(.621,.597,.588),oxide);
                        terrain = ash + (sand.g - .46) * .43 + fleck * .73;
                        grainNormal = soilBump * .89 + sandBump * .54;
                        if (_Biome == Lunar)
                        {
                            float2 p = xz + (basin.ga - .5) * 1.61;
                            terrain += Impact(p * .018 + .37, cover.g, grainNormal);
                            terrain += Impact(p * .057 + .18, grit.g, grainNormal);
                            terrain += Impact(p * .247, grit.b, grainNormal);
                        }
                        beach = terrain * (1 - .39 * wet);
                    }
                    // The ground channel carries broad disturbance around mineral sites
                    // and shaded humus in groves. Break the edges with fine soil detail.
                    if (_Biome == Temperate || _Biome == Tropical)
                    {
                        half soilCover = input.relief.x + (scoured - .5) * .78;
                        half clear = smoothstep(.27,.82,soilCover);
                        terrain = lerp(terrain, earth * half3(1.12,.97,.85), clear * .83);
                        grainNormal = lerp(grainNormal, soilBump, clear);
                        terrain *= lerp(half3(1,1,1), half3(.66,.81,.63), smoothstep(.14, .76, -soilCover));
                    }
                    terrain = lerp(terrain, beach, coast);
                    grainNormal = lerp(grainNormal, sandBump * .74 + soilBump * shingle, coast) + furrow * .42;

                    // Broken gneiss, scree fans and dark damp joints on the windward faces.
                    Bedrock ledge = RockFace((world + float3(basin.g, basin.a, basin.r) * 3.4) * .173, up, _Aridity);
                    half rubble = smoothstep(.18, .83, hollow + scoured - .46);
                    half face = smoothstep(.027, .207, slope + erosion * .62 + (ledge.color.g - .36) * min(.36, slope * 3));
                    cliff = max(outcrop, max(face, max(summit, rubble * .83)));
                    half3 stone = rock.color * .78 + ledge.color * .716 - .164;
                    half fissure = smoothstep(.15, .38, ledge.color.g + (rock.color.g - .39) * .29);
                    stone *= lerp(half3(.69,.75,.85), half3(1.17,1.13,1.08), fissure);
                    stone *= 1 - wet * .36;
                    if (_Biome == Volcanic)
                    {
                        stone *= lerp(half3(.54,.59,.68), half3(.94,.56,.39), moisture);
                        ember = smoothstep(.58,.8, basin.a) * (1 - smoothstep(.095,.19, ledge.color.g + rock.relief.y * .086))
                            * face * (1 - wet);
                    }
                    if (_Biome == Desert) stone *= half3(1.31,1.04,.82);
                    if (_Biome == Lunar) stone *= half3(.94,.941,1.13);
                    ground = lerp(terrain, stone, cliff);
                    relief = lerp(half3(grainNormal.x, 0, grainNormal.y), rock.relief + ledge.relief * 1.28, cliff);
                    if (_Biome == Frozen || _Biome == Temperate)
                    {
                        // Snow adheres to upward-facing ledges, scours off exposed crests.
                        half snowLine = _Biome == Frozen ? .63 : 46;
                        half drift = (basin.g - .5) * 16 + (cover.g - .5) * 7 + fleck * 17;
                        half snow = smoothstep(snowLine - 2, snowLine + 3, world.y + drift + hollow * 2);
                        snow *= smoothstep(.42, .84, up.y + ledge.color.g * .32 + fleck);
                        half3 powder = lerp(half3(.575,.712,.81),half3(.949,.96,.964), saturate(.31 + moisture * .53 + fleck * 1.72));
                        if (_Biome == Frozen) ground = lerp(half3(.317,.466,.541) + fleck, stone * half3(.82,.93,1.08), max(cliff, shingle));
                        ground = lerp(ground, powder + (sand.g - .46) * .23, snow);
                        relief *= 1 - .58 * snow;
                    }
                    ground = max(.068, ground);
                }
                else if (_Lowland.a > .5)
                {
                    float elevation = world.y + (basin.g - .5) * 5 + (grit.a - .5) * 1.4;
                    half upland = smoothstep(3, 21, elevation) + slope * .44;
                    half3 tint = lerp(_Lowland.rgb, _Highland.rgb, saturate(upland));
                    tint = lerp(tint, _Summit.rgb, smoothstep(23, 62, elevation));
                    tint = lerp(tint, _Strand.rgb, coast);
                    ground = lerp(ground, tint * (.53 + dot(ground, half3(.28,.58,.14)) * .95), .89);
                }
                half damage = EstuaryScar(xz) * smoothstep(.016, .14, world.y);
                if (damage > 0)
                {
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
                light.shadowAttenuation = min(light.shadowAttenuation, input.relief.z);
                light.shadowAttenuation *= CloudTransmission(world, light.direction, basin.r);
                half sun = saturate(dot(normal, light.direction));
                half skyAccess = (.515 + .485 * saturate(normal.y)) * (1 - saturate(hollow * .76) * .43);
                half crevice = saturate(dot(tangentRelief, tangentRelief) * 1.8);
                half3 sky = half3(.306, .374, .446) * skyAccess * (1 - crevice * .34);
                if (_Biome > 0)
                {
                    sky = half3(.448,.51,.571) * (.65 + .35 * up.y) * input.relief.w * (1 - crevice * .21);
                }
                half backSlope = 1 - smoothstep(-.07, .27, dot(up, light.direction));
                half direct = sun * light.shadowAttenuation * (1 - backSlope * .85);
                half shade = 1 - saturate(hollow * .96) * .25 + saturate(-hollow * .76) * .124;
                shade *= 1.021 + (basin.a - .5) * .38 + (cover.b - .5) * .164;
                half exposure = smoothstep(.24,.73,basin.b * .72 + cover.r * .28);
                half3 overcast = lerp(half3(.78,.85,.956), half3(1.12,1.071,1.02), exposure);
                if (_Biome > 0)
                {
                    half shadeCloud = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, xz * .00132 + _Time.y * float2(.00042,-.00021) + basin.ga * .028).r;
                    direct *= lerp(.98, .49, smoothstep(.44,.8,shadeCloud));
                    shade = 1 - saturate(hollow) * .15 + (basin.a - .5) * .28;
                }
                ground *= (sky + light.color * (1.013 * direct) * overcast) * shade;

                half3 view = GetWorldSpaceNormalizeViewDir(world);
                half grazing = 1 - saturate(dot(normal, view));
                half shine = saturate(dot(normal, SafeNormalize(view + light.direction)));
                half dampRock = cliff * (.26 + damp * .55);
                half sheen = saturate(wet * coast + dampRock + exposed * damp * .19);
                half specular = pow(shine, lerp(22, 87, sheen));
                ground += sheen * (light.color * specular * direct * .146 + sky * grazing * grazing * .32);
                if (_Alpine > .5 && _Biome == 0)
                {
                    float2 skyUV = xz*.0011 + float2(.00068,-.00034)*_Time.y;
                    half cloud = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,skyUV+basin.rg*.016).r;
                    ground *= lerp(half3(1.1,1.07,1.02),half3(.71,.79,.88),smoothstep(.37,.76,cloud));
                    ground *= 1 - .16*saturate(hollow);
                }
                ground += half3(1.7,.361,.059) * ember * (.44 + .09 * sin(_Time.y * 1.6 + basin.a * 16)) * (1 - damage);
                ground += FlightLight(world, normal) * (ground * .76 + .061);
                half depth = max(0, -world.y);
                half3 bed = half3(.058, .126, .146) + half3(.107, .135, .096) * basin.g;
                if (_Biome > 0)
                {
                    half reef = smoothstep(.35,.69, basin.r * .42 + cover.g * .32 + rock.color.g * .35);
                    bed = lerp(sand * half3(.79,1.02,.96), rock.color * half3(.41,.69,.64), reef);
                    bed *= exp2(-depth * .127);
                }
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
