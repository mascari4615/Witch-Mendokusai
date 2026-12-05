using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class RosterRulesTests
	{
		private static readonly CategoryWeights WEIGHTS = new CategoryWeights(70f, 25f, 5f);

		private static RosterCandidate Basic(float weight, int minMinute = 0) => new RosterCandidate(MonsterCategory.Basic, weight, minMinute);

		private static RosterCandidate Mini(float weight, int minMinute = 0) => new RosterCandidate(MonsterCategory.Mini, weight, minMinute);

		private static RosterCandidate Champion(float weight, int minMinute = 0) => new RosterCandidate(MonsterCategory.Champion, weight, minMinute);

		[Test]
		public void EmptyRosterPicksNothing()
		{
			Assert.AreEqual(RosterRules.NONE, RosterRules.Pick(new RosterCandidate[0], WEIGHTS, 10, 0.5f, 0.5f));
		}

		[Test]
		public void CategoryRollWalksThroughCategoriesByWeight()
		{
			RosterCandidate[] roster = { Basic(1f), Mini(1f), Champion(1f) };

			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 10, 0.0f, 0f));
			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 10, 0.69f, 0f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 10, 0.71f, 0f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 10, 0.94f, 0f));
			Assert.AreEqual(2, RosterRules.Pick(roster, WEIGHTS, 10, 0.96f, 0f));
		}

		[Test]
		public void RollOfOneStillPicksTheLastCategory()
		{
			RosterCandidate[] roster = { Basic(1f), Mini(1f), Champion(1f) };

			Assert.AreEqual(2, RosterRules.Pick(roster, WEIGHTS, 10, 1f, 1f));
		}

		[Test]
		public void CategoryWithoutCandidatesIsDroppedAndTheRestRenormalize()
		{
			// 보스급이 없으면 5 는 사라지고 잡몹 70 : 중간 25 로만 갈림
			RosterCandidate[] roster = { Basic(1f), Mini(1f) };

			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 10, 0.73f, 0f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 10, 0.75f, 0f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 10, 0.999f, 0f));
		}

		[Test]
		public void CategoryWithZeroWeightIsNeverPicked()
		{
			RosterCandidate[] roster = { Basic(1f), Champion(1f) };
			CategoryWeights noChampion = new CategoryWeights(70f, 25f, 0f);

			Assert.AreEqual(0, RosterRules.Pick(roster, noChampion, 10, 0.999f, 0f));
		}

		[Test]
		public void AllCategoryWeightsZeroPicksNothing()
		{
			RosterCandidate[] roster = { Basic(1f), Mini(1f) };

			Assert.AreEqual(RosterRules.NONE, RosterRules.Pick(roster, new CategoryWeights(0f, 0f, 0f), 10, 0.5f, 0.5f));
		}

		[Test]
		public void EntryBeforeItsMinimumMinuteIsSkipped()
		{
			RosterCandidate[] roster = { Basic(1f), Basic(1f, 5) };

			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 4, 0f, 0.99f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 5, 0f, 0.99f));
		}

		[Test]
		public void CategoryWhoseEntriesAreAllLockedIsDropped()
		{
			RosterCandidate[] roster = { Basic(1f), Champion(1f, 10) };

			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 3, 0.999f, 0f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 10, 0.999f, 0f));
		}

		[Test]
		public void EntryRollSplitsByEntryWeightInsideTheCategory()
		{
			RosterCandidate[] roster = { Basic(3f), Basic(1f) };

			Assert.AreEqual(0, RosterRules.Pick(roster, WEIGHTS, 0, 0f, 0.74f));
			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 0, 0f, 0.76f));
		}

		[Test]
		public void EntryWithZeroWeightIsNeverPicked()
		{
			RosterCandidate[] roster = { Basic(0f), Basic(1f) };

			Assert.AreEqual(1, RosterRules.Pick(roster, WEIGHTS, 0, 0f, 0f));
		}

		[Test]
		public void SameRollsGiveTheSameResult()
		{
			RosterCandidate[] roster = { Basic(2f), Basic(1f), Mini(4f), Champion(1f, 8) };

			int first = RosterRules.Pick(roster, WEIGHTS, 9, 0.8f, 0.3f);
			int second = RosterRules.Pick(roster, WEIGHTS, 9, 0.8f, 0.3f);

			Assert.AreEqual(first, second);
		}

		[Test]
		public void OnlyTheMiniCategoryGrowsHealth()
		{
			Assert.AreEqual(10f, RosterRules.HealthMultiplier(MonsterCategory.Mini, 10f), 0.0001f);
			Assert.AreEqual(1f, RosterRules.HealthMultiplier(MonsterCategory.Basic, 10f), 0.0001f);
			Assert.AreEqual(1f, RosterRules.HealthMultiplier(MonsterCategory.Champion, 10f), 0.0001f);
		}

		[Test]
		public void OnlyTheMiniCategoryGrowsSize()
		{
			Assert.AreEqual(1.4f, RosterRules.SizeMultiplier(MonsterCategory.Mini, 1.4f), 0.0001f);
			Assert.AreEqual(1f, RosterRules.SizeMultiplier(MonsterCategory.Basic, 1.4f), 0.0001f);
			Assert.AreEqual(1f, RosterRules.SizeMultiplier(MonsterCategory.Champion, 1.4f), 0.0001f);
		}

		[Test]
		public void MiniSizeMultiplierBelowOneFailsFast()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => RosterRules.SizeMultiplier(MonsterCategory.Mini, 0.5f));
		}

		[Test]
		public void MiniMultiplierBelowOneFailsFast()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => RosterRules.HealthMultiplier(MonsterCategory.Mini, 0.5f));
		}
	}
}
