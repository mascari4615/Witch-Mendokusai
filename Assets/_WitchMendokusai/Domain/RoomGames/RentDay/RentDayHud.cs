using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>월세 내는 날의 화면 조각을 한데 모음. 무엇을 언제 보일지는 놀이가 정함</summary>
	public sealed class RentDayHud : IDisposable
	{
		private const float SURE_SECONDS = 3f;

		private readonly VisualElement root;
		private readonly VisualElement content;
		private readonly VisualElement ghost;
		private readonly Button restart;
		private readonly Label restartText;
		private readonly IRentDayControls controls;
		private float sureLeft;

		public RentDayHud(RoomGameContext context, RentDayContent rules, IRentDayControls controls)
		{
			this.controls = controls;
			FullScreenFrame frame = context.UiRoot.CreateFullScreenFrame(context.UiRoot.ModeHudLayer, "RentDay");
			root = frame.Root;
			content = frame.Content;
			root.styleSheets.Add(context.Settings.CommonStyle);
			root.styleSheets.Add(context.Settings.RentDayStyle);
			root.AddToClassList("rg-hud");
			Field = RoomHudKit.Panel(root, "rg-field");
			Labels = new RoomLabels(root, context.Stage);
			content.BringToFront();

			VisualElement leftSide = RoomHudKit.Box(content, "rd-left");
			VisualElement rightSide = RoomHudKit.Box(content, "rd-right");
			VisualElement tipLayer = RoomHudKit.Box(content, "rd-layer");
			Tip = new RentDayTip(tipLayer, rules, controls);
			Top = new RentDayTopPanel(leftSide, context, rules, Tip);
			Log = new RentDayLogPanel(leftSide, context, rules);

			VisualElement buttons = RoomHudKit.Box(rightSide, "rd-buttons");
			RentDayLedgerPanel ledger = null;
			RoomHudKit.TextButton(buttons, "rd-buttons__ledger", "정산 기록", () => ledger.Toggle());
			restart = RoomHudKit.Button(buttons, "rd-buttons__button", AskRestart);
			restartText = RoomHudKit.Text(restart, "rg-button__label", "처음부터");
			RoomHudKit.TextButton(buttons, "rd-buttons__button", "모드", controls.OpenMenu);
			RoomHudKit.TextButton(buttons, "rd-buttons__button", "나가기", controls.Exit);
			Bench = new RentDayBenchPanel(rightSide, context, rules, controls, Tip);
			ledger = new RentDayLedgerPanel(rightSide, context, rules);
			Ledger = ledger;

			Cards = new RentDayCardPanel(content, context, rules, controls);
			Banner = new RentDayBanner(content);
			tipLayer.BringToFront();
			ghost = RoomHudKit.Box(root, "rd-ghost");
			RoomHudKit.Show(ghost, false);
			Dialogs = new RentDayDialogs(root, context, rules, controls);
		}

		/// <summary>방을 누르고 끄는 바닥판</summary>
		public VisualElement Field { get; }
		public RoomLabels Labels { get; }
		public RentDayTip Tip { get; }
		public RentDayTopPanel Top { get; }
		public RentDayLogPanel Log { get; }
		public RentDayBenchPanel Bench { get; }
		public RentDayLedgerPanel Ledger { get; }
		public RentDayCardPanel Cards { get; }
		public RentDayBanner Banner { get; }
		public RentDayDialogs Dialogs { get; }

		public void ShowGhost(Sprite icon)
		{
			ghost.style.backgroundImage = new StyleBackground(icon);
			RoomHudKit.Show(ghost, true);
		}

		public void MoveGhost(Vector2 panelPosition)
		{
			Vector2 point = root.WorldToLocal(panelPosition);
			ghost.style.left = point.x;
			ghost.style.top = point.y;
		}

		public void HideGhost() => RoomHudKit.Show(ghost, false);

		public void Tick(float seconds)
		{
			root.EnableInClassList("rg-hud--tall", root.layout.width < root.layout.height);
			Banner.Tick(seconds);
			if (sureLeft <= 0f)
				return;
			sureLeft -= seconds;
			if (sureLeft <= 0f)
				CalmRestart();
		}

		public void Dispose() => root.RemoveFromHierarchy();

		// 한 번에 판을 날리지 않게 두 번 눌러야 새 판
		private void AskRestart()
		{
			if (sureLeft > 0f)
			{
				CalmRestart();
				controls.Restart();
				return;
			}
			sureLeft = SURE_SECONDS;
			restartText.text = "진짜? 한 번 더";
			restart.AddToClassList("rd-buttons__button--sure");
		}

		private void CalmRestart()
		{
			sureLeft = 0f;
			restartText.text = "처음부터";
			restart.RemoveFromClassList("rd-buttons__button--sure");
		}
	}
}
