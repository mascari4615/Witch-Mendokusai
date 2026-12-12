using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 무기별 적중 누적 초월기 게이지 추적 및 폭발 피해 산출
	public static class WeaponComboOverdriveRules
	{
		public const int DEFAULT_HITS_REQUIRED = 45;
		public const float OVERDRIVE_DAMAGE_MULTIPLIER = 1.75f;
		public const float OVERDRIVE_RADIUS = 3.2f;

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
		{
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			float mult = cfg != null ? cfg.OverdriveDamageMultiplier : OVERDRIVE_DAMAGE_MULTIPLIER;
			return Math.Max(1, (int)Math.Round(Math.Max(1, baseHitDamage) * mult));
		}

		// 적중 누적 도달 시 반경 내 적에게 초월 폭발 피해와 효과음, 럼블 발동
		public static bool TryTriggerExplosion(Vector3 origin, DamageInfo hitInfo)
		{
			if (hitInfo.equipmentDataId == DamageInfo.NO_DATA_ID || hitInfo.damage <= 0)
				return false;
			SurvivalExpansionConfig cfg = SurvivalExpansionConfig.Current;
			int hitsRequired = cfg != null ? cfg.OverdriveHitsRequired : DEFAULT_HITS_REQUIRED;
			if (RegisterHit(hitInfo.equipmentDataId, hitsRequired) == false)
				return false;

			int burstDamage = ComputeOverdriveDamage(hitInfo.damage);
			float radius = cfg != null ? cfg.OverdriveRadius : OVERDRIVE_RADIUS;
			float radiusSqr = radius * radius;
			List<GameObject> monsters = ObjectBufferManager.GetObjects(ObjectType.Monster);
			for (int i = 0; i < monsters.Count; i++)
			{
				GameObject go = monsters[i];
				if (go == null || go.activeInHierarchy == false)
					continue;
				Vector3 delta = go.transform.position - origin;
				if (Mathf.Abs(delta.x) > radius || Mathf.Abs(delta.z) > radius)
					continue;
				delta.y = 0f;
				if (delta.sqrMagnitude > radiusSqr || go.TryGetComponent(out MonsterObject monster) == false || monster.IsAlive == false)
					continue;
				monster.ReceiveDamage(new DamageInfo
				{
					type = DamageType.Critical,
					damage = burstDamage,
					damageSource = hitInfo.damageSource,
					equipmentDataId = DamageInfo.NO_DATA_ID,
					skillDataId = DamageInfo.NO_DATA_ID,
				});
			}
			if (SurvivalFeel.Instance == null || SurvivalFeel.Instance.TakeSound("overdrive"))
			{
				CombatSfx.Play(CombatSfxEvent.ClearBlast, origin);
				if (SurvivalFeel.Instance != null && ResourceManager.Instance != null && ResourceManager.Instance.SurvivalFeel != null)
					SurvivalFeel.Instance.OnCustomMoment(ResourceManager.Instance.SurvivalFeel.EliteKill, origin);
				CombatPopupTextSettings.TryShow("초월 폭발!", origin + Vector3.up * 1.6f, CombatPopupImportance.Key);
			}
			GamepadRumbleProfile.Play(RumblePreset.Crit);
			return true;
		}

		public static void PlayFeverBurstFeedback(Vector3 origin)
		{
			CombatSfx.Play(CombatSfxEvent.ClearBlast, origin);
			GamepadRumbleProfile.Play(RumblePreset.Fever);
		}
	}
}
