using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 뻗는 정도: 멀면 0, 가까우면 1, 사이는 단조롭게 증가, 문턱이 겹쳐도 깨지지 않음
	public sealed class ReachWeightMathTests
	{
		private static readonly float START = 6f;
		private static readonly float FULL = 2f;
		private static readonly float EPSILON = 0.0001f;

		[Test]
		public void Far_targets_give_zero_and_close_targets_give_one()
		{
			Assert.That(ReachWeightMath.Weight(10f, START, FULL), Is.EqualTo(0f).Within(EPSILON));
			Assert.That(ReachWeightMath.Weight(START, START, FULL), Is.EqualTo(0f).Within(EPSILON));
			Assert.That(ReachWeightMath.Weight(FULL, START, FULL), Is.EqualTo(1f).Within(EPSILON));
			Assert.That(ReachWeightMath.Weight(0.5f, START, FULL), Is.EqualTo(1f).Within(EPSILON));
		}

		[Test]
		public void The_weight_rises_smoothly_as_the_target_comes_closer()
		{
			float previous = -1f;
			for (float distance = START; distance >= FULL; distance -= 0.25f)
			{
				float weight = ReachWeightMath.Weight(distance, START, FULL);
				Assert.That(weight, Is.GreaterThanOrEqualTo(previous));
				previous = weight;
			}
			Assert.That(ReachWeightMath.Weight((START + FULL) * 0.5f, START, FULL), Is.EqualTo(0.5f).Within(EPSILON));
		}

		[Test]
		public void Equal_thresholds_act_as_a_step_without_dividing_by_zero()
		{
			Assert.That(ReachWeightMath.Weight(1f, 3f, 3f), Is.EqualTo(1f));
			Assert.That(ReachWeightMath.Weight(4f, 3f, 3f), Is.EqualTo(0f));
		}

		[Test]
		public void Staggered_chains_start_one_after_another_and_all_finish_together()
		{
			float spread = 0.4f;
			Assert.That(ReachWeightMath.Staggered(1f, 0, 3, spread), Is.EqualTo(1f).Within(EPSILON));
			Assert.That(ReachWeightMath.Staggered(1f, 2, 3, spread), Is.EqualTo(1f).Within(EPSILON));
			Assert.That(ReachWeightMath.Staggered(0.2f, 2, 3, spread), Is.EqualTo(0f).Within(EPSILON));
			Assert.That(ReachWeightMath.Staggered(0.2f, 0, 3, spread), Is.GreaterThan(ReachWeightMath.Staggered(0.2f, 2, 3, spread)));
			Assert.That(ReachWeightMath.Staggered(0.5f, 1, 1, spread), Is.EqualTo(ReachWeightMath.Staggered(0.5f, 0, 1, spread)).Within(EPSILON));
		}
	}
}
