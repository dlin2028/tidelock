Shader "Tide/Fleet Armor"
{
    Properties
    {
        _FleetLivery ("Livery", Color) = (0.3,0.87,0.89,1)
        _FleetState ("Fade / Build altitude / Completion / Power", Vector) = (1,0,1,1)
        [HideInInspector] _FleetPulse ("Local outlet / Heat", Vector) = (0,0,0,0)
        [HideInInspector] _FleetFinish ("Surface seeds, scale, family", Vector) = (0,0,0,0)
        _Weather ("Abrasion and machining", 2D) = "gray" {}
        _FieldPlates ("Field armour", 2D) = "gray" {}
        _CarapacePlates ("Carapace", 2D) = "gray" {}
        _CeramicPlates ("Ceramic", 2D) = "gray" {}
        _GrownPlates ("Grown shell", 2D) = "gray" {}
        _Machinery ("Exposed machinery", 2D) = "gray" {}
        _Stone ("Rock face", 2D) = "gray" {}
        _Studio ("Studio", Float) = 0
        [HideInInspector] _StudioScale ("Model scale", Float) = 1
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
            float4 _FleetFinish;
            float _StudioScale;
            float _StudioTime;
            float _Studio;
        CBUFFER_END

        #if defined(UNITY_INSTANCING_ENABLED)
        UNITY_INSTANCING_BUFFER_START(Fleet)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetLivery)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetState)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetPulse)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FleetFinish)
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
            float height = state.z < 0 ? dot(world, UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetPulse).xyz) : world.y;
            return state.y - height;
        }

        float Coverage(float2 pixel, float4 state)
        {
            if (state.x < .999)
                clip(state.x - frac(52.9829189 * frac(dot(floor(pixel), float2(.06711056,.00583715)))));
            if (state.z >= .999) return 0;
            float cut = state.y;
            clip(cut);
            if (state.z < -1.5) return 0; // A departing round has no glowing assembly seam.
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
                half4 coating : TEXCOORD9;
                nointerpolation float4 identity : TEXCOORD10;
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
                // Decode before interpolation so lofts can blend from a steel
                // underside to a coated upper shell without switching materials.
                float kind = floor(max(0, v.texcoord1.x) * .5);
                o.coating = saturate(1 - abs(kind - float4(1,2,3,4)));
                half marking = v.texcoord1.x - 2 * kind;
                half accent = saturate(marking);
                // Reserve the crew colour for painted markings. Increasing
                // coverage on the whole hull at distance hides the substrate.
                accent *= lerp(.8, 1, tactical);
                half3 enamel = lerp(team * half3(.643,.524,.555) + half3(.093,.059,.045), team, tactical * .66);
                o.coat = half4(lerp(v.color.rgb, enamel, accent), v.color.a);
                if (o.state.z > 1.5) o.coat.rgb = lerp(team, v.color.rgb, .25);
                o.finish = v.texcoord1;
                o.finish.x = marking;
                o.uv = v.texcoord;
                o.response = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetPulse);
                if (o.state.z < 0) o.response = 0;
                if (o.state.w < 0) o.response.x = livery.a;
                o.identity = UNITY_ACCESS_INSTANCED_PROP(Fleet, _FleetFinish);
                o.local = v.vertex;
                half3 w = v.normal * v.normal;
                o.blendScale = half4(w * w, length(GetObjectToWorldMatrix()._m00_m10_m20));
                return o;
            }

            #include "Assets/Game/Models/PlateFinish.hlsl"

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
                half3 reflected = reflect(-view, n);
                float3 env = SkyReflection(reflected, sun, roughness);
                float3 reflection = f0 + (max(1 - roughness,f0) - f0) * pow(1 - nv, 5);
                float3 indirect = skylight * paint * (1 - metal) + env * reflection * (1 - .75 * roughness);
                // A soft return on shadowed panels makes dark machinery legible
                // against the black inspection stage without bleaching team paint.
                float side = saturate(dot(n, half3(-.78,.28,-.56)));
                float3 fill = lerp(float3(.038,.044,.055),float3(.16,.19,.24),_Studio);
                indirect += fill * (paint + .018) * (.52 + side) * (1 - .72 * nl);
                // Broad sky reflection from the sun's opposite side. The long
                // strip is brighter in the studio and narrows on polished edges.
                half3 strip = half3(-.793,.47,-.388);
                half width = .028 + .39 * roughness * roughness;
                half lobe = saturate(1 - (1 - dot(reflected, strip)) / width);
                half rim = (1 - nv) * (1 - nv);
                half returnLight = saturate(dot(n, strip) + .15);
                float3 outline = half3(.60,.812,1) * lerp(.27, 1, _Studio);
                indirect += outline * (lobe * lobe * reflection * (1.7 - roughness)
                    + (.038 + paint * .33) * rim * (.19 + returnLight) * (1 - .56 * roughness));
                return direct * lerp(.36,1,ao) + indirect * ao * lerp(.35,1,ao);
            }

            // Laser heat stays at the lens. The rest of the mount only receives
            // light from actual flashes and beams in the scene.
            float3 LensHeat(float3 color, Varying i, half grain)
            {
                float3 delta = i.response.xyz - i.local;
                float radius = .05 + .078 * clamp(i.response.z, .24, .97);
                half mask = 1 - smoothstep(.36, 1.6, dot(delta, delta) / (radius * radius));
                half heat = saturate(i.response.w * mask * (.86 + .22 * grain));
                half red = heat * heat;
                half gold = red * red;
                return color + half3(.95 * red, .39 * gold, .12 * gold * gold);
            }

            // Recessed apertures have an oxidised shoulder, a polished lip,
            // and a convex inner lens. Fade out before the rings alias.
            float3 Aperture(float3 color, float2 uv, float pixel, half3 view, half3 n,
                half3 sun, half glow, half glass, half power)
            {
                float radius = length(uv);
                half collar = smoothstep(.72,.76,radius) - smoothstep(.87,.93,radius);
                half edge = smoothstep(.80,.825,radius) - smoothstep(.84,.865,radius);
                half pupil = 1 - smoothstep(.15,.48,radius);
                half iris = 1 - smoothstep(.018,.065,abs(radius - .58));
                half spot = saturate(dot(reflect(-view,n),sun));
                half sky = saturate(n.y * 1.24 + .4);
                half3 lens = color * (.47 + .36 * iris + .86 * pupil);
                lens += power * glow * (.23 * pupil + .055 * iris);
                lens += max(glass,glow) * (.22 * pow(spot,36) + half3(.028,.053,.067) * sky * sky);
                half3 trim = half3(.064,.073,.077) * (.34 + sky + edge * 1.68);
                half3 lit = lerp(lens,trim,collar) * (1 - .65 * smoothstep(.87,.92,radius));
                return lerp(lit, color, smoothstep(.055,.31,pixel));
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
                float partScale = i.identity.z > 0 ? i.identity.z : lerp(i.blendScale.w, _StudioScale, _Studio);
                float3 metres = i.local * (10 * partScale);
                float3 dx = ddx(metres), dy = ddy(metres);
                float footprint = max(length(dx),length(dy));
                half4 grit = Abrasion(metres, i.blendScale.xyz, i.identity.xy);
                // Casings and auxiliary geometry get surface grain without hull fittings.
                bool unitSkin = i.identity.w > .5 && i.finish.w >= 0;
                i.finish.w = abs(i.finish.w);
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
                half edge = step(i.uv.x, 1.5) * (1 - smoothstep(.03, 1.15, min(margin.x, margin.y))) *
                    (1 - smoothstep(.045, .35, max(pixel.x, pixel.y)));
                half detail = 1 - smoothstep(.19, .87, footprint);
                half farMask = 1 - smoothstep(.56, 2.3, footprint);
                half polished = smoothstep(.89,.95,i.finish.z);
                half lens = (1 - smoothstep(.19,.25,i.finish.w)) * (1 - polished);
                half glow = saturate(i.finish.y);
                half mark = i.finish.x;
                half rubber = (1 - smoothstep(.08,.15,i.finish.z)) * smoothstep(.65,.75,i.finish.w);
                half clean = max(lens, polished);
                half tooling = smoothstep(.50,.86,i.finish.z);
                half casing = 1 - saturate(clean + glow + rubber);
                half coat = saturate(dot(i.coating,1.0.xxxx));
                bool mechanism = coat < .25 && i.finish.z >= .55;
                float4 surface = i.identity;
                if (mechanism) surface.w = 5;
                // Uncoated frames retain their own finish under the armour.
                half cover = mechanism ? lerp(.95, .34, tooling * tooling) : lerp(.26, 1, coat);
                half hull = unitSkin && i.finish.y >= 0 ? casing * (1 - smoothstep(.18,.67,mark)) * cover : 0;
                half mask = hull * farMask;
                half4 plate = half4(.5,.5,.5,0);
                [branch] if (mask > .004)
                    plate = Plating(metres, dx, dy, i.blendScale.xyz, surface);
                half seam = saturate((.48 - plate.g) * 3.8) * mask;
                half lip = saturate((plate.g - .54) * 4.7) * mask;
                half scratch = smoothstep(.07,.78,grit.g);
                half exposed = plate.a * mask;
                half wornEdge = (edge + lip) * smoothstep(.17,.71,grit.r);
                half wear = saturate(wornEdge * .47 + scratch * .75) * detail * casing *
                    (1 - dot(i.coating,half4(.04,.34,.78,.90)));
                half pits = saturate((grit.b - .44) * 2.8 + (1 - i.coat.a) * .91 + seam * .38);
                half trapped = (1 - i.coat.a) * (1 - saturate(n.y)) + seam * .22;
                half dust = saturate(pits * .43 + trapped + rubber * .12) * (1 - clean) * (1 - wear) * (1 - glow);
                dust *= (1 - dot(i.coating,half4(0,.31,.69,.45))) * farMask;
                half metallic = saturate(wear + exposed + saturate((plate.b-.64)*3) * mask * i.coating.y);
                float metal = lerp(i.finish.z * (1 - dust * .7), surface.w == 4 ? .38 : .78, metallic);
                float rough = i.finish.w + (grit.r - .48) * lerp(.33,.04,clean) + dust * .19 - metallic * .14
                    + (grit.a - .5) * tooling * .31 + (grit.b - .47) * rubber * .25;
                float3 spread = fwidth(n);
                rough = clamp(sqrt(rough * rough + min(.12, .15 * dot(spread, spread))), .17, .91);
                float relief = (plate.g - .5) * mask * .012 +
                    (grit.r - .5) * (.00056 + .0007 * rubber) * (1 - clean) -
                    grit.g * .00048 * casing + (grit.a - .5) * .00067 * tooling;
                n = CoatNormal(i.world, n, relief, detail * (1-glow) * i.blendScale.w / max(.001, partScale));
                half rim = 1 - saturate(dot(view,n));
                float3 paint = i.coat.rgb;
                [branch] if (unitSkin)
                    paint = ShellFinish(paint, metres, surface, i.coating, plate, grit, mask, rim, wear * .89);
                half grain = (grit.r - .5) * .28 + (grit.a - .5) * tooling * .39;
                paint *= 1 + grain * (1 - lens) * detail;
                paint += half3(.08,.157,.18) * lens * rim * rim * (1 - glow);
                half3 grime = lerp(half3(.178,.124,.082),half3(.40,.334,.213),saturate(grit.r + .11));
                paint = lerp(paint, grime, dust * .56 * saturate(.52 + i.finish.z + rubber));
                paint *= 1 - .36 * seam + .06 * lip;
                paint *= 1 - .36 * saturate(trapped) * (1 - lens);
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
                    half fissure = saturate((.40 - plate.g) * 5 + grit.g * 1.7);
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
                    half current = (.46 + .35 * load + pulse * .065) * power * power;
                    color = color * .104 + light * current * (.76 + .72 * grit.b);
                }
                else color += paint * (glow * pulse * .63 + .021 * mark) * power;
                [branch] if (i.uv.x > 1.5 && unitSkin && i.state.w > 0)
                    color = Aperture(color, i.uv - float2(3,0), max(pixel.x,pixel.y), view, n, sun, glow, lens, power);
                if (i.state.w >= 0) color += assembly * half3(.09,.81,.92);
                if (i.response.w > 0 && i.state.w >= 0 && _Studio < .5)
                    color = LensHeat(color, i, grit.r);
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
