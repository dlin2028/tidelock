Shader "Tide/Fleet Contact"
{
    Properties
    {
        _FleetState ("Shadow / Spread / Surface / Offset", Vector) = (1,1,0,0)
        _Weather ("Soil", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options forcemaxcount:128
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FleetState;
            CBUFFER_END

            #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(Contact)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FleetState)
            UNITY_INSTANCING_BUFFER_END(Contact)
            #endif

            TEXTURE2D(_Weather);
            SAMPLER(sampler_Weather);

            struct Attributes
            {
                float3 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation half4 contact : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings output;
                output.position = TransformObjectToHClip(v.vertex);
                output.uv = v.vertex.xz;
                output.contact = UNITY_ACCESS_INSTANCED_PROP(Contact, _FleetState);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv);
                float falloff = 1 - smoothstep(.22, 1, radius * input.contact.y);
                half shade = falloff * falloff * input.contact.x;
                half3 shadow = half3(.024,.027,.025);
                if (input.contact.z == 0) return half4(shadow, shade);

                half4 soil = SAMPLE_TEXTURE2D(_Weather, sampler_Weather, input.uv * .72 + input.contact.w);
                half noise = soil.b * .61 + soil.r * .39;
                half square = max(abs(input.uv.x), abs(input.uv.y));
                half stain = input.contact.z < 0 ? radius : lerp(square, radius, .39);
                half rim = stain + (noise - .5) * .32;
                half mask = (1 - smoothstep(.50,.907,rim)) * (1 - smoothstep(.88,1,square));
                half burned = 1 - smoothstep(.33,.73,rim);
                half3 loam = half3(.276,.222,.146) * (.39 + 1.08 * noise);
                half3 ash = lerp(half3(.054,.054,.055), half3(.213,.153,.109), noise * (1 - burned));
                half3 color = input.contact.z < 0 ? ash : loam;
                half strength = input.contact.z < 0 ? .91 : .68;
                half opacity = mask * abs(input.contact.z) * input.contact.x * strength * (1.77 - .63 * noise);
                return half4(lerp(color, shadow, falloff), saturate(shade + opacity * (1 - shade)));
            }
            ENDHLSL
        }
    }
}
