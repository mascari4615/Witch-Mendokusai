#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private const string Folder = "Assets/_WitchMendokusai/Domain/World/Stage/LabForestValley";
		private const string Forest = "Assets/_WitchMendokusai/Domain/World/Stage/1003_Forest/Art/";
		private const string WmRoot = "Assets/_WitchMendokusai/";
		private const string ScenePath = Folder + "/LabForestValley.unity";
		private const string Generated = Folder + "/Baked";
		private const string JELLY_OUTLINE_PASS = "JellyOutline";
		private enum SurfaceKind { Ground = 0, Grass = 1, Water = 2, Soil = 3, Slate = 4, Canopy = 5, Bark = 6, Turf = 7 }

		private readonly List<LabForestLook.Surface> surfaces = new();
		private readonly List<GameObject> finishingDetails = new();
		private readonly Dictionary<(Material, int), Material> treeMaterials = new();
		private readonly System.Random random = new(76109);

		[MenuItem("WM/Previews/Rebuild Lab Forest Valley")]
		public static void Rebuild()
		{
			if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
				return;
			new LabForestSceneBuilder().Build();
		}

		private void Build()
		{
			EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			if (AssetDatabase.IsValidFolder(Generated) == false)
				AssetDatabase.CreateFolder(Folder, "Baked");

			Texture2D meadowTexture = Grain("Meadow grain", 2);
			Texture2D dirtTexture = Grain("Packed trail grain", 11);
			Texture2D stoneTexture = Grain("Slate grain", 33);
			Material meadow = Surface("Meadow", meadowTexture, SurfaceKind.Ground, 0.54f, 0.39f);
			Material oldMeadow = Surface("WM meadow reference", Load<Texture2D>(Forest + "Grass004_deep48b.png"), SurfaceKind.Ground, 0.84f, 0.53f);
			Material dirt = Surface("Packed ochre soil", dirtTexture, SurfaceKind.Soil, 0.94f, 0.42f);
			Material oldDirt = Surface("WM trail reference", Load<Texture2D>(Forest + "Forest_Ground103_path.png"), SurfaceKind.Ground, 1f, 0.56f);
			Material stone = Surface("Blue slate and moss", stoneTexture, SurfaceKind.Slate, 0.82f, 0.52f);
			Material oldStone = Surface("WM rock reference", Load<Texture2D>(Forest + "Forest_RockBaseMap.png"), SurfaceKind.Ground, 0.93f, 0.58f);
			Material blades = Surface("Meadow leaf blades", meadowTexture, SurfaceKind.Grass, 0.34f, 0.45f);
			Material turf = Surface("Fine trail turf", meadowTexture, SurfaceKind.Turf, .19f, .45f);
			Material oldBlades = Surface("WM grass reference", Load<Texture2D>(Forest + "Grass004_deep48b.png"), SurfaceKind.Grass, 0.58f, 0.55f);
			Material water = Surface("River", Texture2D.whiteTexture, SurfaceKind.Water, 0f, 0.57f);
			Material oldWater = Surface("WM river reference", Texture2D.whiteTexture, SurfaceKind.Water, 0f, 0.57f);
			Material contact = Save(new Material(Shader.Find("WM/Preview/Lab Forest Contact")), "Contact shade");

			Transform terrain = Group("Ground and valley");
			Geometry land = Land();
			MeshRenderer ground = SceneMesh(terrain, "Walkable terrain", land, oldMeadow, meadow);
			MeshCollider collider = ground.gameObject.AddComponent<MeshCollider>();
			collider.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
			MeshRenderer path = SceneMesh(terrain, "Worn forest path", Trail(), oldDirt, dirt);
			path.shadowCastingMode = ShadowCastingMode.Off;
			for (int i = 0; i < 4; ++i)
				SceneMesh(terrain, $"Ridge {i + 1}", Ridge(i), oldMeadow, meadow).shadowCastingMode = ShadowCastingMode.Off;
			SceneMesh(terrain, "River", River(), oldWater, water).shadowCastingMode = ShadowCastingMode.Off;

			Transform vegetation = Group("Woodland and understory");
			Material crown = Surface("Layered crown leaves", Texture2D.whiteTexture, SurfaceKind.Canopy, 0f, .43f);
			Material bark = Surface("Broadleaf bark", stoneTexture, SurfaceKind.Bark, .62f, .50f);
			ScatterTrees(vegetation, crown, bark);
			BuildUnderstory(vegetation, crown);
			ScatterGrass(vegetation, land, oldBlades, blades, turf);
			BuildFarBankCanopy(vegetation, land, crown, bark);
			Geometry contacts = new Geometry();
			Transform masonry = Group("Slate retaining wall and outcrops");
			BuildStonework(masonry, contacts, oldStone, stone);
			BuildFarBankCliffs(masonry, stone, crown);
			MeshRenderer shadows = SceneMesh(terrain, "Local contact shadows", contacts, contact, contact);
			shadows.shadowCastingMode = ShadowCastingMode.Off;
			finishingDetails.Add(shadows.gameObject);

			GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(
				WmRoot + "Domain/NPC/Human/Yawn/Mesh/Ver2/Yawn2.fbx"));
			character.name = "Yawn (existing scale reference)";
			Transform walker = NormalizeCharacter(character);

			Light sun = new GameObject("Sun · late morning").AddComponent<Light>();
			sun.type = LightType.Directional;
			sun.transform.rotation = Quaternion.Euler(34f, 131f, 0f);
			sun.shadowBias = 0.10f;
			sun.shadowNormalBias = 0.20f;
			sun.shadowResolution = LightShadowResolution.High;
			sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.High;

			Camera camera = new GameObject("Play Camera").AddComponent<Camera>();
			camera.tag = "MainCamera";
			camera.nearClipPlane = 0.12f;
			camera.farClipPlane = 490f;
			camera.fieldOfView = 52f;
			camera.allowHDR = true;
			camera.allowMSAA = true;
			UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
			cameraData.renderPostProcessing = true;
			cameraData.requiresDepthOption = CameraOverrideOption.On;
			cameraData.requiresColorOption = CameraOverrideOption.On;
			GameObject controller = new GameObject("Forest Walk");
			LabForestLook look = controller.AddComponent<LabForestLook>();
			Volume exposure = CreateExposure();
			Material sky = Save(new Material(Shader.Find("WM/Preview/Lab Forest Sky")), "Clear late morning");
			sky.SetColor("_Zenith", RGB(42, 132, 209));
			sky.SetColor("_Horizon", RGB(152, 195, 227));
			sky.SetVector("_SunDirection", -sun.transform.forward);
			EditorUtility.SetDirty(sky);
			look.Configure(sun, Load<Material>(WmRoot + "Core/Resources/SkyboxGradient.mat"), sky, exposure, CreateStagePipeline(), surfaces.ToArray(), finishingDetails.ToArray());
			controller.AddComponent<LabForestWalk>().Configure(collider, walker, camera, look);
			EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
			AssetDatabase.SaveAssets();
			Debug.Log($"Lab forest preview saved at {ScenePath}. Material comparisons: {surfaces.Count}.");
		}

		// WM/Jelly Toon opaque parts (3D monster sprout and face) draw their outline only through a RenderObjects feature (LightMode JellyOutline).
		// The stage renderer drops the world renderer's features, so it copies those from the world renderer (settings stay in that one asset).
		private static List<RenderObjects> JellyOutlineFeatures(UniversalRendererData renderer, UniversalRendererData world)
		{
			List<RenderObjects> copies = new();
			UnityEngine.Object[] existing = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(renderer));
			foreach (ScriptableRendererFeature feature in world.rendererFeatures)
			{
				RenderObjects worldOutline = feature as RenderObjects;
				if (worldOutline == null || worldOutline.settings.filterSettings.PassNames.Contains(JELLY_OUTLINE_PASS) == false)
					continue;
				RenderObjects copy = existing.OfType<RenderObjects>().FirstOrDefault(candidate => candidate.name == worldOutline.name);
				if (copy == null)
				{
					copy = ScriptableObject.CreateInstance<RenderObjects>();
					AssetDatabase.AddObjectToAsset(copy, renderer);
				}
				EditorUtility.CopySerialized(worldOutline, copy);
				copy.name = worldOutline.name;
				copies.Add(copy);
			}
			return copies;
		}

		private static UniversalRenderPipelineAsset CreateStagePipeline()
		{
			UniversalRenderPipelineAsset source = Load<UniversalRenderPipelineAsset>("Assets/Settings/URP_High.asset");
			UniversalRendererData renderer = UnityEngine.Object.Instantiate((UniversalRendererData)source.rendererDataList[0]);
			renderer.rendererFeatures.Clear();
			renderer.copyDepthMode = CopyDepthMode.AfterOpaques;
			renderer = Save(renderer, "Forest daylight renderer");

			ScreenSpaceAmbientOcclusion occlusion = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(renderer))
				.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
			if (occlusion == null)
			{
				occlusion = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
				occlusion.name = "Forest ground-truth occlusion";
				AssetDatabase.AddObjectToAsset(occlusion, renderer);
			}
			renderer.rendererFeatures.Add(occlusion);
			renderer.rendererFeatures.AddRange(JellyOutlineFeatures(renderer, (UniversalRendererData)source.rendererDataList[0]));

			SerializedObject rendererSettings = new SerializedObject(renderer);
			SerializedProperty featureMap = rendererSettings.FindProperty("m_RendererFeatureMap");
			featureMap.arraySize = renderer.rendererFeatures.Count;
			for (int i = 0; i < renderer.rendererFeatures.Count; i++)
			{
				if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[i], out _, out long featureId) == false)
					throw new InvalidOperationException($"The forest renderer feature {renderer.rendererFeatures[i].name} has no asset file ID.");
				featureMap.GetArrayElementAtIndex(i).longValue = featureId;
			}
			rendererSettings.ApplyModifiedPropertiesWithoutUndo();
			renderer.SetDirty();
			EditorUtility.SetDirty(renderer);

			UniversalRenderPipelineAsset pipeline = UnityEngine.Object.Instantiate(source);
			SerializedObject serialized = new SerializedObject(pipeline);
			SerializedProperty rendererList = serialized.FindProperty("m_RendererDataList");
			rendererList.arraySize = 1;
			rendererList.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
			serialized.FindProperty("m_DefaultRendererIndex").intValue = 0;
			serialized.FindProperty("m_OpaqueDownsampling").enumValueIndex = (int)Downsampling.None;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			pipeline.mainLightShadowmapResolution = 4096;
			pipeline.shadowDistance = 84f;
			pipeline.shadowCascadeCount = 4;
			pipeline.cascade4Split = new Vector3(.10f, .24f, .47f);
			pipeline.cascadeBorder = .22f;
			pipeline.supportsCameraDepthTexture = true;
			pipeline.supportsCameraOpaqueTexture = true;
			return Save(pipeline, "Forest daylight pipeline");
		}

		private static Volume CreateExposure()
		{
			const string path = Generated + "/Daylight exposure.asset";
			VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
			if (profile == null)
			{
				profile = ScriptableObject.CreateInstance<VolumeProfile>();
				AssetDatabase.CreateAsset(profile, path);
			}
			ColorAdjustments adjustments = VolumeOverride<ColorAdjustments>(profile);
			adjustments.postExposure.Override(.38f);
			Tonemapping tone = VolumeOverride<Tonemapping>(profile);
			tone.mode.Override(TonemappingMode.Neutral);
			Bloom bloom = VolumeOverride<Bloom>(profile);
			bloom.threshold.Override(1.10f);
			bloom.intensity.Override(.22f);
			bloom.scatter.Override(.59f);
			ScreenSpaceAmbientOcclusionVolumeOverride occlusion = VolumeOverride<ScreenSpaceAmbientOcclusionVolumeOverride>(profile);
			occlusion.mode = ScreenSpaceAmbientOcclusionMode.GTAO;
			occlusion.intensity = .54f;
			occlusion.radius = .48f;
			occlusion.directLightingStrength = .10f;
			occlusion.falloffDistance = 56f;
			occlusion.SetAllOverridesTo(true);
			EditorUtility.SetDirty(profile);
			Volume volume = new GameObject("Forest daylight volume").AddComponent<Volume>();
			volume.isGlobal = true;
			volume.priority = 50;
			volume.sharedProfile = profile;
			return volume;
		}

		private static T VolumeOverride<T>(VolumeProfile profile) where T : VolumeComponent
		{
			if (profile.TryGet(out T component) == false)
			{
				component = profile.Add<T>();
				AssetDatabase.AddObjectToAsset(component, profile);
			}

			EditorUtility.SetDirty(component);
			return component;
		}

		private static Transform NormalizeCharacter(GameObject character)
		{
			Animator animator = character.GetComponentInChildren<Animator>();
			if (animator)
			{
				animator.runtimeAnimatorController = Load<RuntimeAnimatorController>(WmRoot + "Domain/NPC/Human/Yawn/Mesh/Ver1/Yawn.controller");
				animator.applyRootMotion = false;
			}
			Renderer[] renderers = character.GetComponentsInChildren<Renderer>();
			Bounds bounds = renderers[0].bounds;
			foreach (Renderer renderer in renderers)
				bounds.Encapsulate(renderer.bounds);
			if (bounds.size.y > 0.01f)
			{
				float scale = 1.48f / bounds.size.y;
				character.transform.localScale = Vector3.one * scale;
				Transform model = character.transform;
				GameObject scaleReference = new GameObject("Walker");
				model.SetParent(scaleReference.transform, true);
				model.localPosition = Vector3.down * (bounds.min.y * scale);
				return scaleReference.transform;
			}
			return character.transform;
		}

		private static T Load<T>(string path) where T : UnityEngine.Object
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);
			if (asset == null)
				throw new FileNotFoundException($"Missing preview dependency: {path}");
			return asset;
		}

		private static T Save<T>(T value, string name) where T : UnityEngine.Object
		{
			string extension = value is Material ? "mat" : "asset";
			string path = $"{Generated}/{name}.{extension}";
			T existing = AssetDatabase.LoadAssetAtPath<T>(path);
			value.name = name;
			if (existing)
			{
				EditorUtility.CopySerialized(value, existing);
				EditorUtility.SetDirty(existing);
				UnityEngine.Object.DestroyImmediate(value);
				return existing;
			}
			AssetDatabase.CreateAsset(value, path);
			return value;
		}

		private static Material Surface(string name, Texture2D texture, SurfaceKind kind, float wash, float fill)
		{
			Material material = new Material(Shader.Find("WM/Preview/Lab Forest Surface"));
			material.SetTexture("_BaseMap", texture);
			material.SetFloat("_SurfaceType", (int)kind);
			material.SetFloat("_Wash", wash);
			material.SetFloat("_Fill", fill);
			bool baseline = name.StartsWith("WM ", StringComparison.Ordinal);
			material.SetFloat("_ReferenceLook", baseline ? 1f : 0f);
			material.SetFloat("_PigmentMix", baseline && kind != SurfaceKind.Water ? .52f : 1f);
			if (kind == SurfaceKind.Water && baseline == false)
				material.renderQueue = (int)RenderQueue.Transparent;
			material.SetVector("_FillTint", baseline ? new Vector4(.98f, 1.01f, 1.05f, 1f) : new Vector4(.78f, 1.02f, 1.21f, 1f));
			return Save(material, name);
		}

		private MeshRenderer SceneMesh(Transform parent, string name, Geometry geometry, Material original, Material improved)
		{
			GameObject item = new GameObject(name);
			item.transform.SetParent(parent, false);
			item.AddComponent<MeshFilter>().sharedMesh = Save(geometry.ToMesh(), name);
			MeshRenderer renderer = item.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = improved;
			surfaces.Add(new LabForestLook.Surface(renderer, new[] {original}, new[] {improved}));
			return renderer;
		}

		private static Transform Group(string name) => new GameObject(name).transform;

		private static Texture2D Grain(string name, int seed)
		{
			const int size = 128;
			Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true);
			Color32[] pixels = new Color32[size * size];
			for (int z = 0; z < size; ++z)
			for (int x = 0; x < size; ++x)
			{
				float u = x / (float)(size - 1) * Mathf.PI * 2f;
				float v = z / (float)(size - 1) * Mathf.PI * 2f;
				float large = Mathf.PerlinNoise(seed + Mathf.Cos(u) * 2 + Mathf.Sin(v) * 1.2f,
					seed * .73f + Mathf.Sin(u) * 2 + Mathf.Cos(v) * 1.2f);
				float fine = Mathf.PerlinNoise(seed + Mathf.Cos(u) * 10 + Mathf.Sin(v) * 5,
					seed * .37f + Mathf.Sin(u) * 10 + Mathf.Cos(v) * 5);
				float layers = .5f + .5f * Mathf.Sin(v * 6f + 3.1f * Mathf.Sin(u) + fine * 5f);
				int value = Mathf.RoundToInt(151f + large * 69f + fine * 32f - layers * (seed == 33 ? 32f : 14f));
				pixels[z * size + x] = RGB(value, value, value);
			}
			texture.SetPixels32(pixels);
			texture.Apply();
			texture.anisoLevel = 4;
			return Save(texture, name);
		}

		private static Color32 RGB(int r, int g, int b, byte alpha = 255) => new((byte)r, (byte)g, (byte)b, alpha);
		private static float Noise(float x, float z) => Mathf.PerlinNoise(x + 8.2f, z + 17.3f);
		private float Range(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

		private sealed class Geometry
		{
			private readonly List<Vector3> vertices = new();
			private readonly List<Vector2> uv = new();
			private readonly List<Color32> colors = new();
			public readonly List<int> Indices = new();

			public float VertexHeight(int index) => vertices[index].y;

			public int Add(Vector3 point, Color32 color, Vector2 coord)
			{
				int index = vertices.Count;
				vertices.Add(point);
				uv.Add(coord);
				colors.Add(color);
				return index;
			}

			public void Face(int a, int b, int c)
			{
				Indices.Add(a);
				Indices.Add(b);
				Indices.Add(c);
			}

			public void Quad(int a, int b, int c, int d)
			{
				Face(a, b, c);
				Face(c, b, d);
			}

			public Mesh ToMesh()
			{
				Mesh mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
				mesh.SetVertices(vertices);
				mesh.SetUVs(0, uv);
				mesh.SetColors(colors);
				mesh.SetTriangles(Indices, 0);
				mesh.RecalculateNormals();
				mesh.RecalculateBounds();
				return mesh;
			}
		}
	}
}
#endif
