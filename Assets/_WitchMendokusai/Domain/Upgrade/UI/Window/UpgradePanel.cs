using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>
	/// 영구 강화 화면. 분류마다 한 줄, 오른쪽 상세에서 강화와 환불. 사고 되돌린 자리에서 바로 저장.
	/// 방향 키로 고르고 확인 키로 강화. 줄 끝에서 오른쪽은 버튼, 맨 위에서 위는 전체 초기화
	/// </summary>
	public class UpgradePanel : MenuWindowPanel
	{
		private const string USS_ASKING = "wm-upgrade--asking";

		private SurvivalUITheme theme;
		// 분류 순서대로 한 줄씩
		private readonly List<List<UpgradeCell>> rows = new();
		private UpgradeCell selectedCell;
		private UpgradeDetail detail;
		private Label walletLabel;
		private Button resetAllButton;
		private Button closeButton;
		private Label askAmount;
		private Button askNo;
		private Button askYes;
		private bool isAsking;

		private SOManager soManager;
		private DataManager dataManager;

		public override string Name => "영구 강화";
		protected override string WindowId => "Upgrade";

		private int Nyang => dataManager.GameStat[GameStatType.NYANG];
		private IEnumerable<UpgradeCell> Cells => rows.SelectMany(row => row);

		[Inject]
		public void Construct(SOManager soManager, DataManager dataManager)
		{
			this.soManager = soManager;
			this.dataManager = dataManager;
		}

		/// <summary>패널 묶음이 Init 을 부르기 전에</summary>
		public void SetTheme(SurvivalUITheme newTheme) => theme = newTheme;

		public static string CategoryClassOf(UpgradeCategory category) => "wm-upgrade-category--" + (int)category;

		protected override void Build()
		{
			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList("wm-upgrade__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = Name;

			VisualElement wallet = MenuWindow.Part(Window.Stage, "wm-upgrade__wallet");
			MenuWindow.Part(wallet, "wm-menu-coin");
			walletLabel = MenuWindow.Text(wallet, "wm-upgrade__wallet-value");

			BuildRows();

			detail = new UpgradeDetail(Buy, Refund, ResetSelected);
			Window.Stage.Add(detail);

			resetAllButton = new Button(() => Ask(true));
			resetAllButton.AddToClassList(MenuWindow.TILE_CLASS);
			resetAllButton.AddToClassList("wm-menu-sub-action");
			resetAllButton.AddToClassList("wm-upgrade__reset-all");
			resetAllButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(resetAllButton, "wm-menu-sub-action__label").text = "전체 초기화";
			Window.Stage.Add(resetAllButton);
			closeButton = Window.AddCloseButton();
			BuildAsk();

			Window.InitialFocus = () => selectedCell;
			Window.NavigationStep = Step;
			Window.CancelHandler = () =>
			{
				if (isAsking == false)
					return false;
				Ask(false);
				return true;
			};
			Window.OnClosed += () => SetAsking(false);
		}

		private void BuildRows()
		{
			IEnumerable<IGrouping<UpgradeCategory, UpgradeData>> groups = soManager.DataSOs[typeof(UpgradeData)].Values.Cast<UpgradeData>()
				.OrderBy(upgrade => upgrade.Category).ThenBy(upgrade => upgrade.DisplayOrder)
				.GroupBy(upgrade => upgrade.Category);
			foreach (IGrouping<UpgradeCategory, UpgradeData> group in groups)
			{
				VisualElement line = MenuWindow.Part(Window.Stage, "wm-upgrade__line");
				line.AddToClassList("wm-upgrade__line--" + rows.Count);
				line.AddToClassList(CategoryClassOf(group.Key));
				// 두 낱말이면 두 줄. 그냥 두면 낱말 가운데서 끊김
				MenuWindow.Text(line, "wm-upgrade__category").text = theme.Style(group.Key).DisplayName.Replace(' ', '\n');

				List<UpgradeCell> row = new();
				foreach (UpgradeData upgrade in group)
				{
					UpgradeCell cell = new(upgrade);
					// 누르기와 방향 키 모두 포커스가 곧 고르기
					cell.RegisterCallback<FocusInEvent>(_ => Select(cell));
					cell.RegisterCallback<NavigationSubmitEvent>(evt =>
					{
						evt.StopPropagation();
						Buy();
					});
					line.Add(cell);
					row.Add(cell);
				}
				rows.Add(row);
			}
			selectedCell = rows[0][0];
		}

		private void BuildAsk()
		{
			VisualElement veil = new();
			veil.AddToClassList("wm-upgrade__ask");
			VisualElement box = MenuWindow.Part(veil, "wm-upgrade__ask-box");
			box.AddToClassList(MenuWindow.TILE_CLASS);
			MenuWindow.Text(box, "wm-upgrade__ask-text").text = "모든 강화를 초기화하고\n쓴 냥을 돌려받을까요?";
			VisualElement amount = MenuWindow.Part(box, "wm-upgrade__ask-amount");
			MenuWindow.Part(amount, "wm-menu-coin");
			askAmount = MenuWindow.Text(amount, "wm-upgrade__wallet-value");

			VisualElement buttons = MenuWindow.Part(box, "wm-upgrade__ask-buttons");
			askNo = AddAskButton(buttons, "취소", "wm-menu-sub-action", () => Ask(false));
			askYes = AddAskButton(buttons, "전체 초기화", "wm-upgrade__ask-yes", ResetAll);
			Window.Stage.Add(veil);
		}

		private static Button AddAskButton(VisualElement parent, string text, string className, Action onClick)
		{
			Button button = new(onClick);
			button.AddToClassList(className);
			button.AddToClassList("wm-upgrade__ask-button");
			button.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(button, "wm-menu-sub-action__label").text = text;
			parent.Add(button);
			return button;
		}

		public override void UpdateUI()
		{
			int nyang = Nyang;
			walletLabel.text = nyang.ToString("N0");
			foreach (UpgradeCell cell in Cells)
			{
				cell.Refresh(nyang);
				cell.SetSelected(cell == selectedCell);
			}
			detail.Show(selectedCell.Upgrade, nyang);
			resetAllButton.SetEnabled(Cells.Any(cell => cell.Upgrade.CurLevel > 0));
		}

		private void Select(UpgradeCell cell)
		{
			if (cell == selectedCell)
				return;
			selectedCell = cell;
			UpdateUI();
		}

		private void Buy()
		{
			if (selectedCell.Upgrade.TryUpgrade(dataManager.GameStat, out UpgradeFailReason reason, out _))
				Commit(UiSfxEvent.Purchase);
			else
				UiSfx.Play(reason == UpgradeFailReason.MaxLevel ? UiSfxEvent.Blocked : UiSfxEvent.PurchaseFail);
		}

		private void Refund()
		{
			if (selectedCell.Upgrade.TryDowngrade(dataManager.GameStat, out _, out _))
				Commit(UiSfxEvent.Confirm);
		}

		private void ResetSelected()
		{
			if (selectedCell.Upgrade.TryReset(dataManager.GameStat, out _, out _))
				Commit(UiSfxEvent.Confirm);
		}

		private void ResetAll()
		{
			ForEach<UpgradeData>(upgrade => upgrade.TryReset(dataManager.GameStat, out _, out _));
			Commit(UiSfxEvent.Confirm);
			Ask(false);
		}

		// 강화가 바뀐 자리에서 저장
		private void Commit(UiSfxEvent sound)
		{
			dataManager.SaveManager.SaveData();
			UiSfx.Play(sound);
			VisualElement focused = Window.focusController.focusedElement as VisualElement;
			UpdateUI();
			// 꺼진 버튼에 포커스가 남으면 방향 키가 멈춤
			if (isAsking == false && focused != null && focused.enabledSelf == false)
				selectedCell.Focus();
		}

		private void Ask(bool newAsking)
		{
			SetAsking(newAsking);
			if (isAsking)
			{
				askAmount.text = $"+{Cells.Sum(cell => cell.Upgrade.SpentNyang):N0}";
				askNo.Focus();
			}
			else if (resetAllButton.enabledSelf)
				resetAllButton.Focus();
			else
				selectedCell.Focus();
		}

		private void SetAsking(bool newAsking)
		{
			isAsking = newAsking;
			Window.EnableInClassList(USS_ASKING, isAsking);
		}

		// 포커스가 곧 고르기라, 버튼에서 칸으로 돌아올 때 화면 자리로 찾으면 엉뚱한 칸이 골라짐
		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (isAsking)
				return current == askNo ? askYes : askNo;
			if (current is UpgradeCell cell)
				return StepCell(cell, direction);

			bool isRefund = current == detail.RefundButton || current == detail.ResetButton;
			return direction switch
			{
				NavigationMoveEvent.Direction.Up when current == detail.BuyButton => FirstUsable(detail.RefundButton, selectedCell),
				NavigationMoveEvent.Direction.Up when isRefund => closeButton,
				NavigationMoveEvent.Direction.Down when isRefund => FirstUsable(detail.BuyButton, current),
				NavigationMoveEvent.Direction.Down when current == closeButton => FirstUsable(detail.RefundButton, detail.BuyButton, selectedCell),
				NavigationMoveEvent.Direction.Down when current == resetAllButton => selectedCell,
				NavigationMoveEvent.Direction.Left when current == detail.ResetButton => detail.RefundButton,
				NavigationMoveEvent.Direction.Left when current == closeButton => FirstUsable(resetAllButton, selectedCell),
				NavigationMoveEvent.Direction.Left => selectedCell,
				NavigationMoveEvent.Direction.Right when current == detail.RefundButton => detail.ResetButton,
				NavigationMoveEvent.Direction.Right when current == resetAllButton => closeButton,
				_ => current,
			};
		}

		private VisualElement StepCell(UpgradeCell cell, NavigationMoveEvent.Direction direction)
		{
			int rowIndex = rows.FindIndex(row => row.Contains(cell));
			int column = rows[rowIndex].IndexOf(cell);
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Left:
					return rows[rowIndex][Mathf.Max(0, column - 1)];
				case NavigationMoveEvent.Direction.Right:
					return column + 1 < rows[rowIndex].Count ? rows[rowIndex][column + 1] : FirstUsable(detail.BuyButton, detail.RefundButton, closeButton);
				case NavigationMoveEvent.Direction.Up when rowIndex == 0:
					return FirstUsable(resetAllButton, closeButton);
				case NavigationMoveEvent.Direction.Up:
				case NavigationMoveEvent.Direction.Down:
					int nextIndex = Mathf.Min(rowIndex + (direction == NavigationMoveEvent.Direction.Up ? -1 : 1), rows.Count - 1);
					return nextIndex == rowIndex ? cell : rows[nextIndex][Mathf.Min(column, rows[nextIndex].Count - 1)];
				default:
					return cell;
			}
		}

		private static VisualElement FirstUsable(params VisualElement[] order) => order.First(element => element.enabledSelf);
	}
}
