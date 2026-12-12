using System;
using UnityEngine;

namespace WitchMendokusai
{
	public enum CombatPopupMode
	{
		Off = 0,
		KeyOnly = 1,
		All = 2,
	}

	public enum CombatPopupImportance
	{
		Detail = 0,
		Key = 1,
	}

	// 전투 팝 텍스트 노출 단계 영구 옵션 (끄기 / 핵심만 / 전체)
	public static class CombatPopupTextSettings
	{
		public const string PREFS_KEY = "WM_COMBAT_POPUP_MODE_V1";

		public static CombatPopupMode Current(string prefsKey = PREFS_KEY)
		{
			int raw = PlayerPrefs.GetInt(prefsKey, (int)CombatPopupMode.KeyOnly);
			return Enum.IsDefined(typeof(CombatPopupMode), raw) ? (CombatPopupMode)raw : CombatPopupMode.KeyOnly;
		}

		public static void Set(CombatPopupMode mode, string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.SetInt(prefsKey, (int)mode);
			PlayerPrefs.Save();
		}

		public static bool ShouldShow(CombatPopupImportance importance, CombatPopupMode mode)
		{
			if (mode == CombatPopupMode.Off)
				return false;
			if (mode == CombatPopupMode.All)
				return true;
			return importance == CombatPopupImportance.Key;
		}

		public static bool ShouldShow(CombatPopupImportance importance, string prefsKey = PREFS_KEY)
			=> ShouldShow(importance, Current(prefsKey));

		public static void TryShow(string text, Vector3 worldPos, CombatPopupImportance importance)
		{
			if (string.IsNullOrEmpty(text) || ShouldShow(importance) == false)
				return;
			if (UIManager.TryGetExistingInstance(out UIManager ui))
			{
				Vector3 jitter = new(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0f, 0.28f), 0f);
				ui.PopText(text, TextType.Warning, worldPos + jitter);
			}
		}
	}
}
