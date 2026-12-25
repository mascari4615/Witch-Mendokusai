using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	[UxmlElement]
	public partial class ItemGrid : VisualElement
	{
		public const string USS_CLASS = "wm-item-grid";

		private Inventory inventory;
		private readonly List<ItemSlot> slots = new();
		private ItemType filter = ItemType.None;

		public IReadOnlyList<ItemSlot> Slots => slots;

		/// <summary>칸 툴팁. 화면이 고른 물건의 이름과 설명을 따로 보이면 끔</summary>
		public bool HasTooltips { get; set; } = true;

		/// <summary>분류로 거를 때 빈 칸도 남김. 숨기면 집은 순간 그 칸이 사라져 옆 칸이 포인터 밑으로 옴</summary>
		public bool ShowsEmptySlots { get; set; }

		/// <summary>칸이 다시 그려진 뒤</summary>
		public event System.Action Refreshed = delegate { };

		public ItemGrid()
		{
			AddToClassList(USS_CLASS);
		}

		public void Bind(Inventory newInventory)
		{
			if (inventory != null)
				inventory.OnDataChanged -= Refresh;

			inventory = newInventory;

			if (inventory == null)
			{
				BuildSlots(0);
				return;
			}

			BuildSlots(inventory.Capacity);

			foreach (ItemSlot slot in slots)
				slot.SetInventory(inventory);

			inventory.OnDataChanged += Refresh;
			Refresh();
		}

		public void Unbind()
		{
			if (inventory != null)
				inventory.OnDataChanged -= Refresh;
			inventory = null;
		}

		private void BuildSlots(int count)
		{
			while (slots.Count > count)
			{
				ItemSlot lastSlot = slots[^1];
				Remove(lastSlot);
				slots.RemoveAt(slots.Count - 1);
			}

			while (slots.Count < count)
			{
				ItemSlot newSlot = new();
				newSlot.SetIndex(slots.Count);
				Add(newSlot);
				slots.Add(newSlot);
			}
		}

		public void SetFilter(ItemType newFilter)
		{
			filter = newFilter;
			Refresh();
		}

		private void Refresh()
		{
			if (inventory == null)
				return;

			for (int i = 0; i < slots.Count; i++)
			{
				Item item = inventory.GetItem(i);
				slots[i].Bind(item);
				if (HasTooltips == false)
					slots[i].SetTooltipData(null);
				slots[i].style.display = ShouldShow(item) ? DisplayStyle.Flex : DisplayStyle.None;
			}
			Refreshed.Invoke();
		}

		public VisualElement FirstVisibleSlot()
		{
			foreach (ItemSlot slot in slots)
			{
				if (slot.resolvedStyle.display != DisplayStyle.None)
					return slot;
			}
			return null;
		}

		private bool ShouldShow(Item item)
		{
			if (filter == ItemType.None)
				return true;
			if (item == null || item.Data == null)
				return ShowsEmptySlots;
			return item.Data.Type == filter;
		}
	}
}
