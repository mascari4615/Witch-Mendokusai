using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>단축키 한 묶음의 판. 제목과 줄 (하는 일, 키 그림). 핫바는 이름이 번호뿐이라 키만 나란히</summary>
	public class KeybindGroupTile : VisualElement
	{
		// 이동은 InputEventType 이 아닌 Move 축이라 레지스트리 밖
		private static readonly string[] MOVE_PATHS = { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" };
		// 제목, 안쪽 여백, 판 사이를 줄 수로 센 값
		private const int FRAME_ROWS = 2;
		// 핫바 키 아홉은 두 줄로 접힘
		private const int HOTBAR_ROWS = 2;

		/// <summary>단을 나눌 때 쓰는 높이 (줄 단위)</summary>
		public int HeightInRows { get; }

		public KeybindGroupTile(string category, IReadOnlyList<KeybindEntry> entries)
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList("wm-keys__group");
			MenuWindow.Text(this, "wm-keys__category").text = category;

			if (entries.Count > 0 && entries.All(IsHotbar))
			{
				VisualElement keys = MenuWindow.Part(this, "wm-keys__hotbar");
				foreach (KeybindEntry entry in entries)
					keys.Add(KeyPicture.Create(entry.CurrentPath));
				HeightInRows = FRAME_ROWS + HOTBAR_ROWS;
				return;
			}

			bool isMove = category == KeybindRegistry.MOVE_CATEGORY;
			if (isMove)
				AddRow(KeybindRegistry.MOVE_DISPLAY_NAME, MOVE_PATHS);
			// 같은 창을 여는 키는 한 줄에 나란히
			List<IGrouping<InputEventType, KeybindEntry>> actions = entries.GroupBy(entry => SharedAction(entry.EventType)).ToList();
			foreach (IGrouping<InputEventType, KeybindEntry> action in actions)
				AddRow(KeybindRegistry.GetDisplayName(action.Key), action.Select(entry => entry.CurrentPath).ToArray());
			HeightInRows = FRAME_ROWS + actions.Count + (isMove ? 1 : 0);
		}

		private static bool IsHotbar(KeybindEntry entry)
			=> entry.EventType >= InputEventType.HotbarSlot1 && entry.EventType <= InputEventType.HotbarSlot9;

		// 스탯 키도 인형 창을 엶 (DollView)
		private static InputEventType SharedAction(InputEventType eventType)
			=> eventType == InputEventType.Status ? InputEventType.DollToggle : eventType;

		private void AddRow(string displayName, params string[] paths)
		{
			VisualElement row = MenuWindow.Part(this, "wm-keys__row");
			MenuWindow.Text(row, "wm-keys__name").text = displayName;
			foreach (string path in paths)
				row.Add(KeyPicture.Create(path));
		}
	}
}
