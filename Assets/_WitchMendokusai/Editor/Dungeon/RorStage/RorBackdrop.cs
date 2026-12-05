using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	// 원경 능선 띠와 먼 대형 구조물을 scenery 아래에 굽는다. 굽기가 풀 뒤에 호출
	// 충돌과 그림자 없음. 재질은 WM/RorBackdrop, 층마다 하나 (바램 비율이 다름)
	public static class RorBackdrop
	{
		private const string BACKDROP_FOLDER = "Backdrop";
		private const string BACKDROP_SHADER = "Assets/_WitchMendokusai/Domain/World/Stage/RorBackdrop.shader";

		public static void Populate(Transform scenery, IRorStageField field, RorStageRecipe recipe, string artFolder)
		{
			RorBackdropRecipe backdrop = recipe.Backdrop;
			if (backdrop.Ridges.Length == 0 && backdrop.Props.Length == 0 && backdrop.Masses.Length == 0 && backdrop.Forests.Length == 0 && backdrop.Falls.Length == 0)
				return;

			string folder = EnsureFolder(artFolder, BACKDROP_FOLDER);
			Transform root = AddChild(scenery, recipe.StageName + " backdrop");
			HashSet<string> usedMeshes = new();
			Vector3 lightDirection = Quaternion.Euler(recipe.Atmosphere.SunPitch, recipe.Atmosphere.SunYaw, 0f) * Vector3.forward;
			foreach (RorBackdropRidge ridge in backdrop.Ridges)
			{
				string meshName = "Ridge_" + ridge.Name;
				Mesh mesh = SaveMesh(BuildRidge(backdrop, ridge, meshName), folder + "/" + meshName + ".asset");
				usedMeshes.Add(meshName);
				Material material = BackdropMaterial(folder + "/" + meshName + ".mat", recipe, Color.white, ridge.Haze, lightDirection, backdrop.LightStrength);
				AddPart(root, ridge.Name, mesh, material, Vector3.zero, Quaternion.identity);
			}
			foreach (RorBackdropProp prop in backdrop.Props)
			{
				string meshName = "Prop_" + prop.Name;
				Mesh built = RorPropMeshes.Build(prop.Shape, prop.Seed, prop.Size, prop.Damage, meshName);
				Mesh mesh = SaveMesh(built, folder + "/" + meshName + ".asset");
				usedMeshes.Add(meshName);
				Material material = BackdropMaterial(folder + "/" + meshName + ".mat", recipe, prop.Tint, prop.Haze, lightDirection, backdrop.LightStrength);
				float angle = prop.Polar.x * Mathf.Deg2Rad;
				Vector3 position = new(backdrop.Center.x + Mathf.Cos(angle) * prop.Polar.y, prop.BaseHeight, backdrop.Center.y + Mathf.Sin(angle) * prop.Polar.y);
				Vector3 toCenter = new(backdrop.Center.x - position.x, 0f, backdrop.Center.y - position.z);
				Quaternion rotation = Quaternion.LookRotation(toCenter) * Quaternion.Euler(0f, prop.Yaw, 0f);
				AddPart(root, prop.Name, mesh, material, position, rotation);
			}
			foreach (RorBackdropMass mass in backdrop.Masses)
			{
				string meshName = "Mass_" + mass.Name;
				Mesh mesh = SaveMesh(RorBackdropMassMesh.Build(backdrop, mass, meshName), folder + "/" + meshName + ".asset");
				usedMeshes.Add(meshName);
				Material material = BackdropMaterial(folder + "/" + meshName + ".mat", recipe, Color.white, mass.Haze, lightDirection, backdrop.LightStrength);
				AddPart(root, mass.Name, mesh, material, Vector3.zero, Quaternion.identity);
			}
			foreach (RorBackdropForest forest in backdrop.Forests)
			{
				string meshName = "Forest_" + forest.Name;
				Mesh mesh = SaveMesh(BuildForest(backdrop, forest, meshName), folder + "/" + meshName + ".asset");
				usedMeshes.Add(meshName);
				Material material = BackdropMaterial(folder + "/" + meshName + ".mat", recipe, Color.white, forest.Haze, lightDirection, backdrop.LightStrength);
				AddPart(root, forest.Name, mesh, material, Vector3.zero, Quaternion.identity);
			}
			foreach (RorBackdropFall fall in backdrop.Falls)
			{
				string meshName = "Fall_" + fall.Name;
				Mesh mesh = SaveMesh(BuildFall(backdrop, fall, meshName), folder + "/" + meshName + ".asset");
				usedMeshes.Add(meshName);
				Material material = BackdropMaterial(folder + "/" + meshName + ".mat", recipe, Color.white, fall.Haze, lightDirection, 0f);
				AddPart(root, fall.Name, mesh, material, Vector3.zero, Quaternion.identity);
			}
			RemoveStaleMeshes(folder, usedMeshes);
		}

		// 각도마다 높이를 잡음으로 정하고 세로로 지층 띠 색을 입힌 띠 메시
		private static Mesh BuildRidge(RorBackdropRecipe backdrop, RorBackdropRidge ridge, string name)
		{
			int columns = ridge.Segments + 1;
			int rows = Mathf.Max(1, ridge.StrataRows);
			bool closed = ridge.Arc.y >= 360f;
			List<Vector3> positions = new();
			List<Color32> colors = new();
			List<int> indices = new();
			float arcStart = ridge.Arc.x - ridge.Arc.y * 0.5f;
			for (int column = 0; column < columns; column++)
			{
				float t = column / (float)ridge.Segments;
				float degrees = arcStart + ridge.Arc.y * t;
				float radians = degrees * Mathf.Deg2Rad;
				float height = RidgeHeight(ridge, degrees, closed ? 1f : EdgeFalloff(t));
				for (int row = 0; row <= rows; row++)
				{
					float v = row / (float)rows;
					float y = Mathf.Lerp(ridge.BaseHeight, height, v);
					float distance = ridge.Distance + (y - ridge.BaseHeight) * ridge.Lean;
					positions.Add(new Vector3(backdrop.Center.x + Mathf.Cos(radians) * distance, y, backdrop.Center.y + Mathf.Sin(radians) * distance));
					colors.Add(StrataColor(ridge, row, rows, degrees));
				}
			}
			for (int column = 0; column < columns - 1; column++)
			{
				for (int row = 0; row < rows; row++)
				{
					int a = column * (rows + 1) + row;
					int b = a + 1;
					int c = a + rows + 1;
					int d = c + 1;
					indices.AddRange(new[] { a, c, b, b, c, d });
				}
			}
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		// 원뿔 단을 쌓은 침엽수 여러 그루를 한 메시로. 뿌리는 어둡고 끝은 밝은 정점 색
		private static Mesh BuildForest(RorBackdropRecipe backdrop, RorBackdropForest forest, string name)
		{
			System.Random random = new(forest.Seed);
			List<Vector3> positions = new();
			List<Color32> colors = new();
			List<int> indices = new();
			int sides = Mathf.Max(3, forest.Sides);
			int tiers = Mathf.Max(1, forest.Tiers);
			float arcStart = forest.Arc.x - forest.Arc.y * 0.5f;
			for (int tree = 0; tree < forest.Count; tree++)
			{
				float degrees = arcStart + forest.Arc.y * (float)random.NextDouble();
				float radians = degrees * Mathf.Deg2Rad;
				float distance = forest.Distance.x + forest.Distance.y * ((float)random.NextDouble() * 2f - 1f);
				float height = Mathf.Lerp(forest.Height.x, forest.Height.y, (float)random.NextDouble());
				float radius = height * forest.WidthRatio * 0.5f;
				Vector3 root = new(backdrop.Center.x + Mathf.Cos(radians) * distance, forest.BaseHeight, backdrop.Center.y + Mathf.Sin(radians) * distance);
				float tierHeight = height / (tiers + 0.5f);
				float turn = (float)random.NextDouble() * Mathf.PI;
				for (int tier = 0; tier < tiers; tier++)
				{
					float level = tier / (float)tiers;
					float baseY = root.y + height * level * 0.92f;
					float ringRadius = radius * (1f - level * 0.78f) * (0.85f + 0.3f * (float)random.NextDouble());
					float apexY = baseY + tierHeight * 2.1f;
					int start = positions.Count;
					for (int side = 0; side < sides; side++)
					{
						float around = turn + side * Mathf.PI * 2f / sides;
						float wobble = 0.8f + 0.4f * (float)random.NextDouble();
						positions.Add(new Vector3(root.x + Mathf.Cos(around) * ringRadius * wobble, baseY, root.z + Mathf.Sin(around) * ringRadius * wobble));
						colors.Add(PineColor(forest, level, 0f));
					}
					positions.Add(new Vector3(root.x, apexY, root.z));
					colors.Add(PineColor(forest, level, 1f));
					for (int side = 0; side < sides; side++)
						indices.AddRange(new[] { start + side, start + sides, start + (side + 1) % sides });
				}
			}
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static Color32 PineColor(RorBackdropForest forest, float level, float tip)
			=> Color.Lerp(forest.RootColor, forest.TipColor, Mathf.Clamp01(level * 0.6f + tip * 0.4f));

		// 위가 좁고 아래가 넓은 세로 띠. 위는 밝고 아래는 물보라색으로 퍼짐
		private static Mesh BuildFall(RorBackdropRecipe backdrop, RorBackdropFall fall, string name)
		{
			const int ACROSS = 6;
			const int DOWN = 12;
			float radians = fall.Polar.x * Mathf.Deg2Rad;
			Vector3 center = new(backdrop.Center.x + Mathf.Cos(radians) * fall.Polar.y, 0f, backdrop.Center.y + Mathf.Sin(radians) * fall.Polar.y);
			Vector3 tangent = new(-Mathf.Sin(radians), 0f, Mathf.Cos(radians));
			List<Vector3> positions = new();
			List<Color32> colors = new();
			List<int> indices = new();
			System.Random random = new(fall.Seed);
			for (int row = 0; row <= DOWN; row++)
			{
				float v = row / (float)DOWN;
				float y = Mathf.Lerp(fall.Heights.x, fall.Heights.y, v);
				float width = Mathf.Lerp(fall.Width.x, fall.Width.y, v);
				for (int column = 0; column <= ACROSS; column++)
				{
					float u = column / (float)ACROSS - 0.5f;
					float sway = ((float)random.NextDouble() - 0.5f) * width * 0.08f;
					positions.Add(center + tangent * (u * width + sway) + Vector3.up * y);
					float edge = 1f - Mathf.Abs(u) * 1.2f;
					Color color = Color.Lerp(fall.TopColor, fall.BottomColor, v);
					colors.Add(new Color(color.r * edge, color.g * edge, color.b * edge));
				}
			}
			for (int row = 0; row < DOWN; row++)
			{
				for (int column = 0; column < ACROSS; column++)
				{
					int a = row * (ACROSS + 1) + column;
					int b = a + 1;
					int c = a + ACROSS + 1;
					int d = c + 1;
					indices.AddRange(new[] { a, c, b, b, c, d });
				}
			}
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static float RidgeHeight(RorBackdropRidge ridge, float degrees, float falloff)
		{
			float scale = 1f / Mathf.Max(0.01f, ridge.NoiseDegrees);
			float noise = 0f;
			float amplitude = 1f;
			float total = 0f;
			for (int octave = 0; octave < 3; octave++)
			{
				float frequency = Mathf.Pow(2f, octave);
				noise += Mathf.PerlinNoise(degrees * scale * frequency + ridge.Seed * 13.1f, 0.37f + octave) * amplitude;
				total += amplitude;
				amplitude *= 0.5f;
			}
			float value = Mathf.Clamp01(noise / total);
			if (ridge.TerraceSteps > 0)
			{
				float scaled = value * ridge.TerraceSteps;
				float step = Mathf.Floor(scaled);
				float fraction = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((scaled - step) / Mathf.Max(0.001f, ridge.TerraceSoftness)));
				value = (step + fraction) / ridge.TerraceSteps;
			}
			return Mathf.Lerp(ridge.BaseHeight, Mathf.Lerp(ridge.Height.x, ridge.Height.y, value), falloff);
		}

		// 호의 양 끝이 바닥으로 내려앉는 비율
		private static float EdgeFalloff(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.12f));

		private static Color32 StrataColor(RorBackdropRidge ridge, int row, int rows, float degrees)
		{
			float v = row / (float)rows;
			Color rock = Color.Lerp(ridge.RockDark, ridge.RockLight, Mathf.SmoothStep(0f, 1f, v));
			float band = Mathf.PerlinNoise(row * 3.1f + ridge.Seed * 7f, 0.5f + degrees * 0.002f) - 0.5f;
			float tone = 1f + band * 2f * ridge.StrataContrast;
			rock = new Color(Mathf.Clamp01(rock.r * tone), Mathf.Clamp01(rock.g * tone), Mathf.Clamp01(rock.b * tone));
			float crown = row == rows ? 1f : row == rows - 1 ? 0.5f : 0f;
			rock = Color.Lerp(rock, new Color(ridge.Moss.r, ridge.Moss.g, ridge.Moss.b), ridge.Moss.a * crown);
			return rock;
		}

		private static Material BackdropMaterial(string path, RorStageRecipe recipe, Color tint, float haze, Vector3 lightDirection, float lightStrength)
		{
			Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(BACKDROP_SHADER)
				?? throw new InvalidOperationException("Missing backdrop shader " + BACKDROP_SHADER);
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
			{
				material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
				AssetDatabase.CreateAsset(material, path);
			}
			material.shader = shader;
			material.SetColor("_Tint", tint);
			material.SetColor("_HazeColor", recipe.Atmosphere.HorizonColor);
			material.SetFloat("_Haze", haze);
			material.SetVector("_SunDir", new Vector4(lightDirection.x, lightDirection.y, lightDirection.z, 0f));
			material.SetFloat("_LightStrength", lightStrength);
			EditorUtility.SetDirty(material);
			return material;
		}

		private static void AddPart(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation)
		{
			Transform part = AddChild(parent, name);
			part.localPosition = position;
			part.localRotation = rotation;
			part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.lightProbeUsage = LightProbeUsage.Off;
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
