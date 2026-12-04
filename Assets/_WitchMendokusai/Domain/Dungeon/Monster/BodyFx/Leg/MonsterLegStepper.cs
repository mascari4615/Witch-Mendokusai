using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 다리 많은 3D 몸 (지네, 거미) 의 발 디딤. 몸이 움직이면 발은 땅에 붙어 있다가 멀어진 순서대로 한 걸음씩 옮김
	/// - 계산은 FootStepMath. 이 컴포넌트는 발 상태 (붙음, 걷는 중) 와 트랜스폼 쓰기만 함
	/// - 짝 다리 (0 과 1, 2 와 3 ...) 가 동시에 떠 있지 않게 해 몸이 늘 땅에 받쳐짐 (급한 발은 예외)
	/// - 붙은 발은 매 걸음 월드 위치를 다시 써서, 발 트랜스폼이 몸의 자식이어도 끌려가지 않음
	/// - 땅은 평면 (groundHeight 월드 y). 평지 던전이라 지형 레이캐스트는 넣지 않음
	/// - 걸음 시간은 몸이 빠를수록 줄어듦 (FootStepMath.StepSeconds). 너무 벌어진 발은 짝이 걷는 중이어도 걸음
	/// </summary>
	// 마디 사슬 (실행 순서 100) 이 마디를 옮긴 뒤에 쉴 자리를 읽도록 그 다음
	[DefaultExecutionOrder(110)]
	public sealed class MonsterLegStepper : MonoBehaviour
	{
		[Serializable]
		public struct Leg
		{
			[Tooltip("다리가 붙은 몸 쪽 트랜스폼. 쉴 자리 계산의 기준")] public Transform hip;
			[Tooltip("움직이는 발 트랜스폼")] public Transform foot;
			[Tooltip("hip 기준 쉴 자리 (로컬). y 는 무시하고 땅에 붙임")] public Vector3 restLocal;
			[Tooltip("다리 크기 배율. 걸음 거리가 이 배로 줄어 작은 다리가 닿지 못할 만큼 멀리 디디지 않음. 0 이면 1")] public float scale;

			public float EffectiveScale => scale > 0f ? scale : 1f;
		}

		[SerializeField, Tooltip("다리 목록. 짝 다리는 인접한 두 칸 (0-1, 2-3 ...)")] private Leg[] legs;
		[SerializeField, Min(0.01f), Tooltip("쉴 자리에서 이만큼 멀어지면 걸음을 뗌 (미터)")] private float stepDistance = 0.4f;
		[SerializeField, Min(0.01f), Tooltip("멈춰 있거나 느릴 때 한 걸음에 걸리는 시간 (초)")] private float stepSeconds = 0.18f;
		[SerializeField, Min(0.01f), Tooltip("빠르게 달릴 때 걸음이 줄어드는 하한 (초). 몸이 빠를수록 stepSeconds 에서 이 값까지 줄임")] private float minStepSeconds = 0.05f;
		[SerializeField, Min(1f), Tooltip("쉴 자리에서 걸음 거리의 이 배보다 멀어진 발은 짝이 걷는 중이어도 걸음 (몸이 발을 뒤에 흘리지 않게). 다리가 닿는 거리 안으로 정할 것")] private float urgentStepRatio = 1.5f;
		[SerializeField, Min(0f), Tooltip("걸음 도중 발이 들리는 높이 (미터)")] private float liftHeight = 0.15f;
		[SerializeField, Range(0f, 1f), Tooltip("이동 방향으로 앞서 디디는 비율 (stepDistance 기준)")] private float overshootRatio = 0.5f;
		[SerializeField, Tooltip("땅 높이 (월드 y)")] private float groundHeight;

		private Vector3[] planted;
		private Vector3[] stepFrom;
		private Vector3[] stepTo;
		private float[] stepProgress;
		private float[] stepDuration;
		private bool[] stepping;
		private Vector3 lastPosition;

		public int LegCount => legs.Length;
		public bool IsStepping(int legIndex) => stepping[legIndex];

		private void OnEnable() => Initialize();

		/// <summary> 다리를 확인하고 발을 쉴 자리에 놓음. 켜질 때 불림 (EditMode 시험은 OnEnable 이 안 불려 직접 부름) </summary>
		public void Initialize()
		{
			if (IsValid() == false)
			{
				enabled = false;
				throw new InvalidOperationException($"{name}: 다리가 1개 이상, 모든 hip 과 foot 이 채워져 있어야 함");
			}
			int count = legs.Length;
			planted = new Vector3[count];
			stepFrom = new Vector3[count];
			stepTo = new Vector3[count];
			stepProgress = new float[count];
			stepDuration = new float[count];
			stepping = new bool[count];
			Replant();
		}

		/// <summary> 모든 발을 쉴 자리에 다시 놓음. 순간이동 뒤에 부름 </summary>
		public void Replant()
		{
			for (int i = 0; i < legs.Length; i++)
			{
				stepping[i] = false;
				planted[i] = RestPosition(i);
				legs[i].foot.position = planted[i];
			}
			lastPosition = transform.position;
		}

		private void LateUpdate() => Step(Time.deltaTime);

		/// <summary> deltaTime 만큼 진행. 몸의 이동 방향은 지난 호출 뒤 이 트랜스폼이 움직인 방향 </summary>
		public void Step(float deltaTime)
		{
			Vector3 moved = transform.position - lastPosition;
			lastPosition = transform.position;
			float speed = deltaTime > 0f ? moved.magnitude / deltaTime : 0f;
			for (int i = 0; i < legs.Length; i++)
			{
				if (stepping[i])
					AdvanceStep(i, deltaTime);
				else
				{
					TryBeginStep(i, moved, speed);
					// 발이 몸의 자식이어도 땅에 붙은 발은 몸을 따라가지 않게 매번 제자리에 씀
					if (stepping[i] == false)
						legs[i].foot.position = planted[i];
				}
			}
		}

		private bool IsValid()
		{
			if (legs == null || legs.Length == 0)
				return false;
			foreach (Leg leg in legs)
			{
				if (leg.hip == null || leg.foot == null)
					return false;
			}
			return true;
		}

		// 짝 (0-1, 2-3 ...). 다리 수가 홀수면 마지막 다리는 짝이 없음
		private int PartnerOf(int legIndex)
		{
			int partner = legIndex ^ 1;
			return partner < legs.Length ? partner : -1;
		}

		private void TryBeginStep(int legIndex, Vector3 moved, float speed)
		{
			Vector3 rest = RestPosition(legIndex);
			if (FootStepMath.ShouldStep(planted[legIndex], rest, LegStepDistance(legIndex)) == false)
				return;
			int partner = PartnerOf(legIndex);
			bool urgent = FootStepMath.ShouldStep(planted[legIndex], rest, LegStepDistance(legIndex) * urgentStepRatio);
			if (partner >= 0 && stepping[partner] && urgent == false)
				return;
			stepDuration[legIndex] = FootStepMath.StepSeconds(LegStepDistance(legIndex), speed, minStepSeconds, stepSeconds);
			stepFrom[legIndex] = planted[legIndex];
			stepTo[legIndex] = FootStepMath.Target(rest, moved, LegStepDistance(legIndex), overshootRatio);
			stepProgress[legIndex] = 0f;
			stepping[legIndex] = true;
		}

		private void AdvanceStep(int legIndex, float deltaTime)
		{
			stepProgress[legIndex] = Mathf.Min(1f, stepProgress[legIndex] + deltaTime / stepDuration[legIndex]);
			legs[legIndex].foot.position = FootStepMath.Evaluate(stepFrom[legIndex], stepTo[legIndex], stepProgress[legIndex], liftHeight);
			if (stepProgress[legIndex] >= 1f)
			{
				stepping[legIndex] = false;
				planted[legIndex] = stepTo[legIndex];
			}
		}

		// 이 다리의 걸음 거리 (전체 걸음 거리 x 다리 크기 배율)
		private float LegStepDistance(int legIndex) => stepDistance * legs[legIndex].EffectiveScale;

		private Vector3 RestPosition(int legIndex)
		{
			Leg leg = legs[legIndex];
			Vector3 world = leg.hip.TransformPoint(leg.restLocal);
			world.y = groundHeight;
			return world;
		}
	}
}
