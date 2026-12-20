using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>스카우트. 찾을 역할을 정해 보내고, 돌아온 보고서에서 영입</summary>
	public sealed class LeagueScoutPage : ILeagueClubPage
	{
		private readonly LeagueClubView view;
		private readonly LeagueClub club;

		public LeagueScoutPage(LeagueClubView view, LeagueClub club)
		{
			this.view = view;
			this.club = club;
		}

		public void Build(VisualElement body)
		{
			LeagueClubState state = club.State;
			VisualElement sending = LeagueClubParts.Panel(body, "파견");
			LeagueUI.Text(sending, club.CanPlanWeek ? "찾을 역할을 정하면 준비 주간 뒤에 보고서가 옵니다" : "이번 주 파견은 끝났습니다", "wm-league-line");
			VisualElement roles = LeagueUI.Part(sending, "wm-league-buttons");
			foreach (LeagueRole role in Enum.GetValues(typeof(LeagueRole)))
			{
				Button button = view.AddAction(roles, $"scout-{role}", $"{LeagueText.Of(role)} 선수", () => club.SendScout(role), club.CanScout(role));
				button.EnableInClassList("wm-league-button--current", state.IsScouting && state.ScoutRole == role);
			}
			view.AddAction(roles, "recall", "파견 취소", club.RecallScout, club.CanPlanWeek && state.IsScouting);

			VisualElement reports = LeagueClubParts.Panel(body, $"보고서 (소속 {state.Roster.Count} / {club.Catalog.ClubRules.RosterLimit}명, 한 주에 한 명 영입)");
			if (state.ScoutReports.Count == 0)
			{
				LeagueUI.Text(reports, "도착한 보고서가 없습니다", "wm-league-line");
			}
			foreach (LeagueScoutReport report in state.ScoutReports)
			{
				BuildReport(reports, report);
			}
		}

		private void BuildReport(VisualElement panel, LeagueScoutReport report)
		{
			LeagueCatalogFighter source = club.Catalog.Find(report.FighterKey);
			VisualElement row = LeagueUI.Part(panel, "wm-league-training");
			view.AddPortrait(row, report.FighterKey);
			VisualElement about = LeagueUI.Part(row, "wm-league-training__about");
			LeagueClubParts.FighterLine(about, source.Fighter, report.ExpiresWeek > club.State.Week ? "다음 주까지" : "이번 주까지");
			LeagueUI.Text(about, LeagueText.Stats(source.Fighter), "wm-league-hint");
			foreach (LeagueSkill skill in source.Fighter.Skills)
			{
				LeagueUI.Text(about, $"{skill.Name}: {LeagueText.Describe(skill, source.Fighter)}", "wm-league-hint");
			}
			view.AddAction(row, $"recruit-{source.Key}", $"영입 ({source.RecruitCost})", () => club.Recruit(source.Key), club.CanRecruit(source.Key), "wm-league-button--main");
		}
	}
}
