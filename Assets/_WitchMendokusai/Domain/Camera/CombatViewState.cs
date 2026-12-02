using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 전투 중 판정의 수치. CameraManager 의 인스펙터에서 고침 </summary>
	[Serializable]
	public sealed class CombatViewRules
	{
		[field: SerializeField, Min(0f), Tooltip("이 반경 (m) 안에 살아 있는 몬스터가 있으면 전투 진입")]
		public float EngageRadius { get; private set; } = 12f;

		[field: SerializeField, Min(0f), Tooltip("전투 이탈 반경 (m). 진입 반경보다 커야 경계에서 깜빡이지 않음. 작게 적으면 진입 반경으로 봄")]
		public float ExitRadius { get; private set; } = 16f;

		[field: SerializeField, Min(0f), Tooltip("피격이나 가격 뒤 전투로 보는 시간 (초)")]
		public float HoldSeconds { get; private set; } = 3f;

		[field: SerializeField, Min(0.01f), Tooltip("몬스터 거리를 다시 재는 간격 (초). 몬스터 수만큼 위치를 읽으니 매 프레임 안 함")]
		public float PollSeconds { get; private set; } = 0.1f;

		public CombatViewRules()
		{
		}

		public CombatViewRules(float engageRadius, float exitRadius, float holdSeconds, float pollSeconds)
		{
			EngageRadius = engageRadius;
			ExitRadius = exitRadius;
			HoldSeconds = holdSeconds;
			PollSeconds = pollSeconds;
		}

		public float EffectiveExitRadius => Mathf.Max(ExitRadius, EngageRadius);
	}

	/// <summary>
	/// 전투 중 판정. 던전 여부와 무관하게 "싸우는 상황" 에만 켜짐 (몬스터는 보스, 정예, 일반 모두 셈)
	/// - 진입: (a) 플레이어 반경 EngageRadius 안에 살아 있는 몬스터, (b) 최근 HoldSeconds 안의 피격이나 가격
	/// - 이탈: (a) (b) 둘 다 풀리고 ExitRadius 밖이며 유지 시간이 지난 뒤
	/// - 몬스터 거리는 PollSeconds 간격으로 재고, 물리 질의 없이 몬스터 목록의 위치를 거리 제곱으로 비교
	/// 위치와 시간은 부르는 쪽이 넘김 (CameraManager 가 매 프레임 Tick)
	/// </summary>
	public sealed class CombatViewState
	{
		private readonly CombatViewRules rules;
		private float lastHitTime = float.NegativeInfinity;
		private float nextPollTime;

		public CombatViewState(CombatViewRules rules)
		{
			this.rules = rules;
		}

		public bool IsActive { get; private set; }

		/// <summary> 켜지거나 꺼진 직후 한 번. 인자는 새 상태 </summary>
		public event Action<bool> Changed = delegate { };

		/// <summary> 피격이나 가격이 있었음. 다음 Tick 에서 바로 다시 판정 </summary>
		public void NotifyHit(float time)
		{
			lastHitTime = time;
			nextPollTime = 0f;
		}

		/// <summary>
		/// allowed 가 거짓이면 (터치 모드, 플레이어 없음) 끄고 피격 기억도 지움.
		/// monsters 는 살아 있는 몬스터 목록 (ObjectBufferManager 의 Monster)
		/// </summary>
		public void Tick(float time, bool allowed, Vector3 origin, List<GameObject> monsters, Func<GameObject, bool> countsAsThreat = null)
		{
			if (allowed == false)
			{
				lastHitTime = float.NegativeInfinity;
				nextPollTime = 0f;
				Set(false);
				return;
			}

			if (time < nextPollTime)
				return;
			nextPollTime = time + rules.PollSeconds;

			float nearestSqrDistance = NearestSqrDistance(origin, monsters, countsAsThreat);
			Set(Evaluate(IsActive, nearestSqrDistance, time - lastHitTime, rules.EngageRadius, rules.EffectiveExitRadius, rules.HoldSeconds));
		}

		/// <summary>
		/// 순수 판정 (시험용). nearestSqrDistance 는 가장 가까운 몬스터까지 거리 제곱 (없으면 PositiveInfinity),
		/// secondsSinceHit 은 마지막 피격이나 가격 뒤 경과 (없으면 PositiveInfinity)
		/// </summary>
		public static bool Evaluate(bool wasActive, float nearestSqrDistance, float secondsSinceHit, float engageRadius, float exitRadius, float holdSeconds)
		{
			bool recentlyHit = secondsSinceHit <= holdSeconds;
			float radius = wasActive ? exitRadius : engageRadius;
			bool monsterNear = nearestSqrDistance <= radius * radius;
			return monsterNear || recentlyHit;
		}

		// countsAsThreat 는 가장 가까운 후보를 갈아치울 때만 물음. 없으면 전부 셈
		public static float NearestSqrDistance(Vector3 origin, List<GameObject> monsters, Func<GameObject, bool> countsAsThreat = null)
		{
			float nearest = float.PositiveInfinity;
			for (int i = 0; i < monsters.Count; i++)
			{
				float sqrDistance = (monsters[i].transform.position - origin).sqrMagnitude;
				if (sqrDistance < nearest && (countsAsThreat == null || countsAsThreat(monsters[i])))
					nearest = sqrDistance;
			}
			return nearest;
		}

		private void Set(bool active)
		{
			if (IsActive == active)
				return;
			IsActive = active;
			Changed(active);
		}
	}
}
