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
	}

	// 던전 하나가 이번 판에 쓸 수 있는 몬스터 목록. 분류 (잡몹, 중간, 보스급) 가중치로 먼저 분류를 뽑고 그 안에서 종을 뽑음
	[CreateAssetMenu(fileName = nameof(MonsterRoster), menuName = "WM/Variable/" + nameof(MonsterRoster))]
	public class MonsterRoster : ScriptableObject
	{
		[field: Header("_" + nameof(MonsterRoster))]
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float BasicWeight { get; private set; } = 70f;
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float MiniWeight { get; private set; } = 25f;
		[field: SerializeField, Min(0f), Tooltip("분류 가중치. 임시값 (AI)")] public float ChampionWeight { get; private set; } = 5f;
		[field: SerializeField] public List<MonsterRosterEntry> Entries { get; private set; } = new();

		public CategoryWeights CategoryWeights => new CategoryWeights(BasicWeight, MiniWeight, ChampionWeight);

		// 고를 것이 없으면 null. 무작위 값 (0 이상 1 미만) 은 호출 쪽이 줌
		public Monster Pick(int minute, float categoryRoll, float entryRoll)
		{
			List<RosterCandidate> candidates = new List<RosterCandidate>(Entries.Count);
			foreach (MonsterRosterEntry entry in Entries)
			{
				if (entry.Monster == null)
				{
					throw new InvalidOperationException($"{name}: 로스터 칸에 몬스터가 비어 있음");
				}
				candidates.Add(new RosterCandidate(entry.Monster.EffectiveCategory, entry.Weight, entry.MinMinute));
			}

			int picked = RosterRules.Pick(candidates, CategoryWeights, minute, categoryRoll, entryRoll);
			return picked == RosterRules.NONE ? null : Entries[picked].Monster;
		}
	}
}
