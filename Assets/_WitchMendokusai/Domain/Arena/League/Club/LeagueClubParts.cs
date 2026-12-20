using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>팀 운영 화면 여러 쪽에서 같이 쓰는 조각</summary>
	public static class LeagueClubParts
	{
		// 순위표에서 팀 이름 칸. 다른 칸보다 넓음
		private const int NAME_COLUMN = 1;

		public static VisualElement Panel(VisualElement parent, string title, params string[] classes)
		{
			VisualElement panel = LeagueUI.Part(parent, classes);
			panel.AddToClassList("wm-league-panel");
			LeagueUI.Text(panel, title, "wm-league-panel__title");
			return panel;
		}

		/// <summary>이름, 속성, 역할 한 줄</summary>
		public static VisualElement FighterLine(VisualElement parent, LeagueFighter fighter, string note)
		{
			VisualElement line = LeagueUI.Part(parent, "wm-league-fighter");
			LeagueUI.Text(line, LeagueText.Of(fighter.Element), "wm-league-element", LeagueUI.ElementClass(fighter.Element));
			LeagueUI.Text(line, fighter.Name, "wm-league-fighter__name");
			LeagueUI.Text(line, LeagueText.Of(fighter.Role), "wm-league-fighter__role");
			LeagueUI.Text(line, note, "wm-league-fighter__note");
			return line;
		}

		public static void Standings(VisualElement parent, IReadOnlyList<LeagueStanding> standings)
		{
			VisualElement table = LeagueUI.Part(parent, "wm-league-table");
			Row(table, "wm-league-result__head", "순위", "팀", "승", "무", "패", "승점");
			foreach (LeagueStanding standing in standings)
			{
				Row(table, standing.IsClub ? "wm-league-table__mine" : "wm-league-table__other",
					standing.Rank.ToString(), standing.TeamName, standing.Wins.ToString(), standing.Draws.ToString(),
					standing.Losses.ToString(), standing.Points.ToString());
			}
		}

		private static void Row(VisualElement table, string rowClass, params string[] cells)
		{
			VisualElement row = LeagueUI.Part(table, "wm-league-table__row", rowClass);
			for (int i = 0; i < cells.Length; i++)
			{
				LeagueUI.Text(row, cells[i], "wm-league-table__cell").EnableInClassList("wm-league-table__cell--name", i == NAME_COLUMN);
			}
		}
	}
}
