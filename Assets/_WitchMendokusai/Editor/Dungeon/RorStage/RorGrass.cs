using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace WitchMendokusai.EditorTools
{
	// 바닥 피복 풀 덤불과 꽃, scenery 아래 칸 메시로 굽기. 소품 뒤에 호출
	// 재질은 숲 풀 셰이더 (WM/ForestGrass): 정점 색 그라데이션, 바람, 캐릭터 둘레 비움
	// 충돌과 그림자 투영 없음. 칸마다 한 드로우라 칸 단위로 컬링됨
	public static class RorGrass
	{
		private const string GRASS_FOLDER = "Grass";
		private const string GRASS_SHADER = "Assets/_WitchMendokusai/Domain/World/Stage/1003_Forest/ForestGrass.shader";

		public static void Populate(Transform scenery, IRorStageField field, RorStageRecipe recipe, string artFolder)
		{
			RorGrassRecipe grass = recipe.Grass;
			if (grass.ClumpsPerSquareMeter <= 0f)
				return;

			string folder = EnsureFolder(artFolder, GRASS_FOLDER);
			Material material = GrassMaterial(folder);
			Transform root = AddChild(scenery, recipe.StageName + " grass");
			Rect area = RorPropLayout.PlayArea(field);
			int columns = Mathf.CeilToInt(area.width / grass.ChunkSize);
			int rows = Mathf.CeilToInt(area.height / grass.ChunkSize);
			HashSet<string> usedNames = new();
			for (int row = 0; row < rows; row++)
			{
				for (int column = 0; column < columns; column++)
				{
					Rect cell = new(area.xMin + column * grass.ChunkSize, area.yMin + row * grass.ChunkSize, grass.ChunkSize, grass.ChunkSize);
					Mesh built = BuildChunk(field, grass, cell, grass.Seed * 100003 + row * 997 + column);
					if (built == null)
						continue;
					string meshName = "Grass_" + column + "_" + row;
					built.name = meshName;
					Mesh saved = SaveMesh(built, folder + "/" + meshName + ".asset");
					usedNames.Add(meshName);
					AddChunk(root, meshName, saved, material);
				}
			}
			RemoveStaleMeshes(folder, usedNames);
		}

		private static Mesh BuildChunk(IRorStageField field, RorGrassRecipe grass, Rect cell, int seed)
		{
			Random random = new(seed);
			List<Vector3> positions = new();
			List<Color32> colors = new();
			List<int> indices = new();
			int attempts = Mathf.CeilToInt(cell.width * cell.height * grass.ClumpsPerSquareMeter);
			for (int attempt = 0; attempt < attempts && positions.Count < grass.MaxVerticesPerChunk; attempt++)
			{
				Vector2 point = new(cell.xMin + Next(random) * cell.width, cell.yMin + Next(random) * cell.height);
				float coverage = Coverage(field, grass, point, out float height);
				if (coverage <= 0f || Next(random) > coverage)
					continue;
				AddClump(grass, point, height, random, positions, colors, indices);
			}
			if (positions.Count == 0)
				return null;

			Mesh mesh = new() { indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateBounds();
			return mesh;
		}

		// 0~1 풀 밀도. 땅이 아니거나 가파르거나 바위거나 길이면 0
		private static float Coverage(IRorStageField field, RorGrassRecipe grass, Vector2 point, out float height)
		{
			height = 0f;
			if (field.TrySurface(point, out height, out float rock) == false || rock > grass.MaxRock)
				return 0f;
			if (field.Slope(point, grass.SlopeStep) > grass.MaxSlope)
				return 0f;
			if (RorPropLayout.OnPlayGround(field, point) == false)
				return 0f;
			if (field.RampWeight(point, out float _, out float _) > 0f)
				return 0f;

			float patch = Mathf.PerlinNoise(point.x / grass.PatchScale + grass.Seed * 7.3f, point.y / grass.PatchScale + grass.Seed * 3.1f);
			float dense = Mathf.Clamp01((patch - grass.PatchThreshold) / Mathf.Max(0.0001f, 1f - grass.PatchThreshold));
			float coverage = Mathf.Max(dense, grass.SparseShare);
			if (grass.EntryThinRadius > 0f)
				coverage *= Mathf.Clamp01(point.magnitude / grass.EntryThinRadius);
			return coverage;
		}

		private static void AddClump(RorGrassRecipe grass, Vector2 point, float height, Random random,
			List<Vector3> positions, List<Color32> colors, List<int> indices)
		{
			Color tip = Jitter(grass.TipColor, grass.ColorJitter, random);
			Color root = Jitter(grass.RootColor, grass.ColorJitter * 0.5f, random);
			int count = random.Next(grass.BladesPerClump.x, grass.BladesPerClump.y + 1);
			for (int i = 0; i < count; i++)
			{
				Vector2 offset = InsideDisc(random) * grass.ClumpRadius;
				float bladeHeight = Mathf.Lerp(grass.BladeHeight.x, grass.BladeHeight.y, Next(random));
				float yaw = Next(random) * Mathf.PI * 2f;
				AddBlade(grass, new Vector3(point.x + offset.x, height - grass.Sink, point.y + offset.y), yaw, bladeHeight, grass.BladeWidth,
					root, tip, positions, colors, indices, random);
			}

			float flowerPatch = Mathf.PerlinNoise(point.x / grass.FlowerPatchScale + 91f + grass.Seed, point.y / grass.FlowerPatchScale + 57f);
			if (grass.FlowerColors.Length == 0 || flowerPatch < grass.FlowerThreshold)
				return;
			int flowers = Mathf.FloorToInt(grass.FlowersPerClump) + (Next(random) < grass.FlowersPerClump - Mathf.Floor(grass.FlowersPerClump) ? 1 : 0);
			for (int i = 0; i < flowers; i++)
			{
				Vector2 offset = InsideDisc(random) * grass.ClumpRadius;
				float stem = Mathf.Lerp(grass.FlowerHeight.x, grass.FlowerHeight.y, Next(random));
				Color petal = grass.FlowerColors[random.Next(grass.FlowerColors.Length)];
				AddFlower(grass, new Vector3(point.x + offset.x, height - grass.Sink, point.y + offset.y), stem, petal, root, positions, colors, indices, random);
			}
		}

		// 아래 사각, 위 사각, 끝 삼각 (세 개의 삼각형 쌍). 알파는 뿌리 0, 끝 1
		private static void AddBlade(RorGrassRecipe grass, Vector3 origin, float yaw, float bladeHeight, float width, Color root, Color tip,
			List<Vector3> positions, List<Color32> colors, List<int> indices, Random random)
		{
			Vector3 side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * (width * 0.5f);
			float lean = (Next(random) * 2f - 1f) * grass.LeanDegrees * Mathf.Deg2Rad;
			float bendYaw = yaw + Mathf.PI * 0.5f + lean;
			Vector3 forward = new Vector3(Mathf.Cos(bendYaw), 0f, Mathf.Sin(bendYaw));
			float bend = bladeHeight * grass.BladeBend;
			float midHeight = bladeHeight * grass.MidHeightRatio;
			Vector3 mid = origin + Vector3.up * midHeight + forward * (bend * grass.MidHeightRatio * grass.MidHeightRatio);
			Vector3 top = origin + Vector3.up * bladeHeight + forward * bend;
			Vector3 midSide = side * grass.MidWidthRatio;
			int start = positions.Count;
			AddVertex(positions, colors, origin - side, root, 0f);
			AddVertex(positions, colors, origin + side, root, 0f);
			AddVertex(positions, colors, mid - midSide, Color.Lerp(root, tip, grass.MidHeightRatio), grass.MidHeightRatio);
			AddVertex(positions, colors, mid + midSide, Color.Lerp(root, tip, grass.MidHeightRatio), grass.MidHeightRatio);
			AddVertex(positions, colors, top, tip, 1f);
			indices.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3, start + 2, start + 4, start + 3 });
		}

		// 꽃대 한 잎과 윗면을 향한 꽃잎 부채꼴
		private static void AddFlower(RorGrassRecipe grass, Vector3 origin, float stem, Color petal, Color root,
			List<Vector3> positions, List<Color32> colors, List<int> indices, Random random)
		{
			Color stemColor = Color.Lerp(root, grass.TipColor, 0.5f);
			AddBlade(grass, origin, Next(random) * Mathf.PI * 2f, stem, grass.BladeWidth * 0.6f, root, stemColor, positions, colors, indices, random);

			Vector3 center = origin + Vector3.up * stem;
			float radius = grass.FlowerDiameter * 0.5f;
			float tilt = (Next(random) * 2f - 1f) * 0.35f;
			int start = positions.Count;
			AddVertex(positions, colors, center + Vector3.up * (radius * 0.15f), Color.Lerp(petal, Color.white, 0.35f), 1f);
			for (int i = 0; i < grass.PetalCount; i++)
			{
				float angle = i * Mathf.PI * 2f / grass.PetalCount;
				Vector3 rim = new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * tilt, Mathf.Sin(angle) * radius);
				AddVertex(positions, colors, center + rim, petal, 1f);
			}
			for (int i = 0; i < grass.PetalCount; i++)
				indices.AddRange(new[] { start, start + 1 + i, start + 1 + (i + 1) % grass.PetalCount });
		}

		private static void AddVertex(List<Vector3> positions, List<Color32> colors, Vector3 position, Color color, float alpha)
		{
			positions.Add(position);
			color.a = alpha;
			colors.Add(color);
		}

		private static Color Jitter(Color color, float amount, Random random)
		{
			float scale = 1f + (Next(random) * 2f - 1f) * amount;
			return new Color(Mathf.Clamp01(color.r * scale), Mathf.Clamp01(color.g * scale), Mathf.Clamp01(color.b * scale));
		}

		private static float Next(Random random) => (float)random.NextDouble();

		private static Vector2 InsideDisc(Random random)
		{
			float angle = Next(random) * Mathf.PI * 2f;
			float radius = Mathf.Sqrt(Next(random));
			return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
		}

		private static Material GrassMaterial(string folder)
		{
			string path = folder + "/Grass.mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(GRASS_SHADER)
				?? throw new InvalidOperationException("Missing grass shader " + GRASS_SHADER);
			if (material == null)
			{
				material = new Material(shader) { name = "Grass" };
				AssetDatabase.CreateAsset(material, path);
			}
			material.shader = shader;
			EditorUtility.SetDirty(material);
			return material;
		}

		private static void AddChunk(Transform parent, string name, Mesh mesh, Material material)
		{
			Transform part = AddChild(parent, name);
			part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.lightProbeUsage = LightProbeUsage.Off;
			renderer.receiveShadows = true;
		}

		private static void RemoveStaleMeshes(string folder, HashSet<string> used)
		{
			foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { folder }))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				if (used.Contains(Path.GetFileNameWithoutExtension(path)) == false)
					AssetDatabase.DeleteAsset(path);
			}
		}

		private static Transform AddChild(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}

		private static string EnsureFolder(string parent, string name)
		{
			string path = parent + "/" + name;
			if (AssetDatabase.IsValidFolder(path) == false)
				AssetDatabase.CreateFolder(parent, name);
			return path;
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
	}
}
