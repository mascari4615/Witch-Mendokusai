using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>상점 물건 격자. 포커스가 곧 고르기, 고른 칸을 누르거나 확인 키면 하나 담기</summary>
	public class ShopGrid : VisualElement
	{
		private const string USS_EMPTY = "wm-shop-grid--empty";

		private readonly ShopUISettings settings;
		private readonly Action<ItemData> onSelect;
		private readonly Action onActivate;
		private readonly ScrollView scroll = new(ScrollViewMode.Vertical);
		private readonly List<ShopCell> cells = new();
		// 누르는 순간 이미 고른 칸이었는지. 포커스가 먼저 옮겨 가 ClickEvent 때는 알 수 없음
		private bool wasSelectedOnPress;

		public IReadOnlyList<ShopCell> Cells => cells;
		public ShopCell SelectedCell { get; private set; }
		/// <summary>지금 화면 너비에 들어가는 한 줄의 칸 수</summary>
		public int Columns { get; private set; }

		private float cellWidth;

		public ShopGrid(ShopUISettings settings, Action<ItemData> onSelect, Action onActivate)
		{
			this.settings = settings;
			Columns = settings.GridColumns;
			cellWidth = settings.CellWidth;
			this.onSelect = onSelect;
			this.onActivate = onActivate;
			AddToClassList("wm-shop-grid");
			pickingMode = PickingMode.Ignore;
			scroll.AddToClassList("wm-shop-grid__scroll");
			Add(scroll);
			RegisterCallback<GeometryChangedEvent>(evt => FitColumns(evt.newRect.width));
			MenuWindow.Text(this, "wm-shop-grid__empty").text = "팔 물건이 없습니다.";
		}

		/// <summary>물건이 그대로면 칸도 그대로 두어 포커스를 지킴</summary>
		public void Show(List<ItemData> items)
		{
			if (cells.Select(cell => cell.Item).SequenceEqual(items))
				return;

			scroll.Clear();
			cells.Clear();
			SelectedCell = null;
			foreach (ItemData item in items)
			{
				ShopCell cell = new(item);
				cell.RegisterCallback<FocusInEvent>(_ => onSelect(item));
				cell.RegisterCallback<PointerDownEvent>(_ => wasSelectedOnPress = cell == SelectedCell, TrickleDown.TrickleDown);
				cell.RegisterCallback<ClickEvent>(_ =>
				{
					if (wasSelectedOnPress)
						onActivate();
				});
				cell.RegisterCallback<NavigationSubmitEvent>(evt =>
				{
					evt.StopPropagation();
					onActivate();
				});
				scroll.Add(cell);
				cells.Add(cell);
			}
			ApplyCellWidth();
			EnableInClassList(USS_EMPTY, cells.Count == 0);
		}

		// 좁으면 열을 줄이고 남는 폭은 칸이 나눠 가짐
		private void FitColumns(float width)
		{
			if (float.IsNaN(width) || width <= settings.RowSlack)
				return;
			float room = width - settings.RowSlack;
			int fitting = Mathf.FloorToInt(room / (settings.CellWidth + settings.CellGap));
			Columns = Mathf.Clamp(fitting, 1, settings.GridColumns);
			cellWidth = fitting >= settings.GridColumns ? settings.CellWidth : Mathf.Floor(room / Columns) - settings.CellGap;
			ApplyCellWidth();
			RevealSelected();
		}

		private void ApplyCellWidth()
		{
			scroll.contentContainer.style.width = Columns * (cellWidth + settings.CellGap) + settings.RowSlack;
			foreach (ShopCell cell in cells)
			{
				cell.style.width = cellWidth;
				cell.style.marginRight = settings.CellGap;
			}
		}

		public void SetSelected(int index)
		{
			SelectedCell = index >= 0 && index < cells.Count ? cells[index] : null;
			foreach (ShopCell cell in cells)
				cell.SetSelected(cell == SelectedCell);
		}

		public void ScrollToTop() => scroll.scrollOffset = Vector2.zero;

		// 새로 만든 칸은 다음 프레임에 자리가 잡힘
		public void RevealSelected()
		{
			schedule.Execute(() =>
			{
				if (SelectedCell != null)
					scroll.Reveal(SelectedCell);
			});
		}
	}
}
