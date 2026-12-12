using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WitchMendokusai
{
	public readonly struct DungeonHistoryEntry
	{
		public readonly string DungeonName;
		public readonly bool IsCleared;
		public readonly int PlaySeconds;
		public readonly int KillCount;
		public readonly long TotalDamage;
		public readonly int MaxSingleHit;

		public DungeonHistoryEntry(string dungeonName, bool isCleared, int playSeconds, int killCount, long totalDamage, int maxSingleHit)
		{
			DungeonName = string.IsNullOrWhiteSpace(dungeonName) ? "던전" : dungeonName.Trim();
			IsCleared = isCleared;
			PlaySeconds = Math.Max(0, playSeconds);
			KillCount = Math.Max(0, killCount);
			TotalDamage = Math.Max(0L, totalDamage);
			MaxSingleHit = Math.Max(0, maxSingleHit);
		}
	}

	// 최근 10판 던전 기록실 영구 저장 및 조회
	public static class DungeonHistoryStorage
	{
		public const string DEFAULT_PREFS_KEY = "WM_DUNGEON_HISTORY_V1";
		public const int MAX_ENTRIES = 10;

		public static List<DungeonHistoryEntry> Load(string prefsKey = DEFAULT_PREFS_KEY)
		{
			List<DungeonHistoryEntry> result = new(MAX_ENTRIES);
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			if (string.IsNullOrWhiteSpace(raw))
				return result;

			string[] lines = raw.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length && result.Count < MAX_ENTRIES; i++)
			{
				string[] p = lines[i].Split('|');
				if (p.Length < 6)
					continue;
				bool cleared = p[1] == "1";
				if (int.TryParse(p[2], out int sec) == false) continue;
				if (int.TryParse(p[3], out int kills) == false) continue;
				if (long.TryParse(p[4], out long totalDmg) == false) continue;
				if (int.TryParse(p[5], out int maxHit) == false) continue;
				result.Add(new DungeonHistoryEntry(p[0], cleared, sec, kills, totalDmg, maxHit));
			}
			return result;
		}

		public static void Record(string dungeonName, DungeonRecord record, string prefsKey = DEFAULT_PREFS_KEY, bool flush = true)
		{
			List<DungeonHistoryEntry> entries = Load(prefsKey);
			DungeonHistoryEntry entry = new(
				dungeonName,
				record.IsCleared,
				(int)record.PlayTime.TotalSeconds,
				record.KillCount,
				record.TotalDamage,
				record.MaxSingleHit);
			entries.Insert(0, entry);
			while (entries.Count > MAX_ENTRIES)
				entries.RemoveAt(entries.Count - 1);

			StringBuilder sb = new(256);
			for (int i = 0; i < entries.Count; i++)
			{
				DungeonHistoryEntry e = entries[i];
				string safeName = e.DungeonName.Replace("|", " ").Replace("\n", " ").Replace("\r", " ");
				sb.Append(safeName).Append('|')
					.Append(e.IsCleared ? '1' : '0').Append('|')
					.Append(e.PlaySeconds).Append('|')
					.Append(e.KillCount).Append('|')
					.Append(e.TotalDamage).Append('|')
					.Append(e.MaxSingleHit).Append('\n');
			}
			PlayerPrefs.SetString(prefsKey, sb.ToString());
			if (flush)
				PlayerPrefs.Save();
		}
	}
}
