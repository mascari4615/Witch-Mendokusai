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
	/// 얼굴이 몸 텍스처에 구워진 치비 리그 (뼈 22, 동작 8종) 를 에디터로 가져옴. 욘, 링. 검댕이는 표정 부품이 생겨 GeomdaengiChibiSetup 으로 옮김
	/// 캐릭터마다 다른 것은 CHARACTERS 한 줄뿐: 모델 파일, 텍스처, 등록 이름. 모델, 재질 (URP Unlit + 텍스처, IsToon 이면 WM/Toon Surface), 컨트롤러, 프리팹, PlayerAvatarModels 등록까지 한 번. 다시 돌려도 같은 결과 (멱등)
	/// 프리팹은 Animator, 구운 얼굴 (AvatarFaceStatic), 반응 구동자 (피격, 사망, 승리 몸 동작). 표정 부품이 생긴 캐릭터는 TimetoChibiSetup 꼴로 옮김
	/// IsToon 캐릭터는 몸이 해와 주변광을 받음. 명암 수치는 몸 재질 (_Body.mat) 이 정본이고 얼굴 부품 재질은 그 값을 받아 씀. 윤곽선 노멀은 AvatarOutlineNormalImporter 가 구움
	/// 캐릭터 폴더에 벡터 얼굴 부품 (Face/) 이 있으면 AvatarShapeFaceSetup 이 구운 얼굴 대신 부품과 표정 구동자를 붙임 (링)
	/// 캐릭터 폴더에 구운 눈물 (Tear/) 이 있으면 AvatarTearSetup 이 프리팹에 눈물 패치와 구동자를 붙임 (링)
	/// </summary>
	public static class BakedChibiSetup
	{
		// 폴더와 파일 이름 앞은 얼굴 캐릭터 표 (AvatarFaceCharacters) 와 같은 자리
		private sealed class Character
		{
			public string Key;
			public string DisplayName;
			public AvatarFaceCharacter Face;
			public bool IsToon;
			// 머리 크기. 치비 머리 = 1. 얼굴 살의 빛 (AvatarFaceNormals, _HeadScale) 과 처음 등록할 때의 모자 비율이 씀
			public float HeadScale = 1f;
			public string Folder => Face.Folder;
			public string Prefix => Face.Id;
		}

		private const string MODELS_ASSET = "Assets/_WitchMendokusai/Domain/Doll/_Common/Resources/PlayerAvatarModels.asset";
		private const string CLIP_PREFIX = "Armature|";
		private const string HEAD_BONE = "Head";
		private const string BODY_SHADER_NAME = "WM/Avatar Unlit";
		private const string TOON_SHADER_NAME = "WM/Toon Surface";
		private const string FACE_PART_SHADER_NAME = "WM/Avatar Face Part";
		private const string FACE_LIT_PROPERTY = "_ToonLit";
		private const string HEAD_SCALE_PROPERTY = "_HeadScale";
		private const string SHADE_TINT_PROPERTY = "_ShadowColor";
		private static readonly string[] SHADE_FLOAT_PROPERTIES = { "_ShadowExtend", "_ShadeSoftness", "_ShadeRichness", "_LightStrength", "_AmbientStrength",
			"_LightBound", "_ToneFloor", "_ToneCeiling", "_ToneReference", "_StageTint" };
		private const float HAT_WIDTH_RATIO = 0.36f;
		private const float HAT_SINK_RATIO = 0.03f;
		private static readonly string[] LOOPING_CLIPS = { "Idle", "Walk", "Run", "Cast" };

		// 파일 이름 앞은 캐릭터 Id (yon 이면 YonChibiRig.fbx, yon_basecolor.jpg). 모델 파일 이름은 폴더 안에 이미 있어야 함
		private static readonly Character[] CHARACTERS =
		{
			new Character { Key = "yon_chibi", DisplayName = "욘 치비", Face = AvatarFaceCharacters.Yon, IsToon = true },
			new Character { Key = "ring_chibi", DisplayName = "링 치비", Face = AvatarFaceCharacters.Ring, IsToon = true },
			// 링의 다른 체형 (작은 머리, 긴 다리, 손가락). 치비 링은 그대로 두고 고를 수 있는 외형으로만
			new Character { Key = "ringtall_chibi", DisplayName = "링 (긴 체형)", Face = AvatarFaceCharacters.RingTall, IsToon = true, HeadScale = 0.65f },
			// 티메토의 새 얼굴 부품판. 옛 티메토 (TimetoDummy 폴더, timeto_chibi, TimetoChibiSetup) 는 그대로 두고 새 폴더에 따로 둠
			new Character { Key = "timeto_face_chibi", DisplayName = "티메토 치비 (얼굴 부품)", Face = AvatarFaceCharacters.Timeto, IsToon = true },
			// 얼굴 부품이 생기기 전까지는 몸 텍스처에 구워진 얼굴
			new Character { Key = "rabbit_chibi", DisplayName = "토끼 치비", Face = AvatarFaceCharacters.Rabbit, IsToon = true },
			new Character { Key = "island_chibi", DisplayName = "섬 소녀 치비", Face = AvatarFaceCharacters.Island, IsToon = true },
			new Character { Key = "fourth_chibi", DisplayName = "네 번째 치비", Face = AvatarFaceCharacters.Fourth, IsToon = true },
			new Character { Key = "jeogori_chibi", DisplayName = "저고리 치비", Face = AvatarFaceCharacters.Jeogori, IsToon = true },
		};

		[MenuItem("WM/Avatar/Setup Baked Chibi (Yon, Ring, Timeto)")]
		private static void RunFromMenu() => Debug.Log(RunAll());

		public static string RunAll() => RunKeys(null);

		/// <summary> 티메토만. 욘과 링의 프리팹은 건드리지 않음 (헤드리스와 시험이 쓴다) </summary>
		public static string RunTimeto() => RunKeys("timeto_face_chibi");

		/// <summary> 욘만. 다른 캐릭터의 프리팹은 건드리지 않음 </summary>
		public static string RunYon() => RunKeys("yon_chibi");

		/// <summary> 한 캐릭터만 (null 이면 전부) </summary>
		public static string RunKeys(string onlyKey)
		{
			StringBuilder log = new();
			AssetDatabase.Refresh();
			foreach (Character character in CHARACTERS)
			{
				if (onlyKey == null || character.Key == onlyKey)
					Run(character, log);
			}
			AssetDatabase.SaveAssets();
			return log.ToString();
		}

		private static string FbxPath(Character character) => character.Folder + char.ToUpper(character.Prefix[0]) + character.Prefix.Substring(1) + "ChibiRig.fbx";
		private static string TexturePath(Character character) => character.Folder + character.Prefix + "_basecolor.jpg";

		private static void Run(Character character, StringBuilder log)
		{
			log.Append("[" + character.Key + "] ");
			ImportTexture(character, log);
			Material body = EnsureBodyMaterial(character, log);
			ImportModel(character, body, log);
			string controllerPath = character.Folder + character.Prefix + "ChibiRig.controller";
			AnimatorController controller = AvatarSetupCommon.BuildController(controllerPath, FbxPath(character), log);
			GameObject prefab = BuildPrefab(character, controller, log);
			// 프리팹을 새로 만들었으니 얼굴 부품 (Face/ 폴더) 과 구운 눈물 (Tear/ 폴더) 이 있는 캐릭터는 다시 붙임
			string prefabPath = AssetDatabase.GetAssetPath(prefab);
			AvatarShapeFaceSetup.ApplyIfBaked(character.Folder, character.Prefix, prefabPath, log);
			AvatarTearSetup.ApplyIfBaked(character.Folder, character.Prefix, prefabPath, log);
			if (character.IsToon)
				LightFaceParts(prefabPath, body, log, character.HeadScale);
			prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			AvatarSetupCommon.RegisterEntry(MODELS_ASSET, character.Key, character.DisplayName, prefab, HEAD_BONE, HAT_WIDTH_RATIO * character.HeadScale, HAT_SINK_RATIO * character.HeadScale, log);
			AssetDatabase.SaveAssets();
			AssetDatabase.ImportAsset(character.Folder + Path.GetFileNameWithoutExtension(FbxPath(character)) + ".prefab", ImportAssetOptions.ForceUpdate);
		}

		// 색 그림이라 sRGB. 구운 얼굴이 눈에 띄는 모델이라 2048 그대로 두되 압축은 허용
		private static void ImportTexture(Character character, StringBuilder log)
		{
			TextureImporter importer = AssetImporter.GetAtPath(TexturePath(character)) as TextureImporter;
			if (importer == null)
				throw new InvalidOperationException("텍스처가 없음: " + TexturePath(character));
			importer.textureType = TextureImporterType.Default;
			importer.sRGBTexture = true;
			importer.alphaSource = TextureImporterAlphaSource.None;
			importer.mipmapEnabled = true;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.filterMode = FilterMode.Bilinear;
			importer.textureCompression = TextureImporterCompression.Compressed;
			importer.maxTextureSize = 2048;
			importer.SaveAndReimport();
			log.Append("texture; ");
		}

		private static Material EnsureBodyMaterial(Character character, StringBuilder log)
		{
			string path = character.Folder + "Materials/" + char.ToUpper(character.Prefix[0]) + character.Prefix.Substring(1) + "_Body.mat";
			string shaderName = character.IsToon ? TOON_SHADER_NAME : BODY_SHADER_NAME;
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
			material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(character)));
			EditorUtility.SetDirty(material);
			AssetDatabase.SaveAssets();
			log.Append("material; ");
			return material;
		}

		private static void ImportModel(Character character, Material body, StringBuilder log)
		{
			string fbxPath = FbxPath(character);
			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
			if (importer == null)
				throw new InvalidOperationException("모델이 없음: " + fbxPath);
			importer.userData = character.IsToon ? AvatarOutlineNormalImporter.FaceMarker(character.HeadScale) : string.Empty;
			importer.globalScale = 1f;
			importer.useFileScale = true;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importBlendShapes = false;
			importer.optimizeGameObjects = false;
			importer.preserveHierarchy = true;
			importer.bakeAxisConversion = false;
			importer.animationType = ModelImporterAnimationType.Generic;
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.importAnimation = true;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
			importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
			int mapped = 0;
			foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
			{
				if (asset is not Material embedded)
					continue;
				AssetImporter.SourceAssetIdentifier source = new(typeof(Material), embedded.name);
				importer.RemoveRemap(source);
				importer.AddRemap(source, body);
				mapped++;
			}
			log.Append("materials=" + mapped + "; ");
			importer.SaveAndReimport();
			AvatarSetupCommon.NameClips(importer, CLIP_PREFIX, LOOPING_CLIPS, log);
			importer.SaveAndReimport();
		}

		// 눈꺼풀처럼 살색인 부품이 몸과 어긋나지 않게 몸과 같은 빛 계산을 씀
		public static void LightFaceParts(string prefabPath, Material body, StringBuilder log, float headScale = 1f)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			Material[] parts = prefab.GetComponentsInChildren<Renderer>(true)
				.SelectMany(renderer => renderer.sharedMaterials)
				.Where(material => material != null && material.shader.name == FACE_PART_SHADER_NAME)
				.Distinct()
				.ToArray();
			foreach (Material part in parts)
			{
				part.SetFloat(FACE_LIT_PROPERTY, 1f);
				part.SetFloat(HEAD_SCALE_PROPERTY, headScale);
				part.SetColor(SHADE_TINT_PROPERTY, body.GetColor(SHADE_TINT_PROPERTY));
				foreach (string property in SHADE_FLOAT_PROPERTIES)
					part.SetFloat(property, body.GetFloat(property));
				EditorUtility.SetDirty(part);
			}
			AssetDatabase.SaveAssets();
			log.Append("lit face parts=" + parts.Length + "; ");
		}

		private static GameObject BuildPrefab(Character character, AnimatorController controller, StringBuilder log)
		{
			string fbxPath = FbxPath(character);
			string prefabName = Path.GetFileNameWithoutExtension(fbxPath);
			string prefabPath = character.Folder + prefabName + ".prefab";
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
			try
			{
				instance.name = prefabName;
				Animator animator = instance.GetComponent<Animator>();
				if (animator == null)
					animator = instance.AddComponent<Animator>();
				animator.runtimeAnimatorController = controller;
				animator.avatar = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().First();
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				if (instance.GetComponentsInChildren<Transform>(true).Any(node => node.name == HEAD_BONE) == false)
					throw new InvalidOperationException("FBX 에 머리뼈가 없음: " + HEAD_BONE);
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
				GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
				log.Append("prefab " + prefabPath + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(instance);
			}
		}
	}
}
