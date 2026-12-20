using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>복기. 왼쪽 사건 목록에서 고르면 그때 작전 줄마다 왜 쓰였고 안 쓰였는지와 전원 상태를 보임</summary>
	public sealed class LeagueReviewView : IDisposable
	{
		private readonly LeagueScreen screen;
		private readonly LeagueMatchRecord record;
		private readonly VisualElement detail;
		private Button chosen;

		public event Action ReplayRequested = delegate { };
		public event Action LeaveRequested = delegate { };

		public LeagueReviewView(FullScreenFrame frame, LeagueHudSettings settings, LeagueMatchRecord record)
		{
			this.record = record;
			screen = new LeagueScreen(frame, settings, nameof(LeagueReviewView), true);
			VisualElement desk = LeagueUI.Part(screen.Canvas, "wm-league-club");
			VisualElement top = LeagueUI.Part(desk, "wm-league-club__top");
			LeagueUI.Text(top, "복기", "wm-league-club__title");
			LeagueUI.Text(top, $"{LeagueText.OutcomeTitle(record.Outcome)}, 행동 {record.ActionCount}번 (행동 {record.Setup.Rules.ActionsPerRound}번이 1라운드)", "wm-league-club__status");
			screen.AddButton(top, "replay", "다시 보기", () => ReplayRequested());
			screen.AddButton(top, "leave", "팀으로", () => LeaveRequested());

			VisualElement columns = LeagueUI.Part(desk, "wm-league-club__body", "wm-league-columns");
			ScrollView events = LeagueUI.Scroll(columns, "wm-league-review__events");
			detail = LeagueClubParts.Panel(columns, string.Empty, "wm-league-columns__wide", "wm-league-columns__last");

			for (int i = 0; i < record.Events.Count; i++)
			{
				LeagueMatchEvent matchEvent = record.Events[i];
				Button button = screen.AddButton(events, $"event-{i}", $"{matchEvent.Round}R  {LeagueText.Describe(record, matchEvent)}", delegate { }, "wm-league-review__event");
				button.clicked += () => Choose(button, matchEvent);
				// 방향 키로 훑을 때 누르지 않아도 따라 바뀜
				button.RegisterCallback<FocusInEvent>(_ => Choose(button, matchEvent));
			}
			Button first = events.Q<Button>("event-0");
			Choose(first, record.Events[0]);
			screen.Focus.FocusLater(first);
		}

		public void Dispose() => screen.Dispose();

		private void Choose(Button button, LeagueMatchEvent matchEvent)
		{
			chosen?.RemoveFromClassList("wm-league-button--current");
			chosen = button;
			chosen.AddToClassList("wm-league-button--current");
			Show(matchEvent);
		}

		private void Show(LeagueMatchEvent matchEvent)
		{
			detail.Clear();
			LeagueUI.Text(detail, LeagueText.Describe(record, matchEvent), "wm-league-panel__title");
			if (matchEvent.Kind is LeagueEventKind.Attack or LeagueEventKind.Support)
			{
				BuildPlanChecks(matchEvent);
			}

			LeagueUI.Text(detail, "이 행동 뒤 상태", "wm-league-panel__title");
			for (int i = 0; i < matchEvent.Fighters.Count; i++)
			{
				BuildFighter(i, matchEvent.Fighters[i]);
			}
		}

		private void BuildPlanChecks(LeagueMatchEvent matchEvent)
		{
			LeagueEntry actor = record.EntryOf(matchEvent.ActorId);
			LeagueUI.Text(detail, $"작전 ({actor.Fighter.Name}, 충전 {matchEvent.ChargeBefore})", "wm-league-line");
			foreach (LeaguePlanCheck check in matchEvent.PlanChecks)
			{
				VisualElement line = LeagueUI.Part(detail, "wm-league-check");
				line.EnableInClassList("wm-league-check--chosen", check.Verdict == LeaguePlanVerdict.Chosen);
				LeagueUI.Text(line, $"{check.RowIndex + 1}", "wm-league-plan__number");
				LeagueUI.Text(line, LeagueText.Describe(actor.Plan.Rows[check.RowIndex], actor.Fighter), "wm-league-check__row");
				LeagueUI.Text(line, LeagueText.Of(check.Verdict), "wm-league-check__verdict");
			}
			if (matchEvent.IsBasicAttack)
			{
				LeagueUI.Text(detail, $"맞는 줄이 없어 기본 공격, 대상 순서 {LeagueText.OfEnemy(actor.Plan.BasicTarget)}", "wm-league-line");
			}
		}

		private void BuildFighter(int fighterId, LeagueFighterSnapshot snapshot)
		{
			LeagueFighter fighter = record.EntryOf(fighterId).Fighter;
			VisualElement line = LeagueUI.Part(detail, "wm-league-check", record.IsHome(fighterId) ? "wm-league--home" : "wm-league--away");
			LeagueUI.Text(line, fighter.Name, "wm-league-check__row");
			List<string> notes = new() { $"체력 {snapshot.Health} / {fighter.MaxHealth}", $"충전 {snapshot.Charge}" };
			if (snapshot.IsShielded)
			{
				notes.Add("보호");
			}
			foreach (LeagueStatusTurns status in snapshot.Statuses)
			{
				notes.Add($"{LeagueText.Of(status.Kind)} {status.Turns}");
			}
			LeagueUI.Text(line, string.Join(", ", notes), "wm-league-check__verdict");
		}
	}
}
