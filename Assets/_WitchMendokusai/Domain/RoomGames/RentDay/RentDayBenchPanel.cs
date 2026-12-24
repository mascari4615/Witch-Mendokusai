using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>오른쪽. 손으로 놓는 방은 보관함, 떨어지는 방은 가진 물건 전부</summary>
	public sealed class RentDayBenchPanel
	{
		private const int STRONGEST_LOOK = 4;

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly IRentDayControls controls;
		private readonly RentDayTip tip;
		private readonly VisualElement root;
		private readonly Label title;
		private readonly VisualElement grid;

		public RentDayBenchPanel(VisualElement parent, RoomGameContext context, RentDayContent content, IRentDayControls controls, RentDayTip tip)
		{
			this.context = context;
			this.content = content;
			this.controls = controls;
			this.tip = tip;
			root = RoomHudKit.Panel(parent, "rd-bench");
			title = RoomHudKit.Text(root, "rd-panel-title");
			grid = RoomHudKit.Box(root, "rd-bench__grid");
		}

		public void Show(bool isShown) => RoomHudKit.Show(root, isShown);

		/// <summary>끌던 것을 여기 놓은 셈인가. 가장자리에 조금 여유를 둠</summary>
		public bool Contains(Vector2 panelPosition)
		{
			const float SLACK = 12f;
			Rect area = root.worldBound;
			return new Rect(area.x - SLACK, area.y - SLACK, area.width + (SLACK * 2f), area.height + (SLACK * 2f)).Contains(panelPosition);
		}

		public void Refresh(RentDaySession session, RentDayPiece held)
		{
			grid.Clear();
			root.EnableInClassList("rd-bench--list", session.Mode.PlacesByHand == false);
			if (session.Mode.PlacesByHand)
				RefreshBench(session, held);
			else
				RefreshList(session);
		}

		private void RefreshBench(RentDaySession session, RentDayPiece held)
		{
			List<RentDayPiece> bench = session.Run.Bench.ToList();
			title.text = $"보관함 {bench.Count}/{session.Shop.BenchSize}, 방 {session.Run.Pieces.Count - bench.Count}/{session.Room.OpenCells().Count}칸";
			for (int i = 0; i < Math.Max(session.Shop.BenchSize, bench.Count); i++)
			{
				if (i >= bench.Count)
				{
					RoomHudKit.Box(grid, "rd-bench__empty");
					continue;
				}
				RentDayPiece piece = bench[i];
				VisualElement slot = RoomHudKit.Panel(grid, "rd-bench__slot");
				Fill(slot, piece.Kind, piece.Level);
				slot.EnableInClassList("rd-bench__slot--held", piece == held);
				RoomHudKit.Text(slot, "rd-bench__name", content.Item(piece.Kind).Name);
				slot.RegisterCallback<PointerDownEvent>(pressed => controls.GrabFromBench(piece, slot, pressed));
			}
		}

		private void RefreshList(RentDaySession session)
		{
			List<RentDayPiece> pieces = session.Run.Pieces;
			title.text = $"내 물건 {pieces.Count}개" + (pieces.Count > content.Rules.CellCount ? $", 매일 {content.Rules.CellCount}개만 떨어진다" : string.Empty);
			IEnumerable<IGrouping<(RentDayItemKind Kind, int Level), RentDayPiece>> groups = pieces
				.GroupBy(piece => (piece.Kind, piece.Level))
				.OrderByDescending(group => group.Key.Level)
				.ThenByDescending(group => (int)content.Item(group.Key.Kind).Grade % (int)RentDayGrade.Special)
				.ThenBy(group => group.Key.Kind);
			foreach (IGrouping<(RentDayItemKind Kind, int Level), RentDayPiece> group in groups)
			{
				List<RentDayPiece> same = group.OrderBy(piece => piece.Grown).ToList();
				Button slot = RoomHudKit.Button(grid, "rd-bench__slot", () => { });
				slot.clicked += () => ShowGroup(session, same, slot);
				Fill(slot, group.Key.Kind, group.Key.Level);
				if (same.Count > 1)
					RoomHudKit.Text(slot, "rd-count", $"{same.Count}");
			}
		}

		private void ShowGroup(RentDaySession session, List<RentDayPiece> same, VisualElement slot)
		{
			RentDayPiece least = same[0];
			if (tip.Subject == least)
			{
				tip.Hide();
				return;
			}
			tip.ShowItem(session, least, same.Sum(piece => piece.Grown), new Vector2(slot.worldBound.center.x, slot.worldBound.yMin), true);
			if (least.Kind != RentDayItemKind.Me)
				tip.AddDiscard($"하나 버리기 ({session.Run.Bins}번 남음)", least, session.Run.Bins > 0 && session.Phase == RentDayPhase.Choose);
		}

		private void Fill(VisualElement slot, RentDayItemKind kind, int level)
		{
			slot.AddToClassList($"rd-level-{Math.Min(level, STRONGEST_LOOK)}");
			RoomHudKit.Image(slot, "rd-bench__icon", context.Icons.Get($"item/{content.Item(kind).Art}"));
			if (level > 1)
				RoomHudKit.Text(slot, "rd-bench__level", $"{level}");
		}
	}
}
