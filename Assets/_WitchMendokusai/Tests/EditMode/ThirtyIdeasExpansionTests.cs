using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class ThirtyIdeasExpansionTests
	{
		private const string TEST_HISTORY_KEY = "WM_TEST_HISTORY_TEMP";
		private const string TEST_CLUTTER_KEY = "WM_TEST_CLUTTER_TEMP";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(TEST_HISTORY_KEY);
			PlayerPrefs.DeleteKey(TEST_CLUTTER_KEY);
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
		public void CurseRelicTransmuteAndGoblin_FollowDomainRules()
		{
			CurseContractSpec curse = CurseContractRules.SpecOf(CurseContractId.GlassCannon);
			Assert.AreEqual(20, curse.MaxHpPenaltyPercent);
			Assert.AreEqual(40, curse.DamageBonusPercent);

			RunRelicInventory inv = new();
			Assert.IsTrue(inv.TryAcquire(RunRelicId.BerserkHeart));
			Assert.IsFalse(inv.TryAcquire(RunRelicId.BerserkHeart));
			Assert.Greater(inv.ComputeTotalBonuses().DamageBonus, 0);

			Assert.IsTrue(CardTransmuteRules.CanTransmute(CardRarity.Common, CardRarity.Common, out CardRarity rare));
			Assert.AreEqual(CardRarity.Rare, rare);
			Assert.IsFalse(CardTransmuteRules.CanTransmute(CardRarity.Epic, CardRarity.Epic, out CardRarity _));

			Assert.AreEqual(TreasureGoblinRules.NYANG_PER_THRESHOLD * 2, TreasureGoblinRules.ThresholdNyangDrops(0.9f, 0.4f));
		}

		[Test]
		public void WaveC_GuardBreakBarrelMissionWeatherAndModesWork()
		{
			Assert.IsTrue(GuardBreakRules.IsParrySuccess(0.2f));
			Assert.IsFalse(GuardBreakRules.IsParrySuccess(0.5f));
			Assert.Greater(HazardBarrelRules.ChainDamage(100, 2), 100);

			SuddenMissionState noHit = SuddenMissionState.Create(SuddenMissionType.NoHitSurvival, 10f, 1);
			noHit.Tick(10f);
			Assert.IsTrue(noHit.Completed);

			MidBossBountyRules.BuildPair(42, out MidBossBountyOption off, out MidBossBountyOption util);
			Assert.AreNotEqual(off.RewardRelic, util.RewardRelic);
			Assert.IsTrue(SecretMerchantRules.CanOpenPortal(45));
			Assert.IsTrue(BossRushRules.IsRushComplete(BossRushRules.TOTAL_STAGES));

			WeeklyChallengeSpec weekly = WeeklyChallengeRules.SpecForDate(new DateTime(2026, 12, 11));
			Assert.Greater(weekly.YearWeekKey, 202600);
		}

		[Test]
		public void WaveD_MetaProgressionAndDungeonHistoryPersist()
		{
			Assert.Greater(WeaponEvolutionBranchRules.BonusOf(WeaponEvolutionBranch.BossExecution).DamageBonus, 0);
			Assert.AreEqual(4, BestiaryMasteryRules.TierForKills(12000));

			RunPotionBelt belt = new();
			Assert.IsTrue(belt.Equip(0, RunPotionType.EmergencyInvincibility));
			Assert.AreEqual(1, belt.RemainingCount);
			Assert.IsTrue(belt.TryConsume(0, out RunPotionType potion));
			Assert.AreEqual(RunPotionType.EmergencyInvincibility, potion);
			Assert.AreEqual(0, belt.RemainingCount);

			CardSynergyBonuses tree = DollTraitTreeRules.ComputeTreeBonus(3, 2);
			Assert.AreEqual(18, tree.DamageBonus);
			Assert.AreEqual(10, tree.AttackSpeedBonus);
			Assert.AreEqual(300, UpgradePresetRules.TotalRefundGold(new[] { 100, 200 }));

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
		public void WaveE_UxAccessibilityAchievementsAndShareCodeRoundTrip()
		{
			VisualClutterSettings.SetEffectAlpha(0.1f, TEST_CLUTTER_KEY);
			Assert.AreEqual(VisualClutterSettings.MIN_ALPHA, VisualClutterSettings.GetEffectAlpha(TEST_CLUTTER_KEY), 0.0001f);

			BossPracticeSession practice = new();
			practice.RecordAttempt(true);
			practice.RecordAttempt(false);
			Assert.AreEqual(0.5f, practice.SuccessRate, 0.0001f);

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
