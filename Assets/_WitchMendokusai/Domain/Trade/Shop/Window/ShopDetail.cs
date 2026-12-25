using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>상점 오른쪽 위의 상세. 그림, 이름, 가진 수, 설명, 값과 담을 수. 아직 안 담았거나 하나짜리면 버튼 하나</summary>
	public class ShopDetail : VisualElement
	{
		private const string USS_SELL = "wm-shop-detail--sell";
		private const string USS_SHORT = "wm-shop-detail--short";
		private const string USS_LONG = "wm-shop-detail--long";
		private const string USS_ADD = "wm-shop-detail__one--add";
		private const string USS_COUNT_LONG = "wm-shop-detail__count--long";
		private const float PICTURE_SIZE = 96f;
		// 이보다 길면 값이 수량 단추에 닿음
		private const int LONG_PRICE_LENGTH = 6;
		private const int LONG_AMOUNT = 999;

		/// <summary>담기 또는 빼기</summary>
		public Button OneButton { get; }
		public Button LessButton { get; }
		public Button MoreButton { get; }
		public Button MaxButton { get; }
		/// <summary>왼쪽부터</summary>
		public IReadOnlyList<Button> Buttons { get; }

		private readonly VisualElement picture;
		private readonly Label nameLabel;
		private readonly Label ownedLabel;
		private readonly Label descriptionLabel;
		private readonly VisualElement costCoin;
		private readonly Label costLabel;
		private readonly Label unitLabel;
		private readonly VisualElement buttonRow;
		private readonly Label oneLabel;
		private readonly Label countLabel;
		private ShopOffer offer;

		/// <param name="onChange">맞출 수와 누른 단추</param>
		public ShopDetail(Action<int, Button> onChange)
		{
			AddToClassList("wm-shop-detail");
			AddToClassList(MenuWindow.TILE_CLASS);

			MenuWindow.Part(this, "wm-shop-detail__diamond");
			picture = MenuWindow.Part(MenuWindow.Part(this, "wm-shop-detail__picture"), "wm-shop-picture");
			VisualElement header = MenuWindow.Part(this, "wm-shop-detail__header");
			nameLabel = MenuWindow.Text(header, "wm-shop-detail__name");
			ownedLabel = MenuWindow.Text(header, "wm-shop-detail__owned");
			descriptionLabel = MenuWindow.Text(this, "wm-shop-detail__desc");

			VisualElement cost = MenuWindow.Part(this, "wm-shop-detail__cost");
			VisualElement total = MenuWindow.Part(cost, "wm-shop-detail__total");
			costCoin = MenuWindow.Part(total, "wm-menu-coin");
			costLabel = MenuWindow.Text(total, "wm-shop-detail__value");
			unitLabel = MenuWindow.Text(cost, "wm-shop-detail__unit");

			buttonRow = MenuWindow.Part(this, "wm-shop-detail__buttons");
			OneButton = AddButton("wm-shop-detail__one", () => offer.Amount > 0 ? 0 : 1, onChange);
			oneLabel = MenuWindow.Text(OneButton, "wm-menu-sub-action__label");
			LessButton = AddButton("wm-shop-detail__step", () => offer.Amount - 1, onChange);
			MenuWindow.Part(LessButton, "wm-shop-detail__bar");
			countLabel = MenuWindow.Text(buttonRow, "wm-shop-detail__count");
			MoreButton = AddButton("wm-shop-detail__step", () => offer.Amount + 1, onChange);
			MenuWindow.Part(MoreButton, "wm-shop-detail__bar");
			MenuWindow.Part(MoreButton, "wm-shop-detail__bar").AddToClassList("wm-shop-detail__bar--upright");
			MaxButton = AddButton("wm-shop-detail__max", () => int.MaxValue, onChange);
			MenuWindow.Text(MaxButton, "wm-menu-sub-action__label").text = "최대";
			Buttons = new[] { OneButton, LessButton, MoreButton, MaxButton };
		}

		private Button AddButton(string className, Func<int> targetAmount, Action<int, Button> onChange)
		{
			Button button = new();
			button.clicked += () => onChange(targetAmount(), button);
			button.AddToClassList("wm-menu-sub-action");
			button.AddToClassList(className);
			button.AddToClassList(WMWindow.NAV_CLASS);
			buttonRow.Add(button);
			return button;
		}

		/// <param name="newOffer">고른 물건이 없으면 null, 판째로 숨김</param>
		public void Show(ShopOffer newOffer)
		{
			offer = newOffer;
			SetShown(this, offer != null);
			if (offer == null)
				return;

			ItemData item = offer.Item;
			MenuWindow.SetPicture(picture, item.Sprite, PICTURE_SIZE);
			nameLabel.text = item.Name;
			ownedLabel.text = $"가방 {offer.Goods.OwnedAmount:N0}";
			SetShown(ownedLabel, offer.Goods.OwnedAmount > 0);
			descriptionLabel.text = item.Description;
			ShowCost();
			ShowButtons();
		}

		private void ShowCost()
		{
			string cost = ((long)offer.Price * Mathf.Max(offer.Amount, 1)).ToString("N0");
			EnableInClassList(USS_SELL, offer.IsSell);
			EnableInClassList(USS_SHORT, offer.IsShort);
			EnableInClassList(USS_LONG, cost.Length > LONG_PRICE_LENGTH);
			SetShown(costCoin, offer.IsFree == false);
			costLabel.text = offer.IsFree ? "무료" : offer.IsSell ? "+" + cost : cost;
			unitLabel.text = $"{offer.Price:N0} x {offer.Amount}";
			SetShown(unitLabel, offer.Amount > 1 && offer.Price > 0);
		}

		private void ShowButtons()
		{
			bool isAdded = offer.Amount > 0;
			bool isOneButton = isAdded == false || offer.IsSingle;
			bool canAddMore = offer.Amount < offer.Reachable;

			SetShown(OneButton, isOneButton);
			SetShown(LessButton, isOneButton == false);
			SetShown(countLabel, isOneButton == false);
			SetShown(MoreButton, isOneButton == false);
			SetShown(MaxButton, isOneButton == false);

			OneButton.EnableInClassList(USS_ADD, isAdded == false);
			OneButton.SetEnabled(isAdded || canAddMore);
			oneLabel.text = isAdded ? "빼기" : "담기";
			countLabel.text = offer.Amount.ToString();
			countLabel.EnableInClassList(USS_COUNT_LONG, offer.Amount > LONG_AMOUNT);
			MoreButton.SetEnabled(canAddMore);
			MaxButton.SetEnabled(canAddMore);
		}

		private static void SetShown(VisualElement element, bool isShown) =>
			element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
	}
}
