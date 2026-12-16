Shader "GameJam/Title/Golden Hour"
{
    Properties
    {
        _SurfaceLight ("Baked surface lighting", 2D) = "black" {}
        _Visibility ("Baked surface depth", 2D) = "black" {}
        _SkyColor ("Baked atmospheric sky", 2D) = "black" {}
        _IsSky ("Sky surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

        TEXTURE2D(_SurfaceLight);
        SAMPLER(sampler_SurfaceLight);
        TEXTURE2D(_Visibility);
        SAMPLER(sampler_Visibility);
        TEXTURE2D(_SkyColor);
        SAMPLER(sampler_SkyColor);
        float4 _Visibility_TexelSize;

        CBUFFER_START(UnityPerMaterial)
        float _IsSky;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 baseColor : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float4 baseColor : COLOR;
            float2 uv : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            float3 relativeWorld = TransformObjectToWorld(input.positionOS);
            output.positionCS = TransformWorldToHClip(relativeWorld);
            output.positionWS = GetAbsolutePositionWS(relativeWorld);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.baseColor = input.baseColor;
            output.uv = input.uv;
            return output;
        }

        float4 DepthOnly(Varyings input) : SV_Target
        {
            return 0;
        }

        float DepthError(float2 uv, float referenceDepth)
        {
            float2 encoded = round(SAMPLE_TEXTURE2D(_Visibility, sampler_Visibility, uv).rg * 255);
            float depth = dot(encoded, float2(32, 0.125));
            return depth > 0.5 ? abs(depth - referenceDepth) : 10000;
        }

        float4 Shade(Varyings input) : SV_Target
        {
            if (_IsSky > 0.5)
                return float4(SAMPLE_TEXTURE2D(_SkyColor, sampler_SkyColor, input.uv).rgb, 1);

            float3 offset = input.positionWS - float3(0, 126, 0);
            float depth = dot(offset, float3(0, -0.06104854, 0.99813480));
            float up = dot(offset, float3(0, 0.99813480, 0.06104854));
            float2 uv = 0.5 + float2(offset.x * (43.0 / 36.0), up * (43.0 * 16.0 / (36.0 * 9.0))) / max(depth, 0.01);
            if (depth > 0 && all(uv >= 0) && all(uv <= 1))
            {
                float4 baked = SAMPLE_TEXTURE2D(_SurfaceLight, sampler_SurfaceLight, uv);
                if (baked.a > 0.16)
                {
                    float tolerance = max(2.4, depth * 0.005);
                    float error = DepthError(uv, depth);
                    if (error >= tolerance)
                    {
                        float2 pixel = _Visibility_TexelSize.xy;
                        error = min(error, DepthError(uv + float2(pixel.x, 0), depth));
                        error = min(error, DepthError(uv - float2(pixel.x, 0), depth));
                        error = min(error, DepthError(uv + float2(0, pixel.y), depth));
                        error = min(error, DepthError(uv - float2(0, pixel.y), depth));
                    }
                    if (error < tolerance)
                        return float4(baked.rgb / baked.a, 1);
                }
            }

            float3 normal = normalize(input.normalWS);
            float key = saturate(dot(normal, float3(0.470, 0.131, 0.872)));
            float soft = saturate(dot(normal, float3(-0.320, 0.760, -0.580)));
            float3 materialColor = input.baseColor.rgb * (0.37 + soft * 0.38);
            materialColor += input.baseColor.rgb * key * float3(1.7, 1.07, 0.57);
            float fogDensity = max(0, input.positionWS.z - 210) * 0.00071;
            fogDensity *= lerp(1, 0.29, saturate(input.positionWS.y / 250));
            float fog = 1 - exp(-fogDensity);
            float3 atmosphere = lerp(float3(0.37, 0.23, 0.15), float3(0.62, 0.40, 0.23), saturate(input.positionWS.x / 490 + 0.43));
            return float4(lerp(materialColor, atmosphere, fog), 1);
        }
        ENDHLSL

        Pass
        {
            Name "DepthForwardOnly"
            Tags { "LightMode" = "DepthForwardOnly" }
            ColorMask 0
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthOnly
            ENDHLSL
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Shade
            ENDHLSL
        }
    }
    FallBack Off
}

