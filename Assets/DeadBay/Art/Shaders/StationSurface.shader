Shader "Dead Bay/Station Surface"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.32, 0.35, 0.34, 1)
        _StainColor ("Corrosion", Color) = (0.29, 0.17, 0.10, 1)
        _Metal ("Metal", Range(0, 1)) = 0
        _Wetness ("Wetness", Range(0, 1)) = 0.38
        _Roughness ("Roughness", Range(0, 1)) = 0.74
        _Scale ("Aggregate Scale", Float) = 2
        _Water ("Standing Water", Range(0, 1)) = 0
        _Fabric ("Fabric Weave", Range(0, 1)) = 0
        [NoScaleOffset] _SurfaceField ("Patina Field", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "StationForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _StainColor;
                half _Metal;
                half _Wetness;
                half _Roughness;
                float _Scale;
                half _Water;
                half _Fabric;
            CBUFFER_END

            TEXTURE2D(_SurfaceField);
            SAMPLER(sampler_SurfaceField);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    half3 vertexLighting : TEXCOORD3;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct MaterialFinish
            {
                half3 albedo;
                half metallic;
                half smoothness;
                half occlusion;
                float height;
            };

            half4 ReadPatina(float3 world, half3 normal)
            {
                float3 p = world * (_Scale * 0.095);
                half3 weights = normal * normal;
                weights *= weights;
                weights /= dot(weights, half3(1, 1, 1));

                half4 side = SAMPLE_TEXTURE2D(_SurfaceField, sampler_SurfaceField, p.zy);
                half4 ground = SAMPLE_TEXTURE2D(_SurfaceField, sampler_SurfaceField, p.xz + float2(0.13, 0.27));
                half4 end = SAMPLE_TEXTURE2D(_SurfaceField, sampler_SurfaceField, p.xy + float2(0.38, 0.61));
                return side * weights.x + ground * weights.y + end * weights.z;
            }

            float ReadJoint(float grid, float width, float footprint)
            {
                float distance = abs(frac(grid + 0.5) - 0.5);
                return 1.0 - smoothstep(width, width + max(footprint, width), distance);
            }

            half ReadFormwork(float3 world, half3 normal)
            {
                const float CourseHeight = 0.81;
                const float PanelWidth = 2.45;
                float course = (world.y + 0.037) / CourseHeight;
                float edgeU = dot(world.xz, float2(1.0, 1.0)) / PanelWidth;
                float alternating = frac(floor(course + 0.5) * 0.5);
                float horizontal = ReadJoint(course, 0.006, fwidth(course));
                float vertical = ReadJoint(edgeU + alternating, 0.002, fwidth(edgeU));
                half front = smoothstep(0.35, 0.86, 1.0 - abs(normal.y));
                half mortar = 1.0 - saturate(_Metal * 5.0 + _Fabric);
                half resolved = 1.0 - smoothstep(0.025, 0.13, fwidth(course) + fwidth(edgeU));
                return max(horizontal, vertical * 0.58) * front * mortar * resolved;
            }

            MaterialFinish ReadSolidFinish(float3 world, half3 normal)
            {
                half4 field = ReadPatina(world, normal);
                half formwork = ReadFormwork(world, normal);
                half settling = 0.28 * (1.0 - smoothstep(0.0, 2.0, world.y));
                half wetness = smoothstep(0.43, 0.81, field.r * 0.49 + field.g * 0.35 + settling + _Wetness * 0.47);
                half runoff = smoothstep(0.48, 0.77, field.g + field.r * 0.15);
                half corrosion = smoothstep(0.42, 0.83, field.r * 0.48 + field.g * 0.39 + field.a * 0.23);
                half weathering = lerp(saturate(0.23 * runoff + 0.17 * field.r), corrosion, _Metal);

                MaterialFinish finish;
                finish.albedo = lerp(_BaseColor.rgb, _StainColor.rgb, weathering);
                finish.albedo *= 0.78 + 0.34 * field.r + 0.23 * (field.b - 0.5) - 0.18 * formwork;
                finish.albedo *= 1.0 - wetness * 0.39;
                finish.height = (field.b * 0.0029 + field.a * 0.0016 - formwork * 0.0030)
                    * (1.0 - wetness * 0.58);
                finish.metallic = _Metal * (1.0 - corrosion * 0.84);
                finish.smoothness = saturate(1.0 - _Roughness + wetness * 0.63 - corrosion * _Metal * 0.27);
                finish.occlusion = 1.0 - formwork * 0.32;

                UNITY_BRANCH
                if (_Fabric > 0.001)
                {
                    float2 weave = float2((world.x + world.z) * 157.0, world.y * 213.0);
                    half detail = 1.0 - smoothstep(0.55, 2.8, length(fwidth(weave)));
                    half yarn = sin(weave.x) * sin(weave.y) * (_Fabric * detail);
                    finish.height += yarn * 0.00072;
                    finish.albedo *= 1.0 + yarn * 0.17;
                }

                return finish;
            }

            MaterialFinish ReadWaterFinish(float3 world)
            {
                float2 p = world.xz;
                float age = _Time.y;
                float2 drift = p * 0.34 + float2(0.013, -0.024) * age;
                half4 slow = SAMPLE_TEXTURE2D(_SurfaceField, sampler_SurfaceField, drift);
                float2 counter = mul(float2x2(0.6, -0.8, 0.8, 0.6), p) * 0.76;
                half4 ripple = SAMPLE_TEXTURE2D(_SurfaceField, sampler_SurfaceField,
                    counter + float2(-0.027, 0.015) * age);
                float2 phase = float2(dot(p, float2(13.1, 7.4)), dot(p, float2(-22.2, 15.1)));
                float2 resolved = 1.0 - smoothstep(0.45, 2.7, fwidth(phase));
                float2 wave = sin(phase + float2(1.8, -1.3) * age + float2(slow.a, ripple.a) * 4.2);

                MaterialFinish finish;
                finish.albedo = _BaseColor.rgb * (0.62 + 0.16 * slow.r + 0.10 * ripple.a);
                finish.height = dot(wave * resolved, float2(0.00067, 0.00025)) * (0.5 + 0.8 * slow.r)
                    + (ripple.a - 0.5) * 0.0014;
                finish.metallic = 0;
                finish.smoothness = 0.91 + 0.06 * slow.r;
                finish.occlusion = 1;
                return finish;
            }

            MaterialFinish ReadFinish(float3 world, half3 normal)
            {
                UNITY_BRANCH
                if (_Water >= 1.0)
                {
                    return ReadWaterFinish(world);
                }

                MaterialFinish finish = ReadSolidFinish(world, normal);
                UNITY_BRANCH
                if (_Water > 0.0)
                {
                    MaterialFinish water = ReadWaterFinish(world);
                    finish.albedo = lerp(finish.albedo, water.albedo, _Water);
                    finish.metallic = lerp(finish.metallic, water.metallic, _Water);
                    finish.smoothness = lerp(finish.smoothness, water.smoothness, _Water);
                    finish.occlusion = lerp(finish.occlusion, water.occlusion, _Water);
                    finish.height = lerp(finish.height, water.height, _Water);
                }

                return finish;
            }

            float3 Bump(float3 world, float3 normal, float height)
            {
                float3 across = ddx(world);
                float3 down = ddy(world);
                float3 tangentX = cross(down, normal);
                float3 tangentY = cross(normal, across);
                float denominator = dot(across, tangentX);
                float3 gradient = ddx(height) * tangentX + ddy(height) * tangentY;
                return normalize(max(1e-8, abs(denominator)) * normal - sign(denominator) * gradient);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    output.vertexLighting = VertexLighting(output.positionWS, output.normalWS);
                #endif
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 world = input.positionWS;
                float3 normal = normalize(input.normalWS);
                MaterialFinish finish = ReadFinish(world, normal);
                normal = Bump(world, normal, finish.height);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = finish.albedo;
                surface.metallic = finish.metallic;
                surface.smoothness = finish.smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = finish.occlusion;
                surface.alpha = 1;

                InputData lighting = (InputData)0;
                lighting.positionWS = world;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(world);
                lighting.shadowCoord = TransformWorldToShadowCoord(world);
                lighting.fogCoord = input.fogFactor;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    lighting.vertexLighting = input.vertexLighting;
                #endif
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(lighting, surface);
                half3 fabricCeiling = 0.045 + finish.albedo * 1.7;
                color.rgb = lerp(color.rgb, min(color.rgb, fabricCeiling), _Fabric);
                UNITY_BRANCH
                if (_Water > 0.0)
                {
                    half fresnel = Pow4(1.0 - saturate(dot(normal, lighting.viewDirectionWS)));
                    color.rgb += _Water * fresnel * half3(0.037, 0.060, 0.069);
                }
                return half4(MixFog(color.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
