using UnityEngine;

namespace WitchMendokusai
{
	// 바닥 투영 상자 (GroundProjectionMesh.Box) 의 높이. 표시가 닿는 수평 거리에서 구함
	// - 경사 40도에서 가장 먼 끝이 지형에 닿고, 상자 위아래 끝의 옅어지는 구간 (GroundProjection.hlsl) 에 안 걸리는 높이
	// - 상자 중심은 바닥 높이
	public static class GroundProjectionHeight
	{
		// reach 는 상자 중심 높이를 잰 자리에서 표시 끝까지 수평 거리 (m)
		public static float For(float reach) => Mathf.Min(GroundProjectionSettings.Load().MaxHeight, Unlimited(reach));

		// 판 경계나 화면 전체를 덮는 자국처럼 층을 안 가리는 것
		public static float Unlimited(float reach)
		{
			GroundProjectionSettings settings = GroundProjectionSettings.Load();
			return settings.BaseHeight + 2f * settings.FadeMargin * Mathf.Tan(settings.MaxSlopeDegrees * Mathf.Deg2Rad) * reach;
		}
	}
}
