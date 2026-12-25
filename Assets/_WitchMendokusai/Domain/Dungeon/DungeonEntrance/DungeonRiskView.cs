using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>위험도 합과 눈금, 최고 기록, 위험도 단계 첫 클리어 보상. 받은 보상은 체크, 지금 위험도로 받는 보상은 밝음</summary>
	public class DungeonRiskView : VisualElement
	{
		private const string USS_CLASS = "wm-constraints-risk";
		private const string USS_WARNING = USS_CLASS + "--warning";
		private const string USS_PIP_ON = USS_CLASS + "__pip--on";
		private const string USS_REWARD = "wm-constraints-reward";

		private readonly Label valueLabel;
		private readonly Label bestLabel;
		private readonly VisualElement meter;
		private readonly VisualElement rewardLine;
		private readonly List<VisualElement> rewards = new();
		private Dungeon dungeon;

		public DungeonRiskView()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			VisualElement header = MenuWindow.Part(this, USS_CLASS + "__header");
			MenuWindow.Text(header, USS_CLASS + "__caption").text = "위험도";
			valueLabel = MenuWindow.Text(header, USS_CLASS + "__value");
			bestLabel = MenuWindow.Text(header, USS_CLASS + "__best");
			meter = MenuWindow.Part(this, USS_CLASS + "__meter");
			rewardLine = MenuWindow.Part(this, USS_CLASS + "__rewards");
		}

		public void SetDungeon(Dungeon newDungeon)
		{
			dungeon = newDungeon;
			bestLabel.text = dungeon.IsCleared ? "최고 " + dungeon.BestRisk : string.Empty;
			meter.Clear();
			int maxRisk = DungeonConstraintRules.MaxRisk(dungeon);
			for (int i = 0; i < maxRisk; i++)
				MenuWindow.Part(meter, USS_CLASS + "__pip");

			rewardLine.Clear();
			rewards.Clear();
			// 보상 없는 던전은 위험도 기록만
			if (dungeon.ConstraintRewardRule == null)
				return;
			foreach (DungeonConstraintRewardRule.RiskMilestone milestone in dungeon.ConstraintRewardRule.Milestones)
			{
				VisualElement reward = MenuWindow.Part(rewardLine, USS_REWARD);
				MenuWindow.Text(reward, USS_REWARD + "__risk").text = milestone.Risk.ToString();
				UIRewardsToolkit items = new();
				items.UpdateUI(milestone.Rewards);
				items.Query<ToolkitSlot>().ForEach(slot => slot.focusable = false);
				reward.Add(items);
				MenuWindow.Part(reward, USS_REWARD + "__check");
				rewards.Add(reward);
			}
		}

		public void SetRisk(int risk)
		{
			valueLabel.text = risk.ToString();
			for (int i = 0; i < meter.childCount; i++)
				meter[i].EnableInClassList(USS_PIP_ON, i < risk);
			DungeonConstraintRewardRule rule = dungeon.ConstraintRewardRule;
			EnableInClassList(USS_WARNING, rule != null && rule.IsWarning(risk));
			for (int i = 0; i < rewards.Count; i++)
			{
				DungeonRiskMilestoneState state = DungeonRiskRewardRules.State(rule.Milestones[i].Risk, dungeon.ClaimedRiskMilestones, risk);
				rewards[i].EnableInClassList(USS_REWARD + "--reached", state == DungeonRiskMilestoneState.ThisClear);
				rewards[i].EnableInClassList(USS_REWARD + "--claimed", state == DungeonRiskMilestoneState.Claimed);
			}
		}
	}
}
