using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 방향 키와 취소 키. 목록은 포커스가 곧 고르기라 화면 자리로 찾으면 엉뚱한 던전이 골라짐
	public partial class DungeonEntrancePanel
	{
		// 확인창, 제약 층, 창 순서로 하나씩
		private bool StepBack()
		{
			if (confirm.IsOpen)
			{
				confirm.Cancel();
				return true;
			}
			if (constraintLayer.IsOpen == false)
				return false;
			constraintLayer.RequestClose();
			return true;
		}

		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (confirm.IsOpen)
				return StepConfirm(current, direction);
			if (constraintLayer.IsOpen)
				return constraintLayer.Step(current, direction, closeButton);

			List<List<VisualElement>> lines = detail.Lines.Select(line => line.Where(IsUsable).ToList()).Where(line => line.Count > 0).ToList();
			if (current == closeButton)
				return direction switch
				{
					NavigationMoveEvent.Direction.Down => lines[0][^1],
					NavigationMoveEvent.Direction.Left => SelectedRow,
					_ => current,
				};

			int lineIndex = lines.FindIndex(line => line.Contains(current));
			return lineIndex < 0 ? StepLeft(current, direction) : StepDetail(lines, lineIndex, current, direction);
		}

		// 던전 줄, 고유 패시브, 일일 챌린지를 위아래로 돎
		private VisualElement StepLeft(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			List<VisualElement> column = new(rows) { trait, dailyButton };
			int index = column.IndexOf(current);
			return direction switch
			{
				NavigationMoveEvent.Direction.Up => column[(index + column.Count - 1) % column.Count],
				NavigationMoveEvent.Direction.Down => column[(index + 1) % column.Count],
				NavigationMoveEvent.Direction.Right => detail.EnterButton,
				_ => current,
			};
		}

		private VisualElement StepDetail(List<List<VisualElement>> lines, int lineIndex, VisualElement current, NavigationMoveEvent.Direction direction)
		{
			List<VisualElement> line = lines[lineIndex];
			int column = line.IndexOf(current);
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Left:
					return column == 0 ? SelectedRow : line[column - 1];
				case NavigationMoveEvent.Direction.Right:
					return line[Mathf.Min(column + 1, line.Count - 1)];
				case NavigationMoveEvent.Direction.Up:
					return lineIndex == 0 ? closeButton : Nearest(lines[lineIndex - 1], current);
				case NavigationMoveEvent.Direction.Down:
					return lineIndex == lines.Count - 1 ? current : Nearest(lines[lineIndex + 1], current);
				default:
					return current;
			}
		}

		// 첫 선택지가 오른쪽 끝
		private VisualElement StepConfirm(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			List<Button> choices = confirm.Query<Button>().Where(button => button.style.display != DisplayStyle.None).ToList();
			int step = direction == NavigationMoveEvent.Direction.Left ? 1 : direction == NavigationMoveEvent.Direction.Right ? -1 : 0;
			return choices[Mathf.Clamp(choices.IndexOf((Button)current) + step, 0, choices.Count - 1)];
		}

		public static VisualElement Nearest(IEnumerable<VisualElement> line, VisualElement from)
			=> line.OrderBy(element => Mathf.Abs(element.worldBound.center.x - from.worldBound.center.x)).First();

		// 숨김은 style 로 함. 계산된 값은 다음 프레임에 바뀌어 지금 물을 수 없음
		private bool IsUsable(VisualElement element)
		{
			if (element.enabledInHierarchy == false)
				return false;
			for (VisualElement parent = element; parent != Window; parent = parent.parent)
				if (parent.style.display == DisplayStyle.None || parent.style.visibility == Visibility.Hidden)
					return false;
			return true;
		}

		// 방금 켠 층의 칸은 다음 프레임에야 포커스를 받을 수 있음
		private void FocusSoon(VisualElement target)
		{
			target.Focus();
			Window.schedule.Execute(() =>
			{
				if (Window.IsOpen && confirm.IsOpen == false && Window.focusController.focusedElement != target)
					target.Focus();
			});
		}
	}
}
