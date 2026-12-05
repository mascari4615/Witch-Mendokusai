using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	[Serializable]
	public class MonsterRosterEntry
	{
		[field: SerializeField] public Monster Monster { get; private set; }
		[field: SerializeField, Min(0f), Tooltip("같은 분류 안의 상대 가중치. 0 이면 안 나옴")] public float Weight { get; private set; } = 1f;
		[field: SerializeField, Min(0), Tooltip("던전 경과 분. 이 분이 지나야 후보에 오름")] public int MinMinute { get; private set; }
		[field: SerializeField, Min(0f), Tooltip("예산 방식에서 한 마리 값 (크레딧). 시간표 방식에서는 안 읽음. 임시값 (AI)")] public float Cost { get; private set; }

		public RosterCandidate ToCandidate() => new RosterCandidate(Monster.EffectiveCategory, Weight, MinMinute);
	}

	// 던전 하나가 이번 판에 쓸 수 있는 몬스터 목록. 분류 (잡몹, 중간, 보스급) 가중치로 먼저 분류를 뽑고 그 안에서 종을 뽑음
	[CreateAssetMenu(fileName = nameof(MonsterRoster), menuName = "WM/Variable/" + nameof(MonsterRoster))]
	public class MonsterRoster : ScriptableObject
	{
		[field: Header("_" + nameof(MonsterRoster))]
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float BasicWeight { get; private set; } = 70f;
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float MiniWeight { get; private set; } = 25f;
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float ChampionWeight { get; private set; } = 5f;
		[field: SerializeField, Min(1f), Tooltip("중간 분류가 나올 때 곱하는 체력 배율. 1 이면 자산 체력 그대로. 임시값 (AI)")] public float MiniHealthMultiplier { get; private set; } = 1f;
		[field: SerializeField, Min(1f), Tooltip("중간 분류가 나올 때 곱하는 몸 크기 배율. 1 이면 자산 크기 그대로. 정예 크기 배율과 곱해짐. 임시값 (AI)")] public float MiniScaleMultiplier { get; private set; } = 1f;
		[field: SerializeField] public List<MonsterRosterEntry> Entries { get; private set; } = new();

		public float HealthMultiplierOf(Monster monster) => RosterRules.HealthMultiplier(monster.EffectiveCategory, MiniHealthMultiplier);

		public float ScaleMultiplierOf(Monster monster) => RosterRules.SizeMultiplier(monster.EffectiveCategory, MiniScaleMultiplier);

		public CategoryWeights CategoryWeights => new CategoryWeights(BasicWeight, MiniWeight, ChampionWeight);

		// 고른 칸의 번호. 고를 것이 없으면 RosterRules.NONE
		// includeChampions 가 false 면 보스급은 뽑기에서 뺌 (보스 슬롯이 따로 내는 던전)
		public int PickIndex(int minute, float categoryRoll, float entryRoll, bool includeChampions = true)
		{
			CategoryWeights weights = includeChampions ? CategoryWeights : new CategoryWeights(BasicWeight, MiniWeight, 0f);
			return RosterRules.Pick(BuildCandidates(), weights, minute, categoryRoll, entryRoll);
		}

		// 보스급 칸만 뽑음. 보스 슬롯이 이번에 내보낼 보스를 정할 때 씀
		public int PickChampionIndex(int minute, float entryRoll) => RosterRules.Pick(BuildCandidates(), new CategoryWeights(0f, 0f, 1f), minute, 0f, entryRoll);

		private List<RosterCandidate> BuildCandidates()
		{
			List<RosterCandidate> candidates = new List<RosterCandidate>(Entries.Count);
			foreach (MonsterRosterEntry entry in Entries)
			{
				if (entry.Monster == null)
				{
					throw new InvalidOperationException($"{name}: 로스터 칸에 몬스터가 비어 있음");
				}
				candidates.Add(entry.ToCandidate());
			}
			return candidates;
		}

		// 보스 슬롯마다 그 시각에 고를 수 있는 보스급 칸이 있어야 함. 없으면 슬롯이 조용히 비어 던전 설정이 거짓이 됨
		public void RequireBossSlotsReady(IReadOnlyList<float> slotSeconds)
		{
			for (int slotIndex = 0; slotIndex < slotSeconds.Count; slotIndex++)
			{
				int minute = (int)(slotSeconds[slotIndex] / 60f);
				if (PickChampionIndex(minute, 0f) == RosterRules.NONE)
				{
					throw new InvalidOperationException($"{name}: 보스 슬롯 {slotIndex} ({slotSeconds[slotIndex]}초, {minute}분) 에 고를 수 있는 보스급 칸이 없음");
				}
			}
		}

		// 예산 방식으로 돌리기 전 검사. 값이 없거나 상한보다 큰 칸이 있으면 영영 못 사거나 공짜가 되어 던전 설정이 거짓이 됨
		// bossesAreSlotted 면 보스급은 슬롯이 따로 내므로 값을 읽지 않아 검사에서 뺌
		public void RequireBudgetReady(float creditCap, bool bossesAreSlotted)
		{
			if (Entries.Count == 0)
			{
				throw new InvalidOperationException($"{name}: 예산 방식인데 로스터가 비어 있음");
			}
			foreach (MonsterRosterEntry entry in Entries)
			{
				if (entry.Monster == null)
				{
					throw new InvalidOperationException($"{name}: 로스터 칸에 몬스터가 비어 있음");
				}
				if (entry.Weight <= 0f || (bossesAreSlotted && entry.Monster.EffectiveCategory == MonsterCategory.Champion))
				{
					continue;
				}
				if (entry.Cost <= 0f || entry.Cost > creditCap)
				{
					throw new InvalidOperationException($"{name}: {entry.Monster.name} 값 {entry.Cost} 은 0 초과 상한 {creditCap} 이하여야 함");
				}
			}
		}
	}
}
