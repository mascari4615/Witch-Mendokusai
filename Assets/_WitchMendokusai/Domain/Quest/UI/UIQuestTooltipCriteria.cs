using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	[RequireComponent(typeof(CanvasGroup))]
	public class UIQuestTooltipCriteria : MonoBehaviour
	{
		private CanvasGroup canvasGroup;
		private UISlot[] slots;

		public void Init()
		{
			canvasGroup = GetComponent<CanvasGroup>();
			slots = GetComponentsInChildren<UISlot>(true);

			foreach (UISlot slot in slots)
			{
				slot.Init();
				slot.gameObject.SetActive(false);
			}
		}

		public void SetCriteria(RuntimeQuest quest)
		{
			bool hasQuest = (quest != null) && (quest.Criteria != null) && (quest.Criteria.Count > 0);
			canvasGroup.SetVisible(hasQuest);

			if (hasQuest == false)
			{
				// foreach (UISlot slot in slots)
				// 	slot.gameObject.SetActive(false);
				return;
			}

			List<RuntimeCriteria> criteria = quest.Criteria;

			for (int i = 0; i < slots.Length; i++)
			{
				if (i < criteria.Count)
				{
					slots[i].gameObject.SetActive(true);

					Sprite criteriaSprite = null;
					string criteriaName = "";
					string criteriaDesc = "";

					switch (criteria[i].Criteria)
					{
						case IntCriteria intCriteria:
							GameStatData expStat = GetGameStatData(GameStatType.VILLAGE_QUEST_EXP);
							criteriaSprite = expStat != null ? expStat.Sprite : null;
							criteriaName = intCriteria.IntVariable != null ? intCriteria.IntVariable.Name : string.Empty;
							break;
						case ItemCountCriteria itemCountCriteria:
							ItemData itemData = GetItemData(itemCountCriteria.ItemID);
							criteriaSprite = itemData != null ? itemData.Sprite : null;
							criteriaName = itemData != null ? itemData.Name : string.Empty;
							break;
						case StatCriteria statCriteria:
							GameStatData statIcon = GetGameStatData(GameStatType.VILLAGE_QUEST_EXP);
							criteriaSprite = statIcon != null ? statIcon.Sprite : null;
							criteriaName = StatDisplayName.Get(statCriteria.Type);
							break;
						case GameStatCriteria gameStatCriteria:
							GameStatData gameStatIcon = GetGameStatData(GameStatType.VILLAGE_QUEST_EXP);
							criteriaSprite = gameStatIcon != null ? gameStatIcon.Sprite : null;
							criteriaName = StatDisplayName.Get(gameStatCriteria.Type);
							break;
					}

					if (criteria[i].Criteria is NumCriteria numCriteria)
					{
						// 누적 기록 조건은 목표를 넘어 쌓임. 표시는 목표에서 멈춤
						int targetValue = numCriteria.GetTargetValue();
						int shownValue = Mathf.Min(numCriteria.GetCurValue(), targetValue);
						criteriaDesc = $"{shownValue}/{targetValue} ({Mathf.Min(numCriteria.GetProgress(), 1f) * 100:0}%)";
					}

					slots[i].SetSlot(criteriaSprite, criteriaName, criteriaDesc);
				}
				else
				{
					slots[i].gameObject.SetActive(false);
				}
			}
		}
	}
}