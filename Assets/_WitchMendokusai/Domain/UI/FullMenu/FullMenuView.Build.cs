using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 전체 메뉴의 화면 트리. 모양은 FullMenu.uss
	public partial class FullMenuView
	{
		private const string NAV_CLASS = "wm-fullmenu-nav";
		private const string HIDDEN_CLASS = "wm-fullmenu--hidden";
		private const string MENU_CLASS = "wm-escmenu";
		private const string TILE_CLASS = "wm-escmenu-tile";
		private const string BIG_TILE_CLASS = "wm-escmenu-tile--big";
		private const string WIDE_TILE_CLASS = "wm-escmenu-tile--wide";
		private const string MID_TILE_CLASS = "wm-escmenu-tile--mid";
		private const string TOUCH_TILE_CLASS = "wm-escmenu-tile--touch";
		private const string SYSTEM_CLASS = "wm-escmenu-system";
		private const string KEY_TEXT_CLASS = "wm-escmenu-key__text";

		// 메뉴 항목 하나. Hotkey 가 있으면 그 단축키가 이 빌드에서 보일 때만 항목을 보이고 키 글자를 옆에 붙임
		private sealed class Entry
		{
			public InputEventType? Hotkey;
			public Action Run;
			public bool TouchOnly;
			// 있으면 열 때마다 물어 거짓이면 숨김 (지금 자리에서 할 수 없는 동작)
			public Func<bool> IsAvailable;
			public Button Button;
		}

		private readonly List<Entry> entries = new();

		private Label nyangLabel;
		private Label placeLabel;
		private Label placeSubLabel;
		private Label timeLabel;
		private Label dayLabel;
		private Label dollNameLabel;
		private Label dollLevelLabel;
		private MenuDiamondImage dollPortrait;
		private Button closeButton;
		private Texture2D glowTexture;
		private MenuBackdrop backdrop;
		private VisualElement touchRow;
		private Image coreImage;

		private void SetBlurred(bool isBlurred) => backdrop.SetBlurred(isBlurred);

		private void Update() => backdrop.Repaint();

		private void BuildUI()
		{
			// 배경: 흐린 게임 화면. 화면 끝까지라 container 에. UI 연출을 끄면 단색 막 (USS)
			backdrop = new MenuBackdrop(container, Settings.BlurOutput);
			container.AddToClassList(MENU_CLASS);

			stage = new VisualElement();
			stage.AddToClassList("wm-fullmenu__stage");
			stage.AddToClassList("wm-escmenu__stage");
			safeContent.Add(stage);
			safeContent.RegisterCallback<GeometryChangedEvent>(_ => FitStage());

			BuildCore();
			BuildPlace();
			BuildClose();
			BuildGrid();
			BuildMe();
			BuildClock();
		}

		private void BeginLayoutEdit()
		{
			Close();
			GetComponent<MobileControlsView>().BeginLayoutEdit();
		}

		// 가운데 코어와 마름모 틀. 오른쪽 칸 묶음을 뺀 왼쪽 자리의 가운데
		private void BuildCore()
		{
			VisualElement area = Part(stage, "wm-escmenu-core-area");
			VisualElement core = Part(area, "wm-escmenu-core");
			Part(core, "wm-escmenu-core__fill");
			Part(core, "wm-escmenu-core__line");
			Part(core, "wm-escmenu-core__pin");

			VisualElement glow = Part(core, "wm-escmenu-core__glow");
			glowTexture = MenuStage.CreateGlowTexture(Settings.GlowTextureSize, "FullMenuGlow");
			glow.style.backgroundImage = new StyleBackground(glowTexture);

			// 그림은 처음 열 때 연결 (EnsureCoreStage)
			coreImage = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
			coreImage.AddToClassList("wm-escmenu-core__model");
			core.Add(coreImage);
		}

		private void BuildPlace()
		{
			VisualElement place = Part(stage, "wm-escmenu-place");
			placeLabel = Text(place, "wm-escmenu-place__name");
			// 던전 안에서는 큰 글이 던전 이름, 이 줄이 그 던전이 쓰는 스테이지 이름
			placeSubLabel = Text(place, "wm-escmenu-place__sub");
		}

		private void BuildClose()
		{
			closeButton = new Button(Close);
			closeButton.AddToClassList("wm-escmenu-close");
			Text(closeButton, "wm-escmenu-close__label").text = "닫기";
			Label key = KeyHint.KeyOnly(Text(closeButton, "wm-escmenu-close__key"));
			key.text = "ESC";
			VisualElement mark = Part(closeButton, "wm-escmenu-close__mark");
			Part(mark, "wm-escmenu-close__diamond");
			Part(mark, "wm-escmenu-close__bar").AddToClassList("wm-escmenu-close__bar--first");
			Part(mark, "wm-escmenu-close__bar").AddToClassList("wm-escmenu-close__bar--second");
			RegisterNav(closeButton);
			stage.Add(closeButton);
		}

		private void BuildGrid()
		{
			VisualElement grid = Part(stage, "wm-escmenu-grid");

			VisualElement bigRow = Part(grid, "wm-escmenu-row");
			bigRow.AddToClassList("wm-escmenu-row--big");
			AddWindowEntry(bigRow, BIG_TILE_CLASS, Settings.InventoryIcon, "인벤토리", "장비와 재료", InputEventType.Inventory).Button.AddToClassList(WIDE_TILE_CLASS);
			AddWindowEntry(bigRow, BIG_TILE_CLASS, Settings.QuestIcon, "퀘스트", "의뢰와 목표", InputEventType.QuestToggle);

			VisualElement midRow = Part(grid, "wm-escmenu-row");
			midRow.AddToClassList("wm-escmenu-row--mid");
			AddWindowEntry(midRow, MID_TILE_CLASS, Settings.AchievementIcon, "업적", "모은 기록", InputEventType.AchievementToggle);
			AddWindowEntry(midRow, MID_TILE_CLASS, Settings.MagicBookIcon, "마도서", "배운 마법", InputEventType.MagicBookToggle);
			AddWindowEntry(midRow, MID_TILE_CLASS, Settings.DollIcon, "인형", "편성과 상태", InputEventType.DollToggle);
			AddWindowEntry(midRow, MID_TILE_CLASS, Settings.DiscoveryIcon, "도감", "만난 것들", InputEventType.DiscoveryToggle);

			// 폰에만: 키 하나에 매달린 조작과 버튼 자리 옮기기. 예전 폰 창 서랍에 있던 것
			touchRow = Part(grid, "wm-escmenu-row");
			touchRow.AddToClassList("wm-escmenu-row--touch");
			AddTouchWindowEntry("시점", InputEventType.CameraViewCycle);
			AddTouchWindowEntry("1인칭", InputEventType.CameraPerspectiveToggle);
			AddTouchWindowEntry("건축", InputEventType.BuildModeToggle);
			AddEntry(touchRow, TOUCH_TILE_CLASS, "자리 옮기기", null, Icons.LayoutEdit, BeginLayoutEdit).TouchOnly = true;

			VisualElement system = Part(grid, "wm-escmenu-row");
			system.AddToClassList("wm-escmenu-row--system");
			AddEntry(system, SYSTEM_CLASS, "설정", null, Settings.SettingIcon, OpenSetting);
			// 던전 판 중에만. 예전 설정창 버튼. 메뉴는 월드에서만 열려 로비로를 숨길 일이 없음
			AddEntry(system, SYSTEM_CLASS, "던전 포기", null, Settings.DungeonExitIcon, AskDungeonExit).IsAvailable = () => LobbyManager.IsRunInProgress;
			AddEntry(system, SYSTEM_CLASS, "로비로", null, Settings.LobbyIcon, GoToLobby).Button.tooltip = SettingView.LOBBY_TOOLTIP;
			AddEntry(system, SYSTEM_CLASS, "게임 종료", null, Settings.QuitIcon, AskQuit);
		}

		private void AddTouchWindowEntry(string label, InputEventType hotkey)
			=> AddWindowEntry(touchRow, TOUCH_TILE_CLASS, Icons.For(hotkey), label, null, hotkey).TouchOnly = true;

		private void BuildMe()
		{
			VisualElement me = Part(stage, "wm-escmenu-me");
			dollPortrait = new MenuDiamondImage();
			dollPortrait.AddToClassList("wm-escmenu-me__portrait");
			me.Add(dollPortrait);
			Part(dollPortrait, "wm-escmenu-me__frame");

			VisualElement texts = Part(me, "wm-escmenu-me__texts");
			VisualElement nameRow = Part(texts, "wm-escmenu-me__row");
			dollNameLabel = Text(nameRow, "wm-escmenu-me__name");
			dollLevelLabel = Text(nameRow, "wm-escmenu-me__level");

			VisualElement nyang = Part(texts, "wm-escmenu-me__row");
			nyang.AddToClassList("wm-escmenu-me__row--coin");
			nyang.Add(MakeIcon(Settings.CoinIcon, "wm-escmenu-me__coin"));
			nyangLabel = Text(nyang, "wm-escmenu-me__nyang");
		}

		private void BuildClock()
		{
			VisualElement clock = Part(stage, "wm-escmenu-clock");
			dayLabel = Text(clock, "wm-escmenu-clock__day");
			timeLabel = Text(clock, "wm-escmenu-clock__time");
		}

		private static VisualElement Part(VisualElement parent, string ussClass)
		{
			VisualElement part = new VisualElement { pickingMode = PickingMode.Ignore };
			part.AddToClassList(ussClass);
			parent.Add(part);
			return part;
		}

		private static Label Text(VisualElement parent, string ussClass)
		{
			Label label = new Label { pickingMode = PickingMode.Ignore };
			label.AddToClassList(ussClass);
			parent.Add(label);
			return label;
		}

		private Entry AddWindowEntry(VisualElement parent, string ussClass, Texture2D icon, string label, string description, InputEventType hotkey)
		{
			Entry entry = AddEntry(parent, ussClass, label, description, icon, () => OpenWindow(hotkey));
			entry.Hotkey = hotkey;
			AddKeyLabel(entry);
			return entry;
		}

		private Entry AddEntry(VisualElement parent, string ussClass, string label, string description, Texture2D icon, Action run)
		{
			Entry entry = new Entry { Run = run };
			Button button = new Button(() =>
			{
				// 닫히는 중에 들어온 확인 입력은 버림
				if (IsOpen == false)
					return;
				UiSfx.Play(UiSfxEvent.Confirm);
				entry.Run();
			});
			string baseClass = ussClass == SYSTEM_CLASS ? SYSTEM_CLASS : TILE_CLASS;
			button.AddToClassList(baseClass);
			button.AddToClassList(ussClass);
			button.Add(MakeIcon(icon, baseClass + "__icon"));

			VisualElement texts = Part(button, baseClass + "__texts");
			Text(texts, baseClass + "__label").text = label;
			if (string.IsNullOrEmpty(description) == false)
				Text(texts, baseClass + "__desc").text = description;

			RegisterNav(button);
			parent.Add(button);
			entry.Button = button;
			entries.Add(entry);
			return entry;
		}

		// 단축키 글자 (마름모 칸). 손가락 조작에서는 KeyHint 규칙으로 숨음
		private static void AddKeyLabel(Entry entry)
		{
			string path = KeybindRegistry.GetCurrentPath(entry.Hotkey.Value);
			if (string.IsNullOrEmpty(path))
				return;
			VisualElement key = KeyHint.KeyOnly(Part(entry.Button, "wm-escmenu-key"));
			Part(key, "wm-escmenu-key__frame");
			Text(key, KEY_TEXT_CLASS).text = KeybindFormat.FormatPath(path);
		}

		// 설정창 키 탭에서 키를 바꾼 뒤 메뉴를 다시 열 때 글자를 맞춤
		private static void RefreshKeyLabel(Entry entry)
		{
			if (entry.Hotkey.HasValue == false)
				return;
			Label key = entry.Button.Q<Label>(className: KEY_TEXT_CLASS);
			if (key != null)
				key.text = KeybindFormat.FormatPath(KeybindRegistry.GetCurrentPath(entry.Hotkey.Value));
		}

		private static VisualElement MakeIcon(Texture2D texture, string ussClass)
		{
			VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
			icon.AddToClassList(ussClass);
			icon.style.backgroundImage = new StyleBackground(texture);
			return icon;
		}

		// 이 빌드에서 숨는 단축키의 항목은 메뉴에서도 숨김. 폰 전용 칸은 지금 조작 방식에 맞춰
		private void RefreshEntries()
		{
			bool isTouch = inputManager.IsTouchMode;
			foreach (Entry entry in entries)
			{
				bool visible = entry.Hotkey.HasValue == false || KeybindRegistry.IsEnabledInThisBuild(entry.Hotkey.Value);
				if (entry.TouchOnly && isTouch == false)
					visible = false;
				if (entry.IsAvailable != null && entry.IsAvailable() == false)
					visible = false;
				entry.Button.EnableInClassList(HIDDEN_CLASS, visible == false);
				RefreshKeyLabel(entry);
			}
			touchRow.EnableInClassList(HIDDEN_CLASS, isTouch == false);
		}

		private void FitStage() => MenuStage.Fit(safeContent, stage, Settings.ReferenceHeight, Settings.MinimumWidth);
	}
}
