using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 인벤토리 화면. 왼쪽 분류, 가운데 칸, 오른쪽에 고른 물건의 상세.
	/// 집고 놓기, 끌기, 절반 집기, 두 번 눌러 모으기는 HoldingManager 그대로
	/// </summary>
	public class InventoryView : MonoBehaviour
	{
		public const string WINDOW_ID = "Inventory";
		private const long WALLET_INTERVAL_MS = 200;
		private const float PICTURE_MAX_SIZE = 128f;
		private const float HOTBAR_PICTURE_SIZE = 44f;

		[SerializeField] private Inventory inventory;

		private MenuWindow window;
		private MenuDungeonPause dungeonPause;
		private HeldItemView heldView;
		private InventoryFilterBar filterBar;
		private MenuItemGrid grid;
		// 핫바를 쓰는 빌드에서만. 없으면 null
		private MenuItemGrid hotbarGrid;
		private InventoryDetail detail;
		private Label countLabel;
		private Label walletLabel;
		private ItemSlot selectedSlot;

		private UIRoot uiRoot;
		private SOManager soManager;
		private InputManager inputManager;
		private DataManager dataManager;
		private TimeManager timeManager;
		private HoldingManager holdingManager;

		[Inject]
		public void Construct(UIRoot uiRoot, SOManager soManager, InputManager inputManager, DataManager dataManager, TimeManager timeManager, HoldingManager holdingManager)
		{
			this.uiRoot = uiRoot;
			this.soManager = soManager;
			this.inputManager = inputManager;
			this.dataManager = dataManager;
			this.timeManager = timeManager;
			this.holdingManager = holdingManager;
		}

		private void Start()
		{
			if (inventory == null)
				inventory = soManager.ItemInventory;

			window = new MenuWindow(uiRoot, WINDOW_ID);
			VisualElement header = MenuWindow.Part(window.Stage, "wm-menu-title");
			header.AddToClassList("wm-menu-bag__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "인벤토리";
			countLabel = MenuWindow.Text(window.Stage, "wm-menu-bag__count");

			VisualElement wallet = MenuWindow.Part(window.Stage, "wm-menu-bag__wallet");
			MenuWindow.Part(wallet, "wm-menu-coin");
			walletLabel = MenuWindow.Text(wallet, "wm-menu-bag__wallet-value");

			filterBar = new InventoryFilterBar();
			filterBar.FilterChanged += OnFilterChanged;
			window.Stage.Add(filterBar);

			ScrollView scroll = new(ScrollViewMode.Vertical);
			scroll.AddToClassList("wm-menu-bag__list");
			window.Stage.Add(scroll);
			detail = new InventoryDetail();
			window.Stage.Add(detail);

			grid = AddGrid(scroll, inventory, MenuWindowSettings.Load().BagPictureScale, PICTURE_MAX_SIZE);
			grid.AddToClassList("wm-menu-bag__grid");
			if (KeybindRegistry.IsEnabledInThisBuild(InputEventType.HotbarSlot1))
				BuildHotbar();
			window.AddCloseButton();

			heldView = new HeldItemView(window, holdingManager, uiRoot.HoldingOverlay);
			dungeonPause = new MenuDungeonPause(window, timeManager, transform);
			holdingManager.HeldChanged += Refresh;
			window.InitialFocus = () => selectedSlot;
			// 들고 있으면 취소 키 한 번은 내려놓기, 다음이 닫기
			window.CancelHandler = holdingManager.ReturnHeld;
			window.OnOpened += RefreshWallet;
			window.schedule.Execute(RefreshWallet).Every(WALLET_INTERVAL_MS);
			Select(grid.FirstCell());

			inputManager.RegisterInputEvent(InputEventType.Inventory, InputEventResponseType.Performed, OnToggle);
		}

		private void OnDestroy()
		{
			// Start 전에 사라짐
			if (window == null)
				return;
			holdingManager.HeldChanged -= Refresh;
			heldView.Dispose();
			dungeonPause.Dispose();
			grid.Unbind();
			hotbarGrid?.Unbind();
			inputManager.UnregisterInputEvent(InputEventType.Inventory, InputEventResponseType.Performed, OnToggle);
		}

		private MenuItemGrid AddGrid(VisualElement parent, Inventory bound, float pictureScale, float pictureMaxSize)
		{
			MenuItemGrid newGrid = new(pictureScale, pictureMaxSize) { HasTooltips = false };
			newGrid.RegisterCallback<PointerOverEvent>(OnPointerOver);
			newGrid.RegisterCallback<FocusInEvent>(OnFocusIn);
			newGrid.Bind(bound);
			newGrid.Refreshed += Refresh;
			parent.Add(newGrid);
			return newGrid;
		}

		// 화면 아래 핫바는 이 창이 덮으므로 여기서 채움
		private void BuildHotbar()
		{
			VisualElement row = MenuWindow.Part(window.Stage, "wm-menu-bag__hotbar");
			MenuWindow.Text(row, "wm-menu-bag__hotbar-label").text = "핫바";
			hotbarGrid = AddGrid(row, soManager.Hotbar, MenuWindowSettings.Load().BagPictureScale, HOTBAR_PICTURE_SIZE);
		}

		// 가리킨 칸이 곧 고른 칸. 포커스가 집은 그림을 칸 가운데로 옮기므로 다시 포인터 자리로
		private void OnPointerOver(PointerOverEvent evt)
		{
			if (evt.target is not ItemSlot slot || slot == window.focusController.focusedElement)
				return;
			slot.Focus();
			holdingManager.MoveOverlayTo(evt.position);
		}

		private void OnFocusIn(FocusInEvent evt) => Select((ItemSlot)evt.target);

		private void OnFilterChanged()
		{
			grid.Show(filterBar.Current);
			Select(grid.FirstCell());
		}

		private void OnToggle() => dungeonPause.ToggleWindow();

		private void Select(ItemSlot slot)
		{
			selectedSlot?.SetSelected(false);
			selectedSlot = slot;
			selectedSlot.SetSelected(true);
			Refresh();
		}

		private void Refresh()
		{
			// 물건이 바뀌어 고른 칸이 분류에서 빠짐
			if (MenuItemGrid.IsShown(selectedSlot) == false)
			{
				Select(grid.FirstCell());
				return;
			}

			int count = grid.CountItems();
			string total = filterBar.Current == ItemType.None ? $" / {inventory.Capacity}" : string.Empty;
			countLabel.text = $"{filterBar.CurrentName} <b><color=#EEF0F4>{count}</color></b>{total}";

			ItemData shown = (holdingManager.HeldItem ?? selectedSlot.Item)?.Data as ItemData;
			if (shown == null && count == 0)
				detail.Hide();
			else
				detail.Show(shown, shown != null ? OwnedOf(shown.ID) : 0);
		}

		// 가방과 핫바, 손에 든 것까지
		private int OwnedOf(int itemId)
		{
			int owned = inventory.CountByID(itemId);
			if (hotbarGrid != null)
				owned += soManager.Hotbar.CountByID(itemId);
			Item held = holdingManager.HeldItem;
			return held != null && held.Data.ID == itemId ? owned + held.Amount : owned;
		}

		private void RefreshWallet()
		{
			if (window.IsOpen)
				walletLabel.text = $"{dataManager.GameStat[GameStatType.NYANG]:N0}";
		}
	}
}
