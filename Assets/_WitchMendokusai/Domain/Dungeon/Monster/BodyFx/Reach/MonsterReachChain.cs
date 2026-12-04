using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 촉수와 긴 팔이 목표를 향해 뻗음 (몬스터 공격 예고, 잡기). 계산은 FabrikMath, 이 컴포넌트는 마디 회전 쓰기만 함
	/// - 마디는 앞 마디의 자식으로 중첩된 뼈 사슬이어야 함 (루트부터 끝). 위치는 건드리지 않고 회전만 돌려 길이가 늘 같음
	/// - 목표 (reachTarget) 가 없거나 weight 가 0 이면 애니메이션 자세 그대로. 있으면 weight 만큼 끝이 목표 쪽으로 감
	/// - 매 프레임 쉬는 자세 (처음 자세) + 느린 흔들림으로 되돌린 뒤 그 위에 뻗기를 덮음 (LateUpdate). 흔들림은 TentacleMotionMath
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

		[SerializeField, Min(0f), Tooltip("쉴 때 마디 하나가 흔들리는 최대 폭 (도). 뿌리 쪽은 거의 안 흔들리고 끝 마디가 이 값. 마디가 쌓여 끝은 합친 만큼 휨. 0 이면 안 흔들림")] private float idleSwayDegrees = 4f;
		[SerializeField, Min(0.1f), Tooltip("흔들림 한 바퀴 시간 (초)")] private float idleSwaySeconds = 2.4f;
		[SerializeField, Min(0f), Tooltip("마디마다 흔들림이 늦어지는 위상 (라디안). 클수록 파동이 촘촘함")] private float idlePhasePerJoint = 0.55f;

		private Vector3[] positions;
		private float[] lengths;
		private Quaternion[] restRotations;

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
			// 처음 한 번만 담음. 다시 켜질 때 흔들림과 뻗기가 섞인 자세를 쉬는 자세로 오해하지 않게
			if (restRotations == null || restRotations.Length != joints.Length)
			{
				restRotations = new Quaternion[joints.Length];
				for (int i = 0; i < joints.Length; i++)
					restRotations[i] = joints[i].localRotation;
			}
		}

		private void LateUpdate()
		{
			Pose(Time.time);
			Reach();
		}

		/// <summary> 마디를 쉬는 자세 + 흔들림으로 되돌려 놓음. 뻗기는 이 위에 덮음. 매 프레임 Reach 앞에 부름 </summary>
		public void Pose(float time)
		{
			for (int i = 0; i < joints.Length; i++)
			{
				float swayX = TentacleMotionMath.IdleSway(time, i, joints.Length, 0, idleSwayDegrees, idleSwaySeconds, idlePhasePerJoint);
				float swayZ = TentacleMotionMath.IdleSway(time, i, joints.Length, 1, idleSwayDegrees, idleSwaySeconds, idlePhasePerJoint);
				joints[i].localRotation = restRotations[i] * Quaternion.Euler(swayX, 0f, swayZ);
			}
		}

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
