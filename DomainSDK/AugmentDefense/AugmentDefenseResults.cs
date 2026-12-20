using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>라운드 보상 한 장. 유닛 아니면 골드</summary>
	public sealed class AugmentDefenseReward
	{
		public AugmentDefenseReward(AugmentDefenseUnitDefinition unit, int gold)
		{
			Unit = unit;
			Gold = gold;
		}

		/// <summary>골드 보상이면 null</summary>
		public AugmentDefenseUnitDefinition Unit { get; }
		public int Gold { get; }
	}

	public sealed class AugmentDefenseUnitResult
	{
		public AugmentDefenseUnitResult(AugmentDefenseUnitDefinition unit, double damage, int kills)
		{
			Unit = unit;
			Damage = damage;
			Kills = kills;
		}

		public AugmentDefenseUnitDefinition Unit { get; }
		public double Damage { get; }
		public int Kills { get; }
	}

	public sealed class AugmentDefenseRoundResult
	{
		public AugmentDefenseRoundResult(int wave, int kills, int leaks, int livesLost, double seconds, IReadOnlyList<AugmentDefenseUnitResult> units)
		{
			Wave = wave;
			Kills = kills;
			Leaks = leaks;
			LivesLost = livesLost;
			Seconds = seconds;
			Units = units;
		}

		public int Wave { get; }
		public int Kills { get; }
		public int Leaks { get; }
		/// <summary>막는 동안 회복한 만큼 줄어듦</summary>
		public int LivesLost { get; }
		public double Seconds { get; }
		public IReadOnlyList<AugmentDefenseUnitResult> Units { get; }
	}
}
