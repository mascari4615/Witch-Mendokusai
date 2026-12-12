using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class ThirtyIdeasExpansionTests
	{
		private const string TEST_HISTORY_KEY = "WM_TEST_HISTORY_TEMP";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(TEST_HISTORY_KEY);
			WeaponComboOverdriveRules.Reset();
			DungeonDamageTracker.Reset();
			GamepadRumbleProfile.Reset();
		}

		[Test]
		public void ElementalReaction_ResolvesOverloadShatterAndCorrosion()
		{
			int shockMask = StatusDetonationRules.Bit(UnitStatusType.Shock);
			Assert.IsTrue(ElementalReactionRules.TryResolve(UnitStatusType.Burn, shockMask, out ElementalReactionSpec overload));
			Assert.AreEqual(ElementalReactionType.Overload, overload.Type);
			Assert.AreEqual(UnitStatusType.Shock, overload.ConsumedPartner);

			int bleedMask = StatusDetonationRules.Bit(UnitStatusType.Bleed);
			Assert.IsTrue(ElementalReactionRules.TryResolve(UnitStatusType.Freeze, bleedMask, out ElementalReactionSpec shatter));
			Assert.AreEqual(ElementalReactionType.Shatter, shatter.Type);

			int markMask = StatusDetonationRules.Bit(UnitStatusType.Mark);
			Assert.IsTrue(ElementalReactionRules.TryResolve(UnitStatusType.Poison, markMask, out ElementalReactionSpec corrosion));
			Assert.AreEqual(ElementalReactionType.Corrosion, corrosion.Type);
		}

		[Test]
		public void WeaponComboOverdrive_TriggersEveryRequiredHits()
		{
			for (int i = 0; i < 4; i++)
				Assert.IsFalse(WeaponComboOverdriveRules.RegisterHit(10, 5));
			Assert.IsTrue(WeaponComboOverdriveRules.RegisterHit(10, 5));
			Assert.AreEqual(0f, WeaponComboOverdriveRules.ProgressOf(10, 5), 0.0001f);
		}

		[Test]
		public void RunRelicInventory_AcquiresUniqueAndComputesTunedBonuses()
		{
			RunRelicInventory inv = new();
			Assert.IsTrue(inv.TryAcquire(RunRelicId.BerserkHeart));
			Assert.IsFalse(inv.TryAcquire(RunRelicId.BerserkHeart));
			CardSynergyBonuses bonus = inv.ComputeTotalBonuses();
			Assert.AreEqual(10, bonus.DamageBonus);
			Assert.AreEqual(5, bonus.AttackSpeedBonus);
		}

		[Test]
		public void DungeonHistoryStorage_PersistsLatestRuns()
		{
			DungeonRecord record = new()
			{
				PlayTime = TimeSpan.FromSeconds(420),
				KillCount = 300,
				IsCleared = true,
				TotalDamage = 95000,
				MaxSingleHit = 6200,
			};
			DungeonHistoryStorage.Record("숲 던전", record, TEST_HISTORY_KEY);
			List<DungeonHistoryEntry> loaded = DungeonHistoryStorage.Load(TEST_HISTORY_KEY);
			Assert.AreEqual(1, loaded.Count);
			Assert.AreEqual("숲 던전", loaded[0].DungeonName);
			Assert.IsTrue(loaded[0].IsCleared);
		}

		[Test]
		public void AchievementsShareCodeAndLiveDpsMeterWork()
		{
			DungeonRecord record = new() { IsCleared = true, BossKillCount = 1, MaxSingleHit = 8000 };
			List<SteamAchievementId> unlocked = SteamAchievementRules.EvaluateRun(record, 6, 360d, 0);
			Assert.AreEqual(5, unlocked.Count);

			string code = BuildShareCodeRules.Encode(2, 3, 0x1A2B, new[] { 10, 20, 30 });
			Assert.IsTrue(BuildShareCodeRules.TryDecode(code, out int dollId, out int threat, out int seed, out int[] eqs));
			Assert.AreEqual(2, dollId);
			Assert.AreEqual(3, threat);
			Assert.AreEqual(0x1A2B, seed);
			CollectionAssert.AreEqual(new[] { 10, 20, 30 }, eqs);

			DungeonDamageTracker.RecordHit(10, 500, false);
			string meter = LiveDpsMeterFormatter.FormatTopLine(10d, id => "지팡이");
			StringAssert.Contains("지팡이 50/s", meter);
		}
	}
}
