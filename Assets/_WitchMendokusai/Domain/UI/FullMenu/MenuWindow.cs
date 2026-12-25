using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 화면 전체를 덮는 창. 취소 키, 칸 이동, 집은 물건 되돌리기는 WMWindow 그대로, 모양은 ESC 메뉴 결 (흐린 게임 화면, 1080 기준 무대).
	/// 내용은 Stage 에 1920x1080 기준 좌표로 넣음. 모양은 MenuWindow.uss
	/// 시안과 결정: memo wm/design/fullscreen-windows-20261223
	/// </summary>
	public class MenuWindow : WMWindow
	{
		public const string MENU_CLASS = "wm-menu";
		/// <summary>오른쪽 아래가 잘린 판. 칸, 목록 줄, 상세</summary>
		public const string TILE_CLASS = "wm-menu-tile";

		/// <summary>목록 한 줄</summary>
		public const string ROW_CLASS = "wm-menu-row";
		public const string ROW_SELECTED_CLASS = "wm-menu-row--selected";

		public VisualElement Stage { get; }

		public override bool IsFullScreen => true;

		private readonly MenuBackdrop backdrop;
		private VisualElement lastFocused;

		public MenuWindow(UIRoot uiRoot, string windowId)
		{
			FullMenuSettings settings = uiRoot.FullMenuView.Settings;
			WindowId = windowId;
			RemoveFromClassList(UIMotion.POP);
			AddToClassList(MENU_CLASS);
			// 작은 창 안쪽 규칙 (여백, 12px 글자) 을 받지 않게
			Content.RemoveFromClassList(USS_CONTENT);
			Content.AddToClassList("wm-menu__content");

			backdrop = new MenuBackdrop(this, settings.BlurOutput);
			schedule.Execute(backdrop.Repaint).Every(0);

			Stage = Part(Content, "wm-menu__stage");
			Content.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(Content, Stage, settings.ReferenceHeight, settings.MinimumWidth));

			OnOpened += () => backdrop.SetBlurred(UIEffects.Enabled);
			OnClosed += () => backdrop.SetBlurred(false);
			// 열린 채 씬이 바뀌면 흐림 요청이 남음
			RegisterCallback<DetachFromPanelEvent>(_ => backdrop.SetBlurred(false));
			RegisterCallback<FocusInEvent>(KeepFocus);

			uiRoot.WindowsLayer.Add(this);
			uiRoot.RegisterFullScreenFrame(this, Content);
		}

		/// <summary>닫기 버튼. 다른 칸보다 뒤에 넣어야 덮이지 않음</summary>
		public Button AddCloseButton()
		{
			Button button = CreateCloseButton("닫기", Close);
			button.AddToClassList(NAV_CLASS);
			Stage.Add(button);
			return button;
		}

		/// <summary>닫기 버튼 모양만. 이 창을 쓰지 않는 전체 화면 (설정) 도 같이 씀</summary>
		public static Button CreateCloseButton(string label, Action close)
		{
			Button button = new(close) { name = "MenuClose" };
			button.AddToClassList("wm-menu-close");
			Text(button, "wm-menu-close__label").text = label;
			KeyHint.KeyOnly(Text(button, "wm-menu-close__label")).text = "ESC";
			VisualElement mark = Part(button, "wm-menu-close__mark");
			Part(mark, "wm-menu-close__diamond");
			Part(mark, "wm-menu-close__bar").AddToClassList("wm-menu-close__bar--first");
			Part(mark, "wm-menu-close__bar").AddToClassList("wm-menu-close__bar--second");
			return button;
		}

		public static VisualElement Part(VisualElement parent, string className)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			part.AddToClassList(className);
			parent.Add(part);
			return part;
		}

		public static Label Text(VisualElement parent, string className)
		{
			Label label = new() { pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}

		/// <summary>
		/// 도트 그림. 반 배 단위로만 키워 뭉개지지 않게 하고, 칸보다 큰 그림은 줄임. 자리는 USS, 크기는 여기서
		/// </summary>
		/// <param name="maxSize">무대 좌표의 한 변</param>
		public static void SetPicture(VisualElement picture, Sprite sprite, float maxSize)
		{
			picture.style.backgroundImage = new StyleBackground(sprite);
			if (sprite == null)
				return;
			float longSide = Mathf.Max(sprite.rect.width, sprite.rect.height);
			float scale = longSide > maxSize ? maxSize / longSide : Mathf.Floor(maxSize / longSide * 2f) / 2f;
			picture.style.width = sprite.rect.width * scale;
			picture.style.height = sprite.rect.height * scale;
		}

		// 빈 곳을 누르면 창 자신이 포커스를 받아 이동 키가 뒤의 인물을 움직임. 마지막 칸으로 되돌림
		private void KeepFocus(FocusInEvent evt)
		{
			if (evt.target != this)
			{
				lastFocused = evt.target as VisualElement;
				return;
			}
			if (IsOpen == false)
				return;
			if (lastFocused != null && Contains(lastFocused) && lastFocused.worldBound.width > 0f)
				lastFocused.Focus();
			else
				FocusInitial();
		}
	}
}
