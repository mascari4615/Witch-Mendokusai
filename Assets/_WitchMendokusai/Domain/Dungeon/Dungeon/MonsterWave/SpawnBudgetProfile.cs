using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 예산 방식 던전의 수입과 상한. 숫자는 임시값 (AI), 판정은 사용자
	[Serializable]
	public class SpawnBudgetProfile
	{
		[field: SerializeField, Min(0f), Tooltip("초당 기본 수입 (크레딧)")] public float IncomePerSecond { get; private set; } = 3f;
		[field: SerializeField, Min(0f), Tooltip("경과 1분마다 늘어나는 초당 수입")] public float IncomeGrowthPerMinute { get; private set; } = 1.5f;
		[field: SerializeField, Min(1f), Tooltip("쌓아 둘 수 있는 크레딧 상한. 로스터에서 가장 비싼 칸보다 커야 함")] public float CreditCap { get; private set; } = 200f;
		[field: SerializeField, Min(0f), Tooltip("시작 크레딧")] public float StartCredits { get; private set; } = 20f;
		[field: SerializeField, Min(1), Tooltip("한 번 살필 때 최대 몇 마리까지 사는지")] public int MaxSpawnsPerPoll { get; private set; } = 3;

		public BudgetSettings ToSettings() => new BudgetSettings(IncomePerSecond, IncomeGrowthPerMinute, CreditCap, StartCredits);
	}
}
