using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 머리카락, 치마 같은 곁가지 뼈의 스프링 수학. 뼈 한 마디의 끝점이 쉴 자리로 스프링에 끌려가며 흔들림
	/// - 끝점은 뼈 길이만큼만 피벗에서 떨어진 구 위에 있음 (길이 제약)
	/// - 위치 배열과 수치만 받음. 어느 뼈를 어떻게 돌릴지는 BoneSpringChain 몫
	/// </summary>
	public static class SpringTipMath
	{
		// 0 나누기와 NaN 막이 (길이의 제곱 기준). 조정값이 아님
		private const float MIN_SQUARE_LENGTH = 0.00000001f;

		/// <summary>
		/// 끝점 (tip) 과 속도를 deltaTime 만큼 진행. restTip 은 몸이 움직여도 따라가는 쉴 자리
		/// stiffness 는 쉴 자리로 끌리는 세기 (1/s²), damping 은 속도 감쇠 (1/s), gravity 는 월드 가속도
		/// maxAngle 은 쉴 자리 방향에서 벗어나는 각도의 상한 (도)
		/// </summary>
		public static void Step(Vector3 pivot, float length, Vector3 restTip, ref Vector3 tip, ref Vector3 velocity, float stiffness, float damping, Vector3 gravity, float deltaTime, float maxAngle = 180f)
		{
			if (deltaTime <= 0f)
				return;
			Vector3 acceleration = (restTip - tip) * stiffness + gravity;
			Vector3 nextVelocity = (velocity + acceleration * deltaTime) * Mathf.Exp(-damping * deltaTime);
			Vector3 nextTip = tip + nextVelocity * deltaTime;
			nextTip = ConstrainLength(pivot, nextTip, restTip, length);
			nextTip = ConstrainAngle(pivot, nextTip, restTip, maxAngle);
			velocity = (nextTip - tip) / deltaTime;
			tip = nextTip;
		}

		/// <summary> 끝점을 피벗에서 length 만큼 떨어진 구 위로 당김. 피벗과 겹치면 쉴 자리 방향 </summary>
		public static Vector3 ConstrainLength(Vector3 pivot, Vector3 tip, Vector3 restTip, float length)
		{
			Vector3 offset = tip - pivot;
			if (offset.sqrMagnitude < MIN_SQUARE_LENGTH)
				offset = restTip - pivot;
			if (offset.sqrMagnitude < MIN_SQUARE_LENGTH)
				return pivot;
			return pivot + offset.normalized * length;
		}

		/// <summary> 끝점을 쉴 자리 방향에서 maxAngle (도) 안으로 돌림. 피벗과의 거리는 그대로 </summary>
		public static Vector3 ConstrainAngle(Vector3 pivot, Vector3 tip, Vector3 restTip, float maxAngle)
		{
			Vector3 rest = restTip - pivot;
			Vector3 offset = tip - pivot;
			if (rest.sqrMagnitude < MIN_SQUARE_LENGTH || Vector3.Angle(rest, offset) <= maxAngle)
				return tip;
			return pivot + Vector3.RotateTowards(rest.normalized, offset.normalized, maxAngle * Mathf.Deg2Rad, 0f) * offset.magnitude;
		}
	}
}
