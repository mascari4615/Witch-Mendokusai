using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>상점 물건 한 칸. 그림과 값, 담은 수. 파는 칸은 왼쪽 위에 가진 수</summary>
	public class ShopCell : VisualElement
	{
		private const string USS_CLASS = "wm-shop-cell";
		private const string USS_SELECTED = "wm-shop-cell--selected";
		private const string USS_SELL = "wm-shop-cell--sell";
		private const string USS_DIMMED = "wm-shop-cell--dimmed";
		private const string USS_SHORT = "wm-shop-cell--short";
		private const string USS_LONG = "wm-shop-cell--long";
		private const float PICTURE_SIZE = 64f;
		// 이보다 크면 가진 수와 담은 수가 한 줄에서 겹침
		private const int LONG_AMOUNT = 999;

		private readonly VisualElement coin;
		private readonly Label priceLabel;
		private readonly Label ownedLabel;
		private readonly Label amountLabel;

		public ItemData Item { get; }

		public ShopCell(ItemData item)
		{
			Item = item;
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			MenuWindow.Part(this, "wm-shop-cell__glow");
			VisualElement holder = MenuWindow.Part(this, "wm-shop-cell__picture");
			MenuWindow.SetPicture(MenuWindow.Part(holder, "wm-shop-picture"), item.Sprite, PICTURE_SIZE);

			VisualElement price = MenuWindow.Part(this, "wm-shop-cell__price");
			coin = MenuWindow.Part(price, "wm-menu-coin");
			priceLabel = MenuWindow.Text(price, "wm-shop-cell__value");
			ownedLabel = MenuWindow.Text(this, "wm-shop-cell__owned");
			amountLabel = MenuWindow.Text(this, "wm-shop-cell__amount");
		}

		public void Refresh(ShopOffer offer)
		{
			EnableInClassList(USS_SELL, offer.IsSell);
			EnableInClassList(USS_DIMMED, offer.IsDimmed);
			EnableInClassList(USS_SHORT, offer.IsShort);
			EnableInClassList(USS_LONG, offer.IsSell && offer.Goods.OwnedAmount > LONG_AMOUNT);

			coin.style.display = offer.IsFree ? DisplayStyle.None : DisplayStyle.Flex;
			priceLabel.text = offer.IsFree ? "무료" : offer.Price.ToString("N0");
			ownedLabel.text = offer.IsSell ? $"x{offer.Goods.OwnedAmount}" : string.Empty;
			amountLabel.text = offer.Amount.ToString();
			amountLabel.style.display = offer.Amount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public void SetSelected(bool selected) => EnableInClassList(USS_SELECTED, selected);
	}
}
