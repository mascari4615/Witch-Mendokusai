using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class Tier3ThirtyIdeasTests
	{
		private const string KEY_AGG = "WM_T3_AGG";
		private const string KEY_MEAL = "WM_T3_MEAL";
		private const string KEY_POLISH = "WM_T3_POLISH";
		private const string KEY_SUSPEND = "WM_T3_SUSPEND";
		private const string KEY_CB = "WM_T3_CB";
		private const string KEY_AIM = "WM_T3_AIM";
		private const string KEY_DZ = "WM_T3_DZ";
		private const string KEY_TELE = "WM_T3_TELE";
		private const string KEY_BIND_PREFIX = "WM_T3_BIND_";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(KEY_AGG);
			PlayerPrefs.DeleteKey(KEY_MEAL);
			PlayerPrefs.DeleteKey(KEY_POLISH);
			PlayerPrefs.DeleteKey(KEY_SUSPEND);
			PlayerPrefs.DeleteKey(KEY_CB);
			PlayerPrefs.DeleteKey(KEY_AIM);
			PlayerPrefs.DeleteKey(KEY_DZ);
			PlayerPrefs.DeleteKey(KEY_TELE);
			CustomKeybindStorage.ResetBinding("Dash", KEY_BIND_PREFIX);
		}

		[Test]
		public void Wave1_AdvancedCombatMechanicsWork()
		{
			UnitStatusType weak = EnemyWeaknessRules.WeaknessOf(10, 999);
			Assert.IsTrue(EnemyWeaknessRules.IsWeaknessHit(10, 999, weak));
			Assert.GreaterOrEqual(EnemyWeaknessRules.ComputeWeaknessBonusDamage(500, false), EnemyWeaknessRules.MIN_WEAKNESS_DAMAGE);

			Assert.IsTrue(SkillOverchargeRules.IsOvercharged(0.45f));
			Assert.AreEqual(SkillOverchargeRules.OVERCHARGE_DAMAGE_MULT, SkillOverchargeRules.DamageMultiplier(0.45f), 0.0001f);
			Assert.IsTrue(WallSlamRules.TriggersSlam(10f, true));
			Assert.AreEqual(30, FeverOverloadRules.EffectiveDamageBonus(true, 2));
			Assert.IsTrue(JustDashDeflectRules.CanDeflect(16f));

			float mergeRemain = 5f;
			Assert.IsTrue(EliteMergeRules.StepMergeTimer(ref mergeRemain, 6f, true));
		}

		[Test]
		public void Wave2_DungeonSignatureFeedbackAndAggregationWork()
		{
			Assert.AreEqual(3, DynamicMusicLayerRules.TargetIntensityLayer(true, false, 1f));
			Assert.IsTrue(KillMilestoneRules.TryCrossMilestone(99, 100, out int milestone, out int nyang));
			Assert.AreEqual(100, milestone);
			Assert.Greater(nyang, 0);

			BattlefieldDecalRing ring = new();
			ring.Push(0f, 3f);
			ring.Push(1f, 3f);
			Assert.AreEqual(2, ring.ActiveCount);
			ring.Prune(3.5f);
			Assert.AreEqual(1, ring.ActiveCount);

			DamageNumberAggregationSettings.SetEnabled(true, KEY_AGG);
			Assert.IsTrue(DamageNumberAggregationSettings.IsEnabled(KEY_AGG));

			DamageNumberAggregator agg = new();
			agg.Add(7, 100, 1.0f);
			agg.Add(7, 150, 1.1f);
			List<KeyValuePair<int, int>> flushed = new();
			Assert.AreEqual(0, agg.FlushReady(1.2f, flushed));
			Assert.AreEqual(1, agg.FlushReady(1.4f, flushed));
			Assert.AreEqual(250, flushed[0].Value);
		}

		[Test]
		public void Wave3_VillageSynergyBuffsConsumeAndCountdown()
		{
			FishingMealBuffStorage.SaveMealBuff(12, 8, 0.3f, KEY_MEAL);
			Assert.IsTrue(FishingMealBuffStorage.TryConsumeMealBuff(out VillagePreRunBuff meal, KEY_MEAL));
			Assert.AreEqual(12, meal.DamageBonus);
			Assert.IsFalse(FishingMealBuffStorage.TryConsumeMealBuff(out VillagePreRunBuff _, KEY_MEAL));

			OrePolishBuffStorage.ApplyPolish(10, 15, 2, KEY_POLISH);
			Assert.IsTrue(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff p1, KEY_POLISH));
			Assert.AreEqual(15, p1.CriticalChance);
			Assert.IsTrue(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff _, KEY_POLISH));
			Assert.IsFalse(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff _, KEY_POLISH));

			Assert.AreEqual(3, AlchemyScrapBombRules.ChargesFromScraps(6));
			Assert.AreEqual(3, DailyCommissionRules.BuildForDate(new DateTime(2026, 12, 11)).Length);
			Assert.AreEqual(15, MagicBookSynergyRules.PermanentThemeDamageBonus(5));
			Assert.Greater(VillagePetSupportRules.ExtraPickupRadius(VillagePetSupportRole.ExpCollector), 2f);
		}

		[Test]
		public void Wave4_EndgameModesConstraintSynergyAndSuspendWork()
		{
			Assert.AreEqual(3, EndlessTowerRules.FloorForElapsedSeconds(125d));
			Assert.AreEqual(3, DraftArenaRules.RollThreeDistinctIndices(77, 10).Length);
			Assert.AreEqual(WeaponMasteryTier.Prism, WeaponMasteryTierRules.TierForClears(20));
			Assert.AreEqual(1.30f, ConstraintSynergyRules.BonusRewardMultiplier(3), 0.0001f);
			Assert.AreEqual("페이스 +15", GhostRunPaceRules.FormatPaceDelta(115, 100));

			RunSuspendStorage.Save(new SuspendedRunSnapshot("심연", 240, 12, 180, 95, 777), KEY_SUSPEND);
			Assert.IsTrue(RunSuspendStorage.TryLoad(out SuspendedRunSnapshot snap, KEY_SUSPEND));
			Assert.AreEqual("심연", snap.DungeonName);
			Assert.AreEqual(240, snap.ElapsedSeconds);
			Assert.AreEqual(777, snap.Seed);
		}

		[Test]
		public void Wave5_SteamOpsAccessibilityTelemetryAndUgcLoaderWork()
		{
			ColorblindPresetSettings.Set(ColorblindPreset.HighContrast, KEY_CB);
			Assert.AreEqual(ColorblindPreset.HighContrast, ColorblindPresetSettings.Current(KEY_CB));

			AimAssistSettings.SetMode(AimAssistMode.Auto, KEY_AIM);
			AimAssistSettings.SetDeadzone(0.01f, KEY_DZ);
			Assert.AreEqual(AimAssistMode.Auto, AimAssistSettings.GetMode(KEY_AIM));
			Assert.AreEqual(AimAssistSettings.MIN_DEADZONE, AimAssistSettings.GetDeadzone(KEY_DZ), 0.0001f);

			BalanceTelemetryStorage.AppendRun("숲", new DungeonRecord { IsCleared = true, Level = 15, KillCount = 200, TotalDamage = 50000 }, KEY_TELE);
			Assert.AreEqual(1, BalanceTelemetryStorage.ReadRows(KEY_TELE).Length);

			CustomKeybindStorage.SetBinding("Dash", "LeftShift", KEY_BIND_PREFIX);
			Assert.AreEqual("LeftShift", CustomKeybindStorage.GetBinding("Dash", "Space", KEY_BIND_PREFIX));

			Assert.IsTrue(DemoBuildGateRules.IsDungeonAllowed(true, 0));
			Assert.IsFalse(DemoBuildGateRules.IsDungeonAllowed(true, 2));
			Assert.AreEqual(DemoBuildGateRules.DEMO_MAX_THREAT_LEVEL, DemoBuildGateRules.ClampThreatLevel(true, 5));

			string json = "{\"Id\":901,\"Name\":\"유저 화염 카드\",\"DamageBonus\":999,\"AttackSpeedBonus\":15,\"MaxStack\":20}";
			Assert.IsTrue(UgcContentJsonLoader.TryParseCard(json, out UgcCardDefinition ugc));
			Assert.AreEqual(UgcContentJsonLoader.MAX_SAFE_STAT_BONUS, ugc.DamageBonus);
			Assert.AreEqual(UgcContentJsonLoader.MAX_SAFE_STACK, ugc.MaxStack);
		}
	}
}
