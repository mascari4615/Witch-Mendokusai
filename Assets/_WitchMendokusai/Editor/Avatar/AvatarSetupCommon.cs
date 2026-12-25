using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 3D 아바타 설정 도구들이 같이 쓰는 부분: 동작 이름 정리, 같은 모양의 애니메이터 컨트롤러, PlayerAvatarModels 칸 등록, 얼굴 구동자 (AvatarFaceVectorDriver) 값 채우기
	/// 컨트롤러 파라미터는 DollAnimator (MOVE, RUN, CHANNELING, LEG_DIRECTION), AvatarReactionDriver (HIT, DEAD, WIN) 가 구동. 동작 8종 이름 (Idle, Walk, Run, Cast, Slash, Hit, Victory, Defeat) 이 모델 파일에 있어야 함
	/// </summary>
	public static class AvatarSetupCommon
	{
		public static SerializedProperty Back(SerializedProperty parent, string propertyName) => parent.FindPropertyRelative("<" + propertyName + ">k__BackingField");

		/// <summary> 모델 가져오기 설정에 동작 목록을 정함. 이름이 clipPrefix 로 시작하는 것만 남기고 접두어를 떼며, loopingClips 에 든 이름만 반복 </summary>
		public static void NameClips(ModelImporter importer, string clipPrefix, string[] loopingClips, StringBuilder log)
		{
			ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
			ModelImporterClipAnimation[] wanted = defaults.Where(clip => clip.name.StartsWith(clipPrefix, StringComparison.Ordinal)).ToArray();
			foreach (ModelImporterClipAnimation clip in wanted)
			{
				string shortName = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
				clip.name = shortName;
				clip.loopTime = Array.IndexOf(loopingClips, shortName) >= 0;
				clip.loopPose = clip.loopTime;
				log.Append("clip " + shortName + " " + clip.firstFrame + "-" + clip.lastFrame + " loop=" + clip.loopTime + "; ");
			}
			importer.clipAnimations = wanted;
		}

		/// <summary> 얼굴 구동자의 눈꺼풀 키 한 줄: 눈 메시의 블렌드셰이프 이름과 그 키 100% 일 때의 닫힘 정도 </summary>
		public readonly struct LidKeySpec
		{
			public readonly string ShapeName;
			public readonly float Closure;

			public LidKeySpec(string shapeName, float closure)
			{
				ShapeName = shapeName;
				Closure = closure;
			}
		}

		/// <summary> 얼굴 구동자의 표정표 한 줄: 표정, 눈꺼풀 닫힘, 켤 부품 (FBX 의 렌더러 이름) </summary>
		public readonly struct LookSpec
		{
			public readonly AvatarExpression Expression;
			public readonly float LidClosure;
			public readonly string[] Parts;

			public LookSpec(AvatarExpression expression, float lidClosure, params string[] parts)
			{
				Expression = expression;
				LidClosure = lidClosure;
				Parts = parts;
			}
		}

		public static SkinnedMeshRenderer FindSkin(SkinnedMeshRenderer[] skins, string nodeName)
		{
			SkinnedMeshRenderer found = skins.FirstOrDefault(skin => skin.name == nodeName);
			if (found == null)
				throw new InvalidOperationException("FBX 에 렌더러가 없음: " + nodeName);
			return found;
		}

		/// <summary>
		/// 얼굴 구동자 (AvatarFaceVectorDriver) 의 직렬화 값을 채움. 부품은 몸을 뺀 렌더러 전부 (FBX 는 켜짐 상태를 못 넘기므로 구동자가 시작할 때 모두 끔).
		/// 눈 메시 (eyeNodes) 는 눈꺼풀 키를 가진 렌더러 전부이고, 표정표는 looks. 마스크 판이 없는 캐릭터는 faceMask 와 maskedParts 를 비움
		/// </summary>
		public static void WriteFaceDriver(AvatarFaceVectorDriver driver, SkinnedMeshRenderer[] skins, string bodyNode, string[] eyeNodes, LidKeySpec[] lidKeys, LookSpec[] looks, Renderer faceMask, SkinnedMeshRenderer[] maskedParts, StringBuilder log)
		{
			SkinnedMeshRenderer body = FindSkin(skins, bodyNode);
			SkinnedMeshRenderer[] partSkins = skins.Where(skin => skin != body).ToArray();
			SerializedObject serialized = new(driver);
			SerializedProperty partList = serialized.FindProperty("parts");
			partList.arraySize = partSkins.Length;
			for (int index = 0; index < partSkins.Length; index++)
				partList.GetArrayElementAtIndex(index).objectReferenceValue = partSkins[index];
			SerializedProperty eyeList = serialized.FindProperty("eyes");
			eyeList.arraySize = eyeNodes.Length;
			for (int index = 0; index < eyeNodes.Length; index++)
				eyeList.GetArrayElementAtIndex(index).objectReferenceValue = FindSkin(skins, eyeNodes[index]);
			SerializedProperty keyList = serialized.FindProperty("lidKeys");
			keyList.arraySize = lidKeys.Length;
			for (int index = 0; index < lidKeys.Length; index++)
			{
				SerializedProperty key = keyList.GetArrayElementAtIndex(index);
				Back(key, "ShapeName").stringValue = lidKeys[index].ShapeName;
				Back(key, "Closure").floatValue = lidKeys[index].Closure;
			}
			SerializedProperty lookList = serialized.FindProperty("looks");
			lookList.arraySize = looks.Length;
			for (int lookIndex = 0; lookIndex < looks.Length; lookIndex++)
			{
				SerializedProperty look = lookList.GetArrayElementAtIndex(lookIndex);
				Back(look, "Expression").enumValueIndex = (int)looks[lookIndex].Expression;
				Back(look, "LidClosure").floatValue = looks[lookIndex].LidClosure;
				SerializedProperty visible = Back(look, "VisibleParts");
				visible.arraySize = looks[lookIndex].Parts.Length;
				for (int partIndex = 0; partIndex < looks[lookIndex].Parts.Length; partIndex++)
					visible.GetArrayElementAtIndex(partIndex).objectReferenceValue = FindSkin(skins, looks[lookIndex].Parts[partIndex]);
			}
			serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
			serialized.FindProperty("faceMask").objectReferenceValue = faceMask;
			SerializedProperty maskedList = serialized.FindProperty("maskedParts");
			maskedList.arraySize = maskedParts.Length;
			for (int index = 0; index < maskedParts.Length; index++)
				maskedList.GetArrayElementAtIndex(index).objectReferenceValue = maskedParts[index];
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("face driver parts=" + partSkins.Length + " eyes=" + eyeNodes.Length + " looks=" + looks.Length + "; ");
		}

		public static AnimationClip FindClip(string fbxPath, string clipName) => AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().First(clip => clip.name == clipName);

		private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float duration)
		{
			AnimatorStateTransition transition = from.AddTransition(to);
			transition.hasExitTime = false;
			transition.duration = duration;
			return transition;
		}

		// 이동 (MOVE), 달리기 (RUN), 공격 자세 (CHANNELING) 은 DollAnimator 가, 피격 (HIT), 사망 (DEAD), 승리 (WIN) 은 AvatarReactionDriver 가 구동
		public static AnimatorController BuildController(string controllerPath, string fbxPath, StringBuilder log)
		{
			if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
				AssetDatabase.DeleteAsset(controllerPath);
			AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
			controller.AddParameter("MOVE", AnimatorControllerParameterType.Bool);
			controller.AddParameter("RUN", AnimatorControllerParameterType.Bool);
			controller.AddParameter("CHANNELING", AnimatorControllerParameterType.Bool);
			controller.AddParameter("DEAD", AnimatorControllerParameterType.Bool);
			controller.AddParameter("HIT", AnimatorControllerParameterType.Trigger);
			controller.AddParameter("WIN", AnimatorControllerParameterType.Trigger);
			controller.AddParameter("SLASH", AnimatorControllerParameterType.Trigger);

			// 걷기와 달리기의 재생 방향. DollAnimator 가 뒷걸음에 -1 을 줌. 안 건드리는 쪽 (NPC, 관전) 은 기본 1 로 평소 재생
			controller.AddParameter(new AnimatorControllerParameter { name = "LEG_DIRECTION", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

			AnimatorStateMachine machine = controller.layers[0].stateMachine;
			AnimatorState idle = machine.AddState("Idle");
			AnimatorState walk = machine.AddState("Walk");
			AnimatorState run = machine.AddState("Run");
			AnimatorState cast = machine.AddState("Cast");
			AnimatorState slash = machine.AddState("Slash");
			AnimatorState hit = machine.AddState("Hit");
			AnimatorState victory = machine.AddState("Victory");
			AnimatorState defeat = machine.AddState("Defeat");
			idle.motion = FindClip(fbxPath, "Idle");
			walk.motion = FindClip(fbxPath, "Walk");
			run.motion = FindClip(fbxPath, "Run");
			cast.motion = FindClip(fbxPath, "Cast");
			slash.motion = FindClip(fbxPath, "Slash");
			hit.motion = FindClip(fbxPath, "Hit");
			victory.motion = FindClip(fbxPath, "Victory");
			defeat.motion = FindClip(fbxPath, "Defeat");
			machine.defaultState = idle;
			foreach (AnimatorState moving in new[] { walk, run })
			{
				moving.speedParameter = "LEG_DIRECTION";
				moving.speedParameterActive = true;
			}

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

		/// <summary> PlayerAvatarModels 에 칸을 하나 만들거나 (Id 로 찾음) 갱신. 크기와 모자 비율은 처음 만들 때만 정하고 그 뒤 보정은 에셋에서 직접 (다시 돌려도 덮지 않음) </summary>
		public static void RegisterEntry(string modelsAsset, string entryId, string displayName, GameObject prefab, string headBone, float hatWidthRatio, float hatSinkRatio, StringBuilder log)
		{
			UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(modelsAsset);
			SerializedObject serialized = new(asset);
			SerializedProperty entries = serialized.FindProperty("entries");
			SerializedProperty entry = null;
			for (int index = 0; index < entries.arraySize; index++)
			{
				SerializedProperty candidate = entries.GetArrayElementAtIndex(index);
				if (Back(candidate, "Id").stringValue == entryId)
					entry = candidate;
			}
			if (entry == null)
			{
				entries.arraySize++;
				entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
				Back(entry, "Scale").floatValue = 1f;
				Back(entry, "HatWidthRatio").floatValue = hatWidthRatio;
				Back(entry, "HatSinkRatio").floatValue = hatSinkRatio;
			}
			Back(entry, "Id").stringValue = entryId;
			Back(entry, "DisplayName").stringValue = displayName;
			Back(entry, "IsBuiltIn").boolValue = false;
			Back(entry, "Prefab").objectReferenceValue = prefab;
			Back(entry, "HeadBoneName").stringValue = headBone;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			log.Append("entry " + entryId + " of " + entries.arraySize + "; ");
		}
	}
}
