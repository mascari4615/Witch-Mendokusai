using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 예산 방식 던전의 정예 한 층. 뽑힌 몬스터에 체력과 크기와 색 (Profile) 을 입히고 특징을 더함
	// 숫자는 임시값 (AI), 층 이름과 특징 조합의 판정은 사용자
	[Serializable]
	public class EliteTier
	{
		[field: SerializeField] public string Name { get; private set; }
		[field: SerializeField, Min(1f), Tooltip("한 마리 값에 곱함. 높은 층일수록 비쌈")] public float CostMultiplier { get; private set; } = 3f;
		[field: SerializeField, Min(0), Tooltip("던전 경과 분. 이 분이 지나야 후보에 오름")] public int MinMinute { get; private set; }
		[field: SerializeField, Min(0f), Tooltip("정예 층끼리와 일반 (SpawnBudgetProfile.RegularWeight) 사이의 상대 가중치")] public float Weight { get; private set; } = 1f;
		[field: SerializeField, Tooltip("체력, 크기, 색, 경험치 등. 시간표 사건표의 정예와 같은 모양")] public EliteProfile Profile { get; private set; } = new();
		[field: SerializeField, Tooltip("몬스터 자산의 특징에 더해 붙는 특징. 비우면 입힘만")] public List<MonsterAffix> ExtraAffixes { get; private set; } = new();

		public EliteTierCandidate ToCandidate() => new EliteTierCandidate(Weight, MinMinute, CostMultiplier);
	}
}
