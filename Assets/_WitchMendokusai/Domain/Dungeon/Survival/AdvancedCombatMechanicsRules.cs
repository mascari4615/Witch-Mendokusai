using System;

namespace WitchMendokusai
{
	// 몬스터 ID 기반 약점 상태이상 결정 및 약점 적중 추가 피해 규칙
	public static class EnemyWeaknessRules
	{
		private static readonly UnitStatusType[] WeaknessPool =
		{
			UnitStatusType.Burn,
			UnitStatusType.Freeze,
			UnitStatusType.Shock,
			UnitStatusType.Poison,
			UnitStatusType.Bleed,
		};

		public const float WEAKNESS_BONUS_PERCENT = 0.40f;
		public const int MIN_WEAKNESS_DAMAGE = 12;

		public static UnitStatusType WeaknessOf(int monsterId, int runSeed)
		{
			int hash = Math.Abs((monsterId * 31) ^ (runSeed * 17));
			return WeaknessPool[hash % WeaknessPool.Length];
		}

		public static bool IsWeaknessHit(int monsterId, int runSeed, UnitStatusType applied)
			=> WeaknessOf(monsterId, runSeed) == applied;

		public static int ComputeWeaknessBonusDamage(int targetMaxHp, bool isBoss)
		{
			float ratio = isBoss ? 0.03f : 0.08f;
			int scaled = (int)Math.Round(Math.Max(0, targetMaxHp) * ratio);
			return Math.Max(MIN_WEAKNESS_DAMAGE, scaled);
		}
	}

	// 액티브/이동 스킬 홀드 오버차지 배율 규칙
	public static class SkillOverchargeRules
	{
		public const float HOLD_THRESHOLD_SECONDS = 0.40f;
		public const float OVERCHARGE_DAMAGE_MULT = 1.60f;
		public const float OVERCHARGE_RADIUS_MULT = 1.60f;
		public const float OVERCHARGE_COOLDOWN_MULT = 1.25f;

		public static bool IsOvercharged(float heldSeconds) => heldSeconds >= HOLD_THRESHOLD_SECONDS;

		public static float DamageMultiplier(float heldSeconds) => IsOvercharged(heldSeconds) ? OVERCHARGE_DAMAGE_MULT : 1f;
		public static float RadiusMultiplier(float heldSeconds) => IsOvercharged(heldSeconds) ? OVERCHARGE_RADIUS_MULT : 1f;
		public static float CooldownMultiplier(float heldSeconds) => IsOvercharged(heldSeconds) ? OVERCHARGE_COOLDOWN_MULT : 1f;
	}

	// 강한 넉백 벽 충돌(월 뱅) 추가 피해 및 기절 규칙
	public static class WallSlamRules
	{
		public const float MIN_SLAM_SPEED = 8.0f;
		public const float SLAM_STUN_SECONDS = 1.0f;

		public static bool TriggersSlam(float knockbackSpeed, bool hitBoundary)
			=> hitBoundary && knockbackSpeed >= MIN_SLAM_SPEED;

		public static int ComputeSlamDamage(int targetMaxHp)
			=> Math.Max(20, (int)Math.Round(Math.Max(0, targetMaxHp) * 0.10f));
	}

	// 피버 중 대시 연타 마력 과부하 하이리스크 출력 규칙
	public static class FeverOverloadRules
	{
		public const int OVERLOAD_DAMAGE_BONUS_PERCENT = 30;
		public const float EXHAUST_DURATION_SECONDS = 2.0f;
		public const float EXHAUST_MOVE_SLOW_RATIO = 0.15f;

		public static int EffectiveDamageBonus(bool isFeverActive, int dashesDuringFever)
			=> isFeverActive && dashesDuringFever >= 2 ? OVERLOAD_DAMAGE_BONUS_PERCENT : 0;
	}

	// 저스트 대시 성공 순간 근접 적 투사체 반사 규칙
	public static class JustDashDeflectRules
	{
		public const float DEFLECT_RADIUS = 4.5f;
		public const float REFLECT_DAMAGE_MULTIPLIER = 1.5f;

		public static bool CanDeflect(float distanceSquared)
			=> distanceSquared <= (DEFLECT_RADIUS * DEFLECT_RADIUS);

		public static int ReflectedDamage(int incomingDamage)
			=> Math.Max(1, (int)Math.Round(Math.Max(1, incomingDamage) * REFLECT_DAMAGE_MULTIPLIER));
	}

	// 엘리트 2체 근접 합체 저지 타이머 및 보상 규칙
	public static class EliteMergeRules
	{
		public const float MERGE_COUNTDOWN_SECONDS = 10f;
		public const float MERGE_HEALTH_MULTIPLIER = 2.2f;
		public const int PREVENT_BONUS_NYANG = 50;

		public static bool StepMergeTimer(ref float remainingSeconds, float deltaSeconds, bool bothAlive)
		{
			if (bothAlive == false)
			{
				remainingSeconds = MERGE_COUNTDOWN_SECONDS;
				return false;
			}
			remainingSeconds = Math.Max(0f, remainingSeconds - Math.Max(0f, deltaSeconds));
			return remainingSeconds <= 0f;
		}
	}
}
