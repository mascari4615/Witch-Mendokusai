using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>리그 화면 하나의 바탕. 색과 글꼴, 화면 크기 맞춤, 방향 키와 패드의 칸 이동</summary>
	public sealed class LeagueScreen : IDisposable
	{
		private const string NAV_CLASS = "wm-league-nav";

		private readonly FullScreenFrame frame;
		private readonly VisualElement root;

		public VisualElement Canvas { get; }
		public MenuFocus Focus { get; }
		public IPanel Panel => root.panel;

		/// <summary>모든 리그 화면이 돌려 쓰는 바탕 틀. UIRoot 가 틀을 계속 기억하므로 화면마다 새로 만들지 않음</summary>
		public static FullScreenFrame CreateFrame(UIRoot uiRoot, LeagueHudSettings settings)
		{
			FullScreenFrame frame = uiRoot.CreateFullScreenFrame(uiRoot.ModeHudLayer, "League", persistent: true);
			frame.Root.AddToClassList("wm-fullmenu-palette");
			foreach (StyleSheet style in settings.Styles)
			{
				frame.Root.styleSheets.Add(style);
			}
			SetOpaque(frame, false);
			return frame;
		}

		/// <param name="isOpaque">무대를 완전히 덮는 화면인지</param>
		public LeagueScreen(FullScreenFrame frame, LeagueHudSettings settings, string name, bool isOpaque)
		{
			this.frame = frame;
			SetOpaque(frame, isOpaque);
			root = LeagueUI.Part(frame.Content, "wm-league");
			root.name = name;
			Canvas = LeagueUI.Part(root, "wm-league__canvas");
			root.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(root, Canvas, settings.ReferenceHeight, settings.MinimumWidth));
			Focus = new MenuFocus(root, NAV_CLASS, () => root.panel != null, () => settings.FocusOverlapTolerance, () => settings.FocusAcrossWeight)
			{
				FocusFirst = FocusFirst,
			};
		}

		public void Dispose()
		{
			SetOpaque(frame, false);
			root.RemoveFromHierarchy();
		}

		private static void SetOpaque(FullScreenFrame frame, bool isOpaque)
		{
			frame.Root.EnableInClassList("wm-league--opaque", isOpaque);
			frame.Root.pickingMode = isOpaque ? PickingMode.Position : PickingMode.Ignore;
		}

		/// <param name="id">화면을 다시 그린 뒤 같은 단추에 포커스를 돌려줄 때 찾는 이름. 화면 안에서 하나뿐</param>
		public Button AddButton(VisualElement parent, string id, string text, Action clicked, params string[] classes)
		{
			Button button = LeagueUI.Button(parent, text, () => UiSfx.Play(UiSfxEvent.Confirm), classes);
			button.clicked += clicked;
			button.name = id;
			Focus.Register(button);
			return button;
		}

		private bool FocusFirst()
		{
			List<VisualElement> candidates = Focus.Collect();
			if (candidates.Count == 0)
			{
				return false;
			}
			candidates[0].Focus();
			return true;
		}
	}
}
