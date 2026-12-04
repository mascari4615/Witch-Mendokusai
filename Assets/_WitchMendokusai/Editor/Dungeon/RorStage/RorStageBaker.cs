using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	// 설계도 하나에서 지형 메시, 재질, 스테이지 프리팹, 스테이지 자료, 던전 자료를 굽기
	// 다시 굽기는 같은 경로 덮어쓰기, 플레이 중 금지
	public static class RorStageBaker
	{
		private const string STAGE_ROOT = "Assets/_WitchMendokusai/Domain/World/Stage";
		private const string DUNGEON_ROOT = "Assets/_WitchMendokusai/Domain/Dungeon/Dungeon";
		private const string TEMPLATE_STAGE = STAGE_ROOT + "/1098_SluiceRavine/WS_1098_SluiceRavine.asset";
		private const string TEMPLATE_DUNGEON = DUNGEON_ROOT + "/D_9018_SluiceRavine.asset";
		private const string TERRAIN_MATERIAL = STAGE_ROOT + "/1003_Forest/Art/Forest_Terrain.mat";
		private const string ROCK_MATERIAL = STAGE_ROOT + "/1003_Forest/Art/Forest_Rock.mat";

		public static void Bake(RorStageRecipe recipe)
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
				throw new InvalidOperationException("Exit Play Mode before baking a stage.");

			string folder = EnsureFolder(STAGE_ROOT, recipe.FolderName);
			string art = EnsureFolder(folder, "Art");
			IRorStageField field = RorStageField.Create(recipe);

			Rect world = field.WorldRect(2f);
			Texture2D control = SaveTexture(RorControlMap.Build(field, world, recipe.ControlSize), art + "/Control.asset");
			Material terrainMaterial = MakeMaterial(TERRAIN_MATERIAL, art + "/Terrain.mat", recipe.StageName + " terrain");
			terrainMaterial.SetTexture("_Control", control);
			terrainMaterial.SetVector("_WorldSize", new Vector4(world.x, world.y, world.width, world.height));
			Texture2D wall = SaveTexture(RorTextures.Wall(recipe.StageName + " wall", recipe.WallLight, recipe.WallDark, recipe.StageId), art + "/Wall.asset");
			Texture2D grass = SaveTexture(RorTextures.Grass(recipe.StageName + " grass", recipe.GrassLight, recipe.GrassDark, recipe.StageId + 1), art + "/Grass.asset");
			terrainMaterial.SetTexture("_Wall", wall);
			terrainMaterial.SetFloat("_WallOn", 1f);
			terrainMaterial.SetFloat("_WallTile", 6f);
			terrainMaterial.SetTexture("_L0", grass);
			terrainMaterial.SetTexture("_L1", grass);
			EditorUtility.SetDirty(terrainMaterial);
			Material undersideMaterial = MakeMaterial(ROCK_MATERIAL, art + "/Underside.mat", recipe.StageName + " underside");

			GameObject root = new("Stage_" + recipe.StageName);
			try
			{
				root.AddComponent<StageObject>();
				LayeredDungeonTerrain terrain = root.AddComponent<LayeredDungeonTerrain>();
				Transform geometry = AddChild(root.transform, recipe.StageName + " geometry");
				Transform scenery = AddChild(root.transform, recipe.StageName + " scenery");

				if (field is RorGridField grid)
					AddGridSurfaces(recipe, grid, geometry, scenery, art, terrainMaterial);
				else
					AddFloatingSurfaces(recipe, (RorTerrainField)field, geometry, scenery, art, terrainMaterial, undersideMaterial);

				ConfigureTerrain(terrain, geometry, recipe, field);
				RorProps.Populate(scenery, field, recipe, art);
				RorInteractables.Place(root.transform, field, recipe);
				RorAtmosphere.Apply(root.transform, field, recipe);
				string prefabPath = folder + "/Stage_" + recipe.StageName + ".prefab";
				PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();
				BakeData(recipe, folder, prefabPath);
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
			Debug.Log($"[{nameof(RorStageBaker)}] {recipe.StageName} 구움: 스테이지 {recipe.StageId}, 던전 {recipe.DungeonId}");
		}

		private static void AddFloatingSurfaces(RorStageRecipe recipe, RorTerrainField field, Transform geometry, Transform scenery, string art,
			Material terrainMaterial, Material undersideMaterial)
		{
			RorDiskMesh.Build(recipe.Main, field.MainTop, recipe.Rings, recipe.Segments, out Mesh top, out Mesh under);
			AddSurface(geometry, "Main top", SaveMesh(top, art + "/MainTop.asset"), terrainMaterial, true);
			AddSurface(scenery, "Main underside", SaveMesh(under, art + "/MainUnderside.asset"), undersideMaterial, false);

			for (int i = 0; i < recipe.Satellites.Length; i++)
			{
				int index = i;
				RorDiskMesh.Build(recipe.Satellites[i], point => field.SatelliteTop(index, point),
					Mathf.Max(24, recipe.Rings / 4), Mathf.Max(48, recipe.Segments / 3), out Mesh satelliteTop, out Mesh satelliteUnder);
				AddSurface(scenery, "Floating top " + i, SaveMesh(satelliteTop, art + "/SatelliteTop" + i + ".asset"), terrainMaterial, false);
				AddSurface(scenery, "Floating underside " + i, SaveMesh(satelliteUnder, art + "/SatelliteUnder" + i + ".asset"), undersideMaterial, false);
			}
		}

		// 바닥 격자 땅은 밟는 면, 먼 산 고리는 배경. 격자 끝은 둘레 벽 꼭대기라 고리 발치와 같이 가려짐
		private static void AddGridSurfaces(RorStageRecipe recipe, RorGridField field, Transform geometry, Transform scenery, string art,
			Material terrainMaterial)
		{
			RorGround ground = recipe.Ground;
			Mesh land = RorGridMesh.BuildGrid(recipe.StageName + " ground", field.GroundRect, ground.CellSize, field.Height);
			AddSurface(geometry, "Ground", SaveMesh(land, art + "/Ground.asset"), terrainMaterial, true);
			Mesh ring = RorGridMesh.BuildRing(recipe.StageName + " far ring", ground.Center, ground.FarRingInner, ground.FarRingOuter,
				ground.FarRingRings, ground.FarRingSegments, field.FarRingHeight, ground.CellSize);
			AddSurface(scenery, "Far ring", SaveMesh(ring, art + "/FarRing.asset"), terrainMaterial, false);
		}

		private static void ConfigureTerrain(LayeredDungeonTerrain terrain, Transform geometry, RorStageRecipe recipe, IRorStageField field)
		{
			SerializedObject serialized = new(terrain);
			serialized.FindProperty("geometry").objectReferenceValue = geometry;
			SerializedProperty points = serialized.FindProperty("fallbackSpawnPoints");
			points.arraySize = recipe.SpawnPoints.Length;
			for (int i = 0; i < recipe.SpawnPoints.Length; i++)
			{
				Vector2 point = recipe.SpawnPoints[i];
				if (field.TrySurface(point, out float height, out float _) == false)
					throw new InvalidOperationException($"{recipe.StageName}: 생성 자리 {point} 가 땅 밖입니다.");
				if (field is RorGridField grid && grid.RimFactor(point) > 0f)
					throw new InvalidOperationException($"{recipe.StageName}: 생성 자리 {point} 가 둘레 벽 위입니다.");
				points.GetArrayElementAtIndex(i).vector3Value = new Vector3(point.x, height, point.y);
			}
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void BakeData(RorStageRecipe recipe, string folder, string prefabPath)
		{
			string stagePath = folder + "/WS_" + recipe.StageId + "_" + recipe.StageName + ".asset";
			if (AssetDatabase.LoadAssetAtPath<Object>(stagePath) == null)
				AssetDatabase.CopyAsset(TEMPLATE_STAGE, stagePath);
			Object stage = AssetDatabase.LoadAssetAtPath<Object>(stagePath);
			stage.name = "WS_" + recipe.StageId + "_" + recipe.StageName;
			SerializedObject stageData = new(stage);
			stageData.FindProperty("<ID>k__BackingField").intValue = recipe.StageId;
			stageData.FindProperty("<Name>k__BackingField").stringValue = recipe.StageName;
			stageData.FindProperty("<DisplayName>k__BackingField").stringValue = recipe.DisplayName;
			stageData.FindProperty("<DevOnly>k__BackingField").boolValue = true;
			stageData.FindProperty("<Prefab>k__BackingField").objectReferenceValue =
				AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<StageObject>();
			stageData.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(stage);

			string dungeonPath = DUNGEON_ROOT + "/D_" + recipe.DungeonId + "_" + recipe.StageName + ".asset";
			if (AssetDatabase.LoadAssetAtPath<Object>(dungeonPath) == null)
				AssetDatabase.CopyAsset(TEMPLATE_DUNGEON, dungeonPath);
			Object dungeon = AssetDatabase.LoadAssetAtPath<Object>(dungeonPath);
			dungeon.name = "D_" + recipe.DungeonId + "_" + recipe.StageName;
			SerializedObject dungeonData = new(dungeon);
			dungeonData.FindProperty("<ID>k__BackingField").intValue = recipe.DungeonId;
			dungeonData.FindProperty("<Name>k__BackingField").stringValue = recipe.DungeonName;
			dungeonData.FindProperty("<Description>k__BackingField").stringValue = recipe.DungeonDescription;
			dungeonData.FindProperty("<DevBuildOnly>k__BackingField").boolValue = true;
			SerializedProperty stages = dungeonData.FindProperty("<Stages>k__BackingField");
			stages.arraySize = 1;
			stages.GetArrayElementAtIndex(0).objectReferenceValue = stage;
			dungeonData.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(dungeon);
			AssetDatabase.SaveAssets();
		}

		private static Transform AddChild(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}

		private static void AddSurface(Transform parent, string name, Mesh mesh, Material material, bool walkable)
		{
			Transform part = AddChild(parent, name);
			part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.On;
			renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
			if (walkable == false)
				return;
			part.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
			part.gameObject.AddComponent<GroundSurface>();
			part.gameObject.AddComponent<CameraLiftGround>();
		}

		private static string EnsureFolder(string parent, string name)
		{
			string path = parent + "/" + name;
			if (AssetDatabase.IsValidFolder(path) == false)
				AssetDatabase.CreateFolder(parent, name);
			return path;
		}

		private static Material MakeMaterial(string templatePath, string path, string name)
		{
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (existing != null)
				return existing;
			Material template = AssetDatabase.LoadAssetAtPath<Material>(templatePath)
				?? throw new InvalidOperationException("Missing template material " + templatePath);
			Material material = new(template) { name = name };
			AssetDatabase.CreateAsset(material, path);
			return material;
		}

		private static Mesh SaveMesh(Mesh mesh, string path)
		{
			Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (existing == null)
			{
				AssetDatabase.CreateAsset(mesh, path);
				return mesh;
			}
			existing.Clear();
			EditorUtility.CopySerialized(mesh, existing);
			Object.DestroyImmediate(mesh);
			EditorUtility.SetDirty(existing);
			return existing;
		}

		private static Texture2D SaveTexture(Texture2D texture, string path)
		{
			Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
			if (existing == null)
			{
				AssetDatabase.CreateAsset(texture, path);
				return texture;
			}
			EditorUtility.CopySerialized(texture, existing);
			Object.DestroyImmediate(texture);
			EditorUtility.SetDirty(existing);
			return existing;
		}
	}
}
