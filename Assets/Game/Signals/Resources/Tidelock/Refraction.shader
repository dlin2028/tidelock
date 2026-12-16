Shader "Tidelock/Refraction"
{
    SubShader
    {
        // Refract opaque color before water, smoke and tactical overlays are composited.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-130" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex RefractVert
            #pragma fragment RefractFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 radial : TEXCOORD0;
                half4 color : COLOR;
            };

            Fragment RefractVert(float3 position : POSITION, float4 particle : TEXCOORD0, half4 color : COLOR)
            {
                Fragment o;
                o.position = TransformObjectToHClip(position);
                o.radial = float2(particle.x, particle.y * 2.0 - 1.0);
                o.color = color;
                return o;
            }

            half4 RefractFrag(Fragment i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.position);
                // Convert the radial slope into screen UVs, including render-target Y orientation.
                float radius = length(i.radial);
                float2 slope = float2(ddx(radius), ddy(radius));
                float px = rcp(max(length(slope), .0001));
                float2 normal = slope * px * float2(ddx(uv.x), ddy(uv.y));
                float d = radius - .74;
                float band = exp2(-78.0 * d * d);
                float bend = clamp(d * 16.0, -1.0, 1.0) * band * i.color.a;
                float2 delta = normal * (min(px * .29, 20.0) * bend);
                clip(band - .012);
                half3 scene = SampleSceneColor(uv + delta);
                scene.r = SampleSceneColor(uv + delta * 1.24).r;
                scene.b = SampleSceneColor(uv + delta * .76).b;
                return half4(scene + i.color.rgb * (.27 * band * band), band * i.color.a);
            }
            ENDHLSL
        }
    }
}
