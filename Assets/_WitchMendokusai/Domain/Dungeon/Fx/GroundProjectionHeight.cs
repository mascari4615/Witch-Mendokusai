using UnityEngine;

namespace WitchMendokusai
{
	// 바닥 투영 상자 (GroundProjectionMesh.Box) 의 높이. 표시가 닿는 수평 거리에서 구함
	// - 경사 40도에서 가장 먼 끝이 지형에 닿고, 상자 위아래 끝의 옅어지는 구간 (GroundProjection.hlsl) 에 안 걸리는 높이
	// - 상자 중심은 바닥 높이
	public static class GroundProjectionHeight
	{
		// 걸을 수 있는 가장 가파른 경사 (도)
		private const float MAX_SLOPE_DEGREES = 40f;
		// 상자 반 높이의 바깥 1/3 은 옅어지는 구간. 그 안쪽에 들게 키우는 배
		private const float FADE_MARGIN = 1.5f;
		// 아주 작은 표시도 울퉁불퉁한 바닥과 턱을 덮는 기본 높이 (m)
		private const float BASE_HEIGHT = 1f;
		// 다른 층에 묻지 않게 막는 상한 (m)
		private const float MAX_HEIGHT = 24f;

		private static readonly float HEIGHT_PER_REACH = 2f * FADE_MARGIN * Mathf.Tan(MAX_SLOPE_DEGREES * Mathf.Deg2Rad);

		// reach 는 상자 중심 높이를 잰 자리에서 표시 끝까지 수평 거리 (m)
		public static float For(float reach) => Mathf.Min(MAX_HEIGHT, Unlimited(reach));

		// 판 경계나 화면 전체를 덮는 자국처럼 층을 안 가리는 것
		public static float Unlimited(float reach) => BASE_HEIGHT + HEIGHT_PER_REACH * reach;
	}
}
