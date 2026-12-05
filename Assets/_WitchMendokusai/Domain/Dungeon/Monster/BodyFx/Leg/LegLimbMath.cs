using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 두 마디 다리 (엉덩이, 무릎, 발) 의 순수 수학. 엉덩이와 발이 정해지면 무릎 위치를 구함
	/// - 두 마디 길이가 늘 일정하고, 무릎은 bendDirection (보통 위) 쪽으로 굽음
	/// - 발이 닿지 못할 만큼 멀면 다리를 쭉 펴고, 너무 가까우면 접을 수 있는 만큼만 접음
	/// - 트랜스폼 쓰기는 LegLimbVisual 몫
	/// </summary>
	public static class LegLimbMath
	{
		// 이보다 가까우면 엉덩이와 발이 같은 자리로 봄 (NaN 막이, 조정값 아님)
		private static readonly float MIN_DISTANCE = 0.0001f;
		// 접힘 한계에서 높이가 0 이 되어 방향이 풀리는 것을 막는 여유 (조정값 아님)
		private static readonly float FOLD_MARGIN = 0.0001f;
		// 굽는 방향이 다리 축과 거의 나란할 때 (제곱 길이 기준, 조정값 아님)
		private static readonly float MIN_SQUARE_LENGTH = 0.000001f;

		/// <summary> 무릎 위치. upperLength 는 엉덩이에서 무릎, lowerLength 는 무릎에서 발 </summary>
		public static Vector3 Knee(Vector3 hip, Vector3 foot, float upperLength, float lowerLength, Vector3 bendDirection)
		{
			Vector3 toFoot = foot - hip;
			float distance = toFoot.magnitude;
			if (distance < MIN_DISTANCE)
				return hip + (bendDirection.sqrMagnitude < MIN_SQUARE_LENGTH ? Vector3.up : bendDirection.normalized) * upperLength;

			float reach = upperLength + lowerLength;
			if (distance >= reach)
				return hip + toFoot * (upperLength / reach);

			Vector3 axis = toFoot / distance;
			float solveDistance = Mathf.Max(distance, Mathf.Abs(upperLength - lowerLength) + FOLD_MARGIN);
			float along = (solveDistance * solveDistance + upperLength * upperLength - lowerLength * lowerLength) / (2f * solveDistance);
			float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
			return hip + axis * along + BendAxis(axis, bendDirection) * height;
		}

		/// <summary>
		/// 무릎이 엉덩이와 발을 잇는 선에서 distance 의 minBowRatio 배보다 덜 벗어났으면 그만큼 벗어나게 밂. 다리가 거의 펴져도 관이 휘어 보이게 (마디 길이는 보존 안 함, 그리는 관 전용)
		/// </summary>
		public static Vector3 EnsureBow(Vector3 hip, Vector3 foot, Vector3 knee, Vector3 bendDirection, float minBowRatio)
		{
			Vector3 toFoot = foot - hip;
			float distance = toFoot.magnitude;
			if (distance < MIN_DISTANCE || minBowRatio <= 0f)
				return knee;
			Vector3 axis = toFoot / distance;
			Vector3 middle = (hip + foot) * 0.5f;
			Vector3 offset = knee - middle;
			Vector3 bow = offset - axis * Vector3.Dot(offset, axis);
			float wanted = distance * minBowRatio;
			if (bow.magnitude >= wanted)
				return knee;
			Vector3 direction = bow.sqrMagnitude < MIN_SQUARE_LENGTH ? BendAxis(axis, bendDirection) : bow.normalized;
			return middle + axis * Vector3.Dot(offset, axis) + direction * wanted;
		}

		/// <summary>
		/// 위에서 내려다봐도 굽어 보이는 무릎 방향: 위 성분 (up) 에 다리 축에 수직인 수평 방향 (side) 을 더함.
		/// 수평 방향은 forward (월드 앞쪽, 카메라에서 먼 쪽. 카메라 방향과 겹치면 위 굽힘과 상쇄되어 일자로 보임) 쪽으로 고르고, 수직이 forward 와 거의 직각이면 몸 바깥쪽 (outward) 으로 고름
		/// </summary>
		public static Vector3 VisibleBend(Vector3 hip, Vector3 foot, Vector3 forward, Vector3 outward, float upWeight, float sideWeight)
		{
			Vector3 flatAxis = Vector3.ProjectOnPlane(foot - hip, Vector3.up);
			Vector3 side = Vector3.Cross(Vector3.up, flatAxis);
			if (side.sqrMagnitude < MIN_SQUARE_LENGTH)
				return Vector3.up * upWeight;
			side.Normalize();
			float towardForward = Vector3.Dot(side, forward);
			float sign = Mathf.Abs(towardForward) > SIDE_PICK_THRESHOLD ? Mathf.Sign(towardForward) : (Vector3.Dot(side, outward) >= 0f ? 1f : -1f);
			return Vector3.up * upWeight + side * (sign * sideWeight);
		}

		// 수직 방향이 앞쪽과 이 정도보다 덜 나란하면 앞쪽 대신 바깥쪽으로 고름 (조정값 아님, 부호가 떨리지 않게 하는 문턱)
		private static readonly float SIDE_PICK_THRESHOLD = 0.2f;

		// 다리 축에 수직인 굽는 방향 (단위). 굽는 방향이 축과 나란하면 아무 수직 방향
		private static Vector3 BendAxis(Vector3 axis, Vector3 bendDirection)
		{
			Vector3 perpendicular = bendDirection - axis * Vector3.Dot(bendDirection, axis);
			if (perpendicular.sqrMagnitude < MIN_SQUARE_LENGTH)
				perpendicular = Vector3.Cross(axis, Vector3.right);
			if (perpendicular.sqrMagnitude < MIN_SQUARE_LENGTH)
				perpendicular = Vector3.Cross(axis, Vector3.forward);
			return perpendicular.normalized;
		}
	}
}
