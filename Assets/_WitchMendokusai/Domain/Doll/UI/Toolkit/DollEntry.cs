using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>인형 목록 한 줄. 얼굴, 이름, 레벨</summary>
	public class DollEntry : VisualElement
	{
		private const float FACE_SIZE = 84f;

		private readonly VisualElement face;
		private readonly Label nameLabel;
		private readonly Label levelLabel;

		public Doll Doll { get; private set; }

		public DollEntry()
		{
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(MenuWindow.ROW_CLASS);
			AddToClassList("wm-menu-doll-row");
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;

			VisualElement frame = MenuWindow.Part(this, "wm-menu-doll-row__frame");
			face = MenuWindow.Part(frame, "wm-menu-doll__picture");
			VisualElement text = MenuWindow.Part(this, "wm-menu-doll-row__text");
			nameLabel = MenuWindow.Text(text, "wm-menu-doll-row__name");
			levelLabel = MenuWindow.Text(text, "wm-menu-doll-row__level");
		}

		public void Bind(Doll doll)
		{
			Doll = doll;
			MenuWindow.SetPicture(face, doll.Sprite, FACE_SIZE);
			nameLabel.text = doll.Name;
			levelLabel.text = $"Lv.{doll.Level}";
		}

		public void SetSelected(bool selected) => EnableInClassList(MenuWindow.ROW_SELECTED_CLASS, selected);
	}
}
