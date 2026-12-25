using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>인벤토리 화면 오른쪽의 상세. 고른 물건의 큰 그림, 이름, 설명, 가진 수, 판매가</summary>
	public class InventoryDetail : VisualElement
	{
		private const string USS_HIDDEN = "wm-menu-detail--hidden";
		private const float PICTURE_SCALE = 9f;
		private const float PICTURE_MAX_SIZE = 300f;

		private readonly VisualElement picture;
		private readonly Label nameLabel;
		private readonly Label descriptionLabel;
		private readonly Label ownedLabel;
		private readonly Label priceLabel;

		public InventoryDetail()
		{
			AddToClassList("wm-menu-detail");
			AddToClassList("wm-menu-bag-detail");
			AddToClassList(MenuWindow.TILE_CLASS);

			VisualElement frame = MenuWindow.Part(this, "wm-menu-bag-detail__frame");
			MenuWindow.Part(frame, "wm-menu-bag-detail__diamond");
			picture = MenuWindow.Part(frame, "wm-menu-bag-detail__picture");
			nameLabel = MenuWindow.Text(this, "wm-menu-bag-detail__name");
			descriptionLabel = MenuWindow.Text(this, "wm-menu-bag-detail__desc");
			VisualElement foot = MenuWindow.Part(this, "wm-menu-bag-detail__foot");
			ownedLabel = MenuWindow.Text(foot, "wm-menu-bag-detail__fact");
			priceLabel = MenuWindow.Text(foot, "wm-menu-bag-detail__fact");
		}

		/// <summary>보일 물건이 하나도 없는 분류에서는 판째 숨김</summary>
		public void Hide() => AddToClassList(USS_HIDDEN);

		/// <param name="item">null 이면 빈 칸을 고른 것. 판만 남김</param>
		public void Show(ItemData item, int owned)
		{
			RemoveFromClassList(USS_HIDDEN);
			nameLabel.text = item != null ? item.Name : string.Empty;
			descriptionLabel.text = item != null ? item.Description : string.Empty;
			ownedLabel.text = item != null ? FactOf("보유", owned) : string.Empty;
			// 0 은 팔 수 없는 물건
			priceLabel.text = item != null && item.SalePrice > 0 ? FactOf("판매가", item.SalePrice) : string.Empty;
			if (item != null)
				MenuItemGrid.SetPicture(picture, item.Sprite, PICTURE_SCALE, PICTURE_MAX_SIZE);
			else
				picture.style.backgroundImage = StyleKeyword.None;
		}

		private static string FactOf(string caption, int value) => $"{caption} <size=28><b><color=#EEF0F4>{value:N0}</color></b></size>";
	}
}
