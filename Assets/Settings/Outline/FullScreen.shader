Shader "Custom/OutlineFullscreen" {

	Properties {
		[HDR] _OutlineColor("Outline Color", Color) = (1, 1, 1, 1)
		_Thickness("Thickness (Pixels)", Range(1, 10)) = 2
	}

	HLSLINCLUDE

	#pragma target 4.5

	#include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

	float4 _OutlineColor;
	float _Thickness;

	float GetMask(float2 uv) {
		float3 color = CustomPassSampleCustomColor(saturate(uv)).rgb;
		return step(0.01, max(color.r, max(color.g, color.b)));
	}

	float4 FullScreenPass(Varyings varyings) : SV_Target {

		UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);

		float2 uv = varyings.positionCS.xy * _ScreenSize.zw;
		float thickness = _Thickness * (_ScreenSize.y / 1080.0);
		float2 offset = _ScreenSize.zw * thickness;

		float center = GetMask(uv);
		float edge = 0;

		[unroll]
		for (int i = 0; i < 8; i++) {

			float angle = i * 0.785398163;
			float2 direction = float2(cos(angle), sin(angle));

			edge = max(edge, GetMask(uv + direction * offset));

		}

		float alpha = saturate(edge - center);

		return float4(_OutlineColor.rgb, alpha * _OutlineColor.a);

	}

	ENDHLSL

	SubShader {
		Pass {

			Name "Outline"

			ZWrite Off
			ZTest Always
			Cull Off
			Blend SrcAlpha OneMinusSrcAlpha

			HLSLPROGRAM

			#pragma vertex Vert
			#pragma fragment FullScreenPass

			ENDHLSL

		}
	}

	Fallback Off

}