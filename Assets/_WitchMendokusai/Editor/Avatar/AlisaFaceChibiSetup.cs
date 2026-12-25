using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 알리사의 새 3D 얼굴판 치비 (정점 색 몸 + 뼈대 + 동작 8종 + 얼굴 부품 FBX) 를 Avatars3D/Alisa/ 폴더에 만듦. 옛 텍스처판 (AlisaChibiSetup, Impl/Alisa/Model3D/ChibiRig, 플레이어 목록의 alisa_chibi) 은 건드리지 않고 나란히 둠
	/// 순서: 모델 가져오기 설정 (재질을 기존 치비 toon 재질에 연결, 동작 이름과 반복), 컨트롤러, 프리팹 (구운 얼굴 자리표시 + 반응 구동자 + 포니테일과 치마 흔들림), 얼굴 부품과 눈물 붙이기
	/// PlayerAvatarModels 에는 옛 알리사 (alisa_chibi) 옆에 한 칸 더 (alisa_face_chibi) 올림, 교체가 아님. 기본 선택과 옛 칸은 그대로. 옛 알리사를 대체할지는 사용자 판정 전이고 크기 1.22 (옛 칸과 같은 값) 도 임시 기본값
	/// 다시 돌려도 같은 결과 (멱등)
	/// </summary>
	public static class AlisaFaceChibiSetup
	{
		private const string CHIBI_MATERIAL_DIR = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/Chibi/Materials/";
		private const string HEAD_SKIN_MATERIAL = CHIBI_MATERIAL_DIR + "Toon/Alisa_Skin_with_continuous_nose_lighting_toon.mat";
		private const string PONYTAIL_BONE_PREFIX = "Ponytail";
		private const int PONYTAIL_BONE_COUNT = 5;
		private const string SKIRT_BONE = "Skirt";
		private const string SKIRT_TIP = "SkirtTip";
		// 치마 끝 점이 허리 뼈에서 내려가는 길이 (모델 단위), 스프링 세기와 감쇠. 중력은 치마가 처지지 않게 0 (AlisaChibiSetup 과 같은 값)
		private static readonly float SKIRT_TIP_DROP = 0.2f;
		private static readonly float SKIRT_STIFFNESS = 80f;
		private static readonly float SKIRT_DAMPING = 8f;
		private const string CLIP_PREFIX = "Armature|";
		private const string HEAD_BONE = "Head";
		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		// 플레이어 목록 칸 이름: 티메토의 timeto_face_chibi 와 같은 규칙 (<캐릭터>_face_chibi). 사용자 판정 전의 임시 등록
		public const string ENTRY_ID = "alisa_face_chibi";
		private const string ENTRY_DISPLAY_NAME = "알리사 치비 (얼굴 부품)";
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;
		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		private static AvatarFaceCharacter Character => AvatarFaceCharacters.Alisa;
		private static string FbxPath => Character.Folder + "AlisaChibiRig.fbx";
		private static string ControllerPath => Character.Folder + "AlisaChibiRig.controller";
		private static string PrefabPath => Character.RigPrefabPath;

		[MenuItem("WM/Avatar/Setup Alisa Face Chibi")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			AssetDatabase.Refresh();
			ImportModel(log);
			AnimatorController controller = AvatarSetupCommon.BuildController(ControllerPath, FbxPath, log);
			BuildPrefab(controller, log);
			// 프리팹을 새로 만들었으니 얼굴 부품 (Face/ 폴더) 과 구운 눈물 (Tear/ 폴더) 을 다시 붙임
			AvatarShapeFaceSetup.ApplyIfBaked(Character.Folder, Character.Id, PrefabPath, log);
			AvatarTearSetup.ApplyIfBaked(Character.Folder, Character.Id, PrefabPath, log);
			LightFace(log);
			AssetDatabase.SaveAssets();
			AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, ENTRY_ID, ENTRY_DISPLAY_NAME, AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), HEAD_BONE, HAT_WIDTH_RATIO, HAT_SINK_RATIO, log);
			AssetDatabase.SaveAssets();
			return log.ToString();
		}

		/// <summary> 얼굴 부품이 머리 살과 같은 빛을 받게 함. 안 받으면 밤에 눈과 눈꺼풀만 밝게 뜸 </summary>
		public static void LightFace(StringBuilder log)
			=> BakedChibiSetup.LightFaceParts(PrefabPath, LoadMaterial(HEAD_SKIN_MATERIAL), log);

		private static Material LoadMaterial(string path)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
				throw new InvalidOperationException("재질이 없음: " + path);
			return material;
		}

		private static void ImportModel(StringBuilder log)
		{
			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
			if (importer == null)
				throw new InvalidOperationException("모델이 없음: " + FbxPath);
			importer.userData = AvatarOutlineNormalImporter.HEAD_MESH_MARKER;
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = false;
			importer.optimizeGameObjects = false;
			// 블렌더 빈 노드가 루트로 접혀 회전 90도와 배율 1.05 를 지님: 루트를 단위 변환으로 고정
			importer.preserveHierarchy = true;
			importer.bakeAxisConversion = false;
			importer.animationType = ModelImporterAnimationType.Generic;
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.importAnimation = true;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
			importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);

			// 재질 연결. 소스 재질 이름마다 기존 치비의 toon 재질로
			int mapped = 0;
			foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
			{
				if (asset is not Material embedded)
					continue;
				AssetImporter.SourceAssetIdentifier source = new(typeof(Material), embedded.name);
				importer.RemoveRemap(source);
				importer.AddRemap(source, LoadMaterial(CHIBI_MATERIAL_DIR + "Toon/" + embedded.name + "_toon.mat"));
				mapped++;
			}
			log.Append("materials " + mapped + "; ");
			importer.SaveAndReimport();

			AvatarSetupCommon.NameClips(importer, CLIP_PREFIX, LOOPING_CLIPS, log);
			importer.SaveAndReimport();
		}

		// 포니테일 뼈 5개 (Ponytail1..5, 루트부터 끝) 에 스프링 흔들림을 붙임. 뼈가 없으면 알림만 남기고 건너뜀 (모델 교체 대비)
		private static void AddPonytailSpring(GameObject instance, StringBuilder log)
		{
			Transform[] ponytail = new Transform[PONYTAIL_BONE_COUNT];
			for (int i = 0; i < PONYTAIL_BONE_COUNT; i++)
			{
				ponytail[i] = FindDeep(instance.transform, PONYTAIL_BONE_PREFIX + (i + 1));
				if (ponytail[i] == null)
				{
					log.Append("ponytail bone missing: " + PONYTAIL_BONE_PREFIX + (i + 1) + "; ");
					return;
				}
			}
			BoneSpringChain spring = instance.GetComponent<BoneSpringChain>();
			if (spring == null)
				spring = instance.AddComponent<BoneSpringChain>();
			SerializedObject serialized = new(spring);
			SerializedProperty bones = serialized.FindProperty("bones");
			bones.arraySize = ponytail.Length;
			for (int i = 0; i < ponytail.Length; i++)
				bones.GetArrayElementAtIndex(i).objectReferenceValue = ponytail[i];
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("ponytail spring bones=" + ponytail.Length + "; ");
		}

		// 치마는 자식 뼈가 없는 단일 뼈라 허리 아래로 늘어진 끝 점 (SkirtTip) 을 만들어 달고, 뼈를 돌려 치마 통째로 시계추처럼 늦게 따라 흔들리게 함
		private static void AddSkirtSway(GameObject instance, StringBuilder log)
		{
			Transform skirt = FindDeep(instance.transform, SKIRT_BONE);
			if (skirt == null)
			{
				log.Append("skirt bone missing; ");
				return;
			}
			Transform tip = skirt.Find(SKIRT_TIP);
			if (tip == null)
			{
				tip = new GameObject(SKIRT_TIP).transform;
				tip.SetParent(skirt, false);
			}
			tip.position = skirt.position + Vector3.down * SKIRT_TIP_DROP;
			BoneSpringChain spring = instance.AddComponent<BoneSpringChain>();
			SerializedObject serialized = new(spring);
			SerializedProperty bones = serialized.FindProperty("bones");
			bones.arraySize = 2;
			bones.GetArrayElementAtIndex(0).objectReferenceValue = skirt;
			bones.GetArrayElementAtIndex(1).objectReferenceValue = tip;
			serialized.FindProperty("stiffness").floatValue = SKIRT_STIFFNESS;
			serialized.FindProperty("damping").floatValue = SKIRT_DAMPING;
			serialized.FindProperty("gravity").vector3Value = Vector3.zero;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("skirt sway tip=" + SKIRT_TIP_DROP + "; ");
		}

		private static Transform FindDeep(Transform root, string boneName)
		{
			if (root.name == boneName)
				return root;
			foreach (Transform child in root)
			{
				Transform found = FindDeep(child, boneName);
				if (found != null)
					return found;
			}
			return null;
		}

		private static GameObject BuildPrefab(AnimatorController controller, StringBuilder log)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = "AlisaChibiRig";
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				if (instance.GetComponentsInChildren<Transform>(true).Any(node => node.name == HEAD_BONE) == false)
					throw new InvalidOperationException("FBX 에 머리뼈가 없음: " + HEAD_BONE);

				// 얼굴은 구운 자리표시로 시작하고 AvatarShapeFaceSetup 이 얼굴 부품 구동자로 갈아 끼움
				AvatarFaceStatic face = instance.GetComponent<AvatarFaceStatic>();
				if (face == null)
					face = instance.AddComponent<AvatarFaceStatic>();
				AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
				if (reaction == null)
					reaction = instance.AddComponent<AvatarReactionDriver>();
				SerializedObject reactionSerialized = new(reaction);
				reactionSerialized.FindProperty("animator").objectReferenceValue = animator;
				reactionSerialized.FindProperty("face").objectReferenceValue = face;
				reactionSerialized.ApplyModifiedPropertiesWithoutUndo();

				AddPonytailSpring(instance, log);
				AddSkirtSway(instance, log);

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
				log.Append("prefab " + PrefabPath + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}
	}
}
