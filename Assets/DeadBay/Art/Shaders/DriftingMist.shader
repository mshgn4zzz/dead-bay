Shader "Dead Bay/Drifting Mist"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.47, 0.50, 0.48, 0.12)
        _Flow ("Flow", Vector) = (0.14, 0.23, 0.06, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _Flow;
            CBUFFER_END
            float4 _DeadBayLanternOrigin;
            float4 _DeadBayLanternDirection;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float depth : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = input.uv;
                output.depth = -position.positionVS.z;
                return output;
            }

            float MistHash(float3 cell)
            {
                float3 scrambled = frac(cell * float3(0.1031, 0.1030, 0.0973));
                scrambled += dot(scrambled, scrambled.yzx + 33.33);
                return frac((scrambled.x + scrambled.y) * scrambled.z);
            }

            float MistNoise(float3 coordinate)
            {
                float3 baseCell = floor(coordinate);
                float3 t = frac(coordinate);
                t = t * t * (3.0 - 2.0 * t);
                float4 lower = float4(MistHash(baseCell), MistHash(baseCell + float3(1, 0, 0)),
                    MistHash(baseCell + float3(0, 1, 0)), MistHash(baseCell + float3(1, 1, 0)));
                float4 upper = float4(MistHash(baseCell + float3(0, 0, 1)),
                    MistHash(baseCell + float3(1, 0, 1)), MistHash(baseCell + float3(0, 1, 1)),
                    MistHash(baseCell + float3(1, 1, 1)));
                float4 layer = lerp(lower, upper, t.z);
                return lerp(lerp(layer.x, layer.y, t.x), lerp(layer.z, layer.w, t.x), t.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 ellipse = abs(input.uv * 2.0 - 1.0);
                float edge = saturate(1.0 - dot(ellipse, ellipse));
                float3 p = input.positionWS - _Time.y * _Flow.xyz;
                float drift = MistNoise(p * float3(1.15, 2.4, 1.77));
                float curls = MistNoise(p * float3(3.35, 7.1, 5.65) + drift * 1.4);
                float folds = smoothstep(0.19, 0.90, drift * 0.77 + curls * 0.23);
                float eyeDepth = LinearEyeDepth(
                    SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float soft = saturate((eyeDepth - input.depth) * 2.2);
                float3 beam = input.positionWS - _DeadBayLanternOrigin.xyz;
                float inBeam = smoothstep(0.87, 0.98, dot(normalize(beam), _DeadBayLanternDirection.xyz));
                inBeam *= _DeadBayLanternDirection.w * rcp(1.0 + dot(beam, beam) * 0.036);
                half alpha = _Tint.a * edge * edge * soft * saturate(input.depth * 0.5);
                alpha *= (0.24 + 0.68 * folds) * (0.42 + inBeam * 2.6);
                half3 tint = _Tint.rgb + inBeam * half3(0.40, 0.37, 0.30);
                return half4(tint * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
