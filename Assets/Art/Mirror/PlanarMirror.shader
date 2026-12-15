Shader "GameJam/Planar Mirror" {

	Properties {
		_SilverTint("Silver tint (linear)", Vector) = (0.93, 0.95, 0.96, 1)
		_Roughness("Roughness", Range(0, 1)) = 0.015
		[Toggle(_MIRROR_WEATHERING)] _UseWeathering("Use baked weathering", Float) = 0
		_WeatheringMap("Silver tint (RGB) and roughness (A)", 2D) = "white" {}
		[HideInInspector] _PlanarReflection("Planar reflection", 2D) = "black" {}
		[HideInInspector] _PlanarValid("Planar reflection valid", Float) = 0
	}

	HLSLINCLUDE

	#pragma target 4.5

	#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
	#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
	#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"

	TEXTURE2D(_PlanarReflection);
	SAMPLER(sampler_PlanarReflection);
	TEXTURE2D(_WeatheringMap);
	SAMPLER(sampler_WeatheringMap);

	CBUFFER_START(UnityPerMaterial)
		float4 _SilverTint;
		float4x4 _PlanarViewProjection;
		float _Roughness;
		float _PlanarValid;
		float _UseWeathering;
	CBUFFER_END

	struct Attributes {
		float3 positionOS : POSITION;
		float3 normalOS : NORMAL;
		float2 uv : TEXCOORD0;
	};

	struct Varyings {
		float4 positionCS : SV_POSITION;
		float3 positionRWS : TEXCOORD0;
		float3 normalWS : TEXCOORD1;
		float2 uv : TEXCOORD2;
	};

	Varyings Vert(Attributes input) {

		Varyings output;

		output.positionRWS = TransformObjectToWorld(input.positionOS);
		output.positionCS = TransformWorldToHClip(output.positionRWS);
		output.normalWS = TransformObjectToWorldNormal(input.normalOS);
		output.uv = input.uv;

		return output;

	}

	float4 Frag(Varyings input) : SV_Target {

		float3 silverTint = _SilverTint.rgb;
		float surfaceRoughness = _Roughness;
		#ifdef _MIRROR_WEATHERING
			float4 weathering = SAMPLE_TEXTURE2D(_WeatheringMap, sampler_WeatheringMap, input.uv);
			silverTint *= weathering.rgb;
			surfaceRoughness = weathering.a;
		#endif

		if (_PlanarValid > 0.5) {

			float3 positionWS = GetAbsolutePositionWS(input.positionRWS);

			float4 projected = mul(
				_PlanarViewProjection,
				float4(positionWS, 1.0)
			);

			if (projected.w > 0.00001) {

				float2 uv = projected.xy / projected.w * 0.5 + 0.5;

				#if UNITY_UV_STARTS_AT_TOP
					uv.y = 1.0 - uv.y;
				#endif

				if (all(uv >= 0.0) && all(uv <= 1.0)) {

					#ifdef _MIRROR_WEATHERING
						uint reflectionWidth, reflectionHeight;
						_PlanarReflection.GetDimensions(reflectionWidth, reflectionHeight);
						float mip = log2(1.0 + surfaceRoughness * surfaceRoughness * reflectionHeight * 0.3);
						float3 reflection = SAMPLE_TEXTURE2D_LOD(_PlanarReflection, sampler_PlanarReflection, uv, mip).rgb;
					#else
						float3 reflection = SAMPLE_TEXTURE2D(_PlanarReflection, sampler_PlanarReflection, uv).rgb;
					#endif

					return float4(reflection * silverTint, 1.0);

				}

			}

		}

		float3 viewDirection = GetWorldSpaceNormalizeViewDir(input.positionRWS);

		float3 reflectionDirection = reflect(
			-viewDirection,
			normalize(input.normalWS)
		);

		float mipLevel = saturate(surfaceRoughness) * 5.0;

		float3 environment = SampleSkyTexture(
			reflectionDirection,
			mipLevel,
			0
		).rgb;

		environment *= GetCurrentExposureMultiplier();

		return float4(environment * silverTint, 1.0);

	}

	ENDHLSL

	SubShader {

		Tags {
			"RenderType" = "HDUnlitShader"
			"RenderPipeline" = "HDRenderPipeline"
			"Queue" = "Geometry"
		}

		Pass {

			Name "DepthForwardOnly"
			Tags { "LightMode" = "DepthForwardOnly" }

			Cull Back
			ZWrite On
			ZTest LEqual

			Stencil {
				WriteMask 8
				Ref 0
				Comp Always
				Pass Replace
			}

			HLSLPROGRAM

			#pragma vertex DepthVert
			#pragma fragment DepthFrag
			#pragma multi_compile_fragment _ WRITE_MSAA_DEPTH

			float4 DepthVert(Attributes input) : SV_POSITION {
				return TransformObjectToHClip(input.positionOS);
			}

			#if defined(WRITE_MSAA_DEPTH)

				float4 DepthFrag(float4 positionCS : SV_POSITION) : SV_Target {
					return float4(positionCS.zzz, 1.0);
				}

			#else

				void DepthFrag() {}

			#endif

			ENDHLSL

		}

		Pass {

			Name "ForwardOnly"
			Tags { "LightMode" = "ForwardOnly" }

			Cull Back
			ZWrite On
			ZTest LEqual

			Stencil {
				WriteMask 3
				Ref 0
				Comp Always
				Pass Replace
			}

			HLSLPROGRAM

			#pragma vertex Vert
			#pragma fragment Frag
			#pragma shader_feature_local_fragment _MIRROR_WEATHERING

			ENDHLSL

		}

	}

	Fallback Off

}
