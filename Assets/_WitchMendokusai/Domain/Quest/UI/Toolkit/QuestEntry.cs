using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>퀘스트 목록 한 줄. 이름과 진행 값, 아래에 진행 막대. 버튼으로 할 일이 있으면 값 대신 그 말</summary>
	public class QuestEntry : VisualElement
	{
		private const string USS_CLASS = "wm-quest-entry";
		private const string USS_SELECTED = MenuWindow.ROW_SELECTED_CLASS;
		private const string USS_READY = "wm-quest-entry--ready";

		private readonly Label nameLabel;
		private readonly Label valueLabel;
		private readonly VisualElement bar;
		private readonly QuestManager questManager;

		public RuntimeQuest Quest { get; private set; }

		public QuestEntry(QuestManager questManager)
		{
			this.questManager = questManager;
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.ROW_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			nameLabel = MenuWindow.Text(this, "wm-menu-row__name");
			valueLabel = MenuWindow.Text(this, "wm-quest-entry__value");
			bar = MenuWindow.Part(MenuWindow.Part(this, "wm-quest-bar-track"), "wm-quest-bar");
		}

		public void Bind(RuntimeQuest quest)
		{
			Quest = quest;
			Refresh();
		}

		public void Refresh()
		{
			nameLabel.text = Quest.Name;
			bool isReady = Quest.State == RuntimeQuestState.CanWork || Quest.State == RuntimeQuestState.CanComplete;
			EnableInClassList(USS_READY, isReady);
			valueLabel.text = Quest.State switch
			{
				RuntimeQuestState.CanWork => "작업 가능",
				RuntimeQuestState.CanComplete => "보상",
				_ => questManager.ProgressTextOf(Quest),
			};
			SetBar(bar, isReady ? 0f : questManager.ProgressOf(Quest));
		}

		public void SetSelected(bool selected) => EnableInClassList(USS_SELECTED, selected);

		/// <summary>판 아래의 진행 막대. 누적 기록은 목표를 넘어 쌓이므로 끝에서 멈춤</summary>
		public static void SetBar(VisualElement bar, float progress) => bar.style.width = Length.Percent(UnityEngine.Mathf.Clamp01(progress) * 100f);
	}
}
