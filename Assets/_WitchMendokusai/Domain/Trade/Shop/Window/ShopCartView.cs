using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>상점 오른쪽 아래의 장바구니. 담은 것들과 결제 단추. 결제할 수 없으면 이유가 단추 안에</summary>
	public class ShopCartView : VisualElement
	{
		private sealed class Chip
		{
			public Button Button;
			public VisualElement Picture;
			public Label Amount;
		}

		private const string USS_VOID = "wm-shop-cart--void";
		private const string USS_CHIP_SELL = "wm-shop-chip--sell";
		private const string EMPTY_TEXT = "장바구니가 비었습니다.";
		private const float PICTURE_SIZE = 56f;

		public Button PayButton { get; }
		/// <summary>보이는 것 중 첫 칸. 비었으면 null</summary>
		public Button FirstChip => cart.IsEmpty ? null : chips[0].Button;

		private readonly ShopCart cart;
		private readonly ShopChipRange range;
		private readonly List<Chip> chips = new();
		private readonly VisualElement chipRow;
		private readonly Button frontRest;
		private readonly Button backRest;
		private readonly Label voidLabel;
		private readonly Label payLabel;
		private readonly VisualElement payCoin;
		private readonly Label paySum;
		private readonly Label payBlock;
		private readonly IVisualElementScheduledItem paidTimer;
		private readonly int paidMilliseconds;

		public ShopCartView(ShopCart cart, ShopUISettings settings, Action<ShopCartLine> onChip, Action onPay)
		{
			this.cart = cart;
			range = new ShopChipRange(settings.CartSlots);
			paidMilliseconds = settings.PaidMilliseconds;
			AddToClassList("wm-shop-cart");
			AddToClassList(MenuWindow.TILE_CLASS);

			chipRow = MenuWindow.Part(this, "wm-shop-cart__chips");
			frontRest = AddRest(() => range.Offset - 1);
			for (int i = 0; i < settings.CartSlots; i++)
				AddChip(i, onChip);
			backRest = AddRest(() => range.Offset + range.Shown);
			voidLabel = MenuWindow.Text(this, "wm-shop-cart__void");
			voidLabel.text = EMPTY_TEXT;

			PayButton = new Button(onPay);
			PayButton.AddToClassList(MenuWindow.TILE_CLASS);
			PayButton.AddToClassList("wm-menu-action");
			PayButton.AddToClassList("wm-shop-cart__pay");
			PayButton.AddToClassList(WMWindow.NAV_CLASS);
			payLabel = MenuWindow.Text(PayButton, "wm-menu-action__label");
			payCoin = MenuWindow.Part(PayButton, "wm-menu-coin");
			paySum = MenuWindow.Text(PayButton, "wm-menu-action__label");
			payBlock = MenuWindow.Text(PayButton, "wm-shop-cart__block");
			Add(PayButton);

			paidTimer = schedule.Execute(HidePaid);
			paidTimer.Pause();
		}

		private void AddChip(int slot, Action<ShopCartLine> onChip)
		{
			Chip chip = new() { Button = new Button(() => onChip(cart.Lines[range.Offset + slot])) };
			chip.Button.AddToClassList("wm-shop-chip");
			chip.Button.AddToClassList(WMWindow.NAV_CLASS);
			chip.Picture = MenuWindow.Part(chip.Button, "wm-shop-picture");
			MenuWindow.Part(chip.Button, "wm-shop-chip__sell");
			chip.Amount = MenuWindow.Text(chip.Button, "wm-shop-chip__amount");
			chipRow.Add(chip.Button);
			chips.Add(chip);
		}

		// 마우스로 넘기는 자리. 방향 키는 칸에서 칸으로 바로 감
		private Button AddRest(Func<int> targetIndex)
		{
			Button button = new(() => ChipAt(targetIndex()).Focus()) { focusable = false };
			button.AddToClassList("wm-shop-chip");
			button.AddToClassList("wm-shop-chip--rest");
			chipRow.Add(button);
			return button;
		}

		public void Show(int wallet, bool isBagFull)
		{
			range.SetTotal(cart.Lines.Count);
			ShowChips();
			SetShown(voidLabel, cart.IsEmpty);
			ShowPay(wallet, isBagFull);
		}

		private void ShowChips()
		{
			for (int i = 0; i < chips.Count; i++)
			{
				bool isShown = i < range.Shown;
				SetShown(chips[i].Button, isShown);
				if (isShown == false)
					continue;
				ShopCartLine line = cart.Lines[range.Offset + i];
				MenuWindow.SetPicture(chips[i].Picture, GetItemData(line.Goods.ItemId).Sprite, PICTURE_SIZE);
				chips[i].Amount.text = line.Amount.ToString();
				chips[i].Button.EnableInClassList(USS_CHIP_SELL, line.Side == ShopCartSide.Sell);
			}
			SetShown(frontRest, range.Offset > 0);
			frontRest.text = $"+{range.Offset}";
			SetShown(backRest, range.HiddenAfter > 0);
			backRest.text = $"+{range.HiddenAfter}";
		}

		private void ShowPay(int wallet, bool isBagFull)
		{
			long net = cart.Net;
			long shortfall = cart.Shortfall(wallet);
			bool isSaleOnly = cart.IsEmpty == false && cart.Lines.All(line => line.Side == ShopCartSide.Sell);

			payLabel.text = isSaleOnly ? "판매" : "결제";
			SetShown(payCoin, net != 0);
			SetShown(paySum, net != 0);
			paySum.text = net > 0 ? $"+{net:N0}" : (-net).ToString("N0");
			payBlock.text = shortfall > 0 ? $"{shortfall:N0} 부족" : isBagFull ? "가방 가득" : string.Empty;
			SetShown(payBlock, shortfall > 0 || isBagFull);
			PayButton.SetEnabled(cart.CanCheckout(wallet) && isBagFull == false);
			EnableInClassList(USS_VOID, cart.IsEmpty);
		}

		/// <summary>칸의 장바구니 순번. 칸이 아니면 -1</summary>
		public int IndexOfChip(VisualElement element)
		{
			int slot = chips.FindIndex(chip => chip.Button == element);
			return slot < 0 ? -1 : range.Offset + slot;
		}

		/// <summary>그 순번이 보이게 밀고 그 칸을 냄</summary>
		public Button ChipAt(int index)
		{
			range.Reach(index);
			ShowChips();
			return chips[index - range.Offset].Button;
		}

		/// <summary>결제를 마쳤다는 글. 잠시 뒤나 다음 조작에 지움</summary>
		public void ShowPaid(bool isSale)
		{
			voidLabel.text = isSale ? "판매했습니다." : "결제했습니다.";
			paidTimer.ExecuteLater(paidMilliseconds);
		}

		public void HidePaid()
		{
			paidTimer.Pause();
			voidLabel.text = EMPTY_TEXT;
		}

		private static void SetShown(VisualElement element, bool isShown) =>
			element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
	}
}
