Shader "WM/Hp Bar Overlay"
{
	// 유닛 체력 바 전용. 엔진 기본 스프라이트 그림과 색은 같고 깊이 검사만 없음 (지형, 소품, 다른 몸에 안 묻힘)
	// - 몸 셰이더 (Billboard) 는 깊이 검사를 지켜야 해서 따로 둠
	// - 바끼리의 앞뒤와 배경, 채움 순서는 HPBar 루트의 SortingGroup 이 정함
	Properties
	{
		_MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
	}

	SubShader
	{
		Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

		Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
		Cull Off
		ZWrite Off
		ZTest Always

		Pass
		{
			HLSLPROGRAM
			#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

			#pragma vertex Vertex
			#pragma fragment Fragment
			#pragma multi_compile_instancing

			struct Attributes
			{
				COMMON_2D_INPUTS
				half4 color : COLOR;
			};

			struct Varyings
			{
				COMMON_2D_OUTPUTS
				half4 color : COLOR;
			};

			#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

			CBUFFER_START(UnityPerMaterial)
				half4 _Color;
			CBUFFER_END

			Varyings Vertex(Attributes input)
			{
				UNITY_SETUP_INSTANCE_ID(input);
				SetUpSpriteInstanceProperties();
				input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

				Varyings output = CommonUnlitVertex(input);
				output.color = input.color * _Color * unity_SpriteColor;
				return output;
			}

			half4 Fragment(Varyings input) : SV_Target
			{
				return CommonUnlitFragment(input, input.color);
			}
			ENDHLSL
		}
	}
}
