using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>강화 화면 오른쪽의 상세. 지금 값과 다음 값, 환불 둘, 강화 버튼</summary>
	public class UpgradeDetail : VisualElement
	{
		private const string USS_SHORT = "wm-upgrade-detail--short";
		private const string USS_MAX = "wm-upgrade-detail--max";

		public Button BuyButton { get; }
		public Button RefundButton { get; }
		public Button ResetButton { get; }

		private readonly VisualElement icon;
		private readonly Label nameLabel;
		private readonly Label levelLabel;
		private readonly VisualElement barHolder;
		private readonly UpgradeBar bar = new();
		private readonly Label descriptionLabel;
		private readonly Label nowLabel;
		private readonly VisualElement arrow;
		private readonly Label nextLabel;
		private readonly Label refundLabel;
		private readonly Label resetLabel;
		private readonly Label buyLabel;
		private readonly VisualElement buyCoin;
		private readonly Label buyPrice;
		private string categoryClass = string.Empty;

		public UpgradeDetail(Action onBuy, Action onRefund, Action onReset)
		{
			AddToClassList("wm-menu-detail");
			AddToClassList("wm-upgrade-detail");
			AddToClassList(MenuWindow.TILE_CLASS);

			MenuWindow.Part(this, "wm-upgrade-detail__diamond");
			icon = MenuWindow.Part(this, "wm-upgrade-detail__icon");
			VisualElement header = MenuWindow.Part(this, "wm-upgrade-detail__header");
			nameLabel = MenuWindow.Text(header, "wm-upgrade-detail__name");
			levelLabel = MenuWindow.Text(header, "wm-upgrade-detail__level");
			barHolder = MenuWindow.Part(this, "wm-upgrade-detail__bar");
			barHolder.Add(bar);
			descriptionLabel = MenuWindow.Text(this, "wm-upgrade-detail__desc");

			VisualElement values = MenuWindow.Part(this, "wm-upgrade-detail__values");
			nowLabel = MenuWindow.Text(values, "wm-upgrade-detail__now");
			arrow = MenuWindow.Part(values, "wm-menu-arrow");
			arrow.AddToClassList("wm-upgrade-detail__arrow");
			nextLabel = MenuWindow.Text(values, "wm-upgrade-detail__next");

			VisualElement refunds = MenuWindow.Part(this, "wm-upgrade-detail__refunds");
			(RefundButton, refundLabel) = AddRefund(refunds, "1단계 환불", onRefund);
			(ResetButton, resetLabel) = AddRefund(refunds, "모두 환불", onReset);

			BuyButton = new Button(onBuy);
			BuyButton.AddToClassList(MenuWindow.TILE_CLASS);
			BuyButton.AddToClassList("wm-menu-action");
			BuyButton.AddToClassList("wm-upgrade-detail__buy");
			BuyButton.AddToClassList(WMWindow.NAV_CLASS);
			buyLabel = MenuWindow.Text(BuyButton, "wm-menu-action__label");
			buyCoin = MenuWindow.Part(BuyButton, "wm-menu-coin");
			buyPrice = MenuWindow.Text(BuyButton, "wm-upgrade-detail__price");
			Add(BuyButton);
		}

		public void Show(UpgradeData upgrade, int nyang)
		{
			if (categoryClass.Length > 0)
				barHolder.RemoveFromClassList(categoryClass);
			categoryClass = UpgradePanel.CategoryClassOf(upgrade.Category);
			barHolder.AddToClassList(categoryClass);

			icon.style.backgroundImage = new StyleBackground(upgrade.Sprite);
			nameLabel.text = upgrade.DisplayName;
			levelLabel.text = $"{upgrade.CurLevel} / {upgrade.MaxLevel}";
			bar.Show(upgrade);
			descriptionLabel.text = upgrade.DisplayDescription;

			bool isMax = upgrade.IsMaxLevel;
			nowLabel.text = upgrade.ValueTextAt(upgrade.CurLevel);
			arrow.style.display = isMax ? DisplayStyle.None : DisplayStyle.Flex;
			nextLabel.text = isMax ? string.Empty : upgrade.ValueTextAt(upgrade.CurLevel + 1);

			bool hasLevel = upgrade.CurLevel > 0;
			ShowRefund(RefundButton, refundLabel, hasLevel ? upgrade.PricePerLevel[upgrade.CurLevel - 1] : 0);
			ShowRefund(ResetButton, resetLabel, upgrade.SpentNyang);

			int price = isMax ? 0 : upgrade.PricePerLevel[upgrade.CurLevel];
			bool isShort = price > nyang;
			EnableInClassList(USS_MAX, isMax);
			EnableInClassList(USS_SHORT, isShort);
			BuyButton.SetEnabled(isMax == false && isShort == false);
			buyLabel.text = isMax ? "최대 단계" : "강화";
			buyCoin.style.display = isMax ? DisplayStyle.None : DisplayStyle.Flex;
			buyPrice.text = isMax ? string.Empty : price.ToString("N0");
		}

		private static (Button, Label) AddRefund(VisualElement parent, string text, Action onClick)
		{
			Button button = new(onClick);
			button.AddToClassList("wm-menu-sub-action");
			button.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(button, "wm-menu-sub-action__label").text = text;
			MenuWindow.Part(button, "wm-menu-coin");
			Label amount = MenuWindow.Text(button, "wm-menu-sub-action__label");
			parent.Add(button);
			return (button, amount);
		}

		private static void ShowRefund(Button button, Label label, int amount)
		{
			button.SetEnabled(amount > 0);
			button.Q(className: "wm-menu-coin").style.display = amount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			label.text = amount > 0 ? $"+{amount:N0}" : string.Empty;
		}
	}
}
