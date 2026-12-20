using System.Collections.Generic;

namespace WitchMendokusai
{
	public readonly struct LeagueStatusTurns
	{
		public readonly LeagueStatusKind Kind;
		public readonly int Turns;

		public LeagueStatusTurns(LeagueStatusKind kind, int turns)
		{
			Kind = kind;
			Turns = turns;
		}
	}

	/// <summary>사건 직후 선수 한 명의 상태. 재생과 복기는 이 값만 보고 다시 계산하지 않음</summary>
	public class LeagueFighterSnapshot
	{
		public int Health;
		public int Charge;
		public bool IsShielded;
		public double NextActionTime;
		public IReadOnlyList<LeagueStatusTurns> Statuses;
	}

	/// <summary>작전 한 줄의 검사 결과</summary>
	public readonly struct LeaguePlanCheck
	{
		public readonly int RowIndex;
		public readonly int SkillIndex;
		public readonly LeaguePlanVerdict Verdict;

		public LeaguePlanCheck(int rowIndex, int skillIndex, LeaguePlanVerdict verdict)
		{
			RowIndex = rowIndex;
			SkillIndex = skillIndex;
			Verdict = verdict;
		}
	}

	public class LeagueMatchEvent
	{
		public const int BASIC_ATTACK = -1;
		public const int NOBODY = -1;

		public int Index;
		public LeagueEventKind Kind;
		public int Round;
		public double Time;
		// 선수 번호. 홈이 0부터, 그 뒤에 원정
		public int ActorId = NOBODY;
		public int TargetId = NOBODY;
		// 실제로 깎거나 채운 체력
		public int Amount;
		public int SkillIndex = BASIC_ATTACK;
		public int ChargeBefore;
		public int ChargeAfter;
		public bool HasAdvantage;
		public bool WasShielded;
		public LeagueStatusKind? StatusDamaged;
		public LeagueStatusKind? StatusApplied;
		public LeagueStatusKind? StatusRemoved;
		public IReadOnlyList<LeaguePlanCheck> PlanChecks = System.Array.Empty<LeaguePlanCheck>();
		// 이 사건 뒤의 행동 순서. 쓰러진 선수는 빠짐
		public IReadOnlyList<int> TurnOrder;
		public IReadOnlyList<LeagueFighterSnapshot> Fighters;

		public bool IsBasicAttack => Kind == LeagueEventKind.Attack && SkillIndex == BASIC_ATTACK;
	}

	public class LeagueMatchRecord
	{
		public LeagueMatchSetup Setup;
		public IReadOnlyList<LeagueFighterSnapshot> InitialFighters;
		public IReadOnlyList<int> InitialTurnOrder;
		public IReadOnlyList<LeagueMatchEvent> Events;
		public LeagueOutcome Outcome;
		public int ActionCount;

		public int HomeCount => Setup.Home.Count;
		public bool IsHome(int fighterId) => fighterId < HomeCount;
		public LeagueEntry EntryOf(int fighterId) => IsHome(fighterId) ? Setup.Home[fighterId] : Setup.Away[fighterId - HomeCount];
	}
}
