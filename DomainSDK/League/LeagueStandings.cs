using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	public class LeagueStanding
	{
		public string TeamName = string.Empty;
		public bool IsClub;
		// 상대 팀의 대진 순서. 우리 팀이면 -1
		public int OpponentIndex = -1;
		public int Wins;
		public int Draws;
		public int Losses;
		public int Points;
		public int Rank = 1;
	}

	/// <summary>순위표. 우리 경기와 같은 라운드에 남은 두 팀끼리도 한 경기씩 계산</summary>
	public static class LeagueStandings
	{
		public static List<LeagueStanding> Calculate(LeagueCatalog catalog, string clubName, IReadOnlyList<LeagueOpponent> opponents, IReadOnlyList<LeagueResultSummary> results)
		{
			LeagueStanding club = new() { TeamName = clubName, IsClub = true };
			List<LeagueStanding> rivals = opponents
				.Select((opponent, index) => new LeagueStanding { TeamName = opponent.Name, OpponentIndex = index })
				.ToList();

			for (int round = 0; round < results.Count; round++)
			{
				Record(catalog.ClubRules, club, rivals[round], results[round].Outcome);
				List<int> others = Enumerable.Range(0, rivals.Count).Where(index => index != round).ToList();
				LeagueMatchSetup setup = new()
				{
					Rules = catalog.MatchRules,
					Home = catalog.EntriesOf(opponents[others[0]]),
					Away = catalog.EntriesOf(opponents[others[1]]),
				};
				Record(catalog.ClubRules, rivals[others[0]], rivals[others[1]], LeagueSimulator.Run(setup).Outcome);
			}

			// 승점이 같으면 같은 순위. 줄 순서만 우리 팀, 대진 순으로 고정
			List<LeagueStanding> table = rivals.Prepend(club).OrderByDescending(standing => standing.Points).ToList();
			for (int i = 1; i < table.Count; i++)
			{
				table[i].Rank = table[i].Points == table[i - 1].Points ? table[i - 1].Rank : i + 1;
			}
			return table;
		}

		private static void Record(LeagueClubRules rules, LeagueStanding home, LeagueStanding away, LeagueOutcome outcome)
		{
			if (outcome == LeagueOutcome.Draw)
			{
				home.Draws++;
				away.Draws++;
				home.Points += rules.DrawPoints;
				away.Points += rules.DrawPoints;
				return;
			}
			LeagueStanding winner = outcome == LeagueOutcome.HomeWin ? home : away;
			LeagueStanding loser = outcome == LeagueOutcome.HomeWin ? away : home;
			winner.Wins++;
			winner.Points += rules.WinPoints;
			loser.Losses++;
		}
	}
}
