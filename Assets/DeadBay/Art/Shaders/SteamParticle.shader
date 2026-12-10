Shader "Dead Bay/Steam Particle"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float depth : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.depth = -position.positionVS.z;
                output.uv = input.uv * 2.0 - 1.0;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                half kernel = saturate(1.0 - dot(p, p));
                half wisps = smoothstep(0.0h, 0.82h, kernel * (1.0 - abs(p.x + p.y * 0.41)));
                float depth = LinearEyeDepth(
                    SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                half overlap = saturate((depth - input.depth) * 2.0);
                half opacity = wisps * overlap * input.color.a;
                return half4(input.color.rgb * opacity, opacity);
            }
            ENDHLSL
        }
    }
}
