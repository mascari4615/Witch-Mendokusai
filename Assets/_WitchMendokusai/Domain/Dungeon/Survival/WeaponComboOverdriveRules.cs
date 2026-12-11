using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 무기별 적중 누적 초월기 게이지 추적 및 폭발 피해 산출
	public static class WeaponComboOverdriveRules
	{
		public const int DEFAULT_HITS_REQUIRED = 30;
		public const float OVERDRIVE_DAMAGE_MULTIPLIER = 3.0f;
		public const float OVERDRIVE_RADIUS = 4.0f;

		private static readonly Dictionary<int, int> hitCounts = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void Reset() => hitCounts.Clear();

		public static bool RegisterHit(int equipmentId, int hitsRequired = DEFAULT_HITS_REQUIRED)
		{
			if (hitsRequired <= 0)
				return false;
			hitCounts.TryGetValue(equipmentId, out int current);
			current++;
			if (current >= hitsRequired)
			{
				hitCounts[equipmentId] = 0;
				return true;
			}
			hitCounts[equipmentId] = current;
			return false;
		}

		public static float ProgressOf(int equipmentId, int hitsRequired = DEFAULT_HITS_REQUIRED)
		{
			if (hitsRequired <= 0)
				return 0f;
			hitCounts.TryGetValue(equipmentId, out int current);
			return Math.Min(1f, (float)current / hitsRequired);
		}

		public static int ComputeOverdriveDamage(int baseHitDamage)
			=> Math.Max(1, (int)Math.Round(Math.Max(1, baseHitDamage) * OVERDRIVE_DAMAGE_MULTIPLIER));
	}
}
