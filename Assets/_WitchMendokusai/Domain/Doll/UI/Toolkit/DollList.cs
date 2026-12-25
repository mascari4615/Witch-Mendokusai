using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>조작할 수 있는 인형 목록. 포커스가 곧 고르기</summary>
	public class DollList : VisualElement
	{
		public event Action<Doll> DollSelected = delegate { };

		public DollEntry SelectedEntry { get; private set; }

		private readonly DollBuffer buffer;
		private readonly List<DollEntry> entries = new();
		private readonly ScrollView scrollView = new(ScrollViewMode.Vertical);

		public DollList(DollBuffer buffer)
		{
			this.buffer = buffer;
			AddToClassList("wm-menu-doll__list");
			scrollView.AddToClassList("wm-menu-doll__list-scroll");
			Add(scrollView);
			buffer.OnDataChanged += Refresh;
			Refresh();
		}

		public void Unbind() => buffer.OnDataChanged -= Refresh;

		/// <summary>목록에 없으면 첫 인형</summary>
		public void SelectDoll(int dollId) => Select(entries.Find(entry => entry.Doll.ID == dollId) ?? FirstEntry());

		/// <summary>위아래 줄. 끝이면 null</summary>
		public DollEntry Step(int direction)
		{
			int index = entries.IndexOf(SelectedEntry) + direction;
			return index >= 0 && index < entries.Count ? entries[index] : null;
		}

		/// <summary>세이브를 다시 읽는 동안 목록이 잠깐 비므로 그때는 고른 인형도 없음</summary>
		public void Refresh()
		{
			List<Doll> dolls = buffer.Data.FindAll(doll => doll != null && doll.IsControllable);
			while (entries.Count > dolls.Count)
			{
				entries[^1].RemoveFromHierarchy();
				entries.RemoveAt(entries.Count - 1);
			}
			while (entries.Count < dolls.Count)
			{
				DollEntry entry = new();
				entry.RegisterCallback<FocusInEvent>(_ => OnEntryFocused(entry));
				scrollView.Add(entry);
				entries.Add(entry);
			}

			Doll selectedDoll = SelectedEntry?.Doll;
			for (int i = 0; i < dolls.Count; i++)
				entries[i].Bind(dolls[i]);
			Select(entries.Find(entry => entry.Doll == selectedDoll) ?? FirstEntry());
		}

		private DollEntry FirstEntry() => entries.Count > 0 ? entries[0] : null;

		// 고른 줄로 돌아온 것은 고르기가 아님. 다시 알리면 열어 둔 장비 고르기가 닫힘
		private void OnEntryFocused(DollEntry entry)
		{
			if (entry != SelectedEntry)
				Select(entry);
		}

		private void Select(DollEntry entry)
		{
			SelectedEntry = entry;
			foreach (DollEntry other in entries)
				other.SetSelected(other == entry);
			// 레이아웃 전이면 ScrollTo 가 무시됨, 다음 갱신에 실행
			if (entry != null)
			{
				entry.schedule.Execute(() =>
				{
					if (scrollView.Contains(entry))
						scrollView.Reveal(entry);
				});
			}
			DollSelected.Invoke(entry?.Doll);
		}
	}
}
