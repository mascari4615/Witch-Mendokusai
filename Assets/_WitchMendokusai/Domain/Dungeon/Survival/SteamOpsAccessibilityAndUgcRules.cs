using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	public enum ColorblindPreset
	{
		Default = 0,
		Deuteranopia = 1,
		Tritanopia = 2,
		HighContrast = 3,
	}

	// 색맹 및 고대비 텔레그래프 색상 프리셋 영구 설정
	public static class ColorblindPresetSettings
	{
		public const string PREFS_KEY = "WM_COLORBLIND_PRESET_V1";

		public static ColorblindPreset Current(string prefsKey = PREFS_KEY)
		{
			int raw = PlayerPrefs.GetInt(prefsKey, 0);
			return Enum.IsDefined(typeof(ColorblindPreset), raw) ? (ColorblindPreset)raw : ColorblindPreset.Default;
		}

		public static void Set(ColorblindPreset preset, string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.SetInt(prefsKey, (int)preset);
			PlayerPrefs.Save();
		}

		public static Color EnemyTelegraphColor(ColorblindPreset preset) => preset switch
		{
			ColorblindPreset.Deuteranopia => new Color(0.95f, 0.65f, 0.05f, 0.85f),
			ColorblindPreset.Tritanopia => new Color(0.95f, 0.25f, 0.45f, 0.85f),
			ColorblindPreset.HighContrast => new Color(1.00f, 0.15f, 0.90f, 0.95f),
			_ => new Color(0.92f, 0.22f, 0.22f, 0.80f),
		};
	}

	public enum AimAssistMode
	{
		Manual = 0,
		Hybrid = 1,
		Auto = 2,
	}

	// 원핸드/오토에임 어시스트 강도 및 패드 데드존 영구 설정
	public static class AimAssistSettings
	{
		public const string MODE_KEY = "WM_AIM_ASSIST_MODE_V1";
		public const string DEADZONE_KEY = "WM_GAMEPAD_DEADZONE_V1";
		public const float MIN_DEADZONE = 0.05f;
		public const float MAX_DEADZONE = 0.40f;

		public static AimAssistMode GetMode(string key = MODE_KEY)
		{
			int raw = PlayerPrefs.GetInt(key, (int)AimAssistMode.Hybrid);
			return Enum.IsDefined(typeof(AimAssistMode), raw) ? (AimAssistMode)raw : AimAssistMode.Hybrid;
		}

		public static void SetMode(AimAssistMode mode, string key = MODE_KEY)
		{
			PlayerPrefs.SetInt(key, (int)mode);
			PlayerPrefs.Save();
		}

		public static float GetDeadzone(string key = DEADZONE_KEY)
			=> Mathf.Clamp(PlayerPrefs.GetFloat(key, 0.15f), MIN_DEADZONE, MAX_DEADZONE);

		public static void SetDeadzone(float value, string key = DEADZONE_KEY)
		{
			PlayerPrefs.SetFloat(key, Mathf.Clamp(value, MIN_DEADZONE, MAX_DEADZONE));
			PlayerPrefs.Save();
		}
	}

	// 로컬 테스트 런 자동 밸런스 텔레메트리 누적 저장
	public static class BalanceTelemetryStorage
	{
		public const string PREFS_KEY = "WM_BALANCE_TELEMETRY_V1";
		public const int MAX_ROWS = 20;

		public static void AppendRun(string dungeonName, DungeonRecord record, string prefsKey = PREFS_KEY)
		{
			string safeDungeon = string.IsNullOrWhiteSpace(dungeonName) ? "Dungeon" : dungeonName.Replace("\"", string.Empty).Replace("\n", " ");
			string row = $"{{\"dungeon\":\"{safeDungeon}\",\"cleared\":{(record.IsCleared ? "true" : "false")},\"sec\":{(int)record.PlayTime.TotalSeconds},\"lv\":{record.Level},\"kills\":{record.KillCount},\"dmg\":{record.TotalDamage}}}";
			string existing = PlayerPrefs.GetString(prefsKey, string.Empty);
			List<string> rows = new();
			if (string.IsNullOrWhiteSpace(existing) == false)
				rows.AddRange(existing.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));
			rows.Add(row);
			while (rows.Count > MAX_ROWS)
				rows.RemoveAt(0);
			PlayerPrefs.SetString(prefsKey, string.Join("\n", rows));
			PlayerPrefs.Save();
		}

		public static string[] ReadRows(string prefsKey = PREFS_KEY)
		{
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			return string.IsNullOrWhiteSpace(raw)
				? Array.Empty<string>()
				: raw.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		}
	}

	// 커스텀 키바인딩 영구 저장 및 기본값 복구
	public static class CustomKeybindStorage
	{
		public const string PREFIX = "WM_KEYBIND_V1_";

		public static string GetBinding(string actionName, string fallback, string prefix = PREFIX)
		{
			if (string.IsNullOrWhiteSpace(actionName))
				return fallback;
			string saved = PlayerPrefs.GetString(prefix + actionName, string.Empty);
			return string.IsNullOrWhiteSpace(saved) ? fallback : saved;
		}

		public static void SetBinding(string actionName, string keyCodeText, string prefix = PREFIX)
		{
			if (string.IsNullOrWhiteSpace(actionName) || string.IsNullOrWhiteSpace(keyCodeText))
				return;
			PlayerPrefs.SetString(prefix + actionName, keyCodeText.Trim());
			PlayerPrefs.Save();
		}

		public static void ResetBinding(string actionName, string prefix = PREFIX)
		{
			if (string.IsNullOrWhiteSpace(actionName))
				return;
			PlayerPrefs.DeleteKey(prefix + actionName);
			PlayerPrefs.Save();
		}
	}

	// 스팀 넥스트 페스트 데모/프롤로그 빌드 제한 게이트 규칙
	public static class DemoBuildGateRules
	{
		public const int DEMO_MAX_THREAT_LEVEL = 1;

		public static bool IsDungeonAllowed(bool isDemoBuild, int dungeonIndex, int allowedDemoIndex = 0)
			=> isDemoBuild == false || dungeonIndex == allowedDemoIndex;

		public static int ClampThreatLevel(bool isDemoBuild, int requestedThreatLevel)
			=> isDemoBuild ? Math.Min(DEMO_MAX_THREAT_LEVEL, Math.Max(0, requestedThreatLevel)) : Math.Max(0, requestedThreatLevel);
	}

	[Serializable]
	public sealed class UgcCardDefinition
	{
		public int Id;
		public string Name;
		public int DamageBonus;
		public int AttackSpeedBonus;
		public int MaxStack;
	}

	// 외부 JSON 기반 커스텀 카드 안전 로드 및 경계 검증
	public static class UgcContentJsonLoader
	{
		public const int MAX_SAFE_STAT_BONUS = 200;
		public const int MAX_SAFE_STACK = 10;

		public static bool TryParseCard(string json, out UgcCardDefinition definition)
		{
			definition = null;
			if (string.IsNullOrWhiteSpace(json))
				return false;
			try
			{
				UgcCardDefinition parsed = JsonUtility.FromJson<UgcCardDefinition>(json);
				if (parsed == null || parsed.Id <= 0 || string.IsNullOrWhiteSpace(parsed.Name))
					return false;
				parsed.DamageBonus = Math.Max(0, Math.Min(MAX_SAFE_STAT_BONUS, parsed.DamageBonus));
				parsed.AttackSpeedBonus = Math.Max(0, Math.Min(MAX_SAFE_STAT_BONUS, parsed.AttackSpeedBonus));
				parsed.MaxStack = Math.Max(1, Math.Min(MAX_SAFE_STACK, parsed.MaxStack));
				definition = parsed;
				return true;
			}
			catch (ArgumentException)
			{
				return false;
			}
		}
	}
}
