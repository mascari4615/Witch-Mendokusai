using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	public enum WeaponEvolutionBranch
	{
		AreaControl = 0,
		BossExecution = 1,
	}

	// 무기 2갈래 진화 분기 보너스 규칙 (광역 제압형 vs 단일 보스 극딜형)
	public static class WeaponEvolutionBranchRules
	{
		public static CardSynergyBonuses BonusOf(WeaponEvolutionBranch branch) => branch switch
		{
			WeaponEvolutionBranch.AreaControl => new CardSynergyBonuses(15, 20, 0, 10),
			_ => new CardSynergyBonuses(35, 0, 20, 0),
		};
	}

	// 도감 처치 및 누적 피해 마스터리 영구 보너스 규칙
	public static class BestiaryMasteryRules
	{
		public static int TierForKills(int totalKills)
		{
			if (totalKills >= 10000) return 4;
			if (totalKills >= 2500) return 3;
			if (totalKills >= 500) return 2;
			if (totalKills >= 100) return 1;
			return 0;
		}

		public static int PermanentDamageBonusPercent(int totalKills)
			=> TierForKills(totalKills) * 2;
	}

	public enum RunPotionType
	{
		EmergencyInvincibility = 0,
		BerserkElixir = 1,
		InstantMagnet = 2,
	}

	// 던전 지참 연금술 포션 슬롯 (최대 2칸)
	public sealed class RunPotionBelt
	{
		public const int MAX_SLOTS = 2;
		private readonly RunPotionType?[] slots = new RunPotionType?[MAX_SLOTS];

		public bool Equip(int slotIndex, RunPotionType type)
		{
			if (slotIndex < 0 || slotIndex >= MAX_SLOTS)
				return false;
			slots[slotIndex] = type;
			return true;
		}

		public bool TryConsume(int slotIndex, out RunPotionType type)
		{
			if (slotIndex < 0 || slotIndex >= MAX_SLOTS || slots[slotIndex].HasValue == false)
			{
				type = default;
				return false;
			}
			type = slots[slotIndex].Value;
			slots[slotIndex] = null;
			return true;
		}

		public int RemainingCount
		{
			get
			{
				int count = 0;
				for (int i = 0; i < MAX_SLOTS; i++)
					if (slots[i].HasValue)
						count++;
				return count;
			}
		}
	}

	// 캐릭터별 3단계/2갈래 특성 트리 투자 보너스 계산
	public static class DollTraitTreeRules
	{
		public const int MAX_RANK = 3;

		public static CardSynergyBonuses ComputeTreeBonus(int offensiveRank, int agilityRank)
		{
			int off = Math.Max(0, Math.Min(MAX_RANK, offensiveRank));
			int agi = Math.Max(0, Math.Min(MAX_RANK, agilityRank));
			return new CardSynergyBonuses(off * 6, agi * 5, off * 4, agi * 4);
		}
	}

	public enum UpgradePresetKind
	{
		Offense = 0,
		Survival = 1,
		Farming = 2,
	}

	// 영구 강화 프리셋 분배 및 무료 초기화 환급 계산
	public static class UpgradePresetRules
	{
		public static int TotalRefundGold(IReadOnlyList<int> spentCosts)
		{
			if (spentCosts == null)
				return 0;
			int total = 0;
			for (int i = 0; i < spentCosts.Count; i++)
				total += Math.Max(0, spentCosts[i]);
			return total;
		}

		public static float OffenseAllocationRatio(UpgradePresetKind kind) => kind switch
		{
			UpgradePresetKind.Offense => 0.70f,
			UpgradePresetKind.Survival => 0.25f,
			_ => 0.35f,
		};
	}

	public enum NpcSupportEffectType
	{
		HealDrop = 0,
		BarrageStrike = 1,
		ShieldBarrier = 2,
	}

	// 구출한 NPC의 던전 1회 지원 효과 규칙
	public static class NpcSupportRules
	{
		public static NpcSupportEffectType EffectForNpcId(int npcId)
		{
			int idx = Math.Abs(npcId) % 3;
			return idx switch
			{
				0 => NpcSupportEffectType.HealDrop,
				1 => NpcSupportEffectType.BarrageStrike,
				_ => NpcSupportEffectType.ShieldBarrier,
			};
		}
	}
}
