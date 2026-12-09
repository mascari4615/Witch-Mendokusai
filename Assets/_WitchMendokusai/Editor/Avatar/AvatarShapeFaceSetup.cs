using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 벡터 얼굴 부품 (Blender 내보내기: memo facearch tools/head_face_export.py) 을 치비 프리팹에 붙임. 다시 돌려도 같은 결과 (멱등)
	/// 캐릭터 (AvatarFaceCharacters 표) 폴더의 Face/&lt;Name&gt;Face.fbx 가 있으면 붙음. 메시 이름의 층 (mask, sclera, iris ...) 이 재질을 정함. 캐릭터마다 메뉴 한 줄, 파일이 없으면 이유를 대며 멈춤
	/// 1. 모델 가져오기: 리그와 같은 축과 크기. 삼각형 순서가 곧 칠하는 순서라 메시 최적화를 끔
	/// 2. 층마다 재질: 그리기 순서와 스텐실 (눈알 층은 눈구멍 안에서만, 아래 눈꺼풀 선은 홍채 위에서만)
	/// 3. 프리팹: 부품을 Head 뼈 아래 Face 노드 (몸의 바인드 포즈) 에 놓음. 렌더러는 꺼 둠. 구운 얼굴 (AvatarFaceStatic) 을 AvatarFaceShapeDriver 로 갈고 반응과 눈물 구동자를 다시 이음
	/// 4. 표정표: 얼굴 FBX 가 가진 키로 12 표정의 키 이름을 다시 정함 (AvatarFaceLooks). 없는 키의 표정은 기본 얼굴
	/// </summary>
	public static class AvatarShapeFaceSetup
	{
		private const string FACE_FOLDER = "Face/";
		private const string FACE_OBJECT_NAME = "Face";
		private const string PART_SHADER_NAME = "WM/Avatar Face Part";
		private const string MASK_SHADER_NAME = "WM/Face Stencil Mask";
		private const string HEAD_BONE = "Head";
		// 불투명 바로 뒤 (투명 구간의 맨 앞). 효과 (2930 이상) 보다 뒤로 가면 효과를 뚫고 얼굴이 보임
		private const int FIRST_QUEUE = 2501;
		// 스텐실 비트. 1 은 눈썹 마스크 (다른 캐릭터) 가 씀
		private const int HOLE_BIT = 2;
		private const int IRIS_BIT = 4;
		// 아래 눈꺼풀 선의 폭 (내보내기의 uv0.x 단위). head_face_export.py 의 LINE_WIDTH, LINE_SOFT 와 같은 값
		private const float LINE_WIDTH = 3.4f;
		private const float LINE_SOFT = 0.8f;
		private const float BOUNDS_MARGIN_RATIO = 0.25f;
		// 눈을 다 감으면 끄는 층
		private static readonly string[] EYEBALL_LAYERS = { "sclera", "iris", "pupil", "highlight", "line" };

		private sealed class Layer
		{
			public string Name;
			public int StencilRef;
			public int ReadMask = 255;
			public int WriteMask = 255;
			public CompareFunction Compare = CompareFunction.Always;
			public UnityEngine.Rendering.StencilOp Pass = UnityEngine.Rendering.StencilOp.Keep;
		}

		// 그리는 순서대로. 눈물 (3000) 보다 앞
		private static readonly Layer[] LAYERS =
		{
			new() { Name = "mask", StencilRef = HOLE_BIT, WriteMask = HOLE_BIT },
			new() { Name = "sclera", StencilRef = HOLE_BIT, ReadMask = HOLE_BIT, Compare = CompareFunction.Equal },
			new() { Name = "iris", StencilRef = HOLE_BIT | IRIS_BIT, ReadMask = HOLE_BIT, WriteMask = IRIS_BIT, Compare = CompareFunction.Equal, Pass = UnityEngine.Rendering.StencilOp.Replace },
			new() { Name = "pupil", StencilRef = HOLE_BIT, ReadMask = HOLE_BIT, Compare = CompareFunction.Equal },
			new() { Name = "highlight", StencilRef = HOLE_BIT, ReadMask = HOLE_BIT, Compare = CompareFunction.Equal },
			new() { Name = "line", StencilRef = HOLE_BIT | IRIS_BIT, ReadMask = HOLE_BIT | IRIS_BIT, Compare = CompareFunction.Equal },
			new() { Name = "upper_lid" },
			new() { Name = "mouth" },
			new() { Name = "crease" },
			new() { Name = "brow" },
			// 표정 기호 (반짝이, 땀방울, 힘줄, 방울). 얼굴 위에 떠 있는 납작한 색 도형, 스텐실 없이 맨 마지막
			new() { Name = "symbol" },
		};

		[MenuItem("WM/Avatar/Setup Shape Face (Ring)")]
		private static void RunRingFromMenu() => RunFromMenu(AvatarFaceCharacters.Ring);

		[MenuItem("WM/Avatar/Setup Shape Face (Yon)")]
		private static void RunYonFromMenu() => RunFromMenu(AvatarFaceCharacters.Yon);

		[MenuItem("WM/Avatar/Setup Shape Face (Alisa)")]
		private static void RunAlisaFromMenu() => RunFromMenu(AvatarFaceCharacters.Alisa);

		[MenuItem("WM/Avatar/Setup Shape Face (Timeto)")]
		private static void RunTimetoFromMenu() => RunFromMenu(AvatarFaceCharacters.Timeto);

		private static void RunFromMenu(AvatarFaceCharacter character)
		{
			if (TryRun(character, out string message))
				Debug.Log(message);
			else
				Debug.LogWarning(message);
		}

		/// <summary> 링의 프리팹은 다시 만들지 않고 얼굴 부품과 눈물만 다시 붙임 </summary>
		public static string RunRing()
		{
			TryRun(AvatarFaceCharacters.Ring, out string message);
			return message;
		}

		/// <summary>
		/// 캐릭터의 프리팹은 다시 만들지 않고 얼굴 부품과 눈물 (구워져 있으면) 만 다시 붙임.
		/// 파일이 모자라거나 리그에 옛 얼굴 구동자가 있으면 아무 자산도 만들지 않고 이유를 message 에 담아 false
		/// </summary>
		public static bool TryRun(AvatarFaceCharacter character, out string message)
		{
			AssetDatabase.Refresh();
			List<string> blockers = character.Blockers();
			if (blockers.Count > 0)
			{
				message = "[face " + character.Id + "] 중단, 아무것도 만들지 않음: " + string.Join(" / ", blockers);
				return false;
			}
			StringBuilder log = new();
			Apply(character.Folder, character.Id, character.RigPrefabPath, log);
			if (AvatarTearSetup.ApplyIfBaked(character.Folder, character.Id, character.RigPrefabPath, log) == false)
				log.Append("[tear " + character.Id + "] 눈물 파일 없음, 건너뜀 (" + character.TearJsonPath + "); ");
			AssetDatabase.SaveAssets();
			message = log.ToString();
			return true;
		}

		private static string Pascal(string prefix) => char.ToUpper(prefix[0]) + prefix.Substring(1);
		public static string ModelPath(string folder, string prefix) => folder + FACE_FOLDER + Pascal(prefix) + "Face.fbx";
		public static string MaterialPath(string folder, string prefix, string layer) => folder + "Materials/" + Pascal(prefix) + "_Face_" + layer + ".mat";

		/// <summary> 부품 메시 이름 (eye_r_upper_lid, brow_l, mouth) 의 층 </summary>
		public static string LayerOf(string partName) =>
			LAYERS.Select(layer => layer.Name).Single(layer => partName.StartsWith("eye_") ? partName.EndsWith("_" + layer) : partName == layer || partName.StartsWith(layer + "_"));

		/// <summary> 얼굴 부품 파일이 있는 캐릭터면 붙이고 true. 없으면 아무것도 안 하고 false </summary>
		public static bool ApplyIfBaked(string folder, string prefix, string prefabPath, StringBuilder log)
		{
			if (File.Exists(ModelPath(folder, prefix)) == false)
				return false;
			Apply(folder, prefix, prefabPath, log);
			return true;
		}

		public static void Apply(string folder, string prefix, string prefabPath, StringBuilder log)
		{
			log.Append("[face " + prefix + "] ");
			List<(string name, Mesh mesh)> parts = ImportModel(ModelPath(folder, prefix), log);
			Dictionary<string, Material> materials = new();
			for (int order = 0; order < LAYERS.Length; order++)
				materials.Add(LAYERS[order].Name, EnsureMaterial(MaterialPath(folder, prefix, LAYERS[order].Name), LAYERS[order], FIRST_QUEUE + order));
			AssetDatabase.SaveAssets();
			AttachToPrefab(prefabPath, parts, materials, log);
		}

		private static List<(string name, Mesh mesh)> ImportModel(string path, StringBuilder log)
		{
			ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
			if (importer == null)
				throw new InvalidOperationException("얼굴 부품 모델이 없음: " + path);
			// 리그 (BakedChibiSetup.ImportModel) 와 같은 축과 크기. 그래야 몸과 같은 메시 공간
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.bakeAxisConversion = false;
			importer.preserveHierarchy = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importAnimation = false;
			importer.animationType = ModelImporterAnimationType.None;
			importer.materialImportMode = ModelImporterMaterialImportMode.None;
			importer.importBlendShapes = true;
			importer.importBlendShapeNormals = ModelImporterNormals.None;
			importer.importNormals = ModelImporterNormals.None;
			importer.importTangents = ModelImporterTangents.None;
			// 부품 안의 삼각형 순서가 칠하는 순서 (깊이를 안 씀)
			importer.meshOptimizationFlags = 0;
			importer.SaveAndReimport();

			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			List<(string name, Mesh mesh)> parts = new();
			foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
			{
				if (node.TryGetComponent(out SkinnedMeshRenderer skinned))
					parts.Add((node.name, skinned.sharedMesh));
				else if (node.TryGetComponent(out MeshFilter filter))
					parts.Add((node.name, filter.sharedMesh));
			}
			if (parts.Count == 0)
				throw new InvalidOperationException("얼굴 부품 모델에 메시가 없음: " + path);
			log.Append(parts.Count + " parts, " + parts.Sum(part => part.mesh.triangles.Length / 3) + " tris; ");
			return parts;
		}

		private static Material EnsureMaterial(string path, Layer layer, int queue)
		{
			string shaderName = layer.Name == "mask" ? MASK_SHADER_NAME : PART_SHADER_NAME;
			Shader shader = Shader.Find(shaderName);
			if (shader == null)
				throw new InvalidOperationException("셰이더를 못 찾음: " + shaderName);
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				material = new Material(shader);
				AssetDatabase.CreateAsset(material, path);
			}
			else
				material.shader = shader;
			material.renderQueue = queue;
			material.SetFloat("_StencilRef", layer.StencilRef);
			material.SetFloat("_StencilWriteMask", layer.WriteMask);
			if (shaderName == PART_SHADER_NAME)
			{
				material.SetFloat("_StencilReadMask", layer.ReadMask);
				material.SetFloat("_StencilComp", (float)layer.Compare);
				material.SetFloat("_StencilPass", (float)layer.Pass);
				material.SetFloat("_LineWidth", layer.Name == "line" ? LINE_WIDTH : 0f);
				material.SetFloat("_LineSoft", layer.Name == "line" ? LINE_SOFT : 0f);
			}
			EditorUtility.SetDirty(material);
			return material;
		}

		private static void AttachToPrefab(string prefabPath, List<(string name, Mesh mesh)> parts, Dictionary<string, Material> materials, StringBuilder log)
		{
			GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
			try
			{
				Transform head = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == HEAD_BONE);
				SkinnedMeshRenderer body = AvatarTearSetup.FindBody(root, head, AvatarFaceCharacters.BodyMeshNameForPrefab(prefabPath));

				Transform old = head.Find(FACE_OBJECT_NAME);
				if (old != null)
					UnityEngine.Object.DestroyImmediate(old.gameObject);
				Transform face = new GameObject(FACE_OBJECT_NAME).transform;
				face.SetParent(head, false);
				// 바인드 포즈 = 몸 메시 공간 -> 머리뼈 공간. 부품도 몸 메시 공간이라 이 행렬이 곧 로컬 변환
				Matrix4x4 bindPose = body.sharedMesh.bindposes[Array.IndexOf(body.bones, head)];
				face.localPosition = bindPose.GetColumn(3);
				face.localRotation = bindPose.rotation;
				face.localScale = bindPose.lossyScale;

				List<SkinnedMeshRenderer> renderers = new();
				foreach ((string name, Mesh mesh) in parts)
				{
					GameObject partObject = new(name);
					partObject.transform.SetParent(face, false);
					SkinnedMeshRenderer renderer = partObject.AddComponent<SkinnedMeshRenderer>();
					renderer.sharedMesh = mesh;
					renderer.sharedMaterial = materials[LayerOf(name)];
					// 표정 키가 정점을 기본 모양 밖으로 옮기므로 경계에 여유를 둠
					Bounds bounds = mesh.bounds;
					bounds.Expand(bounds.size.magnitude * BOUNDS_MARGIN_RATIO);
					renderer.localBounds = bounds;
					renderer.shadowCastingMode = ShadowCastingMode.Off;
					renderer.receiveShadows = false;
					renderer.lightProbeUsage = LightProbeUsage.Off;
					renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
					renderer.skinnedMotionVectors = false;
					renderer.enabled = false;
					renderers.Add(renderer);
				}

				AvatarFaceShapeDriver driver = root.GetComponent<AvatarFaceShapeDriver>();
				AvatarFaceStatic baked = root.GetComponent<AvatarFaceStatic>();
				if (baked != null)
					UnityEngine.Object.DestroyImmediate(baked, true);
				if (driver == null)
					driver = root.AddComponent<AvatarFaceShapeDriver>();
				SerializedObject serialized = new(driver);
				SerializedProperty list = serialized.FindProperty("parts");
				list.arraySize = renderers.Count;
				for (int i = 0; i < renderers.Count; i++)
					list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
				SkinnedMeshRenderer[] eyeball = renderers.Where(renderer => EYEBALL_LAYERS.Contains(LayerOf(renderer.name))).ToArray();
				SerializedProperty eyeballList = serialized.FindProperty("eyeballParts");
				eyeballList.arraySize = eyeball.Length;
				for (int i = 0; i < eyeball.Length; i++)
					eyeballList.GetArrayElementAtIndex(i).objectReferenceValue = eyeball[i];
				serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
				WriteLooks(serialized, parts.Select(part => part.mesh), log);
				serialized.ApplyModifiedPropertiesWithoutUndo();

				Assign(root.GetComponent<AvatarReactionDriver>(), "face", driver);
				Assign(root.GetComponent<AvatarTearDriver>(), "face", driver);
				PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
				log.Append("prefab; ");
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}

		// 표정표를 얼굴 FBX 의 키로 다시 씀. 모든 표정이 한 줄씩이고 키가 없는 표정은 빈 이름 (기본 얼굴)
		private static void WriteLooks(SerializedObject serialized, IEnumerable<Mesh> meshes, StringBuilder log)
		{
			List<(AvatarExpression expression, string shapeName)> looks = AvatarFaceLooks.Resolve(AvatarFaceLooks.KeyNames(meshes), serialized.FindProperty("blinkShapeName").stringValue, out List<AvatarExpression> missing);
			SerializedProperty list = serialized.FindProperty("looks");
			list.arraySize = looks.Count;
			for (int index = 0; index < looks.Count; index++)
			{
				SerializedProperty look = list.GetArrayElementAtIndex(index);
				AvatarSetupCommon.Back(look, "Expression").enumValueIndex = Array.IndexOf((AvatarExpression[])Enum.GetValues(typeof(AvatarExpression)), looks[index].expression);
				AvatarSetupCommon.Back(look, "ShapeName").stringValue = looks[index].shapeName;
			}
			log.Append("looks " + (looks.Count - missing.Count) + "/" + looks.Count + " (키 없어 기본 얼굴: " + string.Join(", ", missing) + "); ");
		}

		// 눈물 구동자는 눈물이 구워진 캐릭터에만 있음
		private static void Assign(Component component, string field, UnityEngine.Object value)
		{
			if (component == null)
				return;
			SerializedObject serialized = new(component);
			serialized.FindProperty(field).objectReferenceValue = value;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}
	}
}
