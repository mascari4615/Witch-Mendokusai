using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// FABRIK (앞뒤로 훑어 끝을 목표에 맞추는 역운동학) 의 순수 수학. 촉수와 긴 팔이 목표를 향해 뻗을 때 쓰임
	/// - 뿌리 (0번) 는 고정, 마디 길이는 늘 유지. 닿지 못하는 목표는 곧게 뻗어 그쪽을 가리킴
	/// - 위치 배열만 받음. 트랜스폼에 쓰는 일은 MonsterReachChain 몫
	/// </summary>
	public static class FabrikMath
	{
		// 0 나누기와 NaN 막이 (길이의 제곱 기준). 조정값이 아님
		private const float MIN_SQUARE_LENGTH = 0.00000001f;

		/// <summary> joints 를 제자리에서 풂. lengths[i] 는 i번과 i+1번 사이 길이. 풀고 끝이 목표에서 남은 거리를 돌려줌 </summary>
		public static float Solve(Vector3[] joints, float[] lengths, Vector3 target, int maxIterations, float tolerance)
		{
			int last = joints.Length - 1;
			Vector3 root = joints[0];
			float reach = 0f;
			for (int i = 0; i < last; i++)
				reach += lengths[i];

			if ((target - root).sqrMagnitude >= reach * reach)
			{
				Stretch(joints, lengths, target);
				return Vector3.Distance(joints[last], target);
			}

			for (int iteration = 0; iteration < maxIterations; iteration++)
			{
				if (Vector3.Distance(joints[last], target) <= tolerance)
					break;
				joints[last] = target;
				for (int i = last - 1; i >= 0; i--)
					joints[i] = joints[i + 1] + Direction(joints[i] - joints[i + 1], Vector3.up) * lengths[i];
				joints[0] = root;
				for (int i = 1; i <= last; i++)
					joints[i] = joints[i - 1] + Direction(joints[i] - joints[i - 1], Vector3.up) * lengths[i - 1];
			}
			return Vector3.Distance(joints[last], target);
		}

		private static void Stretch(Vector3[] joints, float[] lengths, Vector3 target)
		{
			Vector3 direction = Direction(target - joints[0], Vector3.forward);
			for (int i = 1; i < joints.Length; i++)
				joints[i] = joints[i - 1] + direction * lengths[i - 1];
		}

		private static Vector3 Direction(Vector3 vector, Vector3 fallback)
			=> vector.sqrMagnitude < MIN_SQUARE_LENGTH ? fallback : vector.normalized;
	}
}
