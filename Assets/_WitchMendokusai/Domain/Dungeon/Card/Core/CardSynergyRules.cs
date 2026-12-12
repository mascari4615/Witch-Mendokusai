using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	public readonly struct CardSynergyBonuses : IEquatable<CardSynergyBonuses>
	{
		public readonly int DamageBonus;
		public readonly int AttackSpeedBonus;
		public readonly int CriticalChance;
		public readonly int MovementSpeed;

		public CardSynergyBonuses(int damageBonus, int attackSpeedBonus, int criticalChance, int movementSpeed)
		{
			DamageBonus = damageBonus;
			AttackSpeedBonus = attackSpeedBonus;
			CriticalChance = criticalChance;
			MovementSpeed = movementSpeed;
		}

		public bool Equals(CardSynergyBonuses other)
			=> DamageBonus == other.DamageBonus
			&& AttackSpeedBonus == other.AttackSpeedBonus
			&& CriticalChance == other.CriticalChance
			&& MovementSpeed == other.MovementSpeed;

		public override bool Equals(object obj) => obj is CardSynergyBonuses other && Equals(other);

		public override int GetHashCode()
		{
			unchecked
			{
				int hash = 17;
				hash = (hash * 31) + DamageBonus;
				hash = (hash * 31) + AttackSpeedBonus;
				hash = (hash * 31) + CriticalChance;
				hash = (hash * 31) + MovementSpeed;
				return hash;
			}
		}
	}

	// 카드 계열 시너지 세트 규칙 (2세트/4세트/6세트 각성 능력치 보너스)
	public static class CardSynergyRules
	{
		public const int TIER_ONE_THRESHOLD = 2;
		public const int TIER_TWO_THRESHOLD = 4;
		public const int TIER_THREE_THRESHOLD = 6;

		public static int TierForCount(int count)
		{
			if (count >= TIER_THREE_THRESHOLD)
				return 3;
			if (count >= TIER_TWO_THRESHOLD)
				return 2;
			if (count >= TIER_ONE_THRESHOLD)
				return 1;
			return 0;
		}

		public static int CountByKind(IReadOnlyList<CardData> selectedCards, SurvivalUIKind kind)
		{
			if (selectedCards == null)
				return 0;
			int count = 0;
			for (int i = 0; i < selectedCards.Count; i++)
			{
				CardData card = selectedCards[i];
				if (card != null && card.UIKind == kind)
					count++;
			}
			return count;
		}

		public static string KindLabel(SurvivalUIKind kind)
		{
			return kind switch
			{
				SurvivalUIKind.Count => "연쇄",
				SurvivalUIKind.Damage => "강타",
				SurvivalUIKind.Speed => "질풍",
				SurvivalUIKind.Size => "확장",
				SurvivalUIKind.Advanced => "각성",
				_ => "시너지",
			};
		}

		public static CardSynergyBonuses BonusForKindTier(SurvivalUIKind kind, int tier)
		{
			if (tier <= 0)
				return default;

			return kind switch
			{
				SurvivalUIKind.Count => tier >= 3
					? new CardSynergyBonuses(8, 18, 8, 0)
					: tier >= 2
					? new CardSynergyBonuses(0, 10, 4, 0)
					: new CardSynergyBonuses(0, 5, 0, 0),
				SurvivalUIKind.Damage => tier >= 3
					? new CardSynergyBonuses(24, 5, 10, 0)
					: tier >= 2
					? new CardSynergyBonuses(14, 0, 5, 0)
					: new CardSynergyBonuses(6, 0, 0, 0),
				SurvivalUIKind.Speed => tier >= 3
					? new CardSynergyBonuses(6, 14, 5, 16)
					: tier >= 2
					? new CardSynergyBonuses(0, 8, 0, 10)
					: new CardSynergyBonuses(0, 0, 0, 5),
				SurvivalUIKind.Size => tier >= 3
					? new CardSynergyBonuses(16, 5, 8, 10)
					: tier >= 2
					? new CardSynergyBonuses(8, 0, 4, 6)
					: new CardSynergyBonuses(4, 0, 0, 3),
				SurvivalUIKind.Advanced => tier >= 3
					? new CardSynergyBonuses(28, 12, 16, 6)
					: tier >= 2
					? new CardSynergyBonuses(16, 8, 10, 0)
					: new CardSynergyBonuses(8, 0, 6, 0),
				_ => default,
			};
		}

		public static CardSynergyBonuses ComputeTotalBonuses(IReadOnlyList<CardData> selectedCards)
		{
			if (selectedCards == null || selectedCards.Count == 0)
				return default;

			int countNum = 0;
			int damageNum = 0;
			int speedNum = 0;
			int sizeNum = 0;
			int advancedNum = 0;

			for (int i = 0; i < selectedCards.Count; i++)
			{
				CardData card = selectedCards[i];
				if (card == null)
					continue;
				switch (card.UIKind)
				{
					case SurvivalUIKind.Count: countNum++; break;
					case SurvivalUIKind.Damage: damageNum++; break;
					case SurvivalUIKind.Speed: speedNum++; break;
					case SurvivalUIKind.Size: sizeNum++; break;
					case SurvivalUIKind.Advanced: advancedNum++; break;
				}
			}

			CardSynergyBonuses total = default;
			total = Add(total, BonusForKindTier(SurvivalUIKind.Count, TierForCount(countNum)));
			total = Add(total, BonusForKindTier(SurvivalUIKind.Damage, TierForCount(damageNum)));
			total = Add(total, BonusForKindTier(SurvivalUIKind.Speed, TierForCount(speedNum)));
			total = Add(total, BonusForKindTier(SurvivalUIKind.Size, TierForCount(sizeNum)));
			total = Add(total, BonusForKindTier(SurvivalUIKind.Advanced, TierForCount(advancedNum)));
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			if (cfg != null && Math.Abs(cfg.SynergyBonusMultiplier - 1f) > 0.0001f)
			{
				float m = cfg.SynergyBonusMultiplier;
				return new CardSynergyBonuses(
					(int)Math.Round(total.DamageBonus * m),
					(int)Math.Round(total.AttackSpeedBonus * m),
					(int)Math.Round(total.CriticalChance * m),
					(int)Math.Round(total.MovementSpeed * m));
			}
			return total;
		}

		public static bool TryFormatSynergyPreview(CardData candidate, IReadOnlyList<CardData> selectedCards, out string previewText, out bool activatesNewTier)
		{
			previewText = null;
			activatesNewTier = false;
			if (candidate == null)
				return false;

			int before = CountByKind(selectedCards, candidate.UIKind);
			int after = before + 1;
			int beforeTier = TierForCount(before);
			int afterTier = TierForCount(after);
			string label = KindLabel(candidate.UIKind);

			if (afterTier > beforeTier)
			{
				activatesNewTier = true;
				int threshold = afterTier >= 3 ? TIER_THREE_THRESHOLD : afterTier >= 2 ? TIER_TWO_THRESHOLD : TIER_ONE_THRESHOLD;
				string header = afterTier >= 3 ? "시너지 각성!" : "시너지 발동!";
				string bonusSummary = FormatBonusSummary(BonusForKindTier(candidate.UIKind, afterTier));
				previewText = $"{header} {label} {threshold}세트 ({bonusSummary})";
				return true;
			}

			if (after < TIER_THREE_THRESHOLD)
			{
				int nextThreshold = after < TIER_ONE_THRESHOLD ? TIER_ONE_THRESHOLD : after < TIER_TWO_THRESHOLD ? TIER_TWO_THRESHOLD : TIER_THREE_THRESHOLD;
				previewText = $"{label} 시너지 {before} → {after} / {nextThreshold}";
				return true;
			}

			return false;
		}

		public static string FormatBonusSummary(CardSynergyBonuses bonus)
		{
			List<string> parts = new(4);
			if (bonus.DamageBonus > 0)
				parts.Add($"공격력 +{bonus.DamageBonus}%");
			if (bonus.AttackSpeedBonus > 0)
				parts.Add($"공속 +{bonus.AttackSpeedBonus}%");
			if (bonus.CriticalChance > 0)
				parts.Add($"치명 +{bonus.CriticalChance}%");
			if (bonus.MovementSpeed > 0)
				parts.Add($"이속 +{bonus.MovementSpeed}%");
			return string.Join(", ", parts);
		}

		// HUD 및 카드 선택창용 활성 시너지 및 오버클럭 요약 뱃지 문자열
		public static string FormatActiveBadges(IReadOnlyList<CardData> selectedCards, int overclockStacks)
		{
			List<string> parts = new(6);
			SurvivalUIKind[] kinds =
			{
				SurvivalUIKind.Count,
				SurvivalUIKind.Damage,
				SurvivalUIKind.Speed,
				SurvivalUIKind.Size,
				SurvivalUIKind.Advanced,
			};
			for (int i = 0; i < kinds.Length; i++)
			{
				int count = CountByKind(selectedCards, kinds[i]);
				if (TierForCount(count) > 0)
					parts.Add($"{KindLabel(kinds[i])} {count}");
			}
			if (overclockStacks > 0)
				parts.Add($"OC x{overclockStacks}");
			return string.Join(" / ", parts);
		}

		private static CardSynergyBonuses Add(CardSynergyBonuses a, CardSynergyBonuses b)
			=> new(
				a.DamageBonus + b.DamageBonus,
				a.AttackSpeedBonus + b.AttackSpeedBonus,
				a.CriticalChance + b.CriticalChance,
				a.MovementSpeed + b.MovementSpeed);
	}

	// 모든 카드 최대 강화 이후 추가 레벨업의 오버클럭 변환 규칙
	public static class CardOverclockRules
	{
		public const int DAMAGE_BONUS_PER_STACK = 3;
		public const int CRIT_CHANCE_PER_STACK = 2;

		public static CardSynergyBonuses ComputeBonuses(int overclockStacks)
		{
			if (overclockStacks <= 0)
				return default;
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			int dmgPer = cfg != null ? cfg.OverclockDamagePerStack : DAMAGE_BONUS_PER_STACK;
			int critPer = cfg != null ? cfg.OverclockCritPerStack : CRIT_CHANCE_PER_STACK;
			return new CardSynergyBonuses(
				overclockStacks * dmgPer,
				0,
				overclockStacks * critPer,
				0);
		}
	}
}
