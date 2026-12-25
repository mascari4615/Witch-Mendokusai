using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	// 업그레이드(장비) 카드 호버/포커스 시 툴팁에 전달할 데이터 스냅샷
	public sealed class DeckChoiceTooltipData
	{
		public readonly struct UpgradeEntry
		{
			public readonly Sprite Icon;
			public readonly string Name;
			public readonly int Count;

			public UpgradeEntry(Sprite icon, string name, int count)
			{
				Icon = icon;
				Name = name;
				Count = count;
			}
		}

		public Sprite Icon { get; }
		public string Name { get; }
		public string Description { get; }
		public bool IsNewEquipment { get; }
		public int TotalUpgrades { get; }
		public IReadOnlyList<UpgradeEntry> Upgrades { get; }

		public DeckChoiceTooltipData(Sprite icon, string name, string description, bool isNewEquipment, int totalUpgrades, IReadOnlyList<UpgradeEntry> upgrades)
		{
			Icon = icon;
			Name = name ?? string.Empty;
			Description = description ?? string.Empty;
			IsNewEquipment = isNewEquipment;
			TotalUpgrades = Mathf.Max(0, totalUpgrades);
			Upgrades = upgrades;
		}

		public static string FormatUpgradeBadge(bool isNewEquipment, int totalUpgrades)
			=> isNewEquipment ? "NEW" : $"강화 {Mathf.Max(0, totalUpgrades)}회";
	}

	// 이름과 강화 횟수, 설명, 이번 판에 강화한 카드 그림. 장비 그림은 옆의 카드가 보여 줘서 없음
	public sealed class DeckChoiceTooltipBuilder : ITooltipBuilder
	{
		public void Build(TooltipView root, object data, TooltipMode mode)
		{
			if (data is not DeckChoiceTooltipData info)
				return;

			VisualElement header = MenuWindow.Part(root, "wm-tooltip__header");
			MenuWindow.Text(header, "wm-tooltip__name").text = info.Name;
			Label badge = MenuWindow.Text(header, "wm-tooltip__badge");
			badge.text = DeckChoiceTooltipData.FormatUpgradeBadge(info.IsNewEquipment, info.TotalUpgrades);
			badge.EnableInClassList("wm-tooltip__badge--new", info.IsNewEquipment);

			if (string.IsNullOrEmpty(info.Description) == false)
				MenuWindow.Text(root, "wm-tooltip__description").text = info.Description;

			if (info.IsNewEquipment || info.Upgrades == null || info.Upgrades.Count == 0)
				return;
			VisualElement grid = MenuWindow.Part(root, "wm-tooltip__upgrade-grid");
			foreach (DeckChoiceTooltipData.UpgradeEntry entry in info.Upgrades)
			{
				VisualElement item = MenuWindow.Part(grid, "wm-tooltip__upgrade-item");
				item.EnableInClassList("wm-tooltip__upgrade-item--owned", entry.Count > 0);
				MenuWindow.Part(item, "wm-tooltip__upgrade-icon").style.backgroundImage = new StyleBackground(entry.Icon);
				if (entry.Count > 0)
					MenuWindow.Text(item, "wm-tooltip__upgrade-count").text = $"x{entry.Count}";
			}
		}
	}
}
