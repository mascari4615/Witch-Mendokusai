using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	// 업그레이드(장비) 카드 호버/포커스 시 메이플스토리풍 툴팁에 전달할 데이터 스냅샷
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

	// 메이플스토리 툴팁 스타일(아이콘 프레임 + 이름/배지 + 점선 구분 + 설명 + 이번 판 강화 내역) 빌더
	public sealed class DeckChoiceTooltipBuilder : ITooltipBuilder
	{
		public void Build(TooltipView root, object data, TooltipMode mode)
		{
			if (data is not DeckChoiceTooltipData info)
				return;

			// 1. 헤더: 아이콘 프레임 + 이름 + NEW/강화 배지
			VisualElement header = new();
			header.AddToClassList("wm-tooltip__header");

			if (info.Icon != null)
			{
				VisualElement iconBox = new();
				iconBox.AddToClassList("wm-tooltip__icon-box");
				VisualElement icon = new();
				icon.AddToClassList("wm-tooltip__icon");
				icon.style.backgroundImage = new StyleBackground(info.Icon);
				iconBox.Add(icon);
				header.Add(iconBox);
			}

			VisualElement titleCol = new();
			titleCol.AddToClassList("wm-tooltip__title-col");

			Label nameLabel = new(info.Name);
			nameLabel.AddToClassList("wm-tooltip__name");
			titleCol.Add(nameLabel);

			Label badge = new(DeckChoiceTooltipData.FormatUpgradeBadge(info.IsNewEquipment, info.TotalUpgrades));
			badge.AddToClassList("wm-tooltip__badge");
			if (info.IsNewEquipment)
				badge.AddToClassList("wm-tooltip__badge--new");
			titleCol.Add(badge);

			header.Add(titleCol);
			root.Add(header);

			// 2. 구분선 + 장비 설명
			if (string.IsNullOrEmpty(info.Description) == false)
			{
				VisualElement divider = new();
				divider.AddToClassList("wm-tooltip__divider");
				root.Add(divider);

				Label desc = new(info.Description);
				desc.AddToClassList("wm-tooltip__description");
				root.Add(desc);
			}

			// 3. 이번 판 강화 내역 섹션 (보유 카드 아이콘 + 중첩 수)
			if (info.IsNewEquipment == false && info.Upgrades != null && info.Upgrades.Count > 0)
			{
				VisualElement divider2 = new();
				divider2.AddToClassList("wm-tooltip__divider");
				root.Add(divider2);

				VisualElement sectionHeader = new();
				sectionHeader.AddToClassList("wm-tooltip__section-row");
				Label sectionTitle = new("이번 판 강화");
				sectionTitle.AddToClassList("wm-tooltip__section-title");
				Label sectionCount = new($"{info.TotalUpgrades}회");
				sectionCount.AddToClassList("wm-tooltip__section-count");
				sectionHeader.Add(sectionTitle);
				sectionHeader.Add(sectionCount);
				root.Add(sectionHeader);

				VisualElement grid = new();
				grid.AddToClassList("wm-tooltip__upgrade-grid");
				for (int i = 0; i < info.Upgrades.Count; i++)
				{
					DeckChoiceTooltipData.UpgradeEntry entry = info.Upgrades[i];
					VisualElement item = new();
					item.AddToClassList("wm-tooltip__upgrade-item");
					if (entry.Count > 0)
						item.AddToClassList("wm-tooltip__upgrade-item--owned");

					if (entry.Icon != null)
					{
						VisualElement miniIcon = new();
						miniIcon.AddToClassList("wm-tooltip__upgrade-icon");
						miniIcon.style.backgroundImage = new StyleBackground(entry.Icon);
						item.Add(miniIcon);
					}
					if (entry.Count > 0)
					{
						Label countLabel = new($"x{entry.Count}");
						countLabel.AddToClassList("wm-tooltip__upgrade-count");
						item.Add(countLabel);
					}
					grid.Add(item);
				}
				root.Add(grid);
			}
		}
	}
}
