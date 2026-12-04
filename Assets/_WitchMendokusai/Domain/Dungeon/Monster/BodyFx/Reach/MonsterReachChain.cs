using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 촉수와 긴 팔이 목표를 향해 뻗음 (몬스터 공격 예고, 잡기). 계산은 FabrikMath, 이 컴포넌트는 마디 회전 쓰기만 함
	/// - 마디는 앞 마디의 자식으로 중첩된 뼈 사슬이어야 함 (루트부터 끝). 위치는 건드리지 않고 회전만 돌려 길이가 늘 같음
	/// - 목표 (reachTarget) 가 없거나 weight 가 0 이면 애니메이션 자세 그대로. 있으면 weight 만큼 끝이 목표 쪽으로 감
	/// - 애니메이션이 먼저 쓴 뒤 LateUpdate 에서 덮음. 뼈를 안 돌리는 모델이면 쉴 자세가 곧 기준
	/// </summary>
	// 애니메이션과 다른 몸 컴포넌트가 자세를 쓴 뒤에 목표를 향해 덮음
	[DefaultExecutionOrder(100)]
	public sealed class MonsterReachChain : MonoBehaviour
	{
		[SerializeField, Tooltip("루트부터 끝 순서의 뼈. 각 뼈는 앞 뼈의 자식. 2개 이상")] private Transform[] joints;
		[SerializeField, Tooltip("끝이 닿으려는 곳. 비우면 뻗지 않음")] private Transform reachTarget;
		[SerializeField, Range(0f, 1f), Tooltip("뻗는 정도. 0 이면 애니메이션 자세 그대로, 1 이면 끝이 목표에 닿음")] private float weight = 1f;
		[SerializeField, Min(1), Tooltip("한 프레임에 앞뒤로 훑는 횟수")] private int iterations = 10;
		[SerializeField, Min(0.0001f), Tooltip("끝이 목표에서 이만큼 안이면 멈춤 (미터)")] private float tolerance = 0.001f;

		private Vector3[] positions;
		private float[] lengths;

		public float Weight
		{
			get => weight;
			set => weight = Mathf.Clamp01(value);
		}

		public Transform ReachTarget
		{
			get => reachTarget;
			set => reachTarget = value;
		}

		private void OnEnable() => Initialize();

		/// <summary> 뼈를 확인하고 버퍼를 준비함. 켜질 때 불림 (EditMode 시험은 OnEnable 이 안 불려 직접 부름) </summary>
		public void Initialize()
		{
			if (IsValid() == false)
			{
				enabled = false;
				throw new InvalidOperationException($"{name}: 뼈가 2개 이상이고 모두 채워져 있어야 함");
			}
			positions = new Vector3[joints.Length];
			lengths = new float[joints.Length - 1];
		}

		private void LateUpdate() => Reach();

		/// <summary> 현재 자세에서 끝을 목표 쪽으로 뻗도록 마디를 돌림 </summary>
		public void Reach()
		{
			if (reachTarget == null || weight <= 0f)
				return;
			for (int i = 0; i < joints.Length; i++)
				positions[i] = joints[i].position;
			for (int i = 0; i < lengths.Length; i++)
				lengths[i] = Vector3.Distance(positions[i], positions[i + 1]);
			Vector3 tip = positions[positions.Length - 1];
			Vector3 target = Vector3.Lerp(tip, reachTarget.position, weight);
			FabrikMath.Solve(positions, lengths, target, iterations, tolerance);
			// 위에서부터 돌림. 앞 마디가 돌면 뒤 마디 위치가 따라 움직여, 현재 방향에서 푼 방향으로의 차이만큼 더 돌리면 됨
			for (int i = 0; i < lengths.Length; i++)
			{
				Vector3 current = joints[i + 1].position - joints[i].position;
				Vector3 solved = positions[i + 1] - positions[i];
				if (current.sqrMagnitude > 0f && solved.sqrMagnitude > 0f)
					joints[i].rotation = Quaternion.FromToRotation(current, solved) * joints[i].rotation;
			}
		}

		private bool IsValid()
		{
			if (joints == null || joints.Length < 2)
				return false;
			foreach (Transform joint in joints)
			{
				if (joint == null)
					return false;
			}
			return true;
		}
	}
}
