using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 전체 화면 창에서 집은 물건을 보이는 방식. 떠난 칸에 흐린 그림을 남기고, 포인터를 따라가는 그림은 판 없이.
	/// 창이 닫히면 되돌리는 일은 HoldingManager 가 맡음
	/// </summary>
	public class HeldItemView
	{
		// 모양은 ChestStorage.uss
		private const string USS_HELD = "wm-menu-chest--held";
		private const string USS_GHOST = "wm-menu-chest__ghost";
		private const string USS_OVERLAY = "wm-holding-overlay--menu";

		private readonly MenuWindow window;
		private readonly HoldingManager holdingManager;
		private readonly VisualElement ghost = new() { pickingMode = PickingMode.Ignore };

		public HeldItemView(MenuWindow window, HoldingManager holdingManager, HoldingOverlay overlay)
		{
			this.window = window;
			this.holdingManager = holdingManager;
			ghost.AddToClassList(USS_GHOST);
			window.OnOpened += () => overlay.AddToClassList(USS_OVERLAY);
			window.OnClosed += () => overlay.RemoveFromClassList(USS_OVERLAY);
			holdingManager.HeldChanged += Refresh;
		}

		public void Dispose() => holdingManager.HeldChanged -= Refresh;

		private void Refresh()
		{
			Item held = holdingManager.HeldItem;
			window.EnableInClassList(USS_HELD, held != null);

			ItemSlot source = holdingManager.HeldSourceSlot;
			if (held == null || source == null || source.IsEmpty == false || window.Contains(source) == false)
			{
				ghost.RemoveFromHierarchy();
				return;
			}
			ghost.style.backgroundImage = new StyleBackground(((ItemData)held.Data).Sprite);
			if (ghost.parent != source)
				source.Add(ghost);
		}
	}
}
