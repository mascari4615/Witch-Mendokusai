using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>본부. 다음 상대, 이번 주 할 일, 순위와 지난 소식</summary>
	public sealed class LeagueHomePage : ILeagueClubPage
	{
		private readonly LeagueClubView view;
		private readonly LeagueClub club;

		public LeagueHomePage(LeagueClubView view, LeagueClub club)
		{
			this.view = view;
			this.club = club;
		}

		public void Build(VisualElement body)
		{
			VisualElement columns = LeagueUI.Part(body, "wm-league-columns");
			VisualElement left = LeagueUI.Part(columns, "wm-league-columns__wide");
			if (club.IsCompetitionOver)
			{
				BuildCompetitionEnd(left);
			}
			else
			{
				BuildNextMatch(left);
				BuildWeek(left);
			}

			VisualElement right = LeagueUI.Part(columns, "wm-league-columns__side");
			LeagueClubParts.Standings(LeagueClubParts.Panel(right, "순위"), club.Standings());
			BuildNews(LeagueClubParts.Panel(right, "지난 소식"));
		}

		private void BuildNextMatch(VisualElement parent)
		{
			LeagueOpponent opponent = club.NextOpponent;
			VisualElement panel = LeagueClubParts.Panel(parent, $"다음 상대: {opponent.Name} ({club.State.Round + 1} / {club.Opponents.Count}차전)");
			foreach (LeagueLineupSlot member in opponent.Lineup)
			{
				LeagueFighter fighter = club.Catalog.Find(member.FighterKey).Fighter;
				VisualElement row = LeagueUI.Part(panel, "wm-league-opponent");
				view.AddPortrait(row, member.FighterKey);
				LeagueClubParts.FighterLine(row, fighter, $"{LeagueText.Of(member.Slot)}, 체력 {fighter.MaxHealth}, 공격 {fighter.Attack}");
			}
			VisualElement buttons = LeagueUI.Part(panel, "wm-league-buttons");
			view.AddLink(buttons, "match", "공식 경기 시작", view.RequestMatch, "wm-league-button--main");
			view.AddLink(buttons, "practice", "연습 경기", view.RequestPractice);
		}

		private void BuildWeek(VisualElement parent)
		{
			LeagueClubState state = club.State;
			VisualElement panel = LeagueClubParts.Panel(parent, $"{state.Week}주차 준비");
			int planned = state.Roster.Count(member => member.Focus != LeagueTrainingFocus.Rest);
			LeagueUI.Text(panel, state.IsWeekPrepared ? "훈련과 파견을 마쳤습니다" : $"훈련 계획 {planned} / {state.Roster.Count}명", "wm-league-line");
			string scouting = state.IsScouting ? $"{LeagueText.Of(state.ScoutRole)} 선수를 찾으러 보냄" : "스카우트 파견 없음";
			LeagueUI.Text(panel, state.ScoutReports.Count > 0 ? $"영입할 수 있는 후보 {state.ScoutReports.Count}명" : scouting, "wm-league-line");
			LeagueUI.Text(panel, "훈련과 파견은 한 주에 한 번, 공식 경기 전에 처리합니다. 경기를 마치면 다음 주로 넘어갑니다", "wm-league-hint");
			VisualElement buttons = LeagueUI.Part(panel, "wm-league-buttons");
			view.AddAction(buttons, "prepare", state.IsWeekPrepared ? "준비 완료" : "준비 주간 보내기", () => club.PrepareWeek(), club.CanPlanWeek);
		}

		private void BuildCompetitionEnd(VisualElement parent)
		{
			string title = club.IsChampion ? "상위 결선 우승" : $"{LeagueText.Of(club.State.Competition)} 종료";
			VisualElement panel = LeagueClubParts.Panel(parent, title);
			LeagueUI.Text(panel, club.CanEnterUpper ? "지역 리그 상위권입니다. 같은 팀으로 상위 결선에 나갑니다" : "선수와 성장, 자금을 그대로 가지고 다음 시즌으로 갑니다", "wm-league-line");
			VisualElement buttons = LeagueUI.Part(panel, "wm-league-buttons");
			if (club.CanEnterUpper)
			{
				view.AddAction(buttons, "upper", "상위 결선 진출", club.EnterUpper, true, "wm-league-button--main");
			}
			else
			{
				view.AddAction(buttons, "season", "다음 시즌", club.StartNextSeason, true, "wm-league-button--main");
			}
		}

		private void BuildNews(VisualElement panel)
		{
			LeagueClubState state = club.State;
			List<string> news = state.Results
				.Select(result => $"{result.OpponentName}: {LeagueText.OutcomeTitle(result.Outcome)}, 보상 {result.Reward}")
				.ToList();
			news.AddRange(state.LastWeek.Training
				.Where(training => training.Amount > 0)
				.Select(training => $"{NameOf(training.FighterKey)}: {LeagueText.Of(training.Focus)} +{training.Amount}"));
			news.AddRange(state.LastWeek.FoundFighterKeys.Select(key => $"발견한 후보: {NameOf(key)}"));
			if (news.Count == 0)
			{
				news.Add("첫 공식 경기를 준비하는 중입니다");
			}
			foreach (string line in news)
			{
				LeagueUI.Text(panel, line, "wm-league-line");
			}
		}

		private string NameOf(string fighterKey) => club.Catalog.Find(fighterKey).Fighter.Name;
	}
}
