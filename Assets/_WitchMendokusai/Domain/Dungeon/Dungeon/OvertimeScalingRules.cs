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

			int minutes = (int)(overtimeSeconds / 60d);
			float minuteF = (float)(overtimeSeconds / 60d);
			float healthMult = 1f + (minuteF * HEALTH_LINEAR_PER_MIN) + (minuteF * minuteF * HEALTH_QUAD_PER_MIN);
			float damageMult = 1f + (minuteF * DAMAGE_PER_MIN);
			float spawnMult = Math.Min(MAX_SPAWN_RATE_MULTIPLIER, 1f + (minuteF * SPAWN_RATE_PER_MIN));
			float nyangMult = 1f + (minuteF * NYANG_BONUS_PER_MIN);

			return new OvertimeScalingSnapshot(minutes, healthMult, damageMult, spawnMult, nyangMult);
		}
	}
}
