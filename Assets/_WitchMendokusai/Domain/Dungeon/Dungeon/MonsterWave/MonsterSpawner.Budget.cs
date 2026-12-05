using System;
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

		public float BudgetCredits => budgetDirector == null ? 0f : budgetDirector.Credits;

		// 시간표 방식이면 감독관을 비움. 예산 방식인데 설정이 틀리면 던전 설정이 거짓이 되므로 바로 멈춤
		private void InitBudget(Dungeon curDungeon)
		{
			budgetDirector = null;
			budgetRoster = null;
			if (curDungeon.SpawnMode != DungeonSpawnMode.Budget)
			{
				return;
			}
			if (curDungeon.Roster == null)
			{
				throw new InvalidOperationException($"{curDungeon.name}: 출현 방식이 예산인데 로스터가 비어 있음");
			}

			SpawnBudgetProfile profile = curDungeon.SpawnBudget;
			curDungeon.Roster.RequireBudgetReady(profile.CreditCap);
			budgetRoster = curDungeon.Roster;
			budgetDirector = new BudgetDirector(profile.ToSettings());
			budgetMaxSpawnsPerPoll = profile.MaxSpawnsPerPoll;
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
					() => budgetRoster.PickIndex(minute, Random.value, Random.value),
					index => budgetRoster.Entries[index].Cost,
					index => HasRoomFor(budgetRoster.Entries[index].Monster, rules));
				if (bought == BudgetDirector.NONE)
				{
					return;
				}

				MonsterRosterEntry entry = budgetRoster.Entries[bought];
				// 보스급은 상한 예외이고 설 곳이 없어도 대체 자리에 냄 (시간표 방식의 보스 웨이브와 같음)
				// SpawnMonster 는 설 곳이 없으면 첫 대기 전에 끝나므로, 대기 중 수가 안 늘었으면 못 낸 것
				int pendingBefore = pendingSpawns;
				StartCoroutine(SpawnMonster(entry.Monster, spawnDelay, difficulty, IsChampion(entry.Monster)));
				if (pendingSpawns <= pendingBefore)
				{
					budgetDirector.Refund(entry.Cost);
					return;
				}
			}
		}

		private static bool IsChampion(Monster monster) => monster.EffectiveCategory == MonsterCategory.Champion;

		private bool HasRoomFor(Monster monster, SurvivalRunRules rules)
		{
			SpawnClass spawnClass = IsChampion(monster) ? SpawnClass.Priority : SpawnClass.Periodic;
			return WaveDensityRules.AllowedCount(spawnClass, CurrentMonsterCount, 1, rules.EnemySoftCap, rules.EnemyHardCap) > 0;
		}
	}
}
