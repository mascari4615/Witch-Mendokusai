using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class EliteTierRulesTests
	{
		private const float CAP = 200f;

		private static readonly EliteTierCandidate[] TIERS =
		{
			new EliteTierCandidate(10f, 0, 3f),
			new EliteTierCandidate(4f, 1, 5f),
			new EliteTierCandidate(2f, 2, 8f),
		};

		[Test]
		public void LowRollIsRegular()
		{
			Assert.AreEqual(EliteTierRules.REGULAR, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.0f));
			Assert.AreEqual(EliteTierRules.REGULAR, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.83f));
		}

		[Test]
		public void RollWalksThroughTiersByWeight()
		{
			// 합 100: 일반 0..84, 층0 84..94, 층1 94..98, 층2 98..100
			Assert.AreEqual(0, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.85f));
			Assert.AreEqual(0, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.93f));
			Assert.AreEqual(1, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.95f));
			Assert.AreEqual(2, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 0.99f));
		}

		[Test]
		public void RollOfOneStillPicksTheLastTier()
		{
			Assert.AreEqual(2, EliteTierRules.Pick(TIERS, 84f, 5, 2f, CAP, 1f));
		}

		[Test]
		public void TierBeforeItsMinimumMinuteIsNotOffered()
		{
			// 분 0 에는 층0 만. 합 94, 높은 롤도 층0
			Assert.AreEqual(0, EliteTierRules.Pick(TIERS, 84f, 0, 2f, CAP, 0.99f));
			// 분 1 에는 층1 까지. 합 98
			Assert.AreEqual(1, EliteTierRules.Pick(TIERS, 84f, 1, 2f, CAP, 0.999f));
		}

		[Test]
		public void TierWhoseCostExceedsTheCapIsNotOffered()
		{
			// 기본 값 30: 층0 90, 층1 150, 층2 240. 상한 200 이면 층2 는 빠짐
			Assert.AreEqual(1, EliteTierRules.Pick(TIERS, 84f, 5, 30f, CAP, 0.999f));
			// 상한 100 이면 층1 도 빠짐
			Assert.AreEqual(0, EliteTierRules.Pick(TIERS, 84f, 5, 30f, 100f, 0.999f));
		}

		[Test]
		public void NoOfferableTierMeansRegular()
		{
			Assert.AreEqual(EliteTierRules.REGULAR, EliteTierRules.Pick(TIERS, 84f, 5, 100f, 100f, 0.999f));
		}

		[Test]
		public void ZeroRegularWeightAlwaysPicksATier()
		{
			Assert.AreEqual(0, EliteTierRules.Pick(TIERS, 0f, 5, 2f, CAP, 0f));
		}

		[Test]
		public void NothingWeightedIsRegular()
		{
			Assert.AreEqual(EliteTierRules.REGULAR, EliteTierRules.Pick(new EliteTierCandidate[0], 0f, 5, 2f, CAP, 0.5f));
		}

		[Test]
		public void CostMultipliesAndNeverDropsBelowOne()
		{
			Assert.AreEqual(12f, EliteTierRules.Cost(4f, 3f), 0.0001f);
			Assert.AreEqual(4f, EliteTierRules.Cost(4f, 0.2f), 0.0001f);
		}
	}
}
