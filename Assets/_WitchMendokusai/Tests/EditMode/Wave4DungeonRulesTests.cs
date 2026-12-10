using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class Wave4DungeonRulesTests
	{
		[Test]
		public void OvertimeScaling_IsIdentityAtOrBeforeZero()
		{
			OvertimeScalingSnapshot zero = OvertimeScalingRules.Evaluate(0d);
			OvertimeScalingSnapshot negative = OvertimeScalingRules.Evaluate(-30d);

			Assert.AreEqual(0, zero.OvertimeMinutes);
			Assert.AreEqual(1f, zero.HealthMultiplier);
			Assert.AreEqual(1f, zero.DamageMultiplier);
			Assert.AreEqual(1f, zero.SpawnRateMultiplier);
			Assert.AreEqual(1f, zero.RewardNyangMultiplier);
			Assert.AreEqual(1f, negative.HealthMultiplier);
		}

		[Test]
		public void OvertimeScaling_RampsMonotonicallyAndCapsSpawnRate()
		{
			OvertimeScalingSnapshot min2 = OvertimeScalingRules.Evaluate(120d);
			OvertimeScalingSnapshot min10 = OvertimeScalingRules.Evaluate(600d);
			OvertimeScalingSnapshot min30 = OvertimeScalingRules.Evaluate(1800d);

			Assert.AreEqual(2, min2.OvertimeMinutes);
			Assert.Greater(min10.HealthMultiplier, min2.HealthMultiplier);
			Assert.Greater(min10.DamageMultiplier, min2.DamageMultiplier);
			Assert.Greater(min10.RewardNyangMultiplier, min2.RewardNyangMultiplier);
			Assert.AreEqual(OvertimeScalingRules.MAX_SPAWN_RATE_MULTIPLIER, min30.SpawnRateMultiplier, 0.0001f);
		}

		[Test]
		public void BloodAltar_PreservesAtLeastOneHpAndCapsLuckBonus()
		{
			int cost = BloodAltarRules.CalculateBloodCost(100, 20f, 0);
			Assert.AreEqual(20, cost);
			Assert.IsTrue(BloodAltarRules.CanOfferBlood(21, 100, 20f, 0));
			Assert.IsFalse(BloodAltarRules.CanOfferBlood(20, 100, 20f, 0));
			Assert.AreEqual(1.0f, BloodAltarRules.RarityLuckBonus(2), 0.0001f);
			Assert.AreEqual(BloodAltarRules.MAX_LUCK_BONUS, BloodAltarRules.RarityLuckBonus(20), 0.0001f);
		}

		[Test]
		public void ChallengeBell_StepsTimerAndComputesGuaranteedChests()
		{
			float remaining = ChallengeBellRules.DEFAULT_DURATION_SECONDS;
			Assert.IsFalse(ChallengeBellRules.StepChallenge(ref remaining, 10f));
			Assert.AreEqual(20f, remaining, 0.0001f);
			Assert.IsTrue(ChallengeBellRules.StepChallenge(ref remaining, 25f));
			Assert.AreEqual(0f, remaining, 0.0001f);
			Assert.AreEqual(1, ChallengeBellRules.GuaranteedChestCount(0));
			Assert.AreEqual(3, ChallengeBellRules.GuaranteedChestCount(2));
		}
	}
}
