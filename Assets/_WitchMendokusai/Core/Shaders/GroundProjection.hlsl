#ifndef WM_GROUND_PROJECTION_INCLUDED
#define WM_GROUND_PROJECTION_INCLUDED

// 바닥 표시를 지형에 투영하는 공통 부분. 공격 예고, 그림자, 줍는 범위처럼 바닥에 까는 표시는 전부 이것을 씀
// - 판 대신 상자 (GroundProjectionMesh.Box, 한 변 1) 를 그리고, 화소마다 깊이로 실제 바닥 자리를 되찾아 상자의 xz 를 무늬 자리로 씀
// - 패스 설정: Cull Front, ZTest Always, ZWrite Off (카메라가 상자 안에 있어도 그려짐)
// - 몸 위에는 안 그림: Stencil { Ref 128 ReadMask 128 Comp NotEqual }. 몸 셰이더 (WM ToonSurface) 가 128 비트를 씀
// - 깊이 텍스처 필요. URP 에셋의 Depth Texture 켬
// - Core.hlsl 을 먼저 include
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

struct GroundHit
{
	float2 uv; // 상자 xz, 0 ~ 1. 판의 uv 와 같은 방향 (v 가 +Z)
	float3 positionWS;
	float fade; // 가파른 면과 상자 위아래 끝에서 0
};

// normalMin 보다 가파른 면 (절벽, 서 있는 몸) 에는 안 그림. normalMin 과 normalFull 사이는 부드럽게
GroundHit ProjectToGround(float4 positionCS, float normalMin, float normalFull)
{
	GroundHit hit;
	float2 screenUV = GetNormalizedScreenSpaceUV(positionCS);
	#if UNITY_REVERSED_Z
		float depth = SampleSceneDepth(screenUV);
	#else
		float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(screenUV));
	#endif
	hit.positionWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
	float3 positionOS = TransformWorldToObject(hit.positionWS);
	// 미분은 clip 앞에서
	float3 normalWS = cross(ddy(hit.positionWS), ddx(hit.positionWS));
	float up = abs(normalWS.y) / max(length(normalWS), 1e-6);
	clip(0.5 - abs(positionOS));
	hit.uv = positionOS.xz + 0.5;
	float heightFade = saturate((0.5 - abs(positionOS.y)) * 6.0);
	hit.fade = smoothstep(normalMin, normalFull, up) * heightFade;
	return hit;
}

#endif
