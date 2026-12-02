using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 전투 중 판정의 수치. CameraManager 의 인스펙터에서 고침 </summary>
	[Serializable]
	public sealed class CombatViewRules
	{
		[field: SerializeField, Min(0f), Tooltip("전투 행동 (공격, 스킬, 피격, 처치) 뒤 이 시간 (초) 동안 전투로 봄. 행동이 이어지면 계속 갱신")]
		public float HoldSeconds { get; private set; } = 3f;

		public CombatViewRules()
		{
		}

		public CombatViewRules(float holdSeconds)
		{
			HoldSeconds = holdSeconds;
		}
	}

	/// <summary>
	/// 전투 중 판정. 몬스터가 가까이 있다고 켜지지 않고, 플레이어가 전투 행동 (공격, 스킬 사용, 피격, 처치) 을 했을 때만 켜짐
	/// - 켜짐: 마지막 전투 행동 뒤 HoldSeconds 안
	/// - 꺼짐: 전투 행동 없이 HoldSeconds 가 지남
	/// 시간은 부르는 쪽이 넘김 (CameraManager 가 매 프레임 Tick, 행동이 있을 때 NotifyAction)
	/// </summary>
	public sealed class CombatViewState
	{
		private readonly CombatViewRules rules;
		private float lastActionTime = float.NegativeInfinity;

		public CombatViewState(CombatViewRules rules)
		{
			this.rules = rules;
		}

		public bool IsActive { get; private set; }

		/// <summary> 켜지거나 꺼진 직후 한 번. 인자는 새 상태 </summary>
		public event Action<bool> Changed = delegate { };

		/// <summary> 전투 행동이 있었음. 다음 Tick 에서 바로 켜짐 </summary>
		public void NotifyAction(float time)
		{
			lastActionTime = time;
		}

		/// <summary> allowed 가 거짓이면 (터치 모드, 플레이어 없음) 끄고 행동 기억도 지움 </summary>
		public void Tick(float time, bool allowed)
		{
			if (allowed == false)
			{
				lastActionTime = float.NegativeInfinity;
				Set(false);
				return;
			}

			Set(Evaluate(time - lastActionTime, rules.HoldSeconds));
		}

		/// <summary> 순수 판정 (시험용). secondsSinceAction 은 마지막 전투 행동 뒤 경과 (없으면 PositiveInfinity) </summary>
		public static bool Evaluate(float secondsSinceAction, float holdSeconds) => secondsSinceAction <= holdSeconds;

		private void Set(bool active)
		{
			if (IsActive == active)
				return;
			IsActive = active;
			Changed(active);
		}
	}
}
