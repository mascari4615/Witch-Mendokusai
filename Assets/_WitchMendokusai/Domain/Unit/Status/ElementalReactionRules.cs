using System;

namespace WitchMendokusai
{
	public enum ElementalReactionType
	{
		None = 0,
		Overload = 1,
		Shatter = 2,
		Corrosion = 3,
	}

	public readonly struct ElementalReactionSpec
	{
		public readonly ElementalReactionType Type;
		public readonly UnitStatusType ConsumedPartner;
		public readonly float Radius;
		public readonly float MaxHpPercent;
		public readonly int MinDamage;

		public ElementalReactionSpec(ElementalReactionType type, UnitStatusType consumedPartner, float radius, float maxHpPercent, int minDamage)
		{
			Type = type;
			ConsumedPartner = consumedPartner;
			Radius = radius;
			MaxHpPercent = maxHpPercent;
			MinDamage = minDamage;
		}
	}

	// 상태이상 조합 원소 반응 연쇄 규칙 (과부하, 파쇄, 부식)
	public static class ElementalReactionRules
	{
		public static bool TryResolve(UnitStatusType applied, int activeMask, out ElementalReactionSpec reaction)
		{
			if (applied == UnitStatusType.Burn && HasBit(activeMask, UnitStatusType.Shock))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Overload, UnitStatusType.Shock, 3.0f, 0.06f, 15);
				return true;
			}
			if (applied == UnitStatusType.Shock && HasBit(activeMask, UnitStatusType.Burn))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Overload, UnitStatusType.Burn, 3.0f, 0.06f, 15);
				return true;
			}
			if (applied == UnitStatusType.Freeze && HasBit(activeMask, UnitStatusType.Bleed))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Shatter, UnitStatusType.Bleed, 0f, 0.08f, 20);
				return true;
			}
			if (applied == UnitStatusType.Bleed && HasBit(activeMask, UnitStatusType.Freeze))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Shatter, UnitStatusType.Freeze, 0f, 0.08f, 20);
				return true;
			}
			if (applied == UnitStatusType.Poison && HasBit(activeMask, UnitStatusType.Mark))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Corrosion, UnitStatusType.Mark, 2.2f, 0.05f, 12);
				return true;
			}
			if (applied == UnitStatusType.Mark && HasBit(activeMask, UnitStatusType.Poison))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Corrosion, UnitStatusType.Poison, 2.2f, 0.05f, 12);
				return true;
			}

			reaction = default;
			return false;
		}

		public static string LabelOf(ElementalReactionType type) => type switch
		{
			ElementalReactionType.Overload => "과부하!",
			ElementalReactionType.Shatter => "파쇄!",
			ElementalReactionType.Corrosion => "부식!",
			_ => string.Empty,
		};

		public static int ComputeDamage(int targetMaxHp, float maxHpPercent, int minDamage, bool isBoss)
		{
			float ratio = isBoss ? maxHpPercent * 0.25f : maxHpPercent;
			int scaled = (int)Math.Round(Math.Max(0, targetMaxHp) * ratio);
			return Math.Max(minDamage, scaled);
		}

		private static bool HasBit(int mask, UnitStatusType type)
			=> (mask & StatusDetonationRules.Bit(type)) != 0;
	}
}
