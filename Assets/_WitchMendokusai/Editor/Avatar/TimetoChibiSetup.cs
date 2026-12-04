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
	/// 티메토 치비 (수리 텍스처 몸 + 정점 색 얼굴 부품 29개 + 뼈대 + 동작 8종) 를 에디터로 가져옴. 실험 1 범위: 모델과 재질과 프리팹까지.
	/// 얼굴 구동자 (표정표, 깜빡임) 와 PlayerAvatarModels 등록은 아직 없음. 다시 돌려도 같은 결과 (멱등)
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
		private const string CONTROLLER_PATH = DIR + "TimetoChibiRig.controller";
		private const string FACE_MATERIAL_NAME = "FaceVC";
		private const string CLIP_PREFIX = "Armature|";
		private const string BODY_SHADER_NAME = "Universal Render Pipeline/Unlit";
		private const string FACE_SHADER_NAME = "WM/Vertex Color Unlit";
		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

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
			AssetDatabase.SaveAssets();
			ImportModel(body, face, log);
			AnimatorController controller = AvatarSetupCommon.BuildController(CONTROLLER_PATH, FBX_PATH, log);
			BuildPrefab(controller, log);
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

		private static void BuildPrefab(AnimatorController controller, StringBuilder log)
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
				PrefabUtility.SaveAsPrefabAsset(instance, PREFAB_PATH);
				log.Append("prefab " + PREFAB_PATH + "; ");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}
	}
}
