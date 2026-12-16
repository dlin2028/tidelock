Shader "Tide/Fleet Armor"
{
    Properties
    {
        _FleetLivery ("Livery", Color) = (0.3,0.87,0.89,1)
        _FleetState ("Fade / Build altitude / Completion / Power", Vector) = (1,0,1,1)
        [HideInInspector] _FleetPulse ("Local outlet / Heat or charge", Vector) = (0,0,0,0)
        _Weather ("Finish", 2D) = "gray" {}
        _Stone ("Rock face", 2D) = "gray" {}
        _Studio ("Studio", Float) = 0
        [HideInInspector] _StudioTime ("Studio time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Assets/Game/Signals/FlightLights.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/Game/WorldArt/DepthAir.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _FleetLivery;
            float4 _FleetState;
            float4 _FleetPulse;
            float _StudioTime;
            float _Studio;
        CBUFFER_END

        #if defined(UNITY_INSTANCING_ENABLED)
        UNITY_INSTANCING_BUFFER_START(Fleet)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetLivery)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetState)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetPulse)
        UNITY_INSTANCING_BUFFER_END(Fleet)
        #endif

        float _FleetClock;
        TEXTURE2D(_Weather);
        SAMPLER(sampler_Weather);
        TEXTURE2D(_Stone);
        SAMPLER(sampler_Stone);

        struct Attributes
        {
            float3 vertex : POSITION;
            float3 normal : NORMAL;
            float2 texcoord : TEXCOORD0;
            float4 texcoord1 : TEXCOORD1;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        void Deform(inout Attributes v)
        {
            if (UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetState).w < 0)
            {
                float buckle = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetLivery).a;
                float3 p = v.vertex;
                float rib = dot(p.xz, float2(1.37,2.9)) + p.y * 1.19;
                float dent = abs(frac(rib) - .5);
                v.vertex.y -= buckle * (.017 + .16 * dent) * saturate(p.y * 2.1);
                v.vertex.x += buckle * (.061 * dent + .089 * max(p.y,0) * (dent - .25));
                return;
            }
            if (v.texcoord1.x < -.5 && v.texcoord1.x > -1.5)
            {
                float3 anchor = GetObjectToWorldMatrix()._m03_m13_m23;
                float gust = _FleetClock * 1.8 + dot(anchor.xz, float2(.41,.36));
                float flutter = sin(gust * 2.7 + v.vertex.y * 4 + v.vertex.x * 2.1);
                v.vertex.xz += float2(1,.32) * v.vertex.y * (.016 * sin(gust) + .007 * flutter);
            }
        }

        // Factory projects carry their cutting plane in the unused emitter vector.
        // Compute the signed distance before interpolation to keep world coordinates at full precision.
        float CutDistance(float3 world, float4 state)
        {
            if (state.z < 0)
                return state.y - dot(world, UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetPulse).xyz);
            return state.y - world.y;
        }

        float Coverage(float2 pixel, float4 state)
        {
            if (state.x < .999)
                clip(state.x - frac(52.9829189 * frac(dot(floor(pixel), float2(.06711056,.00583715)))));
            if (state.z >= .999) return 0;
            float cut = state.y;
            clip(cut);
            return 1 - smoothstep(.025,.17,cut);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ArtVertex
            #pragma fragment ArtFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma instancing_options forcemaxcount:128 assumeuniformscaling
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            struct Varying
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                half4 coat : TEXCOORD2;
                half4 finish : TEXCOORD3;
                float3 local : TEXCOORD4;
                half4 state : TEXCOORD5;
                half4 blendScale : TEXCOORD6;
                float2 uv : TEXCOORD7;
                nointerpolation half4 response : TEXCOORD8;
            };

            Varying ArtVertex(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Deform(v);
                Varying o;
                o.world = TransformObjectToWorld(v.vertex);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.normal);
                float4 state = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetState);
                o.state = state;
                o.state.y = CutDistance(o.world, state);
                half4 livery = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetLivery);
                half3 team = livery.rgb;
                o.state.w += step(.999, o.state.w) * livery.a;
                half tactical = lerp(smoothstep(15, 49, unity_OrthoParams.y), 1 - smoothstep(220, 420, _ScreenParams.y), _Studio);
                half accent = saturate(v.texcoord1.x);
                half plate = step(.01, accent) * step(.31, v.texcoord1.w);
                accent = saturate(accent + tactical * plate * .405);
                half3 enamel = lerp(team * half3(.643,.524,.555) + half3(.093,.059,.045), team, tactical);
                o.coat = half4(lerp(v.color.rgb, enamel, accent), v.color.a);
                if (o.state.z > 1.5) o.coat.rgb = lerp(team, v.color.rgb, .25);
                o.finish = v.texcoord1;
                o.finish.x = v.texcoord1.x + tactical * plate * .38;
                o.uv = v.texcoord;
                o.response = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetPulse);
                if (o.state.z < 0) o.response = 0;
                if (o.state.w < 0) o.response.x = livery.a;
                o.local = v.vertex;
                half3 w = v.normal * v.normal;
                o.blendScale = half4(w * w, length(GetObjectToWorldMatrix()._m00_m10_m20));
                return o;
            }

            half4 Weathering(Varying i)
            {
                float3 p = i.local * .72 + float3(.28,.41,.13);
                half3 w = i.blendScale.xyz / max(.001, dot(i.blendScale.xyz, half3(1,1,1)));
                half4 side = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, p.zy);
                half4 roof = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, p.xz);
                half4 front = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, p.xy);
                return side * w.x + roof * w.y + front * w.z;
            }

            half3 CoatNormal(float3 position, half3 n, float height, float amount)
            {
                float3 dx = ddx(position), dy = ddy(position);
                float3 u = cross(dy,n), v = cross(n,dx);
                float det = dot(dx,u);
                float3 slope = (ddx(height) * u + ddy(height) * v) * amount * sign(det) / max(abs(det), 1e-9);
                return normalize(n - slope * rsqrt(1 + 3 * dot(slope, slope)));
            }

            float3 SkyReflection(float3 ray, float3 sun, float roughness)
            {
                float blur = .025 + .67 * roughness * roughness;
                float horizon = smoothstep(-blur, blur, ray.y);
                float3 earth = lerp(float3(.062,.056,.041), float3(.23,.22,.185), saturate(1 + ray.y));
                float3 sky = lerp(float3(.79,.818,.83), float3(.125,.187,.277), sqrt(saturate(ray.y)));
                float haze = saturate(dot(ray, sun));
                sky += float3(1.38,1.15,.87) * pow(haze, 9) * (1 - roughness);
                return lerp(earth, sky, horizon);
            }

            float3 SurfaceLight(float3 paint, half3 n, half3 view, half3 sun, half3 lightColor,
                half attenuation, half ao, float metal, float roughness)
            {
                float3 h = SafeNormalize((float3)view + sun);
                float nv = saturate(dot(n,view));
                float nl = saturate(dot(n,sun));
                float nh = saturate(dot(n,h));
                float vh = saturate(dot(view,h));
                float alpha = roughness * roughness;
                float a2 = alpha * alpha;
                float denom = 1 + nh * nh * (a2 - 1);
                float distribution = a2 / max(denom * denom, 1e-7);
                float k = (1 + roughness) * (1 + roughness) * .125;
                float visibility = .25 / (lerp(nl,1,k) * lerp(nv,1,k));
                float3 f0 = lerp(.035, paint, metal);
                float3 fresnel = f0 + (1 - f0) * pow(1 - vh, 5);
                float3 direct = (paint * (1 - metal) * (1 - fresnel) + distribution * visibility * fresnel)
                    * nl * attenuation * lightColor * 1.78;
                float up = saturate(n.y * .5 + .5);
                float3 skylight = lerp(float3(.139,.126,.109), float3(.332,.387,.449), up * up);
                float3 env = SkyReflection(reflect(-view,n), sun, roughness);
                float3 reflection = f0 + (max(1 - roughness,f0) - f0) * pow(1 - nv, 5);
                float3 indirect = skylight * paint * (1 - metal) + env * reflection * (1 - .75 * roughness);
                return direct * lerp(.36,1,ao) + indirect * ao * lerp(.35,1,ao);
            }

            float3 EmitterLight(float3 color, Varying i, half glow, half seam, half grain, half detail)
            {
                float3 delta = i.response.xyz - i.local;
                float reach = clamp(i.response.z, .24, .97);
                float back = delta.z / reach;
                float radius = .05 + .078 * reach;
                float radial = dot(delta.xy, delta.xy) / (radius * radius);
                half mask = (1 - smoothstep(.55, 1.8, radial)) * smoothstep(-.17, -.04, back);
                mask *= 1 - smoothstep(.075, .82, back);
                half energy = abs(i.response.w) * mask;
                if (i.response.w > 0)
                {
                    half temp = saturate(energy * (.95 + .16 * glow + .19 * seam + .31 * (grain - .5)));
                    half red = temp * temp;
                    half gold = red * red;
                    half3 steel = half3(2.4 * red, 1.48 * gold, .73 * gold * gold);
                    return color * (1 - .92 * smoothstep(.018, .67, temp)) + steel;
                }

                half wave = abs(frac(back * 5 + _FleetClock * 3) - .5);
                half ring = lerp(.19, 1 - smoothstep(.025, .19, wave), detail);
                half tip = 1 - smoothstep(.015, .18, back);
                half current = energy * (.26 + .53 * glow + .65 * seam + ring + .58 * tip);
                half arc = saturate(current * energy);
                half3 coil = current * half3(.013,.68,1.84) + arc * arc * half3(.87,.54,.21);
                return color * (1 - .86 * energy) + coil;
            }

            half4 ArtFragment(Varying i) : SV_Target
            {
                half assembly = Coverage(i.pos.xy, i.state);
                half3 n = normalize(i.n);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                if (i.state.z > 1.5)
                {
                    half light = .48 + .61 * saturate(dot(n, half3(.53,.81,.25)));
                    half rim = 1 - saturate(dot(n,view));
                    return half4(i.coat.rgb * light + rim * rim * .32, 1);
                }
                float4 shadowCoord = TransformWorldToShadowCoord(i.world, false);
                Light mainLight = GetMainLight(shadowCoord, i.world, half4(1,1,1,1), true, false);
                half3 sun = normalize(lerp(mainLight.direction, float3(.53,.81,.32), _Studio));
                half shadow = mainLight.shadowAttenuation;
                half attenuation = lerp(shadow, .38 + .62 * shadow, _Studio);
                half4 grit = Weathering(i);
                if (i.finish.x < -2.5)
                {
                    float3 p = i.world * .136;
                    half3 w = pow(abs(n), 4);
                    w /= max(.001, w.x + w.y + w.z);
                    half3 stone = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, p.zy).rgb * w.x
                                + SAMPLE_TEXTURE2D(_Stone, sampler_Stone, p.xz).rgb * w.y
                                + SAMPLE_TEXTURE2D(_Stone, sampler_Stone, p.xy).rgb * w.z;
                    n = CoatNormal(i.world, n, stone.g, .177);
                    half3 light = half3(.258,.321,.392) + mainLight.color * saturate(dot(n, sun)) * attenuation;
                    half3 rock = i.coat.rgb * max(.24, stone * 2.17) * (.59 + .8 * grit.b);
                    return half4(TideAir(rock * light * i.coat.a, i.world), 1);
                }
                if (i.finish.x < -.5)
                {
                    half leaf = i.finish.x > -1.5;
                    half wrap = saturate(dot(-n, sun)) * leaf * .33 * attenuation;
                    half3 ambient = lerp(half3(.295,.277,.259),half3(.455,.535,.64),saturate(.5 + n.y * .5));
                    half3 light = ambient + saturate(dot(n,sun)) * mainLight.color * .74 * attenuation;
                    half3 foliage = lerp(i.coat.rgb, dot(i.coat.rgb, half3(.26,.62,.12)).xxx, .31 * leaf);
                    half3 plant = foliage * (light + wrap * half3(1,.89,.57));
                    plant *= (.70 + .44 * grit.r + .10 * grit.g) * i.coat.a;
                    return half4(TideAir(plant, i.world), 1);
                }

                float2 pixel = fwidth(i.uv);
                float2 margin = min(i.uv, 1 - i.uv) / max(pixel,.00001);
                half edge = (1 - smoothstep(.03, 1.15, min(margin.x, margin.y))) *
                    (1 - smoothstep(.045, .35, max(pixel.x, pixel.y)));
                half detail = 1 - smoothstep(.012, .051, length(fwidth(i.local)));
                half lens = 1 - smoothstep(.20,.31,i.finish.w);
                half glow = saturate(i.finish.y);
                half mark = i.finish.x;
                half panel = detail * (1 - lens) * (1 - glow);
                half seam = saturate((.51 - grit.a) * 2.6) * panel;
                half lip = saturate((grit.a - .715) * 4.8) * panel;
                half scratch = smoothstep(.58,.94,grit.g);
                half wornEdge = edge * smoothstep(.28,.71,grit.r) + lip * smoothstep(.27,.65,grit.r);
                half wear = saturate(wornEdge + scratch * .89) * panel;
                half pits = saturate((.45 - grit.b) * 3.6 + (1 - i.coat.a) * .91 + seam * .3);
                half dust = pits * (1 - lens) * (1 - wear);
                float metal = lerp(i.finish.z * (1 - dust * .67), .77, wear);
                float rough = i.finish.w + (grit.r - .48) * .32 + dust * .19 - wear * .155;
                float3 spread = fwidth(n);
                rough = clamp(sqrt(rough * rough + min(.12, .15 * dot(spread, spread))), .19, .90);
                n = CoatNormal(i.world, n, grit.a * .0037 + grit.g * .00063 + grit.r * .00084, panel * i.blendScale.w);
                float3 paint = i.coat.rgb * (.38 + .35 * grit.r + .48 * grit.b + .33 * grit.a);
                half ochre = (1 - smoothstep(.035,.23,grit.g)) * panel;
                paint = lerp(paint, half3(.87,.576,.185), ochre);
                half3 grime = lerp(half3(.221,.153,.096), half3(.423,.348,.237), saturate(grit.r + .18));
                paint = lerp(paint, grime, dust * .51 * saturate(.33 + i.finish.z));
                paint = lerp(paint, half3(.67,.627,.548), wear * .88);
                paint *= 1 - .59 * seam + .08 * lip;
                float ao = saturate(1 - (1 - i.coat.a) * 1.42) * (1 - .46 * seam);
                if (i.finish.y < 0)
                {
                    float pitch = i.uv.y * -i.finish.y;
                    half resolved = 1 - smoothstep(.22,.65,fwidth(pitch));
                    half groove = smoothstep(.23,.4,abs(frac(pitch) - .5));
                    half frame = smoothstep(.33,.43,abs(i.uv.x - .5));
                    half slat = lerp(.58, 1 - groove, resolved);
                    paint *= lerp(.31 + slat * 1.15, 1.65, frame);
                    ao *= lerp(.46 + .54 * slat, 1, frame);
                }
                if (i.state.w < 0)
                {
                    half burn = saturate(.48 + 2.8 * (grit.b - .47) + (grit.r - .48) * .84);
                    half3 scale = lerp(half3(.118,.115,.111), half3(.29,.209,.152), burn);
                    paint = lerp(paint, scale + lip * .13 + wear * .11, .12 + .64 * i.response.x);
                    metal = .4;
                    rough = .69;
                }
                float3 color = SurfaceLight(paint * paint, n, view, sun, mainLight.color, attenuation, ao, metal, rough);
                half pulse = .88 + .12 * sin(lerp(_FleetClock, _StudioTime, _Studio) * 3.8 + i.local.y * 3);
                half power = saturate(i.state.w);
                color *= lerp(.59, 1, power);
                color += FlightLight(i.world, n) * (.18 + paint * .94) * (1 - _Studio);
                if (i.state.w < 0)
                {
                    half heat = saturate(-i.state.w - .125);
                    half fissure = saturate((.40 - grit.a) * 5 + (grit.g - .36) * 1.7);
                    half cooling = saturate(heat * 1.66 + grit.b * 2 - 1.4) * heat;
                    half ember = (.92 + .08 * sin(_FleetClock * 14 + i.world.x * 1.5 + i.world.z * 2));
                    half exposure = smoothstep(.37,.7,grit.b + grit.r * .28);
                    half flare = (glow * .25 + fissure * .14 * exposure) * cooling * ember * i.response.x;
                    color += half3(1.75,.26,.014) * flare + assembly * half3(1.52,.55,.065);
                }
                else if (i.finish.y > 1)
                {
                    half load = saturate(i.state.w - 1);
                    half hot = smoothstep(1.32, 1.95, i.finish.y);
                    half3 source = i.coat.rgb * i.coat.rgb;
                    half3 light = source * lerp(.046,.363,hot) + .029 * hot;
                    half current = (.764 + .62 * load + pulse * .19) * power * power;
                    color = color * .104 + light * current * (.58 + .7 * grit.b);
                }
                else color += paint * (glow * pulse * .85 + .048 * mark) * power;
                if (i.state.w >= 0) color += assembly * half3(.09,.81,.92);
                if (i.response.w != 0 && i.state.w >= 0 && _Studio < .5)
                    color = EmitterLight(color, i, glow, seam, grit.r, detail);
                float3 excess = max(color - .55, 0);
                color = min(.55, color) + .45 * excess / (.45 + excess);
                return half4(_Studio > .5 ? sqrt(saturate(color)) : TideAir(sqrt(saturate(color)), i.world), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma instancing_options forcemaxcount:128 assumeuniformscaling

            float3 _LightDirection;

            struct ShadowSample
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD1;
                float4 state : TEXCOORD2;
            };
            ShadowSample ShadowVertex(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Deform(v);
                ShadowSample o;
                o.state = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetState);
                o.world = TransformObjectToWorld(v.vertex);
                o.state.y = CutDistance(o.world, o.state);
                float3 normalWS = TransformObjectToWorldNormal(v.normal);
                float3 biased = ApplyShadowBias(o.world, normalWS, _LightDirection);
                o.pos = ApplyShadowClamping(TransformWorldToHClip(biased));
                return o;
            }
            float4 ShadowFragment(ShadowSample i) : SV_Target
            {
                clip(1.5 - i.state.z);
                Coverage(i.pos.xy, i.state);
                return 0;
            }
            ENDHLSL
        }
    }
}
