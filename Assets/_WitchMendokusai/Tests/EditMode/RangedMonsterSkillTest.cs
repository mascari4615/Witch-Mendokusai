using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace WitchMendokusai.Tests
{
	// 원거리 공격 (RangedMonsterAttack) 의 스킬 칸 계약. 몬스터 자산 DefaultSkills 의 SkillIndex 번 칸이 있어야 함
	// 칸이 없으면 BT_WindupAttack.CanStart 의 IsReady 가 SkillDic 키 오류, 그 몬스터의 FSM 코루틴 사망
	// 던전 물결 검증 (Dungeon.ValidateThreat) 은 물결에 든 몬스터만 보므로 전부 소환하는 진열장 (DevShowcase) 에서 처음 발견 (2026-12-04, 성격 더미 904)
	public class RangedMonsterSkillTest
	{
		[Test]
		public void Every_ranged_monster_asset_has_its_skill_slot()
		{
			List<string> errors = new();
			int ranged = 0;
			foreach (string guid in AssetDatabase.FindAssets("t:Monster"))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				Monster monster = AssetDatabase.LoadAssetAtPath<Monster>(path);
				if (monster == null || monster.Attack is not RangedMonsterAttack attack)
					continue;
				ranged++;
				if (monster.DefaultSkills == null || attack.SkillIndex >= monster.DefaultSkills.Length)
					errors.Add($"{monster.name} (번호 {monster.ID}): 스킬 칸 {attack.SkillIndex} 인데 기본 스킬 {(monster.DefaultSkills == null ? 0 : monster.DefaultSkills.Length)}개");
				else if (monster.DefaultSkills[attack.SkillIndex] == null)
					errors.Add($"{monster.name} (번호 {monster.ID}): 스킬 칸 {attack.SkillIndex} 이 빈 칸");
			}
			Assert.Greater(ranged, 0, "원거리 몬스터를 하나도 못 찾음. 검색이 깨졌나");
			Assert.IsEmpty(errors, string.Join("\n", errors));
		}
	}
}
