Shader "DeadBay/Station HUD Dimming"
{
    Properties
    {
        [PerRendererData] _MainTex("Canvas texture", 2D) = "white" {}
        _Darkening("Frame darkening", Range(0, 1)) = 0
        _SideShade("Text protection", Range(0, 1)) = 0
        _Fault("Signal disturbance", Range(0, 1)) = 0
        _HudClock("Unscaled clock", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Darkening;
                float _SideShade;
                float _Fault;
                float _HudClock;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Hash21(float2 coordinate)
            {
                float3 seed = frac(float3(coordinate.xyx) * 0.1031);
                seed += dot(seed, seed.yzx + 33.33);
                return frac((seed.x + seed.y) * seed.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float windowShade = _SideShade * (1.0 - smoothstep(0.13, 0.73, uv.x));
                float vignette = smoothstep(0.35, 0.77, length((uv - 0.5) * float2(1.0, 0.83)));
                float darkness = 1.0 - (1.0 - windowShade) * (1.0 - _Darkening);
                darkness = saturate(darkness + vignette * 0.25 * _Darkening);

                float tick = floor(_HudClock * 8.0);
                float noise = Hash21(floor(input.positionCS.xy) + float2(tick * 23.0, tick * 7.0));
                float drift = cos(uv.y * 102.0 + _HudClock * 9.0);
                float band = smoothstep(0.94, 1.0, abs(drift)) * _Fault;
                float luminance = 0.003 + noise * 0.005 + band * 0.018;
                half3 ink = half3(luminance + band * 0.032, luminance, luminance * 0.94);
                return half4(ink, saturate(darkness + band * 0.12));
            }
            ENDHLSL
        }
    }
}
