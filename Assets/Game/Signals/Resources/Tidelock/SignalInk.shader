Shader "Tidelock/SignalInk"
{
    Properties
    {
        [HideInInspector] _GlyphStyle ("Glyph Style", Vector) = (1, 1, 0, 0)
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest [_DepthTest]
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GlyphStyle;
            CBUFFER_END

            struct SignalVertex
            {
                float3 vertex : POSITION;
                #if defined(UNITY_INSTANCING_ENABLED)
                float2 glyph : TEXCOORD0;
                #endif
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct SignalPixel
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
            };

            SignalPixel vert(SignalVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SignalPixel o;
                o.color = v.color;
                #if defined(UNITY_INSTANCING_ENABLED)
                if (_GlyphStyle.z > 0)
                {
                    // Only the inward stroke uses pixels. Keep it inside the shorter side of the box.
                    float depth = TransformObjectToHClip(float3(0, 0, 0)).w;
                    float2 extent = float2(length(GetObjectToWorldMatrix()._m00_m10_m20),
                                           length(GetObjectToWorldMatrix()._m01_m11_m21));
                    float pixel = min(_GlyphStyle.z * depth, _GlyphStyle.w * min(extent.x, extent.y));
                    v.vertex.xy += v.glyph * (pixel / extent);
                }
                else
                    v.vertex.xy = lerp(v.glyph, v.vertex.xy, _GlyphStyle.x);
                o.color.a *= _GlyphStyle.y;
                #endif
                o.position = TransformObjectToHClip(v.vertex);
                return o;
            }

            half4 frag(SignalPixel i) : SV_Target
            {
                return i.color;
            }
            ENDHLSL
        }
    }
}
