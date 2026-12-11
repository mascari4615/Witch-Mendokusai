using System;

namespace WitchMendokusai
{
	// 보스 예고 창 직전 패링/가드 브레이크 반격 판정 규칙
	public static class GuardBreakRules
	{
		public const float PARRY_WINDOW_SECONDS = 0.25f;
		public const float COUNTER_DAMAGE_MULTIPLIER = 1.75f;
		public const float GROGGY_STUN_SECONDS = 2.5f;

		public static bool IsParrySuccess(float telegraphRemainingSeconds)
			=> telegraphRemainingSeconds > 0f && telegraphRemainingSeconds <= PARRY_WINDOW_SECONDS;

		public static int CounterDamage(int baseDamage)
			=> Math.Max(1, (int)Math.Round(Math.Max(1, baseDamage) * COUNTER_DAMAGE_MULTIPLIER));
	}

	public enum HazardGimmickType
	{
		ExplosiveBarrel = 0,
		IcePillar = 1,
		ArcaneMine = 2,
	}

	// 폭발 배럴, 얼음 기둥, 마력 지뢰 연쇄 폭발 규칙
	public static class HazardBarrelRules
	{
		public const int MAX_CHAIN_DEPTH = 4;

		public static float RadiusOf(HazardGimmickType type) => type switch
		{
			HazardGimmickType.ExplosiveBarrel => 4.5f,
			HazardGimmickType.IcePillar => 4.0f,
			_ => 3.5f,
		};

		public static UnitStatusType StatusOf(HazardGimmickType type) => type switch
		{
			HazardGimmickType.ExplosiveBarrel => UnitStatusType.Burn,
			HazardGimmickType.IcePillar => UnitStatusType.Freeze,
			_ => UnitStatusType.Shock,
		};

		public static int ChainDamage(int baseDamage, int chainDepth)
		{
			int clamped = Math.Max(0, Math.Min(MAX_CHAIN_DEPTH, chainDepth));
			float mult = 1f + (clamped * 0.25f);
			return Math.Max(1, (int)Math.Round(Math.Max(1, baseDamage) * mult));
		}
	}

	public enum SuddenMissionType
	{
		NoHitSurvival = 0,
		RapidKillQuota = 1,
		HoldZone = 2,
	}

	public struct SuddenMissionState
	{
		public SuddenMissionType Type;
		public float RemainingSeconds;
		public int TargetCount;
		public int CurrentCount;
		public bool Failed;
		public bool Completed;

		public static SuddenMissionState Create(SuddenMissionType type, float durationSeconds, int targetCount)
		{
			return new SuddenMissionState
			{
				Type = type,
				RemainingSeconds = Math.Max(1f, durationSeconds),
				TargetCount = Math.Max(1, targetCount),
				CurrentCount = 0,
				Failed = false,
				Completed = false,
			};
		}

		public void OnPlayerHit()
		{
			if (Completed || Failed)
				return;
			if (Type == SuddenMissionType.NoHitSurvival)
				Failed = true;
		}

		public void OnProgress(int amount)
		{
			if (Completed || Failed || amount <= 0)
				return;
			CurrentCount += amount;
			if (Type != SuddenMissionType.NoHitSurvival && CurrentCount >= TargetCount)
				Completed = true;
		}

		public void Tick(float deltaSeconds)
		{
			if (Completed || Failed)
				return;
			RemainingSeconds = Math.Max(0f, RemainingSeconds - Math.Max(0f, deltaSeconds));
			if (RemainingSeconds <= 0f)
			{
				if (Type == SuddenMissionType.NoHitSurvival)
					Completed = true;
				else
					Failed = CurrentCount < TargetCount;
			}
		}
	}

	public enum DungeonWeatherEventType
	{
		Clear = 0,
		Blackout = 1,
		GaleWind = 2,
		ArcaneStorm = 3,
	}

	public readonly struct DungeonWeatherEventSpec
	{
		public readonly DungeonWeatherEventType Type;
		public readonly string Name;
		public readonly float DurationSeconds;
		public readonly int CritBonusPercent;
		public readonly int MoveSpeedBonusPercent;
		public readonly int AttackSpeedBonusPercent;

		public DungeonWeatherEventSpec(DungeonWeatherEventType type, string name, float durationSeconds, int critBonusPercent, int moveSpeedBonusPercent, int attackSpeedBonusPercent)
		{
			Type = type;
			Name = name;
			DurationSeconds = durationSeconds;
			CritBonusPercent = critBonusPercent;
			MoveSpeedBonusPercent = moveSpeedBonusPercent;
			AttackSpeedBonusPercent = attackSpeedBonusPercent;
		}
	}

	// 던전 환경 이벤트(암전, 강풍, 마력 폭풍) 변주 규칙
	public static class WeatherEventRules
	{
		public static DungeonWeatherEventSpec SpecOf(DungeonWeatherEventType type)
		{
			return type switch
			{
				DungeonWeatherEventType.Blackout => new DungeonWeatherEventSpec(type, "암전", 30f, 35, 0, 0),
				DungeonWeatherEventType.GaleWind => new DungeonWeatherEventSpec(type, "강풍", 30f, 0, 20, 10),
				DungeonWeatherEventType.ArcaneStorm => new DungeonWeatherEventSpec(type, "마력 폭풍", 30f, 15, 0, 25),
				_ => new DungeonWeatherEventSpec(DungeonWeatherEventType.Clear, "맑음", 0f, 0, 0, 0),
			};
		}
	}
}
