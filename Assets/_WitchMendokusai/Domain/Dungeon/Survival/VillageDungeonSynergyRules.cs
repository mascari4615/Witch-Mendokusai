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
	}

	// 연금술 솥 실패 부산물 던전 투척탄 재활용 규칙
	public static class AlchemyScrapBombRules
	{
		public const int MAX_CHARGES = 5;
		public const float SLOW_RADIUS = 4.0f;
		public const float SLOW_SECONDS = 3.5f;

		public static int ChargesFromScraps(int scrapCount)
			=> Math.Min(MAX_CHARGES, Math.Max(0, scrapCount / 2));

		public static int BombDamage(int playerLevel)
			=> 30 + (Math.Max(1, playerLevel) * 8);
	}

	public readonly struct DailyCommissionSpec
	{
		public readonly string Title;
		public readonly int TargetCount;
		public readonly int RewardNyang;

		public DailyCommissionSpec(string title, int targetCount, int rewardNyang)
		{
			Title = title;
			TargetCount = targetCount;
			RewardNyang = rewardNyang;
		}
	}

	// 마을 게시판 날짜 기반 3종 일일 미니 의뢰 규칙
	public static class DailyCommissionRules
	{
		public static DailyCommissionSpec[] BuildForDate(DateTime date)
		{
			int seed = DailyChallengeRules.DailySeed(date);
			int scale = 1 + (Math.Abs(seed) % 3);
			return new[]
			{
				new DailyCommissionSpec("원소 반응 발동", 5 * scale, 40 * scale),
				new DailyCommissionSpec("정예 몬스터 처치", 3 * scale, 50 * scale),
				new DailyCommissionSpec("오버타임 생존(초)", 60 * scale, 60 * scale),
			};
		}
	}

	// 마도서 완성 페이지 수별 영구 테마 화력 보너스 규칙
	public static class MagicBookSynergyRules
	{
		public static int PermanentThemeDamageBonus(int completedPages)
			=> Math.Min(30, Math.Max(0, completedPages) * 3);
	}

	public enum VillagePetSupportRole
	{
		ExpCollector = 0,
		HealOrbDropper = 1,
		NyangFinder = 2,
	}

	// 마을 동반자 펫 던전 출격 지원 규칙
	public static class VillagePetSupportRules
	{
		public const float HEAL_ORB_INTERVAL_SECONDS = 30f;

		public static float ExtraPickupRadius(VillagePetSupportRole role)
			=> role == VillagePetSupportRole.ExpCollector ? 2.5f : 0.75f;

		public static int HealAmount(int playerMaxHp)
			=> Math.Max(5, (int)Math.Round(Math.Max(1, playerMaxHp) * 0.12f));
	}
}
