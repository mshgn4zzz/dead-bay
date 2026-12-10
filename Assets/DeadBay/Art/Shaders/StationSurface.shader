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
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float3 grid)
            {
                grid = frac(grid * 0.1031);
                grid += dot(grid, grid.yzx + 33.33);
                return frac((grid.x + grid.y) * grid.z);
            }

            float Noise(float3 position)
            {
                float3 cell = floor(position);
                float3 t = frac(position);
                t = t * t * (3.0 - 2.0 * t);
                float4 low = float4(Hash(cell), Hash(cell + float3(1, 0, 0)),
                    Hash(cell + float3(0, 1, 0)), Hash(cell + float3(1, 1, 0)));
                float4 high = float4(Hash(cell + float3(0, 0, 1)), Hash(cell + float3(1, 0, 1)),
                    Hash(cell + float3(0, 1, 1)), Hash(cell + float3(1, 1, 1)));
                float4 edges = lerp(low, high, t.z);
                return lerp(lerp(edges.x, edges.y, t.x), lerp(edges.z, edges.w, t.x), t.y);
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
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 world = input.positionWS;
                float3 normal = normalize(input.normalWS);
                float3 p = world * _Scale;
                float broad = Noise(p * 0.29);
                float footprint = max(length(ddx(p)), length(ddy(p)));
                float microDetail = 1.0 - smoothstep(0.015, 0.12, footprint);
                float pores = lerp(0.5, Noise(p * 25.0), microDetail);
                float grain = Noise(p * 4.7);
                float streak = Noise(p * float3(4.0, 0.18, 4.0) + broad);
                float seamDist = abs(frac((world.y + 0.065) / 0.72) - 0.5);
                float seam = smoothstep(0.486, 0.499, seamDist) * (1.0 - abs(normal.y)) * (1.0 - _Metal);
                float settling = 0.4 * (1.0 - smoothstep(0.0, 2.1, world.y));
                float humidity = smoothstep(0.45, 0.85, broad * 0.5 + streak * 0.28 + settling + _Wetness * 0.56);
                float rust = smoothstep(0.45, 0.82, broad * 0.55 + streak * 0.47 + pores * 0.16);
                float weathering = lerp(saturate(0.27 * streak + 0.2 * broad), rust, _Metal);
                half3 albedo = lerp(_BaseColor.rgb, _StainColor.rgb, weathering);
                albedo *= (0.67 + 0.46 * broad + 0.10 * pores - 0.22 * seam) * (1.0 - 0.48 * humidity);
                float height = (pores * 0.0014 + grain * 0.0023 - seam * 0.0025) * (1.0 - humidity * 0.75);
                float yarn = sin((world.x + world.z) * 157.0) * sin(world.y * 213.0);
                float woven = _Fabric * microDetail * yarn;
                height += woven * 0.00072;
                albedo *= 1.0 + woven * 0.17;
                float turbulence = Noise(float3(world.xz * 3.1, _Time.y * 0.29));
                float wave = sin(dot(world.xz, float2(13.1, 7.4)) + _Time.y * 1.8 + turbulence * 6.7);
                wave *= 0.19 + broad * 0.69;
                wave += 0.22 * sin(dot(world.xz, float2(-26.3, 19.1)) - _Time.y * 1.3 + grain * 4.8);
                wave += 0.44 * Noise(float3(world.xz * 8.6, _Time.y * 0.51));
                height = lerp(height, 0.00125 * wave, _Water);
                normal = Bump(world, normal, height);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(albedo, _BaseColor.rgb * (0.69 + 0.12 * broad), _Water);
                surface.metallic = _Metal * (1.0 - rust * 0.84) * (1.0 - _Water);
                surface.smoothness = lerp(1.0 - _Roughness + humidity * 0.59, 0.93, _Water);
                surface.smoothness = saturate(surface.smoothness - rust * _Metal * 0.24);
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1.0 - seam * 0.29;
                surface.alpha = 1;

                InputData lighting = (InputData)0;
                lighting.positionWS = world;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(world);
                lighting.shadowCoord = TransformWorldToShadowCoord(world);
                lighting.fogCoord = input.fogFactor;
                lighting.vertexLighting = VertexLighting(world, normal);
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(lighting, surface);
                half3 fabricCeiling = 0.045 + albedo * 1.7;
                color.rgb = lerp(color.rgb, min(color.rgb, fabricCeiling), _Fabric);
                half fresnel = Pow4(1.0 - saturate(dot(normal, lighting.viewDirectionWS)));
                color.rgb += _Water * fresnel * half3(0.035, 0.058, 0.060);
                return half4(MixFog(color.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
