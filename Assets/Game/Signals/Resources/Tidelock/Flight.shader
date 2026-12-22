Shader "Tidelock/Flight"
{
    Properties { [NoScaleOffset] _Emitters ("Weapon atlas", 2D) = "black" {} }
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

            TEXTURE2D(_Emitters);
            SAMPLER(sampler_Emitters);

            struct Input
            {
                float3 position : POSITION;
                float4 particle : TEXCOORD0;
                float4 offset : TEXCOORD1;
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
                float3 sight : TEXCOORD4;
            };

            // Deform both emissive surfaces in object space, keeping the poles continuous.
            float ShellRelief(float3 n, float age, float seed, float faction)
            {
                float flow = age * 8 + frac(seed * .618034) * 6.283;
                float roll = sin(n.x * 7 + flow) * sin(n.y * 8 - flow) * cos(n.z * 9 + seed);
                float eddy = sin(n.z * 17 + flow) * cos(n.x * 14 - n.y * 11 - flow);
                float relief = .125 * roll + .055 * eddy;
                if (faction == 1) return relief * 1.65;
                if (faction == 2)
                {
                    // Pinch the equator and twist the flutes around the discharge axis.
                    float angle = atan2(n.z, n.x + .00001);
                    float flute = sin(3 * angle + 6 * n.y - flow);
                    return relief * .43 + (1 - n.y * n.y) * (.19 * flute - .28) + .16 * n.y * n.y;
                }
                if (faction == 3)
                {
                    float angle = atan2(n.z, n.x + .00001);
                    return .54 * relief + .21 * (1 - n.y * n.y) * cos(8 * angle - flow + 2 * n.y);
                }
                return relief;
            }

            Fragment FlightVert(Input v)
            {
                Fragment o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.particle.xy;
                o.style = float2(v.particle.z, frac(v.particle.w * .75487767) * 61.0);
                o.color = v.color;
                o.surface = v.position.xz;
                o.scatter = 0;
                o.sight = 0;
                if (v.particle.z < -7)
                {
                    // Pass the tile separately so interpolation cannot cross an atlas seam.
                    o.style.y = v.particle.w;
                    o.scatter = FlightScatter(v.position);
                }
                else if (floor(v.particle.z) == -5 || v.particle.z == -7)
                {
                    // Bloom is a lens effect. Terrain must not cut through the projected halo.
                    o.position.z = UNITY_NEAR_CLIP_VALUE * o.position.w;
                    o.style.y = v.particle.w;
                    if (v.particle.z == -7) o.style.x = 0;
                }
                else if (v.particle.z < 0)
                {
                    float3 n = normalize(v.offset.xyz);
                    o.surface.x = v.offset.w;
                    float aspect = v.particle.y;
                    if (v.particle.z >= -2)
                    {
                        float relief = ShellRelief(n, frac(v.particle.z) * 2, o.style.y, v.particle.x);
                        v.position += v.offset.xyz * float3(1, aspect, 1) * relief;
                        o.position = TransformObjectToHClip(v.position);
                    }
                    o.scatter = n;
                    o.sight = GetWorldSpaceViewDir(v.position);
                    // Trace the ray in unit-sphere coordinates even for flattened volumes.
                    o.sight.y /= aspect;
                }
                else if (v.particle.z >= 2.0 && v.particle.z < 2.75)
                {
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

            // Interpolate eight lattice values in shell-local space. No texture seams at the poles.
            float4 Lattice(float4 p)
            {
                p = frac(p * .1031);
                p *= p + 33.33;
                return frac(p * (p + p));
            }

            float Turbulence(float3 p)
            {
                float cell = dot(floor(p), float3(1, 57, 113));
                float3 t = frac(p);
                t = t * t * (3 - 2 * t);
                float4 corners = cell + float4(0, 1, 57, 58);
                float4 layer = lerp(Lattice(corners), Lattice(corners + 113), t.z);
                float2 row = lerp(layer.xz, layer.yw, t.x);
                return lerp(row.x, row.y, t.y);
            }

            float SmokeDensity(float3 p, float3 drift)
            {
                float3 q = p * 3.7 + drift;
                float coarse = Turbulence(q);
                float curl = Turbulence(q * 2.31 + coarse * 1.7);
                return saturate(1.18 - 1.9 * dot(p,p) + 1.48 * (coarse - .5) + .86 * (curl - .5));
            }

            half4 Billow(float3 n, float3 eye, float facing, float age, float seed, half4 color)
            {
                // Integrate the chord through each billow from the camera toward the far surface.
                float3 sun = normalize(float3(-.46, .83, -.32));
                float3 drift = seed + float3(age * .85, -age * 5, age * 1.33);
                float stepSize = facing * .2;
                float3 p = n - eye * (.5 * stepSize);
                float heat = 1 - smoothstep(.105, .52, age);
                float3 sum = 0;
                float transmittance = 1;
                [loop] for (int j = 0; j < 10; j++)
                {
                    float d = SmokeDensity(p, drift);
                    if (d > .01)
                    {
                        float shadow = SmokeDensity(p + sun * .26, drift) + SmokeDensity(p + sun * .53, drift);
                        float light = exp2(-2.6 * shadow);
                        float fire = heat * saturate(.56 - p.y + .32 * d);
                        float3 soot = float3(.075,.062,.055) + float3(.52,.47,.41) * light;
                        float3 radiance = soot + color.rgb * fire * (.94 + 1.65 * fire);
                        float opacity = 1 - exp2(-6.4 * stepSize * d);
                        sum += radiance * (transmittance * opacity);
                        transmittance *= 1 - opacity;
                        if (transmittance < .015) break;
                    }
                    p -= eye * stepSize;
                }
                return half4(sum, 1 - transmittance) * color.a;
            }


            #include "BlastGeu.hlsl"
            #include "BlastBrigade.hlsl"
            #include "BlastIskur.hlsl"
            #include "BlastXebyll.hlsl"

            half4 StrategicBurst(Fragment i)
            {
                float3 n = normalize(i.scatter);
                float3 eye = normalize(i.sight);
                float facing = saturate(dot(n, eye));
                float age = frac(i.style.x) * 2;
                float seed = i.style.y;
                float shell = -floor(i.style.x);
                // Clip the ray through the plume at the terrain instead of compositing
                // smoke from the entire buried half of a sphere along the contact edge.
                if (shell == 4 || shell == 6)
                    facing = min(facing, .5 * max(0, n.y + i.surface.x) / max(.001, eye.y));
                [branch] if (i.uv.x < .5) return GeuBlast(n, eye, facing, age, seed, i.color, shell);
                [branch] if (i.uv.x < 1.5) return BrigadeBlast(n, eye, facing, age, seed, i.color, shell);
                [branch] if (i.uv.x < 2.5) return IskurBlast(n, eye, facing, age, seed, i.color, shell);
                return XebyllBlast(n, eye, facing, age, seed, i.color, shell);
            }

            half4 FlightFrag(Fragment i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 p = float2(i.uv.x, i.uv.y * 2.0 - 1.0);
                float rr = dot(p, p);
                float mode = i.style.x;
                [branch] if (mode < -7)
                {
                    float row = floor(i.style.y * .25);
                    float2 tile = float2(i.style.y - 4 * row, row);
                    float2 local = p * .5 + .5;
                    // Stop coarse mips at 8 texels per tile. The gutter then keeps
                    // even sub-pixel, edge-on tracers isolated from adjacent masks.
                    float footprint = max(length(ddx(local)), length(ddy(local)));
                    float lod = clamp(log2(max(1, footprint * 256)), 0, 5);
                    float inset = exp2(ceil(lod)) * (.5 / 256);
                    float2 uv = (tile + clamp(local, inset, 1-inset)) * .25;
                    half3 mask = SAMPLE_TEXTURE2D_LOD(_Emitters, sampler_Emitters, uv, lod).rgb;
                    half3 lit = i.color.rgb * mask.r + mask.g * half3(1,.97,.89);
                    // The blue channel absorbs light for dust, spray and debris.
                    // Luminous tiles leave it zero and add directly to the scene.
                    lit += min(i.scatter, 1.5) * (.33 * mask.b);
                    return half4(lit, mask.b) * i.color.a;
                }
                if (floor(mode) == -5)
                {
                    float phase = frac(mode) * 2;
                    float flash = i.style.y;
                    float spill = exp2(-43 * rr) + .22 * exp2(-9 * rr);
                    float fade = 1 - smoothstep(.12, 1, phase);
                    float recovery = (1 - flash) * .24 * fade * exp2(-5 * rr);
                    half3 bloom = i.color.rgb * (.31 * fade * spill) + flash * .92 * exp2(-6 * rr);
                    return half4(bloom, recovery) * (1 - smoothstep(.64, 1, rr));
                }
                if (mode < 0.0)
                {
                    if (!IS_FRONT_VFACE(face, true, false)) discard;
                    return StrategicBurst(i);
                }
                half3 tint = i.color.rgb;
                half luminance = dot(tint, half3(.2126,.7152,.0722));
                tint = lerp(tint, luminance.xxx, .16);
                half strength = saturate(i.color.a);
                if (mode < .75)
                {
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
