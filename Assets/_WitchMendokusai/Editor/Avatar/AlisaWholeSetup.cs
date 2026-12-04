using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 알리사 전신 모델 (Tripo 전신 + 뼈대 + 동작, 덮개 얼굴) 을 게임에 쓸 수 있게 한 번에 맞춤. 다시 돌려도 같은 결과 (멱등)
	/// 순서: 텍스처 설정, 모델 가져오기 설정 (동작 이름과 반복), 재질 셋, 컨트롤러, 프리팹, PlayerAvatarModels 칸
	/// </summary>
	public static class AlisaWholeSetup
	{
		private const string DIR = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/Whole/";
		private const string FBX_PATH = DIR + "AlisaWhole.fbx";
		private const string TEXTURE_PATH = DIR + "AlisaWhole_BaseColor.jpg";
		private const string CONTROLLER_PATH = DIR + "AlisaWhole.controller";
		private const string PREFAB_PATH = DIR + "AlisaWhole.prefab";
		private const string MATERIAL_DIR = DIR + "Materials/";
		private const string TOON_SOURCE_MATERIAL = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/Tripo/Materials/AlisaTripo_toon.mat";
		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		private const string ENTRY_ID = "alisa_whole";
		private const string ENTRY_NAME = "알리사 전신";
		private const string CLIP_PREFIX = "Armature|";
		private const string HEAD_BONE = "Head";
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;
		private const float FACE_OUTLINE_WIDTH = 0f;
		// 덮개 피부색 보정. 정점 색은 텍스처 피부보다 붉고 밝게 보여 (게임 조명에서 잰 비율), 곱해서 몸 피부와 맞춤
		private static readonly Color FACE_PATCH_TINT = new(0.77f, 0.86f, 1f, 1f);

		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		[MenuItem("WM/Avatar/Setup Alisa Whole")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			AssetDatabase.Refresh();
			ImportTexture();
			Material body = MakeMaterial("AlisaWhole_Body", true, false, log);
			Material patch = MakeMaterial("AlisaWhole_FacePatch", false, true, log, FACE_PATCH_TINT);
			Material stroke = MakeMaterial("AlisaWhole_FaceStroke", false, true, log);
			ImportModel(body, patch, stroke, log);
			AnimatorController controller = AvatarSetupCommon.BuildController(CONTROLLER_PATH, FBX_PATH, log);
			GameObject prefab = BuildPrefab(controller, log);
			RegisterEntry(prefab, log);
			AssetDatabase.SaveAssets();
			// 컨트롤러를 지웠다 다시 만들어서 메모리에 있던 프리팹의 참조가 끊김. 디스크에서 다시 읽어 붙임
			AssetDatabase.ImportAsset(PREFAB_PATH, ImportAssetOptions.ForceUpdate);
			return log.ToString();
		}

		private static void ImportTexture()
		{
			TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(TEXTURE_PATH);
			importer.textureType = TextureImporterType.Default;
			importer.sRGBTexture = true;
			importer.mipmapEnabled = true;
			importer.filterMode = FilterMode.Bilinear;
			importer.anisoLevel = 4;
			importer.maxTextureSize = 2048;
			importer.SaveAndReimport();
		}

		// 몸은 기존 알리사 툰 재질 (외곽선, 그림자 색) 을 복사해 텍스처만 바꿈. 얼굴 덮개는 텍스처 없이 정점 색, 외곽선 없음
		private static Material MakeMaterial(string materialName, bool isBody, bool useVertexColor, StringBuilder log, Color? tint = null)
		{
			string path = MATERIAL_DIR + materialName + ".mat";
			if (AssetDatabase.IsValidFolder(MATERIAL_DIR.TrimEnd('/')) == false)
				AssetDatabase.CreateFolder(DIR.TrimEnd('/'), "Materials");
			Material source = AssetDatabase.LoadAssetAtPath<Material>(TOON_SOURCE_MATERIAL);
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
			{
				material = new Material(source);
				AssetDatabase.CreateAsset(material, path);
			}
			else
				material.CopyPropertiesFromMaterial(source);
			material.name = materialName;
			if (isBody)
				material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH));
			else
			{
				material.SetTexture("_BaseMap", null);
				material.SetFloat("_OutlineWidth", FACE_OUTLINE_WIDTH);
			}
			if (tint.HasValue)
				material.SetColor("_BaseColor", tint.Value);
			if (useVertexColor)
				material.EnableKeyword("_VERTEXCOLOR");
			else
				material.DisableKeyword("_VERTEXCOLOR");
			material.SetFloat("_VertexColor", useVertexColor ? 1f : 0f);
			EditorUtility.SetDirty(material);
			log.Append("mat " + materialName + "; ");
			return material;
		}

		private static void ImportModel(Material body, Material patch, Material stroke, StringBuilder log)
		{
			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(FBX_PATH);
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = true;
			importer.optimizeGameObjects = false;
			importer.animationType = ModelImporterAnimationType.Generic;
			// 아바타가 없으면 Animator 가 뼈를 못 찾아 컨트롤러가 붙어도 돌지 않음
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.importAnimation = true;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
			importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
			importer.RemoveRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Alisa_Body"));
			importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Alisa_Body"), body);
			importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Alisa_Face_Patch"), patch);
			importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Alisa_Face_Stroke"), stroke);
			importer.SaveAndReimport();

			// 동작: 이름이 Armature| 로 시작하는 것만 (블렌더가 같이 구운 Key| 블렌드셰이프 동작은 뺌). 접두어를 떼고 반복 여부를 정함
			AvatarSetupCommon.NameClips(importer, CLIP_PREFIX, LOOPING_CLIPS, log);
			importer.SaveAndReimport();
		}

		private static AvatarFaceDriver.ShapeWeight Shape(string shapeName, float weight = 1f) => new(shapeName, weight);

		// 표정표. 이름은 블렌더에서 만든 블렌드셰이프. 값은 프리팹에 저장돼 인스펙터에서 손볼 수 있음
		private static AvatarFaceDriver.Preset[] BuildPresets() => new[]
		{
			new AvatarFaceDriver.Preset(AvatarExpression.Neutral),
			new AvatarFaceDriver.Preset(AvatarExpression.Happy, Shape("Eye_Happy"), Shape("Brow_Smile"), Shape("Mouth_Smile")),
			new AvatarFaceDriver.Preset(AvatarExpression.Joy, Shape("Eye_Happy"), Shape("Brow_Up", 0.5f), Shape("Mouth_Laugh")),
			new AvatarFaceDriver.Preset(AvatarExpression.Determined, Shape("Eye_Angry", 0.7f), Shape("Brow_Angry", 0.8f)),
			new AvatarFaceDriver.Preset(AvatarExpression.Hurt, Shape("Eye_Closed"), Shape("Brow_Sad", 0.8f), Shape("Mouth_Open", 0.5f)),
			new AvatarFaceDriver.Preset(AvatarExpression.Surprised, Shape("Eye_Wide"), Shape("Brow_Up"), Shape("Mouth_O")),
			new AvatarFaceDriver.Preset(AvatarExpression.Sad, Shape("Eye_Sad"), Shape("Brow_Sad"), Shape("Mouth_Frown")),
		};

		private static SerializedProperty Back(SerializedProperty parent, string propertyName) => AvatarSetupCommon.Back(parent, propertyName);

		private static void WriteFaceDriver(AvatarFaceDriver driver, SkinnedMeshRenderer[] overlays, Renderer bodyRenderer)
		{
			SerializedObject serialized = new(driver);
			SerializedProperty overlayList = serialized.FindProperty("overlays");
			overlayList.arraySize = overlays.Length;
			for (int index = 0; index < overlays.Length; index++)
				overlayList.GetArrayElementAtIndex(index).objectReferenceValue = overlays[index];
			serialized.FindProperty("bodyRenderer").objectReferenceValue = bodyRenderer;
			string[] suppress = { "Eye_Happy", "Eye_Closed" };
			SerializedProperty suppressList = serialized.FindProperty("blinkSuppressShapeNames");
			suppressList.arraySize = suppress.Length;
			for (int index = 0; index < suppress.Length; index++)
				suppressList.GetArrayElementAtIndex(index).stringValue = suppress[index];
			AvatarFaceDriver.Preset[] presets = BuildPresets();
			SerializedProperty presetList = serialized.FindProperty("presets");
			presetList.arraySize = presets.Length;
			for (int presetIndex = 0; presetIndex < presets.Length; presetIndex++)
			{
				SerializedProperty presetProperty = presetList.GetArrayElementAtIndex(presetIndex);
				Back(presetProperty, "Expression").enumValueIndex = (int)presets[presetIndex].Expression;
				SerializedProperty weightList = Back(presetProperty, "Weights");
				weightList.arraySize = presets[presetIndex].Weights.Length;
				for (int weightIndex = 0; weightIndex < presets[presetIndex].Weights.Length; weightIndex++)
				{
					SerializedProperty weightProperty = weightList.GetArrayElementAtIndex(weightIndex);
					Back(weightProperty, "ShapeName").stringValue = presets[presetIndex].Weights[weightIndex].ShapeName;
					Back(weightProperty, "Weight").floatValue = presets[presetIndex].Weights[weightIndex].Weight;
				}
			}
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static GameObject BuildPrefab(AnimatorController controller, StringBuilder log)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = "AlisaWhole";
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

				SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				SkinnedMeshRenderer bodySkin = skins.First(skin => skin.name == "Alisa_Body");
				SkinnedMeshRenderer[] overlays = new[] { "Alisa_FaceEyes", "Alisa_FaceBrows", "Alisa_FaceMouth" }
					.Select(overlayName => skins.First(skin => skin.name == overlayName)).ToArray();
				foreach (SkinnedMeshRenderer overlay in overlays)
					overlay.enabled = false;

				AvatarFaceDriver face = instance.GetComponent<AvatarFaceDriver>();
				if (face == null)
					face = instance.AddComponent<AvatarFaceDriver>();
				WriteFaceDriver(face, overlays, bodySkin);
				AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
				if (reaction == null)
					reaction = instance.AddComponent<AvatarReactionDriver>();
				SerializedObject reactionSerialized = new(reaction);
				reactionSerialized.FindProperty("animator").objectReferenceValue = animator;
				reactionSerialized.FindProperty("face").objectReferenceValue = face;
				reactionSerialized.ApplyModifiedPropertiesWithoutUndo();

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, PREFAB_PATH);
				log.Append("prefab " + PREFAB_PATH + " bodyMaterials=" + string.Join(",", bodySkin.sharedMaterials.Select(material => material == null ? "null" : material.name)) + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}

		private static void RegisterEntry(GameObject prefab, StringBuilder log) =>
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, ENTRY_ID, ENTRY_NAME, prefab, HEAD_BONE, HAT_WIDTH_RATIO, HAT_SINK_RATIO, log);
	}
}
