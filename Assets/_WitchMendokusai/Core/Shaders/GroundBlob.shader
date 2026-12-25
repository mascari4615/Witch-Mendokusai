// 바닥에 투영하는 둥근 그림자와 줍는 범위. 상자 (GroundProjectionMesh.Box) 를 그리고 깊이로 찾은 실제 바닥에만 칠함
// - 여러 개를 한 번에 그림 (GroundBlobBatch, 인스턴싱). 몬스터 몸 효과의 바닥 원 (MonsterBodyFx) 은 렌더러 하나씩
// - 발밑 바닥이 멀면 (점프, 낙하, 떠 있음) 작아지고 옅어짐. 발밑 높이는 닿은 면을 상자 중심까지 이어 추정해 경사에서도 고름
// - 이은 높이가 발보다 높은 면은 안 칠함. 오르막은 이으면 발높이로 돌아오고, 서 있는 몸은 바깥으로 기울어 발보다 높게 나옴
Shader "WM/GroundBlob"
{
	Properties
	{
		[NoScaleOffset] _MainTex ("Shape", 2D) = "white" {}
		_Color ("Color", Color) = (0, 0, 0, 0.5)
		_Blob ("Anchor height (world), Disc softness (0 = texture only)", Vector) = (0, 0, 0, 0)
		[Header(Height)]
		_FadeHeight ("Height where it disappears (m)", Float) = 2.5
		_ShrinkScale ("Size left at that height", Range(0.05, 1)) = 0.5
		_ContactHeight ("Height still counted as touching (m)", Float) = 0.15
		[Header(Slope)]
		_Slope ("Steepest slope covered (rise per metre)", Float) = 1
		_SlopeMax ("Largest rise or drop covered (m)", Float) = 4
		_Bump ("Bumps covered above the foot (rise per metre)", Float) = 0.3
		_TopSoftness ("Softness above the foot (m)", Float) = 0.1
		_NormalMin ("Surface up where it starts", Range(0, 1)) = 0.5
		_NormalFull ("Surface up where it is full", Range(0, 1)) = 0.7
	}
	SubShader
	{
		Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass
		{
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest Always
			Cull Front
			Stencil { Ref 128 ReadMask 128 Comp NotEqual }

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "GroundProjection.hlsl"
			#include "WMWorldBend.hlsl"

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			CBUFFER_START(UnityPerMaterial)
				float _FadeHeight;
				float _ShrinkScale;
				float _ContactHeight;
				float _Slope;
				float _SlopeMax;
				float _Bump;
				float _TopSoftness;
				float _NormalMin;
				float _NormalFull;
			CBUFFER_END

			UNITY_INSTANCING_BUFFER_START(BlobProps)
				UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
				UNITY_DEFINE_INSTANCED_PROP(float4, _Blob)
			UNITY_INSTANCING_BUFFER_END(BlobProps)

			struct Attributes
			{
				float4 positionOS : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			Varyings Vert(Attributes input)
			{
				Varyings output;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				return output;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(input);
				float4 color = UNITY_ACCESS_INSTANCED_PROP(BlobProps, _Color);
				float4 blob = UNITY_ACCESS_INSTANCED_PROP(BlobProps, _Blob);

				GroundHit hit = ProjectToGround(input.positionCS, _NormalMin, _NormalFull);
				float3 normalWS = cross(ddy(hit.positionWS), ddx(hit.positionWS));

				// 땅은 멀수록 휘어 내려가 그려지므로 휘기 전 높이로 되돌림
				float groundHeight = hit.positionWS.y * 2.0 - WMWorldBend(hit.positionWS).y;
				float3 center = GetObjectToWorldMatrix()._m03_m13_m23;
				float2 toCenter = center.xz - hit.positionWS.xz;
				float distanceToCenter = length(toCenter);
				float slopeReach = min(distanceToCenter * _Slope, _SlopeMax);

				// 닿은 면을 중심까지 이은 높이. 경사 위에서도 발밑 거리가 표시 전체에서 같음
				float rise = -dot(normalWS.xz, toCenter) * (normalWS.y < 0.0 ? -1.0 : 1.0) / max(abs(normalWS.y), 1e-6);
				float footGround = groundHeight + clamp(rise, -slopeReach, slopeReach);
				float away = saturate((blob.x - footGround - _ContactHeight) / max(_FadeHeight, 1e-3));

				float above = footGround - blob.x - _ContactHeight - distanceToCenter * _Bump;
				float top = 1.0 - smoothstep(0.0, max(_TopSoftness, 1e-3), above);

				float2 shape = (hit.uv - 0.5) / lerp(1.0, _ShrinkScale, away);
				float inside = all(abs(shape) <= 0.5) ? 1.0 : 0.0;
				// 깊이로 되찾은 자리는 미분이 튀므로 밉을 고정
				float4 tint = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, shape + 0.5, 0) * color;
				float disc = blob.y > 0.0 ? 1.0 - smoothstep(1.0 - blob.y, 1.0, length(shape) * 2.0) : 1.0;
				return float4(tint.rgb, tint.a * disc * inside * top * (1.0 - away) * hit.fade);
			}
			ENDHLSL
		}
	}
}
