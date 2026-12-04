using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 들풀 거미 3D (가슴과 배 두 덩이 몸 + 여덟 두 마디 다리와 발 디딤 + 피격 기울기) 를 한 번에 만듦. 다시 돌려도 같은 결과 (멱등, GUID 유지)
	/// - 몸: 들풀 슬라임 3D 몸을 가슴 (얼굴 있음) 과 더 큰 배 (얼굴 없음) 둘로. 공통 단계는 MonsterSetupKit
	/// - 다리: 좌우 네 쌍. 걸음 짝은 엇갈려 (왼앞과 오른뒤처럼) 한쪽 대각선 다리들이 같이 걷고 반대쪽은 땅을 받침
	/// - 몬스터 자료: 들풀 슬라임 3D (MOB_44) 를 복사해 번호만 새로. 물결에는 안 넣음
	/// </summary>
	public static class SpiderSetup
	{
		private const string GROUP_DIR = MonsterSetupKit.MONSTER_IMPL_DIR + "/Spider";
		private const string DIR = GROUP_DIR + "/Spider3D/";
		private const string BODY_PATH = DIR + "Spider3DBody.prefab";
		private const string LEG_MATERIAL = DIR + "Spider_Leg.mat";
		private const int NEW_ID = 48;
		private const string DISPLAY_NAME = "들풀 거미 3D";
		private const int LEGS_PER_SIDE = 4;

		private static readonly float THORAX_SCALE = 1f;
		private static readonly float ABDOMEN_SCALE = 1.35f;
		// 배는 가슴 폭의 이 배만큼 뒤
		private static readonly float ABDOMEN_BACK_PER_WIDTH = 0.85f;
		// 앞다리부터 뒷다리까지 몸 앞 (+z) 에서 잰 각도
		private static readonly float[] LEG_ANGLES = { 38f, 68f, 112f, 148f };
		// 다리 치수는 가슴 폭 기준 배율
		private static readonly float HIP_OUT_PER_WIDTH = 0.3f;
		private static readonly float HIP_HEIGHT_PER_WIDTH = 0.4f;
		private static readonly float REST_OUT_PER_WIDTH = 1.5f;
		private static readonly float FOOT_SIZE_PER_WIDTH = 0.1f;
		private static readonly float LEG_THICKNESS_PER_WIDTH = 0.06f;
		private static readonly float UPPER_PER_WIDTH = 0.8f;
		private static readonly float LOWER_PER_WIDTH = 0.9f;
		// 네 다리 번갈이: 두 무리가 반 주기씩 엇갈려 걷고, 땅에 붙은 비율
		private static readonly float DUTY_FACTOR = 0.6f;
		private static readonly float STEP_DISTANCE_PER_WIDTH = 0.6f;
		private static readonly float LIFT_PER_WIDTH = 0.25f;
		private static readonly Color LEG_COLOR = new Color(0.14f, 0.26f, 0.12f, 1f);

		[MenuItem("WM/Monster/Build Spider 3D")]
		private static void RunFromMenu() => Debug.Log(Run());

		public static string Run()
		{
			StringBuilder log = new();
			MonsterSetupKit.EnsureFolder(MonsterSetupKit.MONSTER_IMPL_DIR, "Spider");
			MonsterSetupKit.EnsureFolder(GROUP_DIR, "Spider3D");
			GameObject body = BuildBody(log);
			Monster monster = MonsterSetupKit.BuildMonster(body, new MonsterSetupKit.MonsterSpec(GROUP_DIR + "/Spider3D", "Spider3D", "MOB_48_들풀거미3D.asset", NEW_ID, DISPLAY_NAME), log);
			AssetDatabase.SaveAssets();
			log.Append("so=" + AssetDatabase.GetAssetPath(monster) + " id=" + monster.ID);
			return log.ToString();
		}

		private static GameObject BuildBody(StringBuilder log)
		{
			GameObject slimeBody = MonsterSetupKit.LoadSlimeBody();
			GameObject root = new("Spider3DBody");
			try
			{
				root.AddComponent<MonsterMeshBody>();
				Transform thorax = MonsterSetupKit.CreatePiece(slimeBody, root.transform, "Thorax", THORAX_SCALE, true);
				float width = MonsterSetupKit.MeasureWidth(thorax);
				Transform abdomen = MonsterSetupKit.CreatePiece(slimeBody, root.transform, "Abdomen", ABDOMEN_SCALE, false);
				abdomen.localPosition = new Vector3(0f, 0f, -width * ABDOMEN_BACK_PER_WIDTH);

				AddLegs(root, thorax, width);

				GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BODY_PATH);
				log.Append("body=" + BODY_PATH + " width=" + width.ToString("F2") + "; ");
				return saved;
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
		}

		// 걸음 짝 (0-1, 2-3 ...) 이 대각선이 되도록 왼앞-오른뒤 / 오른앞-왼뒤 순서로 늘어놓음
		private static void AddLegs(GameObject root, Transform thorax, float width)
		{
			float inverseScale = 1f / thorax.localScale.x;
			// 쌍마다 (왼 칸, 오른 칸) 의 앞뒤 번호. 짝은 서로 반대쪽 옆, 앞뒤는 대각선
			int[,] pairs = { { 0, 1 }, { 1, 0 }, { 2, 3 }, { 3, 2 } };
			MonsterSetupKit.LegSpec[] legs = new MonsterSetupKit.LegSpec[LEGS_PER_SIDE * 2];
			for (int pair = 0; pair < pairs.GetLength(0); pair++)
			{
				for (int member = 0; member < 2; member++)
				{
					float sign = member == 0 ? -1f : 1f;
					int index = pairs[pair, member];
					float radians = LEG_ANGLES[index] * Mathf.Deg2Rad;
					Vector3 direction = new Vector3(sign * Mathf.Sin(radians), 0f, Mathf.Cos(radians));
					Vector3 hipLocal = (direction * (width * HIP_OUT_PER_WIDTH) + Vector3.up * (width * HIP_HEIGHT_PER_WIDTH)) * inverseScale;
					Vector3 restLocal = direction * (width * REST_OUT_PER_WIDTH) * inverseScale;
					legs[pair * 2 + member] = new MonsterSetupKit.LegSpec(thorax, hipLocal, restLocal, $"{(member == 0 ? "L" : "R")}{index}", 1f, pair % 2 == 0 ? 0f : 0.5f);
				}
			}
			Material material = MonsterSetupKit.EnsureDarkMaterial(LEG_MATERIAL, "Spider_Leg", LEG_COLOR);
			MonsterSetupKit.LegShape shape = new(width * FOOT_SIZE_PER_WIDTH, width * LEG_THICKNESS_PER_WIDTH, width * UPPER_PER_WIDTH, width * LOWER_PER_WIDTH, width * STEP_DISTANCE_PER_WIDTH, width * LIFT_PER_WIDTH, DUTY_FACTOR);
			MonsterSetupKit.AddLegs(root, legs, shape, material);
		}
	}
}
