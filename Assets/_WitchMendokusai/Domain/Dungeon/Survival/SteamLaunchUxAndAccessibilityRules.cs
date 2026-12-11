using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WitchMendokusai
{
	// 투사체 및 이펙트 시각 혼잡도(불투명도) 영구 옵션
	public static class VisualClutterSettings
	{
		public const string PREFS_KEY = "WM_VISUAL_CLUTTER_ALPHA_V1";
		public const float MIN_ALPHA = 0.25f;
		public const float MAX_ALPHA = 1.0f;

		public static float GetEffectAlpha(string prefsKey = PREFS_KEY)
		{
			float raw = PlayerPrefs.GetFloat(prefsKey, MAX_ALPHA);
			return Mathf.Clamp(raw, MIN_ALPHA, MAX_ALPHA);
		}

		public static void SetEffectAlpha(float alpha, string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.SetFloat(prefsKey, Mathf.Clamp(alpha, MIN_ALPHA, MAX_ALPHA));
			PlayerPrefs.Save();
		}
	}

	// 보스 패턴 연습장 상태 및 저스트 대시 성공률 집계
	public sealed class BossPracticeSession
	{
		public int Attempts { get; private set; }
		public int JustDashSuccesses { get; private set; }
		public bool InvinciblePractice { get; set; } = true;

		public void RecordAttempt(bool justDashSucceeded)
		{
			Attempts++;
			if (justDashSucceeded)
				JustDashSuccesses++;
		}

		public float SuccessRate => Attempts > 0 ? (float)JustDashSuccesses / Attempts : 0f;
	}

	public enum SteamAchievementId
	{
		FirstClear = 0,
		BossNoHit = 1,
		SynergySixSet = 2,
		OvertimeFiveMin = 3,
		HighSingleHit = 4,
	}

	// 스팀 도전과제 마일스톤 자동 판정 브리지
	public static class SteamAchievementRules
	{
		public static List<SteamAchievementId> EvaluateRun(DungeonRecord record, int maxSynergyCount, double overtimeSeconds, int playerHitCount)
		{
			List<SteamAchievementId> unlocked = new(5);
			if (record.IsCleared)
				unlocked.Add(SteamAchievementId.FirstClear);
			if (record.IsCleared && record.BossKillCount > 0 && playerHitCount == 0)
				unlocked.Add(SteamAchievementId.BossNoHit);
			if (maxSynergyCount >= CardSynergyRules.TIER_THREE_THRESHOLD)
				unlocked.Add(SteamAchievementId.SynergySixSet);
			if (overtimeSeconds >= 300d)
				unlocked.Add(SteamAchievementId.OvertimeFiveMin);
			if (record.MaxSingleHit >= 5000)
				unlocked.Add(SteamAchievementId.HighSingleHit);
			return unlocked;
		}
	}

	// 스팀 도전과제 해금 상태 영구 저장소
	public static class SteamAchievementStorage
	{
		public const string DEFAULT_PREFS_KEY = "WM_STEAM_ACHIEVEMENTS_V1";

		public static HashSet<SteamAchievementId> LoadUnlocked(string prefsKey = DEFAULT_PREFS_KEY)
		{
			HashSet<SteamAchievementId> set = new();
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			if (string.IsNullOrWhiteSpace(raw))
				return set;
			string[] tokens = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < tokens.Length; i++)
			{
				if (int.TryParse(tokens[i], out int val))
					set.Add((SteamAchievementId)val);
			}
			return set;
		}

		public static List<SteamAchievementId> UnlockBatch(IReadOnlyList<SteamAchievementId> candidates, string prefsKey = DEFAULT_PREFS_KEY)
		{
			List<SteamAchievementId> newlyUnlocked = new();
			if (candidates == null || candidates.Count == 0)
				return newlyUnlocked;
			HashSet<SteamAchievementId> set = LoadUnlocked(prefsKey);
			for (int i = 0; i < candidates.Count; i++)
			{
				if (set.Add(candidates[i]))
					newlyUnlocked.Add(candidates[i]);
			}
			if (newlyUnlocked.Count > 0)
			{
				List<int> ids = new(set.Count);
				foreach (SteamAchievementId id in set)
					ids.Add((int)id);
				PlayerPrefs.SetString(prefsKey, string.Join(",", ids));
				PlayerPrefs.Save();
			}
			return newlyUnlocked;
		}
	}

	// 짧은 빌드 공유 코드 인코딩/디코딩
	public static class BuildShareCodeRules
	{
		private const string PREFIX = "WM1";

		public static string Encode(int dollId, int threatLevel, int seed, int[] equipmentIds)
		{
			StringBuilder sb = new(48);
			sb.Append(PREFIX).Append('-')
				.Append(dollId).Append('-')
				.Append(Math.Max(0, threatLevel)).Append('-')
				.Append(seed.ToString("X"));
			if (equipmentIds != null && equipmentIds.Length > 0)
			{
				sb.Append('-');
				for (int i = 0; i < equipmentIds.Length; i++)
				{
					if (i > 0)
						sb.Append('.');
					sb.Append(equipmentIds[i]);
				}
			}
			return sb.ToString();
		}

		public static bool TryDecode(string code, out int dollId, out int threatLevel, out int seed, out int[] equipmentIds)
		{
			dollId = 0;
			threatLevel = 0;
			seed = 0;
			equipmentIds = Array.Empty<int>();
			if (string.IsNullOrWhiteSpace(code))
				return false;

			string[] parts = code.Trim().Split('-');
			if (parts.Length < 4 || parts[0] != PREFIX)
				return false;
			if (int.TryParse(parts[1], out dollId) == false)
				return false;
			if (int.TryParse(parts[2], out threatLevel) == false)
				return false;
			if (int.TryParse(parts[3], System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out seed) == false)
				return false;

			if (parts.Length >= 5 && string.IsNullOrWhiteSpace(parts[4]) == false)
			{
				string[] eqTokens = parts[4].Split('.');
				List<int> parsed = new(eqTokens.Length);
				for (int i = 0; i < eqTokens.Length; i++)
				{
					if (int.TryParse(eqTokens[i], out int eqId))
						parsed.Add(eqId);
				}
				equipmentIds = parsed.ToArray();
			}
			return true;
		}
	}

	// 실시간 미니 DPS 미터기 한 줄 포매터
	public static class LiveDpsMeterFormatter
	{
		public static string FormatTopLine(double elapsedSeconds, Func<int, string> equipmentNameOf, int maxCount = 3)
		{
			EquipmentDamageSummary[] top = DungeonDamageTracker.BuildTopSummaries(elapsedSeconds, maxCount);
			if (top.Length == 0)
				return "DPS 대기";
			StringBuilder sb = new(96);
			sb.Append("DPS ");
			for (int i = 0; i < top.Length; i++)
			{
				if (i > 0)
					sb.Append(" | ");
				string name = equipmentNameOf != null ? equipmentNameOf(top[i].EquipmentId) : $"#{top[i].EquipmentId}";
				sb.Append($"{name} {Mathf.RoundToInt(top[i].Dps):N0}/s");
			}
			return sb.ToString();
		}
	}
}
