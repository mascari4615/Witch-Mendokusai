#ifndef WM_WORLD_BEND_INCLUDED
#define WM_WORLD_BEND_INCLUDED

// 둥근 지평선 (실험). 카메라에서 수평으로 멀수록 땅이 아래로 말림. 지형, 풀, 땅에 선 소품의 정점 셰이더만 부름
// _WM_WorldBend 는 세기 (1/m). 0 이면 아무것도 안 바뀜 (안 켠 스테이지는 전역 값이 0 이라 그대로)
// _WM_WorldBendFree 는 가까운 여유 (m). 이 안은 휘지 않음
// 값은 전역 하나씩. 스테이지나 카메라 쪽 소유자가 Shader.SetGlobalFloat 로 넣는다 (WMWind 와 같은 방식)
// Core.hlsl (_WorldSpaceCameraPos) 뒤에 포함
float _WM_WorldBend;
float _WM_WorldBendFree;

float3 WMWorldBend(float3 positionWS)
{
    float distanceWS = length(positionWS.xz - _WorldSpaceCameraPos.xz);
    float excess = max(0.0, distanceWS - _WM_WorldBendFree);
    positionWS.y -= _WM_WorldBend * excess * excess;
    return positionWS;
}

#endif
