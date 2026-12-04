using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 발 디딤의 순수 수학 (다리 많은 몸의 걷기). 발은 땅에 붙어 있다가 몸이 멀어지면 새 자리로 한 걸음 옮김
	/// - 걸음을 뗄지 (ShouldStep), 새 자리 (Target), 걸음 도중 발 위치 (Evaluate) 만 계산. 트랜스폼과 시간은 MonsterLegStepper 몫
	/// </summary>
	public static class FootStepMath
	{
		// 이동 방향 길이의 제곱이 이보다 작으면 방향 없음으로 봄 (NaN 막이, 조정값 아님)
		private const float MIN_SQUARE_LENGTH = 0.000001f;

		/// <summary> 땅에 붙은 발이 쉴 자리에서 stepDistance 보다 멀어지면 걸음을 뗌 </summary>
		public static bool ShouldStep(Vector3 planted, Vector3 rest, float stepDistance)
			=> (rest - planted).sqrMagnitude > stepDistance * stepDistance;

		/// <summary> 걸음 도중 발 위치. progress 0..1, 시작과 끝은 부드럽게 (smoothstep), 가운데에서 lift 만큼 들림 </summary>
		public static Vector3 Evaluate(Vector3 from, Vector3 to, float progress, float lift)
		{
			float clamped = Mathf.Clamp01(progress);
			float eased = clamped * clamped * (3f - 2f * clamped);
			Vector3 position = Vector3.Lerp(from, to, eased);
			position.y += Mathf.Sin(clamped * Mathf.PI) * lift;
			return position;
		}

		/// <summary>
		/// 걸음에 걸리는 시간. 몸이 빠를수록 짧게 (한 걸음 사이에 몸이 stepDistance 의 절반쯤 가는 시간), maxSeconds 와 minSeconds 사이로 막음
		/// 속도 0 이면 maxSeconds
		/// </summary>
		public static float StepSeconds(float stepDistance, float speed, float minSeconds, float maxSeconds)
		{
			if (speed <= 0f)
				return maxSeconds;
			return Mathf.Clamp(stepDistance * 0.5f / speed, minSeconds, maxSeconds);
		}

		/// <summary> 새 디딤 자리. 쉴 자리에서 이동 방향 (수평) 으로 overshootRatio * stepDistance 만큼 앞서 디뎌 몸이 덜 따라잡히게 함 </summary>
		public static Vector3 Target(Vector3 rest, Vector3 moveDirection, float stepDistance, float overshootRatio)
		{
			Vector3 flat = new Vector3(moveDirection.x, 0f, moveDirection.z);
			if (flat.sqrMagnitude < MIN_SQUARE_LENGTH)
				return rest;
			return rest + flat.normalized * (stepDistance * overshootRatio);
		}

		/// <summary> 엉덩이에서 maxDistance 보다 멀리 있는 발을 엉덩이 쪽으로 당겨 그 거리에 맞춤. 이미 안이면 그대로. maxDistance 가 0 이하면 제한 없음 </summary>
		public static Vector3 ClampReach(Vector3 hip, Vector3 foot, float maxDistance)
		{
			if (maxDistance <= 0f)
				return foot;
			Vector3 offset = foot - hip;
			float distance = offset.magnitude;
			return distance <= maxDistance ? foot : hip + offset * (maxDistance / distance);
		}
	}
}
