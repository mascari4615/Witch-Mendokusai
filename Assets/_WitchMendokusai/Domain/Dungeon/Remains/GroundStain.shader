// 자국 캔버스를 투영 상자 (GroundProjectionMesh.Box) 로 지형에 그림. 해와 환경광을 받아 밤에 빛나지 않음
Shader "WM/Remains/GroundStain"
{
	Properties
	{
		_StainCanvas ("Canvas", 2D) = "black" {}
		_Opacity ("Opacity", Range(0, 1)) = 0.85
		_AlphaGain ("Alpha gain", Range(1, 4)) = 1.8
		_NormalMin ("Slope hidden below (normal y)", Range(0, 1)) = 0.3
		_NormalFull ("Slope full above (normal y)", Range(0, 1)) = 0.5
	}
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-400" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
		Pass
		{
			Name "GroundStain"
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest Always
			Cull Front
			Stencil { Ref 128 ReadMask 128 Comp NotEqual }

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "../../../Core/Shaders/GroundProjection.hlsl"

			TEXTURE2D(_StainCanvas); SAMPLER(sampler_StainCanvas);
			CBUFFER_START(UnityPerMaterial)
				float _Opacity;
				float _NormalMin;
				float _NormalFull;
				float _AlphaGain;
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

			half4 Frag(Varyings input) : SV_Target
			{
				GroundHit hit = ProjectToGround(input.positionCS, _NormalMin, _NormalFull);
				half4 stain = SAMPLE_TEXTURE2D(_StainCanvas, sampler_StainCanvas, hit.uv);
				// 가장자리 2% 는 옅게 (캔버스 끝이 칼선으로 안 보이게)
				float2 edge = min(hit.uv, 1.0 - hit.uv);
				half border = saturate(min(edge.x, edge.y) / 0.02);
				Light mainLight = GetMainLight();
				half3 light = mainLight.color * saturate(mainLight.direction.y) + SampleSH(half3(0, 1, 0));
				// 도장은 빈 (검은) 캔버스에 알파로 섞여 색이 알파만큼 어두워져 있음. 알파로 나눠 원래 색으로
				half3 color = saturate(stain.rgb / max(stain.a, 0.02));
				return half4(color * light, saturate(stain.a * _AlphaGain) * _Opacity * border * hit.fade);
			}
			ENDHLSL
		}
	}
}
