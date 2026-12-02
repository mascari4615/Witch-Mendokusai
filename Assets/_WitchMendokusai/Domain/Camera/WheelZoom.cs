using UnityEngine;

namespace WitchMendokusai
{
	// 휠 줌 거리 계산, 순수 함수 (시험 대상). 입력 판정과 적용은 CameraManager.WheelZoom.cs
	public static class WheelZoom
	{
		// 한 칸 비율의 상한. 1 이면 한 칸에 거리 0 이 되어 되돌릴 수 없음
		private const float MAX_RATIO_PER_NOTCH = 0.9f;

		/// <summary>
		/// 휠 칸 수만큼 거리를 곱셈으로 바꾸고 기본 거리 대비 한도로 자름.
		/// 곱셈이라 가까울수록 미세, 멀수록 큰 걸음, 들어갔다 나오면 제자리.
		/// notches 가 양수면 확대 (거리 감소)
		/// </summary>
		public static float NextDistance(float currentDistance, float notches, float ratioPerNotch, float defaultDistance, float minRatio, float maxRatio)
		{
			if (defaultDistance <= 0f)
				return currentDistance;

			float ratio = Mathf.Clamp(ratioPerNotch, 0f, MAX_RATIO_PER_NOTCH);
			float scaled = currentDistance * Mathf.Pow(1f - ratio, notches);
			float lowerRatio = Mathf.Min(minRatio, maxRatio);
			float upperRatio = Mathf.Max(minRatio, maxRatio);
			return Mathf.Clamp(scaled, defaultDistance * lowerRatio, defaultDistance * upperRatio);
		}
	}
}
