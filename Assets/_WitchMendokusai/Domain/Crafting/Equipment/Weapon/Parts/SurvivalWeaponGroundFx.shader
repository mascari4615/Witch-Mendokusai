Shader "WM/SurvivalWeaponGroundFx"
{
	// 무기와 스킬의 바닥 원 (범위 고리와 옅은 채움). WM/SurvivalWeaponFx 의 Field 모양을 지형에 투영
	// 메시는 한 변 1 의 상자 (기본 Cube 나 GroundProjectionMesh.Box), 배율의 y 가 투영 높이. 회전은 수평 그대로
	Properties
	{
		_Color ("Color", Color) = (1, 1, 1, 1)
		_FillAlpha ("Fill alpha", Range(0, 1)) = 0.08
		_RingAlpha ("Ring alpha", Range(0, 1)) = 0.45
		_RingWidth ("Ring width", Range(0.01, 0.5)) = 0.05
		_PulseSpeed ("Pulse speed", Float) = 0
		_PulseAmount ("Pulse amount", Range(0, 1)) = 0
		_Alpha ("Alpha", Range(0, 1)) = 1
		_NormalMin ("Slope hidden below (normal y)", Range(0, 1)) = 0.3
		_NormalFull ("Slope full above (normal y)", Range(0, 1)) = 0.5
	}
	SubShader
	{
		Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "DisableBatching"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest Always
			Cull Front
			Stencil { Ref 128 ReadMask 128 Comp NotEqual }
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "../../../../../Core/Shaders/GroundProjection.hlsl"
			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float _FillAlpha;
				float _RingAlpha;
				float _RingWidth;
				float _PulseSpeed;
				float _PulseAmount;
				float _Alpha;
				float _NormalMin;
				float _NormalFull;
			CBUFFER_END
			struct Attributes { float4 positionOS : POSITION; };
			struct Varyings { float4 positionCS : SV_POSITION; };
			Varyings Vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				return output;
			}
			float4 Frag(Varyings input) : SV_Target
			{
				GroundHit hit = ProjectToGround(input.positionCS, _NormalMin, _NormalFull);
				float radius = length(hit.uv * 2.0 - 1.0);
				clip(1.0 - radius);
				float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;
				float alpha = radius > 1.0 - _RingWidth ? _RingAlpha : _FillAlpha * pulse;
				return float4(_Color.rgb, alpha * _Color.a * _Alpha * hit.fade);
			}
			ENDHLSL
		}
	}
}
