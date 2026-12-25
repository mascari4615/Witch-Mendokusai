using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	public enum ShopCategory
	{
		All = 0,
		Weapon = 1,
		Tool = 2,
		Potion = 3,
		Loot = 4,
		Sell = 5,
	}

	/// <summary>상점 왼쪽의 분류. 파는 물건이 없는 분류는 숨김. 판매는 맨 아래에 따로</summary>
	public class ShopCategoryBar : VisualElement
	{
		private const string USS_CLASS = "wm-shop-categories";
		private const string BUTTON_ACTIVE_CLASS = "wm-menu-tab--active";

		private static readonly (ShopCategory Category, string Name, string Icon)[] ENTRIES =
		{
			(ShopCategory.All, "전체", "all"),
			(ShopCategory.Weapon, "무기", "weapon"),
			(ShopCategory.Tool, "도구", "tool"),
			(ShopCategory.Potion, "소모품", "potion"),
			(ShopCategory.Loot, "재료", "loot"),
			(ShopCategory.Sell, "판매", "sell"),
		};

		private readonly List<Button> buttons = new();
		private readonly List<ShopCategory> available = new();

		public ShopCategory Current { get; private set; }
		public Button ActiveButton => ButtonOf(Current);

		public ShopCategoryBar(Action<ShopCategory> onClick)
		{
			AddToClassList(USS_CLASS);
			pickingMode = PickingMode.Ignore;
			foreach ((ShopCategory category, string label, string icon) in ENTRIES)
			{
				Button button = new(() => onClick(category));
				button.AddToClassList("wm-menu-tab");
				button.AddToClassList(WMWindow.NAV_CLASS);
				button.AddToClassList($"{USS_CLASS}__{icon}");
				MenuWindow.Part(button, "wm-menu-tab__mark");
				MenuWindow.Part(button, "wm-menu-tab__icon").AddToClassList($"{USS_CLASS}__icon--{icon}");
				MenuWindow.Text(button, "wm-menu-tab__label").text = label;
				Add(button);
				buttons.Add(button);
			}
			MenuWindow.Part(ButtonOf(ShopCategory.Sell), USS_CLASS + "__line");
		}

		public static bool Matches(ShopCategory category, ItemData item) => category switch
		{
			ShopCategory.All => true,
			ShopCategory.Weapon => item is EquipmentData weapon && weapon.EquipmentType == EquipmentType.Default,
			ShopCategory.Tool => item is EquipmentData tool && tool.EquipmentType != EquipmentType.Default,
			ShopCategory.Potion => item.Type == ItemType.Potion,
			ShopCategory.Loot => item.Type == ItemType.Loot,
			_ => false,
		};

		public void SetStock(List<ItemData> stock)
		{
			available.Clear();
			foreach ((ShopCategory category, _, _) in ENTRIES)
			{
				bool isShown = category == ShopCategory.All || category == ShopCategory.Sell || stock.Exists(item => Matches(category, item));
				ButtonOf(category).style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
				if (isShown)
					available.Add(category);
			}
		}

		public void SetCurrent(ShopCategory category)
		{
			Current = category;
			foreach ((ShopCategory other, _, _) in ENTRIES)
				ButtonOf(other).EnableInClassList(BUTTON_ACTIVE_CLASS, other == category);
		}

		/// <summary>보이는 분류 안에서 옆 분류. 끝을 넘으면 null</summary>
		public ShopCategory? Neighbor(int direction)
		{
			int index = available.IndexOf(Current) + direction;
			return index >= 0 && index < available.Count ? available[index] : null;
		}

		/// <summary>끝을 넘으면 반대쪽 끝으로</summary>
		public ShopCategory NeighborWrapped(int direction) =>
			available[(available.IndexOf(Current) + direction + available.Count) % available.Count];

		private Button ButtonOf(ShopCategory category) => buttons[(int)category];
	}
}
