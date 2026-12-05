using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class DungeonAppearancesTest
	{
		private readonly List<Object> created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (Object asset in created)
				Object.DestroyImmediate(asset);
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

		private MonsterRoster NewRoster(params (Monster Monster, float Weight, int MinMinute)[] entries)
		{
			MonsterRoster roster = ScriptableObject.CreateInstance<MonsterRoster>();
			created.Add(roster);
			SerializedObject serialized = new(roster);
			SerializedProperty list = serialized.FindProperty("<Entries>k__BackingField");
			list.arraySize = entries.Length;
			for (int index = 0; index < entries.Length; index++)
			{
				SerializedProperty element = list.GetArrayElementAtIndex(index);
				element.FindPropertyRelative("<Monster>k__BackingField").objectReferenceValue = entries[index].Monster;
				element.FindPropertyRelative("<Weight>k__BackingField").floatValue = entries[index].Weight;
				element.FindPropertyRelative("<MinMinute>k__BackingField").intValue = entries[index].MinMinute;
			}
			serialized.ApplyModifiedPropertiesWithoutUndo();
			return roster;
		}

		private Dungeon NewDungeon(DungeonSpawnMode mode, MonsterRoster roster, int timeBySecond, params float[] bossSlotSeconds)
		{
			Dungeon dungeon = ScriptableObject.CreateInstance<Dungeon>();
			created.Add(dungeon);
			SerializedObject serialized = new(dungeon);
			serialized.FindProperty("<SpawnMode>k__BackingField").enumValueIndex = (int)mode;
			serialized.FindProperty("<Roster>k__BackingField").objectReferenceValue = roster;
			serialized.FindProperty("<TimeBySecond>k__BackingField").intValue = timeBySecond;
			SerializedProperty slots = serialized.FindProperty("<SpawnBudget>k__BackingField").FindPropertyRelative("<BossSlotSeconds>k__BackingField");
			slots.arraySize = bossSlotSeconds.Length;
			for (int index = 0; index < bossSlotSeconds.Length; index++)
				slots.GetArrayElementAtIndex(index).floatValue = bossSlotSeconds[index];
			serialized.ApplyModifiedPropertiesWithoutUndo();
			return dungeon;
		}

		private static DungeonAppearance Single(Dungeon dungeon, Monster monster) => dungeon.Appearances().Single(appearance => appearance.Monster == monster);

		[Test]
		public void Timetable_wave_gives_its_time_range()
		{
			Monster monster = NewMonster(MonsterCategory.Basic);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Timetable, null, 600);
			dungeon.MonsterWaves = new List<MonsterWave> { new MonsterWave { Monsters = new[] { monster }, StartTime = 30f, EndTime = 90f } };

			DungeonAppearance appearance = Single(dungeon, monster);

			Assert.AreEqual(DungeonAppearanceKind.Wave, appearance.Kind);
			Assert.AreEqual(30f, appearance.StartSeconds, 0.0001f);
			Assert.AreEqual(90f, appearance.EndSeconds, 0.0001f);
		}

		[Test]
		public void Once_wave_ends_when_it_starts()
		{
			Monster boss = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Timetable, null, 600);
			dungeon.MonsterWaves = new List<MonsterWave> { new MonsterWave { Monsters = new[] { boss }, StartTime = 300f, EndTime = 3600f, Once = true } };

			DungeonAppearance appearance = Single(dungeon, boss);

			Assert.AreEqual(300f, appearance.StartSeconds, 0.0001f);
			Assert.AreEqual(300f, appearance.EndSeconds, 0.0001f);
		}

		[Test]
		public void Timetable_dungeon_ignores_an_assigned_roster()
		{
			Monster monster = NewMonster(MonsterCategory.Basic);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Timetable, NewRoster((monster, 1f, 0)), 600);

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Budget_roster_entry_starts_at_its_min_minute_and_lasts_to_the_end_of_the_run()
		{
			Monster monster = NewMonster(MonsterCategory.Basic);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((monster, 2f, 3)), 600);

			DungeonAppearance appearance = Single(dungeon, monster);

			Assert.AreEqual(DungeonAppearanceKind.Roster, appearance.Kind);
			Assert.AreEqual(180f, appearance.StartSeconds, 0.0001f);
			Assert.AreEqual(600f, appearance.EndSeconds, 0.0001f);
		}

		[Test]
		public void Budget_roster_entry_with_zero_weight_never_appears()
		{
			Monster monster = NewMonster(MonsterCategory.Basic);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((monster, 0f, 0)), 600);

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Champion_without_slots_is_bought_like_any_roster_entry()
		{
			Monster champion = NewMonster(MonsterCategory.Champion);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((champion, 1f, 2)), 600);

			DungeonAppearance appearance = Single(dungeon, champion);

			Assert.AreEqual(DungeonAppearanceKind.Roster, appearance.Kind);
			Assert.AreEqual(120f, appearance.StartSeconds, 0.0001f);
		}

		[Test]
		public void Champion_with_slots_appears_once_at_the_earliest_slot_it_can_fill()
		{
			Monster early = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			Monster late = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((early, 1f, 0), (late, 1f, 3)), 600, 120f, 240f);

			DungeonAppearance earlyAppearance = Single(dungeon, early);
			DungeonAppearance lateAppearance = Single(dungeon, late);

			Assert.AreEqual(DungeonAppearanceKind.BossSlot, earlyAppearance.Kind);
			Assert.AreEqual(120f, earlyAppearance.StartSeconds, 0.0001f);
			Assert.AreEqual(120f, earlyAppearance.EndSeconds, 0.0001f);
			Assert.AreEqual(240f, lateAppearance.StartSeconds, 0.0001f);
		}

		[Test]
		public void Champion_that_no_slot_can_reach_never_appears()
		{
			Monster champion = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((champion, 1f, 9)), 600, 120f, 240f);

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Budget_dungeon_does_not_list_leftover_timetable_waves()
		{
			Monster monster = NewMonster(MonsterCategory.Basic);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, null, 600);
			dungeon.MonsterWaves = new List<MonsterWave> { new MonsterWave { Monsters = new[] { monster }, StartTime = 0f, EndTime = 90f } };

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Roster_entry_of_a_category_with_zero_weight_never_appears()
		{
			Monster mini = NewMonster(MonsterCategory.Mini);
			MonsterRoster roster = NewRoster((mini, 1f, 0));
			SerializedObject serialized = new(roster);
			serialized.FindProperty("<MiniWeight>k__BackingField").floatValue = 0f;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, roster, 600);

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Entries_that_start_after_the_dungeon_ends_never_appear()
		{
			Monster late = NewMonster(MonsterCategory.Basic);
			Monster lateBoss = NewMonster(MonsterCategory.Champion, MonsterType.Boss);
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, NewRoster((late, 1f, 10), (lateBoss, 1f, 0)), 600, 700f);

			Assert.IsEmpty(dungeon.Appearances());
		}

		[Test]
		public void Budget_dungeon_without_a_roster_lists_nothing()
		{
			Dungeon dungeon = NewDungeon(DungeonSpawnMode.Budget, null, 600);

			Assert.IsEmpty(dungeon.Appearances());
		}
	}
}
