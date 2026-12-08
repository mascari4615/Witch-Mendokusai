using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using static WitchMendokusai.WMHelper;

namespace WitchMendokusai
{
	public class ObjectPoolManager : MonoBehaviour
	{
		public static ObjectPoolManager Instance { get; private set; }

		public static bool TryGetExistingInstance(out ObjectPoolManager mgr)
		{
			mgr = Instance;
			return mgr != null;
		}

		private IObjectResolver container;
		private readonly Dictionary<string, ObjectPool> poolDic = new();
		// 프리팹·인스턴스 EntityId -> 소속 풀. Spawn/Despawn 마다 Unity native Object.name 문자열 할당을 피함
		private readonly Dictionary<EntityId, ObjectPool> poolByEntityId = new();

		[Inject]
		public void Construct(IObjectResolver container)
		{
			this.container = container;
		}

		// SceneLifetimeScope.Build 가 호출 — pool-spawned 컴포넌트가 scene-scope deps (UIManager 등) 도 resolve.
		// root container 만으로는 scene scope dep 못 봄 (VContainerException: No such registration). TASK-WM-078 2026-05-16.
		public void SetContainer(IObjectResolver container)
		{
			this.container = container;
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		private void OnDestroy()
		{
			poolByEntityId.Clear();
			if (Instance == this)
				Instance = null;
		}

		public void Despawn(GameObject targetObject)
		{
			if (targetObject == null)
				return;

			EntityId entityId = targetObject.GetEntityId();
			if (poolByEntityId.TryGetValue(entityId, out ObjectPool pool) == false)
			{
				string objectName = GetActualObjectName(targetObject);
				if (poolDic.TryGetValue(objectName, out pool) == false)
				{
					pool = new ObjectPool(targetObject, objectName, this, transform);
					poolDic[objectName] = pool;
				}
				poolByEntityId[entityId] = pool;
			}

			pool.ReplaceDeadTemplate(targetObject);
			pool.Push(targetObject);
		}

		public GameObject Spawn(GameObject targetObject)
		{
			EntityId entityId = targetObject.GetEntityId();
			if (poolByEntityId.TryGetValue(entityId, out ObjectPool pool))
			{
				pool.ReplaceDeadTemplate(targetObject);
				return pool.Pop();
			}

			string objectName = GetActualObjectName(targetObject);
			if (poolDic.TryGetValue(objectName, out pool) == false)
			{
				pool = new ObjectPool(targetObject, objectName, this, transform);
				poolDic[objectName] = pool;
				pool.CreateObject(1);
			}
			poolByEntityId[entityId] = pool;
			pool.ReplaceDeadTemplate(targetObject);
			return pool.Pop();
		}

		public GameObject Spawn(GameObject targetObject, Vector3 position, Quaternion rotation = default)
		{
			GameObject spawnedObject = Spawn(targetObject);
			spawnedObject.transform.SetPositionAndRotation(position, rotation);
			return spawnedObject;
		}

		public GameObject Spawn(GameObject targetObject, Transform parent, bool worldPositionStays = false)
		{
			GameObject spawnedObject = Spawn(targetObject);
			spawnedObject.transform.SetParent(parent, worldPositionStays);
			spawnedObject.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			return spawnedObject;
		}

		// (Clone) 이름 -> 접미사를 뗀 이름. 같은 프리팹의 복제본마다 문자열을 새로 만들지 않게 이름 값으로 재사용
		private static readonly Dictionary<string, string> ActualNameByCloneName = new();

		private static string GetActualObjectName(GameObject targetObject)
		{
			// name 은 읽을 때마다 문자열이 새로 생기므로 한 번만 읽음
			string objectName = targetObject.name;
			if (objectName.Contains("(Clone)") == false)
				return objectName;

			if (ActualNameByCloneName.TryGetValue(objectName, out string actualName) == false)
			{
				actualName = objectName.Remove(objectName.IndexOf("(", StringComparison.Ordinal), 7);
				ActualNameByCloneName[objectName] = actualName;
			}
			return actualName;
		}

		// ObjectPool
		private class ObjectPool
		{
			// 처음 Despawn 된 씬 물체가 원본이 될 수 있음. 그 씬이 내려가면 (월드에서 로비로) 파괴돼 ReplaceDeadTemplate 로 바꿈
			private GameObject prefab;
			private readonly string poolName;
			private readonly Stack<GameObject> stack;
			// stack 안 물체의 빠른 소속 조회 (Stack.Contains 는 선형). stack 과 같이 갱신
			private readonly HashSet<GameObject> pooled = new();
			// container 를 manager 참조로 — SetContainer 갱신 자동 반영. 생성 시점 캐시 = SceneLifetimeScope.Build 전 root container race.
			private readonly ObjectPoolManager manager;
			private IObjectResolver Container => manager.container;
			private readonly Transform managerTransform;
			private Transform parentTransform;

			public ObjectPool(GameObject prefab, string poolName, ObjectPoolManager manager, Transform managerTransform)
			{
				this.prefab = prefab;
				this.poolName = poolName;
				this.manager = manager;
				this.managerTransform = managerTransform;
				stack = new();
			}

			public void ReplaceDeadTemplate(GameObject template)
			{
				if (prefab == null)
					prefab = template;
			}

			public void CreateObject(int count = 1)
			{
				// Instantiate가 활성 상태로 생성되면 OnEnable이 풀의 임시 부모 아래에서 트리거된다.
				// 자식이 GetComponentInParent 등 부모 의존 초기화를 하면 잘못된 결과를 얻으므로,
				// prefab을 비활성으로 토글한 채 Instantiate해 OnEnable 호출 자체를 막는다.
				bool wasActive = prefab.activeSelf;
				if (wasActive)
					prefab.SetActive(false);

				Transform parent = GetObjectParent();
				for (int i = 0; i < count; i++)
				{
					GameObject g = Instantiate(prefab, parent);
					manager.poolByEntityId[g.GetEntityId()] = this;
					// InjectGameObject = VContainer 표준 cascade primitive (자식 재귀 + inactive 포함).
					Container.InjectGameObject(g);
					Push(g);
				}

				if (wasActive)
					prefab.SetActive(true);
			}

			public void Push(GameObject targetObject)
			{
				if (pooled.Contains(targetObject))
				{
					return;
				}

				if (targetObject.activeSelf)
				{
					targetObject.SetActive(false);
				}
				stack.Push(targetObject);
				pooled.Add(targetObject);

				Transform parent = GetObjectParent();
				if (targetObject.transform.parent == parent)
				{
					return;
				}

				// 활성화/비활성화 이후, 부모 오브젝트를 변경하기 위해 1프레임 대기 - 2025.03.19 22:23
				UniTask.DelayFrame(1).ContinueWith(() =>
				{
					// 그 사이에 stack에서 뽑힌 경우를 확인
					if (pooled.Contains(targetObject) == false)
					{
						return;
					}

					// Editor Timed에서 PlayMode 중지 시 Error Log 발생하는 것을 방지 - 2025.03.19 22:23
					if (IsPlaying == false)
					{
						return;
					}

					// 씬 물체가 씬과 함께 파괴되며 들어온 경우 (월드에서 로비로). 꺼낼 때 Pop 이 버림
					if (targetObject == null)
					{
						return;
					}

					if (targetObject.transform.parent != parent)
					{
						targetObject.transform.SetParent(parent);
					}
				}).Forget();
			}

			public GameObject Pop()
			{
				// 씬과 함께 파괴된 물체는 버림 (Push 참고)
				while (stack.Count > 0 && stack.Peek() == null)
				{
					pooled.Remove(stack.Pop());
				}
				if (stack.Count == 0)
				{
					CreateObject(5);
				}

				GameObject o = stack.Pop();
				pooled.Remove(o);
				// o.SetActive(true);

				return o;
			}

			private Transform GetObjectParent()
			{
				if (parentTransform == null)
				{
					GameObject poolParentObject = new($"[{nameof(ObjectPool)}] {poolName}");
					poolParentObject.transform.SetParent(managerTransform);
					parentTransform = poolParentObject.transform;
				}

				return parentTransform;
			}
		}
	}
}
