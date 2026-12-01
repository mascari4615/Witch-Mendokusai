#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private const string WorldForestFolder = WmRoot + "Domain/World/Stage/1003_Forest/";
		private const string WorldForestPrefab = WorldForestFolder + "Stage_Forest.prefab";
		private const string WorldForestData = WorldForestFolder + "WS_1003_숲길.asset";

		[MenuItem("WM/World/Apply Lab Forest Valley")]
		public static void ApplyWorldStage()
		{
			Scene preview = SceneManager.GetSceneByPath(ScenePath);
			bool opened = preview.isLoaded == false;
			if (opened)
				preview = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

			try
			{
				string[] sources = new[] { "Ground and valley", "Woodland and understory", "Slate retaining wall and outcrops" };
				GameObject[] scenery = sources.Select(name => preview.GetRootGameObjects().Single(root => root.name == name)).ToArray();
				GameObject stage = PrefabUtility.LoadPrefabContents(WorldForestPrefab);
				try
				{
					Portal exit = stage.GetComponentsInChildren<Portal>(true).Single();
					if (exit.TargetStage == null || exit.TpPos == null)
						throw new InvalidOperationException("The forest return portal is not configured.");
					Transform exitRoot = exit.transform;
					while (exitRoot.parent != stage.transform)
						exitRoot = exitRoot.parent;
					if (exitRoot != exit.transform && exitRoot.GetComponentsInChildren<Portal>(true).Length != 1)
						throw new InvalidOperationException("The forest return portal has an unexpected parent.");
					for (int index = stage.transform.childCount - 1; index >= 0; index--)
					{
						Transform child = stage.transform.GetChild(index);
						if (child != exitRoot)
							UnityEngine.Object.DestroyImmediate(child.gameObject);
					}
					if (stage.TryGetComponent(out ForestScatter oldScatter))
						UnityEngine.Object.DestroyImmediate(oldScatter);
					if (stage.TryGetComponent(out LabForestWorldView view) == false)
						view = stage.AddComponent<LabForestWorldView>();
					view.ConfigureSky(Load<Material>(Generated + "/Clear late morning.mat"));
					foreach (GameObject source in scenery)
					{
						GameObject copy = UnityEngine.Object.Instantiate(source, stage.transform, false);
						copy.name = source.name;
					}

					MeshCollider ground = stage.transform.Find("Ground and valley/Walkable terrain").GetComponent<MeshCollider>();
					ground.gameObject.AddComponent<GroundSurface>();
					ground.gameObject.AddComponent<CameraLiftGround>();
					const float exitZ = -.72f;
					float exitX = TrailCenter(exitZ);
					exitRoot.position = new Vector3(exitX, Height(exitX, exitZ), exitZ);
					float entryX = TrailCenter(LabForestWalk.Start);
					exit.TpPos.position = new Vector3(entryX, Height(entryX, LabForestWalk.Start) + .16f, LabForestWalk.Start);
					if (PrefabUtility.SaveAsPrefabAsset(stage, WorldForestPrefab) == null)
						throw new InvalidOperationException("Could not save the world forest prefab.");
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents(stage);
				}

				WorldStage data = Load<WorldStage>(WorldForestData);
				data.Description = "연구소 바깥 숲길. 나무 그늘을 지나 강과 산 능선이 보이는 전망대에 닿는다.";
				SerializedObject serialized = new SerializedObject(data);
				serialized.FindProperty("<Prefab>k__BackingField").objectReferenceValue = Load<GameObject>(WorldForestPrefab).GetComponent<StageObject>();
				serialized.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(data);
				AssetDatabase.SaveAssets();
				Debug.Log("Applied forest valley to world stage 1003 with the existing return portal.");
			}
			finally
			{
				if (opened)
					EditorSceneManager.CloseScene(preview, true);
			}
		}
	}
}
#endif
