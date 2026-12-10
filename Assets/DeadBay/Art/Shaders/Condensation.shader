Shader "Dead Bay/Condensation"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _DeadBayLanternOrigin;
            float4 _DeadBayLanternDirection;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 ray = input.positionWS - _DeadBayLanternOrigin.xyz;
                float inBeam = smoothstep(0.90, 0.97, dot(normalize(ray), _DeadBayLanternDirection.xyz));
                inBeam *= _DeadBayLanternDirection.w / (1.0 + dot(ray, ray) * 0.05);
                float horizontal = saturate(1.0 - abs(input.uv.x * 2.0 - 1.0));
                float vertical = smoothstep(0.02, 0.25, input.uv.y) * (1.0 - smoothstep(0.46, 1.0, input.uv.y));
                half alpha = horizontal * horizontal * vertical * input.color.a * (0.12 + inBeam * 0.87);
                half3 tint = input.color.rgb * (0.34 + inBeam * 1.6);
                return half4(tint * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
