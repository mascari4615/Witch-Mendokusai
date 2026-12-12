using System;
using System.Collections.Generic;
using UnityEngine;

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
		public const float TARGET_COOLDOWN_SECONDS = 1.5f;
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
		public static bool TryResolve(UnitStatusType applied, int activeMask, out ElementalReactionSpec reaction)
		{
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float ovRadius = cfg != null ? cfg.OverloadRadius : 3.0f;
			float ovPct = cfg != null ? cfg.OverloadMaxHpPercent : 0.06f;
			int ovMin = cfg != null ? cfg.OverloadMinDamage : 15;
			float shPct = cfg != null ? cfg.ShatterMaxHpPercent : 0.08f;
			int shMin = cfg != null ? cfg.ShatterMinDamage : 20;
			float coRadius = cfg != null ? cfg.CorrosionRadius : 2.2f;
			float coPct = cfg != null ? cfg.CorrosionMaxHpPercent : 0.05f;
			int coMin = cfg != null ? cfg.CorrosionMinDamage : 12;

			if (applied == UnitStatusType.Burn && HasBit(activeMask, UnitStatusType.Shock))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Overload, UnitStatusType.Shock, ovRadius, ovPct, ovMin);
				return true;
			}
			if (applied == UnitStatusType.Shock && HasBit(activeMask, UnitStatusType.Burn))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Overload, UnitStatusType.Burn, ovRadius, ovPct, ovMin);
				return true;
			}
			if (applied == UnitStatusType.Freeze && HasBit(activeMask, UnitStatusType.Bleed))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Shatter, UnitStatusType.Bleed, 0f, shPct, shMin);
				return true;
			}
			if (applied == UnitStatusType.Bleed && HasBit(activeMask, UnitStatusType.Freeze))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Shatter, UnitStatusType.Freeze, 0f, shPct, shMin);
				return true;
			}
			if (applied == UnitStatusType.Poison && HasBit(activeMask, UnitStatusType.Mark))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Corrosion, UnitStatusType.Mark, coRadius, coPct, coMin);
				return true;
			}
			if (applied == UnitStatusType.Mark && HasBit(activeMask, UnitStatusType.Poison))
			{
				reaction = new ElementalReactionSpec(ElementalReactionType.Corrosion, UnitStatusType.Poison, coRadius, coPct, coMin);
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
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float bossScale = cfg != null ? cfg.ElementalBossRatio : 0.25f;
			float ratio = isBoss ? maxHpPercent * bossScale : maxHpPercent;
			int scaled = (int)Math.Round(Math.Max(0, targetMaxHp) * ratio);
			return Math.Max(minDamage, scaled);
		}

		private static bool HasBit(int mask, UnitStatusType type)
			=> (mask & StatusDetonationRules.Bit(type)) != 0;
	}
}
