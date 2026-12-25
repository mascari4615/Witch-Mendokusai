using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>퀘스트 화면 왼쪽의 분류. 그 분류에 퀘스트가 없으면 흐리게 두고 누르지 못함</summary>
	public class QuestFilterBar : VisualElement
	{
		private const string USS_CLASS = "wm-quest-filter-bar";
		private const string BUTTON_CLASS = "wm-menu-tab";
		private const string BUTTON_ACTIVE_CLASS = "wm-menu-tab--active";
		private const string ICON_CLASS = "wm-quest-filter-bar__icon";

		// None 은 전체
		private static readonly (QuestType Type, string Icon)[] FILTERS =
		{
			(QuestType.None, "all"),
			(QuestType.Normal, "normal"),
			(QuestType.VillageRequest, "village"),
			(QuestType.Research, "research"),
			(QuestType.MagicBookPage, "book"),
			(QuestType.Dungeon, "dungeon"),
		};

		public event Action FilterChanged = delegate { };

		public QuestType Current { get; private set; } = QuestType.None;

		private readonly List<Button> buttons = new();

		public QuestFilterBar()
		{
			AddToClassList(USS_CLASS);
			foreach ((QuestType type, string icon) in FILTERS)
			{
				Button button = new(() => Select(type));
				button.AddToClassList(BUTTON_CLASS);
				button.AddToClassList(WMWindow.NAV_CLASS);
				MenuWindow.Part(button, "wm-menu-tab__mark");
				MenuWindow.Part(button, "wm-menu-tab__icon").AddToClassList(ICON_CLASS + "--" + icon);
				MenuWindow.Text(button, "wm-menu-tab__label").text = NameOf(type);
				Add(button);
				buttons.Add(button);
			}
			RefreshActive();
		}

		public static string NameOf(QuestType type) => type == QuestType.None ? "전체" : QuestDetail.TypeText(type);

		public static bool Matches(QuestType filter, RuntimeQuest quest) => filter == QuestType.None || quest.Type == filter;

		/// <summary>퀘스트가 있는 분류만 켬. 보고 있던 분류가 비었으면 전체로</summary>
		public void SetQuests(List<RuntimeQuest> quests)
		{
			for (int i = 0; i < FILTERS.Length; i++)
			{
				QuestType type = FILTERS[i].Type;
				bool hasQuest = type == QuestType.None || quests.Exists(quest => Matches(type, quest));
				buttons[i].SetEnabled(hasQuest);
				if (hasQuest == false && type == Current)
					Current = QuestType.None;
			}
			RefreshActive();
		}

		/// <summary>누를 수 있는 다음 분류로. 끝이면 false</summary>
		public bool Step(int direction)
		{
			for (int i = Array.FindIndex(FILTERS, filter => filter.Type == Current) + direction; i >= 0 && i < FILTERS.Length; i += direction)
			{
				if (buttons[i].enabledSelf == false)
					continue;
				Select(FILTERS[i].Type);
				return true;
			}
			return false;
		}

		private void Select(QuestType type)
		{
			if (Current == type)
				return;
			Current = type;
			RefreshActive();
			FilterChanged.Invoke();
		}

		private void RefreshActive()
		{
			for (int i = 0; i < FILTERS.Length; i++)
				buttons[i].EnableInClassList(BUTTON_ACTIVE_CLASS, FILTERS[i].Type == Current);
		}
	}
}
