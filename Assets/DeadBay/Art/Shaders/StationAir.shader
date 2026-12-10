Shader "Dead Bay/Station Air"
{
    Properties
    {
        _GroundTint ("Floor-level haze", Color) = (0.25, 0.30, 0.30, 1)
        _AirTint ("Suspended haze", Color) = (0.16, 0.20, 0.22, 1)
        _BeamTint ("Lantern scatter", Color) = (0.61, 0.50, 0.34, 1)
        _Density ("Base density", Range(0, 0.08)) = 0.017
        _GroundDensity ("Near-floor density", Range(0, 0.09)) = 0.032
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Station Air"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GroundTint;
                half4 _AirTint;
                half4 _BeamTint;
                half _Density;
                half _GroundDensity;
            CBUFFER_END

            float4 _DeadBayLanternOrigin;
            float4 _DeadBayLanternDirection;

            half GroundWeight(float y)
            {
                return exp2(-max(0.0, y - 0.18) * 1.65);
            }

            half LanternScatter(float3 location)
            {
                float3 fromLamp = location - _DeadBayLanternOrigin.xyz;
                float squared = max(dot(fromLamp, fromLamp), 0.02);
                float forward = dot(fromLamp, _DeadBayLanternDirection.xyz) * rsqrt(squared);
                return smoothstep(0.86, 0.995, forward) * rcp(1.0 + squared * 0.065);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float deviceDepth = SampleSceneDepth(uv);

                #if !UNITY_REVERSED_Z
                    deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, deviceDepth);
                #endif

                float3 camera = GetCameraPositionWS();
                float3 displacement = ComputeWorldSpacePosition(uv, deviceDepth, UNITY_MATRIX_I_VP) - camera;
                float farDistance = max(0.001, length(displacement));
                float distance = min(farDistance, 48.0);
                float3 segment = displacement * (distance / farDistance);

                half deck = (GroundWeight(camera.y) + 4.0h * GroundWeight(camera.y + segment.y * 0.5)
                    + GroundWeight(camera.y + segment.y)) / 6.0h;
                half localDensity = _Density + _GroundDensity * deck;
                half opacity = 1.0h - exp2(-1.4427h * localDensity * max(0.0, distance - 1.5));
                half3 haze = lerp(_AirTint.rgb, _GroundTint.rgb, deck) * opacity;

                half beam = LanternScatter(camera + segment * 0.23) * 0.33h;
                beam += LanternScatter(camera + segment * 0.54) * 0.42h;
                beam += LanternScatter(camera + segment * 0.81) * 0.25h;
                half scatter = beam * _DeadBayLanternDirection.w * (1.0h - exp2(-distance * 0.036h));
                haze += _BeamTint.rgb * scatter * 0.27h;
                return half4(haze, opacity);
            }
            ENDHLSL
        }
    }
}
