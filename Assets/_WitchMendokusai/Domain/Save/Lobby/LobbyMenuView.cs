using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 시작 화면의 메뉴 줄, 버전, 저작권 표기. 풍경과 로고는 씬 그대로 보이고 판은 줄마다만.
	/// 치수는 1920x1080 기준 (MenuStage.Fit), 모양은 LobbyMenu.uss 와 MenuWindow.uss.
	/// 씬 소속이라 로비를 떠나면 UIRoot 가 떼어 냄
	/// </summary>
	public sealed class LobbyMenuView
	{
		private readonly VisualElement root;
		private readonly VisualElement list;
		private readonly MenuFocus focus;
		private readonly List<Button> rows = new();
		private Button selectedRow;
		private bool isLocked;

		public bool IsShown { get; private set; }

		public LobbyMenuView(UIRoot uiRoot, string version, string copyright)
		{
			FullMenuSettings settings = uiRoot.FullMenuView.Settings;
			// 설정, 세이브 알림, 단축키 안내가 모두 위에 덮이게 가장 아래 층
			FullScreenFrame frame = uiRoot.CreateFullScreenFrame(uiRoot.HudLayer, nameof(LobbyMenuView));
			root = frame.Root;
			root.pickingMode = PickingMode.Ignore;
			root.AddToClassList(MenuWindow.MENU_CLASS);
			root.AddToClassList("wm-lobby");

			VisualElement stage = MenuWindow.Part(frame.Content, "wm-menu__stage");
			frame.Content.RegisterCallback<GeometryChangedEvent>(_ => MenuStage.Fit(frame.Content, stage, settings.ReferenceHeight, settings.MinimumWidth));

			list = MenuWindow.Part(stage, "wm-lobby__list");
			MenuWindow.Text(stage, "wm-lobby__copyright").text = copyright;
			MenuWindow.Text(stage, "wm-lobby__version").text = version;

			focus = new MenuFocus(root, WMWindow.NAV_CLASS, () => IsShown && isLocked == false, () => settings.NavOverlapTolerance, () => settings.NavAcrossWeight)
			{
				FocusFirst = FocusSelected,
			};

			UIMotion.SetInstant(root, false);
			root.schedule.Execute(KeepFocus).Every(0);
		}

		/// <param name="index">위에서 몇 번째 줄</param>
		public Button InsertRow(int index, string text, Action onChosen)
		{
			Button row = new(() =>
			{
				if (IsShown && isLocked == false)
					onChosen();
			});
			row.AddToClassList(MenuWindow.TILE_CLASS);
			row.AddToClassList(MenuWindow.ROW_CLASS);
			row.AddToClassList("wm-lobby__row");
			MenuWindow.Text(row, "wm-menu-row__name").text = text;
			row.RegisterCallback<FocusInEvent>(_ => Select(row));
			focus.Register(row);
			rows.Insert(index, row);
			list.Insert(index, row);
			if (selectedRow == null)
				Select(row);
			return row;
		}

		public void RemoveRow(Button row)
		{
			rows.Remove(row);
			row.RemoveFromHierarchy();
			if (selectedRow == row)
				Select(rows[0]);
		}

		public void Show()
		{
			IsShown = true;
			UIMotion.Show(root);
		}

		/// <summary>월드로 떠나는 중. 막이 덮이는 동안 다시 눌리지 않게</summary>
		public void Lock() => isLocked = true;

		private void Select(Button row)
		{
			selectedRow?.RemoveFromClassList(MenuWindow.ROW_SELECTED_CLASS);
			selectedRow = row;
			selectedRow.AddToClassList(MenuWindow.ROW_SELECTED_CLASS);
		}

		// 처음 열렸을 때, 위의 창이 닫혔을 때, 빈 곳을 눌렀을 때 포커스가 비면 고른 줄로
		private void KeepFocus()
		{
			if (IsShown && isLocked == false && root.focusController.focusedElement == null && IsOnTop())
				FocusSelected();
		}

		// 설정이나 알림이 덮고 있으면 확인 키가 뒤의 메뉴로 오면 안 됨
		private bool IsOnTop()
		{
			VisualElement picked = root.panel.Pick(selectedRow.worldBound.center);
			return picked != null && root.Contains(picked);
		}

		private bool FocusSelected()
		{
			selectedRow.Focus();
			return true;
		}
	}
}
