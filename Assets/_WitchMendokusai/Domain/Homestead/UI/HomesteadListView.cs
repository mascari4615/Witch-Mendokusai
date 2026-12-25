using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 생활 화면 왼쪽 목록. 자리는 다시 쓰고 내용만 갈아 끼움. 시간이 흘러 다시 그려도 포커스와 스크롤이 남게
	/// </summary>
	public class HomesteadListView : VisualElement
	{
		private const string USS_CLASS = "wm-hsm-list";
		private const string USS_GRID = "wm-hsm-list--grid";

		public event Action<int> Selected = delegate { };
		public event Action Submitted = delegate { };

		private readonly ScrollView scroll = new();
		private readonly List<HomesteadListItem> items = new();

		public HomesteadListView()
		{
			AddToClassList(USS_CLASS);
			scroll.AddToClassList("wm-hsm-scroll");
			Add(scroll);
		}

		public int Count => items.Count;
		public HomesteadListItem ItemAt(int index) => items[index];
		public int IndexOfItem(VisualElement element) => element is HomesteadListItem item ? items.IndexOf(item) : -1;

		/// <summary>한 줄에 놓인 칸 수. 폭과 칸 크기는 USS 라 놓인 자리로 셈</summary>
		public int Columns
		{
			get
			{
				if (ClassListContains(USS_GRID) == false)
					return 1;
				float top = items[0].layout.yMin;
				return Mathf.Max(1, items.FindAll(item => Mathf.Approximately(item.layout.yMin, top)).Count);
			}
		}

		public void Show(IReadOnlyList<HomesteadEntry> entries, bool isGrid)
		{
			EnableInClassList(USS_GRID, isGrid);
			while (items.Count > entries.Count)
			{
				HomesteadListItem last = items[^1];
				items.RemoveAt(items.Count - 1);
				last.RemoveFromHierarchy();
			}
			while (items.Count < entries.Count)
				AddItem();
			for (int i = 0; i < entries.Count; i++)
				items[i].Show(entries[i], isGrid);
		}

		public void Select(int index)
		{
			for (int i = 0; i < items.Count; i++)
				items[i].SetSelected(i == index);
		}

		public void ScrollToTop() => scroll.scrollOffset = Vector2.zero;

		private void AddItem()
		{
			HomesteadListItem item = new();
			// 누르기와 방향 키 모두 포커스가 곧 고르기
			item.RegisterCallback<FocusInEvent>(_ => Selected(items.IndexOf(item)));
			item.RegisterCallback<NavigationSubmitEvent>(evt =>
			{
				evt.StopPropagation();
				Submitted();
			});
			items.Add(item);
			scroll.Add(item);
		}
	}
}
