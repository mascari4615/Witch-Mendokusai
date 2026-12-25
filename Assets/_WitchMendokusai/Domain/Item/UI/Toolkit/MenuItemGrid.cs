using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 전체 화면 창 모양의 물건 칸 묶음. 도트 그림을 같은 배율로 키우고, 거를 때는 맞는 물건을 앞으로 모음.
	/// 칸 크기는 화면마다의 USS
	/// </summary>
	public class MenuItemGrid : ItemGrid
	{
		// 칸의 색과 모양은 보관함 화면과 같음 (ChestStorage.uss)
		private const string USS_CELLS = "wm-menu-chest__grid";
		private const string USS_CLASS_MENU = "wm-menu-items";

		private readonly float pictureScale;
		private readonly float pictureMaxSize;

		/// <param name="pictureScale">도트 하나의 크기</param>
		/// <param name="pictureMaxSize">이보다 크면 줄임. 무대 좌표의 한 변</param>
		public MenuItemGrid(float pictureScale, float pictureMaxSize)
		{
			this.pictureScale = pictureScale;
			this.pictureMaxSize = pictureMaxSize;
			ShowsEmptySlots = true;
			AddToClassList(USS_CELLS);
			AddToClassList(USS_CLASS_MENU);
			Refreshed += RefreshPictures;
		}

		/// <summary>지금 분류에 맞는 물건이 든 칸 수</summary>
		public int CountItems()
		{
			int count = 0;
			foreach (ItemSlot slot in Slots)
			{
				if (HasShownItem(slot))
					count++;
			}
			return count;
		}

		/// <summary>분류를 바꾸고 맞는 물건을 앞으로. 물건을 옮기는 동안에는 자리를 바꾸지 않음</summary>
		public void Show(ItemType type)
		{
			SetFilter(type);
			Sort((left, right) => OrderOf((ItemSlot)left, type).CompareTo(OrderOf((ItemSlot)right, type)));
		}

		/// <summary>화면에서 맨 앞에 보이는 칸</summary>
		public ItemSlot FirstCell()
		{
			foreach (VisualElement child in Children())
			{
				if (IsShown(child))
					return (ItemSlot)child;
			}
			throw new InvalidOperationException("보이는 칸이 없음");
		}

		public static bool IsShown(VisualElement slot) => slot.style.display.value != DisplayStyle.None;

		public static bool HasShownItem(ItemSlot slot) => slot.Item != null && IsShown(slot);

		private int OrderOf(ItemSlot slot, ItemType type)
		{
			bool isBehind = type != ItemType.None && HasShownItem(slot) == false;
			return isBehind ? Slots.Count + slot.Index : slot.Index;
		}

		private void RefreshPictures()
		{
			foreach (ItemSlot slot in Slots)
			{
				slot.AddToClassList(MenuWindow.TILE_CLASS);
				if (slot.IsEmpty == false)
					SetPicture(slot.Q(className: Slot.ICON_CLASS), ((ItemData)slot.Item.Data).Sprite, pictureScale, pictureMaxSize);
			}
		}

		/// <summary>도트 그림을 정한 배율로. 한 변이 maxSize 를 넘으면 줄임. 그림이 아직 없는 물건은 비움</summary>
		public static void SetPicture(VisualElement picture, Sprite sprite, float scale, float maxSize)
		{
			if (sprite == null)
			{
				picture.style.backgroundImage = StyleKeyword.None;
				return;
			}
			float longSide = Mathf.Max(sprite.rect.width, sprite.rect.height);
			MenuWindow.SetPicture(picture, sprite, Mathf.Min(longSide * scale, maxSize));
		}
	}
}
