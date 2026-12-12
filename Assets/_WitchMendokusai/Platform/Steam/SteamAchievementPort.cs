using System.Collections.Generic;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>Steam 업적 쓰기 창구. 실패/오프라인 ID는 로컬 큐에 보관 후 다음 온라인 세션에서 자동 재전송</summary>
	public sealed class SteamAchievementPort : IAchievementPlatformPort
	{
		private const string RETRY_PREFS_KEY = "WM_STEAM_ACH_RETRY_V1";
		private readonly HashSet<string> pendingIds = new();
		private bool loaded;

		public bool Unlock(string platformAchievementId)
		{
			if (string.IsNullOrEmpty(platformAchievementId))
				return false;

			EnsureLoaded();
			bool ok = TryTriggerImmediate(platformAchievementId);
			if (ok)
			{
				if (pendingIds.Remove(platformAchievementId))
					SavePending();
			}
			else if (pendingIds.Add(platformAchievementId))
			{
				SavePending();
			}
			return ok;
		}

		public void Flush()
		{
			EnsureLoaded();
			if (pendingIds.Count > 0 && SteamClient.IsValid)
				RetryPending();
			if (SteamClient.IsValid)
				SteamUserStats.StoreStats();
		}

		public int RetryPending()
		{
			EnsureLoaded();
			if (pendingIds.Count == 0 || SteamClient.IsValid == false)
				return 0;

			List<string> succeeded = null;
			foreach (string id in pendingIds)
			{
				if (TryTriggerImmediate(id))
				{
					succeeded ??= new List<string>();
					succeeded.Add(id);
				}
			}

			if (succeeded == null || succeeded.Count == 0)
				return 0;

			for (int i = 0; i < succeeded.Count; i++)
				pendingIds.Remove(succeeded[i]);
			SavePending();
			SteamUserStats.StoreStats();
			return succeeded.Count;
		}

		private static bool TryTriggerImmediate(string platformAchievementId)
		{
			if (SteamClient.IsValid == false)
				return false;
			Achievement achievement = new Achievement(platformAchievementId);
			// apply false: 저장은 Flush 에서 한 번에
			return achievement.Trigger(false);
		}

		private void EnsureLoaded()
		{
			if (loaded)
				return;
			loaded = true;
			string raw = PlayerPrefs.GetString(RETRY_PREFS_KEY, string.Empty);
			if (string.IsNullOrEmpty(raw))
				return;
			string[] parts = raw.Split(',');
			for (int i = 0; i < parts.Length; i++)
			{
				string id = parts[i].Trim();
				if (string.IsNullOrEmpty(id) == false)
					pendingIds.Add(id);
			}
		}

		private void SavePending()
		{
			if (pendingIds.Count == 0)
			{
				PlayerPrefs.DeleteKey(RETRY_PREFS_KEY);
			}
			else
			{
				List<string> ordered = new(pendingIds);
				PlayerPrefs.SetString(RETRY_PREFS_KEY, string.Join(",", ordered));
			}
			PlayerPrefs.Save();
		}
	}
}
