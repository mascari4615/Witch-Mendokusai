using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace WitchMendokusai
{
	[DisallowMultipleComponent]
	public sealed class LayeredDungeonTerrain : MonoBehaviour
	{
		[SerializeField] private Transform geometry;
		[SerializeField] private Vector3[] fallbackSpawnPoints = Array.Empty<Vector3>();
		[SerializeField, Min(0f)] private float fallbackPlayerDistance = 4f;
		[SerializeField, Min(0f)] private float bodyTargetHeight = 0.55f;
		[SerializeField, Min(0f)] private float lootFloorTolerance = 1.25f;
		[SerializeField] private bool allowSprint = true;
		[SerializeField, Min(0.01f)] private float spawnSampleRadius = 0.5f;
		[SerializeField, Min(0.01f)] private float startSampleRadius = 1.25f;
		[SerializeField, Min(0.01f)] private float targetSampleRadius = 3f;
		[SerializeField, Min(0.01f)] private float repathSeconds = 0.3f;
		[SerializeField, Min(0.01f)] private float cornerReachDistance = 0.16f;
		[Header("Chase (닿지 않는 플레이어)")]
		[SerializeField, Min(0.01f), Tooltip("플레이어 자리 근처에 이동 영역이 없을 때 (공중, 높은 단) 가장 가까운 이동 영역을 찾는 반경")] private float detourSampleRadius = 12f;
		[SerializeField, Min(0f), Tooltip("플레이어에게 닿는 길이 없을 때 수평으로 계속 다가가는 시간 (인내심). 넘기면 잠시 기다림")] private float chasePatienceSeconds = 1.5f;
		[SerializeField, Min(0f), Tooltip("인내심이 다한 뒤 서서 기다리는 시간. 지나면 다시 다가가며 재시도")] private float chaseWaitSeconds = 1f;

		private readonly HashSet<Collider> solids = new();
		private RaycastHit[] rayHits = new RaycastHit[16];
		private NavMeshData navData;
		private NavMeshPath spawnPath;
		private Vector3 entryPosition;
		private NavMeshDataInstance navInstance;

		public static LayeredDungeonTerrain Active { get; private set; }
		internal float RepathSeconds => repathSeconds;
		internal float ChasePatienceSeconds => chasePatienceSeconds;
		internal float ChaseWaitSeconds => chaseWaitSeconds;
		internal float CornerReachSquared => cornerReachDistance * cornerReachDistance;
		internal float LootFloorTolerance => lootFloorTolerance;
		internal bool AllowSprint => allowSprint;

		public static Vector3 BodyTarget(Vector3 feet) =>
			Active == null ? feet : feet + Vector3.up * Active.bodyTargetHeight;

		internal void Activate(Vector3 entry)
		{
			if (Active == this)
				return;
			Active = this;
			entryPosition = entry;
			spawnPath ??= new NavMeshPath();
			Physics.SyncTransforms();
			List<NavMeshBuildSource> sources = new();
			NavMeshBuilder.CollectSources(geometry, Physics.AllLayers, NavMeshCollectGeometry.PhysicsColliders,
				0, new List<NavMeshBuildMarkup>(), sources);

			Bounds bounds = new(Vector3.zero, Vector3.zero);
			foreach (Collider solid in geometry.GetComponentsInChildren<Collider>())
			{
				if (solid.isTrigger || solid.enabled == false)
					continue;
				solids.Add(solid);
				bounds.Encapsulate(solid.bounds.min - transform.position);
				bounds.Encapsulate(solid.bounds.max - transform.position);
			}

			bounds.Expand(2f);
			navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds,
				transform.position, Quaternion.identity);
			if (navData != null)
				navInstance = NavMesh.AddNavMeshData(navData);
			if (navInstance.valid == false)
				Debug.LogError($"[{nameof(LayeredDungeonTerrain)}] {name}: 이동 영역을 만들 수 없습니다.");
		}

		private void OnDisable()
		{
			if (Active == this)
				Active = null;
			if (navInstance.valid)
				navInstance.Remove();
			if (navData != null)
				{
				if (Application.isPlaying)
					Destroy(navData);
				else
					DestroyImmediate(navData);
			}
			navData = null;
			solids.Clear();
		}

		internal bool CanSpawnAt(Vector3 ground)
		{
			return navInstance.valid &&
				NavMesh.SamplePosition(ground, out NavMeshHit hit, spawnSampleRadius, NavMesh.AllAreas) &&
				CalculatePath(entryPosition, hit.position, spawnPath);
		}

		internal bool OwnsGround(Vector3 ground)
		{
			Vector3 origin = ground + Vector3.up * 0.15f;
			return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.3f,
				Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && solids.Contains(hit.collider);
		}

		internal bool TryFallbackSpawn(Vector3 preferred, Vector3 player, out SpawnSite site)
		{
			site = default;
			float best = float.PositiveInfinity;
			foreach (Vector3 offset in fallbackSpawnPoints)
			{
				Vector3 point = transform.TransformPoint(offset);
				float score = (preferred - point).sqrMagnitude;
				if (score >= best || (player - point).sqrMagnitude < fallbackPlayerDistance * fallbackPlayerDistance ||
					OwnsGround(point) == false || CanSpawnAt(point) == false)
					continue;
				best = score;
				site = new SpawnSite { Ground = point, Position = point };
			}
			return best < float.PositiveInfinity;
		}

		internal bool CalculatePath(Vector3 start, Vector3 target, NavMeshPath path)
		{
			return navInstance.valid &&
				NavMesh.SamplePosition(start, out NavMeshHit startHit, startSampleRadius, NavMesh.AllAreas) &&
				NavMesh.SamplePosition(target, out NavMeshHit targetHit, targetSampleRadius, NavMesh.AllAreas) &&
				NavMesh.CalculatePath(startHit.position, targetHit.position, NavMesh.AllAreas, path) &&
				path.status == NavMeshPathStatus.PathComplete;
		}

		// 추적용 길. 플레이어가 공중이거나 높은 단 위라 완전한 길이 없어도, 가장 가까운 닿는 곳까지의 길 (Partial) 을 줌
		internal ChasePathQuality CalculateChasePath(Vector3 start, Vector3 target, NavMeshPath path)
		{
			if (navInstance.valid == false ||
				NavMesh.SamplePosition(start, out NavMeshHit startHit, startSampleRadius, NavMesh.AllAreas) == false)
				return ChasePathQuality.Lost;
			if (NavMesh.SamplePosition(target, out NavMeshHit targetHit, targetSampleRadius, NavMesh.AllAreas) == false &&
				NavMesh.SamplePosition(target, out targetHit, detourSampleRadius, NavMesh.AllAreas) == false)
				return ChasePathQuality.Lost;
			if (NavMesh.CalculatePath(startHit.position, targetHit.position, NavMesh.AllAreas, path) == false)
				return ChasePathQuality.Lost;
			switch (path.status)
			{
				case NavMeshPathStatus.PathComplete:
					return ChasePathQuality.Complete;
				case NavMeshPathStatus.PathPartial:
					return ChasePathQuality.Partial;
				default:
					return ChasePathQuality.Lost;
			}
		}

		public static bool BlocksBodies(Vector3 from, Vector3 to) =>
			BlocksSegment(BodyTarget(from), BodyTarget(to));

		public static bool BlocksSegment(Vector3 from, Vector3 to) =>
			Active != null && Active.IntersectsSolid(from, to);

		private bool IntersectsSolid(Vector3 from, Vector3 to)
		{
			Vector3 delta = to - from;
			float distance = delta.magnitude;
			if (distance <= 0.001f)
				return false;

			int count;
			do
			{
				count = Physics.RaycastNonAlloc(from, delta / distance, rayHits, distance,
					Physics.AllLayers, QueryTriggerInteraction.Ignore);
				if (count == rayHits.Length)
					Array.Resize(ref rayHits, rayHits.Length * 2);
				else
					break;
			} while (true);

			for (int i = 0; i < count; i++)
				if (solids.Contains(rayHits[i].collider))
					return true;
			return false;
		}
	}
}
