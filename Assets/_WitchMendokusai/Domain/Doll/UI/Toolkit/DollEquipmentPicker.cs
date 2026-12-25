using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 인형 장비 한 칸에 낄 것을 가방에서 고르는 판. 누르면 바로 바뀌고 끼던 것은 가방의 그 자리로.
	/// 가방 칸과 장비 칸 사이를 끌어 옮기는 것도 됨 (HoldingManager). 낀 장비를 판 어디에 놓아도 가방으로
	/// </summary>
	public class DollEquipmentPicker : VisualElement
	{
		private const string USS_BLOCKED = "wm-menu-doll-picker__blocked";
		private const float PICTURE_SCALE = 4f;
		private const float PICTURE_MAX_SIZE = 104f;

		private readonly Inventory bag;
		private readonly DollEquipmentInventory equipment;
		private readonly HoldingManager holdingManager;
		private readonly Action onDone;
		private readonly MenuItemGrid grid;
		private readonly Label titleLabel;
		private readonly Label nameLabel;
		private readonly Label descriptionLabel;
		private readonly Button removeButton;
		private readonly Label removeLabel;
		private readonly Button cancelButton;
		private readonly Label cancelLabel;
		private int targetIndex;
		// 이름과 설명을 보일 칸. 버튼으로 포커스가 떠나도 남음
		private ItemSlot focusedSlot;

		/// <param name="onDone">골랐거나 뺐거나 그만둠. 닫는 일은 부른 쪽이</param>
		public DollEquipmentPicker(Inventory bag, DollEquipmentInventory equipment, HoldingManager holdingManager, Action onDone)
		{
			this.bag = bag;
			this.equipment = equipment;
			this.holdingManager = holdingManager;
			this.onDone = onDone;
			AddToClassList("wm-menu-doll-picker");
			AddToClassList(MenuWindow.TILE_CLASS);

			titleLabel = MenuWindow.Text(this, "wm-menu-doll-picker__title");
			ScrollView scroll = new(ScrollViewMode.Vertical);
			scroll.AddToClassList("wm-menu-doll-picker__list");
			Add(scroll);
			grid = new MenuItemGrid(PICTURE_SCALE, PICTURE_MAX_SIZE) { HasTooltips = false, ShowsEmptySlots = false };
			scroll.Add(grid);

			VisualElement info = MenuWindow.Part(this, "wm-menu-doll-picker__info");
			nameLabel = MenuWindow.Text(info, "wm-menu-doll-picker__name");
			descriptionLabel = MenuWindow.Text(info, "wm-menu-doll-picker__desc");

			VisualElement buttons = MenuWindow.Part(this, "wm-menu-doll-picker__buttons");
			(removeButton, removeLabel) = AddButton(buttons, RemoveCurrent);
			(cancelButton, cancelLabel) = AddButton(buttons, onDone);
			cancelLabel.text = "취소";

			RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
			grid.RegisterCallback<PointerOverEvent>(OnPointerOver);
			grid.RegisterCallback<FocusInEvent>(OnFocusIn);
			_ = new ItemSlotClick(grid, holdingManager, Equip);
			grid.Bind(bag);
			grid.Show(ItemType.Equipment);
			grid.Refreshed += Refresh;
			equipment.OnDataChanged += Refresh;
			holdingManager.HeldChanged += Refresh;
			Refresh();
		}

		public void Dispose()
		{
			grid.Unbind();
			equipment.OnDataChanged -= Refresh;
			holdingManager.HeldChanged -= Refresh;
		}

		/// <summary>고를 칸을 정하고 가방의 장비를 앞으로 모음</summary>
		public void SetTarget(int slotIndex)
		{
			targetIndex = slotIndex;
			focusedSlot = null;
			titleLabel.text = $"장비 {slotIndex + 1} 바꾸기";
			grid.Show(ItemType.Equipment);
			Refresh();
		}

		/// <summary>열 때 포커스를 줄 칸</summary>
		public VisualElement FirstTarget() => grid.CountItems() > 0 ? grid.FirstCell() : cancelButton;

		private static (Button, Label) AddButton(VisualElement parent, Action onClick)
		{
			Button button = new(onClick);
			button.AddToClassList(MenuWindow.TILE_CLASS);
			button.AddToClassList("wm-menu-sub-action");
			button.AddToClassList("wm-menu-doll-picker__button");
			button.AddToClassList(WMWindow.NAV_CLASS);
			Label label = MenuWindow.Text(button, "wm-menu-sub-action__label");
			parent.Add(button);
			return (button, label);
		}

		private void Refresh()
		{
			foreach (ItemSlot slot in grid.Slots)
			{
				// 집은 칸은 남김. 숨기면 옆 칸이 포인터 밑으로 와서 뗄 때 그 칸에 놓임
				if (slot.Item == null)
					slot.style.display = slot == holdingManager.HeldSourceSlot ? DisplayStyle.Flex : DisplayStyle.None;
				slot.EnableInClassList(USS_BLOCKED, MenuItemGrid.HasShownItem(slot) && equipment.CanAccept(targetIndex, slot.Item) == false);
			}
			RefreshInfo();

			bool isBagFull = bag.Data.Contains(null) == false;
			removeButton.SetEnabled(equipment.GetItem(targetIndex) != null && isBagFull == false);
			removeLabel.text = isBagFull ? "가방 가득 참" : "빼기";
		}

		private void RefreshInfo()
		{
			ItemData item = ShownItem()?.Data as ItemData;
			nameLabel.text = item != null ? item.Name : string.Empty;
			descriptionLabel.text = item != null ? item.Description : "가방에 장비가 없습니다.";
		}

		private Item ShownItem()
		{
			if (holdingManager.IsHolding)
				return holdingManager.HeldItem;
			if (focusedSlot != null && MenuItemGrid.HasShownItem(focusedSlot))
				return focusedSlot.Item;
			return grid.CountItems() > 0 ? grid.FirstCell().Item : null;
		}

		private void OnFocusIn(FocusInEvent evt)
		{
			focusedSlot = (ItemSlot)evt.target;
			RefreshInfo();
		}

		// 가리킨 칸이 곧 고른 칸. 포커스가 집은 그림을 칸 가운데로 옮기므로 다시 포인터 자리로
		private void OnPointerOver(PointerOverEvent evt)
		{
			if (evt.target is not ItemSlot slot || slot == focusController.focusedElement)
				return;
			slot.Focus();
			holdingManager.MoveOverlayTo(evt.position);
		}

		// 빈 칸을 그리지 않으므로 낀 장비는 판 전체가 받아 가방의 빈 칸으로. 칸 밖에 놓은 가방 장비는 제자리로
		private void OnPointerUp(PointerUpEvent evt)
		{
			// 누르고 있던 버튼을 떼는 것은 그 버튼 몫
			if (holdingManager.IsHolding == false || panel.GetCapturingElement(evt.pointerId) != null)
				return;
			ItemSlot source = holdingManager.HeldSourceSlot;
			bool isFromEquipment = source != null && source.Inventory == equipment;
			if (isFromEquipment == false && evt.target is ItemSlot)
				return;

			evt.StopPropagation();
			int emptyIndex = bag.Data.IndexOf(null);
			if (isFromEquipment && emptyIndex >= 0)
			{
				holdingManager.HandleSlotClick(grid.Slots[emptyIndex], bag, evt.button, evt.clickCount);
				return;
			}
			holdingManager.ReturnHeld();
			if (isFromEquipment)
				UiSfx.Play(UiSfxEvent.Blocked);
		}

		private void Equip(ItemSlot slot)
		{
			Item item = slot.Item;
			if (item == null || equipment.CanAccept(targetIndex, item) == false)
			{
				UiSfx.Play(UiSfxEvent.Blocked);
				return;
			}
			bag.SetItem(slot.Index, equipment.GetItem(targetIndex));
			equipment.SetItem(targetIndex, item);
			UiSfx.Play(UiSfxEvent.Confirm);
			onDone();
		}

		private void RemoveCurrent()
		{
			if (bag.TryPlaceBack(-1, equipment.GetItem(targetIndex)) == false)
				throw new InvalidOperationException("빈 칸이 있는데 장비를 가방에 넣지 못함");
			equipment.SetItem(targetIndex, null);
			UiSfx.Play(UiSfxEvent.Confirm);
			onDone();
		}
	}
}
