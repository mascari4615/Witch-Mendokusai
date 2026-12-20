using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>증강 타워 디펜스의 자산 연결과, 데모에서 문이 안 보이는지</summary>
	public sealed class AugmentDefenseAssetTests
	{
		private const string SETTINGS_PATH = "Assets/_WitchMendokusai/Domain/AugmentDefense/AugmentDefenseSettings.asset";
		private const string MENU_PATH = "Assets/_WitchMendokusai/Domain/NPC/[Panel] NPCMenu.prefab";

		private static AugmentDefenseSettings Settings() => AssetDatabase.LoadAssetAtPath<AugmentDefenseSettings>(SETTINGS_PATH);

		[Test]
		public void Every_unit_and_enemy_in_the_rules_stands_as_one_model()
		{
			AugmentDefenseSettings settings = Settings();
			AugmentDefenseContent content = AugmentDefenseContentLoader.LoadContent(settings.Content);

			foreach (AugmentDefenseUnitDefinition unit in content.Units)
				AssertStands(settings.Unit(unit.Id), unit.Id);
			foreach (AugmentDefenseEnemyKind kind in Enum.GetValues(typeof(AugmentDefenseEnemyKind)))
				AssertStands(settings.Enemy(kind), kind.ToString());
		}

		// 캐릭터와 몬스터 중 꼭 한 쪽. 캐릭터는 목록에 있어야 하고 몬스터 프리팹에는 본편 몸이 있어야 함
		private static void AssertStands(AugmentDefenseModelArt art, string label)
		{
			Assert.That(art, Is.Not.Null, label);
			Assert.AreNotEqual(string.IsNullOrEmpty(art.AvatarModelId), art.MonsterBody == null, label);
			if (art.MonsterBody == null)
				Assert.That(LeagueFighterModel.Find(art.AvatarModelId).Prefab.GetComponent<Animator>() != null, label);
			else
				Assert.That(art.MonsterBody.GetComponent<MonsterMeshBody>() != null, label);
		}

		[Test]
		public void Settings_reference_every_asset_the_mode_needs()
		{
			AugmentDefenseSettings settings = Settings();

			Assert.IsTrue(settings.Style != null, nameof(settings.Style));
			Assert.IsTrue(settings.Solid != null, nameof(settings.Solid));
			Assert.IsTrue(settings.Shadow != null, nameof(settings.Shadow));
			Assert.IsTrue(settings.Overlay != null, nameof(settings.Overlay));
			Assert.IsNotEmpty(AugmentDefenseContentLoader.LoadCourtyard(settings.Courtyard));
		}

		// 모드로 가는 문은 티메토 허브 하나. 허브가 개발용 목록에서 빠지면 데모에 그대로 드러남
		[Test]
		public void Hub_that_opens_the_mode_stays_hidden_in_release_builds()
		{
			UINPCMenu menu = AssetDatabase.LoadAssetAtPath<GameObject>(MENU_PATH).GetComponentInChildren<UINPCMenu>(true);
			SerializedProperty hidden = new SerializedObject(menu).FindProperty("devBuildOnlyPanels");
			List<int> panels = Enumerable.Range(0, hidden.arraySize).Select(index => hidden.GetArrayElementAtIndex(index).intValue).ToList();

			CollectionAssert.Contains(panels, (int)NPCPanelType.Hub);
		}

		[Test]
		public void Record_round_trips_and_keeps_the_best()
		{
			AugmentDefenseSaveSlice source = new();
			source.Record(4, false);
			source.Record(6, true);
			source.Record(2, false);
			AugmentDefenseSaveSlice loaded = new();

			loaded.Restore(source.Capture());

			Assert.AreEqual(6, loaded.BestWave);
			Assert.AreEqual(1, loaded.Clears);
		}
	}
}
