using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>위협 단계와 제약의 프리셋. 숫자는 불러오기, 옆은 저장. 빈 칸은 흐림</summary>
	public class DungeonPresetBar : VisualElement
	{
		private const string USS_CLASS = "wm-entrance-preset";
		private const string USS_EMPTY = USS_CLASS + "__load--empty";
		private const string SAVE_TEXT = "저장";

		private readonly List<Button> loadButtons = new();
		private readonly List<Label> saveLabels = new();
		private readonly List<VisualElement> buttons = new();

		public IReadOnlyList<VisualElement> Buttons => buttons;

		public DungeonPresetBar(Action<int> onLoad, Action<int> onSave)
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList("wm-entrance__line");
			MenuWindow.Text(this, "wm-entrance__caption").text = "프리셋";
			for (int i = 0; i < RunLoadoutPresetBook.SLOT_COUNT; i++)
			{
				int slot = i;
				Button load = DungeonEntrancePanel.AddChoice(this, (slot + 1).ToString(), () => onLoad(slot));
				load.AddToClassList(USS_CLASS + "__load");
				DungeonEntranceTip.Attach(load, () => DungeonEntranceTip.Create("프리셋 " + (slot + 1), Describe(slot)));
				loadButtons.Add(load);
				buttons.Add(load);

				Button save = DungeonEntrancePanel.AddChoice(this, SAVE_TEXT, () => onSave(slot));
				save.AddToClassList(USS_CLASS + "__save");
				save.RegisterCallback<FocusOutEvent>(_ => saveLabels[slot].text = SAVE_TEXT);
				saveLabels.Add(save.Q<Label>());
				buttons.Add(save);
			}
		}

		public void Refresh()
		{
			RunLoadoutPresetBook book = RunLoadoutPresetStorage.LoadBook();
			for (int i = 0; i < loadButtons.Count; i++)
			{
				loadButtons[i].EnableInClassList(USS_EMPTY, book.TryLoadSlot(i, out _) == false);
				saveLabels[i].text = SAVE_TEXT;
			}
		}

		/// <summary>그 칸을 떠날 때까지 결과를 버튼에 보임</summary>
		public void ShowSaved(int slot, bool isSaved)
		{
			Refresh();
			saveLabels[slot].text = isSaved ? "저장됨" : "실패";
		}

		private static string Describe(int slotIndex)
			=> RunLoadoutPresetStorage.LoadBook().TryLoadSlot(slotIndex, out LoadoutPresetSlot slot)
				? $"위협 {slot.ThreatLevel}, 제약 {slot.ConstraintIds.Length}개"
				: "비어 있음";
	}
}
