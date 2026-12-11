using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 3슬롯 로드아웃 프리셋 PlayerPrefs 영구 저장 및 복원
	public static class RunLoadoutPresetStorage
	{
		public const string DEFAULT_PREFS_KEY = "WM_RUN_LOADOUT_PRESETS_V1";

		public static RunLoadoutPresetBook LoadBook(string prefsKey = DEFAULT_PREFS_KEY)
		{
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			return RunLoadoutPresetBook.DeserializeFromText(raw);
		}

		public static void SaveBook(RunLoadoutPresetBook book, string prefsKey = DEFAULT_PREFS_KEY)
		{
			if (book == null)
				return;
			PlayerPrefs.SetString(prefsKey, book.SerializeToText());
			PlayerPrefs.Save();
		}

		public static bool SaveCurrentRunLoadout(int slotIndex, string presetName, DataManager dataManager, Dungeon dungeon, int threatLevel, string prefsKey = DEFAULT_PREFS_KEY)
		{
			if (dataManager == null)
				return false;
			int dollId = dataManager.CurDollID;
			List<EquipmentData> equipments = dataManager.GetEquipmentData(dollId);
			List<int> equipmentIds = new(equipments.Count);
			for (int i = 0; i < equipments.Count; i++)
			{
				if (equipments[i] != null)
					equipmentIds.Add(equipments[i].ID);
			}

			List<int> constraintIds = new();
			if (dungeon != null)
			{
				List<DungeonConstraint> constraints = dungeon.SelectedConstraints();
				for (int i = 0; i < constraints.Count; i++)
				{
					if (constraints[i] != null)
						constraintIds.Add(constraints[i].ID);
				}
			}

			RunLoadoutPresetBook book = LoadBook(prefsKey);
			bool saved = book.SaveSlot(slotIndex, new LoadoutPresetSlot(presetName, dollId, threatLevel, equipmentIds.ToArray(), constraintIds.ToArray()));
			if (saved)
				SaveBook(book, prefsKey);
			return saved;
		}
	}
}
