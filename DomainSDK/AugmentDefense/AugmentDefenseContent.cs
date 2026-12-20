using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>
	/// 한 판의 자료 전부. 규칙 코드는 여기 적힌 값만 읽고 자기 숫자를 두지 않음.
	/// 게임과 시험이 같은 자료 파일을 읽음
	/// </summary>
	public sealed class AugmentDefenseContent
	{
		public AugmentDefenseRules Rules { get; set; } = new();
		public AugmentDefenseFieldDefinition Field { get; set; } = new();
		public List<AugmentDefenseAttackDefinition> Attacks { get; set; } = new();
		public List<AugmentDefenseEnemyDefinition> Enemies { get; set; } = new();
		public List<AugmentDefenseSynergyDefinition> Synergies { get; set; } = new();
		public List<AugmentDefenseAugmentDefinition> Augments { get; set; } = new();
		public List<AugmentDefenseTerrainDefinition> Terrains { get; set; } = new();

		/// <summary>순서가 상점 추첨 순서. 같은 씨앗의 판을 지키려면 새 유닛은 끝에 더함</summary>
		public List<AugmentDefenseUnitDefinition> Units { get; set; } = new();

		public AugmentDefenseUnitDefinition Unit(string id) => Units.Find(unit => unit.Id == id);
		public AugmentDefenseTerrainDefinition Terrain(string id) => Terrains.Find(terrain => terrain.Id == id);
		public AugmentDefenseAttackDefinition Attack(AugmentDefenseAttackKind kind) => Attacks.Find(attack => attack.Kind == kind);
		public AugmentDefenseEnemyDefinition Enemy(AugmentDefenseEnemyKind kind) => Enemies.Find(enemy => enemy.Kind == kind);
		public AugmentDefenseSynergyDefinition Synergy(AugmentDefenseFamily family) => Synergies.Find(synergy => synergy.Family == family);
		public AugmentDefenseAugmentDefinition Augment(AugmentDefenseAugmentKind kind) => Augments.Find(augment => augment.Kind == kind);

		public double DamageOf(AugmentDefenseUnitDefinition unit, int level) =>
			Attack(unit.Attack).Damage * (Rules.CostDamageBase + (unit.Cost * Rules.CostDamageStep)) * Math.Pow(Rules.LevelDamage, level - 1);
	}

	public sealed class AugmentDefenseRules
	{
		public int StartGold { get; set; }
		public int MaxLives { get; set; }
		public int ShopSize { get; set; }
		public int RerollCost { get; set; }
		/// <summary>비용별 상점 등장 무게. 0번은 안 씀</summary>
		public List<double> ShopCostWeights { get; set; } = new();
		public double SellRatio { get; set; }
		public int MaxLevel { get; set; }
		public int RepositionsPerWave { get; set; }

		public int WaveIncome { get; set; }
		public int RewardGold { get; set; }
		public int RewardUnitCount { get; set; }
		public int AugmentChoiceCount { get; set; }

		public double LevelDamage { get; set; }
		public double LevelBurn { get; set; }
		public double CostDamageBase { get; set; }
		public double CostDamageStep { get; set; }

		/// <summary>한 걸음의 가장 긴 시간 (초). 프레임이 밀려도 적이 길을 건너뛰지 않음</summary>
		public double MaxStep { get; set; }
		public double SpawnInterval { get; set; }
		public int WaveEnemyBase { get; set; }
		public int WaveEnemyStep { get; set; }
		public double EnemyHealth { get; set; }
		public double EnemyHealthGrowth { get; set; }
		public int BossEvery { get; set; }
		public int FastEvery { get; set; }
		/// <summary>중갑과 빠른 적을 섞는 주기 (몇 마리마다)</summary>
		public int MixEvery { get; set; }

		public double BurnDuration { get; set; }
		public double SlowFactor { get; set; }
		public double ZoneTick { get; set; }
		public double ZoneSlow { get; set; }
		public double ZoneBurn { get; set; }
		public double ZoneHit { get; set; }
		public int ZonesPerUnit { get; set; }
		public double ChainRange { get; set; }
		public double ChainFalloff { get; set; }

		/// <summary>라운드 목록. 길이가 곧 판의 길이</summary>
		public List<AugmentDefenseWaveDefinition> Waves { get; set; } = new();
	}

	public sealed class AugmentDefenseWaveDefinition
	{
		public double HealthScale { get; set; } = 1;
		/// <summary>막은 뒤 여는 선택. 보상 또는 증강</summary>
		public AugmentDefensePhase After { get; set; } = AugmentDefensePhase.Reward;
	}

	public sealed class AugmentDefenseFieldDefinition
	{
		public double CellSize { get; set; }
		public int Columns { get; set; }
		public int Rows { get; set; }
		public double RoadHalfWidth { get; set; }
		public List<AugmentDefensePoint> Path { get; set; } = new();
		public List<AugmentDefenseObstacle> Obstacles { get; set; } = new();
	}

	public struct AugmentDefensePoint
	{
		public double X { get; set; }
		public double Y { get; set; }

		public AugmentDefensePoint(double x, double y)
		{
			X = x;
			Y = y;
		}

		public static double Distance(AugmentDefensePoint first, AugmentDefensePoint second)
		{
			double deltaX = first.X - second.X;
			double deltaY = first.Y - second.Y;
			return Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
		}
	}

	public sealed class AugmentDefenseObstacle
	{
		public double X { get; set; }
		public double Y { get; set; }
		public double Radius { get; set; }
	}

	/// <summary>격자 한 칸</summary>
	public struct AugmentDefenseCell : IEquatable<AugmentDefenseCell>
	{
		public int Column { get; set; }
		public int Row { get; set; }

		public AugmentDefenseCell(int column, int row)
		{
			Column = column;
			Row = row;
		}

		public bool Equals(AugmentDefenseCell other) => Column == other.Column && Row == other.Row;
		public override bool Equals(object other) => other is AugmentDefenseCell cell && Equals(cell);
		public override int GetHashCode() => (Column * 397) ^ Row;
	}

	public sealed class AugmentDefenseAttackDefinition
	{
		public AugmentDefenseAttackKind Kind { get; set; }
		public double Damage { get; set; }
		public double Interval { get; set; }
		public double Range { get; set; }
		/// <summary>착탄 반경. 0 이면 대상 하나</summary>
		public double Radius { get; set; }
		public double Burn { get; set; }
		/// <summary>불붙은 대상에게 곱하는 값</summary>
		public double BurningMultiplier { get; set; } = 1;
		public double Slow { get; set; }
		public int ChainCount { get; set; }
	}

	public sealed class AugmentDefenseEnemyDefinition
	{
		public AugmentDefenseEnemyKind Kind { get; set; }
		public double HealthScale { get; set; }
		public double Speed { get; set; }
		public int LeakDamage { get; set; }
		public double ArmorFactor { get; set; } = 1;
		public double PushFactor { get; set; } = 1;
	}

	public sealed class AugmentDefenseSynergyDefinition
	{
		public AugmentDefenseFamily Family { get; set; }
		public string Name { get; set; }
		public string Description { get; set; }
		public int FirstCount { get; set; }
		public int SecondCount { get; set; }
		public int Every { get; set; }
		public double Radius { get; set; }
		public double Duration { get; set; }
		public double BossDuration { get; set; }
		/// <summary>두 번째 단계의 세기</summary>
		public double SecondPower { get; set; }
	}

	public sealed class AugmentDefenseAugmentDefinition
	{
		public AugmentDefenseAugmentKind Kind { get; set; }
		public string Name { get; set; }
		public string Tag { get; set; }
		public string Description { get; set; }
		public double Power { get; set; }
		public double Penalty { get; set; } = 1;
		public double Radius { get; set; }
		public double Duration { get; set; }
		public double BossDuration { get; set; }
		public int Every { get; set; }
		public int Count { get; set; }
		public int Cap { get; set; }
	}

	public sealed class AugmentDefenseSkillDefinition
	{
		public AugmentDefenseSkillKind Kind { get; set; }
		public string Name { get; set; }
		public string Role { get; set; }
		public string Description { get; set; }
		/// <summary>몇 번 공격마다 발동하나. 0 이면 늘 적용</summary>
		public int Every { get; set; }
		public double Power { get; set; }
		public double UpgradedPower { get; set; }
		public double Radius { get; set; }
		public double Duration { get; set; }
		public double BossDuration { get; set; }
		public double Push { get; set; }
		public double Burn { get; set; }
		public double Slow { get; set; }
		/// <summary>부채꼴의 절반 각 코사인</summary>
		public double Cone { get; set; }
		public int Cap { get; set; }
	}

	public sealed class AugmentDefenseUnitDefinition
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public string Personality { get; set; }
		public AugmentDefenseFamily Family { get; set; }
		public AugmentDefenseAttackKind Attack { get; set; }
		public int Cost { get; set; }
		public List<AugmentDefenseCell> Cells { get; set; } = new();
		public AugmentDefenseSkillDefinition Skill { get; set; } = new();
	}

	public sealed class AugmentDefenseTerrainDefinition
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public double Height { get; set; }
		/// <summary>유닛을 올릴 수 없는 지형 (연못)</summary>
		public bool BlocksUnits { get; set; }
		public List<AugmentDefenseCell> Cells { get; set; } = new();
	}
}
