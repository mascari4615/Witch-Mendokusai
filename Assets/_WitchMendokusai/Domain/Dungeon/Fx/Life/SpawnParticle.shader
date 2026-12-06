Shader "WM/SpawnParticle"
{
	// 등장 입자 (흙, 풀잎, 안개, 반짝임). 알파 혼합, 입자 색 곱하기. MonsterLifeFxDriver.Particles 가 ParticleSystem 으로 그림
	Properties
	{
		_MainTex ("Texture", 2D) = "white" {}
		_Tint ("Tint", Color) = (1, 1, 1, 1)
		[Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend (OneMinusSrcAlpha 알파, One 가산)", Float) = 10
	}
	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend SrcAlpha [_DstBlend]
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float4 _Tint;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
				float2 uv : TEXCOORD0;
				float4 color : COLOR;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float4 color : COLOR;
			};

			Varyings Vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
				output.color = input.color;
				return output;
			}

			half4 Frag(Varyings input) : SV_Target
			{
				return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color * _Tint;
			}
			ENDHLSL
		}
	}
}
