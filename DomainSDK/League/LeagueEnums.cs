namespace WitchMendokusai
{
	// 자산과 세이브에 번호로 남음. 값은 뒤에만 더함

	public enum LeagueElement
	{
		Fire = 0,
		Nature = 1,
		Ice = 2,
	}

	public enum LeagueRole
	{
		Guard = 0,
		Striker = 1,
		Healer = 2,
	}

	// 번호 순서가 곧 여러 상태 중 먼저 소모하거나 지울 순서
	public enum LeagueStatusKind
	{
		Burn = 0,
		Poison = 1,
		Slow = 2,
	}

	public enum LeagueSkillEffect
	{
		/// <summary>바로 때림</summary>
		Attack = 0,
		/// <summary>때리고 상태를 남김</summary>
		Inflict = 1,
		/// <summary>대상의 상태 하나를 터뜨려 때림. 상태가 있는 적만 대상</summary>
		Burst = 2,
		/// <summary>다음 직접 피해 한 번을 줄임</summary>
		Shield = 3,
		Heal = 4,
		/// <summary>상태 하나를 지움</summary>
		Cleanse = 5,
	}

	/// <summary>작전 한 줄을 언제 쓸지</summary>
	public enum LeagueCondition
	{
		Always = 0,
		AllyLow = 1,
		SelfLow = 2,
		EnemyStatus = 3,
		EnemyLow = 4,
		Never = 5,
	}

	/// <summary>대상 후보가 여럿일 때 누구부터. 같으면 체력 비율이 낮은 쪽, 그다음 출전 순서</summary>
	public enum LeagueTargetPriority
	{
		Weakest = 0,
		FrontRow = 1,
		Healer = 2,
		Advantage = 3,
	}

	public enum LeagueEventKind
	{
		/// <summary>행동 전에 화상이나 중독으로 잃은 체력</summary>
		StatusDamage = 0,
		Attack = 1,
		/// <summary>보호, 회복, 정화</summary>
		Support = 2,
		End = 3,
	}

	/// <summary>작전 한 줄을 검사한 결과. 복기에서 왜 이 기술이 안 나갔는지를 보이는 값</summary>
	public enum LeaguePlanVerdict
	{
		ConditionMissed = 0,
		NoTarget = 1,
		ChargeShort = 2,
		Chosen = 3,
	}

	public enum LeagueOutcome
	{
		Draw = 0,
		HomeWin = 1,
		AwayWin = 2,
	}
}
