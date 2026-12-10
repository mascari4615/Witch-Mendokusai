namespace WitchMendokusai
{
	public readonly struct DollTraitPassiveSpec
	{
		public readonly int DollId;
		public readonly string Name;
		public readonly string Description;
		public readonly int DamageBonus;
		public readonly int AttackSpeedBonus;
		public readonly int CriticalChance;
		public readonly int MovementSpeed;
		public readonly float LuckBonus;

		public DollTraitPassiveSpec(int dollId, string name, string description, int damageBonus, int attackSpeedBonus, int criticalChance, int movementSpeed, float luckBonus)
		{
			DollId = dollId;
			Name = name;
			Description = description;
			DamageBonus = damageBonus;
			AttackSpeedBonus = attackSpeedBonus;
			CriticalChance = criticalChance;
			MovementSpeed = movementSpeed;
			LuckBonus = luckBonus;
		}
	}

	// 서바이벌 던전 캐릭터(인형)별 고유 특성 패시브 정의 규칙
	public static class DollTraitPassiveRules
	{
		private static readonly DollTraitPassiveSpec defaultSpec = new(
			0,
			"균형의 마법",
			"공격력 +5%, 이동속도 +5%",
			5, 0, 0, 5, 0f);

		public static DollTraitPassiveSpec ResolveForDollId(int dollId)
		{
			return dollId switch
			{
				0 => new DollTraitPassiveSpec(0, "느긋한 집중", "치명타 +10%, 행운 +0.25", 0, 0, 10, 0, 0.25f),
				1 => new DollTraitPassiveSpec(1, "연쇄 영창", "공격 속도 +15%, 이동속도 +5%", 0, 15, 0, 5, 0f),
				2 => new DollTraitPassiveSpec(2, "폭발 마력", "공격력 +15%, 치명타 +5%", 15, 0, 5, 0, 0f),
				3 => new DollTraitPassiveSpec(3, "신속 돌파", "이동속도 +15%, 공격 속도 +8%", 0, 8, 0, 15, 0f),
				_ => defaultSpec,
			};
		}
	}
}
