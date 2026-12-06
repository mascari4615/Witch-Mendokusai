Shader "WM/SpawnBeam"
{
	// 등장 때 땅에서 솟는 빛기둥. 위가 열린 원기둥 옆면 하나. 아래가 진하고 위로 갈수록 옅어짐
	// 밝은 띠 하나가 아래에서 위로 올라가며 높이를 읽게 함. 값은 MonsterLifeFxDriver 가 렌더러별 속성 블록으로 넣음
	Properties
	{
		_Color ("Color (HDR)", Color) = (1, 1, 1, 1)
		_Shape ("Band position, Fade power, Band width, Band strength", Vector) = (0, 1.5, 0.12, 1)
	}
	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend SrcAlpha One
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float4 _Shape;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			Varyings Vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.uv = input.uv;
				return output;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				float height = saturate(input.uv.y);
				float fade = pow(saturate(1.0 - height), max(_Shape.y, 0.01));
				// 땅에 닿는 가장자리가 갑자기 잘리지 않게 아래 끝만 살짝 부드럽게
				float foot = smoothstep(0.0, 0.04, height);
				float bandDistance = (height - _Shape.x) / max(_Shape.z, 0.0001);
				float band = exp(-bandDistance * bandDistance) * _Shape.w;
				// 꼭대기가 직사각형으로 잘려 보이지 않게 위 끝을 부드럽게 지움
				float top = 1.0 - smoothstep(0.55, 1.0, height);
				float strength = saturate(fade * foot + band) * top;
				return float4(_Color.rgb * (1.0 + band), _Color.a * strength);
			}
			ENDHLSL
		}
	}
}
