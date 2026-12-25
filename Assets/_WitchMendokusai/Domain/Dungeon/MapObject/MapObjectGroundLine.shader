Shader "WM/MapObjectGroundLine"
{
	// 바닥 선 하나 (정다각형, 원, 진행 호) 를 지형에 투영. 맵 오브젝트 표식과 판 경계
	// 메시는 GroundProjectionMesh.Box, 값은 GroundLine.cs 가 MaterialPropertyBlock 으로 넘김. 길이는 월드 단위
	Properties
	{
		_Color ("Color", Color) = (1, 1, 1, 1)
		_Radius ("Corner radius (world)", Float) = 1
		_Width ("Line width (world)", Float) = 0.1
		_BoxSize ("Box size (world)", Float) = 2.2
		_Corners ("Corners (0 = circle)", Float) = 0
		_StartAngle ("First corner angle (radians)", Float) = 0
		_Arc ("Arc shown (0 to 1, from -Z toward +X)", Range(0, 1)) = 1
		_NormalMin ("Slope hidden below (normal y)", Range(0, 1)) = 0.08
		_NormalFull ("Slope full above (normal y)", Range(0, 1)) = 0.2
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
			CBUFFER_START(UnityPerMaterial)
				float4 _Color;
				float _Radius;
				float _Width;
				float _BoxSize;
				float _Corners;
				float _StartAngle;
				float _Arc;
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
				float2 local = (hit.uv - 0.5) * _BoxSize;
				float radial = length(local);
				// 각도는 +X 에서 -Z 쪽으로 셈. 중심의 atan2(0, 0) 을 피하려고 아주 작은 값을 더함
				float angle = atan2(-local.y, local.x + 1e-6);
				float lineDistance = radial - _Radius;
				if (_Corners > 2.5)
				{
					// 가장 가까운 변의 가운데 방향까지 각도
					float halfSector = PI / _Corners;
					float turn = (angle - _StartAngle) / (2.0 * halfSector);
					float fromMiddle = (frac(turn) - 0.5) * 2.0 * halfSector;
					lineDistance = radial * cos(fromMiddle) - _Radius * cos(halfSector);
				}
				// 앞뒤 물체의 경계에서는 미분이 튀므로 선 폭까지만
				float aa = clamp(fwidth(lineDistance), 1e-5, _Width);
				float alpha = saturate(0.5 + (_Width * 0.5 - abs(lineDistance)) / aa);
				alpha *= step(frac(0.25 - angle / TWO_PI), _Arc);
				return float4(_Color.rgb, _Color.a * alpha * hit.fade);
			}
			ENDHLSL
		}
	}
}
