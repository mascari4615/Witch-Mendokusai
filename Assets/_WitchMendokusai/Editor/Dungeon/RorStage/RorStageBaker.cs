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
		private const string TERRAIN_SHADER = STAGE_ROOT + "/RorTerrain.shader";
		private const float GRASS_SHADE_MIDPOINT = 0.5f;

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
			ConfigureTerrainMaterial(terrainMaterial, recipe, art, control, world);
			Material undersideMaterial = MakeMaterial(TERRAIN_MATERIAL, art + "/Underside.mat", recipe.StageName + " underside");
			ConfigureUndersideMaterial(undersideMaterial, terrainMaterial);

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
				RorGrass.Populate(scenery, field, recipe, art);
				RorBackdrop.Populate(scenery, field, recipe, art);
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

		// 숲 지형 재질을 복제해 셰이더만 WM/RorTerrain 으로. 이미 구운 재질도 매번 셰이더와 값을 다시 넣음
		private static void ConfigureTerrainMaterial(Material material, RorStageRecipe recipe, string art, Texture2D control, Rect world)
		{
			RorSurfaceRecipe surface = recipe.Surface;
			material.shader = LoadTerrainShader();
			material.SetTexture("_Control", control);
			material.SetVector("_WorldSize", new Vector4(world.x, world.y, world.width, world.height));
			Texture2D wall = SaveTexture(RorTextures.Wall(recipe.StageName + " wall", recipe, recipe.StageId), art + "/Wall.asset");
			Texture2D rock = SaveTexture(RorTextures.Rock(recipe.StageName + " rock", recipe, recipe.StageId + 2), art + "/Rock.asset");
			Texture2D grass = SaveTexture(RorTextures.Grass(recipe.StageName + " grass", recipe.GrassLight, recipe.GrassDark, recipe.StageId + 1), art + "/Grass.asset");
			Color shadeLight = Color.Lerp(recipe.GrassLight, recipe.GrassDark, GRASS_SHADE_MIDPOINT);
			Texture2D grassShade = SaveTexture(RorTextures.Grass(recipe.StageName + " grass shade", shadeLight, surface.GrassShade, recipe.StageId + 3), art + "/GrassShade.asset");
			material.SetTexture("_Wall", wall);
			material.SetTexture("_L3", rock);
			material.SetTexture("_L0", grass);
			material.SetTexture("_L1", grassShade);
			material.SetFloat("_WallOn", 1f);
			material.SetFloat("_WallTile", surface.WallTile);
			material.SetVector("_WallSteep", new Vector4(surface.WallSteep.x, surface.WallSteep.y, 0f, 0f));
			material.SetFloat("_WallNoise", surface.WallNoise);
			material.SetFloat("_WallBand", surface.WallBand);
			material.SetFloat("_AllRock", 0f);
			material.SetFloat("_Patch", surface.GrassPatch);
			material.SetColor("_ShadeTint", surface.ShadeTint);
			EditorUtility.SetDirty(material);
		}

		// 섬 밑면: 지형 재질과 같은 값에 전체 바위. 벽 질감 옆 투영이 밑면에 수평 지층을 그림
		private static void ConfigureUndersideMaterial(Material material, Material terrainMaterial)
		{
			string name = material.name;
			material.shader = terrainMaterial.shader;
			material.CopyPropertiesFromMaterial(terrainMaterial);
			material.name = name;
			material.SetFloat("_AllRock", 1f);
			EditorUtility.SetDirty(material);
		}

		private static Shader LoadTerrainShader() => AssetDatabase.LoadAssetAtPath<Shader>(TERRAIN_SHADER)
			?? throw new InvalidOperationException("Missing terrain shader " + TERRAIN_SHADER);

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

		// 바닥 격자 땅은 밟는 면, 먼 산 고리는 배경. 고리는 격자 변 가운데부터 시작해 격자 가장자리 높이에서 산으로 이어짐
		private static void AddGridSurfaces(RorStageRecipe recipe, RorGridField field, Transform geometry, Transform scenery, string art,
			Material terrainMaterial)
		{
			RorGround ground = recipe.Ground;
			Mesh land = RorGridMesh.BuildGrid(recipe.StageName + " ground", field.GroundRect, ground.CellSize, field.Height);
			AddSurface(geometry, "Ground", SaveMesh(land, art + "/Ground.asset"), terrainMaterial, true);
			Mesh ring = RorGridMesh.BuildRing(recipe.StageName + " far ring", ground.Center, field.FarRingMeshInner, ground.FarRingOuter,
				ground.FarRingRings, ground.FarRingSegments, field.FarRingSurface);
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
			stageData.FindProperty("<DevOnly>k__BackingField").boolValue = false;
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
			dungeonData.FindProperty("<DevBuildOnly>k__BackingField").boolValue = false;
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
