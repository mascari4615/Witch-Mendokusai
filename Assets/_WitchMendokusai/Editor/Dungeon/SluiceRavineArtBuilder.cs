using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private const string ROOT = "Assets/_WitchMendokusai/Domain/World";
		private const string STAGE = ROOT + "/Stage/1098_SluiceRavine";
		private const string ART = STAGE + "/Art";
		private const string FOREST = ROOT + "/Stage/1003_Forest/Art";
		private const string PREFAB = STAGE + "/Stage_SluiceRavine.prefab";
		private const string ART_ROOT = "Sluice Ravine Environment";

		[MenuItem("WM/Dungeon/Bake Sluice Ravine Environment")]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
				throw new InvalidOperationException("Exit Play Mode before baking the Sluice Ravine environment.");
			if (AssetDatabase.IsValidFolder(ART) == false)
				AssetDatabase.CreateFolder(STAGE, "Art");

			Material terrain = MakeTerrainMaterial();
			Material stone = MakeSurface("WeatheredLimestone", Stone);
			Material wood = MakeSurface("WaterwornOak", Oak);
			Material copper = MakeSurface("PatinatedCopper", Copper);
			Material paving = MakeSurface("SpillwayPavers", Paving);
			Material water = Load<Material>(ROOT + "/_Common/Materials/Water_Triplanar.mat");

			GameObject stage = PrefabUtility.LoadPrefabContents(PREFAB);
			try
			{
				Transform geometry = stage.transform.Find("Sluice ravine geometry");
				if (geometry == null)
					throw new InvalidOperationException("Missing Stage 1098 geometry.");
				while (geometry.childCount > 0)
					Object.DestroyImmediate(geometry.GetChild(geometry.childCount - 1).gameObject);
				Transform oldArt = stage.transform.Find(ART_ROOT);
				if (oldArt)
					Object.DestroyImmediate(oldArt.gameObject);
				Transform art = Child(stage.transform, ART_ROOT);

				BuildLand(geometry, art, terrain);
				BuildSluice(geometry, art, stone, wood, copper, paving, water);
				BuildCrossing(geometry, art, stone, wood, -15f, 2.6f, true);
				BuildCrossing(geometry, art, stone, wood, 37f, -4.6f, false);
				BuildWoodland(geometry, art, terrain);
				SetSpawnPoints(stage.GetComponent<LayeredDungeonTerrain>());
				PrefabUtility.SaveAsPrefabAsset(stage, PREFAB);
				AssetDatabase.SaveAssets();
				Debug.Log("Sluice Ravine baked from shared render and collision surfaces.");
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(stage);
			}
		}

		private static void SetSpawnPoints(LayeredDungeonTerrain terrain)
		{
			SerializedObject settings = new(terrain);
			SerializedProperty points = settings.FindProperty("fallbackSpawnPoints");
			Vector3[] positions =
			{
				Ground(-14, -18), Ground(7, -12), Ground(-34, 11), Ground(2, 18), Ground(8, 31),
				Ground(-21, 40), Ground(40, -13), Ground(42, 28),
				RidgePoint(13, 0.43f), RidgePoint(25, 0.57f), RidgePoint(-13, 0.44f)
			};
			points.arraySize = positions.Length;
			for (int i = 0; i < positions.Length; i++)
				points.GetArrayElementAtIndex(i).vector3Value = positions[i];
			settings.ApplyModifiedPropertiesWithoutUndo();
		}

		private static Transform Child(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}

		private static T Load<T>(string path) where T : Object =>
			AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing art asset " + path);

		private static void BakeMesh(Transform parent, string name, string assetName, SurfaceMesh builder, Material material,
			bool solid = false, bool cameraLift = false)
		{
			string path = ART + "/" + assetName + ".asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			bool isNew = !mesh;
			if (isNew)
				mesh = new Mesh { name = assetName };
			builder.WriteTo(mesh);
			if (isNew)
				AssetDatabase.CreateAsset(mesh, path);
			else
				EditorUtility.SetDirty(mesh);

			GameObject part = Child(parent, name).gameObject;
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.On;
			renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
			if (solid == false)
				return;

			part.AddComponent<MeshCollider>().sharedMesh = mesh;
			part.AddComponent<GroundSurface>();
			if (cameraLift)
				part.AddComponent<CameraLiftGround>();
		}

		private static T Save<T>(T value, string file) where T : Object
		{
			string path = ART + "/" + file;
			T existing = AssetDatabase.LoadAssetAtPath<T>(path);
			if (existing == null)
			{
				AssetDatabase.CreateAsset(value, path);
				return value;
			}
			if (value is Texture2D pixels && existing is Texture2D texture)
			{
				if (texture.width != pixels.width || texture.height != pixels.height)
					texture.Reinitialize(pixels.width, pixels.height, pixels.format, true);
				texture.wrapMode = pixels.wrapMode;
				texture.filterMode = pixels.filterMode;
				texture.anisoLevel = pixels.anisoLevel;
				texture.SetPixels32(pixels.GetPixels32());
				texture.Apply(true);
			}
			else
				EditorUtility.CopySerialized(value, existing);
			EditorUtility.SetDirty(existing);
			Object.DestroyImmediate(value);
			return existing;
		}
	}
}
