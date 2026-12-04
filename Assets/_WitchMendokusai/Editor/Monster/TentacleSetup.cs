using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 들풀 덩굴 3D (몸 하나에 촉수 셋이 솟아 플레이어가 가까워지면 FABRIK 으로 뻗는 몬스터) 를 한 번에 만듦. 다시 돌려도 같은 결과 (멱등, GUID 유지)
	/// - 몸: 들풀 슬라임 3D 몸 (얼굴 있음) 위에 촉수 셋. 촉수는 앞 마디의 자식으로 중첩된 마디 사슬 (MonsterReachChain 이 회전만 돌림)
	/// - 부품: MonsterReachChain (촉수마다), MonsterReachTargeter (플레이어 거리로 뻗는 정도). 공통 단계는 MonsterSetupKit
	/// - 몬스터 자료: 들풀 슬라임 3D (MOB_44) 를 복사해 번호만 새로. 물결에는 안 넣음
	/// </summary>
	public static class TentacleSetup
	{
		private const string GROUP_DIR = MonsterSetupKit.MONSTER_IMPL_DIR + "/Tentacle";
		private const string DIR = GROUP_DIR + "/Tentacle3D/";
		private const string BODY_PATH = DIR + "Tentacle3DBody.prefab";
		private const string TENTACLE_MATERIAL = DIR + "Tentacle_Vine.mat";
		private const int NEW_ID = 49;
		private const string DISPLAY_NAME = "들풀 덩굴 3D";
		private const int TENTACLE_COUNT = 3;
		private const int JOINTS_PER_TENTACLE = 6;

		private static readonly float CORE_SCALE = 1.1f;
		// 촉수 치수는 몸 폭 기준 배율
		private static readonly float ROOT_OUT_PER_WIDTH = 0.3f;
		private static readonly float ROOT_HEIGHT_PER_WIDTH = 0.45f;
		private static readonly float SEGMENT_PER_WIDTH = 0.55f;
		private static readonly float THICKNESS_PER_WIDTH = 0.16f;
		private static readonly float TIP_THICKNESS_RATIO = 0.4f;
		private static readonly float TILT_DEGREES = 50f;
		// 뻗지 않는 쉬는 자세에서 마디마다 바깥으로 더 휘는 각도
		private static readonly float DROOP_DEGREES = 10f;
		private static readonly float START_DISTANCE_PER_WIDTH = 5f;
		private static readonly float FULL_DISTANCE_PER_WIDTH = 2f;
		private static readonly Color VINE_COLOR = new Color(0.2f, 0.36f, 0.14f, 1f);

		[MenuItem("WM/Monster/Build Tentacle 3D")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			MonsterSetupKit.EnsureFolder(MonsterSetupKit.MONSTER_IMPL_DIR, "Tentacle");
			MonsterSetupKit.EnsureFolder(GROUP_DIR, "Tentacle3D");
			GameObject body = BuildBody(log);
			Monster monster = MonsterSetupKit.BuildMonster(body, new MonsterSetupKit.MonsterSpec(GROUP_DIR + "/Tentacle3D", "Tentacle3D", "MOB_49_들풀덩굴3D.asset", NEW_ID, DISPLAY_NAME), log);
			AssetDatabase.SaveAssets();
			log.Append("so=" + AssetDatabase.GetAssetPath(monster) + " id=" + monster.ID);
			return log.ToString();
		}

		private static GameObject BuildBody(StringBuilder log)
		{
			GameObject slimeBody = MonsterSetupKit.LoadSlimeBody();
			GameObject root = new("Tentacle3DBody");
			try
			{
				root.AddComponent<MonsterMeshBody>();
				Transform core = MonsterSetupKit.CreatePiece(slimeBody, root.transform, "Core", CORE_SCALE, true);
				float width = MonsterSetupKit.MeasureWidth(core);
				Material material = MonsterSetupKit.EnsureDarkMaterial(TENTACLE_MATERIAL, "Tentacle_Vine", VINE_COLOR);

				MonsterReachChain[] chains = new MonsterReachChain[TENTACLE_COUNT];
				for (int i = 0; i < TENTACLE_COUNT; i++)
					chains[i] = BuildTentacle(root.transform, i, width, material);

				MonsterReachTargeter targeter = root.AddComponent<MonsterReachTargeter>();
				SerializedObject fields = new(targeter);
				SerializedProperty list = fields.FindProperty("chains");
				list.arraySize = TENTACLE_COUNT;
				for (int i = 0; i < TENTACLE_COUNT; i++)
					list.GetArrayElementAtIndex(i).objectReferenceValue = chains[i];
				fields.FindProperty("startDistance").floatValue = width * START_DISTANCE_PER_WIDTH;
				fields.FindProperty("fullDistance").floatValue = width * FULL_DISTANCE_PER_WIDTH;
				fields.ApplyModifiedPropertiesWithoutUndo();

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BODY_PATH);
				log.Append("body=" + BODY_PATH + " width=" + width.ToString("F2") + "; ");
				return saved;
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
		}

		// 촉수 하나: 몸 루트의 자식 첫 마디부터 앞 마디의 자식으로 중첩. 마디마다 다음 마디까지 이은 막대, 끝에는 구
		private static MonsterReachChain BuildTentacle(Transform root, int index, float width, Material material)
		{
			float yaw = 360f * index / TENTACLE_COUNT;
			Vector3 outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
			Vector3 tilted = (outward * Mathf.Sin(TILT_DEGREES * Mathf.Deg2Rad) + Vector3.up * Mathf.Cos(TILT_DEGREES * Mathf.Deg2Rad)).normalized;
			float segmentLength = width * SEGMENT_PER_WIDTH;

			Transform[] joints = new Transform[JOINTS_PER_TENTACLE];
			for (int j = 0; j < JOINTS_PER_TENTACLE; j++)
			{
				GameObject joint = new($"Tentacle{index}_Joint{j}");
				joint.transform.SetParent(j == 0 ? root : joints[j - 1], false);
				if (j == 0)
				{
					joint.transform.localPosition = outward * (width * ROOT_OUT_PER_WIDTH) + Vector3.up * (width * ROOT_HEIGHT_PER_WIDTH);
					joint.transform.localRotation = Quaternion.FromToRotation(Vector3.up, tilted);
				}
				else
				{
					joint.transform.localPosition = new Vector3(0f, segmentLength, 0f);
					joint.transform.localRotation = Quaternion.Euler(DROOP_DEGREES, 0f, 0f);
				}
				joints[j] = joint.transform;

				float t = (float)j / (JOINTS_PER_TENTACLE - 1);
				float thickness = width * THICKNESS_PER_WIDTH * Mathf.Lerp(1f, TIP_THICKNESS_RATIO, t);
				if (j < JOINTS_PER_TENTACLE - 1)
					AddBar(joint.transform, segmentLength, thickness, material);
				else
					AddTip(joint.transform, thickness, material);
			}

			MonsterReachChain chain = joints[0].gameObject.AddComponent<MonsterReachChain>();
			SerializedObject fields = new(chain);
			SerializedProperty list = fields.FindProperty("joints");
			list.arraySize = JOINTS_PER_TENTACLE;
			for (int j = 0; j < JOINTS_PER_TENTACLE; j++)
				list.GetArrayElementAtIndex(j).objectReferenceValue = joints[j];
			fields.ApplyModifiedPropertiesWithoutUndo();
			return chain;
		}

		// 기본 원기둥은 높이 2 지름 1 이라 길이의 절반이 y 배율. 마디 원점에서 다음 마디까지
		private static void AddBar(Transform joint, float length, float thickness, Material material)
		{
			GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Object.DestroyImmediate(bar.GetComponent<Collider>());
			bar.name = "Bar";
			bar.transform.SetParent(joint, false);
			bar.transform.localPosition = new Vector3(0f, length * 0.5f, 0f);
			bar.transform.localScale = new Vector3(thickness, length * 0.5f, thickness);
			bar.GetComponent<MeshRenderer>().sharedMaterial = material;
		}

		private static void AddTip(Transform joint, float thickness, Material material)
		{
			GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Object.DestroyImmediate(tip.GetComponent<Collider>());
			tip.name = "Tip";
			tip.transform.SetParent(joint, false);
			tip.transform.localScale = Vector3.one * (thickness * 1.8f);
			tip.GetComponent<MeshRenderer>().sharedMaterial = material;
		}
	}
}
