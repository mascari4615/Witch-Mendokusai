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
			AnimatorController controller = BuildController(log);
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
			ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
			ModelImporterClipAnimation[] wanted = defaults.Where(clip => clip.name.StartsWith(CLIP_PREFIX, StringComparison.Ordinal)).ToArray();
			foreach (ModelImporterClipAnimation clip in wanted)
			{
				string shortName = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
				clip.name = shortName;
				clip.loopTime = Array.IndexOf(LOOPING_CLIPS, shortName) >= 0;
				clip.loopPose = clip.loopTime;
				log.Append("clip " + shortName + " " + clip.firstFrame + "-" + clip.lastFrame + " loop=" + clip.loopTime + "; ");
			}
			importer.clipAnimations = wanted;
			importer.SaveAndReimport();
		}

		private static AnimationClip FindClip(string clipName) => AssetDatabase.LoadAllAssetsAtPath(FBX_PATH).OfType<AnimationClip>().First(clip => clip.name == clipName);

		private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float duration)
		{
			AnimatorStateTransition transition = from.AddTransition(to);
			transition.hasExitTime = false;
			transition.duration = duration;
			return transition;
		}

		// 이동 (MOVE), 달리기 (RUN), 공격 자세 (CHANNELING) 은 DollAnimator 가, 피격 (HIT), 사망 (DEAD), 승리 (WIN) 은 AvatarReactionDriver 가 구동
		private static AnimatorController BuildController(StringBuilder log)
		{
			if (AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH) != null)
				AssetDatabase.DeleteAsset(CONTROLLER_PATH);
			AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER_PATH);
			controller.AddParameter("MOVE", AnimatorControllerParameterType.Bool);
			controller.AddParameter("RUN", AnimatorControllerParameterType.Bool);
			controller.AddParameter("CHANNELING", AnimatorControllerParameterType.Bool);
			controller.AddParameter("DEAD", AnimatorControllerParameterType.Bool);
			controller.AddParameter("HIT", AnimatorControllerParameterType.Trigger);
			controller.AddParameter("WIN", AnimatorControllerParameterType.Trigger);
			controller.AddParameter("SLASH", AnimatorControllerParameterType.Trigger);

			AnimatorStateMachine machine = controller.layers[0].stateMachine;
			AnimatorState idle = machine.AddState("Idle");
			AnimatorState walk = machine.AddState("Walk");
			AnimatorState run = machine.AddState("Run");
			AnimatorState cast = machine.AddState("Cast");
			AnimatorState slash = machine.AddState("Slash");
			AnimatorState hit = machine.AddState("Hit");
			AnimatorState victory = machine.AddState("Victory");
			AnimatorState defeat = machine.AddState("Defeat");
			idle.motion = FindClip("Idle");
			walk.motion = FindClip("Walk");
			run.motion = FindClip("Run");
			cast.motion = FindClip("Cast");
			slash.motion = FindClip("Slash");
			hit.motion = FindClip("Hit");
			victory.motion = FindClip("Victory");
			defeat.motion = FindClip("Defeat");
			machine.defaultState = idle;

			// 걷기와 달리기는 이동 불 (MOVE) 이 켜진 동안. 달리기 (RUN) 가 둘 중 어느 쪽인지 정함
			foreach (AnimatorState rest in new[] { idle, cast })
			{
				AnimatorStateTransition toWalk = Link(rest, walk, 0.12f);
				toWalk.AddCondition(AnimatorConditionMode.If, 0f, "MOVE");
				toWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "RUN");
				AnimatorStateTransition toRun = Link(rest, run, 0.12f);
				toRun.AddCondition(AnimatorConditionMode.If, 0f, "MOVE");
				toRun.AddCondition(AnimatorConditionMode.If, 0f, "RUN");
			}
			Link(walk, run, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "RUN");
			Link(run, walk, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0f, "RUN");
			foreach (AnimatorState moving in new[] { walk, run })
				Link(moving, idle, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "MOVE");

			// 공격 자세는 서 있을 때만. 움직이면 걷기와 달리기가 이김
			AnimatorStateTransition toCast = Link(idle, cast, 0.1f);
			toCast.AddCondition(AnimatorConditionMode.If, 0f, "CHANNELING");
			toCast.AddCondition(AnimatorConditionMode.IfNot, 0f, "MOVE");
			Link(cast, idle, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "CHANNELING");

			AnimatorStateTransition anyHit = machine.AddAnyStateTransition(hit);
			anyHit.hasExitTime = false;
			anyHit.duration = 0.03f;
			// 피격이 이어져도 Hit 를 처음부터 다시 돌리지 않음. 이동 자세가 계속 막히는 것을 피함
			anyHit.canTransitionToSelf = false;
			anyHit.AddCondition(AnimatorConditionMode.If, 0f, "HIT");
			anyHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "DEAD");
			AnimatorStateTransition hitBack = hit.AddTransition(idle);
			hitBack.hasExitTime = true;
			hitBack.exitTime = 1f;
			hitBack.duration = 0.12f;

			AnimatorStateTransition anySlash = machine.AddAnyStateTransition(slash);
			anySlash.hasExitTime = false;
			anySlash.duration = 0.05f;
			anySlash.canTransitionToSelf = false;
			anySlash.AddCondition(AnimatorConditionMode.If, 0f, "SLASH");
			anySlash.AddCondition(AnimatorConditionMode.IfNot, 0f, "DEAD");
			AnimatorStateTransition slashBack = slash.AddTransition(idle);
			slashBack.hasExitTime = true;
			slashBack.exitTime = 1f;
			slashBack.duration = 0.15f;

			AnimatorStateTransition anyWin = machine.AddAnyStateTransition(victory);
			anyWin.hasExitTime = false;
			anyWin.duration = 0.15f;
			anyWin.canTransitionToSelf = false;
			anyWin.AddCondition(AnimatorConditionMode.If, 0f, "WIN");
			anyWin.AddCondition(AnimatorConditionMode.IfNot, 0f, "DEAD");

			// 승리 자세는 한 번 돌고 서 있기로. 움직이면 바로 풀림
			AnimatorStateTransition victoryBack = victory.AddTransition(idle);
			victoryBack.hasExitTime = true;
			victoryBack.exitTime = 1f;
			victoryBack.duration = 0.2f;
			Link(victory, idle, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "MOVE");

			AnimatorStateTransition anyDead = machine.AddAnyStateTransition(defeat);
			anyDead.hasExitTime = false;
			anyDead.duration = 0.08f;
			anyDead.canTransitionToSelf = false;
			anyDead.AddCondition(AnimatorConditionMode.If, 0f, "DEAD");
			Link(defeat, idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "DEAD");
			log.Append("controller; ");
			return controller;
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

		private static SerializedProperty Back(SerializedProperty parent, string propertyName) => parent.FindPropertyRelative("<" + propertyName + ">k__BackingField");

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

		private static void RegisterEntry(GameObject prefab, StringBuilder log)
		{
			UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MODELS_ASSET);
			SerializedObject serialized = new(asset);
			SerializedProperty entries = serialized.FindProperty("entries");
			SerializedProperty entry = null;
			for (int index = 0; index < entries.arraySize; index++)
			{
				SerializedProperty candidate = entries.GetArrayElementAtIndex(index);
				if (Back(candidate, "Id").stringValue == ENTRY_ID)
					entry = candidate;
			}
			if (entry == null)
			{
				entries.arraySize++;
				entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
				// 크기는 처음 한 번만 정함. 그 뒤 보정은 PlayerAvatarModels 에서 직접 (다시 돌려도 덮지 않음)
				Back(entry, "Scale").floatValue = 1f;
				Back(entry, "HatWidthRatio").floatValue = 0.36f;
				Back(entry, "HatSinkRatio").floatValue = 0.03f;
			}
			Back(entry, "Id").stringValue = ENTRY_ID;
			Back(entry, "DisplayName").stringValue = ENTRY_NAME;
			Back(entry, "IsBuiltIn").boolValue = false;
			Back(entry, "Prefab").objectReferenceValue = prefab;
			Back(entry, "HeadBoneName").stringValue = HEAD_BONE;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("entry " + ENTRY_ID + " of " + entries.arraySize + "; ");
		}
	}
}
