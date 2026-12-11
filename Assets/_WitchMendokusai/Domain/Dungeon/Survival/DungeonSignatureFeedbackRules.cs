using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 보스 등장 컷인 이름표 포맷
	public readonly struct BossIntroBannerSpec
	{
		public readonly string Name;
		public readonly string Title;
		public readonly UnitStatusType Weakness;
		public readonly float DisplaySeconds;

		public BossIntroBannerSpec(string name, string title, UnitStatusType weakness, float displaySeconds = 1.2f)
		{
			Name = string.IsNullOrWhiteSpace(name) ? "보스" : name.Trim();
			Title = string.IsNullOrWhiteSpace(title) ? "던전의 지배자" : title.Trim();
			Weakness = weakness;
			DisplaySeconds = Math.Max(0.4f, displaySeconds);
		}
	}

	// 전투 상황별 동적 BGM 레이어 강도(0~3) 판정 규칙
	public static class DynamicMusicLayerRules
	{
		public static int TargetIntensityLayer(bool isBossPhaseTwo, bool isFeverActive, float playerHpRatio)
		{
			if (isBossPhaseTwo)
				return 3;
			if (isFeverActive || playerHpRatio <= 0.25f)
				return 2;
			if (playerHpRatio <= 0.55f)
				return 1;
			return 0;
		}
	}

	// 100/300/500/1000 킬 마일스톤 콜아웃 및 냥 보너스 규칙
	public static class KillMilestoneRules
	{
		private static readonly int[] Thresholds = { 100, 300, 500, 1000 };
		private static readonly int[] NyangRewards = { 20, 45, 75, 150 };

		public static bool TryCrossMilestone(int previousKills, int currentKills, out int milestone, out int bonusNyang)
		{
			for (int i = 0; i < Thresholds.Length; i++)
			{
				int target = Thresholds[i];
				if (previousKills < target && currentKills >= target)
				{
					milestone = target;
					bonusNyang = NyangRewards[i];
					return true;
				}
			}
			milestone = 0;
			bonusNyang = 0;
			return false;
		}
	}

	// 전장 잔해/마력 흔적 데칼 링 버퍼 수명 관리
	public sealed class BattlefieldDecalRing
	{
		public const int MAX_DECALS = 24;
		public const float DEFAULT_LIFETIME_SECONDS = 3.0f;

		private readonly Queue<float> expireTimes = new(MAX_DECALS);

		public int ActiveCount => expireTimes.Count;

		public void Push(float nowSeconds, float lifetimeSeconds = DEFAULT_LIFETIME_SECONDS)
		{
			Prune(nowSeconds);
			if (expireTimes.Count >= MAX_DECALS)
				expireTimes.Dequeue();
			expireTimes.Enqueue(nowSeconds + Math.Max(0.1f, lifetimeSeconds));
		}

		public void Prune(float nowSeconds)
		{
			while (expireTimes.Count > 0 && expireTimes.Peek() <= nowSeconds)
				expireTimes.Dequeue();
		}
	}

	// 보스 처치 클리어 하이라이트 메타 생성
	public readonly struct ClearHighlightMeta
	{
		public readonly string DungeonName;
		public readonly int PlaySeconds;
		public readonly int MaxSingleHit;
		public readonly int TopEquipmentId;

		public ClearHighlightMeta(string dungeonName, int playSeconds, int maxSingleHit, int topEquipmentId)
		{
			DungeonName = string.IsNullOrWhiteSpace(dungeonName) ? "던전" : dungeonName.Trim();
			PlaySeconds = Math.Max(0, playSeconds);
			MaxSingleHit = Math.Max(0, maxSingleHit);
			TopEquipmentId = topEquipmentId;
		}

		public static ClearHighlightMeta FromRecord(string dungeonName, DungeonRecord record)
		{
			int topEq = record.EquipmentDamages != null && record.EquipmentDamages.Length > 0
				? record.EquipmentDamages[0].EquipmentId
				: DamageInfo.NO_DATA_ID;
			return new ClearHighlightMeta(dungeonName, (int)record.PlayTime.TotalSeconds, record.MaxSingleHit, topEq);
		}
	}

	// 고속 연사 빌드 히트 넘버 0.3초 누적 합산 옵션 및 버퍼
	public static class DamageNumberAggregationSettings
	{
		public const string PREFS_KEY = "WM_AGGREGATE_DAMAGE_NUMBERS_V1";
		public const float WINDOW_SECONDS = 0.30f;

		public static bool IsEnabled(string prefsKey = PREFS_KEY)
			=> PlayerPrefs.GetInt(prefsKey, 0) == 1;

		public static void SetEnabled(bool enabled, string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.SetInt(prefsKey, enabled ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	public sealed class DamageNumberAggregator
	{
		private struct Bucket
		{
			public int AccumulatedDamage;
			public float FlushAt;
		}

		private readonly Dictionary<int, Bucket> buckets = new();

		public void Add(int targetId, int damage, float nowSeconds)
		{
			if (damage <= 0)
				return;
			if (buckets.TryGetValue(targetId, out Bucket b))
			{
				b.AccumulatedDamage += damage;
				buckets[targetId] = b;
			}
			else
			{
				buckets[targetId] = new Bucket
				{
					AccumulatedDamage = damage,
					FlushAt = nowSeconds + DamageNumberAggregationSettings.WINDOW_SECONDS,
				};
			}
		}

		public int FlushReady(float nowSeconds, List<KeyValuePair<int, int>> output)
		{
			output.Clear();
			List<int> toRemove = null;
			foreach (KeyValuePair<int, Bucket> pair in buckets)
			{
				if (pair.Value.FlushAt <= nowSeconds)
				{
					output.Add(new KeyValuePair<int, int>(pair.Key, pair.Value.AccumulatedDamage));
					toRemove ??= new List<int>();
					toRemove.Add(pair.Key);
				}
			}
			if (toRemove != null)
			{
				for (int i = 0; i < toRemove.Count; i++)
					buckets.Remove(toRemove[i]);
			}
			return output.Count;
		}
	}
}
