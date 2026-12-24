using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>놀이를 멈추고 뜨는 창 둘. 이사할 때 능력 고르기와 팀장 알람</summary>
	public sealed class NoWorkDialogs : IDisposable
	{
		// 연타하던 손이 창을 바로 눌러 버리지 않게
		private const float LOCKED_SECONDS = 0.6f;

		private readonly NoWorkSession session;
		private readonly INoWorkControls controls;
		private readonly VisualElement root;
		private readonly Label title;
		private readonly Label body;
		private readonly VisualElement choices;
		private readonly List<Button> buttons = new();
		private float locked;

		public NoWorkDialogs(RoomGameContext context, NoWorkSession session, INoWorkControls controls)
		{
			this.session = session;
			this.controls = controls;
			FullScreenFrame frame = context.UiRoot.CreateFullScreenFrame(context.UiRoot.ModeHudLayer, "NoWorkDialog");
			root = frame.Root;
			root.styleSheets.Add(context.Settings.CommonStyle);
			root.styleSheets.Add(context.Settings.NoWorkStyle);
			root.AddToClassList("rg-dialog");
			root.AddToClassList("nw-dialog");
			VisualElement center = RoomHudKit.Box(frame.Content, "nw-dialog__center");
			title = RoomHudKit.Text(center, "nw-dialog__title");
			body = RoomHudKit.Text(center, "nw-dialog__body");
			choices = RoomHudKit.Box(center, "nw-dialog__choices");
			root.RegisterCallback<GeometryChangedEvent>(_ => root.EnableInClassList("nw--tall", root.layout.width < root.layout.height));
			Close();
		}

		public void OpenPerks()
		{
			Open(session.Captions.MoveTitle, session.Captions.MoveBody);
			foreach (NoWorkPerkKind kind in session.State.Offers)
			{
				Button button = RoomHudKit.Button(choices, "nw-perk", () => controls.ChoosePerk(kind));
				RoomHudKit.Text(button, "nw-perk__name", session.Captions.PerkName(kind));
				RoomHudKit.Text(button, "nw-perk__body", session.Content.Perk(kind).Description);
				Lock(button);
			}
		}

		public void OpenAlarm()
		{
			NoWorkTexts texts = session.Content.Texts;
			Open(texts.AlarmTitle, texts.AlarmBody);
			Lock(RoomHudKit.TextButton(choices, "nw-dialog__close", texts.AlarmButton, controls.StopAlarm));
		}

		public void Close() => RoomHudKit.Show(root, false);

		public void Tick(float seconds)
		{
			if (locked <= 0f)
				return;
			locked -= seconds;
			if (locked > 0f)
				return;
			foreach (Button button in buttons)
				button.SetEnabled(true);
		}

		public void Dispose() => root.RemoveFromHierarchy();

		private void Open(string titleText, string bodyText)
		{
			title.text = titleText;
			body.text = bodyText;
			choices.Clear();
			buttons.Clear();
			locked = LOCKED_SECONDS;
			RoomHudKit.Show(root, true);
			root.BringToFront();
		}

		private void Lock(Button button)
		{
			button.SetEnabled(false);
			buttons.Add(button);
		}
	}
}
