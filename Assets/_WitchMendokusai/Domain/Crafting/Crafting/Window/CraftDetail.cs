using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>제작 화면 오른쪽의 상세. 재료에서 결과로 가는 그림, 성공 확률, 실행 버튼</summary>
	public class CraftDetail : VisualElement
	{
		private const string USS_HIDDEN = "wm-menu-detail--hidden";
		private const string USS_WIN = "wm-craft-detail--win";
		private const string USS_LOSE = "wm-craft-detail--lose";
		private const string USS_SHORT = "wm-craft-need--short";
		private const float NEED_PICTURE_SIZE = 72f;
		private const float RESULT_PICTURE_SIZE = 128f;
		private const float ODDS_PICTURE_SIZE = 52f;
		private const float VERDICT_PICTURE_SIZE = 40f;

		public Button ActionButton { get; }

		private readonly CraftWorkshop workshop;
		private readonly Label nameLabel;
		private readonly Label descriptionLabel;
		private readonly VisualElement needs;
		private readonly VisualElement resultPicture;
		private readonly VisualElement verdict;
		private readonly VisualElement odds;
		private readonly Label actionLabel;
		private readonly VisualElement actionCoin;
		private readonly Label actionPrice;

		public CraftDetail(CraftWorkshop workshop, Action onAction)
		{
			this.workshop = workshop;
			AddToClassList("wm-menu-detail");
			AddToClassList("wm-craft-detail");
			AddToClassList(MenuWindow.TILE_CLASS);

			nameLabel = MenuWindow.Text(this, "wm-menu-detail__name");
			descriptionLabel = MenuWindow.Text(this, "wm-craft-detail__desc");

			VisualElement flow = MenuWindow.Part(this, "wm-craft-detail__flow");
			needs = MenuWindow.Part(flow, "wm-craft-detail__needs");
			MenuWindow.Part(flow, "wm-menu-arrow").AddToClassList("wm-craft-detail__arrow");
			VisualElement output = MenuWindow.Part(flow, "wm-craft-detail__output");
			MenuWindow.Part(output, "wm-craft-detail__diamond");
			resultPicture = MenuWindow.Part(output, "wm-craft__picture");
			verdict = MenuWindow.Part(flow, "wm-craft-detail__verdict");

			odds = MenuWindow.Part(this, "wm-craft-detail__odds");

			ActionButton = new Button(onAction);
			ActionButton.AddToClassList(MenuWindow.TILE_CLASS);
			ActionButton.AddToClassList("wm-menu-action");
			ActionButton.AddToClassList(WMWindow.NAV_CLASS);
			actionLabel = MenuWindow.Text(ActionButton, "wm-menu-action__label");
			actionCoin = MenuWindow.Part(ActionButton, "wm-menu-coin");
			actionPrice = MenuWindow.Text(ActionButton, "wm-menu-action__label");
			Add(ActionButton);
		}

		/// <param name="option">null 이면 숨김</param>
		public void Show(CraftOption option, string workName)
		{
			EnableInClassList(USS_HIDDEN, option == null);
			ClearVerdict();
			if (option == null)
				return;

			nameLabel.text = option.Result.Name;
			descriptionLabel.text = option.Result.Description;
			MenuWindow.SetPicture(resultPicture, option.Result.Sprite, RESULT_PICTURE_SIZE);
			BuildOdds(option);
			Refresh(option, workName);
		}

		/// <summary>가진 수와 버튼. 결과 글은 그대로 둠</summary>
		public void Refresh(CraftOption option, string workName)
		{
			needs.Clear();
			foreach (ItemInfo need in option.Ingredients)
			{
				int owned = workshop.CountOf(need.ItemData);
				VisualElement row = MenuWindow.Part(needs, "wm-craft-need");
				row.EnableInClassList(USS_SHORT, owned < need.Amount);
				VisualElement frame = MenuWindow.Part(row, "wm-craft-need__frame");
				MenuWindow.SetPicture(MenuWindow.Part(frame, "wm-craft__picture"), need.ItemData.Sprite, NEED_PICTURE_SIZE);
				MenuWindow.Text(row, "wm-craft-need__name").text = need.ItemData.Name;
				MenuWindow.Text(row, "wm-craft-need__count").text = $"{owned:N0} / {need.Amount}";
			}

			CraftBlock block = workshop.BlockOf(option);
			ActionButton.SetEnabled(block == CraftBlock.None);
			actionLabel.text = block switch
			{
				CraftBlock.Ingredient => "재료 부족",
				CraftBlock.Nyang => "냥 부족",
				CraftBlock.BagFull => "가방 가득 참",
				_ => workName,
			};
			bool hasPrice = option.Recipe.PriceNyang > 0 && block == CraftBlock.None;
			actionCoin.style.display = hasPrice ? DisplayStyle.Flex : DisplayStyle.None;
			actionPrice.text = hasPrice ? option.Recipe.PriceNyang.ToString("N0") : string.Empty;
		}

		public void ShowVerdict(CraftOption option, string workName, bool isSuccess)
		{
			ClearVerdict();
			AddToClassList(isSuccess ? USS_WIN : USS_LOSE);
			MenuWindow.Text(verdict, "wm-craft-detail__verdict-text").text = workName + (isSuccess ? " 성공" : " 실패");
			if (isSuccess == false && option.Byproduct != null)
				AddExchange(verdict, option, VERDICT_PICTURE_SIZE);
		}

		public void ClearVerdict()
		{
			RemoveFromClassList(USS_WIN);
			RemoveFromClassList(USS_LOSE);
			verdict.Clear();
		}

		// 반드시 성공하면 확률도 실패도 적을 것이 없음
		private void BuildOdds(CraftOption option)
		{
			odds.Clear();
			if (option.CanFail == false)
				return;
			MenuWindow.Text(odds, "wm-craft-detail__caption").text = "성공";
			MenuWindow.Text(odds, "wm-craft-detail__percent").text = $"{option.Recipe.Percentage:0.#}%";
			if (option.Byproduct == null)
				return;
			MenuWindow.Text(odds, "wm-craft-detail__caption").text = "실패하면";
			AddExchange(odds, option, ODDS_PICTURE_SIZE);
		}

		// 재료가 부산물로 바뀐다는 그림
		private static void AddExchange(VisualElement parent, CraftOption option, float size)
		{
			MenuWindow.SetPicture(MenuWindow.Part(parent, "wm-craft__picture"), option.Ingredients[0].ItemData.Sprite, size);
			MenuWindow.Part(parent, "wm-menu-arrow").AddToClassList("wm-craft-detail__small-arrow");
			MenuWindow.SetPicture(MenuWindow.Part(parent, "wm-craft__picture"), option.Byproduct.Sprite, size);
		}
	}
}
