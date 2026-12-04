using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 마디 사슬 몸통 (지네, 뱀) 의 순수 수학. 머리가 끌고 뒷마디가 앞마디를 따라오는 방식 (follow-the-leader)
	/// - 모든 마디는 앞마디와 늘 정해진 거리 (spacings, 마디 크기에 맞춰 달라질 수 있음). 늘어나거나 겹치지 않음
	/// - 꼬리 쪽 방향은 앞 구간 방향에서 최대 꺾임각 (maxBendDegrees) 까지만 꺾임. 몸이 접히지 않고 곡선을 그림
	/// - 엔진 객체 없이 위치 배열만 받음. 트랜스폼에 쓰는 일은 MonsterChainBody 몫
	/// </summary>
	public static class ChainFollowMath
	{
		// 0 나누기와 NaN 막이 (길이의 제곱 기준). 조정값이 아님
		private const float MIN_SQUARE_LENGTH = 0.00000001f;

		/// <summary> 머리 (0번) 는 그대로 두고 나머지 마디를 앞마디 거리에 맞춰 끌어옴. spacings[i] 는 i-1번과 i번 사이 거리 (0번 칸은 안 씀) </summary>
		public static void Follow(Vector3[] positions, float[] spacings, float maxBendDegrees)
		{
			float maxBendRadians = maxBendDegrees * Mathf.Deg2Rad;
			for (int i = 1; i < positions.Length; i++)
			{
				Vector3 currentTailward = positions[i] - positions[i - 1];
				Vector3 previousTailward = i >= 2 ? positions[i - 1] - positions[i - 2] : Vector3.back;
				Vector3 previousDirection = Direction(previousTailward, Vector3.back);
				Vector3 direction = Direction(currentTailward, previousDirection);
				// 머리 바로 뒤 마디는 비교할 앞 구간이 없어 꺾임 제한이 없음
				if (i >= 2)
					direction = Vector3.RotateTowards(previousDirection, direction, maxBendRadians, 0f);
				positions[i] = positions[i - 1] + direction * spacings[i];
			}
		}

		/// <summary> 나올 때나 풀에서 다시 쓸 때. 머리 뒤로 마디를 한 줄로 펴 놓음 (tailward 는 꼬리 쪽 방향) </summary>
		public static void Lay(Vector3[] positions, Vector3 headPosition, Vector3 tailward, float[] spacings)
		{
			Vector3 direction = Direction(tailward, Vector3.back);
			positions[0] = headPosition;
			for (int i = 1; i < positions.Length; i++)
				positions[i] = positions[i - 1] + direction * spacings[i];
		}

		private static Vector3 Direction(Vector3 vector, Vector3 fallback)
			=> vector.sqrMagnitude < MIN_SQUARE_LENGTH ? fallback : vector.normalized;
	}
}
