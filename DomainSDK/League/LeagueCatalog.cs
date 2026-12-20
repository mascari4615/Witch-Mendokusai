using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	public class LeagueCatalogFighter
	{
		public string Key = string.Empty;
		public LeagueFighter Fighter = new();
		public LeaguePlan DefaultPlan = new();
		public int RecruitCost;
	}

	/// <summary>상대 팀. 작전은 선수의 기본 작전, 성장은 없음</summary>
	public class LeagueOpponent
	{
		public string Name = string.Empty;
		public List<LeagueLineupSlot> Lineup = new();
	}

	/// <summary>팀 운영이 읽는 고정 자료 전부. 선수 순서가 곧 스카우트가 후보를 도는 순서</summary>
	public class LeagueCatalog
	{
		public LeagueRuleSettings MatchRules = new();
		public LeagueClubRules ClubRules = new();
		public List<LeagueCatalogFighter> Fighters = new();
		public List<LeagueLineupSlot> StartingLineup = new();
		public List<LeagueOpponent> RegionalOpponents = new();
		public List<LeagueOpponent> UpperOpponents = new();

		public LeagueCatalogFighter Find(string fighterKey) =>
			Fighters.Find(fighter => fighter.Key == fighterKey)
			?? throw new InvalidOperationException($"명부에 없는 선수 '{fighterKey}'");

		public bool Contains(string fighterKey) => Fighters.Exists(fighter => fighter.Key == fighterKey);

		public List<LeagueEntry> EntriesOf(LeagueOpponent opponent) => opponent.Lineup
			.Select(member =>
			{
				LeagueCatalogFighter source = Find(member.FighterKey);
				return new LeagueEntry { Fighter = source.Fighter, Slot = member.Slot, Plan = source.DefaultPlan };
			})
			.ToList();
	}
}
