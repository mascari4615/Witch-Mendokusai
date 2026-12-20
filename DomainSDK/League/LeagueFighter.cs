using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	[Serializable]
	public class LeagueSkill
	{
		public string Name = string.Empty;
		public LeagueSkillEffect Effect;
		// 쓸 때 드는 충전
		public int Cost = 1;
		// 공격력 배율. 때리는 기술에서만 봄
		public double Multiplier = 1d;
		// 회복량. 자기에게 쓸 때는 SelfAmount
		public int Amount;
		public int SelfAmount;
		// 보호를 자기에게만. 끄면 자기를 뺀 아군에게만
		public bool ShieldsSelf;

		public bool IsSupport => Effect is LeagueSkillEffect.Shield or LeagueSkillEffect.Heal or LeagueSkillEffect.Cleanse;
	}

	/// <summary>작전 한 줄. 위에서부터 보고 조건, 대상, 충전이 모두 맞는 첫 줄을 씀</summary>
	[Serializable]
	public class LeaguePlanRow
	{
		public int SkillIndex;
		public LeagueCondition Condition;
		// 체력 비율 기준 (0~100)
		public int Threshold = 50;
		public LeagueTargetPriority Target;

		public LeaguePlanRow Clone() => new()
		{
			SkillIndex = SkillIndex,
			Condition = Condition,
			Threshold = Threshold,
			Target = Target,
		};
	}

	/// <summary>선수 한 명의 작전. 쓸 줄이 하나도 없으면 기본 공격</summary>
	[Serializable]
	public class LeaguePlan
	{
		public List<LeaguePlanRow> Rows = new();
		public LeagueTargetPriority BasicTarget;

		public LeaguePlan Clone()
		{
			LeaguePlan copy = new() { BasicTarget = BasicTarget };
			foreach (LeaguePlanRow row in Rows)
			{
				copy.Rows.Add(row.Clone());
			}
			return copy;
		}
	}

	/// <summary>경기에 나가는 선수의 능력치. 원본 자산과 성장 값을 합친 뒤의 값</summary>
	[Serializable]
	public class LeagueFighter
	{
		public string Name = string.Empty;
		public LeagueElement Element;
		public LeagueRole Role;
		public int MaxHealth = 100;
		public int Attack = 20;
		public int Defense = 10;
		public int Speed = 15;
		// Inflict 기술이 남기는 상태
		public LeagueStatusKind Status;
		public List<LeagueSkill> Skills = new();
	}

	/// <summary>배치 자리. 앞줄과 뒷줄 세 칸씩</summary>
	[Serializable]
	public struct LeagueSlot : IEquatable<LeagueSlot>
	{
		public const int COLUMN_COUNT = 3;

		public bool IsFront;
		public int Column;

		public LeagueSlot(bool isFront, int column)
		{
			IsFront = isFront;
			Column = column;
		}

		public bool Equals(LeagueSlot other) => IsFront == other.IsFront && Column == other.Column;
		public override bool Equals(object other) => other is LeagueSlot slot && Equals(slot);
		public override int GetHashCode() => IsFront ? Column : Column + COLUMN_COUNT;
	}

	public class LeagueEntry
	{
		public LeagueFighter Fighter;
		public LeagueSlot Slot;
		public LeaguePlan Plan;
	}
}
