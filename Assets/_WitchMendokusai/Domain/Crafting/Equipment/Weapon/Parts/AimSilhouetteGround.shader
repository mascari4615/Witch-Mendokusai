Shader "WM/AimSilhouetteGround"
{
	// 발밑 공격 실루엣 (끝이 뾰족한 칼날꼴) 을 지형에 투영. 상자의 +Z 가 정면. 값은 AimSilhouette.cs 가 넘김
	Properties
	{
		_Color ("Color", Color) = (0, 0, 0, 0.4)
		_TipRatio ("Tip length ratio", Range(0, 1)) = 0.35
		_NormalMin ("Slope hidden below (normal y)", Range(0, 1)) = 0.3
		_NormalFull ("Slope full above (normal y)", Range(0, 1)) = 0.5
	}
	SubShader
	{
		// 유닛 스프라이트보다 먼저 그려서 유닛이 표시 위에 오게 함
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
				float _TipRatio;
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
				// 끝으로 갈수록 폭이 줄어듦
				float halfWidth = 0.5 * saturate((1.0 - hit.uv.y) / max(_TipRatio, 1e-4));
				clip(halfWidth - abs(hit.uv.x - 0.5));
				return float4(_Color.rgb, _Color.a * hit.fade);
			}
			ENDHLSL
		}
	}
}
