using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>던전 목록 한 줄. 그림, 이름, 깬 기록</summary>
	public class DungeonEntranceRow : VisualElement
	{
		private const string USS_CLASS = "wm-entrance-row";
		private const string USS_CLEARED = USS_CLASS + "--cleared";

		private readonly Label recordLabel;

		public Dungeon Dungeon { get; }

		public DungeonEntranceRow(Dungeon dungeon)
		{
			Dungeon = dungeon;
			focusable = true;
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(MenuWindow.ROW_CLASS);
			AddToClassList(USS_CLASS);
			AddToClassList(WMWindow.NAV_CLASS);

			MenuDiamondImage picture = new() { Sprite = dungeon.KeyArt != null ? dungeon.KeyArt : dungeon.Sprite };
			picture.AddToClassList(USS_CLASS + "__picture");
			Add(picture);
			VisualElement texts = MenuWindow.Part(this, USS_CLASS + "__texts");
			// 데이터 이름의 괄호는 풀어서
			MenuWindow.Text(texts, USS_CLASS + "__name").text = dungeon.Name.Replace("(", string.Empty).Replace(")", string.Empty);
			VisualElement record = MenuWindow.Part(texts, USS_CLASS + "__record");
			MenuWindow.Part(record, USS_CLASS + "__check");
			recordLabel = MenuWindow.Text(record, USS_CLASS + "__risk");
		}

		/// <summary>깼으면 체크, 위험도를 올려 깼으면 그 숫자도. 판에서 돌아오면 바뀌어 있어 열 때마다</summary>
		public void RefreshRecord()
		{
			EnableInClassList(USS_CLEARED, Dungeon.IsCleared);
			recordLabel.text = Dungeon.IsCleared && Dungeon.BestRisk > 0 ? "위험도 " + Dungeon.BestRisk : string.Empty;
		}

		public void SetSelected(bool isSelected) => EnableInClassList(MenuWindow.ROW_SELECTED_CLASS, isSelected);
	}
}
