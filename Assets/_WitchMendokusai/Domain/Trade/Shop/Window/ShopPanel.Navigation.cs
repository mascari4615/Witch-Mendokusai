using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 방향 키와 취소 키. 포커스가 곧 고르기라 화면 자리로 찾으면 엉뚱한 물건이 골라짐
	public partial class ShopPanel
	{
		/// <summary>목록 쪽으로 돌아올 자리. 팔 물건이 없으면 분류</summary>
		private VisualElement ListTarget => grid.SelectedCell != null ? grid.SelectedCell : categories.ActiveButton;

		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (current is ShopCell)
				return StepCell(direction) ?? current;
			if (categories.Contains(current))
				return StepCategory(direction) ?? current;
			if (detail.Contains(current))
				return StepDetail(current, direction) ?? current;
			if (cartView.IndexOfChip(current) >= 0)
				return StepChip(cartView.IndexOfChip(current), direction) ?? current;
			if (current == cartView.PayButton)
				return direction switch
				{
					NavigationMoveEvent.Direction.Up => FirstUsable(cartView.FirstChip),
					NavigationMoveEvent.Direction.Left => ListTarget,
					_ => current,
				};
			return direction switch
			{
				NavigationMoveEvent.Direction.Down => FirstUsable(detail.OneButton, detail.MoreButton, detail.LessButton, cartView.FirstChip, ListTarget),
				NavigationMoveEvent.Direction.Left => ListTarget,
				_ => current,
			};
		}

		private VisualElement StepCell(NavigationMoveEvent.Direction direction)
		{
			int columns = grid.Columns;
			int last = items.Count - 1;
			int column = selectedIndex % columns;
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Left:
					return column == 0 ? categories.ActiveButton : grid.Cells[selectedIndex - 1];
				case NavigationMoveEvent.Direction.Right:
					if (column < columns - 1 && selectedIndex < last)
						return grid.Cells[selectedIndex + 1];
					return FirstUsable(detail.OneButton, detail.MoreButton, detail.LessButton, cartView.FirstChip, cartView.PayButton);
				case NavigationMoveEvent.Direction.Up:
					return selectedIndex < columns ? closeButton : grid.Cells[selectedIndex - columns];
				case NavigationMoveEvent.Direction.Down:
					if (selectedIndex + columns <= last)
						return grid.Cells[selectedIndex + columns];
					// 아래 줄이 짧으면 그 줄 끝으로
					return selectedIndex / columns < last / columns ? grid.Cells[last] : null;
				default:
					return null;
			}
		}

		private VisualElement StepCategory(NavigationMoveEvent.Direction direction)
		{
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Up:
				case NavigationMoveEvent.Direction.Down:
					bool isUp = direction == NavigationMoveEvent.Direction.Up;
					ShopCategory? next = categories.Neighbor(isUp ? -1 : 1);
					if (next == null)
						return isUp ? closeButton : null;
					OnCategoryClicked(next.Value);
					return categories.ActiveButton;
				case NavigationMoveEvent.Direction.Right:
					return FirstUsable(grid.SelectedCell, cartView.FirstChip, cartView.PayButton);
				default:
					return null;
			}
		}

		private VisualElement StepDetail(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Up:
					return closeButton;
				case NavigationMoveEvent.Direction.Down:
					return FirstUsable(cartView.FirstChip, cartView.PayButton);
				case NavigationMoveEvent.Direction.Left:
					return detail.Buttons.TakeWhile(button => button != current).LastOrDefault(IsUsable) ?? ListTarget;
				case NavigationMoveEvent.Direction.Right:
					return detail.Buttons.SkipWhile(button => button != current).Skip(1).FirstOrDefault(IsUsable);
				default:
					return null;
			}
		}

		private VisualElement StepChip(int index, NavigationMoveEvent.Direction direction)
		{
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Up:
					return FirstUsable(detail.OneButton, detail.MoreButton, detail.LessButton, grid.SelectedCell);
				case NavigationMoveEvent.Direction.Down:
					return FirstUsable(cartView.PayButton);
				case NavigationMoveEvent.Direction.Left:
					return index == 0 ? ListTarget : cartView.ChipAt(index - 1);
				case NavigationMoveEvent.Direction.Right:
					return index + 1 < cart.Lines.Count ? cartView.ChipAt(index + 1) : null;
				default:
					return null;
			}
		}

		// 취소 키. 오른쪽에서는 목록으로, 목록에서는 담은 것 비우기, 빈 장바구니면 창 닫기
		private bool StepBack()
		{
			VisualElement focused = Window.focusController?.focusedElement as VisualElement;
			bool isRightSide = focused != null && (detail.Contains(focused) || cartView.Contains(focused));
			if (isRightSide == false && cart.IsEmpty)
				return false;

			if (isRightSide == false)
			{
				cart.Clear();
				Refresh();
			}
			UiSfx.Play(UiSfxEvent.Cancel);
			FocusFirst(ListTarget);
			return true;
		}

		private void FocusFirst(params VisualElement[] order)
		{
			VisualElement target = FirstUsable(order);
			if (target == null)
				return;
			target.Focus();
			// 방금 만들거나 켠 칸은 다음 프레임에야 포커스를 받을 수 있음
			if (Window.focusController?.focusedElement != target)
				Window.schedule.Execute(() =>
				{
					if (Window.IsOpen && IsUsable(target))
						target.Focus();
				});
		}

		private VisualElement FirstUsable(params VisualElement[] order) => order.FirstOrDefault(IsUsable);

		// 숨김은 모두 style.display 로 함. 계산된 값은 다음 프레임에 바뀌어 지금 물을 수 없음
		private bool IsUsable(VisualElement element)
		{
			if (element == null || element.enabledInHierarchy == false || Window.Contains(element) == false)
				return false;
			for (VisualElement parent = element; parent != Window; parent = parent.parent)
				if (parent.style.display == DisplayStyle.None)
					return false;
			return true;
		}
	}
}
