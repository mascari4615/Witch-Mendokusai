using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 촉수 몬스터의 뻗기 조종. 플레이어가 가까워지면 달린 MonsterReachChain 들이 플레이어 쪽으로 뻗고, 멀어지면 쉬는 자세로 돌아감
	/// - 목표는 플레이어 위치에서 aimHeight 만큼 위 (가슴 높이). 이 컴포넌트가 목표 트랜스폼을 만들어 뻗기 컴포넌트들에 건넴
	/// - 뻗는 정도는 거리로 정함 (ReachWeightMath) 뒤 blendSeconds 에 걸쳐 따라감. 플레이어가 없으면 0
	/// - 같은 몬스터 아래 (MonsterObject 의 자식) 에 있어야 플레이어를 앎. 계산은 ReachWeightMath
	/// </summary>
	// 뻗기 컴포넌트 (실행 순서 100) 가 쓰기 전에 목표와 정도를 갱신
	[DefaultExecutionOrder(90)]
	public sealed class MonsterReachTargeter : MonoBehaviour
	{
		[SerializeField, Tooltip("플레이어를 향해 뻗을 촉수들")] private MonsterReachChain[] chains;
		[SerializeField, Min(0.01f), Tooltip("플레이어가 이 거리 안으로 들어오면 뻗기 시작 (미터)")] private float startDistance = 6f;
		[SerializeField, Min(0.01f), Tooltip("플레이어가 이 거리 안이면 끝까지 뻗음 (미터). 시작 거리보다 작아야 함")] private float fullDistance = 2.5f;
		[SerializeField, Min(0f), Tooltip("플레이어 위치에서 위로 얼마를 겨눌지 (미터)")] private float aimHeight = 0.8f;
		[SerializeField, Min(0.01f), Tooltip("뻗는 정도가 0 에서 1 까지 가는 데 걸리는 시간 (초)")] private float blendSeconds = 0.35f;

		[SerializeField, Range(0f, 0.9f), Tooltip("촉수마다 뻗기 시작을 엇갈리는 비율. 0 이면 모두 동시")] private float staggerSpread = 0.4f;
		[SerializeField, Min(0f), Tooltip("촉수마다 겨냥점이 좌우로 흔들리는 폭 (미터). 0 이면 모두 같은 점")] private float wobbleMeters = 0.35f;
		[SerializeField, Min(0.01f), Tooltip("겨냥점이 한 번 흔들리는 데 걸리는 시간 (초)")] private float wobbleSeconds = 1.6f;

		private MonsterObject owner;
		private Transform[] goals;
		private float clock;
		private float weight;

		private void OnEnable()
		{
			owner = GetComponentInParent<MonsterObject>(true);
			if (owner == null || IsValid() == false)
			{
				enabled = false;
				throw new InvalidOperationException($"{name}: MonsterObject 아래에 붙고 촉수가 1개 이상 채워져 있어야 하며 시작 거리가 끝 거리보다 커야 함");
			}
			if (goals == null)
			{
				goals = new Transform[chains.Length];
				for (int i = 0; i < goals.Length; i++)
				{
					goals[i] = new GameObject("ReachGoal" + i).transform;
					goals[i].SetParent(transform, false);
				}
			}
			weight = 0f;
			for (int i = 0; i < chains.Length; i++)
			{
				chains[i].ReachTarget = goals[i];
				chains[i].Weight = 0f;
			}
		}

		private void OnDestroy()
		{
			if (goals == null)
				return;
			foreach (Transform goal in goals)
			{
				if (goal != null)
					Destroy(goal.gameObject);
			}
		}

		private void LateUpdate() => Step(Time.deltaTime);

		/// <summary> 플레이어와의 거리로 목표 정도를 구해 deltaTime 만큼 따라가고 촉수들에 씀 </summary>
		public void Step(float deltaTime)
		{
			Transform player = owner.PlayerTransform;
			clock += deltaTime;
			float targetWeight = 0f;
			if (player != null)
			{
				Vector3 aim = player.position + Vector3.up * aimHeight;
				Vector3 side = Vector3.Cross(Vector3.up, aim - transform.position).normalized;
				for (int i = 0; i < goals.Length; i++)
				{
					// 촉수마다 위상을 달리해 한 점으로 모이지 않고 어긋나게 흔들림
					float phase = clock * Mathf.PI * 2f / wobbleSeconds + i * Mathf.PI * 2f / goals.Length;
					goals[i].position = aim + side * (Mathf.Sin(phase) * wobbleMeters);
				}
				targetWeight = ReachWeightMath.Weight(Vector3.Distance(transform.position, aim), startDistance, fullDistance);
			}
			weight = Mathf.MoveTowards(weight, targetWeight, deltaTime / blendSeconds);
			for (int i = 0; i < chains.Length; i++)
				chains[i].Weight = ReachWeightMath.Staggered(weight, i, chains.Length, staggerSpread);
		}

		private bool IsValid()
		{
			if (chains == null || chains.Length == 0 || startDistance <= fullDistance)
				return false;
			foreach (MonsterReachChain chain in chains)
			{
				if (chain == null)
					return false;
			}
			return true;
		}
	}
}
