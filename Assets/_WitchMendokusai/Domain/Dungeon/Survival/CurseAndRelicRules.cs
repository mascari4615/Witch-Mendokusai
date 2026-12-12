using System.Collections.Generic;

namespace WitchMendokusai
{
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

	// 보스 처치 보상으로 획득하는 유물 슬롯 관리 (완화된 실전 수치)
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
				RunRelicId.ThunderDash => new RunRelicSpec(id, "번개 대시 부적", "이동속도 +6%, 공격 속도 +5%", 0, 5, 0, 6),
				RunRelicId.CritCooldown => new RunRelicSpec(id, "치명 시계", "치명타 +6%, 공격 속도 +5%", 0, 5, 6, 0),
				RunRelicId.VampiricRing => new RunRelicSpec(id, "흡혈의 반지", "공격력 +7%, 치명타 +4%", 7, 0, 4, 0),
				RunRelicId.GoldenMagnet => new RunRelicSpec(id, "황금 자석", "이동속도 +5%, 공격력 +5%", 5, 0, 0, 5),
				RunRelicId.BerserkHeart => new RunRelicSpec(id, "광전 심장", "공격력 +10%, 공격 속도 +5%", 10, 5, 0, 0),
				_ => new RunRelicSpec(RunRelicId.ChronoLens, "시간 왜곡 렌즈", "공격 속도 +8%, 치명타 +5%", 0, 8, 5, 0),
			};
		}
	}
}
