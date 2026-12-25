using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>
	/// 상점 화면. 왼쪽 분류, 가운데 물건, 오른쪽 상세와 장바구니. 담는 규칙은 DomainSDK ShopCart.
	/// 살 것과 팔 것을 같이 담아 한 번에 결제하고, 냥이나 가방 칸이 모자라면 결제를 막음
	/// </summary>
	public partial class ShopPanel : MenuWindowPanel
	{
		private sealed class InventoryBag : IShopBag
		{
			private readonly Inventory inventory;

			public InventoryBag(Inventory inventory) => this.inventory = inventory;

			public int Consume(int itemId, int amount) => inventory.Consume(itemId, amount);
			public int Add(int itemId, int amount) => inventory.Add(GetItemData(itemId), amount);
		}

		private const string USS_WALLET_LONG = "wm-shop-wallet--long";
		// 지금 냥과 결제 뒤 냥을 합친 글자 수. 넘으면 닫기 단추에 닿음
		private const int LONG_WALLET_LENGTH = 15;

		private ShopUISettings settings;
		private ShopCart cart;
		private NPC npc;
		private List<ItemData> items = new();
		private int selectedIndex;

		private Label titleLabel;
		private VisualElement walletRow;
		private Label walletLabel;
		private VisualElement walletArrow;
		private Label walletAfterLabel;
		private ShopCategoryBar categories;
		private ShopGrid grid;
		private ShopDetail detail;
		private ShopCartView cartView;
		private Button closeButton;

		private SOManager soManager;
		private DataManager dataManager;
		private InputManager inputManager;

		public override string Name => settings.PanelName;
		public override Sprite PanelIcon => settings.PanelIcon;
		protected override string WindowId => "Shop";

		private Inventory Bag => soManager.ItemInventory;
		private ShopCartSide CurrentSide => categories.Current == ShopCategory.Sell ? ShopCartSide.Sell : ShopCartSide.Buy;
		private int Wallet
		{
			get => dataManager.GameStat[GameStatType.NYANG];
			set => dataManager.GameStat[GameStatType.NYANG] = value;
		}

		[Inject]
		public void Construct(SOManager soManager, DataManager dataManager, InputManager inputManager)
		{
			this.soManager = soManager;
			this.dataManager = dataManager;
			this.inputManager = inputManager;
		}

		/// <summary>패널 묶음이 Init 을 부르기 전에</summary>
		public void SetSettings(ShopUISettings newSettings) => settings = newSettings;

		protected override void Build()
		{
			cart = new ShopCart(settings.CartLineLimit);

			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList("wm-shop-title");
			titleLabel = MenuWindow.Text(header, "wm-menu-title__name");

			walletRow = MenuWindow.Part(Window.Stage, "wm-shop-wallet");
			MenuWindow.Part(walletRow, "wm-menu-coin");
			walletLabel = MenuWindow.Text(walletRow, "wm-shop-wallet__value");
			walletArrow = MenuWindow.Part(walletRow, "wm-menu-arrow");
			walletArrow.AddToClassList("wm-shop-wallet__arrow");
			walletAfterLabel = MenuWindow.Text(walletRow, "wm-shop-wallet__value");
			walletAfterLabel.AddToClassList("wm-shop-wallet__after");

			categories = new ShopCategoryBar(OnCategoryClicked);
			Window.Stage.Add(categories);
			grid = new ShopGrid(settings, Select, AddSelected);
			Window.Stage.Add(grid);
			detail = new ShopDetail(ChangeAmount);
			Window.Stage.Add(detail);
			cartView = new ShopCartView(cart, settings, OnChipClicked, Pay);
			Window.Stage.Add(cartView);
			closeButton = Window.AddCloseButton();

			Window.InitialFocus = () => ListTarget;
			Window.NavigationStep = Step;
			Window.CancelHandler = StepBack;
			Window.OnOpened += ListenTabKey;
			Window.OnClosed += StopTabKey;
			Window.OnClosed += cart.Clear;
			// 결제했다는 글은 다음 조작에 지움
			Window.RegisterCallback<PointerDownEvent>(_ => cartView.HidePaid(), TrickleDown.TrickleDown);
			Window.RegisterCallback<NavigationMoveEvent>(_ => cartView.HidePaid(), TrickleDown.TrickleDown);
			Window.RegisterCallback<NavigationSubmitEvent>(_ => cartView.HidePaid(), TrickleDown.TrickleDown);
		}

		public override void SetNPC(NPCObject npcObject)
		{
			npc = npcObject.Data;
			cart.Clear();
			cartView.HidePaid();
			titleLabel.text = npc.Name;
			categories.SetStock(npc.ItemDataBuffers[0].InitItems);
			ShowCategory(ShopCategory.All);
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			if (inputManager != null)
				StopTabKey();
		}

		private void ListenTabKey() =>
			inputManager.RegisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);

		private void StopTabKey() =>
			inputManager.UnregisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);

		private void ShowCategory(ShopCategory category)
		{
			categories.SetCurrent(category);
			selectedIndex = 0;
			grid.ScrollToTop();
			UpdateUI();
		}

		public override void UpdateUI()
		{
			items = categories.Current == ShopCategory.Sell
				? BagItems()
				: npc.ItemDataBuffers[0].InitItems.Where(item => ShopCategoryBar.Matches(categories.Current, item)).ToList();
			selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, items.Count - 1));
			grid.Show(items);
			Refresh();
		}

		// 물건 목록은 그대로, 고른 칸과 장바구니만 바뀜
		private void Refresh()
		{
			int wallet = Wallet;
			grid.SetSelected(selectedIndex);
			foreach (ShopCell cell in grid.Cells)
				cell.Refresh(OfferOf(cell.Item, wallet));
			detail.Show(items.Count > 0 ? OfferOf(items[selectedIndex], wallet) : null);

			bool isBagFull = cart.IsEmpty == false && cart.FitsIn(BagSlots(), GetItemData) == false;
			cartView.Show(wallet, isBagFull);
			RefreshWallet(wallet, cart.Net != 0 && cart.CanCheckout(wallet) && isBagFull == false);
		}

		private void RefreshWallet(int wallet, bool isAfterShown)
		{
			walletLabel.text = wallet.ToString("N0");
			walletAfterLabel.text = isAfterShown ? cart.WalletAfter(wallet).ToString("N0") : string.Empty;
			walletArrow.style.display = isAfterShown ? DisplayStyle.Flex : DisplayStyle.None;
			walletRow.EnableInClassList(USS_WALLET_LONG, walletLabel.text.Length + walletAfterLabel.text.Length > LONG_WALLET_LENGTH);
		}

		private ShopGoods GoodsOf(ItemData item) =>
			new(item.ID, npc.GetShopPrice(item), item.SalePrice, item.MaxAmount, Bag.CountByID(item.ID));

		private ShopOffer OfferOf(ItemData item, int wallet) => new(item, GoodsOf(item), CurrentSide, npc.IsShopFree, cart, wallet);

		private List<Item> BagSlots()
		{
			List<Item> slots = new(Bag.Capacity);
			for (int i = 0; i < Bag.Capacity; i++)
				slots.Add(Bag.GetItem(i));
			return slots;
		}

		private List<ItemData> BagItems() => BagSlots()
			.Where(slot => slot != null)
			.Select(slot => (ItemData)slot.Data)
			.Distinct()
			.OrderBy(item => item.ID)
			.ToList();

		private void Select(ItemData item)
		{
			int index = items.IndexOf(item);
			if (index == selectedIndex)
				return;
			selectedIndex = index;
			Refresh();
		}

		private void OnCategoryClicked(ShopCategory category)
		{
			if (category == categories.Current)
				return;
			ShowCategory(category);
			UiSfx.Play(UiSfxEvent.Tab);
		}

		private void OnTabInput()
		{
			ShowCategory(categories.NeighborWrapped(inputManager.IsShiftHeld ? -1 : 1));
			UiSfx.Play(UiSfxEvent.Tab);
			FocusFirst(ListTarget);
		}

		private void AddSelected()
		{
			SetAmount(cart.AmountOf(items[selectedIndex].ID, CurrentSide) + 1);
			FocusFirst(grid.SelectedCell);
		}

		private void ChangeAmount(int amount, Button source)
		{
			SetAmount(amount);
			// 단추가 바뀌거나 꺼지면 남은 단추로
			FocusFirst(source, detail.MoreButton, detail.LessButton, detail.OneButton, grid.SelectedCell);
		}

		private void SetAmount(int amount)
		{
			ItemData item = items[selectedIndex];
			int before = cart.AmountOf(item.ID, CurrentSide);
			int after = cart.SetAmount(GoodsOf(item), CurrentSide, amount, Wallet);
			UiSfx.Play(after > before ? UiSfxEvent.Confirm : after < before ? UiSfxEvent.Cancel : UiSfxEvent.PurchaseFail);
			Refresh();
		}

		// 담은 것을 누르면 그 물건을 골라 수를 고치게 함
		private void OnChipClicked(ShopCartLine line)
		{
			ItemData item = GetItemData(line.Goods.ItemId);
			if (line.Side != CurrentSide || items.Contains(item) == false)
				ShowCategory(line.Side == ShopCartSide.Sell ? ShopCategory.Sell : ShopCategory.All);
			Select(item);
			grid.RevealSelected();
			UiSfx.Play(UiSfxEvent.FocusMove);
			FocusFirst(detail.LessButton, detail.OneButton);
		}

		private void Pay()
		{
			bool isSale = cart.Lines.All(line => line.Side == ShopCartSide.Sell);
			ShopCheckoutResult result = cart.Checkout(Wallet, new InventoryBag(Bag));
			Wallet = (int)result.Wallet;
			// 거래가 끝난 자리에서 저장
			dataManager.SaveManager.SaveData();
			UiSfx.Play(UiSfxEvent.Purchase);
			UpdateUI();
			cartView.ShowPaid(isSale);
			FocusFirst(ListTarget);
		}
	}
}
