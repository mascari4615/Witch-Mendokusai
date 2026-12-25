Shader "WM/GroundPuff"
{
	// 발밑에 깔리는 먼지 고리와 바닥 원. 투영 상자 (GroundProjectionMesh.Box) 로 지형에 붙음
	// 값은 MonsterLifeFxDriver 와 MonsterBodyFx 가 렌더러별 속성 블록으로 넣음. 카메라를 보는 번짐은 WM/BodyGlow
	Properties
	{
		_Color ("Color", Color) = (1, 1, 1, 1)
		_Shape ("Inner ratio, Softness", Vector) = (0, 0.25, 0, 0)
		_NormalMin ("Slope hidden below (normal y)", Range(0, 1)) = 0.3
		_NormalFull ("Slope full above (normal y)", Range(0, 1)) = 0.5
	}
	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "DisableBatching"="True" }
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
			#include "../../../../Core/Shaders/GroundProjection.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float4 _Shape;
				float _NormalMin;
				float _NormalFull;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
			};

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
				float softness = max(_Shape.y, 0.0001);
				float inner = smoothstep(_Shape.x - softness, _Shape.x, radius);
				float outer = 1.0 - smoothstep(1.0 - softness, 1.0, radius);
				return float4(_Color.rgb, _Color.a * inner * outer * hit.fade);
			}
			ENDHLSL
		}
	}
}
