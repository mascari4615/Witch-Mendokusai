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
	/// 검댕이 치비 (수리 텍스처 몸 + 정점 색 눈 부품 10개와 기호 3개 + 뼈대 + 동작 8종) 를 에디터로 가져옴. TimetoChibiSetup 과 같은 꼴
	/// 모델, 재질, 컨트롤러, 프리팹, 얼굴 구동자 (AvatarFaceVectorDriver, 표정표 LOOKS), PlayerAvatarModels 등록까지 한 번. 다시 돌려도 같은 결과 (멱등)
	/// 검댕이는 후드 안 어둠이 얼굴이라 눈썹, 입, 마스크 판이 없음 (faceMask 와 maskedParts 는 비움)
	/// 눈은 열린 모양 다섯 (normal, narrow, sad, happy, x) 의 좌우. 깜빡임 키 (Blink_33, Blink_66, Blink_85) 는 normal, narrow, sad 에만 있고,
	/// narrow 와 sad 는 모양이 이미 눈꺼풀 닫힘을 담고 있어 표정표의 닫힘 정도는 0 (그 위에 깜빡임만 얹음)
	/// 표정 일곱 칸은 enum 을 늘리지 않고 매핑: 중립과 놀람은 normal, 기쁨은 ^, 환희는 ^ 와 반짝이, 결의는 narrow, 아픔은 X 와 땀, 슬픔은 sad 와 눈물
	/// 재질: 몸은 FBX 의 재질 이름과 상관없이 Geomdaengi_Body (WM/Toon Surface + 수리 텍스처), 이름이 FaceVC 인 (빛을 안 받고 빛나는) 부품 재질은 Geomdaengi_FaceVC (WM/Vertex Color Unlit)
	/// 몸 얼굴이 구워진 옛 텍스처 (geomdaengi_basecolor.jpg) 는 더 이 도구가 쓰지 않음. BakedChibiSetup 은 얼굴 부품 캐릭터를 맡음
	/// </summary>
	public static class GeomdaengiChibiSetup
	{
		public const string DIR = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/Geomdaengi/";
		public const string FBX_PATH = DIR + "GeomdaengiChibiRig.fbx";
		public const string PREFAB_PATH = DIR + "GeomdaengiChibiRig.prefab";
		public const string ENTRY_ID = "geomdaengi_chibi";
		private const string TEXTURE_PATH = DIR + "geomdaengi_basecolor_clean.png";
		private const string MATERIAL_DIR = DIR + "Materials/";
		private const string BODY_MATERIAL_PATH = MATERIAL_DIR + "Geomdaengi_Body.mat";
		private const string FACE_MATERIAL_PATH = MATERIAL_DIR + "Geomdaengi_FaceVC.mat";
		private const string CONTROLLER_PATH = DIR + "geomdaengiChibiRig.controller";
		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		private const string ENTRY_NAME = "검댕이 치비";
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;
		private const string FACE_MATERIAL_NAME = "FaceVC";
		private const string CLIP_PREFIX = "Armature|";
		private const string BODY_SHADER_NAME = "WM/Toon Surface";
		private const string FACE_SHADER_NAME = "WM/Vertex Color Unlit";
		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		// 얼굴 구동자 연결 값. 부품 이름은 FBX 의 렌더러 이름 (R 이 캐릭터 오른쪽, L 이 왼쪽)
		private const string BODY_NODE = "Body";
		private const string HEAD_BONE = "Head";
		private static readonly string[] EYE_NODES = { "GR_normal", "GL_normal", "GR_narrow", "GL_narrow", "GR_sad", "GL_sad" };
		private static readonly AvatarSetupCommon.LidKeySpec[] LID_KEYS =
		{
			new("Blink_33", 0.33f), new("Blink_66", 0.66f), new("Blink_85", 0.85f),
		};
		private static readonly AvatarSetupCommon.LookSpec[] LOOKS =
		{
			new(AvatarExpression.Neutral, 0f, "GR_normal", "GL_normal"),
			new(AvatarExpression.Happy, 0f, "GR_happy", "GL_happy"),
			new(AvatarExpression.Joy, 0f, "GR_happy", "GL_happy", "Sym_sparkle"),
			new(AvatarExpression.Determined, 0f, "GR_narrow", "GL_narrow"),
			new(AvatarExpression.Hurt, 0f, "GR_x", "GL_x", "Sym_sweat"),
			new(AvatarExpression.Surprised, 0f, "GR_normal", "GL_normal"),
			new(AvatarExpression.Sad, 0f, "GR_sad", "GL_sad", "Sym_tear"),
		};

		[MenuItem("WM/Avatar/Setup Geomdaengi Chibi")]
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
			AssetDatabase.SaveAssets();
			ImportModel(body, face, log);
			AnimatorController controller = AvatarSetupCommon.BuildController(CONTROLLER_PATH, FBX_PATH, log);
			GameObject prefab = BuildPrefab(controller, log);
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, ENTRY_ID, ENTRY_NAME, prefab, HEAD_BONE, HAT_WIDTH_RATIO, HAT_SINK_RATIO, log);
			AssetDatabase.SaveAssets();
			AssetDatabase.ImportAsset(PREFAB_PATH, ImportAssetOptions.ForceUpdate);
			return log.ToString();
		}

		// 몸 텍스처는 사용자가 승인한 수리본 (구운 눈을 지운 것). 색 그림이라 sRGB, 압축 없이 원본 그대로 (2048 정사각)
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
			importer.userData = AvatarOutlineNormalImporter.MARKER;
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

		private static GameObject BuildPrefab(AnimatorController controller, StringBuilder log)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = Path.GetFileNameWithoutExtension(PREFAB_PATH);
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				if (instance.GetComponentsInChildren<Transform>(true).Any(node => node.name == HEAD_BONE) == false)
					throw new InvalidOperationException("FBX 에 머리뼈가 없음: " + HEAD_BONE);
				AvatarFaceVectorDriver face = instance.GetComponent<AvatarFaceVectorDriver>();
				if (face == null)
					face = instance.AddComponent<AvatarFaceVectorDriver>();
				SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				AvatarSetupCommon.WriteFaceDriver(face, skins, BODY_NODE, EYE_NODES, LID_KEYS, LOOKS, null, Array.Empty<SkinnedMeshRenderer>(), log);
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
