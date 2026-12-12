using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 정예 및 보스 ID 기반 약점 상태이상 결정 및 약점 적중 추가 피해 규칙
	public static class EnemyWeaknessRules
	{
		public const float TARGET_COOLDOWN_SECONDS = 1.0f;
		private static readonly Dictionary<int, float> nextAllowedByTarget = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void ResetCooldowns() => nextAllowedByTarget.Clear();

		public static bool TryConsumeCooldown(int targetId, float nowSeconds, float cooldownSeconds = TARGET_COOLDOWN_SECONDS)
		{
			if (nextAllowedByTarget.TryGetValue(targetId, out float nextAllowed) && nowSeconds < nextAllowed)
				return false;
			nextAllowedByTarget[targetId] = nowSeconds + Math.Max(0f, cooldownSeconds);
			return true;
		}
		private static readonly UnitStatusType[] WeaknessPool =
		{
			UnitStatusType.Burn,
			UnitStatusType.Freeze,
			UnitStatusType.Shock,
			UnitStatusType.Poison,
			UnitStatusType.Bleed,
		};

		public const int MIN_WEAKNESS_DAMAGE = 8;

		public static UnitStatusType WeaknessOf(int monsterId, int runSeed)
		{
			int hash = Math.Abs((monsterId * 31) ^ (runSeed * 17));
			return WeaknessPool[hash % WeaknessPool.Length];
		}

		public static bool IsWeaknessHit(int monsterId, int runSeed, UnitStatusType applied)
			=> WeaknessOf(monsterId, runSeed) == applied;

		public static int ComputeWeaknessBonusDamage(int targetMaxHp, bool isBoss)
		{
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float normalPct = cfg != null ? cfg.WeaknessNormalMaxHpPercent : 0.04f;
			float bossPct = cfg != null ? cfg.WeaknessBossMaxHpPercent : 0.015f;
			int minDmg = cfg != null ? cfg.WeaknessMinDamage : MIN_WEAKNESS_DAMAGE;
			float ratio = isBoss ? bossPct : normalPct;
			int scaled = (int)Math.Round(Math.Max(0, targetMaxHp) * ratio);
			return Math.Max(minDmg, scaled);
		}
	}
}
