using UnityEngine;

namespace WitchMendokusai
{
	[RequireComponent(typeof(DamageReaction))]
	public class DamageAudioFeedback : MonoBehaviour, IDamageReaction, IDeathReaction
	{
		// 동시 발음 상한과 간격은 CombatSfxTable 의 사건 칸. 적 종류별 소리는 이 사건만 바꾸면 됨
		[SerializeField] private CombatSfxEvent hitSfx = CombatSfxEvent.MonsterHit;
		[SerializeField] private CombatSfxEvent dieSfx = CombatSfxEvent.MonsterDie;
		[SerializeField, Tooltip("치명타일 때 피격음 위에 겹쳐 낼 소리")] private CombatSfxEvent criticalSfx = CombatSfxEvent.CriticalHit;
		[SerializeField, Range(0f, 1f), Tooltip("치명타 때 기본 피격음 음량 배율. 치명타 음이 겹쳐 뭉개지지 않게 낮춤")] private float criticalBaseHitVolumeScale = 0.65f;

		private MonsterLifeFx cachedLifeFx;
		private bool lifeFxChecked;

		public void OnDamaged(DamageInfo damageInfo)
		{
			if (damageInfo.type == DamageType.Critical)
			{
				float baseVolume = ComputeBaseHitVolume(damageInfo.type, criticalBaseHitVolumeScale);
				if (baseVolume > 0f)
					CombatSfx.Play(hitSfx, transform.position, CombatSfx.DEFAULT_PITCH, baseVolume);
				CombatSfx.Play(criticalSfx, transform.position);
				return;
			}
			CombatSfx.Play(hitSfx, transform.position);
		}

		// 치명타 때 기본 피격음 음량 배율
		public static float ComputeBaseHitVolume(DamageType damageType, float criticalBaseHitVolumeScale)
			=> damageType == DamageType.Critical ? Mathf.Clamp01(criticalBaseHitVolumeScale) : CombatSfx.DEFAULT_VOLUME;

		public void OnDeath()
		{
			// 등장과 사망 연출이 있는 몬스터는 MonsterLifeFx 가 짧은 공용 사망음 (CombatSfx MonsterPop) 을 냄. 둘이 겹치지 않게 이쪽은 양보
			if (lifeFxChecked == false)
			{
				lifeFxChecked = true;
				TryGetComponent(out cachedLifeFx);
			}
			if (cachedLifeFx != null && cachedLifeFx.PlaysDeathSfx)
				return;
			CombatSfx.Play(dieSfx, transform.position);
		}
	}
}
