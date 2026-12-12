using System;

namespace WitchMendokusai
{
	// 정예 및 보스 ID 기반 약점 상태이상 결정 및 약점 적중 추가 피해 규칙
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
			float ratio = isBoss ? 0.015f : 0.04f;
			int scaled = (int)Math.Round(Math.Max(0, targetMaxHp) * ratio);
			return Math.Max(MIN_WEAKNESS_DAMAGE, scaled);
		}
	}
}
