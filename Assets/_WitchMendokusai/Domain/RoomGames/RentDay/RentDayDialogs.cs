using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면을 덮는 창. 놀이 고르기와 판의 끝</summary>
	public sealed class RentDayDialogs
	{
		private const int SHOWN_PIECES = 5;

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly IRentDayControls controls;
		private readonly VisualElement dim;

		public RentDayDialogs(VisualElement parent, RoomGameContext context, RentDayContent content, IRentDayControls controls)
		{
			this.context = context;
			this.content = content;
			this.controls = controls;
			dim = RoomHudKit.Panel(parent, "rd-dim");
			Hide();
		}

		public void Hide() => RoomHudKit.Show(dim, false);

		public void ShowMenu(Func<RentDayMode, RentDaySaveRecord> saveOf)
		{
			VisualElement box = Open("월세 내는 날");
			foreach (RentDayModeDefinition mode in content.Modes)
			{
				RentDaySaveRecord save = saveOf(mode.Kind);
				string unit = mode.Kind == RentDayMode.Fight ? "밤" : "주";
				Button button = RoomHudKit.Button(box, "rd-menu__mode", () => controls.Enter(mode.Kind));
				RoomHudKit.Text(button, "rd-menu__name", mode.Name);
				RoomHudKit.Text(button, "rd-menu__text", mode.Text);
				string state = save.CanResume && (save.Run.Rent > 0 || save.Run.Day > 0) ? $"{save.Run.Rent}{unit} 버틴 판 이어하기" : "새로 시작";
				RoomHudKit.Text(button, "rd-menu__state", state + (save.Best > 0 ? $", 최고 {save.Best}{unit}" : string.Empty));
			}
			RoomHudKit.TextButton(box, "rd-menu__exit", "나가기", controls.Exit);
		}

		public void ShowOver(RentDaySession session, bool hasWon, int best)
		{
			RentDayRun run = session.Run;
			VisualElement box = Open(hasWon ? "달까지 버텼다" : "출근한다");
			RoomHudKit.Text(box, "rd-dialog__text", Ending(session, hasWon));
			VisualElement row = RoomHudKit.Box(box, "rd-dialog__pieces");
			foreach (RentDayPiece piece in run.Pieces.OrderByDescending(piece => piece.Level).ThenByDescending(piece => piece.Grown).Take(SHOWN_PIECES))
				RoomHudKit.Image(row, "rd-dialog__piece", context.Icons.Get($"item/{content.Item(piece.Kind).Art}"));
			RoomHudKit.Text(box, "rd-dialog__text", session.IsFight
				? $"제일 세게 때린 밤 {RentDayText.Short(run.BestSum)}. 최고 기록 {best}밤."
				: $"제일 많이 번 날 {RentDayText.Amount(run.BestSum, false)} 원. 최고 기록 {best}주.");
			if (hasWon)
				RoomHudKit.TextButton(box, "rd-go", "계속 안 나간다", controls.KeepGoing);
			else
				RoomHudKit.TextButton(box, "rd-go", "다시 퇴사한다", controls.Restart);
			RoomHudKit.TextButton(box, "rd-menu__exit", "모드 고르기", controls.OpenMenu);
		}

		private static string Ending(RentDaySession session, bool hasWon)
		{
			RentDayRun run = session.Run;
			if (session.IsFight)
				return hasWon ? "스무 밤 동안 다 막아 냈다. 여기부터는 더 센 것이 계속 온다." : $"{run.Rent + 1}번째 밤에 의지가 꺾였다.";
			double due = session.Shop.Due;
			return hasWon
				? "열두 주 동안 한 번도 출근하지 않았다. 여기부터는 월세가 계속 오른다."
				: $"월세 {RentDayText.Amount(due, false)} 원에서 {RentDayText.Amount(due - run.Cash, false)} 모자랐다. {run.Rent}주 버텼다.";
		}

		private VisualElement Open(string title)
		{
			dim.Clear();
			RoomHudKit.Show(dim, true);
			VisualElement box = RoomHudKit.Panel(dim, "rd-dialog");
			RoomHudKit.Text(box, "rd-dialog__title", title);
			return box;
		}
	}
}
