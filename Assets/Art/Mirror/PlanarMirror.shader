Shader "GameJam/Planar Mirror" {

	Properties {
		_SilverTint("Silver tint (linear)", Vector) = (0.93, 0.95, 0.96, 1)
		_Roughness("Roughness", Range(0, 1)) = 0.015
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

	CBUFFER_START(UnityPerMaterial)
		float4 _SilverTint;
		float4x4 _PlanarViewProjection;
		float _Roughness;
		float _PlanarValid;
	CBUFFER_END

	struct Attributes {
		float3 positionOS : POSITION;
		float3 normalOS : NORMAL;
	};

	struct Varyings {
		float4 positionCS : SV_POSITION;
		float3 positionRWS : TEXCOORD0;
		float3 normalWS : TEXCOORD1;
	};

	Varyings Vert(Attributes input) {

		Varyings output;

		output.positionRWS = TransformObjectToWorld(input.positionOS);
		output.positionCS = TransformWorldToHClip(output.positionRWS);
		output.normalWS = TransformObjectToWorldNormal(input.normalOS);

		return output;

	}

	float4 Frag(Varyings input) : SV_Target {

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

					float3 reflection = SAMPLE_TEXTURE2D(
						_PlanarReflection,
						sampler_PlanarReflection,
						uv
					).rgb;

					return float4(reflection * _SilverTint.rgb, 1.0);

				}

			}

		}

		float3 viewDirection = GetWorldSpaceNormalizeViewDir(input.positionRWS);

		float3 reflectionDirection = reflect(
			-viewDirection,
			normalize(input.normalWS)
		);

		float mipLevel = saturate(_Roughness) * 5.0;

		float3 environment = SampleSkyTexture(
			reflectionDirection,
			mipLevel,
			0
		).rgb;

		environment *= GetCurrentExposureMultiplier();

		return float4(environment * _SilverTint.rgb, 1.0);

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

			ENDHLSL

		}

	}

	Fallback Off

}