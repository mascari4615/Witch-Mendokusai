using System;
using System.Collections.Generic;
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

		[field: SerializeField, Min(0f), Tooltip("정예가 아닌 일반으로 나올 상대 가중치. 정예 층 가중치와 비교됨. 임시값 (AI)")] public float RegularWeight { get; private set; } = 84f;
		[field: SerializeField, Tooltip("정예 층 목록. 비우면 정예 없음. 잡몹과 미니만 정예가 되고 보스급은 안 됨")] public List<EliteTier> EliteTiers { get; private set; } = new();

		[field: SerializeField, Min(0f), Tooltip("보스 슬롯 시각 (경과 초). 비우면 슬롯 없음. 슬롯이 있으면 보스급은 크레딧으로 안 사고 슬롯 시각에 내보냄. 임시값 (AI)")] public List<float> BossSlotSeconds { get; private set; } = new();

		public BudgetSettings ToSettings() => new BudgetSettings(IncomePerSecond, IncomeGrowthPerMinute, CreditCap, StartCredits);
	}
}
