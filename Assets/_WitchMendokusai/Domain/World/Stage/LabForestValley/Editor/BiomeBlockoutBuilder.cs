#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private const string BiomeFolder = WmRoot + "Domain/World/Stage/BiomeBlockouts";

		[MenuItem("WM/World/Build Biome Blockouts")]
		public static void BuildBiomeBlockouts()
		{
			if (AssetDatabase.IsValidFolder(BiomeFolder) == false)
				AssetDatabase.CreateFolder(WmRoot + "Domain/World/Stage", "BiomeBlockouts");
			BuildBiome("Grassland", RGB(85, 125, 60), RGB(158, 178, 94), 0);
			BuildBiome("MountainPass", RGB(66, 85, 93), RGB(161, 170, 173), 1);
			BuildBiome("DuneBasin", RGB(151, 104, 69), RGB(217, 178, 113), 2);
			BuildBiome("CourtyardCity", RGB(100, 104, 107), RGB(181, 167, 146), 3);
			AssetDatabase.SaveAssets();
		}

		private static void BuildBiome(string name, Color32 low, Color32 high, int biome)
		{
			string folder = BiomeFolder + "/" + name;
			if (AssetDatabase.IsValidFolder(folder) == false)
				AssetDatabase.CreateFolder(BiomeFolder, name);
			Scene previous = SceneManager.GetActiveScene();
			Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
			SceneManager.SetActiveScene(scene);
			try
			{
				float Elevation(float x, float z)
				{
					float wide = Noise(x * .035f + biome * 5.1f, z * .04f);
					float central = Mathf.Exp(-Mathf.Pow((x - Mathf.Sin(z * .07f) * 13f) / 17f, 2f));
					return biome switch
					{
						0 => 4f * wide + 4f * (1f - central) * Mathf.SmoothStep(0f, 1f, z / 57f),
						1 => z * .075f + 22f * (1f - central) * Mathf.Lerp(.62f, 1.32f, wide),
						2 => 1.4f * wide + 12f * (1f - central * .7f) * Mathf.Pow(.5f + .5f * Mathf.Sin(x * .12f + z * .041f + wide), 2f),
						_ => .15f * wide
					};
				}

				GameObject ground = new GameObject(name + " ground");
				Mesh mesh = Grid(110, 95, -61f, 61f, -18f, 100f, (x, z) =>
				{
					float height = Elevation(x, z);
					float grain = Noise(x * .19f, z * .24f);
					float blend = Mathf.Clamp01(height * (biome == 1 ? .033f : .09f) + grain * .54f);
					Color32 tone = Color32.Lerp(low, high, blend);
					return (height, tone);
				}, 2.8f).ToMesh();
				mesh.name = name + " ground";
				string meshPath = folder + "/Ground.asset";
				Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
				if (savedMesh)
				{
					EditorUtility.CopySerialized(mesh, savedMesh);
					UnityEngine.Object.DestroyImmediate(mesh);
					mesh = savedMesh;
				}
				else
					AssetDatabase.CreateAsset(mesh, meshPath);
				ground.AddComponent<MeshFilter>().sharedMesh = mesh;
				ground.AddComponent<MeshCollider>().sharedMesh = mesh;
				ground.AddComponent<GroundSurface>();
				ground.AddComponent<CameraLiftGround>();
				string materialPath = folder + "/Ground.mat";
				Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
				if (material == null)
				{
					material = new Material(Shader.Find("WM/Preview/Lab Forest Surface"));
					material.SetFloat("_ReferenceLook", 0f);
					material.SetFloat("_Wash", 0f);
					AssetDatabase.CreateAsset(material, materialPath);
				}
				ground.AddComponent<MeshRenderer>().sharedMaterial = material;
				if (biome == 3)
					BuildCityBlocks(folder);

				Light light = new GameObject("Daylight").AddComponent<Light>();
				light.type = LightType.Directional;
				light.transform.rotation = Quaternion.Euler(43f, 135f, 0f);
				light.intensity = 1.25f;
				light.shadows = LightShadows.Soft;
				RenderSettings.sun = light;
				RenderSettings.ambientMode = AmbientMode.Trilight;
				RenderSettings.ambientSkyColor = RGB(147, 172, 196);
				RenderSettings.ambientEquatorColor = RGB(111, 127, 132);
				RenderSettings.ambientGroundColor = RGB(84, 88, 81);
				Camera camera = new GameObject("Blockout camera").AddComponent<Camera>();
				camera.tag = "MainCamera";
				camera.transform.position = new Vector3(0f, Elevation(0f, -8f) + 4f, -8f);
				camera.transform.LookAt(new Vector3(5f, Elevation(5f, 37f) + 2f, 37f));
				camera.fieldOfView = 52f;
				if (EditorSceneManager.SaveScene(scene, folder + "/" + name + ".unity") == false)
					throw new InvalidOperationException("Could not save biome blockout: " + name);
			}
			finally
			{
				EditorSceneManager.CloseScene(scene, true);
				if (previous.isLoaded)
					SceneManager.SetActiveScene(previous);
			}
		}

		private static void BuildCityBlocks(string folder)
		{
			string path = folder + "/Masonry.mat";
			Material masonry = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (masonry == null)
			{
				masonry = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.69f, .58f, .48f) };
				AssetDatabase.CreateAsset(masonry, path);
			}
			for (int side = -1; side <= 1; side += 2)
			for (int row = 0; row < 5; row++)
			{
				float height = 6f + (row * 3 + side + 6) % 5;
				GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
				block.name = "Courtyard building mass";
				block.transform.position = new Vector3(side * (row == 2 ? 16f : 10f), height * .5f, 5f + row * 13f);
				block.transform.localScale = new Vector3(8f, height, 9f);
				block.GetComponent<MeshRenderer>().sharedMaterial = masonry;
			}
		}
	}
}
#endif
