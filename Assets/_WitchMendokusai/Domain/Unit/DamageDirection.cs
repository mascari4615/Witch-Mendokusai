using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 맞은 쪽이 밀리는 방향. 넉백과 피격 연출이 같은 방향을 쓰도록 한 곳에서 계산
	/// - knockbackDirectionOverride 우선, 없으면 공격자 (UnitObject) 에서 맞은 자리로. 둘 다 없으면 영벡터 (방향 모름)
	/// - 수평만 (y 는 0)
	/// </summary>
	public static class DamageDirection
	{
		public static Vector3 Resolve(DamageInfo damageInfo, Vector3 victimPosition)
		{
			if (damageInfo.knockbackDirectionOverride.HasValue)
			{
				Vector3 directionOverride = damageInfo.knockbackDirectionOverride.Value.ToUnity();
				directionOverride.y = 0f;
				return directionOverride;
			}

			// Domain 안에서만 UnitObject downcast. DomainSDK 의 IDamageSource 는 marker
			if (damageInfo.damageSource is UnitObject sourceUnit == false)
				return Vector3.zero;

			Vector3 fromSourceToVictim = victimPosition - sourceUnit.transform.position;
			fromSourceToVictim.y = 0f;
			return fromSourceToVictim;
		}
	}
}
