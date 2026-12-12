using System;

namespace WitchMendokusai
{
	// 피의 제단(리스크/리워드 신전) 규칙
	public static class BloodAltarRules
	{
		public const float DEFAULT_HP_COST_PERCENT = 20f;
		public const float LUCK_BONUS_PER_USE = 0.5f;
		public const float MAX_LUCK_BONUS = 2.5f;

		public static int CalculateBloodCost(int maxHp, float hpPercent, int priorUses, float costGrowth = 1f)
		{
			if (maxHp <= 1 || hpPercent <= 0f)
				return 0;
			float mult = MapObjectRules.CostMultiplier(costGrowth, Math.Max(0, priorUses));
			return MapObjectRules.HealthCost(maxHp, hpPercent, mult);
		}

		public static bool CanOfferBlood(int currentHp, int maxHp, float hpPercent, int priorUses, float costGrowth = 1f)
		{
			int cost = CalculateBloodCost(maxHp, hpPercent, priorUses, costGrowth);
			return cost > 0 && MapObjectRules.CanPayHealth(currentHp, cost);
		}

		public static float RarityLuckBonus(int completedUses)
		{
			if (completedUses <= 0)
				return 0f;
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float perUse = cfg != null ? cfg.BloodAltarLuckPerUse : LUCK_BONUS_PER_USE;
			float maxBonus = cfg != null ? cfg.BloodAltarMaxLuck : MAX_LUCK_BONUS;
			return Math.Min(maxBonus, completedUses * perUse);
		}
	}

	// 도전의 종(고위험 웨이브 증폭 후 상자 보상) 규칙
	public static class ChallengeBellRules
	{
		public const float DEFAULT_DURATION_SECONDS = 30f;
		public const float SPAWN_RATE_MULTIPLIER = 2.0f;
		public const float ELITE_RATE_BONUS = 0.5f;

		public static bool StepChallenge(ref float remainingSeconds, float deltaSeconds)
		{
			if (remainingSeconds <= 0f)
				return true;
			remainingSeconds = Math.Max(0f, remainingSeconds - Math.Max(0f, deltaSeconds));
			return remainingSeconds <= 0f;
		}

		public static int GuaranteedChestCount(int challengeTier)
		{
			return Math.Max(1, 1 + Math.Max(0, challengeTier));
		}
	}
}
