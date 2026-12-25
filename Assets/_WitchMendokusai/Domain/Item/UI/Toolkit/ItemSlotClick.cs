using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 물건 칸을 눌렀다 같은 칸에서 떼거나 확인 키를 누르면 집지 않고 onClick.
	/// 다른 칸까지 끌면 HoldingManager 의 옮기기 그대로
	/// </summary>
	public class ItemSlotClick
	{
		private const int LEFT_BUTTON = 0;

		private readonly HoldingManager holdingManager;
		private readonly Action<ItemSlot> onClick;
		private ItemSlot pressed;

		public ItemSlotClick(ItemGrid grid, HoldingManager holdingManager, Action<ItemSlot> onClick)
		{
			this.holdingManager = holdingManager;
			this.onClick = onClick;
			// 칸이 자기 이벤트를 끊으므로 내려가는 길에 받음
			grid.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			grid.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
			grid.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			pressed = evt.button == LEFT_BUTTON && holdingManager.IsHolding == false ? evt.target as ItemSlot : null;
		}

		private void OnPointerUp(PointerUpEvent evt)
		{
			ItemSlot slot = pressed;
			pressed = null;
			if (slot == null || evt.target != slot)
				return;
			// 누르는 순간 집은 물건을 제자리로
			holdingManager.ReturnHeld();
			onClick(slot);
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			if (holdingManager.IsHolding || evt.target is not ItemSlot slot)
				return;
			evt.StopPropagation();
			onClick(slot);
		}
	}
}
