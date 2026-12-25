using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	public readonly struct EquipmentDamageSummary
	{
		public readonly int EquipmentId;
		public readonly long TotalDamage;
		public readonly int HitCount;
		public readonly int CritCount;
		public readonly int MaxSingleHit;
		public readonly float ShareRatio;
		public readonly float Dps;

		public EquipmentDamageSummary(int equipmentId, long totalDamage, int hitCount, int critCount, int maxSingleHit, float shareRatio, float dps)
		{
			EquipmentId = equipmentId;
			TotalDamage = totalDamage;
			HitCount = hitCount;
			CritCount = critCount;
			MaxSingleHit = maxSingleHit;
			ShareRatio = shareRatio;
			Dps = dps;
		}
	}

	// 한 판 동안 무기별 누적 피해량, 치명타, 최대 일격을 추적
	public static class DungeonDamageTracker
	{
		private struct Accumulator
		{
			public long TotalDamage;
			public int HitCount;
			public int CritCount;
			public int MaxSingleHit;
		}

		private static readonly Dictionary<int, Accumulator> byEquipment = new();
		private static readonly List<EquipmentDamageSummary> scratch = new();
		private static readonly Comparison<EquipmentDamageSummary> byDamageDesc = (a, b) => b.TotalDamage.CompareTo(a.TotalDamage);

		public static long TotalDamage { get; private set; }
		public static int MaxSingleHit { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void Reset()
		{
			byEquipment.Clear();
			scratch.Clear();
			TotalDamage = 0;
			MaxSingleHit = 0;
		}

		public static void RecordHit(int equipmentId, int damage, bool isCritical)
		{
			if (damage <= 0)
				return;
			TotalDamage += damage;
			if (damage > MaxSingleHit)
				MaxSingleHit = damage;
			byEquipment.TryGetValue(equipmentId, out Accumulator acc);
			acc.TotalDamage += damage;
			acc.HitCount++;
			if (isCritical)
				acc.CritCount++;
			if (damage > acc.MaxSingleHit)
				acc.MaxSingleHit = damage;
			byEquipment[equipmentId] = acc;
		}

		public static EquipmentDamageSummary[] BuildTopSummaries(double playSeconds, int maxCount)
		{
			if (byEquipment.Count == 0 || TotalDamage <= 0 || maxCount <= 0)
				return Array.Empty<EquipmentDamageSummary>();
			double safeSeconds = Math.Max(1.0, playSeconds);
			scratch.Clear();
			foreach (KeyValuePair<int, Accumulator> pair in byEquipment)
			{
				Accumulator acc = pair.Value;
				float share = (float)((double)acc.TotalDamage / TotalDamage);
				float dps = (float)(acc.TotalDamage / safeSeconds);
				scratch.Add(new EquipmentDamageSummary(pair.Key, acc.TotalDamage, acc.HitCount, acc.CritCount, acc.MaxSingleHit, share, dps));
			}
			scratch.Sort(byDamageDesc);
			int count = Math.Min(maxCount, scratch.Count);
			EquipmentDamageSummary[] result = new EquipmentDamageSummary[count];
			for (int i = 0; i < count; i++)
				result[i] = scratch[i];
			return result;
		}
	}

	public struct DungeonRecord
	{
		public TimeSpan PlayTime;
		public int Level;
		public int KillCount;
		public int BossKillCount;
		public int Nyang;
		public bool IsCleared;
		public DungeonDifficulty Difficulty;
		public float DifficultyProgress;
		public int ThreatLevel;
		public long TotalDamage;
		public int MaxSingleHit;
		public DungeonNewRecords NewRecords;
		public EquipmentDamageSummary[] EquipmentDamages;
	}

	public class DungeonRecorder
	{
		public DungeonRecord ResultRecord { get; private set; }
		private DungeonRecord startRecord;

		private readonly DungeonManager dungeonManager;
		private readonly DataManager dataManager;

		public DungeonRecorder(DungeonManager dungeonManager, DataManager dataManager)
		{
			this.dungeonManager = dungeonManager;
			this.dataManager = dataManager;
			DungeonDamageTracker.Reset();
			startRecord = new DungeonRecord();
			SetRecord(ref startRecord);
		}

		private void SetRecord(ref DungeonRecord record)
		{
			DungeonContext dungeonContext = dungeonManager.Context;

			record.PlayTime = dungeonContext.ElapsedTime;
			record.KillCount = dataManager.DungeonStat[DungeonStatType.MONSTER_KILL];
			record.BossKillCount = dataManager.DungeonStat[DungeonStatType.BOSS_KILL];
			record.Nyang = dataManager.GameStat[GameStatType.NYANG];
		}

		public int KillCountSinceStart => dataManager.DungeonStat[DungeonStatType.MONSTER_KILL] - startRecord.KillCount;
		public int NyangSinceStart => dataManager.GameStat[GameStatType.NYANG] - startRecord.Nyang;

		public DungeonRecord CaptureResultRecord(int level, bool isCleared)
		{
			DungeonRecord endRecord = new();
			SetRecord(ref endRecord);
			DungeonContext context = dungeonManager.Context;
			TimeSpan playTime = endRecord.PlayTime - startRecord.PlayTime;

			DungeonRecord result = new()
			{
				PlayTime = playTime,
				Level = level,
				KillCount = endRecord.KillCount - startRecord.KillCount,
				BossKillCount = endRecord.BossKillCount - startRecord.BossKillCount,
				Nyang = endRecord.Nyang - startRecord.Nyang,
				IsCleared = isCleared,
				Difficulty = context.CurDifficulty,
				DifficultyProgress = context.CurDifficulty == DungeonDifficulty.Hard ? 1f : context.DifficultyProgress,
				ThreatLevel = dungeonManager.CurThreat.Level,
				TotalDamage = DungeonDamageTracker.TotalDamage,
				MaxSingleHit = DungeonDamageTracker.MaxSingleHit,
				EquipmentDamages = DungeonDamageTracker.BuildTopSummaries(playTime.TotalSeconds, 3),
			};
			if (dungeonManager.CurDungeon != null)
				result.NewRecords = DungeonRecordRules.FindNewRecords(dungeonManager.CurDungeon.Bests, result);

			ResultRecord = result;
			return result;
		}
	}
}
