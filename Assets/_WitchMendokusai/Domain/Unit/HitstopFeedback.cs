using DG.Tweening;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// Hit 시 victim 만 잠깐 멈춰 손맛 추가. timescale은 건드리지 않음 — *per-victim* 정지.
	/// - UnitMovement.Pause(duration) — Motor tick skip
	/// - DG Tween (스케일 부풀림 등) 일시 정지/재개
	///
	/// 구독 boilerplate 는 같은 GO 의 <see cref="DamageReaction"/> 디스패처가 소유.
	/// Animator 정지는 캐릭터마다 Animator 위치 다르고 옵션이라 단계 follow-up.
	/// </summary>
	[DisallowMultipleComponent]
	[RequireComponent(typeof(DamageReaction))]
	public class HitstopFeedback : MonoBehaviour, IDamageReaction
	{
		private UnitObject unitObject;
		private UnitMovement unitMovement;
		// 정지 해제 콜백. 피격마다 람다를 새로 만들지 않게 한 번만 만들어 재사용
		private TweenCallback resumeMeshTweensCallback;

		private void Awake()
		{
			unitObject = GetComponent<UnitObject>();
			unitMovement = GetComponent<UnitMovement>();
		}

		public void OnDamaged(DamageInfo damageInfo)
		{
			if (damageInfo.hitstopDuration <= 0f)
				return;
			if (unitObject != null && unitObject.UnitStat[UnitStatType.DEAD] > 0)
				return;

			if (unitMovement != null)
				unitMovement.Pause(damageInfo.hitstopDuration);

			// MeshParent 의 진행 중인 DOTween (UnitHealth.ReceiveDamage 의 스케일 연출 등) 잠시 정지.
			if (unitObject != null && unitObject.MeshParent != null)
			{
				DOTween.Pause(unitObject.MeshParent);
				resumeMeshTweensCallback ??= ResumeMeshTweens;
				DOVirtual.DelayedCall(damageInfo.hitstopDuration, resumeMeshTweensCallback, ignoreTimeScale: false);
			}
		}

		// MeshParent 는 인스펙터에서 정해져 바뀌지 않으므로 호출 때 읽어도 같은 대상
		private void ResumeMeshTweens()
		{
			Transform meshParent = unitObject.MeshParent;
			if (meshParent != null)
				DOTween.Play(meshParent);
		}
	}
}
