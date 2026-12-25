using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 눈에 보이는 몸을 감싼 타원체. 플레이어의 조준과 탄이 몸끼리 미는 충돌체 (지름 1m 안팎) 대신 보이는 몸으로 맞았는지 잼
	/// </summary>
	public readonly struct BodyShape
	{
		public readonly Vector3 Center;
		public readonly Vector3 HalfSize;

		public BodyShape(Vector3 center, Vector3 halfSize)
		{
			Center = center;
			HalfSize = halfSize;
		}

		/// <summary> 반지름 radius 인 탄이 from 에서 to 로 가는 동안 몸에 닿는지 </summary>
		public bool IsTouched(Vector3 from, Vector3 to, float radius)
		{
			Vector3 start = ToUnit(from - Center, radius);
			Vector3 step = ToUnit(to - from, radius);
			float lengthSquared = step.sqrMagnitude;
			float nearest = lengthSquared <= Vector3.kEpsilon ? 0f : Mathf.Clamp01(-Vector3.Dot(start, step) / lengthSquared);
			return (start + step * nearest).sqrMagnitude <= 1f;
		}

		/// <summary> 레이 (단위 방향) 가 몸에 닿는지. entry 는 닿기 시작하는 거리, point 는 레이 위에서 몸 가운데와 가장 가까운 점 </summary>
		public bool Raycast(Vector3 origin, Vector3 direction, float margin, out float entry, out Vector3 point)
		{
			entry = 0f;
			point = Center;
			Vector3 start = ToUnit(origin - Center, margin);
			Vector3 step = ToUnit(direction, margin);
			float stepSquared = step.sqrMagnitude;
			float approach = Vector3.Dot(start, step);
			float inside = approach * approach - stepSquared * (start.sqrMagnitude - 1f);
			if (stepSquared <= Vector3.kEpsilon || inside < 0f || approach >= 0f)
				return false;
			entry = Mathf.Max(0f, (-approach - Mathf.Sqrt(inside)) / stepSquared);
			point = origin + direction * (-approach / stepSquared);
			return true;
		}

		private Vector3 ToUnit(Vector3 offset, float margin)
			=> new(offset.x / (HalfSize.x + margin), offset.y / (HalfSize.y + margin), offset.z / (HalfSize.z + margin));
	}
}
