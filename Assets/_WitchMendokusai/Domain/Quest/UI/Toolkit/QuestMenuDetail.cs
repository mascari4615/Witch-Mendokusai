using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>퀘스트 화면 오른쪽의 상세. 이름, 설명, 조건, 보상과 버튼 하나. 마도서 팝업의 작은 상세는 QuestDetail</summary>
	public class QuestMenuDetail : VisualElement
	{
		private const string USS_CLASS = "wm-menu-detail";
		private const string USS_HIDDEN = "wm-menu-detail--hidden";
		private const string USS_CRITERION_DONE = "wm-quest-panel__criterion--done";
		private const string USS_ACTION_WORKING = "wm-quest-panel__action--working";

		private sealed class CriterionRow
		{
			public RuntimeCriteria Criteria;
			public VisualElement Root;
			public Label Value;
			public VisualElement Bar;
		}

		private readonly QuestManager questManager;
		private readonly Label nameLabel;
		private readonly Label descriptionLabel;
		private readonly VisualElement criteriaList;
		private readonly VisualElement rewardList;
		private readonly Button actionButton;
		private readonly VisualElement actionBar;
		private readonly Label actionLabel;
		private readonly List<CriterionRow> criterionRows = new();

		private RuntimeQuest quest;

		public QuestMenuDetail(QuestManager questManager)
		{
			this.questManager = questManager;
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);

			nameLabel = MenuWindow.Text(this, "wm-menu-detail__name");
			ScrollView body = new(ScrollViewMode.Vertical);
			body.AddToClassList("wm-quest-panel__body");
			Add(body);
			descriptionLabel = MenuWindow.Text(body, "wm-quest-panel__desc");
			criteriaList = MenuWindow.Part(body, "wm-quest-panel__criteria");
			rewardList = MenuWindow.Part(this, "wm-quest-panel__rewards");

			actionButton = new Button(Act);
			actionButton.AddToClassList("wm-menu-action");
			actionButton.AddToClassList(MenuWindow.TILE_CLASS);
			actionButton.AddToClassList(WMWindow.NAV_CLASS);
			actionBar = MenuWindow.Part(actionButton, "wm-quest-panel__action-bar");
			actionLabel = MenuWindow.Text(actionButton, "wm-menu-action__label");
			Add(actionButton);
			EnableInClassList(USS_HIDDEN, true);
		}

		public void Bind(RuntimeQuest newQuest)
		{
			EnableInClassList(USS_HIDDEN, newQuest == null);
			if (newQuest != quest && newQuest != null)
			{
				quest = newQuest;
				Build();
			}
			quest = newQuest;
			RefreshValues();
		}

		public void RefreshValues()
		{
			if (quest == null)
				return;

			foreach (CriterionRow row in criterionRows)
			{
				row.Value.text = CriteriaText.ProgressOf(row.Criteria);
				row.Root.EnableInClassList(USS_CRITERION_DONE, row.Criteria.IsCompleted);
				QuestEntry.SetBar(row.Bar, row.Criteria.GetProgress());
			}

			bool isWorking = quest.State == RuntimeQuestState.Working;
			bool canAct = quest.State == RuntimeQuestState.CanWork || quest.State == RuntimeQuestState.CanComplete;
			actionButton.style.display = canAct || isWorking ? DisplayStyle.Flex : DisplayStyle.None;
			// 꺼 버리면 흐려지고 포커스를 잃음. 작업 중에는 눌러도 아무 일 없음
			actionButton.EnableInClassList(USS_ACTION_WORKING, isWorking);
			QuestEntry.SetBar(actionBar, isWorking ? questManager.ProgressOf(quest) : 0f);
			actionLabel.text = quest.State switch
			{
				RuntimeQuestState.CanWork => "작업 시작",
				RuntimeQuestState.CanComplete => "보상 받기",
				_ => "작업 중",
			};
		}

		/// <summary>지금 할 수 있는 일 하나. 작업 시작이나 보상 받기</summary>
		public void Act()
		{
			if (quest == null)
				return;
			if (quest.State == RuntimeQuestState.CanWork)
				quest.StartWork(0);
			else if (quest.State == RuntimeQuestState.CanComplete)
				quest.Complete();
			else
				return;
			UiSfx.Play(UiSfxEvent.Confirm);
			RefreshValues();
		}

		private void Build()
		{
			nameLabel.text = quest.Name;
			string description = quest.Description?.Trim() ?? string.Empty;
			descriptionLabel.text = description;
			descriptionLabel.style.display = description.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;

			criteriaList.Clear();
			criterionRows.Clear();
			foreach (RuntimeCriteria criteria in quest.Criteria)
			{
				VisualElement root = MenuWindow.Part(criteriaList, "wm-quest-panel__criterion");
				if (criteria.Criteria is ItemCountCriteria itemCount)
					AddPicture(root, "wm-quest-panel__criterion-icon", SOHelper.GetItemData(itemCount.ItemID).Sprite);
				MenuWindow.Text(root, "wm-quest-panel__criterion-name").text = CriteriaText.NameOf(criteria.Criteria);
				criterionRows.Add(new CriterionRow
				{
					Criteria = criteria,
					Root = root,
					Value = MenuWindow.Text(root, "wm-quest-panel__criterion-value"),
					Bar = MenuWindow.Part(root, "wm-quest-bar"),
				});
			}

			rewardList.Clear();
			if (quest.Rewards.Count == 0)
				return;
			MenuWindow.Text(rewardList, "wm-quest-panel__reward-label").text = "보상";
			foreach (RewardInfoData reward in quest.Rewards)
				AddReward(reward);
		}

		private void AddReward(RewardInfoData reward)
		{
			switch (reward.Type)
			{
				case RewardType.Item:
					AddPicture(rewardList, "wm-quest-panel__reward-icon", SOHelper.GetItemData(reward.DataSOID).Sprite);
					break;
				case RewardType.Gold:
					AddPicture(rewardList, "wm-quest-panel__reward-icon", SOHelper.GetGameStatData(GameStatType.NYANG).Sprite);
					break;
				case RewardType.Exp:
					// 경험치는 그림으로 구별되지 않아 글로
					MenuWindow.Text(rewardList, "wm-quest-panel__reward-label").text = "경험치";
					break;
			}
			MenuWindow.Text(rewardList, "wm-quest-panel__reward-value").text = reward.Amount.ToString("N0");
		}

		private static void AddPicture(VisualElement parent, string className, Sprite sprite) =>
			MenuWindow.Part(parent, className).style.backgroundImage = new StyleBackground(sprite);
	}
}
