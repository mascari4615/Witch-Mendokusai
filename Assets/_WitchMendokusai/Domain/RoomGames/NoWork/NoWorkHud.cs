using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면 전체의 배치. 조각마다 자기 글을 스스로 갱신하고 여기는 자리와 폰 배치 전환만</summary>
	public sealed class NoWorkHud : IDisposable
	{
		// 원본에 없는 글. 본편으로 돌아가는 버튼
		private const string EXIT_TEXT = "나가기";

		private readonly VisualElement root;
		private readonly VisualElement body;
		private readonly VisualElement bottom;
		private readonly NoWorkStatusPanel status;
		private readonly NoWorkTapPanel tap;
		private readonly NoWorkJobCards cards;
		private readonly NoWorkRoulettePanel roulette;
		private readonly NoWorkFormulas formulas;

		public NoWorkHud(RoomGameContext context, NoWorkSession session, INoWorkControls controls)
		{
			formulas = session.Formulas;
			FullScreenFrame frame = context.UiRoot.CreateFullScreenFrame(context.UiRoot.ModeHudLayer, "NoWork");
			root = frame.Root;
			root.pickingMode = PickingMode.Ignore;
			root.styleSheets.Add(context.Settings.CommonStyle);
			root.styleSheets.Add(context.Settings.NoWorkStyle);
			root.AddToClassList("rg-hud");

			Field = RoomHudKit.Panel(root, "rg-field");
			Bubble = new NoWorkBubble(root);
			body = frame.Content;
			body.BringToFront();
			status = new NoWorkStatusPanel(body, session, controls);
			RoomHudKit.TextButton(body, "nw-exit", EXIT_TEXT, controls.Exit);
			bottom = RoomHudKit.Box(body, "nw-bottom");
			tap = new NoWorkTapPanel(bottom, session, controls);
			cards = new NoWorkJobCards(bottom, session, context.Icons, controls);
			Tips = new NoWorkTips(root, session.Captions);
			Shop = new NoWorkShopPanel(body, session, context.Icons, Tips, controls);
			roulette = new NoWorkRoulettePanel(body, session, controls);
			Effects = new NoWorkEffects(root);
			Tips.BringToFront();
			root.RegisterCallback<GeometryChangedEvent>(_ => Arrange());
			Arrange();
		}

		/// <summary>방을 누르는 바닥판. 화면 끝까지라 시선 계산의 기준도 됨</summary>
		public VisualElement Field { get; }
		public NoWorkBubble Bubble { get; }
		public NoWorkShopPanel Shop { get; }
		public NoWorkTips Tips { get; }
		public NoWorkEffects Effects { get; }

		/// <summary>스페이스로 누를 때 글이 튀는 자리</summary>
		public Vector2 TapPoint => tap.Center;

		public void PressTap() => tap.Flash();
		public void OpenRoulette() => roulette.Open();

		public void Tick(float seconds, float clock, float punch)
		{
			root.EnableInClassList("nw--fever", formulas.IsFever);
			status.Tick(clock);
			tap.Tick(punch);
			cards.Tick(clock);
			Shop.Tick(seconds);
			roulette.Tick();
			Tips.Tick(seconds);
			Effects.Tick(seconds);
		}

		public void Dispose() => root.RemoveFromHierarchy();

		/// <summary>폰은 가게가 카드 위 가로 줄로 내려오고 카드는 세로로 쌓임</summary>
		private void Arrange()
		{
			bool isTall = root.layout.width < root.layout.height;
			root.EnableInClassList("nw--tall", isTall);
			Shop.Arrange(isTall, isTall ? bottom : body);
			roulette.BringToFront();
		}
	}
}
