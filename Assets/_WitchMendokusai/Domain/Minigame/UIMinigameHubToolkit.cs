using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 티메토의 시뮬레이션 콘솔. 게임 속 게임을 고르고 들어가는 창. 왼쪽 목록, 오른쪽 소개와 시작.
	/// 들어가기는 모드만 바꿈. 카메라, 입력, 매치는 각 모드 컨트롤러가 OnModeChanged 로 맡음
	/// </summary>
	public class UIMinigameHubToolkit : MenuWindowPanel
	{
		[Inject] internal GameModeManager gameModeManager;

		private readonly List<VisualElement> rows = new();
		private List<MinigameEntrySO> entries = new();
		private int selected;

		private VisualElement list;
		private Label nameLabel;
		private Label playLabel;
		private Label taglineLabel;
		private Label descriptionLabel;
		private Button startButton;
		private Button closeButton;

		public override string Name => "시뮬레이션 콘솔";
		protected override string WindowId => nameof(UIMinigameHubToolkit);

		private VisualElement SelectedRow => entries.Count > 0 ? rows[selected] : closeButton;

		protected override void Build()
		{
			Window.name = nameof(UIMinigameHubToolkit); // 플레이 검증이 이 이름으로 찾음
			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList("wm-hub__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = Name;

			list = MenuWindow.Part(Window.Stage, "wm-hub__list");

			VisualElement detail = MenuWindow.Part(Window.Stage, "wm-menu-detail");
			detail.AddToClassList(MenuWindow.TILE_CLASS);
			nameLabel = MenuWindow.Text(detail, "wm-menu-detail__name");
			taglineLabel = MenuWindow.Text(detail, "wm-hub__tagline");
			descriptionLabel = MenuWindow.Text(detail, "wm-hub__description");
			playLabel = MenuWindow.Text(detail, "wm-hub__plays");
			startButton = new Button(EnterSelected);
			startButton.ClearClassList();
			startButton.AddToClassList(MenuWindow.TILE_CLASS);
			startButton.AddToClassList("wm-menu-action");
			startButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(startButton, "wm-menu-action__label").text = "시작";
			detail.Add(startButton);

			closeButton = Window.AddCloseButton();
			Window.InitialFocus = () => SelectedRow;
			Window.NavigationStep = Step;
		}

		public override void SetNPC(NPCObject npc)
		{
			entries = NPCUtil.GetMinigameEntries(npc.Data);
			selected = 0;
			rows.Clear();
			list.Clear();
			foreach (MinigameEntrySO entry in entries)
				AddRow(entry);
		}

		/// <summary>NPC 메뉴에서 게임을 골라 들어온 경우. 창이 열린 뒤 그 게임을 고른 상태로</summary>
		public void ShowEntry(MinigameEntrySO entry)
		{
			int index = entries.IndexOf(entry);
			if (index < 0)
				return;
			Select(index);
			rows[index].schedule.Execute(rows[index].Focus);
		}

		public override void UpdateUI() => Select(selected);

		private void AddRow(MinigameEntrySO entry)
		{
			int index = rows.Count;
			VisualElement row = MenuWindow.Part(list, MenuWindow.ROW_CLASS);
			row.AddToClassList(MenuWindow.TILE_CLASS);
			row.AddToClassList(WMWindow.NAV_CLASS);
			row.pickingMode = PickingMode.Position;
			row.focusable = true;
			MenuWindow.Text(row, "wm-menu-row__name").text = entry.Name;
			// 누르기와 방향 키 모두 포커스가 곧 고르기. 확인 키는 시작 버튼으로 옮겨 감
			row.RegisterCallback<FocusInEvent>(_ => Select(index));
			row.RegisterCallback<NavigationSubmitEvent>(evt =>
			{
				evt.StopPropagation();
				startButton.Focus();
			});
			rows.Add(row);
		}

		private void Select(int index)
		{
			selected = index;
			for (int i = 0; i < rows.Count; i++)
				rows[i].EnableInClassList(MenuWindow.ROW_SELECTED_CLASS, i == index);

			bool hasEntry = entries.Count > 0;
			startButton.SetEnabled(hasEntry);
			if (hasEntry == false)
			{
				nameLabel.text = "아직 할 수 있는 시뮬레이션이 없음";
				taglineLabel.text = string.Empty;
				descriptionLabel.text = string.Empty;
				playLabel.text = string.Empty;
				return;
			}
			MinigameEntrySO entry = entries[index];
			int plays = GetPlayCount(entry.TargetGameMode);
			nameLabel.text = entry.Name;
			taglineLabel.text = entry.Tagline;
			descriptionLabel.text = entry.Description;
			playLabel.text = plays > 0 ? $"플레이 {plays}회" : "첫 도전";
		}

		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			bool isStartable = entries.Count > 0;
			if (current == closeButton)
				return direction == NavigationMoveEvent.Direction.Down && isStartable ? startButton
					: direction == NavigationMoveEvent.Direction.Left ? SelectedRow : current;
			if (current == startButton)
				return direction == NavigationMoveEvent.Direction.Left ? SelectedRow
					: direction == NavigationMoveEvent.Direction.Up ? closeButton : current;
			return direction switch
			{
				NavigationMoveEvent.Direction.Up => selected > 0 ? rows[selected - 1] : closeButton,
				NavigationMoveEvent.Direction.Down => rows[Mathf.Min(selected + 1, rows.Count - 1)],
				NavigationMoveEvent.Direction.Right => startButton,
				_ => current,
			};
		}

		private void EnterSelected()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			MinigameEntrySO entry = entries[selected];
			CountPlay(entry.TargetGameMode);
			Window.Close();
			gameModeManager.SetMode(entry.TargetGameMode);
		}

		private static string PlayKey(GameMode mode) => $"WM_MINIGAME_PLAYS_{(int)mode}";

		private static int GetPlayCount(GameMode mode) => PlayerPrefs.GetInt(PlayKey(mode), 0);

		private static void CountPlay(GameMode mode)
		{
			PlayerPrefs.SetInt(PlayKey(mode), GetPlayCount(mode) + 1);
			PlayerPrefs.Save();
		}
	}
}
