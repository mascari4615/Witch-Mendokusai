using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	// 예산 방식 출현 (DungeonSpawnMode.Budget). 시간표 대신 크레딧을 모아 로스터에서 사 옴
	// 낼 자리 고르기, 밀도 상한, 위협 단계는 시간표 방식과 같은 것을 씀 (SpawnMonster, WaveDensityRules, CurThreat)
	public partial class MonsterSpawner
	{
		private BudgetDirector budgetDirector;
		private MonsterRoster budgetRoster;
		private int budgetMaxSpawnsPerPoll;
		private SpawnBudgetProfile budgetProfile;
		private readonly List<EliteTierCandidate> budgetTierCandidates = new();
		// 감독관이 쥔 뽑기의 정예 층. 쥐는 동안 바뀌지 않음 (새 뽑기를 할 때만 다시 정함)
		private int budgetHeldTier = EliteTierRules.REGULAR;
		// 보스 슬롯. 슬롯이 있으면 보스급은 크레딧으로 안 사고 슬롯 시각에 따로 내보냄. 슬롯마다 보스는 시작할 때 정함
		private BossSlotSchedule budgetBossSlots;
		private Monster[] budgetSlotBosses = Array.Empty<Monster>();

		public float BudgetCredits => budgetDirector == null ? 0f : budgetDirector.Credits;

		// 이 던전에서 이 몬스터가 나올 때 곱할 체력 배율. 로스터가 정함 (중간 분류). 시간표 방식이면 1.
		// 소환, 분열, 부술 물체처럼 스포너 밖에서 나오는 몸도 같은 규칙을 따르게 하려고 열어 둠
		public float SpawnHealthMultiplierOf(Monster monster) => budgetRoster == null ? 1f : budgetRoster.HealthMultiplierOf(monster);

		public float SpawnScaleMultiplierOf(Monster monster) => budgetRoster == null ? 1f : budgetRoster.ScaleMultiplierOf(monster);

		// 시간표 방식이면 감독관을 비움. 예산 방식인데 설정이 틀리면 던전 설정이 거짓이 되므로 바로 멈춤
		private void InitBudget(Dungeon curDungeon)
		{
			budgetDirector = null;
			budgetRoster = null;
			budgetBossSlots = null;
			budgetSlotBosses = Array.Empty<Monster>();
			if (curDungeon.SpawnMode != DungeonSpawnMode.Budget)
			{
				return;
			}
			if (curDungeon.Roster == null)
			{
				throw new InvalidOperationException($"{curDungeon.name}: 출현 방식이 예산인데 로스터가 비어 있음");
			}

			SpawnBudgetProfile profile = curDungeon.SpawnBudget;
			curDungeon.Roster.RequireBudgetReady(profile.CreditCap, profile.BossSlotSeconds.Count > 0);
			curDungeon.Roster.RequireBossSlotsReady(profile.BossSlotSeconds);
			// 검사를 다 마친 뒤에 필드를 채움. 중간에 던지면 반쯤 채워진 감독관이 남지 않음
			List<EliteTierCandidate> tierCandidates = new();
			foreach (EliteTier tier in profile.EliteTiers)
			{
				if (tier == null)
				{
					throw new InvalidOperationException($"{curDungeon.name}: 정예 층 목록에 빈 칸이 있음");
				}
				foreach (MonsterAffix affix in tier.ExtraAffixes)
				{
					if (affix == null)
					{
						throw new InvalidOperationException($"{curDungeon.name}: 정예 층 {tier.Name} 의 특징에 빈 칸이 있음");
					}
				}
				tierCandidates.Add(tier.ToCandidate());
			}

			BossSlotSchedule bossSlots = new BossSlotSchedule(profile.BossSlotSeconds);
			Monster[] slotBosses = new Monster[bossSlots.Count];
			for (int slotIndex = 0; slotIndex < slotBosses.Length; slotIndex++)
			{
				int slotMinute = Mathf.FloorToInt(bossSlots.SecondsOf(slotIndex) / 60f);
				slotBosses[slotIndex] = curDungeon.Roster.Entries[curDungeon.Roster.PickChampionIndex(slotMinute, Random.value)].Monster;
			}

			budgetRoster = curDungeon.Roster;
			budgetBossSlots = bossSlots;
			budgetSlotBosses = slotBosses;
			budgetDirector = new BudgetDirector(profile.ToSettings());
			budgetMaxSpawnsPerPoll = profile.MaxSpawnsPerPoll;
			budgetProfile = profile;
			budgetHeldTier = EliteTierRules.REGULAR;
			budgetTierCandidates.Clear();
			budgetTierCandidates.AddRange(tierCandidates);
		}

		// 보스 슬롯의 예고와 등장. 숨 고르기 패턴이나 크레딧과 상관없이 시각대로 감 (보스는 시간표 보스 웨이브와 같은 약속)
		private void UpdateBossSlots()
		{
			if (budgetBossSlots == null)
			{
				return;
			}

			float elapsed = (float)dungeonManager.Context.ElapsedTime.TotalSeconds;
			int announced = budgetBossSlots.NextAnnounce(elapsed, bossAnnounceLeadSeconds);
			if (announced != BossSlotSchedule.NONE)
			{
				float startTime = budgetBossSlots.SecondsOf(announced);
				EventBusBridge.Publish(new BossAnnouncedEvent { Monster = budgetSlotBosses[announced], StartTime = startTime, LeadSeconds = startTime - elapsed });
			}

			int spawned = budgetBossSlots.NextSpawn(elapsed);
			if (spawned != BossSlotSchedule.NONE)
			{
				StartCoroutine(SpawnMonster(budgetSlotBosses[spawned], spawnDelay, dungeonManager.Context.CurDifficulty, true));
			}
		}

		private void UpdateBudget()
		{
			// 숨 고르기 패턴이 주기 생성을 멈추는 동안은 수입도 구매도 멈춤 (시간표 방식과 같은 뜻)
			if (budgetDirector == null || PeriodicRateMultiplier <= 0f)
			{
				return;
			}

			float elapsedMinutes = (float)dungeonManager.Context.ElapsedTime.TotalMinutes;
			float incomeMultiplier = dungeonManager.CurThreat.ScaleSpawnRate(1f) * PeriodicRateMultiplier;
			budgetDirector.Accrue((float)DungeonContext.TimeUpdateInterval.TotalSeconds, elapsedMinutes, incomeMultiplier);

			int minute = Mathf.FloorToInt(elapsedMinutes);
			DungeonDifficulty difficulty = dungeonManager.Context.CurDifficulty;
			SurvivalRunRules rules = dungeonManager.RunRules;
			for (int purchase = 0; purchase < budgetMaxSpawnsPerPoll; purchase++)
			{
				int bought = budgetDirector.Poll(
					() => PickBudgetEntry(minute),
					index => EliteTierRules.Cost(budgetRoster.Entries[index].Cost, HeldTierCostMultiplier()),
					index => HasRoomFor(budgetRoster.Entries[index].Monster, rules));
				if (bought == BudgetDirector.NONE)
				{
					return;
				}

				MonsterRosterEntry entry = budgetRoster.Entries[bought];
				// 보스급은 상한 예외이고 설 곳이 없어도 대체 자리에 냄 (시간표 방식의 보스 웨이브와 같음)
				// SpawnMonster 는 설 곳이 없으면 첫 대기 전에 끝나므로, 대기 중 수가 안 늘었으면 못 낸 것
				EliteTier elite = budgetHeldTier == EliteTierRules.REGULAR ? null : budgetProfile.EliteTiers[budgetHeldTier];
				int pendingBefore = pendingSpawns;
				StartCoroutine(SpawnMonster(entry.Monster, spawnDelay, difficulty, IsChampion(entry.Monster), elite, budgetRoster.HealthMultiplierOf(entry.Monster), budgetRoster.ScaleMultiplierOf(entry.Monster)));
				if (pendingSpawns <= pendingBefore)
				{
					budgetDirector.Refund(EliteTierRules.Cost(entry.Cost, HeldTierCostMultiplier()));
					return;
				}
			}
		}

		// 새로 뽑기: 종을 뽑고, 정예가 될 수 있는 종 (보스급 아님) 이면 층도 뽑음
		private int PickBudgetEntry(int minute)
		{
			int index = budgetRoster.PickIndex(minute, Random.value, Random.value, budgetBossSlots.Count == 0);
			budgetHeldTier = EliteTierRules.REGULAR;
			if (index == RosterRules.NONE)
			{
				return BudgetDirector.NONE;
			}

			MonsterRosterEntry entry = budgetRoster.Entries[index];
			if (IsChampion(entry.Monster) == false)
			{
				budgetHeldTier = EliteTierRules.Pick(budgetTierCandidates, budgetProfile.RegularWeight, minute, entry.Cost, budgetProfile.CreditCap, Random.value);
			}
			return index;
		}

		private float HeldTierCostMultiplier() => budgetHeldTier == EliteTierRules.REGULAR ? 1f : budgetProfile.EliteTiers[budgetHeldTier].CostMultiplier;

		private static bool IsChampion(Monster monster) => monster.EffectiveCategory == MonsterCategory.Champion;

		private bool HasRoomFor(Monster monster, SurvivalRunRules rules)
		{
			SpawnClass spawnClass = IsChampion(monster) ? SpawnClass.Priority : SpawnClass.Periodic;
			return WaveDensityRules.AllowedCount(spawnClass, CurrentMonsterCount, 1, rules.EnemySoftCap, rules.EnemyHardCap) > 0;
		}
	}
}
