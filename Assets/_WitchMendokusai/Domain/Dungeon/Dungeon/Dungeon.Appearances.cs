using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 던전에 몬스터가 나오는 길. 시간표 웨이브, 웨이브 패턴, 사건표, 예산 로스터, 보스 슬롯
	public enum DungeonAppearanceKind
	{
		Wave = 0,
		Pattern = 1,
		Event = 2,
		Roster = 3,
		BossSlot = 4,
	}

	// 한 몬스터가 한 길로 나오는 것. 시간 범위는 경과 초. 한 번만 나오면 끝이 시작과 같음
	public readonly struct DungeonAppearance
	{
		public Monster Monster { get; }
		public float StartSeconds { get; }
		public float EndSeconds { get; }
		public DungeonAppearanceKind Kind { get; }
		public bool IsElite { get; }

		public DungeonAppearance(Monster monster, float startSeconds, float endSeconds, DungeonAppearanceKind kind, bool isElite = false)
		{
			Monster = monster;
			StartSeconds = startSeconds;
			EndSeconds = endSeconds;
			Kind = kind;
			IsElite = isElite;
		}
	}

	public partial class Dungeon
	{
		private const float SECONDS_PER_MINUTE = 60f;
		// 던전 시간이 없을 때 예산 로스터 칸이 나오는 기간의 끝 (MonsterWave.EndTime 기본과 같음)
		private const float OPEN_ENDED_SECONDS = 3600f;

		// 이 던전에 나올 수 있는 몬스터와 시각의 단일 정본. 도감 서식지와 던전 적 목록이 같이 씀
		// 보여 주기 위한 목록이라 빈 칸은 건너뜀. 자산 오류는 입장 검사 (ValidateWaves) 몫
		public IEnumerable<DungeonAppearance> Appearances()
		{
			// 시간표 웨이브는 시간표 방식일 때만 나감 (MonsterSpawner.InitWaves 와 같은 조건). 예산 던전에 남은 웨이브는 안 나오므로 안 보임
			if (SpawnMode == DungeonSpawnMode.Timetable && MonsterWaves != null)
			{
				foreach (MonsterWave wave in MonsterWaves)
				{
					if (wave.Monsters == null)
						continue;
					// 한 번 나오는 웨이브 (보스) 는 나오는 그 시각만
					float end = wave.Once ? wave.StartTime : wave.EndTime;
					foreach (Monster monster in wave.Monsters)
					{
						if (monster != null)
							yield return new DungeonAppearance(monster, wave.StartTime, end, DungeonAppearanceKind.Wave);
					}
				}
			}

			if (WavePatterns != null)
			{
				foreach (WavePatternSlot slot in WavePatterns)
				{
					if (slot.Pattern == null || slot.Pattern.SpawnedMonsters == null)
						continue;
					foreach (Monster monster in slot.Pattern.SpawnedMonsters)
					{
						if (monster != null)
							yield return new DungeonAppearance(monster, slot.StartTime, slot.StartTime, DungeonAppearanceKind.Pattern);
					}
				}
			}

			if (EventTable != null)
			{
				foreach (SurvivalEventEntry entry in EventTable.Events)
				{
					if (entry.Monster != null)
						yield return new DungeonAppearance(entry.Monster, entry.Time, entry.Time, DungeonAppearanceKind.Event, entry.Type == SurvivalEventType.Elite);
				}
			}

			foreach (DungeonAppearance appearance in BudgetAppearances())
				yield return appearance;
		}

		// 예산 방식의 로스터. 보스급은 슬롯이 있으면 슬롯 시각에 한 번, 없으면 크레딧으로 사므로 일반 칸과 같음
		private IEnumerable<DungeonAppearance> BudgetAppearances()
		{
			if (SpawnMode != DungeonSpawnMode.Budget || Roster == null)
				yield break;

			bool hasEndTime = TimeBySecond > 0;
			float endSeconds = hasEndTime ? TimeBySecond : OPEN_ENDED_SECONDS;
			IReadOnlyList<float> slotSeconds = SpawnBudget.BossSlotSeconds;
			CategoryWeights categoryWeights = Roster.CategoryWeights;
			foreach (MonsterRosterEntry entry in Roster.Entries)
			{
				if (entry.Monster == null || entry.Weight <= 0f)
					continue;
				MonsterCategory category = entry.Monster.EffectiveCategory;
				if (category != MonsterCategory.Champion || slotSeconds.Count == 0)
				{
					// 분류 가중치가 0 이하면 추첨이 그 분류를 안 뽑음 (RosterRules.Pick)
					float start = entry.MinMinute * SECONDS_PER_MINUTE;
					if (categoryWeights.Of(category) <= 0f || (hasEndTime && start >= endSeconds))
						continue;
					yield return new DungeonAppearance(entry.Monster, start, endSeconds, DungeonAppearanceKind.Roster);
					continue;
				}

				// 슬롯의 보스는 시작 때 후보 중에서 정해지므로 후보가 되는 가장 이른 슬롯을 처음 나올 수 있는 시각으로 봄
				float first = float.MaxValue;
				foreach (float slot in slotSeconds)
				{
					if (hasEndTime && slot >= endSeconds)
						continue;
					if (RosterRules.IsAvailable(entry.ToCandidate(), Mathf.FloorToInt(slot / SECONDS_PER_MINUTE)) && slot < first)
						first = slot;
				}
				if (first < float.MaxValue)
					yield return new DungeonAppearance(entry.Monster, first, first, DungeonAppearanceKind.BossSlot);
			}
		}
	}
}
