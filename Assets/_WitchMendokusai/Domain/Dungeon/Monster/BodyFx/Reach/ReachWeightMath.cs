using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 촉수가 뻗는 정도의 순수 수학. 목표가 멀면 0, 가까우면 1, 사이는 부드럽게 (smoothstep)
	/// - 트랜스폼과 목표 찾기는 MonsterReachTargeter 몫
	/// </summary>
	public static class ReachWeightMath
	{
		// startDistance 와 fullDistance 가 이보다 가까우면 경계 없는 문턱으로 봄 (0 나누기 막이, 조정값 아님)
		private const float MIN_SPAN = 0.0001f;
		// 엇갈림 비율 상한 (0 나누기 막이, 조정값 아님)
		private const float MAX_SPREAD = 0.9f;

		/// <summary> distance 가 startDistance 이상이면 0, fullDistance 이하면 1. fullDistance 가 startDistance 보다 작아야 함 </summary>
		public static float Weight(float distance, float startDistance, float fullDistance)
		{
			float span = startDistance - fullDistance;
			if (span < MIN_SPAN)
				return distance <= fullDistance ? 1f : 0f;
			float linear = Mathf.Clamp01((startDistance - distance) / span);
			return linear * linear * (3f - 2f * linear);
		}

		/// <summary>
		/// 촉수마다 뻗기 시작을 엇갈리게 함. 촉수 index 는 전체 정도가 spread 비율 안에서 차례로 올라야 시작하고, 정도 1 이면 모두 1.
		/// spread 는 0 (동시) 에서 1 미만 (마지막 촉수는 정도가 끝에 가야 시작)
		/// </summary>
		public static float Staggered(float weight, int index, int count, float spread)
		{
			float clampedSpread = Mathf.Clamp(spread, 0f, MAX_SPREAD);
			float delay = count > 1 ? clampedSpread * index / (count - 1) : 0f;
			float linear = Mathf.Clamp01((weight - delay) / (1f - clampedSpread));
			return linear * linear * (3f - 2f * linear);
		}
	}
}
