Shader "WM/Fx/GroundTexture"
{
	// 그림 한 장을 지형에 투영. 바닥에 눕힌 스프라이트 대신 씀. 메시는 한 변 1 의 상자 (기본 Cube 나 GroundProjectionMesh.Box)
	Properties
	{
		_MainTex ("Texture", 2D) = "white" {}
		_Color ("Color", Color) = (1, 1, 1, 1)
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
			#include "../../../Core/Shaders/GroundProjection.hlsl"
			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float4 _Color;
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
				float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, hit.uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;
				color.a *= hit.fade;
				return color;
			}
			ENDHLSL
		}
	}
}
