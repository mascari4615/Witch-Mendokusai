namespace WitchMendokusai
{
	/// <summary>판이 지금 기다리는 것</summary>
	public enum AugmentDefensePhase
	{
		Build = 0,
		Wave = 1,
		Reward = 2,
		Augment = 3,
		Won = 4,
		Lost = 5,
	}

	public enum AugmentDefenseFamily
	{
		Fire = 0,
		Ice = 1,
		Storm = 2,
	}

	/// <summary>기본 공격의 모양. 피해, 간격, 사거리도 이 묶음 단위</summary>
	public enum AugmentDefenseAttackKind
	{
		Fire = 0,
		Flare = 1,
		Ice = 2,
		Frost = 3,
		Storm = 4,
		Spark = 5,
	}

	/// <summary>유닛마다 하나뿐인 능력. 수치는 <see cref="AugmentDefenseSkillDefinition"/></summary>
	public enum AugmentDefenseSkillKind
	{
		/// <summary>기본 공격이 곧 능력 (범위 화상, 연쇄 번개)</summary>
		None = 0,
		HuntBurning = 1,
		FreezeTarget = 2,
		FrostGround = 3,
		BreakArmor = 4,
		FireGround = 5,
		MarkVulnerable = 6,
		PushBack = 7,
		AllyAura = 8,
		FreezeArea = 9,
		HuntArmored = 10,
		FireFan = 11,
		KillFrenzy = 12,
		EarnGold = 13,
		HealOnKill = 14,
		Soak = 15,
		ChaseWounded = 16,
		Stitch = 17,
	}

	public enum AugmentDefenseAugmentKind
	{
		Embers = 0,
		Wildfire = 1,
		Shatter = 2,
		Permafrost = 3,
		Conduct = 4,
		Chain = 5,
		Echo = 6,
		Haste = 7,
		Reach = 8,
		Execute = 9,
		Meteor = 10,
		Greed = 11,
		Interest = 12,
		Overload = 13,
		Reserve = 14,
	}

	public enum AugmentDefenseEnemyKind
	{
		Normal = 0,
		Fast = 1,
		Armored = 2,
		Boss = 3,
	}

	public enum AugmentDefenseDamageKind
	{
		Normal = 0,
		Fire = 1,
		Ice = 2,
		Storm = 3,
		Burn = 4,
		Thread = 5,
	}

	/// <summary>배치가 거절된 까닭. 문장은 화면이 붙임</summary>
	public enum AugmentDefensePlacementFailure
	{
		None = 0,
		NotBuildPhase = 1,
		RepositionUsed = 2,
		UnknownPiece = 3,
		OutsideField = 4,
		OnRoad = 5,
		OnObstacle = 6,
		OverlapsTerrain = 7,
		PondUnderUnit = 8,
		OverlapsUnit = 9,
		OnPond = 10,
		UnevenGround = 11,
	}

	/// <summary>화면이 그릴 순간 연출의 모양</summary>
	public enum AugmentDefenseEffectKind
	{
		Bolt = 0,
		Lightning = 1,
		Ring = 2,
		Pop = 3,
		Ground = 4,
		Mark = 5,
		Halo = 6,
		Moon = 7,
		Fan = 8,
		Stitch = 9,
		Leak = 10,
	}
}
