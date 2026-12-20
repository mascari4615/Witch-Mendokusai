using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>훈련. 선수마다 이번 주에 올릴 능력 하나를 정함. 준비 주간을 보낼 때 한꺼번에 적용</summary>
	public sealed class LeagueTrainingPage : ILeagueClubPage
	{
		private readonly LeagueClubView view;
		private readonly LeagueClub club;

		public LeagueTrainingPage(LeagueClubView view, LeagueClub club)
		{
			this.view = view;
			this.club = club;
		}

		public void Build(VisualElement body)
		{
			VisualElement panel = LeagueClubParts.Panel(body, "주간 훈련");
			LeagueUI.Text(panel, club.CanPlanWeek ? "계획은 준비 주간을 보낼 때 적용됩니다. 후보 선수도 같이 훈련합니다" : "이번 주 훈련은 끝났습니다. 다음 경기 뒤에 다시 정합니다", "wm-league-line");
			foreach (LeagueMember member in club.State.Roster)
			{
				BuildMember(panel, member);
			}
			VisualElement buttons = LeagueUI.Part(panel, "wm-league-buttons");
			view.AddAction(buttons, "prepare", club.State.IsWeekPrepared ? "준비 완료" : "준비 주간 보내기", () => club.PrepareWeek(), club.CanPlanWeek, "wm-league-button--main");
		}

		private void BuildMember(VisualElement panel, LeagueMember member)
		{
			LeagueFighter fighter = club.FighterOf(member);
			VisualElement row = LeagueUI.Part(panel, "wm-league-training");
			view.AddPortrait(row, member.FighterKey);
			VisualElement about = LeagueUI.Part(row, "wm-league-training__about");
			LeagueClubParts.FighterLine(about, fighter, $"레벨 {club.LevelOf(member) + 1}, {(club.IsDeployed(member.FighterKey) ? "선발" : "후보")}");
			LeagueUI.Text(about, LeagueText.Stats(fighter), "wm-league-hint");
			foreach (LeagueTrainingFocus focus in Enum.GetValues(typeof(LeagueTrainingFocus)))
			{
				int amount = club.Catalog.ClubRules.Training[focus];
				string text = focus == LeagueTrainingFocus.Rest ? LeagueText.Of(focus) : $"{LeagueText.Of(focus)} +{amount}";
				Button button = view.AddAction(row, $"train-{member.FighterKey}-{focus}", text, () => club.SetFocus(member.FighterKey, focus), club.CanPlanWeek, "wm-league-training__focus");
				button.EnableInClassList("wm-league-button--current", member.Focus == focus && club.CanPlanWeek);
			}
		}
	}
}
