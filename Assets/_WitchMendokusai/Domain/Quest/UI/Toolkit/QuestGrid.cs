using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>퀘스트 목록. 분류로 거르고 하나를 고름. 고른 퀘스트가 사라지거나 걸러지면 보이는 첫 줄로</summary>
	public class QuestGrid : VisualElement
	{
		private const string USS_CLASS = "wm-quest-grid";

		public event Action<RuntimeQuest> OnQuestSelected = delegate { };

		public QuestEntry SelectedEntry { get; private set; }

		private readonly QuestFilterBar filterBar;
		private readonly QuestManager questManager;
		private readonly QuestBuffer buffer;
		private readonly ScrollView scrollView;
		private readonly Label countLabel;
		private readonly List<QuestEntry> entries = new();

		public QuestGrid(QuestManager questManager)
		{
			this.questManager = questManager;
			buffer = questManager.Quests;
			AddToClassList(USS_CLASS);

			filterBar = new QuestFilterBar();
			filterBar.FilterChanged += Refresh;
			Add(filterBar);

			countLabel = MenuWindow.Text(this, "wm-quest-grid__count");

			scrollView = new ScrollView();
			scrollView.AddToClassList("wm-quest-grid__list");
			Add(scrollView);

			buffer.OnDataChanged += Refresh;
			Refresh();
		}

		public void Unbind() => buffer.OnDataChanged -= Refresh;

		/// <summary>분류를 옆으로. 옮겼으면 새 목록의 고른 줄, 끝이면 null</summary>
		public QuestEntry StepFilter(int direction) => filterBar.Step(direction) ? SelectedEntry : null;

		/// <summary>작업 진행처럼 목록이 그대로인 채 바뀌는 값만</summary>
		public void RefreshValues()
		{
			foreach (QuestEntry entry in entries)
				entry.Refresh();
		}

		private void Refresh()
		{
			List<RuntimeQuest> quests = buffer.Data;
			filterBar.SetQuests(quests);

			while (entries.Count > quests.Count)
			{
				entries[^1].RemoveFromHierarchy();
				entries.RemoveAt(entries.Count - 1);
			}
			while (entries.Count < quests.Count)
			{
				QuestEntry entry = new(questManager);
				// 누르기와 방향 키 모두 포커스가 곧 고르기
				entry.RegisterCallback<FocusInEvent>(_ => Select(entry));
				scrollView.Add(entry);
				entries.Add(entry);
			}

			RuntimeQuest selectedQuest = SelectedEntry?.Quest;
			QuestEntry next = null;
			int visibleCount = 0;
			for (int i = 0; i < quests.Count; i++)
			{
				QuestEntry entry = entries[i];
				entry.Bind(quests[i]);
				bool isVisible = QuestFilterBar.Matches(filterBar.Current, quests[i]);
				entry.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
				if (isVisible == false)
					continue;
				visibleCount++;
				if (next == null || quests[i] == selectedQuest)
					next = entry;
			}
			countLabel.text = $"{QuestFilterBar.NameOf(filterBar.Current)} <b><color=#EEF0F4>{visibleCount}</color></b>";
			Select(next);
		}

		private void Select(QuestEntry entry)
		{
			SelectedEntry = entry;
			foreach (QuestEntry other in entries)
				other.SetSelected(other == entry);
			OnQuestSelected.Invoke(entry?.Quest);
		}
	}
}
