namespace WitchMendokusai
{
	// 제약 2개 이상 동시 활성화 시 추가 위험도 보상 시너지 배율
	public static class ConstraintSynergyRules
	{
		public const float BONUS_PER_EXTRA_CONSTRAINT = 0.15f;

		public static float BonusRewardMultiplier(int activeConstraintCount)
		{
			if (activeConstraintCount < 2)
				return 1f;
			return 1f + ((activeConstraintCount - 1) * BONUS_PER_EXTRA_CONSTRAINT);
		}
	}
}
