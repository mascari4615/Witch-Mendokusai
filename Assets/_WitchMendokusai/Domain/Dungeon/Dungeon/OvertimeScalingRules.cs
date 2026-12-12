using System;

namespace WitchMendokusai
{
	public readonly struct OvertimeScalingSnapshot
	{
		public readonly int OvertimeMinutes;
		public readonly float HealthMultiplier;
		public readonly float DamageMultiplier;
		public readonly float SpawnRateMultiplier;
		public readonly float RewardNyangMultiplier;

		public OvertimeScalingSnapshot(int overtimeMinutes, float healthMultiplier, float damageMultiplier, float spawnRateMultiplier, float rewardNyangMultiplier)
		{
			OvertimeMinutes = overtimeMinutes;
			HealthMultiplier = healthMultiplier;
			DamageMultiplier = damageMultiplier;
			SpawnRateMultiplier = spawnRateMultiplier;
			RewardNyangMultiplier = rewardNyangMultiplier;
		}
	}

	// 제한 시간 경과 이후 무한 생존(오버타임) 구간의 난이도 및 보상 배율 규칙
	public static class OvertimeScalingRules
	{
		public const float HEALTH_LINEAR_PER_MIN = 0.25f;
		public const float HEALTH_QUAD_PER_MIN = 0.03f;
		public const float DAMAGE_PER_MIN = 0.15f;
		public const float SPAWN_RATE_PER_MIN = 0.12f;
		public const float MAX_SPAWN_RATE_MULTIPLIER = 3.0f;
		public const float NYANG_BONUS_PER_MIN = 0.20f;

		public static OvertimeScalingSnapshot Evaluate(double overtimeSeconds)
		{
			if (overtimeSeconds <= 0d)
				return new OvertimeScalingSnapshot(0, 1f, 1f, 1f, 1f);

			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float hpLin = cfg != null ? cfg.OvertimeHealthLinearPerMin : HEALTH_LINEAR_PER_MIN;
			float hpQuad = cfg != null ? cfg.OvertimeHealthQuadPerMin : HEALTH_QUAD_PER_MIN;
			float dmgPerMin = cfg != null ? cfg.OvertimeDamagePerMin : DAMAGE_PER_MIN;
			float spawnPerMin = cfg != null ? cfg.OvertimeSpawnRatePerMin : SPAWN_RATE_PER_MIN;
			float maxSpawn = cfg != null ? cfg.OvertimeMaxSpawnRate : MAX_SPAWN_RATE_MULTIPLIER;
			float nyangPerMin = cfg != null ? cfg.OvertimeNyangBonusPerMin : NYANG_BONUS_PER_MIN;

			int minutes = (int)(overtimeSeconds / 60d);
			float minuteF = (float)(overtimeSeconds / 60d);
			float healthMult = 1f + (minuteF * hpLin) + (minuteF * minuteF * hpQuad);
			float damageMult = 1f + (minuteF * dmgPerMin);
			float spawnMult = Math.Min(maxSpawn, 1f + (minuteF * spawnPerMin));
			float nyangMult = 1f + (minuteF * nyangPerMin);

			return new OvertimeScalingSnapshot(minutes, healthMult, damageMult, spawnMult, nyangMult);
		}
	}
}
