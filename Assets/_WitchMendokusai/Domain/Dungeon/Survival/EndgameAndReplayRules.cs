using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 무한 탑(심연 계단) 60초 단위 층별 스케일링 규칙
	public static class EndlessTowerRules
	{
		public const int FLOOR_SECONDS = 60;

		public static int FloorForElapsedSeconds(double elapsedSeconds)
			=> 1 + (int)(Math.Max(0d, elapsedSeconds) / FLOOR_SECONDS);

		public static float FloorHealthMultiplier(int floor)
			=> 1f + (Math.Max(0, floor - 1) * 0.35f);

		public static float FloorRewardMultiplier(int floor)
			=> 1f + (Math.Max(0, floor - 1) * 0.25f);
	}

	// 랜덤 드래프트 아레나 3회 3지선다 시드 생성 규칙
	public static class DraftArenaRules
	{
		public const int DRAFT_ROUNDS = 3;
		public const int CHOICES_PER_ROUND = 3;

		public static int[] RollThreeDistinctIndices(int seed, int poolSize)
		{
			if (poolSize <= 0)
				return Array.Empty<int>();
			int count = Math.Min(CHOICES_PER_ROUND, poolSize);
			int[] result = new int[count];
			int start = Math.Abs(seed) % poolSize;
			for (int i = 0; i < count; i++)
				result[i] = (start + i) % poolSize;
			return result;
		}
	}

	public enum WeaponMasteryTier
	{
		None = 0,
		Bronze = 1,
		Silver = 2,
		Gold = 3,
		Prism = 4,
	}

	// 무기 누적 클리어 횟수별 마스터리 승급 규칙
	public static class WeaponMasteryTierRules
	{
		public static WeaponMasteryTier TierForClears(int clearCount)
		{
			if (clearCount >= 20) return WeaponMasteryTier.Prism;
			if (clearCount >= 10) return WeaponMasteryTier.Gold;
			if (clearCount >= 5) return WeaponMasteryTier.Silver;
			if (clearCount >= 1) return WeaponMasteryTier.Bronze;
			return WeaponMasteryTier.None;
		}
	}

	// 제약 2개 이상 동시 활성화 시 추가 위험도 보상 시너지 배율
	public static class ConstraintSynergyRules
	{
		public const float BONUS_PER_EXTRA_CONSTRAINT = 0.15f;

		public static float BonusRewardMultiplier(int activeConstraintCount)
		{
			if (activeConstraintCount < 2)
				return 1f;
			return 1f + ((activeConstraintCount - 1) * BONUS_PER_EXTRA_CONSTRAINT);
		}
	}

	// 고스트 런 페이스메이커 기준선 비교 포맷
	public static class GhostRunPaceRules
	{
		public static string FormatPaceDelta(int currentKills, int ghostReferenceKills)
		{
			int delta = currentKills - ghostReferenceKills;
			if (delta > 0)
				return $"페이스 +{delta}";
			if (delta < 0)
				return $"페이스 {delta}";
			return "페이스 동률";
		}
	}

	public readonly struct SuspendedRunSnapshot
	{
		public readonly string DungeonName;
		public readonly int ElapsedSeconds;
		public readonly int Level;
		public readonly int KillCount;
		public readonly int RunNyang;
		public readonly int Seed;

		public SuspendedRunSnapshot(string dungeonName, int elapsedSeconds, int level, int killCount, int runNyang, int seed)
		{
			DungeonName = string.IsNullOrWhiteSpace(dungeonName) ? "던전" : dungeonName.Trim();
			ElapsedSeconds = Math.Max(0, elapsedSeconds);
			Level = Math.Max(1, level);
			KillCount = Math.Max(0, killCount);
			RunNyang = Math.Max(0, runNyang);
			Seed = seed;
		}
	}

	// 런 중간 저장(Suspend & Resume) PlayerPrefs 영구 스냅샷
	public static class RunSuspendStorage
	{
		public const string PREFS_KEY = "WM_SUSPENDED_RUN_V1";

		public static void Save(SuspendedRunSnapshot snapshot, string prefsKey = PREFS_KEY)
		{
			string safeName = snapshot.DungeonName.Replace("|", " ");
			string payload = $"{safeName}|{snapshot.ElapsedSeconds}|{snapshot.Level}|{snapshot.KillCount}|{snapshot.RunNyang}|{snapshot.Seed}";
			PlayerPrefs.SetString(prefsKey, payload);
			PlayerPrefs.Save();
		}

		public static bool TryLoad(out SuspendedRunSnapshot snapshot, string prefsKey = PREFS_KEY)
		{
			snapshot = default;
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			if (string.IsNullOrWhiteSpace(raw))
				return false;
			string[] p = raw.Split('|');
			if (p.Length < 6)
				return false;
			if (int.TryParse(p[1], out int sec) == false) return false;
			if (int.TryParse(p[2], out int lv) == false) return false;
			if (int.TryParse(p[3], out int kills) == false) return false;
			if (int.TryParse(p[4], out int nyang) == false) return false;
			if (int.TryParse(p[5], out int seed) == false) return false;
			snapshot = new SuspendedRunSnapshot(p[0], sec, lv, kills, nyang, seed);
			return true;
		}

		public static void Clear(string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.DeleteKey(prefsKey);
			PlayerPrefs.Save();
		}
	}
}
