using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>오른쪽 아래. 누가 얼마 벌었나. 어제, 이번 판, 날짜별</summary>
	public sealed class RentDayLedgerPanel
	{
		private enum Tab
		{
			LastDay = 0,
			Whole = 1,
			Days = 2,
		}

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly VisualElement root;
		private readonly Label title;
		private readonly VisualElement tabs;
		private readonly ScrollView body;
		private Tab tab;
		private RentDayRun run;
		private bool isOpen;

		public RentDayLedgerPanel(VisualElement parent, RoomGameContext context, RentDayContent content)
		{
			this.context = context;
			this.content = content;
			root = RoomHudKit.Panel(parent, "rd-ledger");
			VisualElement head = RoomHudKit.Box(root, "rd-ledger__head");
			title = RoomHudKit.Text(head, "rd-panel-title");
			RoomHudKit.TextButton(head, "rd-ledger__close", "닫기", Toggle);
			tabs = RoomHudKit.Box(root, "rd-ledger__tabs");
			body = RoomHudKit.Scroll(root, "rd-ledger__body");
		}

		private bool IsFight => run.Mode == RentDayMode.Fight;

		/// <summary>좁은 화면에서만 뜻이 있음. 넓은 화면에서는 늘 보임</summary>
		public void Toggle()
		{
			isOpen = isOpen == false;
			root.EnableInClassList("rd-ledger--open", isOpen);
		}

		public void Refresh(RentDayRun shown)
		{
			run = shown;
			title.text = IsFight ? "누가 때렸나" : "누가 벌었나";
			if (IsFight && tab == Tab.Days)
				tab = Tab.LastDay;
			tabs.Clear();
			AddTab(Tab.LastDay, IsFight ? "지난밤" : "어제");
			AddTab(Tab.Whole, "이번 판");
			if (IsFight == false)
				AddTab(Tab.Days, "날짜별");

			body.Clear();
			if (run.History.Count == 0)
			{
				RoomHudKit.Text(body.contentContainer, "rd-ledger__empty", IsFight ? "밤을 보내면 여기에 적힌다" : "하루를 보내면 여기에 적힌다");
				return;
			}
			RentDayRecord last = run.History[run.History.Count - 1];
			switch (tab)
			{
				case Tab.LastDay:
					RoomHudKit.Text(body.contentContainer, "rd-ledger__day", $"{RentDayText.When(last.Rent, last.Day)} <b>{RentDayText.Signed(last.Sum, IsFight)}</b>");
					AddRanks(last.Tally, false);
					break;
				case Tab.Whole:
					AddRanks(run.Ledger, true);
					break;
				case Tab.Days:
					for (int i = run.History.Count - 1; i >= 0; i--)
						AddDay(run.History[i], i == run.History.Count - 1);
					break;
			}
		}

		private void AddTab(Tab target, string text)
		{
			Button button = RoomHudKit.TextButton(tabs, "rd-ledger__tab", text, () =>
			{
				tab = target;
				UiSfx.Play(UiSfxEvent.Tab);
				Refresh(run);
			});
			button.EnableInClassList("rd-ledger__tab--on", tab == target);
		}

		private void AddRanks(Dictionary<RentDayItemKind, RentDayTally> tallies, bool isWhole)
		{
			List<KeyValuePair<RentDayItemKind, RentDayTally>> ranks = tallies
				.Where(pair => isWhole || pair.Value.Total != 0d || pair.Value.Count > 0)
				.OrderByDescending(pair => pair.Value.Total).ToList();
			double most = Math.Max(1d, ranks.Count > 0 ? ranks[0].Value.Total : 0d);
			foreach (KeyValuePair<RentDayItemKind, RentDayTally> rank in ranks)
			{
				RentDayTally tally = rank.Value;
				VisualElement row = AddRow(rank.Key, out VisualElement words);
				VisualElement head = RoomHudKit.Box(words, "rd-ledger__line");
				RoomHudKit.Text(head, "rd-ledger__name", content.Item(rank.Key).Name);
				RoomHudKit.Text(head, "rd-ledger__amount", RentDayText.Signed(tally.Total, IsFight)).EnableInClassList("rd-ledger__amount--bad", tally.Total < 0d);
				RoomHudKit.Text(words, "rd-ledger__note", Explain(tally, isWhole));
				RoomHudKit.Box(words, "rd-ledger__bar").style.width = Length.Percent(Mathf.Clamp01((float)(tally.Total / most)) * 100f);
			}
		}

		private string Explain(RentDayTally tally, bool isWhole)
		{
			if (isWhole && IsFight == false)
				return $"하나가 하루에 {RentDayText.Signed(tally.Total / Math.Max(1, tally.Count), false)}";
			string own = $"제 값 {RentDayText.Short(tally.Self)}";
			return Math.Round(tally.Other) == 0d ? own : $"{own}, 옆에 보탬 {RentDayText.Signed(tally.Other, IsFight)}";
		}

		private void AddDay(RentDayRecord record, bool isUnfolded)
		{
			VisualElement details = null;
			RoomHudKit.TextButton(body.contentContainer, "rd-ledger__fold", $"{RentDayText.When(record.Rent, record.Day)}  {RentDayText.Signed(record.Sum, false)}",
				() => RoomHudKit.Show(details, details.resolvedStyle.display == DisplayStyle.None));
			details = RoomHudKit.Box(body.contentContainer, "rd-ledger__details");
			VisualElement parent = details;
			foreach (RentDayRecordRow entry in record.Rows)
			{
				AddRow(entry.Kind, out VisualElement words, parent);
				string level = entry.Level > 1 ? $" {entry.Level}단계" : string.Empty;
				RoomHudKit.Text(words, "rd-ledger__name", $"{content.Item(entry.Kind).Name}{level} {RentDayText.Signed(entry.Value, false)}");
				RoomHudKit.Text(words, "rd-ledger__note", RentDayText.How(content, entry.Own, entry.Log));
			}
			RoomHudKit.Show(details, isUnfolded);
		}

		private VisualElement AddRow(RentDayItemKind kind, out VisualElement words, VisualElement parent = null)
		{
			VisualElement row = RoomHudKit.Box(parent ?? body.contentContainer, "rd-ledger__row");
			RoomHudKit.Image(row, "rd-ledger__icon", context.Icons.Get($"item/{content.Item(kind).Art}"));
			words = RoomHudKit.Box(row, "rd-ledger__words");
			return row;
		}
	}
}
