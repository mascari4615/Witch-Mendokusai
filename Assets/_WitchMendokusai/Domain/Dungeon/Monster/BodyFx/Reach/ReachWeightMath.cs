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

		/// <summary> distance 가 startDistance 이상이면 0, fullDistance 이하면 1. fullDistance 가 startDistance 보다 작아야 함 </summary>
		public static float Weight(float distance, float startDistance, float fullDistance)
		{
			float span = startDistance - fullDistance;
			if (span < MIN_SPAN)
				return distance <= fullDistance ? 1f : 0f;
			float linear = Mathf.Clamp01((startDistance - distance) / span);
			return linear * linear * (3f - 2f * linear);
		}
	}
}
