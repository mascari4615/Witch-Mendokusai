using System;

namespace WitchMendokusai
{
	public enum DailyChallengeModifierId
	{
		RapidFire = 0,
		GlassCannon = 1,
		CritStorm = 2,
		SwarmRush = 3,
		SpeedRun = 4,
	}

	public readonly struct DailyChallengeSpec
	{
		public readonly int DateKey;
		public readonly int Seed;
		public readonly DailyChallengeModifierId ModifierId;
		public readonly string Title;
		public readonly string Summary;
		public readonly int DamageBonusPercent;
		public readonly int AttackSpeedBonusPercent;
		public readonly int CritChanceBonusPercent;
		public readonly int MoveSpeedBonusPercent;
		public readonly float SpawnRateMultiplier;
		public readonly float NyangRewardMultiplier;

		public DailyChallengeSpec(
			int dateKey,
			int seed,
			DailyChallengeModifierId modifierId,
			string title,
			string summary,
			int damageBonusPercent,
			int attackSpeedBonusPercent,
			int critChanceBonusPercent,
			int moveSpeedBonusPercent,
			float spawnRateMultiplier,
			float nyangRewardMultiplier)
		{
			DateKey = dateKey;
			Seed = seed;
			ModifierId = modifierId;
			Title = title;
			Summary = summary;
			DamageBonusPercent = damageBonusPercent;
			AttackSpeedBonusPercent = attackSpeedBonusPercent;
			CritChanceBonusPercent = critChanceBonusPercent;
			MoveSpeedBonusPercent = moveSpeedBonusPercent;
			SpawnRateMultiplier = spawnRateMultiplier;
			NyangRewardMultiplier = nyangRewardMultiplier;
		}
	}

	// 날짜 기반 일일 시드 챌린지 결정론적 생성 규칙
	public static class DailyChallengeRules
	{
		private const int MODIFIER_COUNT = 5;

		public static int DateKeyOf(DateTime date)
			=> (date.Year * 10000) + (date.Month * 100) + date.Day;

		public static int DailySeed(DateTime date)
		{
			int dateKey = DateKeyOf(date);
			unchecked
			{
				uint x = (uint)dateKey ^ 0x9E3779B9u;
				x ^= x >> 16;
				x *= 0x85EBCA6Bu;
				x ^= x >> 13;
				x *= 0xC2B2AE35u;
				x ^= x >> 16;
				return (int)(x & 0x7FFFFFFFu);
			}
		}

		public static DailyChallengeSpec SpecForDate(DateTime date)
		{
			int dateKey = DateKeyOf(date);
			int seed = DailySeed(date);
			DailyChallengeModifierId modifier = (DailyChallengeModifierId)(seed % MODIFIER_COUNT);

			return modifier switch
			{
				DailyChallengeModifierId.RapidFire => new DailyChallengeSpec(
					dateKey, seed, modifier,
					"연사 축제", "공격 속도 +25%, 보상 +15%",
					0, 25, 0, 0, 1.15f, 1.15f),
				DailyChallengeModifierId.GlassCannon => new DailyChallengeSpec(
					dateKey, seed, modifier,
					"유리 대포", "공격력 +35%, 보상 +25%",
					35, 0, 0, 0, 1.10f, 1.25f),
				DailyChallengeModifierId.CritStorm => new DailyChallengeSpec(
					dateKey, seed, modifier,
					"치명 폭풍", "치명타 +30%, 이동속도 +10%",
					0, 0, 30, 10, 1.10f, 1.20f),
				DailyChallengeModifierId.SwarmRush => new DailyChallengeSpec(
					dateKey, seed, modifier,
					"군단 습격", "몬스터 밀도 1.5배, 냥 보상 +40%",
					10, 10, 0, 0, 1.50f, 1.40f),
				_ => new DailyChallengeSpec(
					dateKey, seed, DailyChallengeModifierId.SpeedRun,
					"질주 모드", "이동속도 +20%, 공격 속도 +15%",
					0, 15, 0, 20, 1.20f, 1.20f),
			};
		}
	}
}
