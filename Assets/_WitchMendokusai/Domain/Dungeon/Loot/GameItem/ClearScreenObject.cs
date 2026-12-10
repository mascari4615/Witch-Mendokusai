using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace WitchMendokusai
{
	// 화면 청소 바닥 아이템. 위협 범위 안 (ThreatReach: 어깨 시점은 플레이어 둘레 반경, 아니면 화면) 일반 적 처치, 정예와 보스 제외. 임시 이름
	public class ClearScreenObject : GameItemObject
	{
		private static readonly Plane[] viewPlanes = new Plane[6];
		private static readonly List<GameObject> targets = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => targets.Clear();

		protected override void OnEffect()
		{
			CombatSfx.Play(CombatSfxEvent.ClearBlast);
			if (ThreatReach.Prepare(Camera.main, viewPlanes) == false)
				return;

			Vector3 origin = playerProvider.CurrentObject.transform.position;
			targets.Clear();
			targets.AddRange(ObjectBufferManager.GetObjects(ObjectType.Monster));
			foreach (GameObject target in targets)
			{
				if (target == null || target.activeInHierarchy == false || target.TryGetComponent(out MonsterObject monster) == false || monster.UnitData == null)
					continue;
				if (FloorItemRules.ClearsTarget(monster.UnitData.Type == MonsterType.Boss, monster.IsElite) == false)
					continue;
				Bounds bounds = monster.SpriteRenderer != null ? monster.SpriteRenderer.bounds : new Bounds(monster.transform.position, Vector3.one);
				if (ThreatReach.Contains(origin, bounds, viewPlanes, 0f) == false)
					continue;

				monster.ReceiveDamage(new DamageInfo
				{
					type = DamageType.Normal,
					damage = monster.UnitStat[UnitStatType.HP_CUR],
					damageSource = playerProvider.CurrentObject,
					equipmentDataId = DamageInfo.NO_DATA_ID,
					skillDataId = DamageInfo.NO_DATA_ID,
					ignoreInvincible = true,
				});
			}
			targets.Clear();

			if (SurvivalFeel.Instance != null)
				SurvivalFeel.Instance.OnClearPicked(transform.position);
		}
	}
}
