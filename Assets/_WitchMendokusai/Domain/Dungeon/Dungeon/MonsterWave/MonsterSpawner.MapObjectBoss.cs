using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 텔레포터 보스 (SpawnBoss 효과). 생성은 기존 SpawnMonsterAt (물결 보스와 같은 길, 정예 아님), 상자는 GameLogic.SpawnChest
	// 쓰러짐은 그 개체의 UnitHealth.OnDied 로 앎. 판이 끝나면 구독을 풀어 풀에서 다시 쓰는 몸에 남지 않게
	public partial class MonsterSpawner : IMapObjectBossHost
	{
		private sealed class MapObjectBossWatch
		{
			public MonsterObject Boss;
			public Action OnDied;
		}

		private readonly List<MapObjectBossWatch> mapObjectBossWatches = new();

		void IMapObjectBossHost.SpawnBoss(Monster boss, Vector3 position, Action<Vector3> onKilled)
		{
			MapObjectSettings settings = MapObjectSettings.Load();
			if (TryMapObjectGround(EliteSpawnPosition(position), settings, out Vector3 ground) == false)
				throw new InvalidOperationException("보스 자리 지면 없음. BlockedReason 검사 뒤라 생기면 안 됨");
			int generation = mapObjectGeneration;
			StartCoroutine(SpawnMonsterAt(boss, ground, null, false, positionIsGrounded: true, onSpawned: spawned => WatchMapObjectBoss(spawned, generation, onKilled)));
			Debug.Log($"[MapObject] 보스 {boss.name} 소환");
		}

		void IMapObjectBossHost.SpawnChest(Vector3 position) => gameLogic.SpawnChest(position);

		private void WatchMapObjectBoss(MonsterObject boss, int generation, Action<Vector3> onKilled)
		{
			// 나오기 전에 판이 끝났으면 보상 없음
			if (generation != mapObjectGeneration)
				return;
			MapObjectBossWatch watch = new() { Boss = boss };
			watch.OnDied = () =>
			{
				UnwatchMapObjectBoss(watch);
				Debug.Log($"[MapObject] 보스 {boss.UnitData.name} 처치, 보상");
				onKilled(boss.transform.position);
			};
			boss.Health.OnDied += watch.OnDied;
			mapObjectBossWatches.Add(watch);
		}

		private void UnwatchMapObjectBoss(MapObjectBossWatch watch)
		{
			if (watch.Boss != null)
				watch.Boss.Health.OnDied -= watch.OnDied;
			mapObjectBossWatches.Remove(watch);
		}

		private void StopMapObjectBossWatches()
		{
			for (int i = mapObjectBossWatches.Count - 1; i >= 0; i--)
				UnwatchMapObjectBoss(mapObjectBossWatches[i]);
		}
	}
}
