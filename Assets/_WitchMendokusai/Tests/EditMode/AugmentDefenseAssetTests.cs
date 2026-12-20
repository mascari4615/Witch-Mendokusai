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
		public void Every_unit_and_enemy_in_the_rules_has_a_picture()
		{
			AugmentDefenseSettings settings = Settings();
			AugmentDefenseContent content = AugmentDefenseContentLoader.LoadContent(settings.Content);

			foreach (AugmentDefenseUnitDefinition unit in content.Units)
				Assert.IsTrue(settings.UnitSprite(unit.Id) != null, unit.Id);
			foreach (AugmentDefenseEnemyKind kind in Enum.GetValues(typeof(AugmentDefenseEnemyKind)))
				Assert.IsTrue(settings.Enemy(kind).Sprite != null, kind.ToString());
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
