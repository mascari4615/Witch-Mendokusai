using System;
using UnityEngine;

namespace WitchMendokusai
{
	// SpawnBoss 효과를 돌리는 쪽 (MonsterSpawner). 보스는 기존 몬스터 생성 경로, 상자는 GameLogic.SpawnChest
	public interface IMapObjectBossHost
	{
		// 보스 하나를 놓고, 그 개체가 쓰러지면 쓰러진 자리로 onKilled 를 한 번
		void SpawnBoss(Monster boss, Vector3 position, Action<Vector3> onKilled);

		void SpawnChest(Vector3 position);
	}

	// 텔레포터 사건. 머무름 완료에 보스 하나, 그 보스를 잡으면 상자 Count 개
	// 엔진 없는 흐름이라 시험이 가짜 host 로 확인 (MapObjectTeleporterTest)
	public static class MapObjectBossEffect
	{
		public static void Apply(MapObjectEffect effect, Vector3 position, IMapObjectBossHost host)
		{
			if (effect.Type != MapObjectEffectType.SpawnBoss)
				throw new InvalidOperationException($"보스 효과가 아님: {effect.Type}");
			if (effect.Monster == null)
				throw new InvalidOperationException($"보스 효과에 {nameof(MapObjectEffect.Monster)} 없음. MapObjectData.Validate 를 지나면 생기면 안 됨");
			int chestCount = effect.Count;
			host.SpawnBoss(effect.Monster, position, killedPosition =>
			{
				for (int i = 0; i < chestCount; i++)
					host.SpawnChest(killedPosition);
			});
		}
	}
}
