using System;
using UnityEngine;

namespace WitchMendokusai
{
	public readonly struct VillagePreRunBuff
	{
		public readonly int DamageBonus;
		public readonly int CriticalChance;
		public readonly int MovementSpeed;
		public readonly float LuckBonus;

		public VillagePreRunBuff(int damageBonus, int criticalChance, int movementSpeed, float luckBonus)
		{
			DamageBonus = damageBonus;
			CriticalChance = criticalChance;
			MovementSpeed = movementSpeed;
			LuckBonus = luckBonus;
		}
	}

	// 낚시 대어 요리 1판 한정 식사 버프 영구 저장 및 소비
	public static class FishingMealBuffStorage
	{
		public const string PREFS_KEY = "WM_FISHING_MEAL_BUFF_V1";

		public static void SaveMealBuff(int damageBonus, int moveSpeed, float luckBonus, string prefsKey = PREFS_KEY)
		{
			string payload = $"{Math.Max(0, damageBonus)}|{Math.Max(0, moveSpeed)}|{Math.Max(0f, luckBonus):0.###}";
			PlayerPrefs.SetString(prefsKey, payload);
			PlayerPrefs.Save();
		}

		public static bool TryConsumeMealBuff(out VillagePreRunBuff buff, string prefsKey = PREFS_KEY)
		{
			buff = default;
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			if (string.IsNullOrWhiteSpace(raw))
				return false;
			PlayerPrefs.DeleteKey(prefsKey);
			PlayerPrefs.Save();

			string[] p = raw.Split('|');
			if (p.Length < 3)
				return false;
			int.TryParse(p[0], out int dmg);
			int.TryParse(p[1], out int spd);
			float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float luck);
			buff = new VillagePreRunBuff(dmg, 0, spd, luck);
			return dmg > 0 || spd > 0 || luck > 0f;
		}
	}

	// 광산 광석 3판 유지 무기 연마 버프 영구 저장 및 차감
	public static class OrePolishBuffStorage
	{
		public const string PREFS_KEY = "WM_ORE_POLISH_BUFF_V1";
		public const int DEFAULT_RUNS = 3;

		public static void ApplyPolish(int damageBonus, int critChance, int runs = DEFAULT_RUNS, string prefsKey = PREFS_KEY)
		{
			string payload = $"{Math.Max(1, runs)}|{Math.Max(0, damageBonus)}|{Math.Max(0, critChance)}";
			PlayerPrefs.SetString(prefsKey, payload);
			PlayerPrefs.Save();
		}

		public static bool TryConsumeOneRun(out VillagePreRunBuff buff, string prefsKey = PREFS_KEY)
		{
			buff = default;
			string raw = PlayerPrefs.GetString(prefsKey, string.Empty);
			if (string.IsNullOrWhiteSpace(raw))
				return false;
			string[] p = raw.Split('|');
			if (p.Length < 3 || int.TryParse(p[0], out int remaining) == false || remaining <= 0)
			{
				PlayerPrefs.DeleteKey(prefsKey);
				PlayerPrefs.Save();
				return false;
			}
			int.TryParse(p[1], out int dmg);
			int.TryParse(p[2], out int crit);
			remaining--;
			if (remaining > 0)
				PlayerPrefs.SetString(prefsKey, $"{remaining}|{dmg}|{crit}");
			else
				PlayerPrefs.DeleteKey(prefsKey);
			PlayerPrefs.Save();
			buff = new VillagePreRunBuff(dmg, crit, 0, 0f);
			return dmg > 0 || crit > 0;
		}

		// 던전 입장 UI 표시용: 소비하지 않고 준비된 식사/연마 버프 요약 반환
		public static string PeekPreRunBuffSummary(string mealKey = FishingMealBuffStorage.PREFS_KEY, string polishKey = PREFS_KEY)
		{
			System.Collections.Generic.List<string> parts = new(2);
			if (string.IsNullOrWhiteSpace(PlayerPrefs.GetString(mealKey, string.Empty)) == false)
				parts.Add("식사 버프 준비됨");
			string polishRaw = PlayerPrefs.GetString(polishKey, string.Empty);
			if (string.IsNullOrWhiteSpace(polishRaw) == false)
			{
				string[] p = polishRaw.Split('|');
				if (p.Length >= 1 && int.TryParse(p[0], out int rem) && rem > 0)
					parts.Add($"연마 {rem}회 남음");
			}
			return string.Join(" / ", parts);
		}
	}
}
