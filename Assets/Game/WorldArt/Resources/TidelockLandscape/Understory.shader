Shader "Tide/Understory"
{
    Properties
    {
        [HideInInspector] _Visibility("Visibility", 2D) = "white" {}
        [HideInInspector] _Scars("Impact scars", 2D) = "black" {}
        [HideInInspector] _MapSize("Map size", Float) = 500
        [HideInInspector] _Aridity("Aridity", Range(0,1)) = 0
        [HideInInspector] _FarZoom("Fade distance", Float) = 52
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CoverVertex
            #pragma fragment CoverFragment
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling forcemaxcount:256
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _MapSize;
                float _Aridity;
                float _FarZoom;
            CBUFFER_END
            #include_with_pragmas "EstuaryCommon.hlsl"

            struct GroundCover
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadedCover
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half4 albedo : COLOR;
                half2 lighting : TEXCOORD1;
            };

            ShadedCover CoverVertex(GroundCover v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                ShadedCover o;
                float2 root = GetObjectToWorldMatrix()._m03_m23;
                float hue = frac(dot(root, float2(.727, .849)));
                float zoom = unity_OrthoParams.y;
                float fade = smoothstep(_FarZoom - 10 - hue * 19, _FarZoom - hue * 19, zoom);
                fade = max(fade, smoothstep(.09, .33, EstuaryScar(root)));
                float gust = sin(dot(root, float2(.57, .40)) + _Time.y * 1.75);
                v.vertex.y *= 1 + v.color.a * .45;
                v.vertex.xyz *= 1 - fade;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.world.xz += (1 - fade) * (.018 + .024 * gust) * float2(1, .46) * v.color.a;
                o.pos = TransformWorldToHClip(o.world);
                half3 normal = TransformObjectToWorldNormal(v.normal);
                half lit = dot(normal, GetMainLight().direction);
                half skyAccess = lerp(saturate(normal.y), 1, v.color.a);
                o.lighting = half2(lit, skyAccess);
                half3 c = v.color.rgb * lerp(.83, 1.095, hue);
                c *= lerp(half3(1,1,1), half3(1.18,.94,.79), _Aridity);
                o.albedo = half4(c, v.color.a);
                return o;
            }

            half4 CoverFragment(ShadedCover input) : SV_Target
            {
                Light sun = EstuarySun(input.world, false);
                half3 sky = half3(.33, .41, .49) * (.67 + .33 * input.lighting.y);
                half lit = input.lighting.x;
                half tip = input.albedo.a;
                half3 through = saturate(-lit) * tip * half3(.97, .85, .47);
                half3 light = sky + sun.shadowAttenuation * sun.color * (.88 * saturate(lit) + through + .21 * tip);
                half3 blade = lerp(input.albedo.rgb, dot(input.albedo.rgb, half3(.26,.61,.13)).xxx, .29);
                return half4(EstuaryFog(blade * light * half3(1.03,.946,.886), input.world, .5), 1);
            }
            ENDHLSL
        }
    }
}
