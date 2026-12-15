Shader "GameJam/Elevator Metal"
{
    Properties
    {
        _BaseColor("Base color", Color) = (0.5,0.5,0.5,1)
        _BaseMap("Base map", 2D) = "white" {}
        _ColorMin("Dark variation (linear)", Vector) = (0.15,0.17,0.19,1)
        _ColorMax("Light variation (linear)", Vector) = (0.15,0.17,0.19,1)
        _Variation("Baked Blender variation", 2D) = "gray" {}
        _Grain("Baked Blender grain", 2D) = "gray" {}
        _Metallic("Metallic", Range(0,1)) = 0.7
        _Roughness("Roughness", Range(0,1)) = 0.4
        _Bump("Grain height", Float) = 0.001
        _EmissionLinear("Emission (linear)", Vector) = (0,0,0,0)
        [HideInInspector] _Cutoff("Alpha cutoff", Float) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ElevatorForward"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            TEXTURE2D(_Variation);
            SAMPLER(sampler_Variation);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _ColorMin;
                float4 _ColorMax;
                float4 _EmissionLinear;
                float _Metallic;
                float _Roughness;
                float _Bump;
                float _Cutoff;
                float _Cull;
                float _Surface;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 texturePosition : TEXCOORD0;
                float3 textureNormal : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 texturePosition : TEXCOORD2;
                half3 textureNormal : TEXCOORD3;
                half3 vertexLighting : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.texturePosition = input.texturePosition;
                output.textureNormal = input.textureNormal;
                output.vertexLighting = VertexLighting(output.positionWS, output.normalWS);
                return output;
            }

            half Triplanar(TEXTURE2D_PARAM(map, mapSampler), float3 position, half3 weights)
            {
                return dot(weights, half3(SAMPLE_TEXTURE2D(map, mapSampler, position.yz).r,
                                          SAMPLE_TEXTURE2D(map, mapSampler, position.xz).r,
                                          SAMPLE_TEXTURE2D(map, mapSampler, position.xy).r));
            }

            half3 DetailNormal(float3 position, half3 normal, float height)
            {
                float3 dpdx = ddx(position);
                float3 dpdy = ddy(position);
                float3 r1 = cross(dpdy, normal);
                float3 r2 = cross(normal, dpdx);
                float determinant = dot(dpdx, r1);
                float3 gradient = sign(determinant) * (ddx(height) * r1 + ddy(height) * r2);
                return normalize(max(1e-8, abs(determinant)) * normal - gradient);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 texturePosition = input.texturePosition;
                half3 weights = max(0.0001h, abs(input.textureNormal));
                weights *= weights * weights;
                weights /= dot(weights, 1.0h);
                half variation = Triplanar(TEXTURE2D_ARGS(_Variation, sampler_Variation), texturePosition / 4.0, weights);
                variation = saturate((variation - 0.16h) / 0.68h);
                float grain = Triplanar(TEXTURE2D_ARGS(_Grain, sampler_Grain), texturePosition / 0.25, weights);
                half3 normal = DetailNormal(input.positionWS, normalize(input.normalWS), grain * _Bump);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS, false);
                lighting.vertexLighting = input.vertexLighting;
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.bakedGI = max(EvaluateAmbientProbe(normal), half3(0.085h, 0.091h, 0.105h));
                lighting.shadowMask = half4(1,1,1,1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(_ColorMin.rgb, _ColorMax.rgb, variation);
                surface.metallic = _Metallic;
                surface.smoothness = 1 - _Roughness;
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1;
                surface.emission = _EmissionLinear.rgb;
                surface.alpha = 1;
                half4 result = UniversalFragmentPBR(lighting, surface, false, true, false, false, true, false, true);
                result.rgb = BlendDistanceFog(result.rgb, input.positionCS);
                return result;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

