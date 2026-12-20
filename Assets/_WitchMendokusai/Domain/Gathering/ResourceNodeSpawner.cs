using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	public class ResourceNodeSpawner : MonoBehaviour
	{
		private class WaveInstance
		{
			public ResourceNodeWave Data;
			public readonly List<ResourceNodeWatch> Nodes = new();
		}

		[field: Header("_" + nameof(ResourceNodeSpawner))]
		[SerializeField] private Vector2 spawnDistanceRange = new(5f, 12f);
		[Tooltip("놓은 자리보다 이만큼 아래로 떨어진 노드는 거두고 다시 놓음 (m)")]
		[SerializeField, Min(1f)] private float fallRecoverDepth = 30f;

		private readonly List<WaveInstance> waves = new();

		private PlayerProvider playerProvider;
		private ObjectPoolManager objectPoolManager;

		[Inject]
		public void Construct(PlayerProvider playerProvider, ObjectPoolManager objectPoolManager)
		{
			this.playerProvider = playerProvider;
			this.objectPoolManager = objectPoolManager;
		}

		public void InitWaves(Dungeon dungeon)
		{
			StopWave();

			Debug.Log($"[ResourceNodeSpawner] InitWaves: {dungeon.ResourceNodeWaves?.Count ?? 0} waves in {dungeon.Name}");

			foreach (ResourceNodeWave wave in dungeon.ResourceNodeWaves)
			{
				WaveInstance waveInstance = new() { Data = wave };
				waves.Add(waveInstance);

				int nodeTypeCount = wave.ResourceNodes?.Length ?? 0;
				Debug.Log($"[ResourceNodeSpawner] Wave: MaxNodeCount={wave.MaxNodeCount}, NodeTypes={nodeTypeCount}");

				for (int i = 0; i < wave.MaxNodeCount; i++)
					SpawnNode(waveInstance);
			}
		}

		private void SpawnNode(WaveInstance waveInstance)
		{
			if (waveInstance.Data.ResourceNodes == null || waveInstance.Data.ResourceNodes.Length == 0)
			{
				throw new System.InvalidOperationException("[ResourceNodeSpawner] ResourceNodes is not configured.");
			}

			ResourceNode data = waveInstance.Data.ResourceNodes[Random.Range(0, waveInstance.Data.ResourceNodes.Length)];

			if (data == null)
			{
				throw new System.InvalidOperationException("[ResourceNodeSpawner] ResourceNode entry is null.");
			}

			if (data.Prefab == null)
			{
				throw new System.InvalidOperationException($"[ResourceNodeSpawner] {data.Name}.Prefab is null.");
			}

			Vector3 spawnPos = GetSpawnPosition();

			GameObject nodeObject = objectPoolManager.Spawn(data.Prefab);
			if (nodeObject == null)
			{
				Debug.LogWarning($"[ResourceNodeSpawner] ObjectPoolManager returned null for prefab {data.Prefab.name}");
				return;
			}

			ResourceNodeObject nodeComponent = nodeObject.GetComponent<ResourceNodeObject>();
			if (nodeComponent == null)
			{
				Debug.LogWarning($"[ResourceNodeSpawner] {data.Prefab.name} has no ResourceNodeObject component");
				return;
			}

			nodeObject.transform.position = spawnPos;
			nodeComponent.Init(data);
			nodeObject.SetActive(true);

			Debug.Log($"[ResourceNodeSpawner] Spawned {data.Name} at {spawnPos} using {data.Prefab.name}");

			waveInstance.Nodes.Add(new ResourceNodeWatch(nodeComponent.Health, watch => OnNodeGone(waveInstance, watch)));
		}

		// 지면은 플레이어 둘레만 깔림. 두고 떠난 노드는 바닥이 걷히면 끝없이 떨어지므로 거두어 자리를 비움
		private void Update()
		{
			foreach (WaveInstance waveInstance in waves)
			{
				for (int i = waveInstance.Nodes.Count - 1; i >= 0; i--)
				{
					ResourceNodeWatch watch = waveInstance.Nodes[i];
					if (watch.HasFallen(fallRecoverDepth) == false)
						continue;
					watch.Release();
					watch.Node.SetActive(false);
					OnNodeGone(waveInstance, watch);
				}
			}
		}

		private void OnNodeGone(WaveInstance waveInstance, ResourceNodeWatch watch)
		{
			waveInstance.Nodes.Remove(watch);

			if (waveInstance.Data.RespawnDelay > 0)
				StartCoroutine(RespawnAfterDelay(waveInstance));
		}

		private IEnumerator RespawnAfterDelay(WaveInstance waveInstance)
		{
			yield return WaitCache.Get(waveInstance.Data.RespawnDelay);

			if (waveInstance.Nodes.Count < waveInstance.Data.MaxNodeCount)
				SpawnNode(waveInstance);
		}

		private Vector3 GetSpawnPosition()
		{
			Vector3 playerPos = playerProvider.Current.transform.position;
			Vector2 randomCircle = Random.insideUnitCircle.normalized;
			float randomDist = Random.Range(spawnDistanceRange.x, spawnDistanceRange.y);
			Vector3 candidate = playerPos + new Vector3(randomCircle.x, 0, randomCircle.y) * randomDist;
			// 높이는 플레이어 몸이 아니라 같은 층의 바닥 (점프 중 공중에 생기던 것). 설 곳이 없으면 그 자리 그대로
			return SpawnSites.TryNearBody(candidate, playerPos, out SpawnSite site) ? site.Position : candidate;
		}

		public void StopWave()
		{
			StopAllCoroutines();
			foreach (WaveInstance waveInstance in waves)
				foreach (ResourceNodeWatch watch in waveInstance.Nodes)
					watch.Release();
			waves.Clear();
		}
	}
}
