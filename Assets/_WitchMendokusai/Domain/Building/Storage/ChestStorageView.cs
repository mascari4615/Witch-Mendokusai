using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 보관 상자 화면. 왼쪽 보관함, 오른쪽 인벤토리, 아래에 고른 물건의 이름과 설명.
	/// 상자를 누르면 (ChestStorage.AnyOpenRequested) 그 상자의 칸을 묶어 엶. 집고 놓기는 HoldingManager 그대로
	/// </summary>
	public class ChestStorageView : MonoBehaviour
	{
		private const string WINDOW_ID = "ChestStorage";
		private const string USS_CLASS = "wm-menu-chest";
		private const string USS_HELD = "wm-menu-chest--held";
		private const string USS_GRID = "wm-menu-chest__grid";
		private const string USS_OVERLAY = "wm-holding-overlay--menu";

		private MenuWindow window;
		private ItemGrid chestGrid;
		private ItemGrid bagGrid;
		private Label chestCount;
		private Label bagCount;
		private Label itemName;
		private Label itemDescription;
		// 집은 물건이 돌아갈 칸에 흐리게 남는 그림
		private VisualElement ghost;
		private ItemSlot focusedSlot;

		private UIRoot uiRoot;
		private SOManager soManager;
		private HoldingManager holdingManager;

		[Inject]
		public void Construct(UIRoot uiRoot, SOManager soManager, HoldingManager holdingManager)
		{
			this.uiRoot = uiRoot;
			this.soManager = soManager;
			this.holdingManager = holdingManager;
		}

		private void OnEnable() => ChestStorage.AnyOpenRequested += Open;

		private void OnDisable()
		{
			ChestStorage.AnyOpenRequested -= Open;
			if (window == null)
				return;
			holdingManager.HeldChanged -= Refresh;
			chestGrid.Unbind();
			bagGrid.Unbind();
		}

		private void EnsureWindow()
		{
			if (window != null)
				return;

			window = new MenuWindow(uiRoot, WINDOW_ID);
			window.AddToClassList(USS_CLASS);

			(chestCount, chestGrid) = BuildSide("보관함", "left");
			(bagCount, bagGrid) = BuildSide("인벤토리", "right");

			VisualElement strip = MenuWindow.Part(window.Stage, "wm-menu-chest__strip");
			strip.AddToClassList(MenuWindow.TILE_CLASS);
			itemName = MenuWindow.Text(strip, "wm-menu-chest__name");
			itemDescription = MenuWindow.Text(strip, "wm-menu-chest__desc");

			ghost = new VisualElement { pickingMode = PickingMode.Ignore };
			ghost.AddToClassList("wm-menu-chest__ghost");

			window.AddCloseButton();
			window.InitialFocus = chestGrid.FirstVisibleSlot;
			// 들고 있으면 취소 키 한 번은 내려놓기, 다음이 닫기
			window.CancelHandler = holdingManager.ReturnHeld;
			window.OnClosed += () => uiRoot.HoldingOverlay.RemoveFromClassList(USS_OVERLAY);
			holdingManager.HeldChanged += Refresh;
		}

		private (Label, ItemGrid) BuildSide(string title, string side)
		{
			VisualElement header = MenuWindow.Part(window.Stage, "wm-menu-title");
			header.AddToClassList("wm-menu-chest__title--" + side);
			MenuWindow.Text(header, "wm-menu-title__name").text = title;
			Label count = MenuWindow.Text(header, "wm-menu-title__count");

			ItemGrid grid = new() { HasTooltips = false };
			grid.AddToClassList(USS_GRID);
			grid.AddToClassList(USS_GRID + "--" + side);
			grid.RegisterCallback<PointerOverEvent>(OnPointerOver);
			grid.RegisterCallback<FocusInEvent>(OnFocusIn);
			grid.Refreshed += Refresh;
			window.Stage.Add(grid);
			return (count, grid);
		}

		// 가리킨 칸이 곧 고른 칸. 포커스가 집은 그림을 칸 가운데로 옮기므로 다시 포인터 자리로
		private void OnPointerOver(PointerOverEvent evt)
		{
			if (evt.target is not ItemSlot slot || slot == focusedSlot)
				return;
			slot.Focus();
			holdingManager.MoveOverlayTo(evt.position);
		}

		private void OnFocusIn(FocusInEvent evt)
		{
			focusedSlot = evt.target as ItemSlot;
			Refresh();
		}

		private void Open(ChestStorage chest)
		{
			EnsureWindow();
			focusedSlot = null;
			chestGrid.Bind(chest.Inventory);
			bagGrid.Bind(soManager.ItemInventory);
			foreach (ItemGrid grid in new[] { chestGrid, bagGrid })
			{
				foreach (ItemSlot slot in grid.Slots)
					slot.AddToClassList(MenuWindow.TILE_CLASS);
			}
			uiRoot.HoldingOverlay.AddToClassList(USS_OVERLAY);
			window.Open();
		}

		private void Refresh()
		{
			chestCount.text = CountText(chestGrid);
			bagCount.text = CountText(bagGrid);

			Item held = holdingManager.HeldItem;
			window.EnableInClassList(USS_HELD, held != null);
			ItemData shown = (held ?? focusedSlot?.Item)?.Data as ItemData;
			itemName.text = shown != null ? shown.Name : string.Empty;
			itemDescription.text = shown != null ? shown.Description : string.Empty;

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

		private static string CountText(ItemGrid grid)
		{
			int filled = 0;
			foreach (ItemSlot slot in grid.Slots)
			{
				if (slot.IsEmpty == false)
					filled++;
			}
			return $"<b><color=#EEF0F4>{filled}</color></b> / {grid.Slots.Count}";
		}
	}
}
