using System;
using System.Globalization;

namespace WitchMendokusai
{
	public readonly struct MidBossBountyOption
	{
		public readonly string Title;
		public readonly RunRelicId RewardRelic;
		public readonly int BonusNyang;

		public MidBossBountyOption(string title, RunRelicId rewardRelic, int bonusNyang)
		{
			Title = title;
			RewardRelic = rewardRelic;
			BonusNyang = bonusNyang;
		}
	}

	// 중간 보스 현상수배 2지선다 보상 테이블
	public static class MidBossBountyRules
	{
		public static void BuildPair(int seed, out MidBossBountyOption offensive, out MidBossBountyOption utility)
		{
			int pick = Math.Abs(seed) % 3;
			offensive = pick switch
			{
				0 => new MidBossBountyOption("광전 현상수배", RunRelicId.BerserkHeart, 60),
				1 => new MidBossBountyOption("치명 현상수배", RunRelicId.CritCooldown, 60),
				_ => new MidBossBountyOption("흡혈 현상수배", RunRelicId.VampiricRing, 60),
			};
			utility = pick switch
			{
				0 => new MidBossBountyOption("질주 현상수배", RunRelicId.ThunderDash, 75),
				1 => new MidBossBountyOption("황금 현상수배", RunRelicId.GoldenMagnet, 90),
				_ => new MidBossBountyOption("시간 현상수배", RunRelicId.ChronoLens, 75),
			};
		}
	}

	// 비밀 상인 포탈 해금 및 상품 가격 규칙
	public static class SecretMerchantRules
	{
		public const float PORTAL_DURATION_SECONDS = 15f;
		public const int REROLL_TOKEN_COST = 40;
		public const int RELIC_COST = 120;

		public static bool CanOpenPortal(int noHitStreakSeconds, int requiredSeconds = 45)
			=> noHitStreakSeconds >= Math.Max(1, requiredSeconds);

		public static int DiscountedCost(int baseCost, int purchasesMade)
		{
			float mult = 1f + (Math.Max(0, purchasesMade) * 0.25f);
			return Math.Max(1, (int)Math.Round(baseCost * mult));
		}
	}

	// 보스 러시 5연전 진행 및 강화 보상 규칙
	public static class BossRushRules
	{
		public const int TOTAL_STAGES = 5;
		public const int CARD_PICKS_PER_CLEAR = 3;

		public static float BossHealthMultiplier(int stageIndex)
			=> 1f + (Math.Max(0, stageIndex) * 0.45f);

		public static bool IsRushComplete(int clearedStages)
			=> clearedStages >= TOTAL_STAGES;
	}

	public readonly struct WeeklyChallengeSpec
	{
		public readonly int YearWeekKey;
		public readonly int Seed;
		public readonly string Title;
		public readonly string RuleSummary;
		public readonly int CooldownBonusPercent;
		public readonly int DamageBonusPercent;
		public readonly float RewardMultiplier;

		public WeeklyChallengeSpec(int yearWeekKey, int seed, string title, string ruleSummary, int cooldownBonusPercent, int damageBonusPercent, float rewardMultiplier)
		{
			YearWeekKey = yearWeekKey;
			Seed = seed;
			Title = title;
			RuleSummary = ruleSummary;
			CooldownBonusPercent = cooldownBonusPercent;
			DamageBonusPercent = damageBonusPercent;
			RewardMultiplier = rewardMultiplier;
		}
	}

	// ISO 주차 기반 주간 변이 챌린지 결정론적 생성 규칙
	public static class WeeklyChallengeRules
	{
		public static int YearWeekKeyOf(DateTime date)
		{
			Calendar cal = CultureInfo.InvariantCulture.Calendar;
			int week = cal.GetWeekOfYear(date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
			return (date.Year * 100) + week;
		}

		public static WeeklyChallengeSpec SpecForDate(DateTime date)
		{
			int key = YearWeekKeyOf(date);
			int seed = DailyChallengeRules.DailySeed(new DateTime(date.Year, 1, 1).AddDays((key % 100) * 7));
			int mode = Math.Abs(key) % 3;
			return mode switch
			{
				0 => new WeeklyChallengeSpec(key, seed, "단일 무기 초가속", "쿨타임 감소 +50%, 보상 1.5배", 50, 0, 1.5f),
				1 => new WeeklyChallengeSpec(key, seed, "극한 화력 주간", "공격력 +60%, 보상 1.6배", 0, 60, 1.6f),
				_ => new WeeklyChallengeSpec(key, seed, "균형 변이 주간", "쿨타임 감소 +25%, 공격력 +30%, 보상 1.5배", 25, 30, 1.5f),
			};
		}
	}
}
