using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>왼쪽 위. 집, 돈이나 의지, 내야 할 월세나 올 적, 이번 주 규칙, 유물</summary>
	public sealed class RentDayTopPanel
	{
		private const double LOW_HEALTH = 50d;

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly RentDayTip tip;
		private readonly Label home;
		private readonly Label amount;
		private readonly VisualElement bar;
		private readonly VisualElement fill;
		private readonly Label goal;
		private readonly Label left;
		private readonly VisualElement week;
		private readonly VisualElement foes;
		private readonly VisualElement relics;

		public RentDayTopPanel(VisualElement parent, RoomGameContext context, RentDayContent content, RentDayTip tip)
		{
			this.context = context;
			this.content = content;
			this.tip = tip;
			VisualElement root = RoomHudKit.Box(parent, "rd-top");
			home = RoomHudKit.Text(root, "rd-top__home");
			amount = RoomHudKit.Text(root, "rd-top__amount");
			bar = RoomHudKit.Box(root, "rd-top__bar");
			fill = RoomHudKit.Box(bar, "rd-top__fill");
			VisualElement row = RoomHudKit.Box(root, "rd-top__goal");
			goal = RoomHudKit.Text(row, "rd-top__due");
			left = RoomHudKit.Text(row, "rd-top__left");
			foes = RoomHudKit.Box(root, "rd-top__icons");
			week = RoomHudKit.Box(root, "rd-top__week");
			relics = RoomHudKit.Box(root, "rd-top__icons");
		}

		/// <summary>house 는 지금 보이는 집. 이사하는 동안에는 아직 옛집</summary>
		public void Refresh(RentDaySession session, int house)
		{
			RentDayRun run = session.Run;
			string kept = run.Rent > 0 ? $", {run.Rent}{(session.IsFight ? "밤" : "주")} 버팀" : string.Empty;
			home.text = content.House(house).Name + kept;
			RefreshFoes(session);
			RefreshWeek(session);
			RefreshRelics(run);
			if (session.IsFight)
			{
				goal.text = $"{Math.Min(run.Rent + 1, session.WinRent)}번째 밤";
				left.text = $"/ {session.WinRent}";
				left.EnableInClassList("rd-top__left--bad", false);
				return;
			}
			int days = content.Rules.DaysPerRent - run.Day;
			goal.text = $"월세 {RentDayText.Amount(session.Shop.Due, false)} 원";
			left.text = days > 0 ? $"{days}일 남음" : "오늘";
			left.EnableInClassList("rd-top__left--bad", days < 2 && run.Cash < session.Shop.Due);
		}

		public void ShowCash(double cash, double due)
		{
			amount.text = RentDayText.Amount(cash, false);
			SetBar(due > 0d ? cash / due : 1d, cash >= due);
		}

		/// <summary>밤이면 남은 적까지. 고르는 동안에는 foesLeft 를 0 으로</summary>
		public void ShowHealth(double health, double fullHealth, int foesLeft)
		{
			amount.text = $"의지 {Math.Max(0d, Math.Round(health))}";
			SetBar(health / fullHealth, health > LOW_HEALTH);
			if (foesLeft > 0)
				left.text = $"{foesLeft}마리 남음";
		}

		private void SetBar(double share, bool isGood)
		{
			fill.style.width = Length.Percent(Mathf.Clamp01((float)share) * 100f);
			bar.EnableInClassList("rd-top__bar--good", isGood);
		}

		private void RefreshFoes(RentDaySession session)
		{
			foes.Clear();
			RoomHudKit.Show(foes, session.IsFight);
			foreach (IGrouping<RentDayFoeKind, RentDayWaveFoe> group in session.Run.Wave.GroupBy(foe => foe.Kind))
			{
				RentDayFoeDefinition foe = content.Foe(group.Key);
				Button button = RoomHudKit.Button(foes, "rd-top__foe", () => { });
				button.clicked += () => tip.ToggleNote(foe, foe.Name, foe.Text, button);
				RoomHudKit.Image(button, "rd-fill", context.Icons.Get($"foe/{foe.Art}"));
				RoomHudKit.Text(button, "rd-count", $"{group.Count()}");
			}
		}

		private void RefreshWeek(RentDaySession session)
		{
			week.Clear();
			RentDayWeekDefinition rule = content.Week(session.Run.Week);
			RoomHudKit.Show(week, rule != null);
			if (rule == null)
				return;
			RoomHudKit.Text(week, "rd-top__week-name", rule.Name);
			RoomHudKit.Text(week, "rd-top__week-text", rule.Text);
		}

		private void RefreshRelics(RentDayRun run)
		{
			relics.Clear();
			RoomHudKit.Show(relics, run.Relics.Count > 0);
			foreach (RentDayItemKind kind in run.Relics)
			{
				RentDayItemDefinition relic = content.Item(kind);
				Button button = RoomHudKit.Button(relics, "rd-top__relic", () => { });
				button.clicked += () => tip.ToggleNote(relic, relic.Name, relic.Text, button);
				RoomHudKit.Image(button, "rd-fill", context.Icons.Get($"item/{relic.Art}"));
			}
		}
	}
}
