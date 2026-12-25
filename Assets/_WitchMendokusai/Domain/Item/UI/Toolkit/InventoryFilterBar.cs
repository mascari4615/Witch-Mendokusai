using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>인벤토리 화면 왼쪽의 분류</summary>
	public class InventoryFilterBar : VisualElement
	{
		private const string ACTIVE_CLASS = "wm-menu-tab--active";

		// None 은 전체
		private static readonly (ItemType Type, string Name, string Icon)[] FILTERS =
		{
			(ItemType.None, "전체", "all"),
			(ItemType.Loot, "재료", "loot"),
			(ItemType.Potion, "물약", "potion"),
			(ItemType.Equipment, "장비", "equipment"),
			(ItemType.Aspects, "특성", "aspects"),
		};

		public event Action FilterChanged = delegate { };

		public ItemType Current { get; private set; } = ItemType.None;
		public string CurrentName => Array.Find(FILTERS, filter => filter.Type == Current).Name;

		private readonly List<Button> buttons = new();

		public InventoryFilterBar()
		{
			AddToClassList("wm-menu-bag__tabs");
			foreach ((ItemType type, string name, string icon) in FILTERS)
			{
				Button button = new(() => Select(type));
				button.AddToClassList("wm-menu-tab");
				button.AddToClassList(WMWindow.NAV_CLASS);
				MenuWindow.Part(button, "wm-menu-tab__mark");
				MenuWindow.Part(button, "wm-menu-tab__icon").AddToClassList("wm-menu-bag__icon--" + icon);
				MenuWindow.Text(button, "wm-menu-tab__label").text = name;
				Add(button);
				buttons.Add(button);
			}
			RefreshActive();
		}

		private void Select(ItemType type)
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
				buttons[i].EnableInClassList(ACTIVE_CLASS, FILTERS[i].Type == Current);
		}
	}
}
