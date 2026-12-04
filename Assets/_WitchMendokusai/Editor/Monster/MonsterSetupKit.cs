using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 슬라임 3D 몸을 재료로 새 3D 몬스터 (지네, 거미, 촉수) 를 만드는 설정 도구들이 같이 쓰는 부품
	/// - 몸 마디 만들기, 다리 (발, 두 마디 막대, 걸음, 다리 모양) 달기, 짙은 재질, 몬스터 자료와 변형 프리팹 복사, Addressable 등록
	/// - 모든 단계는 다시 돌려도 같은 결과 (멱등, GUID 유지)
	/// </summary>
	public static class MonsterSetupKit
	{
		public const string SLIME_DIR = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/SlimeGroup/Slime3D/";
		public const string MONSTER_IMPL_DIR = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl";
		private const string SLIME_BODY_PREFAB = SLIME_DIR + "Slime3DBody.prefab";
		private const string SOURCE_SO = SLIME_DIR + "MOB_44_들풀슬라임3D.asset";

		/// <summary> 몬스터 하나의 자료 자리와 이름. 몸 프리팹은 따로 만들어 BuildMonster 에 넘김 </summary>
		public readonly struct MonsterSpec
		{
			public readonly string Folder;
			public readonly string VariantName;
			public readonly string SoFileName;
			public readonly int Id;
			public readonly string DisplayName;

			public MonsterSpec(string folder, string variantName, string soFileName, int id, string displayName)
			{
				Folder = folder;
				VariantName = variantName;
				SoFileName = soFileName;
				Id = id;
				DisplayName = displayName;
			}
		}

		/// <summary> 다리 하나. hip 은 붙는 몸 마디, hipLocal 은 다리가 몸에서 나오는 자리, restLocal 은 발이 쉬는 자리 (둘 다 hip 로컬), Scale 은 다리 크기 배율 </summary>
		public readonly struct LegSpec
		{
			public readonly Transform Hip;
			public readonly Vector3 HipLocal;
			public readonly Vector3 RestLocal;
			public readonly string Name;
			public readonly float Scale;
			public readonly float Phase;

			public LegSpec(Transform hip, Vector3 hipLocal, Vector3 restLocal, string name, float scale, float phase)
			{
				Phase = phase;
				Scale = scale;
				Hip = hip;
				HipLocal = hipLocal;
				RestLocal = restLocal;
				Name = name;
			}
		}

		/// <summary> 다리 치수. 모두 월드 미터 </summary>
		public readonly struct LegShape
		{
			public readonly float FootSize;
			public readonly float Thickness;
			public readonly float UpperLength;
			public readonly float LowerLength;
			public readonly float StepDistance;
			public readonly float LiftHeight;
			public readonly float DutyFactor;

			public LegShape(float footSize, float thickness, float upperLength, float lowerLength, float stepDistance, float liftHeight, float dutyFactor)
			{
				FootSize = footSize;
				Thickness = thickness;
				UpperLength = upperLength;
				LowerLength = lowerLength;
				StepDistance = stepDistance;
				LiftHeight = liftHeight;
				DutyFactor = dutyFactor;
			}
		}

		// 다리 굵기 (지름) 에서 뿌리 반지름으로, 끝 반지름은 뿌리의 이 비율
		private static readonly float LEG_ROOT_RADIUS_PER_THICKNESS = 0.9f;
		private static readonly float LEG_TIP_RATIO = 0.35f;
		// 다리 시작점에서 잰 비율. 쉴 자리 (지네 약 0.72, 거미 약 0.55) 보다 커야 발이 늘 끌려 다니지 않음
		private static readonly float MAX_REACH_RATIO = 0.85f;

		public static GameObject LoadSlimeBody() => AssetDatabase.LoadAssetAtPath<GameObject>(SLIME_BODY_PREFAB);

		public static void EnsureFolder(string parent, string name)
		{
			if (AssetDatabase.IsValidFolder(parent + "/" + name) == false)
				AssetDatabase.CreateFolder(parent, name);
		}

		/// <summary> 슬라임 몸 하나를 풀어서 (프리팹 연결을 끊고) 마디로 붙임. 몸 컴포넌트를 지우고, keepFace 가 아니면 얼굴도 지움 </summary>
		public static Transform CreatePiece(GameObject slimeBody, Transform parent, string name, float scale, bool keepFace)
		{
			GameObject piece = (GameObject)PrefabUtility.InstantiatePrefab(slimeBody);
			PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
			piece.name = name;
			piece.transform.SetParent(parent, false);
			MonsterMeshBody meshBody = piece.GetComponent<MonsterMeshBody>();
			if (meshBody != null)
				Object.DestroyImmediate(meshBody);
			piece.transform.localScale = Vector3.one * scale;
			if (keepFace == false)
			{
				foreach (Renderer face in piece.GetComponentsInChildren<Renderer>(true).Where(IsFaceRenderer).ToArray())
					Object.DestroyImmediate(face.gameObject);
			}
			return piece.transform;
		}

		private static bool IsFaceRenderer(Renderer candidate)
			=> candidate.sharedMaterials.Any(material => material != null && material.name.Contains("Face"));

		public static float MeasureWidth(Transform piece)
		{
			Renderer[] renderers = piece.GetComponentsInChildren<Renderer>(true);
			Bounds bounds = renderers[0].bounds;
			for (int i = 1; i < renderers.Length; i++)
				bounds.Encapsulate(renderers[i].bounds);
			return bounds.size.x;
		}

		/// <summary> 몸보다 짙은 재질. 슬라임 몸 재질의 셰이더를 빌려 같은 조명 모양을 씀 (없으면 기본 재질). 이미 있으면 그대로 </summary>
		public static Material EnsureDarkMaterial(string path, string name, Color color)
		{
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (existing != null)
				return existing;
			Material body = AssetDatabase.LoadAssetAtPath<Material>(SLIME_DIR + "Slime3D_Detail.mat");
			Material created = body != null ? new Material(body) : new Material(Shader.Find("Standard"));
			created.name = name;
			created.color = color;
			if (created.HasProperty("_BaseColor"))
				created.SetColor("_BaseColor", color);
			AssetDatabase.CreateAsset(created, path);
			return created;
		}

		/// <summary>
		/// 다리를 모두 단다. 발 (빈 트랜스폼) 과 다리 관 (TubeLimb) 은 몸 루트의 자식으로 만들고 MonsterLegStepper 와 LegLimbVisual 을 채움.
		/// legs 순서가 곧 짝 다리 순서 (0-1, 2-3 ...)
		/// </summary>
		public static void AddLegs(GameObject root, LegSpec[] legs, LegShape shape, Material material)
		{
			MonsterLegStepper stepper = root.AddComponent<MonsterLegStepper>();
			LegLimbVisual visual = root.AddComponent<LegLimbVisual>();
			SerializedObject stepperFields = new(stepper);
			SerializedObject visualFields = new(visual);
			SerializedProperty stepperLegs = stepperFields.FindProperty("legs");
			SerializedProperty limbs = visualFields.FindProperty("limbs");
			stepperLegs.arraySize = legs.Length;
			limbs.arraySize = legs.Length;
			for (int i = 0; i < legs.Length; i++)
			{
				// 발은 모양 없는 트랜스폼 (걸음 컴포넌트가 움직임). 다리는 엉덩이, 무릎, 발을 지나는 가늘어지는 관
				Transform foot = new GameObject("Foot_" + legs[i].Name).transform;
				foot.SetParent(root.transform, false);
				float rootRadius = shape.Thickness * legs[i].Scale * LEG_ROOT_RADIUS_PER_THICKNESS;
				TubeLimb tube = CreateTube(root.transform, "Leg_" + legs[i].Name, material, rootRadius, rootRadius * LEG_TIP_RATIO, 0f);

				SerializedProperty leg = stepperLegs.GetArrayElementAtIndex(i);
				leg.FindPropertyRelative("hip").objectReferenceValue = legs[i].Hip;
				leg.FindPropertyRelative("foot").objectReferenceValue = foot;
				leg.FindPropertyRelative("restLocal").vector3Value = legs[i].RestLocal;
				leg.FindPropertyRelative("reachOriginLocal").vector3Value = legs[i].HipLocal;
				leg.FindPropertyRelative("scale").floatValue = legs[i].Scale;
				leg.FindPropertyRelative("phase").floatValue = legs[i].Phase;

				SerializedProperty limb = limbs.GetArrayElementAtIndex(i);
				limb.FindPropertyRelative("hip").objectReferenceValue = legs[i].Hip;
				limb.FindPropertyRelative("hipLocal").vector3Value = legs[i].HipLocal;
				limb.FindPropertyRelative("foot").objectReferenceValue = foot;
				limb.FindPropertyRelative("tube").objectReferenceValue = tube;
				limb.FindPropertyRelative("scale").floatValue = legs[i].Scale;
			}
			stepperFields.FindProperty("stepDistance").floatValue = shape.StepDistance;
			// 다리 전체 길이의 이 비율까지만 닿게 해 무릎이 늘 조금 굽음
			stepperFields.FindProperty("maxReach").floatValue = (shape.UpperLength + shape.LowerLength) * MAX_REACH_RATIO;
			stepperFields.FindProperty("usePhaseGate").boolValue = true;
			stepperFields.FindProperty("dutyFactor").floatValue = shape.DutyFactor;
			stepperFields.FindProperty("liftHeight").floatValue = shape.LiftHeight;
			stepperFields.ApplyModifiedPropertiesWithoutUndo();
			visualFields.FindProperty("upperLength").floatValue = shape.UpperLength;
			visualFields.FindProperty("lowerLength").floatValue = shape.LowerLength;
			visualFields.FindProperty("thickness").floatValue = shape.Thickness;
			visualFields.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary> 매끈한 관 하나를 만듦. 뿌리 반지름에서 끝 반지름으로 가늘어짐 (월드 미터), bulbRatio 는 뿌리 혹 비율 </summary>
		public static TubeLimb CreateTube(Transform parent, string name, Material material, float rootRadius, float tipRadius, float bulbRatio)
		{
			GameObject tubeObject = new(name, typeof(MeshFilter), typeof(MeshRenderer));
			tubeObject.transform.SetParent(parent, false);
			tubeObject.GetComponent<MeshRenderer>().sharedMaterial = material;
			TubeLimb tube = tubeObject.AddComponent<TubeLimb>();
			SerializedObject fields = new(tube);
			fields.FindProperty("rootRadius").floatValue = rootRadius;
			fields.FindProperty("tipRadius").floatValue = tipRadius;
			fields.FindProperty("bulbRatio").floatValue = bulbRatio;
			fields.ApplyModifiedPropertiesWithoutUndo();
			return tube;
		}

		/// <summary> 몬스터 자료 (슬라임 3D 복사) 와 몬스터 베이스 변형 프리팹 (더미 그림을 비움) 을 만들거나 갱신하고 Addressable 에 등록 </summary>
		public static Monster BuildMonster(GameObject body, MonsterSpec spec, StringBuilder log)
		{
			string soPath = spec.Folder + "/" + spec.SoFileName;
			string variantPath = spec.Folder + "/" + spec.VariantName + ".prefab";
			Monster source = AssetDatabase.LoadAssetAtPath<Monster>(SOURCE_SO);
			Monster monster = AssetDatabase.LoadAssetAtPath<Monster>(soPath);
			if (monster == null)
			{
				AssetDatabase.CopyAsset(SOURCE_SO, soPath);
				monster = AssetDatabase.LoadAssetAtPath<Monster>(soPath);
			}

			GameObject variant = (GameObject)PrefabUtility.InstantiatePrefab(source.Prefab);
			variant.name = spec.VariantName;
			MonsterObject monsterObject = variant.GetComponent<MonsterObject>();
			SerializedObject monsterFields = new(monsterObject);
			monsterFields.FindProperty("<UnitData>k__BackingField").objectReferenceValue = monster;
			monsterFields.ApplyModifiedPropertiesWithoutUndo();
			SpriteRenderer dummy = monsterObject.SpriteRenderer;
			dummy.sprite = null;
			Animator spriteAnimator = dummy.GetComponent<Animator>();
			if (spriteAnimator != null)
				spriteAnimator.runtimeAnimatorController = null;
			variant.SetActive(false);
			GameObject variantPrefab = PrefabUtility.SaveAsPrefabAsset(variant, variantPath);
			Object.DestroyImmediate(variant);
			log.Append("variant=" + variantPath + "; ");

			SerializedObject soFields = new(monster);
			soFields.FindProperty("<ID>k__BackingField").intValue = spec.Id;
			soFields.FindProperty("<Name>k__BackingField").stringValue = spec.DisplayName;
			soFields.FindProperty("<Sprite>k__BackingField").objectReferenceValue = null;
			soFields.FindProperty("<Sprites>k__BackingField").arraySize = 0;
			soFields.FindProperty("<Prefab>k__BackingField").objectReferenceValue = variantPrefab;
			soFields.FindProperty("<BodyPrefab3D>k__BackingField").objectReferenceValue = body;
			soFields.ApplyModifiedPropertiesWithoutUndo();
			EditorUtility.SetDirty(monster);
			AssetDatabase.SaveAssets();
			log.Append("addressable=" + DataSOUtil.SetAddressableAsset(monster) + "; ");
			return monster;
		}
	}
}
