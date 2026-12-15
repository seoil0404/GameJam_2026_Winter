Shader "GameJam/Planar Mirror"
{
    Properties
    {
        _SilverTint("Silver tint (linear)", Vector) = (0.93, 0.95, 0.96, 1)
        _Roughness("Roughness", Range(0, 1)) = 0.015
        [HideInInspector] _PlanarReflection("Planar reflection", 2D) = "black" {}
        [HideInInspector] _PlanarValid("Planar reflection valid", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"

        Pass
        {
            Name "Mirror"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PlanarReflection);
            SAMPLER(sampler_PlanarReflection);

            CBUFFER_START(UnityPerMaterial)
                float4 _SilverTint;
                float4x4 _PlanarViewProjection;
                float _Roughness;
                float _PlanarValid;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_PlanarValid > 0.5)
                {
                    float4 projected = mul(_PlanarViewProjection, float4(input.positionWS, 1));
                    float2 uv = projected.xy / projected.w * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1 - uv.y;
                    #endif
                    return half4(SAMPLE_TEXTURE2D(_PlanarReflection, sampler_PlanarReflection, uv).rgb * _SilverTint.rgb, 1);
                }

                half3 direction = reflect(-GetWorldSpaceNormalizeViewDir(input.positionWS), normalize(input.normalWS));
                half3 environment = GlossyEnvironmentReflection(direction, input.positionWS, _Roughness, 1, true);
                return half4(environment * _SilverTint.rgb, 1);
            }
            ENDHLSL
        }
    }
}
