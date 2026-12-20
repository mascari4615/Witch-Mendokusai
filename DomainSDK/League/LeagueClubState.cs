using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>소속 선수 한 명의 쌓인 값. 원본 능력치는 명부 (<see cref="LeagueCatalog"/>) 에 있음</summary>
	[Serializable]
	public class LeagueMember
	{
		public string FighterKey = string.Empty;
		public int Experience;
		public LeagueGrowth Training;
		public LeagueTrainingFocus Focus;
		public LeaguePlan Plan = new();
	}

	[Serializable]
	public class LeagueLineupSlot
	{
		public string FighterKey = string.Empty;
		public LeagueSlot Slot;

		public LeagueLineupSlot Clone() => new() { FighterKey = FighterKey, Slot = Slot };
	}

	[Serializable]
	public class LeagueScoutReport
	{
		public string FighterKey = string.Empty;
		public int ExpiresWeek;
	}

	/// <summary>준비 주간을 보낸 결과 한 줄씩. 화면의 주간 보고가 읽음</summary>
	[Serializable]
	public class LeagueWeekReport
	{
		public int Week;
		public List<LeagueTrainingResult> Training = new();
		public List<string> FoundFighterKeys = new();
	}

	[Serializable]
	public class LeagueTrainingResult
	{
		public string FighterKey = string.Empty;
		public LeagueTrainingFocus Focus;
		public int Amount;
	}

	[Serializable]
	public class LeagueResultSummary
	{
		public LeagueCompetition Competition;
		public string OpponentName = string.Empty;
		public LeagueOutcome Outcome;
		public int Reward;
	}

	[Serializable]
	public class LeagueSeasonHistory
	{
		public int Season;
		public int RegionalRank;
		public bool EnteredUpper;
		public int UpperRank;
	}

	/// <summary>이름을 붙여 보관한 선발과 작전</summary>
	[Serializable]
	public class LeagueSavedPlan
	{
		public string Name = string.Empty;
		public List<LeagueLineupSlot> Lineup = new();
		// Lineup 과 같은 순서
		public List<LeaguePlan> Plans = new();
	}

	/// <summary>세이브 파일에 남는 리그 전체</summary>
	[Serializable]
	public class LeagueSave
	{
		// 아직 리그에 들어간 적이 없으면 null
		public LeagueClubState Club;
		// 명부가 바뀌어 이어서 할 수 없게 된 팀. 지우지 않고 남겨 둠
		public List<LeagueClubState> SetAsideClubs = new();
	}

	/// <summary>팀 하나의 세이브. 바꾸는 일은 <see cref="LeagueClub"/> 만 함</summary>
	[Serializable]
	public class LeagueClubState
	{
		public int Season = 1;
		public LeagueCompetition Competition;
		// 이 대회에서 마친 경기 수. 다음 경기의 번호이기도 함
		public int Round;
		public int Week = 1;
		public int Funds;

		public List<LeagueMember> Roster = new();
		public List<LeagueLineupSlot> Lineup = new();
		public List<LeagueSavedPlan> SavedPlans = new();

		// 이번 주 훈련과 파견을 이미 처리했는지
		public bool IsWeekPrepared;
		public bool HasRecruitedThisWeek;
		public bool IsScouting;
		public LeagueRole ScoutRole;
		public List<LeagueScoutReport> ScoutReports = new();
		// 아직 한 번도 안 보냈으면 Week 가 0
		public LeagueWeekReport LastWeek = new();

		// 이번 대회 결과. 상위 결선에 올라가면 지역 결과는 RegionalResults 로 옮김
		public List<LeagueResultSummary> Results = new();
		public List<LeagueResultSummary> RegionalResults = new();
		public List<LeagueSeasonHistory> History = new();
	}
}
