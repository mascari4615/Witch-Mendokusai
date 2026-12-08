using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VContainer;

namespace WitchMendokusai.Tests
{
	// ObjectPoolManager EntityId 캐시 재사용과 ObjectBufferManager 거리 필터 회귀 검증
	public class ObjectPoolManagerTests
	{
		private GameObject managerHost;
		private ObjectPoolManager poolManager;
		private IObjectResolver resolver;
		private GameObject templatePrefab;

		[SetUp]
		public void SetUp()
		{
			ContainerBuilder builder = new();
			resolver = builder.Build();
			managerHost = new GameObject("[Test] ObjectPoolManager");
			poolManager = managerHost.AddComponent<ObjectPoolManager>();
			poolManager.Construct(resolver);
			templatePrefab = new GameObject("[Test] PooledTemplate");
			templatePrefab.SetActive(false);
		}

		[TearDown]
		public void TearDown()
		{
			ObjectBufferManager.ClearObjects(ObjectType.Monster);
			if (templatePrefab != null)
				Object.DestroyImmediate(templatePrefab);
			if (managerHost != null)
				Object.DestroyImmediate(managerHost);
			resolver?.Dispose();
		}

		[Test]
		public void Spawn_and_despawn_reuses_same_instance_by_entity_id()
		{
			GameObject first = poolManager.Spawn(templatePrefab);
			Assert.IsNotNull(first);
			first.SetActive(true);

			poolManager.Despawn(first);
			Assert.IsFalse(first.activeSelf);

			GameObject second = poolManager.Spawn(templatePrefab);
			Assert.AreSame(first, second);
		}

		[Test]
		public void Double_despawn_does_not_duplicate_stack_entry()
		{
			GameObject first = poolManager.Spawn(templatePrefab);
			poolManager.Despawn(first);
			poolManager.Despawn(first);

			GameObject poppedA = poolManager.Spawn(templatePrefab);
			GameObject poppedB = poolManager.Spawn(templatePrefab);

			Assert.AreSame(first, poppedA);
			Assert.AreNotSame(poppedA, poppedB);
		}

		[Test]
		public void Despawn_null_is_safe()
		{
			Assert.DoesNotThrow(() => poolManager.Despawn(null));
		}

		[Test]
		public void ObjectBufferManager_get_objects_with_distance_filters_and_skips_null()
		{
			GameObject nearObj = new GameObject("[Test] Near");
			GameObject farObj = new GameObject("[Test] Far");
			GameObject destroyedObj = new GameObject("[Test] Destroyed");
			try
			{
				nearObj.transform.position = new Vector3(2f, 0f, 0f);
				farObj.transform.position = new Vector3(10f, 0f, 0f);

				ObjectBufferManager.ClearObjects(ObjectType.Monster);
				ObjectBufferManager.AddObject(ObjectType.Monster, nearObj);
				ObjectBufferManager.AddObject(ObjectType.Monster, farObj);
				ObjectBufferManager.AddObject(ObjectType.Monster, destroyedObj);
				Object.DestroyImmediate(destroyedObj);

				List<GameObject> withinRange = ObjectBufferManager.GetObjectsWithDistance(ObjectType.Monster, Vector3.zero, 5f);
				Assert.AreEqual(1, withinRange.Count);
				Assert.AreSame(nearObj, withinRange[0]);
			}
			finally
			{
				ObjectBufferManager.ClearObjects(ObjectType.Monster);
				if (nearObj != null)
					Object.DestroyImmediate(nearObj);
				if (farObj != null)
					Object.DestroyImmediate(farObj);
			}
		}
	}
}
