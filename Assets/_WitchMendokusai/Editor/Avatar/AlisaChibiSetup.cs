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
	/// 알리사 치비 (코드로 만든 치비 모델 + 뼈대 + 동작 8종 + 부품 그림 교체 표정) 를 게임에 쓸 수 있게 한 번에 맞춤. 다시 돌려도 같은 결과 (멱등)
	/// 순서: 표정 그림 가져오기 설정, 모델 가져오기 설정 (재질 연결, 동작 이름과 반복), 컨트롤러, 프리팹, PlayerAvatarModels 칸
	/// 재질은 기존 치비 것을 재사용: 몸 18개는 Chibi/Materials/Toon/<이름>_toon, 얼굴 부품 5개는 Chibi/Materials/<이름>_drawn
	/// </summary>
	public static class AlisaChibiSetup
	{
		private const string DIR = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/ChibiRig/";
		private const string FBX_PATH = DIR + "AlisaChibiRig.fbx";
		private const string FACE_DIR = DIR + "Face/";
		private const string CONTROLLER_PATH = DIR + "AlisaChibiRig.controller";
		private const string PREFAB_PATH = DIR + "AlisaChibiRig.prefab";
		private const string CHIBI_MATERIAL_DIR = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/Chibi/Materials/";
		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		private const string ENTRY_ID = "alisa_chibi";
		private const string ENTRY_NAME = "알리사 치비";
		private const string PONYTAIL_BONE_PREFIX = "Ponytail";
		private const int PONYTAIL_BONE_COUNT = 5;
		private const string SKIRT_BONE = "Skirt";
		private const string SKIRT_TIP = "SkirtTip";
		// 치마 끝 점이 허리 뼈에서 내려가는 길이 (모델 단위), 스프링 세기와 감쇠. 중력은 치마가 처지지 않게 0
		private static readonly float SKIRT_TIP_DROP = 0.2f;
		private static readonly float SKIRT_STIFFNESS = 80f;
		private static readonly float SKIRT_DAMPING = 8f;
		private const string CLIP_PREFIX = "Armature|";
		private const string HEAD_BONE = "Head";
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;

		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		// 얼굴 부품. 순서가 표정표의 그림 순서. 노드 이름은 FBX 안의 메시 이름, 재질과 그림 이름은 소스 모델의 재질 이름
		private static readonly (string node, string materialName, string art, AvatarFacePartDriver.PartKind kind)[] FACE_PARTS =
		{
			("Eyes L Render", "Alisa_Eyes_L_drawn", "Eyes_L", AvatarFacePartDriver.PartKind.Eye),
			("Eyes R Render", "Alisa_Eyes_R_drawn", "Eyes_R", AvatarFacePartDriver.PartKind.Eye),
			("Brows L Render", "Alisa_Brows_L_drawn", "Brows_L", AvatarFacePartDriver.PartKind.Brow),
			("Brows R Render", "Alisa_Brows_R_drawn", "Brows_R", AvatarFacePartDriver.PartKind.Brow),
			("Mouth Render", "Alisa_Mouth_drawn", "Mouth", AvatarFacePartDriver.PartKind.Mouth),
		};

		// 표정과 그림 폴더 이름. 깜빡임 그림은 Blink 폴더
		private static readonly (AvatarExpression expression, string folder)[] LOOKS =
		{
			(AvatarExpression.Neutral, "Neutral"),
			(AvatarExpression.Happy, "Happy"),
			(AvatarExpression.Joy, "Joy"),
			(AvatarExpression.Determined, "Determined"),
			(AvatarExpression.Hurt, "Hurt"),
			(AvatarExpression.Surprised, "Surprised"),
			(AvatarExpression.Sad, "Sad"),
		};

		private static readonly AvatarExpression[] BLINK_SUPPRESSED = { AvatarExpression.Happy, AvatarExpression.Hurt };
		private const string BLINK_FOLDER = "Blink";

		[MenuItem("WM/Avatar/Setup Alisa Chibi")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			AssetDatabase.Refresh();
			ImportFaceArt(log);
			ImportModel(log);
			AnimatorController controller = AvatarSetupCommon.BuildController(CONTROLLER_PATH, FBX_PATH, log);
			GameObject prefab = BuildPrefab(controller, log);
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, ENTRY_ID, ENTRY_NAME, prefab, HEAD_BONE, HAT_WIDTH_RATIO, HAT_SINK_RATIO, log);
			AssetDatabase.SaveAssets();
			// 컨트롤러를 지웠다 다시 만들어서 메모리에 있던 프리팹의 참조가 끊김. 디스크에서 다시 읽어 붙임
			AssetDatabase.ImportAsset(PREFAB_PATH, ImportAssetOptions.ForceUpdate);
			return log.ToString();
		}

		private static string ArtPath(string folder, string art) => FACE_DIR + folder + "_" + art + ".png";

		// 얼굴 그림은 선이 또렷해야 하므로 압축하지 않고 (크기가 2 의 거듭제곱이 아니라 크기 맞춤도 끔) 가장자리는 늘려 채우지 않음
		private static void ImportFaceArt(StringBuilder log)
		{
			int count = 0;
			foreach (string folder in LOOKS.Select(look => look.folder).Append(BLINK_FOLDER))
			{
				foreach ((string node, string materialName, string art, AvatarFacePartDriver.PartKind kind) part in FACE_PARTS)
				{
					string path = ArtPath(folder, part.art);
					TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
					if (importer == null)
						throw new InvalidOperationException("표정 그림이 없음: " + path);
					importer.textureType = TextureImporterType.Default;
					importer.sRGBTexture = true;
					importer.alphaSource = TextureImporterAlphaSource.FromInput;
					importer.alphaIsTransparency = true;
					importer.mipmapEnabled = true;
					importer.wrapMode = TextureWrapMode.Clamp;
					importer.filterMode = FilterMode.Bilinear;
					importer.npotScale = TextureImporterNPOTScale.None;
					importer.textureCompression = TextureImporterCompression.Uncompressed;
					importer.maxTextureSize = 512;
					importer.SaveAndReimport();
					count++;
				}
			}
			log.Append("face art " + count + "; ");
		}

		private static Material LoadMaterial(string path)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
				throw new InvalidOperationException("재질이 없음: " + path);
			return material;
		}

		private static void ImportModel(StringBuilder log)
		{
			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(FBX_PATH);
			importer.userData = AvatarOutlineNormalImporter.MARKER;
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = false;
			importer.optimizeGameObjects = false;
			// 블렌더 빈 노드가 루트로 접혀 회전 90도와 배율 1.05 를 지님: 루트를 단위 변환으로 고정
			// 모델 노드는 자식, PlayerAvatar.Apply 가 루트 회전을 덮어쓰기 때문
			importer.preserveHierarchy = true;
			importer.bakeAxisConversion = false;
			importer.animationType = ModelImporterAnimationType.Generic;
			// 아바타가 없으면 Animator 가 뼈를 못 찾아 컨트롤러가 붙어도 돌지 않음
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.importAnimation = true;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
			importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);

			// 재질 연결. 소스 재질 이름마다 기존 치비 재질로 (몸 _toon, 얼굴 부품 _drawn)
			int mapped = 0;
			foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(FBX_PATH))
			{
				if (asset is not Material embedded)
					continue;
				string toonPath = CHIBI_MATERIAL_DIR + "Toon/" + embedded.name + "_toon.mat";
				string drawnPath = CHIBI_MATERIAL_DIR + embedded.name + ".mat";
				string targetPath = File.Exists(toonPath) ? toonPath : drawnPath;
				importer.RemoveRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name));
				importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), LoadMaterial(targetPath));
				mapped++;
			}
			log.Append("materials " + mapped + "; ");
			importer.SaveAndReimport();

			AvatarSetupCommon.NameClips(importer, CLIP_PREFIX, LOOPING_CLIPS, log);
			importer.SaveAndReimport();
		}

		private static Texture2D LoadArt(string folder, string art)
		{
			Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath(folder, art));
			if (texture == null)
				throw new InvalidOperationException("표정 그림을 못 읽음: " + ArtPath(folder, art));
			return texture;
		}

		private static void WriteFaceDriver(AvatarFacePartDriver driver, Renderer[] partRenderers)
		{
			SerializedObject serialized = new(driver);
			SerializedProperty partList = serialized.FindProperty("parts");
			partList.arraySize = FACE_PARTS.Length;
			for (int index = 0; index < FACE_PARTS.Length; index++)
			{
				SerializedProperty part = partList.GetArrayElementAtIndex(index);
				AvatarSetupCommon.Back(part, "Renderer").objectReferenceValue = partRenderers[index];
				AvatarSetupCommon.Back(part, "Kind").enumValueIndex = (int)FACE_PARTS[index].kind;
			}
			SerializedProperty lookList = serialized.FindProperty("looks");
			lookList.arraySize = LOOKS.Length;
			for (int lookIndex = 0; lookIndex < LOOKS.Length; lookIndex++)
			{
				SerializedProperty look = lookList.GetArrayElementAtIndex(lookIndex);
				AvatarSetupCommon.Back(look, "Expression").enumValueIndex = (int)LOOKS[lookIndex].expression;
				SerializedProperty textures = AvatarSetupCommon.Back(look, "Textures");
				textures.arraySize = FACE_PARTS.Length;
				for (int partIndex = 0; partIndex < FACE_PARTS.Length; partIndex++)
					textures.GetArrayElementAtIndex(partIndex).objectReferenceValue = LoadArt(LOOKS[lookIndex].folder, FACE_PARTS[partIndex].art);
			}
			SerializedProperty blinkList = serialized.FindProperty("blinkTextures");
			blinkList.arraySize = FACE_PARTS.Length;
			for (int partIndex = 0; partIndex < FACE_PARTS.Length; partIndex++)
				blinkList.GetArrayElementAtIndex(partIndex).objectReferenceValue = LoadArt(BLINK_FOLDER, FACE_PARTS[partIndex].art);
			SerializedProperty suppressList = serialized.FindProperty("blinkSuppressExpressions");
			suppressList.arraySize = BLINK_SUPPRESSED.Length;
			for (int index = 0; index < BLINK_SUPPRESSED.Length; index++)
				suppressList.GetArrayElementAtIndex(index).enumValueIndex = (int)BLINK_SUPPRESSED[index];
			serialized.ApplyModifiedPropertiesWithoutUndo();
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
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = "AlisaChibiRig";
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

				SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				Renderer[] partRenderers = FACE_PARTS.Select(part => (Renderer)skins.First(skin => skin.name == part.node)).ToArray();

				AvatarFacePartDriver face = instance.GetComponent<AvatarFacePartDriver>();
				if (face == null)
					face = instance.AddComponent<AvatarFacePartDriver>();
				WriteFaceDriver(face, partRenderers);
				AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
				if (reaction == null)
					reaction = instance.AddComponent<AvatarReactionDriver>();
				SerializedObject reactionSerialized = new(reaction);
				reactionSerialized.FindProperty("animator").objectReferenceValue = animator;
				reactionSerialized.FindProperty("face").objectReferenceValue = face;
				reactionSerialized.ApplyModifiedPropertiesWithoutUndo();

				AddPonytailSpring(instance, log);
				AddSkirtSway(instance, log);

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, PREFAB_PATH);
				log.Append("prefab " + PREFAB_PATH + " skins=" + skins.Length + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}
	}
}
