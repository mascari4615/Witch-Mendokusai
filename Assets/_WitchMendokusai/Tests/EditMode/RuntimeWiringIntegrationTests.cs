using System;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class RuntimeWiringIntegrationTests
	{
		private const string TEST_PREFS_KEY = "WM_TEST_LOADOUT_PRESETS_TEMP";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(TEST_PREFS_KEY);
		}

		[Test]
		public void RunLoadoutPresetStorage_PersistsAndRestoresViaPlayerPrefs()
		{
			RunLoadoutPresetBook book = new();
			book.SaveSlot(1, new LoadoutPresetSlot("보스 공략", 1, 2, new[] { 101, 202 }, new[] { 7 }));

			RunLoadoutPresetStorage.SaveBook(book, TEST_PREFS_KEY);
			RunLoadoutPresetBook loaded = RunLoadoutPresetStorage.LoadBook(TEST_PREFS_KEY);

			Assert.IsTrue(loaded.TryLoadSlot(1, out LoadoutPresetSlot slot));
			Assert.AreEqual("보스 공략", slot.Name);
			Assert.AreEqual(1, slot.DollId);
			Assert.AreEqual(2, slot.ThreatLevel);
			CollectionAssert.AreEqual(new[] { 101, 202 }, slot.EquipmentIds);
			CollectionAssert.AreEqual(new[] { 7 }, slot.ConstraintIds);
		}

		[Test]
		public void DungeonContext_ExposesOvertimeScalingAfterInitialTime()
		{
			DungeonStat stat = new();
			DungeonContext ctx = new(TimeSpan.FromSeconds(1), new System.Collections.Generic.List<DungeonConstraint>(), stat, 60d);

			Assert.IsFalse(ctx.IsOvertime);
			Assert.AreEqual(1f, ctx.OvertimeScaling.HealthMultiplier, 0.0001f);

			for (int i = 0; i < 620; i++)
				ctx.UpdateTime();

			Assert.IsTrue(ctx.IsOvertime);
			Assert.Greater(ctx.OvertimeSeconds, 60d);
			Assert.Greater(ctx.OvertimeScaling.HealthMultiplier, 1.2f);
			Assert.Greater(ctx.OvertimeScaling.SpawnRateMultiplier, 1.1f);
			Assert.Greater(ctx.OvertimeScaling.RewardNyangMultiplier, 1.15f);
		}
	}
}
