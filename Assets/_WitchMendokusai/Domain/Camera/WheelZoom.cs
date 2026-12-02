using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 휠 줌 거리 계산, 순수 함수 (시험 대상). 입력 판정과 적용은 CameraManager.WheelZoom.cs
	public static class WheelZoom
	{
		/// <summary>
		/// 휠 칸 수만큼 거리를 곱셈으로 바꾸고 기본 거리 대비 한도로 자름.
		/// 곱셈이라 가까울수록 미세, 멀수록 큰 걸음, 들어갔다 나오면 제자리.
		/// notches 가 양수면 확대 (거리 감소).
		/// 설정 오류 (기본 거리 0 이하, 최소 비율이 최대 비율보다 큼) 는 예외. ratioPerNotch 는 호출자의 [Range] 가 보장
		/// </summary>
		public static float NextDistance(float currentDistance, float notches, float ratioPerNotch, float defaultDistance, float minRatio, float maxRatio)
		{
			if (defaultDistance <= 0f)
				throw new ArgumentOutOfRangeException(nameof(defaultDistance), defaultDistance, "기본 거리는 0 보다 커야 함");
			if (minRatio > maxRatio)
				throw new ArgumentException($"최소 비율 {minRatio} 이 최대 비율 {maxRatio} 보다 큼");

			float scaled = currentDistance * Mathf.Pow(1f - ratioPerNotch, notches);
			return Mathf.Clamp(scaled, defaultDistance * minRatio, defaultDistance * maxRatio);
		}
	}
}
