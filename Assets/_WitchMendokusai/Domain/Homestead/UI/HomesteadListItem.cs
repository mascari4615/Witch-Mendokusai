using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>생활 화면 목록의 한 자리. 줄이면 그림, 이름, 한마디, 격자 칸이면 그림과 한마디</summary>
	public class HomesteadListItem : VisualElement
	{
		private const string USS_CLASS = "wm-hsm-item";
		private const string USS_CELL = "wm-hsm-item--cell";
		private const string USS_DIM = "wm-hsm-item--dim";
		private const string USS_MARKED = "wm-hsm-item--marked";
		private const string USS_UNKNOWN = "wm-hsm-item--unknown";
		private const float PICTURE_SIZE = 72f;

		private readonly VisualElement picture;
		private readonly Label nameLabel;
		private readonly Label stateLabel;

		public HomesteadListItem()
		{
			AddToClassList(USS_CLASS);
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			VisualElement frame = MenuWindow.Part(this, "wm-hsm-item__frame");
			picture = MenuWindow.Part(frame, "wm-hsm-picture");
			nameLabel = MenuWindow.Text(this, "wm-menu-row__name");
			nameLabel.AddToClassList("wm-hsm-item__name");
			stateLabel = MenuWindow.Text(this, "wm-hsm-item__state");
			MenuWindow.Part(this, "wm-hsm-item__mark");
		}

		public void Show(HomesteadEntry entry, bool isCell)
		{
			EnableInClassList(MenuWindow.ROW_CLASS, isCell == false);
			EnableInClassList(USS_CELL, isCell);
			EnableInClassList(USS_DIM, entry.IsDim);
			EnableInClassList(USS_MARKED, entry.IsMarked);
			EnableInClassList(USS_UNKNOWN, entry.IsUnknown);
			MenuWindow.SetPicture(picture, entry.Icon, PICTURE_SIZE);
			nameLabel.text = isCell ? string.Empty : entry.Name;
			stateLabel.text = entry.State;
		}

		public void SetSelected(bool isSelected) => EnableInClassList(MenuWindow.ROW_SELECTED_CLASS, isSelected);
	}
}
