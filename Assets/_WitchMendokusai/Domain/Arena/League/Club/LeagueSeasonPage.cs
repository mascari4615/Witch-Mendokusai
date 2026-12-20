using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>대회. 순위표, 일정과 결과, 지난 시즌</summary>
	public sealed class LeagueSeasonPage : ILeagueClubPage
	{
		private readonly LeagueClub club;

		public LeagueSeasonPage(LeagueClub club)
		{
			this.club = club;
		}

		public void Build(VisualElement body)
		{
			LeagueClubState state = club.State;
			VisualElement columns = LeagueUI.Part(body, "wm-league-columns");
			VisualElement left = LeagueUI.Part(columns, "wm-league-columns__wide");
			LeagueClubParts.Standings(LeagueClubParts.Panel(left, $"{LeagueText.Of(state.Competition)} 순위"), club.Standings());

			VisualElement schedule = LeagueClubParts.Panel(left, "일정");
			for (int round = 0; round < club.Opponents.Count; round++)
			{
				string outcome = round < state.Results.Count ? LeagueText.OutcomeTitle(state.Results[round].Outcome) : "예정";
				LeagueUI.Text(schedule, $"{round + 1}차전, {club.Opponents[round].Name}: {outcome}", "wm-league-line");
			}

			VisualElement history = LeagueClubParts.Panel(columns, "지난 시즌", "wm-league-columns__side");
			IReadOnlyList<LeagueSeasonHistory> seasons = state.History;
			if (seasons.Count == 0)
			{
				LeagueUI.Text(history, "첫 시즌입니다", "wm-league-line");
			}
			for (int i = seasons.Count - 1; i >= 0; i--)
			{
				LeagueSeasonHistory season = seasons[i];
				string upper = season.EnteredUpper ? $", 상위 결선 {season.UpperRank}위" : string.Empty;
				LeagueUI.Text(history, $"{season.Season}시즌: 지역 {season.RegionalRank}위{upper}", "wm-league-line");
			}
		}
	}
}
