using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 들풀 지네 3D (마디 사슬 몸 + 두 마디 다리와 발 디딤 + 피격 기울기) 를 한 번에 만듦. 다시 돌려도 같은 결과 (멱등, GUID 유지)
	/// - 몸: 들풀 슬라임 3D 몸 마디를 꼬리로 갈수록 작게 이어 붙이고, 머리 마디에만 얼굴을 둠
	/// - 부품: MonsterChainBody (따라오는 몸), MonsterLegStepper 와 LegLimbVisual (마디마다 좌우 다리). 공통 단계는 MonsterSetupKit
	/// - 몬스터 자료: 들풀 슬라임 3D (MOB_44) 를 복사해 번호만 새로 (능력치, 전리품, 기술 그대로). 물결에는 안 넣음
	/// </summary>
	public static class CentipedeSetup
	{
		private const string GROUP_DIR = MonsterSetupKit.MONSTER_IMPL_DIR + "/Centipede";
		private const string DIR = GROUP_DIR + "/Centipede3D/";
		private const string BODY_PATH = DIR + "Centipede3DBody.prefab";
		private const string FEET_MATERIAL = DIR + "Centipede_Foot.mat";
		private const int NEW_ID = 47;
		private const int SEGMENT_COUNT = 10;
		private const string DISPLAY_NAME = "들풀 지네 3D";

		// 머리 마디 크기 배율과 꼬리 끝 배율 (머리가 가장 큼)
		private static readonly float HEAD_SCALE = 1.15f;
		private static readonly float TAIL_SCALE = 0.55f;
		// 마디 간격은 머리 폭의 이 배. 1 보다 작아야 마디가 겹쳐 이어진 몸으로 보임
		private static readonly float SPACING_PER_WIDTH = 0.6f;
		private static readonly float WIGGLE_PER_WIDTH = 0.15f;
		// 몸통 마디는 납작한 판 (머리는 덜 눌러 얼굴이 살게). 높이 배율
		private static readonly float BODY_FLATTEN = 0.6f;
		private static readonly float HEAD_FLATTEN = 0.85f;
		// 꼬리 끝 다리도 너무 작아지지 않게 하는 배율 하한
		private static readonly float MIN_LEG_SCALE = 0.75f;
		private static readonly float ANTENNA_RADIUS_PER_WIDTH = 0.03f;
		private static readonly float ANTENNA_LENGTH_PER_WIDTH = 0.8f;
		private static readonly float BEND_DEGREES = 55f;
		// 다리 치수는 머리 폭 기준 배율. 마디가 작아지면 다리도 같은 비율로 작아짐 (LegSpec 의 Scale)
		private static readonly float HIP_SIDE_PER_WIDTH = 0.3f;
		private static readonly float HIP_HEIGHT_PER_WIDTH = 0.18f;
		private static readonly float REST_SIDE_PER_WIDTH = 1.15f;
		private static readonly float FOOT_SIZE_PER_WIDTH = 0.14f;
		private static readonly float LEG_THICKNESS_PER_WIDTH = 0.08f;
		private static readonly float LEG_SEGMENT_PER_WIDTH = 0.6f;
		private static readonly float STEP_DISTANCE_PER_WIDTH = 0.38f;
		private static readonly float LIFT_PER_WIDTH = 0.12f;
		// 걸음 물결: 인접 마디의 위상 차 (머리에서 꼬리로 퍼짐, 몸 전체에 한 물결 남짓), 땅에 붙은 비율
		private static readonly float WAVE_PHASE_PER_SEGMENT = 0.13f;
		private static readonly float DUTY_FACTOR = 0.6f;
		private static readonly Color LEG_COLOR = new Color(0.16f, 0.3f, 0.12f, 1f);

		[MenuItem("WM/Monster/Build Centipede 3D")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			MonsterSetupKit.EnsureFolder(MonsterSetupKit.MONSTER_IMPL_DIR, "Centipede");
			MonsterSetupKit.EnsureFolder(GROUP_DIR, "Centipede3D");
			GameObject body = BuildBody(log);
			Monster monster = MonsterSetupKit.BuildMonster(body, new MonsterSetupKit.MonsterSpec(GROUP_DIR + "/Centipede3D", "Centipede3D", "MOB_47_들풀지네3D.asset", NEW_ID, DISPLAY_NAME), log);
			AssetDatabase.SaveAssets();
			log.Append("so=" + AssetDatabase.GetAssetPath(monster) + " id=" + monster.ID);
			return log.ToString();
		}

		private static GameObject BuildBody(StringBuilder log)
		{
			GameObject slimeBody = MonsterSetupKit.LoadSlimeBody();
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
						headWidth = MonsterSetupKit.MeasureWidth(segments[0]);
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
				AddAntennae(root, segments[0], headWidth);

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BODY_PATH);
				log.Append("body=" + BODY_PATH + " width=" + headWidth.ToString("F2") + "; ");
				return saved;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		// 머리는 크게 얼굴 있게, 뒤 마디는 꼬리로 갈수록 작고 얼굴 없이
		private static Transform CreateSegment(GameObject slimeBody, Transform parent, int index)
		{
			float t = (float)index / (SEGMENT_COUNT - 1);
			Transform piece = MonsterSetupKit.CreatePiece(slimeBody, parent, "Segment" + index, Mathf.Lerp(HEAD_SCALE, TAIL_SCALE, t), index == 0);
			Vector3 scale = piece.localScale;
			piece.localScale = new Vector3(scale.x, scale.y * (index == 0 ? HEAD_FLATTEN : BODY_FLATTEN), scale.z);
			return piece;
		}

		// 머리 앞쪽에서 위로 휘며 뻗는 더듬이 둘. 머리 자식 세 점을 지나는 관
		private static void AddAntennae(GameObject root, Transform head, float headWidth)
		{
			Material material = AssetDatabase.LoadAssetAtPath<Material>(FEET_MATERIAL);
			float length = headWidth * ANTENNA_LENGTH_PER_WIDTH;
			float inverseScale = 1f / head.localScale.x;
			for (int side = 0; side < 2; side++)
			{
				float sign = side == 0 ? -1f : 1f;
				TubeLimb tube = MonsterSetupKit.CreateTube(root.transform, "Antenna" + (side == 0 ? "L" : "R"), material, headWidth * ANTENNA_RADIUS_PER_WIDTH, headWidth * ANTENNA_RADIUS_PER_WIDTH * 0.3f, 0f);
				Vector3[] offsets =
				{
					new Vector3(sign * 0.15f, 0.25f, 0.45f),
					new Vector3(sign * 0.45f, 0.45f, 0.45f + 0.5f),
					new Vector3(sign * 0.9f, 0.4f, 0.45f + 0.9f),
				};
				SerializedObject tubeFields = new(tube);
				SerializedProperty points = tubeFields.FindProperty("points");
				points.arraySize = offsets.Length;
				for (int k = 0; k < offsets.Length; k++)
				{
					Transform point = new GameObject($"Antenna{side}_P{k}").transform;
					point.SetParent(head, false);
					point.localPosition = offsets[k] * (length * inverseScale);
					points.GetArrayElementAtIndex(k).objectReferenceValue = point;
				}
				tubeFields.ApplyModifiedPropertiesWithoutUndo();
			}
		}

		// 마디마다 좌우 다리 하나씩 (짝은 같은 마디의 좌우). 발과 막대는 몸 트랜스폼 자식이 아니라 몸 루트의 자식 (걸음 컴포넌트가 월드 위치를 직접 씀)
		private static void AddLegs(GameObject root, Transform[] segments, float headWidth)
		{
			MonsterSetupKit.LegSpec[] legs = new MonsterSetupKit.LegSpec[SEGMENT_COUNT * 2];
			for (int i = 0; i < SEGMENT_COUNT; i++)
			{
				float legScale = Mathf.Max(MIN_LEG_SCALE, Mathf.Lerp(HEAD_SCALE, TAIL_SCALE, (float)i / (SEGMENT_COUNT - 1)) / HEAD_SCALE);
				float width = headWidth * legScale;
				float inverseSegmentScale = 1f / segments[i].localScale.x;
				// 마디를 눌렀으니 엉덩이 높이는 눌린 만큼 되돌려 월드 높이를 유지
				float inverseHeightScale = 1f / segments[i].localScale.y;
				for (int side = 0; side < 2; side++)
				{
					float sign = side == 0 ? -1f : 1f;
					Vector3 hipLocal = new Vector3(sign * width * HIP_SIDE_PER_WIDTH * inverseSegmentScale, width * HIP_HEIGHT_PER_WIDTH * inverseHeightScale, 0f);
					Vector3 restLocal = new Vector3(sign * width * REST_SIDE_PER_WIDTH, 0f, 0f) * inverseSegmentScale;
					legs[i * 2 + side] = new MonsterSetupKit.LegSpec(segments[i], hipLocal, restLocal, $"{i}{(side == 0 ? "L" : "R")}", legScale, Mathf.Repeat(i * WAVE_PHASE_PER_SEGMENT + side * 0.5f, 1f));
				}
			}
			// 짝 (0-1, 2-3) 이 대각이 되도록 두 마디 단위로 (왼 앞, 오른 뒤, 오른 앞, 왼 뒤) 로 재배열
			for (int i = 0; i + 1 < SEGMENT_COUNT; i += 2)
			{
				MonsterSetupKit.LegSpec leftFront = legs[i * 2];
				MonsterSetupKit.LegSpec rightFront = legs[i * 2 + 1];
				MonsterSetupKit.LegSpec leftBack = legs[i * 2 + 2];
				MonsterSetupKit.LegSpec rightBack = legs[i * 2 + 3];
				legs[i * 2] = leftFront;
				legs[i * 2 + 1] = rightBack;
				legs[i * 2 + 2] = rightFront;
				legs[i * 2 + 3] = leftBack;
			}
			Material material = MonsterSetupKit.EnsureDarkMaterial(FEET_MATERIAL, "Centipede_Foot", LEG_COLOR);
			MonsterSetupKit.LegShape shape = new(headWidth * FOOT_SIZE_PER_WIDTH, headWidth * LEG_THICKNESS_PER_WIDTH, headWidth * LEG_SEGMENT_PER_WIDTH, headWidth * LEG_SEGMENT_PER_WIDTH, headWidth * STEP_DISTANCE_PER_WIDTH, headWidth * LIFT_PER_WIDTH, DUTY_FACTOR);
			MonsterSetupKit.AddLegs(root, legs, shape, material);
		}
	}
}
