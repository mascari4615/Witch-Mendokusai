using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai
{
	// 3D 몸을 원본 몬스터에 연결. 3D 몸은 먼저 복사본 몬스터 (코드로 만든 3D 시험 몬스터) 에 걸려 있고, 이 도구가 같은 몸 프리팹을 원본의 BodyPrefab3D 에 꽂음
	// 다시 돌려도 같은 결과. 2D 몸 (스프라이트, 애니메이터) 은 건드리지 않음. 3D 몸이 있어도 설정이 2D 면 MonsterViewSettings 가 2D 로 돌림
	// 새 종의 3D 몸을 만들면 아래 표에 (원본 번호, 복사본 번호) 한 줄을 더함
	public static class MonsterBodyLinker
	{
		// 원본 번호, 3D 몸을 가진 복사본 번호
		private static readonly int[][] LINKS =
		{
			// 슬라임류
			new[] { 2, 50 }, new[] { 4, 51 }, new[] { 6, 52 }, new[] { 9, 53 }, new[] { 1, 54 }, new[] { 7, 55 },
			new[] { 5, 56 }, new[] { 8, 57 }, new[] { 12, 58 }, new[] { 13, 59 }, new[] { 14, 60 },
			// 포자버섯, 가시선인장, 주전자, 그림자 잔재, 생크림
			new[] { 16, 80 }, new[] { 18, 82 }, new[] { 43, 92 }, new[] { 29, 103 }, new[] { 15, 105 },
			// 위습 셋 (별빛, 마나, 마나 땅): 불꽃 몸 (WispFlame). 3D 몸이 불꽃 정령이라 2D 위습 스프라이트와 모습이 다름
			new[] { 28, 110 }, new[] { 27, 111 }, new[] { 3, 112 },
			// 1차 묶음 (2026-12-04): 식인꽃 17, 꿀꺽할멈꽃 30, 얽힘덩굴 35, 꿈꾸는그루터기 36, 톡톡꼬투리 40, 이끼개구리 42, 마나박쥐 20, 섬독수리 25, 크리스탈게 19, 큰집게수정게 37, 솜고래 39
			new[] { 17, 81 }, new[] { 30, 84 }, new[] { 35, 85 }, new[] { 36, 86 }, new[] { 40, 87 }, new[] { 42, 63 },
			new[] { 20, 72 }, new[] { 25, 73 }, new[] { 19, 70 }, new[] { 37, 74 }, new[] { 39, 71 },
			// 2차 묶음 (2026-12-05): 돌골렘 22, 고대자동인형 24, 업은돌 32, 한밤시계지기 38, 꼬마빗자루 41, 길잡이등불 33. 3차: 구름젤리 21, 천둥젤리 34
			new[] { 22, 93 }, new[] { 24, 91 }, new[] { 32, 96 }, new[] { 38, 95 }, new[] { 41, 90 }, new[] { 33, 104 },
			new[] { 21, 100 }, new[] { 34, 101 },
			// 들풀슬라임 0 (사본 44): 기본 슬라임이라 첫 던전 모든 초반 물결에 나옴. 사용자 2026-12-05 06:37 "전체적으로 다 적용" 으로 연결
			new[] { 0, 44 },
			// 3D 사본이 이미 있던 셋 (사용자 2026-12-05 06:48 "연결해주세요"): 트리거덩굴 23 (사본 83), 바람정령 26 (사본 102), 태엽보초 31 (사본 94). 사본 이름이 원본과 짝. 무대로 아직 못 봄
			new[] { 23, 83 }, new[] { 26, 102 }, new[] { 31, 94 },
		};

		[MenuItem("WM/Monster/Link 3D Bodies To Originals")]
		public static void LinkFromMenu() => Debug.Log(Link(false));

		[MenuItem("WM/Monster/Report 3D Body Links")]
		public static void ReportFromMenu() => Debug.Log(Link(true));

		// dryRun 이면 쓰지 않고 현재 상태와 색 곱 (Tint) 만 보고
		public static string Link(bool dryRun)
		{
			StringBuilder log = new StringBuilder();
			// 편집기에서는 자료 관리자가 없어 SOHelper 를 못 씀. 에셋을 직접 읽어 번호로 찾음
			Dictionary<int, Monster> monsters = new Dictionary<int, Monster>();
			foreach (string guid in AssetDatabase.FindAssets("t:Monster"))
			{
				Monster monster = AssetDatabase.LoadAssetAtPath<Monster>(AssetDatabase.GUIDToAssetPath(guid));
				if (monster != null)
					monsters[monster.ID] = monster;
			}
			foreach (int[] link in LINKS)
			{
				monsters.TryGetValue(link[0], out Monster original);
				monsters.TryGetValue(link[1], out Monster copy);
				if (original == null || copy == null || copy.BodyPrefab3D == null)
				{
					log.Append("SKIP ").Append(link[0]).Append("<-").Append(link[1]).Append(" (missing); ");
					continue;
				}
				bool linked = original.BodyPrefab3D == copy.BodyPrefab3D;
				log.Append(original.ID).Append(' ').Append(original.Name).Append(linked ? " linked" : " NOT linked").Append(" tint=").Append(ColorUtility.ToHtmlStringRGBA(original.Tint)).Append("; ");
				if (dryRun || linked)
					continue;
				SerializedObject fields = new SerializedObject(original);
				fields.FindProperty("<BodyPrefab3D>k__BackingField").objectReferenceValue = copy.BodyPrefab3D;
				fields.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(original);
			}
			if (dryRun == false)
				AssetDatabase.SaveAssets();
			return log.ToString();
		}
	}
}
