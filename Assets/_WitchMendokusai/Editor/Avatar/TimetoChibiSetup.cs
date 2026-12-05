using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 티메토 치비 (수리 텍스처 몸 + 정점 색 얼굴 부품 29개 + 뼈대 + 동작 8종) 를 에디터로 가져옴. 모델, 재질, 프리팹, 얼굴 구동자 (AvatarFaceVectorDriver, 표정표 LOOKS) 까지.
	/// PlayerAvatarModels 등록은 아직 없음. 다시 돌려도 같은 결과 (멱등)
	/// 눈썹은 앞머리 위로 나오도록 전용 재질 (Timeto_BrowVC) 과 얼굴 앞 마스크 판 (머리뼈 아래, AvatarFaceStencilSetup) 을 붙임
	/// 재질: 몸은 FBX 의 재질 이름과 상관없이 Timeto_Body (URP Unlit + 수리 텍스처), 이름이 FaceVC 인 부품 재질은 Timeto_FaceVC (WM/Vertex Color Unlit)
	/// 가져오기 설정은 AlisaChibiSetup 과 같되 블렌드셰이프를 켬 (눈 깜빡임 키 Blink_33, Blink_66, Blink_85)
	/// </summary>
	public static class TimetoChibiSetup
	{
		public const string DIR = "Assets/_WitchMendokusai/Domain/Doll/Impl/TimetoDummy/Model3D/ChibiRig/";
		public const string FBX_PATH = DIR + "TimetoChibiRig.fbx";
		public const string PREFAB_PATH = DIR + "TimetoChibiRig.prefab";
		private const string TEXTURE_PATH = DIR + "timeto_basecolor_clean.png";
		private const string MATERIAL_DIR = DIR + "Materials/";
		private const string BODY_MATERIAL_PATH = MATERIAL_DIR + "Timeto_Body.mat";
		private const string FACE_MATERIAL_PATH = MATERIAL_DIR + "Timeto_FaceVC.mat";
		private const string BROW_MATERIAL_PATH = MATERIAL_DIR + "Timeto_BrowVC.mat";
		private const string MASK_MATERIAL_PATH = MATERIAL_DIR + "Timeto_FaceStencilMask.mat";
		private const string MASK_MESH_PATH = DIR + "FaceStencilPlate.asset";
		private const string CONTROLLER_PATH = DIR + "TimetoChibiRig.controller";
		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		private const string ENTRY_ID = "timeto_chibi";
		private const string ENTRY_NAME = "티메토 치비";
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;
		private const string FACE_MATERIAL_NAME = "FaceVC";
		private const string CLIP_PREFIX = "Armature|";
		private const string BODY_SHADER_NAME = "Universal Render Pipeline/Unlit";
		private const string FACE_SHADER_NAME = "WM/Vertex Color Unlit";
		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		// 얼굴 구동자 연결 값. 부품 이름은 FBX 의 렌더러 이름
		private const string BODY_NODE = "Body";
		private const string HEAD_BONE = "Head";
		private const string BROW_PREFIX = "Brow_";
		private static readonly string[] EYE_NODES = { "Eye_R_mesh", "Eye_L_mesh" };
		private static readonly (string shapeName, float closure)[] LID_KEYS = { ("Blink_33", 0.33f), ("Blink_66", 0.66f), ("Blink_85", 0.85f) };
		private static readonly (AvatarExpression expression, float lidClosure, string[] parts)[] LOOKS =
		{
			(AvatarExpression.Neutral, 0f, new[] { "Eye_R_mesh", "Eye_L_mesh", "VMouth_cat" }),
			(AvatarExpression.Happy, 0f, new[] { "Happy_R", "Happy_L", "Brow_arch_R", "Brow_arch_L", "VMouth_cat" }),
			(AvatarExpression.Joy, 0f, new[] { "Happy_R", "Happy_L", "Brow_raised_R", "Brow_raised_L", "VMouth_laugh", "Sparkles" }),
			(AvatarExpression.Determined, 0.30f, new[] { "Eye_R_mesh", "Eye_L_mesh", "Brow_angry_R", "Brow_angry_L", "VMouth_flat" }),
			(AvatarExpression.Hurt, 0f, new[] { "XEye_R", "XEye_L", "Brow_sad_R", "Brow_sad_L", "VMouth_wavy", "Sweat" }),
			(AvatarExpression.Surprised, 0f, new[] { "Eye_R_mesh", "Eye_L_mesh", "Brow_raised_R", "Brow_raised_L", "VMouth_o" }),
			(AvatarExpression.Sad, 0.35f, new[] { "Eye_R_mesh", "Eye_L_mesh", "Brow_sad_R", "Brow_sad_L", "VMouth_frown", "Tear" }),
		};

		[MenuItem("WM/Avatar/Setup Timeto Chibi")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			AssetDatabase.Refresh();
			ImportTexture(log);
			Material body = EnsureMaterial(BODY_MATERIAL_PATH, BODY_SHADER_NAME, log);
			body.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH));
			EditorUtility.SetDirty(body);
			Material face = EnsureMaterial(FACE_MATERIAL_PATH, FACE_SHADER_NAME, log);
			Material brow = EnsureMaterial(BROW_MATERIAL_PATH, FACE_SHADER_NAME, log);
			AvatarFaceStencilSetup.ConfigureBrowMaterial(brow);
			Material mask = EnsureMaterial(MASK_MATERIAL_PATH, AvatarFaceStencilSetup.MASK_SHADER_NAME, log);
			AvatarFaceStencilSetup.ConfigureMaskMaterial(mask);
			AssetDatabase.SaveAssets();
			ImportModel(body, face, log);
			AnimatorController controller = AvatarSetupCommon.BuildController(CONTROLLER_PATH, FBX_PATH, log);
			GameObject prefab = BuildPrefab(controller, brow, mask, log);
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, ENTRY_ID, ENTRY_NAME, prefab, HEAD_BONE, HAT_WIDTH_RATIO, HAT_SINK_RATIO, log);
			AssetDatabase.SaveAssets();
			AssetDatabase.ImportAsset(PREFAB_PATH, ImportAssetOptions.ForceUpdate);
			return log.ToString();
		}

		// 몸 텍스처는 사용자가 승인한 수리본. 색 그림이라 sRGB, 압축 없이 원본 그대로 (2048 정사각)
		private static void ImportTexture(StringBuilder log)
		{
			TextureImporter importer = AssetImporter.GetAtPath(TEXTURE_PATH) as TextureImporter;
			if (importer == null)
				throw new InvalidOperationException("수리 텍스처가 없음: " + TEXTURE_PATH);
			importer.textureType = TextureImporterType.Default;
			importer.sRGBTexture = true;
			importer.alphaSource = TextureImporterAlphaSource.FromInput;
			importer.mipmapEnabled = true;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.filterMode = FilterMode.Bilinear;
			importer.textureCompression = TextureImporterCompression.Uncompressed;
			importer.maxTextureSize = 2048;
			importer.SaveAndReimport();
			log.Append("texture " + TEXTURE_PATH + "; ");
		}

		private static Material EnsureMaterial(string path, string shaderName, StringBuilder log)
		{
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
			EditorUtility.SetDirty(material);
			log.Append("material " + path + " shader=" + shaderName + "; ");
			return material;
		}

		private static void ImportModel(Material body, Material face, StringBuilder log)
		{
			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(FBX_PATH);
			if (importer == null)
				throw new InvalidOperationException("모델이 없음: " + FBX_PATH);
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = true;
			importer.optimizeGameObjects = false;
			importer.preserveHierarchy = true;
			importer.bakeAxisConversion = false;
			importer.animationType = ModelImporterAnimationType.Generic;
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.importAnimation = true;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
			importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);

			int faceMapped = 0;
			int bodyMapped = 0;
			foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(FBX_PATH))
			{
				if (asset is not Material embedded)
					continue;
				bool isFace = embedded.name == FACE_MATERIAL_NAME;
				AssetImporter.SourceAssetIdentifier source = new(typeof(Material), embedded.name);
				importer.RemoveRemap(source);
				importer.AddRemap(source, isFace ? face : body);
				if (isFace)
					faceMapped++;
				else
					bodyMapped++;
			}
			log.Append("materials face=" + faceMapped + " body=" + bodyMapped + "; ");
			importer.SaveAndReimport();

			AvatarSetupCommon.NameClips(importer, CLIP_PREFIX, LOOPING_CLIPS, log);
			importer.SaveAndReimport();
		}

		private static SkinnedMeshRenderer FindSkin(SkinnedMeshRenderer[] skins, string nodeName)
		{
			SkinnedMeshRenderer found = skins.FirstOrDefault(skin => skin.name == nodeName);
			if (found == null)
				throw new InvalidOperationException("FBX 에 렌더러가 없음: " + nodeName);
			return found;
		}

		// 부품은 몸을 뺀 렌더러 전부 (FBX 는 켜짐 상태를 못 넘기므로 구동자가 시작할 때 모두 끔). 표정표는 LOOKS
		private static void WriteFaceDriver(AvatarFaceVectorDriver driver, SkinnedMeshRenderer[] skins, SkinnedMeshRenderer[] brows, Renderer faceMask, StringBuilder log)
		{
			SkinnedMeshRenderer body = FindSkin(skins, BODY_NODE);
			SkinnedMeshRenderer[] partSkins = skins.Where(skin => skin != body).ToArray();
			SerializedObject serialized = new(driver);
			SerializedProperty partList = serialized.FindProperty("parts");
			partList.arraySize = partSkins.Length;
			for (int index = 0; index < partSkins.Length; index++)
				partList.GetArrayElementAtIndex(index).objectReferenceValue = partSkins[index];
			SerializedProperty eyeList = serialized.FindProperty("eyes");
			eyeList.arraySize = EYE_NODES.Length;
			for (int index = 0; index < EYE_NODES.Length; index++)
				eyeList.GetArrayElementAtIndex(index).objectReferenceValue = FindSkin(skins, EYE_NODES[index]);
			SerializedProperty keyList = serialized.FindProperty("lidKeys");
			keyList.arraySize = LID_KEYS.Length;
			for (int index = 0; index < LID_KEYS.Length; index++)
			{
				SerializedProperty key = keyList.GetArrayElementAtIndex(index);
				AvatarSetupCommon.Back(key, "ShapeName").stringValue = LID_KEYS[index].shapeName;
				AvatarSetupCommon.Back(key, "Closure").floatValue = LID_KEYS[index].closure;
			}
			SerializedProperty lookList = serialized.FindProperty("looks");
			lookList.arraySize = LOOKS.Length;
			for (int lookIndex = 0; lookIndex < LOOKS.Length; lookIndex++)
			{
				SerializedProperty look = lookList.GetArrayElementAtIndex(lookIndex);
				AvatarSetupCommon.Back(look, "Expression").enumValueIndex = (int)LOOKS[lookIndex].expression;
				AvatarSetupCommon.Back(look, "LidClosure").floatValue = LOOKS[lookIndex].lidClosure;
				SerializedProperty visible = AvatarSetupCommon.Back(look, "VisibleParts");
				visible.arraySize = LOOKS[lookIndex].parts.Length;
				for (int partIndex = 0; partIndex < LOOKS[lookIndex].parts.Length; partIndex++)
					visible.GetArrayElementAtIndex(partIndex).objectReferenceValue = FindSkin(skins, LOOKS[lookIndex].parts[partIndex]);
			}
			serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
			serialized.FindProperty("faceMask").objectReferenceValue = faceMask;
			SerializedProperty maskedList = serialized.FindProperty("maskedParts");
			maskedList.arraySize = brows.Length;
			for (int index = 0; index < brows.Length; index++)
				maskedList.GetArrayElementAtIndex(index).objectReferenceValue = brows[index];
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("face driver parts=" + partSkins.Length + " looks=" + LOOKS.Length + "; ");
		}

		private static GameObject BuildPrefab(AnimatorController controller, Material browMaterial, Material maskMaterial, StringBuilder log)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = "TimetoChibiRig";
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				AvatarFaceVectorDriver face = instance.GetComponent<AvatarFaceVectorDriver>();
				if (face == null)
					face = instance.AddComponent<AvatarFaceVectorDriver>();
				SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				Transform head = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(node => node.name == HEAD_BONE);
				if (head == null)
					throw new InvalidOperationException("FBX 에 머리뼈가 없음: " + HEAD_BONE);
				SkinnedMeshRenderer[] brows = skins.Where(skin => skin.name.StartsWith(BROW_PREFIX, StringComparison.Ordinal)).ToArray();
				MeshRenderer plate = AvatarFaceStencilSetup.Attach(instance, head, brows, browMaterial, maskMaterial, MASK_MESH_PATH, AvatarFaceStencilSetup.DEFAULT_WIDTH_MARGIN, AvatarFaceStencilSetup.DEFAULT_HEIGHT_MARGIN, log);
				WriteFaceDriver(face, skins, brows, plate, log);
				AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
				if (reaction == null)
					reaction = instance.AddComponent<AvatarReactionDriver>();
				SerializedObject reactionSerialized = new(reaction);
				reactionSerialized.FindProperty("animator").objectReferenceValue = animator;
				reactionSerialized.FindProperty("face").objectReferenceValue = face;
				reactionSerialized.ApplyModifiedPropertiesWithoutUndo();
				GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, PREFAB_PATH);
				log.Append("prefab " + PREFAB_PATH + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}
	}
}
