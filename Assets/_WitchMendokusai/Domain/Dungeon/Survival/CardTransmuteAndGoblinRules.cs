using System;

namespace WitchMendokusai
{
	// 동일 희귀도 카드 2장 연성 및 승격 규칙
	public static class CardTransmuteRules
	{
		public static bool CanTransmute(CardRarity first, CardRarity second, out CardRarity resultRarity)
		{
			if (first != second)
			{
				resultRarity = CardRarity.Common;
				return false;
			}
			if (first == CardRarity.Common)
			{
				resultRarity = CardRarity.Rare;
				return true;
			}
			if (first == CardRarity.Rare)
			{
				resultRarity = CardRarity.Epic;
				return true;
			}
			resultRarity = CardRarity.Epic;
			return false;
		}
	}

	// 제한 시간 내 처치 시 대량 보상을 주는 보물 고블린 규칙
	public static class TreasureGoblinRules
	{
		public const float ESCAPE_DURATION_SECONDS = 18f;
		public const int NYANG_PER_THRESHOLD = 15;
		public const int KILL_BONUS_NYANG = 80;
		public const int KILL_GUARANTEED_CHESTS = 1;

		public static bool StepEscape(ref float remainingSeconds, float deltaSeconds)
		{
			if (remainingSeconds <= 0f)
				return true;
			remainingSeconds = Math.Max(0f, remainingSeconds - Math.Max(0f, deltaSeconds));
			return remainingSeconds <= 0f;
		}

		public static int ThresholdNyangDrops(float previousHpRatio, float currentHpRatio)
		{
			int prevBucket = (int)Math.Floor(Math.Max(0f, previousHpRatio) * 4f);
			int curBucket = (int)Math.Floor(Math.Max(0f, currentHpRatio) * 4f);
			int crossed = Math.Max(0, prevBucket - curBucket);
			return crossed * NYANG_PER_THRESHOLD;
		}
	}
}
