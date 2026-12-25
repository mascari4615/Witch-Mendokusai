using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class UIQuestGrid : UIDataGrid<RuntimeQuest>
	{
		[SerializeField] private Transform filtersParent;
		private QuestType curFilter = QuestType.None;
		// 거름 (curFilter) 에 안 맞아도 같이 보일 퀘스트의 조건. 없으면 거름만
		private Predicate<RuntimeQuest> alsoShow;

		private UIQuestToolTip questToolTip;

		private TimeManager timeManager;

		[Inject]
		public void Construct(TimeManager timeManager)
		{
			this.timeManager = timeManager;
		}

		private readonly List<RuntimeQuest> filteredQuests = new();
		// 거름을 거친 목록, 보이는 순서. UI Toolkit 화면이 같은 목록을 씀
		public IReadOnlyList<RuntimeQuest> ShownQuests => filteredQuests;

		private RuntimeQuest CurQuest => CurSlotIndex >= 0 && CurSlotIndex < filteredQuests.Count ? filteredQuests[CurSlotIndex] : null;

		public override void Init()
		{
			base.Init();

			// 필터 버튼 초기화
			if (filtersParent != null)
			{
				UISlot[] fillerButtons = filtersParent.GetComponentsInChildren<UISlot>(true);
				for (int i = 0; i < fillerButtons.Length; i++)
				{
					fillerButtons[i].Init();
					fillerButtons[i].SetSlotIndex(i);
					fillerButtons[i].SetClickAction((slot) =>
					{
						QuestType newFilter = (QuestType)(slot.Index - 1);
						SetFilter(newFilter);
					});
				}
			}

			questToolTip = GetComponentInChildren<UIQuestToolTip>(true);

			if (questToolTip != null)
				questToolTip.Init();
		}

		public override void UpdateUI()
		{
			filteredQuests.Clear();
			foreach (RuntimeQuest candidate in Data)
				if (curFilter == QuestType.None || candidate.Type == curFilter)
					filteredQuests.Add(candidate);
			// 거름 밖이지만 같이 보일 퀘스트는 뒤에. 판 HUD 에서 보스 목표 아래 마도서 페이지
			if (alsoShow != null && curFilter != QuestType.None)
				foreach (RuntimeQuest candidate in Data)
					if (candidate.Type != curFilter && alsoShow(candidate))
						filteredQuests.Add(candidate);

			if (CurSlotIndex >= filteredQuests.Count)
				CurSlotIndex = filteredQuests.Count - 1;

			int activeSlotCount = 0;
			for (int i = 0; i < Slots.Count; i++)
			{
				if (Slots[i] is not UIQuestSlot slot)
					continue;
				RuntimeQuest quest = slot.Index >= 0 && slot.Index < filteredQuests.Count ? filteredQuests[slot.Index] : null;

				if (quest == null)
				{
					slot.SetSlot(null);
					slot.gameObject.SetActive(dontShowEmptySlot == false);
				}
				else
				{
					slot.SetRuntimeQuestState(quest.State);
					slot.SetQuest(quest);
					slot.UpdateUI();

					if (quest.QuestSOID == -1)
					{
						slot.SetSlot(null, quest.Name, quest.Description);
					}
					else
					{
						QuestSO questSO = SOHelper.GetQuestSO(quest.QuestSOID);
						if (questSO != null)
							slot.SetSlot(questSO);
						else
							slot.SetSlot(null, quest.Name, quest.Description);
					}

					slot.gameObject.SetActive(true);
				}

				activeSlotCount += slot.gameObject.activeSelf ? 1 : 0;
			}

			if (clickToolTip != null && CurSlot != null && CurSlot.Data != null)
				clickToolTip.SetToolTipContent(CurSlot.Data);

			if (questToolTip != null)
			{
				questToolTip.SetQuest(CurQuest);
				questToolTip.UpdateUI();
			}

			UpdateNoElementInfo();
		}

		public void SetAlsoShow(Predicate<RuntimeQuest> predicate)
		{
			alsoShow = predicate;
			UpdateUI();
		}

		public void SetFilter(QuestType filter)
		{
			curFilter = filter;
			UpdateUI();
		}

		private void OnEnable() => timeManager.RegisterCallback(UpdateUI);
		private void OnDisable() => timeManager.RemoveCallback(UpdateUI);
	}
}