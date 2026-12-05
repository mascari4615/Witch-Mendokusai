using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class MonsterRosterTest
	{
		private readonly List<UnityEngine.Object> created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (UnityEngine.Object asset in created)
				UnityEngine.Object.DestroyImmediate(asset);
			created.Clear();
		}

		private Monster NewMonster(MonsterCategory category, MonsterType type = MonsterType.Normal)
		{
			Monster monster = ScriptableObject.CreateInstance<Monster>();
			created.Add(monster);
			SerializedObject serialized = new(monster);
			serialized.FindProperty("<Category>k__BackingField").enumValueIndex = (int)category;
			serialized.FindProperty("<Type>k__BackingField").enumValueIndex = (int)type;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			return monster;
		}

		private MonsterRoster NewRoster(float miniHealthMultiplier, params (Monster Monster, float Weight, int MinMinute, float Cost)[] entries)
		{
			MonsterRoster roster = ScriptableObject.CreateInstance<MonsterRoster>();
			created.Add(roster);
			SerializedObject serialized = new(roster);
			serialized.FindProperty("<MiniHealthMultiplier>k__BackingField").floatValue = miniHealthMultiplier;
			SerializedProperty list = serialized.FindProperty("<Entries>k__BackingField");
			list.arraySize = entries.Length;
			for (int index = 0; index < entries.Length; index++)
			{
				SerializedProperty element = list.GetArrayElementAtIndex(index);
				element.FindPropertyRelative("<Monster>k__BackingField").objectReferenceValue = entries[index].Monster;
				element.FindPropertyRelative("<Weight>k__BackingField").floatValue = entries[index].Weight;
				element.FindPropertyRelative("<MinMinute>k__BackingField").intValue = entries[index].MinMinute;
				element.FindPropertyRelative("<Cost>k__BackingField").floatValue = entries[index].Cost;
			}
			serialized.ApplyModifiedPropertiesWithoutUndo();
			return roster;
		}

		[Test]
		public void Pick_can_return_a_champion_when_champions_are_included()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 2f), (champion, 1f, 0, 50f));

			// 분류 가중치 70 : 25 : 5 에서 후보가 있는 분류는 기본과 보스급. 높은 굴림은 보스급 쪽
			Assert.AreEqual(1, roster.PickIndex(0, 0.99f, 0f));
		}

		[Test]
		public void Pick_never_returns_a_champion_when_champions_are_excluded()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 2f), (champion, 1f, 0, 50f));

			for (float roll = 0f; roll < 1f; roll += 0.1f)
				Assert.AreEqual(0, roster.PickIndex(0, roll, 0f, false));
		}

		[Test]
		public void Pick_with_only_champions_and_champions_excluded_finds_nothing()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (champion, 1f, 0, 50f));

			Assert.AreEqual(RosterRules.NONE, roster.PickIndex(0, 0.5f, 0.5f, false));
		}

		[Test]
		public void PickChampionIndex_skips_non_champions()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 2f), (champion, 1f, 0, 50f));

			Assert.AreEqual(1, roster.PickChampionIndex(0, 0f));
			Assert.AreEqual(1, roster.PickChampionIndex(0, 0.99f));
		}

		[Test]
		public void PickChampionIndex_waits_for_the_champions_min_minute()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (champion, 1f, 3, 50f));

			Assert.AreEqual(RosterRules.NONE, roster.PickChampionIndex(2, 0f));
			Assert.AreEqual(0, roster.PickChampionIndex(3, 0f));
		}

		[Test]
		public void BossSlotsReady_passes_when_every_slot_has_a_champion()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (champion, 1f, 2, 50f));

			Assert.DoesNotThrow(() => roster.RequireBossSlotsReady(new List<float> { 120f, 240f }));
		}

		[Test]
		public void BossSlotsReady_throws_when_a_slot_comes_before_any_champion_is_available()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (champion, 1f, 3, 50f));

			Assert.Throws<InvalidOperationException>(() => roster.RequireBossSlotsReady(new List<float> { 120f }));
		}

		[Test]
		public void BossSlotsReady_throws_when_the_roster_has_no_champion()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 2f));

			Assert.Throws<InvalidOperationException>(() => roster.RequireBossSlotsReady(new List<float> { 60f }));
		}

		[Test]
		public void BossSlotsReady_with_no_slots_needs_nothing()
		{
			MonsterRoster roster = NewRoster(1f);

			Assert.DoesNotThrow(() => roster.RequireBossSlotsReady(new List<float>()));
		}

		[Test]
		public void BudgetReady_demands_a_cost_for_champions_unless_they_are_slotted()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (champion, 1f, 0, 0f));

			Assert.Throws<InvalidOperationException>(() => roster.RequireBudgetReady(200f, false));
			Assert.DoesNotThrow(() => roster.RequireBudgetReady(200f, true));
		}

		[Test]
		public void BudgetReady_still_demands_a_cost_for_non_champions_when_bosses_are_slotted()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 0f));

			Assert.Throws<InvalidOperationException>(() => roster.RequireBudgetReady(200f, true));
		}

		[Test]
		public void BudgetReady_rejects_a_cost_above_the_credit_cap()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 300f));

			Assert.Throws<InvalidOperationException>(() => roster.RequireBudgetReady(200f, false));
		}

		[Test]
		public void ScaleMultiplierOf_applies_only_to_mini_monsters()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			Monster mini = NewMonster(MonsterCategory.Mini);
			Monster boss = NewMonster(MonsterCategory.Basic, MonsterType.Boss);
			MonsterRoster roster = NewRoster(1f, (basic, 1f, 0, 2f), (mini, 1f, 0, 25f));
			SerializedObject serialized = new(roster);
			serialized.FindProperty("<MiniScaleMultiplier>k__BackingField").floatValue = 1.4f;
			serialized.ApplyModifiedPropertiesWithoutUndo();

			Assert.AreEqual(1f, roster.ScaleMultiplierOf(basic), 0.0001f);
			Assert.AreEqual(1.4f, roster.ScaleMultiplierOf(mini), 0.0001f);
			Assert.AreEqual(1f, roster.ScaleMultiplierOf(boss), 0.0001f);
		}

		[Test]
		public void HealthMultiplierOf_applies_only_to_mini_monsters()
		{
			Monster basic = NewMonster(MonsterCategory.Basic);
			Monster mini = NewMonster(MonsterCategory.Mini);
			Monster boss = NewMonster(MonsterCategory.Basic, MonsterType.Boss);
			MonsterRoster roster = NewRoster(10f, (basic, 1f, 0, 2f), (mini, 1f, 0, 25f));

			Assert.AreEqual(1f, roster.HealthMultiplierOf(basic), 0.0001f);
			Assert.AreEqual(10f, roster.HealthMultiplierOf(mini), 0.0001f);
			Assert.AreEqual(1f, roster.HealthMultiplierOf(boss), 0.0001f);
		}
	}
}
