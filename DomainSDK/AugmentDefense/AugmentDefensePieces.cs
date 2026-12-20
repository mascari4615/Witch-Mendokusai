namespace WitchMendokusai
{
	/// <summary>영입한 유닛. 아직 안 놓았으면 <see cref="Plan"/> 이 비어 있음</summary>
	public sealed class AugmentDefenseUnit
	{
		public AugmentDefenseUnit(int id, AugmentDefenseUnitDefinition definition, int spent)
		{
			Id = id;
			Definition = definition;
			Spent = spent;
		}

		public int Id { get; }
		public AugmentDefenseUnitDefinition Definition { get; }
		public int Level { get; internal set; } = 1;
		public int Spent { get; internal set; }
		public AugmentDefensePlan Plan { get; internal set; }
		public AugmentDefensePoint Position => Plan.Center;

		public double Cooldown { get; internal set; }
		public int Shots { get; internal set; }
		public int SkillCasts { get; internal set; }
		public double RoundDamage { get; internal set; }
		public int RoundKills { get; internal set; }

		/// <summary>처치 가속 중첩</summary>
		internal int Frenzy { get; set; }
		internal int Earned { get; set; }
		internal int Heals { get; set; }
		internal bool IsQuickReady { get; set; }

		internal void ResetRound()
		{
			RoundDamage = 0;
			RoundKills = 0;
			Shots = 0;
			SkillCasts = 0;
			Frenzy = 0;
			Earned = 0;
			Heals = 0;
			IsQuickReady = false;
		}
	}

	public sealed class AugmentDefenseTerrain
	{
		public AugmentDefenseTerrain(int id, AugmentDefenseTerrainDefinition definition, AugmentDefensePlan plan)
		{
			Id = id;
			Definition = definition;
			Plan = plan;
		}

		public int Id { get; }
		public AugmentDefenseTerrainDefinition Definition { get; }
		public AugmentDefensePlan Plan { get; }
	}

	public sealed class AugmentDefenseEnemy
	{
		public AugmentDefenseEnemy(int id, AugmentDefenseEnemyDefinition definition, double health, AugmentDefensePoint position)
		{
			Id = id;
			Definition = definition;
			Health = health;
			MaxHealth = health;
			Position = position;
		}

		public int Id { get; }
		public AugmentDefenseEnemyDefinition Definition { get; }
		public AugmentDefensePoint Position { get; internal set; }
		public double Traveled { get; internal set; }
		public double Health { get; internal set; }
		public double MaxHealth { get; }
		public bool IsDead { get; internal set; }
		public bool IsBoss => Definition.Kind == AugmentDefenseEnemyKind.Boss;
		public bool IsArmored => Definition.Kind == AugmentDefenseEnemyKind.Armored;

		public double Burn { get; internal set; }
		public double BurnPower { get; internal set; }
		public double Slow { get; internal set; }
		public double Freeze { get; internal set; }

		// 아래 다섯은 "언제까지" (판 시간, 초)
		public double ArmorBreakUntil { get; internal set; }
		public double VulnerableUntil { get; internal set; }
		public double WetUntil { get; internal set; }
		public double BloodUntil { get; internal set; }
		public double StitchUntil { get; internal set; }

		internal int BurnSourceId { get; set; }
		internal int IceHits { get; set; }
		internal double VulnerablePower { get; set; }
		internal double WetPower { get; set; }
		internal int BloodOwnerId { get; set; }
		internal int StitchOwnerId { get; set; }
		internal double StitchPower { get; set; }
		internal int KillerId { get; set; }
		public int StitchPartnerId { get; internal set; }
	}

	/// <summary>바닥에 남는 장판</summary>
	public sealed class AugmentDefenseZone
	{
		internal AugmentDefenseFamily Family { get; set; }
		internal AugmentDefensePoint Center { get; set; }
		internal double Radius { get; set; }
		internal double Life { get; set; }
		internal double Power { get; set; }
		internal int SourceId { get; set; }
		internal double Clock { get; set; }
		internal AugmentDefenseEffect Effect { get; set; }
	}

	/// <summary>규칙이 화면에 알리는 순간. 규칙은 이 값을 다시 읽지 않음</summary>
	public sealed class AugmentDefenseEffect
	{
		public AugmentDefenseEffectKind Kind { get; internal set; }
		/// <summary>속성 색이 없는 연출이면 비어 있음</summary>
		public AugmentDefenseFamily? Family { get; internal set; }
		public AugmentDefensePoint From { get; internal set; }
		public AugmentDefensePoint To { get; internal set; }
		public double Radius { get; internal set; }
		public double Life { get; internal set; }
		public double TimeLeft { get; internal set; }
		public int SourceUnitId { get; internal set; }
		public int SourceEnemyId { get; internal set; }
		public int TargetEnemyId { get; internal set; }
		public int Amount { get; internal set; }
	}
}
