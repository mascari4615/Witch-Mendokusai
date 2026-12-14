using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Discovery;

namespace WitchMendokusai
{
	/// <summary>
	/// 아이템 카테고리. SOHelper.ForEach&lt;ItemData&gt; 자동 인덱스.
	/// </summary>
	public class ItemDiscoveryCategory : IEntryProvider
	{
		public const string CATALOG_ID = "item";
		private const string ENTRY_PREFIX = "I_";

		public string Id => CATALOG_ID;
		public string DisplayName => "아이템";
		public Sprite Icon => null;
		public IReadOnlyList<string> SubGroups => SUB_GROUPS;

		public static bool TryParseEntryId(string entryId, out int itemId)
		{
			itemId = 0;
			return string.IsNullOrEmpty(entryId) == false
				&& entryId.StartsWith(ENTRY_PREFIX, System.StringComparison.Ordinal)
				&& int.TryParse(entryId.Substring(ENTRY_PREFIX.Length), out itemId);
		}

		private static readonly Dictionary<ItemType, string> ITEM_TYPE_LABELS = new()
		{
			{ ItemType.Loot, "전리품" },
			{ ItemType.Potion, "포션" },
			{ ItemType.Equipment, "장비" },
			{ ItemType.Aspects, "특성" },
		};

		private static readonly List<string> SUB_GROUPS = new()
		{
			"전리품", "포션", "장비", "특성",
		};

		private readonly List<EntryDescriptor> entries = new();

		public void OnActivate()
		{
			entries.Clear();

			SOHelper.ForEach<ItemData>(item =>
			{
				if (item == null)
					return;

				string subGroup = ITEM_TYPE_LABELS.TryGetValue(item.Type, out string label) ? label : null;

				string entryId = $"I_{item.ID}";

				entries.Add(new EntryDescriptor(
					id: entryId,
					displayName: item.Name,
					icon: item.Sprite,
					source: item,
					gradeKey: item.Grade.ToString().ToLowerInvariant(),
					subGroup: subGroup,
					isUnlocked: DiscoveryUnlocks.IsUnlocked(Id, entryId)));
			});

			entries.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
		}

		public void OnDeactivate() => entries.Clear();

		public IReadOnlyList<EntryDescriptor> GetEntries() => entries;

		public VisualElement BuildDetail(EntryDescriptor entry)
		{
			ItemData item = entry.Source as ItemData;
			VisualElement detail = new();

			if (item == null)
				return detail;

			if (string.IsNullOrEmpty(item.Description) == false)
			{
				Label descLabel = new(item.Description);
				descLabel.style.whiteSpace = WhiteSpace.Normal;
				detail.Add(descLabel);
			}

			Label priceLabel = new($"구매가: {item.PurchasePrice}  ·  판매가: {item.SalePrice}  ·  최대보유: {item.MaxAmount}");
			detail.Add(priceLabel);

			if (item.Recipes != null && item.Recipes.Count > 0)
			{
				Label recipesLabel = new($"제작 레시피: {item.Recipes.Count}개");
				detail.Add(recipesLabel);
			}

			return detail;
		}
	}

	/// <summary>
	/// 아이템 갈래의 부분 해금 출처. 레시피가 있는 아이템은 DataManager.IsItemUnlocked 로 판정,
	/// 레시피가 없는 전리품과 장비는 별도 기록이 없어 열림 유지
	/// </summary>
	public class ItemRecipeUnlockSource : IDiscoveryUnlockSource
	{
		public string CatalogId => ItemDiscoveryCategory.CATALOG_ID;

		public bool IsUnlocked(string entryId)
		{
			if (ItemDiscoveryCategory.TryParseEntryId(entryId, out int itemId) == false)
			{
				return false;
			}
			if (SOHelper.TryGet(itemId, out ItemData item) == false || item == null)
			{
				return false;
			}
			if (item.Recipes == null || item.Recipes.Count == 0)
			{
				return true;
			}
			if (DataManager.TryGetExistingInstance(out DataManager dataManager) == false)
			{
				return false;
			}
			return dataManager.IsItemUnlocked(itemId);
		}
	}
}
