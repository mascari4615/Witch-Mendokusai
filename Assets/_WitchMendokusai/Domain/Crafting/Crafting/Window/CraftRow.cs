using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>제작 목록 한 줄. 결과 그림과 이름, 지금 만들 수 있으면 "가능"</summary>
	public class CraftRow : VisualElement
	{
		private const string USS_CLASS = "wm-craft-row";
		private const string USS_BLOCKED = "wm-craft-row--blocked";
		private const float PICTURE_SIZE = 64f;

		private readonly Label stateLabel;
		private bool isCraftable;
		private bool isSelected;

		public CraftOption Option { get; }

		public CraftRow(CraftOption option)
		{
			Option = option;
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(MenuWindow.ROW_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			VisualElement frame = MenuWindow.Part(this, "wm-craft-row__frame");
			MenuWindow.SetPicture(MenuWindow.Part(frame, "wm-craft__picture"), option.Result.Sprite, PICTURE_SIZE);
			MenuWindow.Text(this, "wm-menu-row__name").text = option.Result.Name;
			stateLabel = MenuWindow.Text(this, "wm-craft-row__state");
		}

		public void SetCraftable(bool newCraftable)
		{
			isCraftable = newCraftable;
			Refresh();
		}

		public void SetSelected(bool newSelected)
		{
			isSelected = newSelected;
			Refresh();
		}

		private void Refresh()
		{
			EnableInClassList(MenuWindow.ROW_SELECTED_CLASS, isSelected);
			EnableInClassList(USS_BLOCKED, isCraftable == false && isSelected == false);
			// 흐린 줄은 이미 못 만든다는 뜻. 고른 줄은 금색이라 글로
			stateLabel.text = isCraftable ? "가능" : isSelected ? "부족" : string.Empty;
		}
	}
}
