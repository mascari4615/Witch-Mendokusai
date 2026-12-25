using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 입장 창의 두 번째 층, 제약 설정. 왼쪽은 제약 표 (줄은 묶음, 칸은 단계, 한 줄에 하나만), 오른쪽은 위험도와 보상, 고른 칸 설명.
	/// 고치는 중 값은 사본. 저장만 던전 값에 씀. 닫기와 취소 키는 버림, 바꾼 게 있으면 확인창
	/// </summary>
	public class DungeonConstraintLayer : VisualElement
	{
		private const string USS_CLASS = "wm-constraints";
		private const string USS_EFFECT = "wm-constraints-effect";

		public event Action OnClosed = delegate { };

		private readonly UIConfirmDialog confirm;
		private readonly Label dungeonLabel;
		private readonly ScrollView table;
		private readonly DungeonRiskView riskView;
		private readonly Label nameLabel;
		private readonly Label descriptionLabel;
		private readonly VisualElement unlockLine;
		private readonly Label unlockLabel;
		private readonly VisualElement summary;
		private readonly Button clearButton;
		private readonly Button saveButton;

		private readonly List<List<DungeonConstraintCell>> rows = new();
		private readonly Dictionary<int, bool> draft = new();
		private Dungeon dungeon;
		private CriteriaContext criteriaContext;
		private DungeonConstraintCell focusedCell;

		public bool IsOpen { get; private set; }

		/// <summary>층에 들어오거나 확인창에서 돌아올 때 포커스를 줄 칸</summary>
		public VisualElement FocusTarget => focusedCell;

		private IEnumerable<DungeonConstraintCell> Cells => rows.SelectMany(row => row);
		private bool IsDirty => draft.Any(entry => dungeon.ConstraintSelected[entry.Key] != entry.Value);

		public DungeonConstraintLayer(UIConfirmDialog confirm)
		{
			this.confirm = confirm;
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			VisualElement header = MenuWindow.Part(this, "wm-menu-title");
			header.AddToClassList("wm-entrance__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "제약";
			dungeonLabel = MenuWindow.Text(header, "wm-menu-title__count");

			table = new ScrollView(ScrollViewMode.Vertical);
			table.AddToClassList(USS_CLASS + "__table");
			Add(table);

			VisualElement side = MenuWindow.Part(this, "wm-entrance-detail");
			side.AddToClassList(MenuWindow.TILE_CLASS);
			riskView = new DungeonRiskView();
			side.Add(riskView);
			nameLabel = MenuWindow.Text(side, USS_CLASS + "__name");
			descriptionLabel = MenuWindow.Text(side, USS_CLASS + "__description");
			unlockLine = MenuWindow.Part(side, USS_CLASS + "__unlock");
			MenuWindow.Part(unlockLine, "wm-entrance__lock");
			unlockLabel = MenuWindow.Text(unlockLine, USS_CLASS + "__unlock-text");
			summary = MenuWindow.Part(side, USS_CLASS + "__summary");

			clearButton = new Button(ClearAll);
			clearButton.AddToClassList(MenuWindow.TILE_CLASS);
			clearButton.AddToClassList("wm-menu-sub-action");
			clearButton.AddToClassList(USS_CLASS + "__clear");
			clearButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(clearButton, "wm-menu-sub-action__label").text = "전부 해제";
			side.Add(clearButton);
			saveButton = new Button(SaveAndClose);
			saveButton.AddToClassList(MenuWindow.TILE_CLASS);
			saveButton.AddToClassList("wm-menu-action");
			saveButton.AddToClassList(USS_CLASS + "__save");
			saveButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(saveButton, "wm-menu-action__label").text = "저장";
			side.Add(saveButton);
		}

		/// <summary>newCriteriaContext: 잠긴 칸의 조건 문장 (누적 처치 진행 등)</summary>
		public void Open(Dungeon newDungeon, string title, CriteriaContext newCriteriaContext)
		{
			dungeon = newDungeon;
			criteriaContext = newCriteriaContext;
			draft.Clear();
			foreach (DungeonConstraint constraint in dungeon.Constraints)
				draft[constraint.ID] = dungeon.ConstraintSelected[constraint.ID];
			dungeonLabel.text = title;
			BuildTable();
			riskView.SetDungeon(dungeon);
			IsOpen = true;
			UiSfx.Play(UiSfxEvent.WindowOpen);
			Refresh();
		}

		/// <summary>소리와 알림 없이 버리고 닫기. 입장 창 자체가 닫힐 때</summary>
		public void Dismiss() => IsOpen = false;

		public void RequestClose()
		{
			if (IsDirty == false)
			{
				Close();
				return;
			}
			UiSfx.Play(UiSfxEvent.WindowOpen);
			confirm.Open("바꾼 제약을 저장할까요?", string.Empty,
				new UIConfirmDialog.Choice("저장", SaveAndClose, true),
				new UIConfirmDialog.Choice("버리고 닫기", Close),
				new UIConfirmDialog.Choice("계속 편집", () => FocusTarget.Focus()));
			// 창의 방향 키가 닿게. 버튼은 확인창이 열 때 만듦
			confirm.Query<Button>().ForEach(button => button.AddToClassList(WMWindow.NAV_CLASS));
		}

		private void Close()
		{
			IsOpen = false;
			UiSfx.Play(UiSfxEvent.WindowClose);
			OnClosed();
		}

		private void SaveAndClose()
		{
			foreach (KeyValuePair<int, bool> entry in draft)
				dungeon.ConstraintSelected[entry.Key] = entry.Value;
			Close();
		}

		private void BuildTable()
		{
			table.Clear();
			table.scrollOffset = Vector2.zero;
			rows.Clear();
			int maxLevel = dungeon.Constraints.Max(constraint => constraint.Level);
			foreach (string family in DungeonConstraintRules.FamilyOrder(dungeon))
			{
				List<DungeonConstraint> members = dungeon.Constraints.FindAll(constraint => constraint.FamilyKey == family);
				VisualElement line = MenuWindow.Part(table, USS_CLASS + "__row");
				line.AddToClassList(MenuWindow.TILE_CLASS);
				MenuWindow.Part(line, USS_CLASS + "__row-icon").style.backgroundImage = new StyleBackground(members[0].Sprite);
				MenuWindow.Text(line, USS_CLASS + "__row-name").text = members[0].Name;

				List<DungeonConstraintCell> row = new();
				for (int level = 1; level <= maxLevel; level++)
				{
					List<DungeonConstraint> matches = members.FindAll(constraint => constraint.Level == level);
					if (matches.Count > 1)
						Debug.LogError($"제약 묶음 {family} 단계 {level} 이 {matches.Count}개. 표에는 첫 에셋만 ({dungeon.name})");
					if (matches.Count == 0)
					{
						MenuWindow.Part(line, USS_CLASS + "__blank");
						continue;
					}
					DungeonConstraintCell cell = new(matches[0], Toggle);
					cell.RegisterCallback<FocusInEvent>(_ =>
					{
						focusedCell = cell;
						Describe(cell);
					});
					// 마우스를 올린 칸은 설명만. 벗어나면 포커스 칸 설명
					cell.RegisterCallback<PointerEnterEvent>(_ => Describe(cell));
					cell.RegisterCallback<PointerLeaveEvent>(_ => Describe(focusedCell));
					line.Add(cell);
					row.Add(cell);
				}
				rows.Add(row);
			}
			focusedCell = rows[0][0];
		}

		private void Toggle(DungeonConstraintCell cell)
		{
			// 잠긴 칸은 설명만
			if (dungeon.IsConstraintUnlocked(cell.Constraint) == false)
			{
				UiSfx.Play(UiSfxEvent.Cancel);
				return;
			}
			bool isOn = draft[cell.Constraint.ID] == false;
			DungeonConstraintRules.Set(dungeon, draft, cell.Constraint, isOn);
			UiSfx.Play(isOn ? UiSfxEvent.Confirm : UiSfxEvent.Cancel);
			Refresh();
		}

		private void ClearAll()
		{
			foreach (DungeonConstraint constraint in dungeon.Constraints)
				draft[constraint.ID] = false;
			UiSfx.Play(UiSfxEvent.Cancel);
			Refresh();
		}

		private void Refresh()
		{
			foreach (DungeonConstraintCell cell in Cells)
				cell.Refresh(draft[cell.Constraint.ID], dungeon.IsConstraintUnlocked(cell.Constraint), dungeon.ClearedConstraints.Contains(cell.Constraint.ID));
			riskView.SetRisk(DungeonConstraintRules.TotalRisk(dungeon, draft));
			ShowSummary();
			Describe(focusedCell);
		}

		private void ShowSummary()
		{
			summary.Clear();
			foreach (DungeonConstraintSummary.Part part in DungeonConstraintSummary.PartsOf(dungeon.Constraints.FindAll(constraint => draft[constraint.ID])))
			{
				VisualElement line = MenuWindow.Part(summary, USS_EFFECT);
				MenuWindow.Part(line, USS_EFFECT + "__icon").style.backgroundImage = new StyleBackground(part.Source.Sprite);
				MenuWindow.Text(line, USS_EFFECT + "__text").text = part.Text;
			}
		}

		private void Describe(DungeonConstraintCell cell)
		{
			DungeonConstraint constraint = cell.Constraint;
			nameLabel.text = $"{constraint.Name} {constraint.Level}";
			descriptionLabel.text = constraint.Description.Replace("\n", " ");
			bool isLocked = dungeon.IsConstraintUnlocked(constraint) == false;
			unlockLine.style.display = isLocked ? DisplayStyle.Flex : DisplayStyle.None;
			if (isLocked)
				unlockLabel.text = DungeonConstraintUnlockRules.Describe(dungeon, constraint, criteriaContext);
		}

		public VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction, VisualElement closeButton)
		{
			if (current is DungeonConstraintCell cell)
				return StepCell(cell, direction, closeButton);
			return direction switch
			{
				NavigationMoveEvent.Direction.Up => closeButton,
				NavigationMoveEvent.Direction.Down when current == closeButton => saveButton,
				NavigationMoveEvent.Direction.Left when current == saveButton => clearButton,
				NavigationMoveEvent.Direction.Left => focusedCell,
				NavigationMoveEvent.Direction.Right when current == clearButton => saveButton,
				_ => current,
			};
		}

		private VisualElement StepCell(DungeonConstraintCell cell, NavigationMoveEvent.Direction direction, VisualElement closeButton)
		{
			int rowIndex = rows.FindIndex(row => row.Contains(cell));
			List<DungeonConstraintCell> cells = rows[rowIndex];
			int column = cells.IndexOf(cell);
			return direction switch
			{
				NavigationMoveEvent.Direction.Left => cells[Mathf.Max(0, column - 1)],
				NavigationMoveEvent.Direction.Right => column + 1 < cells.Count ? cells[column + 1] : saveButton,
				NavigationMoveEvent.Direction.Up => rowIndex == 0 ? closeButton : DungeonEntrancePanel.Nearest(rows[rowIndex - 1], cell),
				NavigationMoveEvent.Direction.Down => rowIndex == rows.Count - 1 ? cell : DungeonEntrancePanel.Nearest(rows[rowIndex + 1], cell),
				_ => cell,
			};
		}
	}
}
