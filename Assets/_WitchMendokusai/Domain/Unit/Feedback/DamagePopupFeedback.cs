using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	[RequireComponent(typeof(DamageReaction))]
	public class DamagePopupFeedback : MonoBehaviour, IDamageReaction, IDeathReaction
	{
		private UIManager uiManager;
		private UnitHealth health;

		private void Awake() => health = GetComponent<UnitHealth>();

		[Inject]
		public void Construct(UIManager uiManager)
		{
			this.uiManager = uiManager;
		}

		// 죽인 타격은 몸이 먼저 꺼지며 피격 구독이 풀려 OnDamaged 가 안 옴. 그 숫자는 OnDeath 가 맡고, 몸이 안 꺼지는 유닛은 여기서 걸러 두 번 안 띄움
		public void OnDamaged(DamageInfo damageInfo)
		{
			if (health.IsAlive)
				Pop(damageInfo);
		}

		public void OnDeath() => Pop(health.LastDamage);

		private void Pop(DamageInfo damageInfo)
		{
			if (CombatEffectSettings.DamageNumbers == false)
				return;
			uiManager?.PopDamage(damageInfo, transform.position + Vector3.forward * 1, UnityEngine.EntityId.ToULong(gameObject.GetEntityId()));
		}
	}
}
