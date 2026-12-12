using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 로컬 테스트 런 자동 밸런스 텔레메트리 누적 저장
	public static class BalanceTelemetryStorage
	{
		public const string PREFS_KEY = "WM_BALANCE_TELEMETRY_V1";
		public const int MAX_ROWS = 20;

		public static void AppendRun(string dungeonName, DungeonRecord record, string prefsKey = PREFS_KEY, bool flush = true)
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
			if (flush)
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
}
