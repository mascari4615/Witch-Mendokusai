using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	public enum CurseContractId
	{
		GlassCannon = 0,
		GreedShackle = 1,
		BerserkerBlood = 2,
		HyperHaste = 3,
	}

	public readonly struct CurseContractSpec
	{
		public readonly CurseContractId Id;
		public readonly string Name;
		public readonly string RiskText;
		public readonly string RewardText;
		public readonly int MaxHpPenaltyPercent;
		public readonly int DamageBonusPercent;
		public readonly float ExpMultiplier;
		public readonly float EnemySpeedMultiplier;

		public CurseContractSpec(CurseContractId id, string name, string riskText, string rewardText, int maxHpPenaltyPercent, int damageBonusPercent, float expMultiplier, float enemySpeedMultiplier)
		{
			Id = id;
			Name = name;
			RiskText = riskText;
			RewardText = rewardText;
			MaxHpPenaltyPercent = maxHpPenaltyPercent;
			DamageBonusPercent = damageBonusPercent;
			ExpMultiplier = expMultiplier;
			EnemySpeedMultiplier = enemySpeedMultiplier;
		}
	}

	// 하이리스크 하이리턴 저주 카드 계약 규칙
	public static class CurseContractRules
	{
		public static CurseContractSpec SpecOf(CurseContractId id)
		{
			return id switch
			{
				CurseContractId.GlassCannon => new CurseContractSpec(id, "유리 대포의 서약", "최대 체력 -20%", "최종 피해 +40%", 20, 40, 1.0f, 1.0f),
				CurseContractId.GreedShackle => new CurseContractSpec(id, "탐욕의 족쇄", "적 이동속도 +25%", "경험치 획득 2배", 0, 0, 2.0f, 1.25f),
				CurseContractId.BerserkerBlood => new CurseContractSpec(id, "광전사의 피", "최대 체력 -30%", "최종 피해 +60%", 30, 60, 1.15f, 1.10f),
				_ => new CurseContractSpec(CurseContractId.HyperHaste, "고속 지옥", "적 이동속도 +35%", "피해 +30%, 경험치 +50%", 0, 30, 1.5f, 1.35f),
			};
		}
	}

	public enum RunRelicId
	{
		ThunderDash = 0,
		CritCooldown = 1,
		VampiricRing = 2,
		GoldenMagnet = 3,
		BerserkHeart = 4,
		ChronoLens = 5,
	}

	public readonly struct RunRelicSpec
	{
		public readonly RunRelicId Id;
		public readonly string Name;
		public readonly string EffectText;
		public readonly int DamageBonus;
		public readonly int AttackSpeedBonus;
		public readonly int CriticalChance;
		public readonly int MovementSpeed;

		public RunRelicSpec(RunRelicId id, string name, string effectText, int damageBonus, int attackSpeedBonus, int criticalChance, int movementSpeed)
		{
			Id = id;
			Name = name;
			EffectText = effectText;
			DamageBonus = damageBonus;
			AttackSpeedBonus = attackSpeedBonus;
			CriticalChance = criticalChance;
			MovementSpeed = movementSpeed;
		}
	}

	// 보스 및 도전 보상으로 획득하는 규칙 변형 유물 슬롯 관리
	public sealed class RunRelicInventory
	{
		public const int MAX_RELIC_SLOTS = 6;
		private readonly List<RunRelicId> owned = new(MAX_RELIC_SLOTS);

		public IReadOnlyList<RunRelicId> Owned => owned;

		public void Clear() => owned.Clear();

		public bool Has(RunRelicId id) => owned.Contains(id);

		public bool TryAcquire(RunRelicId id)
		{
			if (owned.Count >= MAX_RELIC_SLOTS || owned.Contains(id))
				return false;
			owned.Add(id);
			return true;
		}

		public CardSynergyBonuses ComputeTotalBonuses()
		{
			int dmg = 0;
			int atkSpd = 0;
			int crit = 0;
			int move = 0;
			for (int i = 0; i < owned.Count; i++)
			{
				RunRelicSpec spec = SpecOf(owned[i]);
				dmg += spec.DamageBonus;
				atkSpd += spec.AttackSpeedBonus;
				crit += spec.CriticalChance;
				move += spec.MovementSpeed;
			}
			return new CardSynergyBonuses(dmg, atkSpd, crit, move);
		}

		public static RunRelicSpec SpecOf(RunRelicId id)
		{
			return id switch
			{
				RunRelicId.ThunderDash => new RunRelicSpec(id, "번개 대시 부적", "이동속도 +12%, 공격 속도 +10%", 0, 10, 0, 12),
				RunRelicId.CritCooldown => new RunRelicSpec(id, "치명 시계", "치명타 +15%, 공격 속도 +12%", 0, 12, 15, 0),
				RunRelicId.VampiricRing => new RunRelicSpec(id, "흡혈의 반지", "공격력 +15%, 치명타 +8%", 15, 0, 8, 0),
				RunRelicId.GoldenMagnet => new RunRelicSpec(id, "황금 자석", "이동속도 +10%, 공격력 +8%", 8, 0, 0, 10),
				RunRelicId.BerserkHeart => new RunRelicSpec(id, "광전 심장", "공격력 +25%, 공격 속도 +10%", 25, 10, 0, 0),
				_ => new RunRelicSpec(RunRelicId.ChronoLens, "시간 왜곡 렌즈", "공격 속도 +20%, 치명타 +10%", 0, 20, 10, 0),
			};
		}
	}
}
