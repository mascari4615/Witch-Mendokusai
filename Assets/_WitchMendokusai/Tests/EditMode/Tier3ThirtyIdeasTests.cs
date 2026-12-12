using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class Tier3ThirtyIdeasTests
	{
		private const string KEY_MEAL = "WM_T3_MEAL";
		private const string KEY_POLISH = "WM_T3_POLISH";
		private const string KEY_TELE = "WM_T3_TELE";

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(KEY_MEAL);
			PlayerPrefs.DeleteKey(KEY_POLISH);
			PlayerPrefs.DeleteKey(KEY_TELE);
		}

		[Test]
		public void EnemyWeaknessRules_ResolvesDeterministicWeaknessAndBonus()
		{
			UnitStatusType weak = EnemyWeaknessRules.WeaknessOf(10, 999);
			Assert.IsTrue(EnemyWeaknessRules.IsWeaknessHit(10, 999, weak));
			Assert.GreaterOrEqual(EnemyWeaknessRules.ComputeWeaknessBonusDamage(500, false), EnemyWeaknessRules.MIN_WEAKNESS_DAMAGE);
		}

		[Test]
		public void VillagePreRunBuffs_ConsumeAndCountdownCleanly()
		{
			FishingMealBuffStorage.SaveMealBuff(8, 5, 0.2f, KEY_MEAL);
			Assert.IsTrue(FishingMealBuffStorage.TryConsumeMealBuff(out VillagePreRunBuff meal, KEY_MEAL));
			Assert.AreEqual(8, meal.DamageBonus);
			Assert.IsFalse(FishingMealBuffStorage.TryConsumeMealBuff(out VillagePreRunBuff _, KEY_MEAL));

			OrePolishBuffStorage.ApplyPolish(6, 8, 2, KEY_POLISH);
			Assert.IsTrue(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff p1, KEY_POLISH));
			Assert.AreEqual(8, p1.CriticalChance);
			Assert.IsTrue(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff _, KEY_POLISH));
			Assert.IsFalse(OrePolishBuffStorage.TryConsumeOneRun(out VillagePreRunBuff _, KEY_POLISH));
		}

		[Test]
		public void ConstraintSynergyAndBalanceTelemetryWork()
		{
			Assert.AreEqual(1.0f, ConstraintSynergyRules.BonusRewardMultiplier(1), 0.0001f);
			Assert.AreEqual(1.30f, ConstraintSynergyRules.BonusRewardMultiplier(3), 0.0001f);

			BalanceTelemetryStorage.AppendRun("숲", new DungeonRecord { IsCleared = true, Level = 15, KillCount = 200, TotalDamage = 50000 }, KEY_TELE);
			Assert.AreEqual(1, BalanceTelemetryStorage.ReadRows(KEY_TELE).Length);
		}
	}
}
