using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 적 정지 바닥 아이템. 주운 순간 위협 범위 안 (ThreatReach: 어깨 시점은 플레이어 둘레 반경, 아니면 화면) 몬스터 각각에 얼음 상태이상. 나중에 생긴 몬스터는 영향 없음
	public class FreezeObject : GameItemObject
	{
		private static readonly Plane[] viewPlanes = new Plane[6];
		private static readonly List<GameObject> targets = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => targets.Clear();

		protected override void OnEffect()
		{
			CombatSfx.Play(CombatSfxEvent.Freeze);
			FreezeVisibleMonsters(Camera.main, resourceManager.SurvivalRunRules.FreezeSeconds);
			if (SurvivalFeel.Instance != null)
				SurvivalFeel.Instance.OnFreezePicked(transform.position);
		}

		private void FreezeVisibleMonsters(Camera camera, float seconds)
		{
			if (ThreatReach.Prepare(camera, viewPlanes) == false)
				throw new System.InvalidOperationException("메인 카메라 없음");
			Vector3 origin = playerProvider.CurrentObject.transform.position;
			targets.Clear();
			targets.AddRange(ObjectBufferManager.GetObjects(ObjectType.Monster));
			foreach (GameObject target in targets)
			{
				if (target == null || target.activeInHierarchy == false || target.TryGetComponent(out MonsterObject monster) == false)
					continue;
				if (monster.IsAlive == false)
					continue;
				Bounds bounds = monster.SpriteRenderer != null ? monster.SpriteRenderer.bounds : new Bounds(monster.transform.position, Vector3.one);
				if (ThreatReach.Contains(origin, bounds, viewPlanes, 0f) == false)
					continue;
				UnitStatus.Apply(monster, UnitStatusType.Freeze, playerProvider.CurrentObject, seconds);
			}
			targets.Clear();
		}
	}
}
