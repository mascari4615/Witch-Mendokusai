using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 피격 방향 기울기의 순수 수학. 맞으면 몸 윗부분이 맞은 방향 쪽으로 밀려 기울었다가 스프링으로 돌아옴
	/// - 상태는 평면 (x, z) 기울기 벡터와 속도. 크기 1 이 최대 기울기
	/// - 회전은 발 (몸 피벗) 을 축으로 한 월드 기울기. 적용은 MonsterMeshBody 와 HitLeanBody 몫
	/// </summary>
	public struct HitLeanState
	{
		// 한 걸음이 이보다 길면 잘라 여러 번 나눠 적분 (스프링 폭주 막이, 조정값 아님)
		private const float MAX_SUBSTEP_SECONDS = 1f / 120f;
		// 방향 길이의 제곱이 이보다 작으면 방향 없음 (조정값 아님)
		private const float MIN_SQUARE_LENGTH = 0.000001f;

		public Vector2 lean;
		public Vector2 velocity;

		/// <summary> 맞아서 밀린 방향 (월드, y 는 무시) 으로 기울기 속도를 더함. 방향이 없으면 무시 </summary>
		public void Impulse(Vector3 pushDirection, float strength)
		{
			Vector2 flat = new Vector2(pushDirection.x, pushDirection.z);
			if (flat.sqrMagnitude < MIN_SQUARE_LENGTH)
				return;
			velocity += flat.normalized * strength;
		}

		/// <summary> deltaTime 만큼 스프링 진행. stiffness 는 되돌아오는 세기 (1/s²), damping 은 감쇠 (1/s) </summary>
		public void Step(float deltaTime, float stiffness, float damping)
		{
			float remaining = deltaTime;
			while (remaining > 0f)
			{
				float slice = Mathf.Min(remaining, MAX_SUBSTEP_SECONDS);
				velocity += (-lean * stiffness - velocity * damping) * slice;
				lean += velocity * slice;
				remaining -= slice;
			}
		}

		/// <summary> 몸에 곱할 월드 기울기 회전. 기울기 크기 1 이면 maxDegrees, 그 이상은 maxDegrees 로 막음 </summary>
		public Quaternion Rotation(float maxDegrees)
		{
			float magnitude = lean.magnitude;
			if (magnitude * magnitude < MIN_SQUARE_LENGTH)
				return Quaternion.identity;
			Vector3 leanDirection = new Vector3(lean.x, 0f, lean.y) / magnitude;
			Vector3 axis = Vector3.Cross(Vector3.up, leanDirection);
			return Quaternion.AngleAxis(Mathf.Min(magnitude, 1f) * maxDegrees, axis);
		}
	}
}
