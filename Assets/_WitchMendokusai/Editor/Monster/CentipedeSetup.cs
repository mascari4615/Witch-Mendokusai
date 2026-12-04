using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 들풀 지네 3D (마디 사슬 몸통 + 발 디딤 + 피격 기울기) 를 한 번에 만듦. 다시 돌려도 같은 결과 (멱등, GUID 유지)
	/// - 몸: 들풀 슬라임 3D 몸 마디를 꼬리로 갈수록 작게 이어 붙이고, 머리 마디에만 얼굴을 둠
	/// - 부품: MonsterChainBody (따라오는 몸), MonsterLegStepper (마디마다 좌우 발)
	/// - 몬스터 자료: 들풀 슬라임 3D (MOB_44) 를 복사해 번호만 새로 (능력치, 전리품, 기술 그대로). 물결에는 안 넣음
	/// </summary>
	public static class CentipedeSetup
	{
		private const string SLIME_DIR = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/SlimeGroup/Slime3D/";
		private const string SLIME_BODY_PREFAB = SLIME_DIR + "Slime3DBody.prefab";
		private const string SOURCE_SO = SLIME_DIR + "MOB_44_들풀슬라임3D.asset";
		private const string GROUP_DIR = "Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/Centipede";
		private const string DIR = GROUP_DIR + "/Centipede3D/";
		private const string BODY_PATH = DIR + "Centipede3DBody.prefab";
		private const string VARIANT_PATH = DIR + "Centipede3D.prefab";
		private const string SO_PATH = DIR + "MOB_47_들풀지네3D.asset";
		private const string FEET_MATERIAL = DIR + "Centipede_Foot.mat";
		private const int NEW_ID = 47;
		private const int SEGMENT_COUNT = 10;
		private const string DISPLAY_NAME = "들풀 지네 3D";

		// 머리 마디 크기 배율과 꼬리 끝 배율 (머리가 가장 큼)
		private static readonly float HEAD_SCALE = 1.15f;
		private static readonly float TAIL_SCALE = 0.55f;
		// 마디 간격은 머리 폭의 이 배. 1 보다 작아야 마디가 겹쳐 이어진 몸으로 보임
		private static readonly float SPACING_PER_WIDTH = 0.6f;
		private static readonly float WIGGLE_PER_WIDTH = 0.3f;
		private static readonly float BEND_DEGREES = 55f;
		// 발 쉴 자리는 마디 폭의 이 배만큼 옆. 발 크기는 머리 폭의 이 배
		private static readonly float FOOT_SIDE_PER_WIDTH = 0.5f;
		private static readonly float FOOT_SIZE_PER_WIDTH = 0.3f;
		private static readonly float STEP_DISTANCE_PER_WIDTH = 0.35f;
		private static readonly float LIFT_PER_WIDTH = 0.12f;

		[MenuItem("WM/Monster/Build Centipede 3D")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			EnsureFolders();
			GameObject body = BuildBody(log);
			Monster monster = BuildMonster(body, log);
			AssetDatabase.SaveAssets();
			log.Append("so=" + AssetDatabase.GetAssetPath(monster) + " id=" + monster.ID);
			return log.ToString();
		}

		private static void EnsureFolders()
		{
			if (AssetDatabase.IsValidFolder(GROUP_DIR) == false)
				AssetDatabase.CreateFolder("Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl", "Centipede");
			if (AssetDatabase.IsValidFolder(DIR.TrimEnd('/')) == false)
				AssetDatabase.CreateFolder(GROUP_DIR, "Centipede3D");
		}

		private static GameObject BuildBody(StringBuilder log)
		{
			GameObject slimeBody = AssetDatabase.LoadAssetAtPath<GameObject>(SLIME_BODY_PREFAB);
			GameObject root = new("Centipede3DBody");
			try
			{
				root.AddComponent<MonsterMeshBody>();
				Transform[] segments = new Transform[SEGMENT_COUNT];
				float headWidth = 1f;
				for (int i = 0; i < SEGMENT_COUNT; i++)
				{
					segments[i] = CreateSegment(slimeBody, root.transform, i);
					if (i == 0)
						headWidth = MeasureWidth(segments[0]);
				}
				// 한 줄로 펴 놓은 처음 자리 (켜질 때 머리 뒤로 다시 펴짐)
				for (int i = 0; i < SEGMENT_COUNT; i++)
					segments[i].localPosition = new Vector3(0f, 0f, -headWidth * SPACING_PER_WIDTH * i);

				MonsterChainBody chain = root.AddComponent<MonsterChainBody>();
				SerializedObject chainFields = new(chain);
				SerializedProperty list = chainFields.FindProperty("segments");
				list.arraySize = SEGMENT_COUNT;
				for (int i = 0; i < SEGMENT_COUNT; i++)
					list.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
				chainFields.FindProperty("spacing").floatValue = headWidth * SPACING_PER_WIDTH;
				chainFields.FindProperty("maxBendDegrees").floatValue = BEND_DEGREES;
				chainFields.FindProperty("wiggleMeters").floatValue = headWidth * WIGGLE_PER_WIDTH;
				chainFields.ApplyModifiedPropertiesWithoutUndo();

				AddLegs(root, segments, headWidth);

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BODY_PATH);
				log.Append("body=" + BODY_PATH + " width=" + headWidth.ToString("F2") + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		// 슬라임 몸 하나를 풀어서 (프리팹 연결을 끊고) 마디로 붙임. 몸 컴포넌트와, 머리 아닌 마디의 얼굴을 지움
		private static Transform CreateSegment(GameObject slimeBody, Transform parent, int index)
		{
			GameObject piece = (GameObject)PrefabUtility.InstantiatePrefab(slimeBody);
			PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
			piece.name = "Segment" + index;
			piece.transform.SetParent(parent, false);
			MonsterMeshBody meshBody = piece.GetComponent<MonsterMeshBody>();
			if (meshBody != null)
				UnityEngine.Object.DestroyImmediate(meshBody);
			float t = (float)index / (SEGMENT_COUNT - 1);
			float scale = Mathf.Lerp(HEAD_SCALE, TAIL_SCALE, t);
			piece.transform.localScale = Vector3.one * scale;
			if (index > 0)
			{
				foreach (Renderer face in piece.GetComponentsInChildren<Renderer>(true).Where(IsFaceRenderer).ToArray())
					UnityEngine.Object.DestroyImmediate(face.gameObject);
			}
			return piece.transform;
		}

		private static bool IsFaceRenderer(Renderer candidate)
			=> candidate.sharedMaterials.Any(material => material != null && material.name.Contains("Face"));

		private static float MeasureWidth(Transform segment)
		{
			Renderer[] renderers = segment.GetComponentsInChildren<Renderer>(true);
			Bounds bounds = renderers[0].bounds;
			for (int i = 1; i < renderers.Length; i++)
				bounds.Encapsulate(renderers[i].bounds);
			return bounds.size.x;
		}

		// 마디마다 좌우 발 하나씩. 발은 몸 트랜스폼 자식이 아니라 몸 루트의 자식 (걸음 컴포넌트가 월드 위치를 직접 씀)
		private static void AddLegs(GameObject root, Transform[] segments, float headWidth)
		{
			Material feetMaterial = EnsureFootMaterial();
			MonsterLegStepper stepper = root.AddComponent<MonsterLegStepper>();
			SerializedObject fields = new(stepper);
			SerializedProperty legs = fields.FindProperty("legs");
			legs.arraySize = SEGMENT_COUNT * 2;
			for (int i = 0; i < SEGMENT_COUNT; i++)
			{
				float width = headWidth * Mathf.Lerp(HEAD_SCALE, TAIL_SCALE, (float)i / (SEGMENT_COUNT - 1)) / HEAD_SCALE;
				for (int side = 0; side < 2; side++)
				{
					float sign = side == 0 ? -1f : 1f;
					GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
					UnityEngine.Object.DestroyImmediate(foot.GetComponent<Collider>());
					foot.name = $"Foot{i}{(side == 0 ? "L" : "R")}";
					foot.transform.SetParent(root.transform, false);
					foot.transform.localScale = Vector3.one * (headWidth * FOOT_SIZE_PER_WIDTH);
					MeshRenderer footRenderer = foot.GetComponent<MeshRenderer>();
					if (feetMaterial != null)
						footRenderer.sharedMaterial = feetMaterial;
					SerializedProperty leg = legs.GetArrayElementAtIndex(i * 2 + side);
					leg.FindPropertyRelative("hip").objectReferenceValue = segments[i];
					leg.FindPropertyRelative("foot").objectReferenceValue = foot.transform;
					leg.FindPropertyRelative("restLocal").vector3Value = new Vector3(sign * width * FOOT_SIDE_PER_WIDTH / segments[i].localScale.x, 0f, 0f);
				}
			}
			fields.FindProperty("stepDistance").floatValue = headWidth * STEP_DISTANCE_PER_WIDTH;
			fields.FindProperty("liftHeight").floatValue = headWidth * LIFT_PER_WIDTH;
			fields.ApplyModifiedPropertiesWithoutUndo();
		}

		// 발 재질: 몸보다 짙은 초록. 슬라임 몸 재질의 셰이더를 빌려 같은 조명 모양을 씀 (없으면 기본 재질)
		private static Material EnsureFootMaterial()
		{
			Material foot = AssetDatabase.LoadAssetAtPath<Material>(FEET_MATERIAL);
			if (foot != null)
				return foot;
			Material body = AssetDatabase.LoadAssetAtPath<Material>(SLIME_DIR + "Slime3D_Detail.mat");
			foot = body != null ? new Material(body) : new Material(Shader.Find("Standard"));
			foot.name = "Centipede_Foot";
			foot.color = new Color(0.16f, 0.3f, 0.12f, 1f);
			if (foot.HasProperty("_BaseColor"))
				foot.SetColor("_BaseColor", foot.color);
			AssetDatabase.CreateAsset(foot, FEET_MATERIAL);
			return foot;
		}

		// 몬스터 자료 (슬라임 3D 복사) 와 몬스터 베이스 변형 프리팹 (더미 그림을 비움)
		private static Monster BuildMonster(GameObject body, StringBuilder log)
		{
			Monster source = AssetDatabase.LoadAssetAtPath<Monster>(SOURCE_SO);
			Monster monster = AssetDatabase.LoadAssetAtPath<Monster>(SO_PATH);
			if (monster == null)
			{
				AssetDatabase.CopyAsset(SOURCE_SO, SO_PATH);
				monster = AssetDatabase.LoadAssetAtPath<Monster>(SO_PATH);
			}

			GameObject variant = (GameObject)PrefabUtility.InstantiatePrefab(source.Prefab);
			variant.name = "Centipede3D";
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
			GameObject variantPrefab = PrefabUtility.SaveAsPrefabAsset(variant, VARIANT_PATH);
			UnityEngine.Object.DestroyImmediate(variant);
			log.Append("variant=" + VARIANT_PATH + "; ");

			SerializedObject soFields = new(monster);
			soFields.FindProperty("<ID>k__BackingField").intValue = NEW_ID;
			soFields.FindProperty("<Name>k__BackingField").stringValue = DISPLAY_NAME;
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
