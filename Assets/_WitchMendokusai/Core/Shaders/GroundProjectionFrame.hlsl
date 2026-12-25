#ifndef WM_GROUND_PROJECTION_FRAME_INCLUDED
#define WM_GROUND_PROJECTION_FRAME_INCLUDED

// 바닥 투영 (GroundProjection.hlsl) 을 상자마다 다른 자리와 방향으로. 상자 여럿을 메시 하나에 합쳐 그리는 묶음 (FxQuadBatch) 용
// - 합친 메시는 오브젝트 행렬이 하나라 상자의 틀 (중심, 가로 축, 세로 축) 을 정점에 실어 넘김
#include "GroundProjection.hlsl"

// center 는 상자 중심, halfHeight 는 반 높이. halfRight 와 halfUp 은 표시의 반 변 (월드 xz, 서로 직각)
GroundHit ProjectToGroundFrame(float4 positionCS, float3 center, float halfHeight, float2 halfRight, float2 halfUp, float normalMin, float normalFull)
{
	GroundHit hit;
	float2 screenUV = GetNormalizedScreenSpaceUV(positionCS);
	#if UNITY_REVERSED_Z
		float depth = SampleSceneDepth(screenUV);
	#else
		float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(screenUV));
	#endif
	hit.positionWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
	// 미분은 clip 앞에서
	float3 normalWS = cross(ddy(hit.positionWS), ddx(hit.positionWS));
	float up = abs(normalWS.y) / max(length(normalWS), 1e-6);
	float3 offset = hit.positionWS - center;
	float2 local = float2(dot(offset.xz, halfRight) / max(dot(halfRight, halfRight), 1e-8), dot(offset.xz, halfUp) / max(dot(halfUp, halfUp), 1e-8));
	float height = offset.y / max(halfHeight, 1e-4);
	clip(1.0 - abs(float3(local, height)));
	hit.uv = local * 0.5 + 0.5;
	float heightFade = saturate((1.0 - abs(height)) * 3.0);
	hit.fade = smoothstep(normalMin, normalFull, up) * heightFade;
	return hit;
}

// 판을 크기 (size, 1, size) 로만 다루는 코드용. 세로 배율과 상관없이 가로 크기에서 투영 높이를 정함
// 높이 식은 GroundProjectionHeight.For 와 같음 (경사 40도, 옅어짐 여유 1.5배, 상한 24m)
float GroundPlateHeight()
{
	float3 axisX = TransformObjectToWorldDir(float3(1, 0, 0), false);
	float3 axisZ = TransformObjectToWorldDir(float3(0, 0, 1), false);
	return min(24.0, 1.0 + 2.517 * 0.5 * max(length(axisX), length(axisZ)));
}

// GroundProjectionMesh.Box 의 꼭짓점을 월드 자리로
float3 GroundPlateVertex(float3 positionOS)
{
	float3 positionWS = TransformObjectToWorld(float3(positionOS.x, 0, positionOS.z));
	positionWS.y += positionOS.y * GroundPlateHeight();
	return positionWS;
}

GroundHit ProjectToGroundPlate(float4 positionCS, float normalMin, float normalFull)
{
	float3 center = TransformObjectToWorld(float3(0, 0, 0));
	float3 halfRight = TransformObjectToWorldDir(float3(0.5, 0, 0), false);
	float3 halfUp = TransformObjectToWorldDir(float3(0, 0, 0.5), false);
	return ProjectToGroundFrame(positionCS, center, GroundPlateHeight() * 0.5, halfRight.xz, halfUp.xz, normalMin, normalFull);
}

#endif
