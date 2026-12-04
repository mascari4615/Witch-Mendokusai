using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 걸음 주기: 빠를수록 주기가 짧고 한계 안, 위상은 0..1 로 돌고, 걸음 창은 한 주기의 앞쪽
	public sealed class GaitMathTests
	{
		private static readonly float EPSILON = 0.0001f;

		[Test]
		public void The_cycle_gets_shorter_with_speed_and_stays_within_limits()
		{
			Assert.That(GaitMath.CyclePeriod(1f, 0.6f, 0.3f, 1.5f), Is.EqualTo(0.6f).Within(EPSILON));
			Assert.That(GaitMath.CyclePeriod(4f, 0.6f, 0.3f, 1.5f), Is.EqualTo(0.3f).Within(EPSILON));
			Assert.That(GaitMath.CyclePeriod(0.1f, 0.6f, 0.3f, 1.5f), Is.EqualTo(1.5f).Within(EPSILON));
			Assert.That(GaitMath.CyclePeriod(0f, 0.6f, 0.3f, 1.5f), Is.EqualTo(1.5f).Within(EPSILON));
		}

		[Test]
		public void Phase_wraps_into_zero_to_one()
		{
			Assert.That(GaitMath.Phase(0.25f, 0.5f), Is.EqualTo(0.75f).Within(EPSILON));
			Assert.That(GaitMath.Phase(3.75f, 0.5f), Is.EqualTo(0.25f).Within(EPSILON));
			Assert.That(GaitMath.Phase(0f, 1f), Is.EqualTo(0f).Within(EPSILON));
		}

		[Test]
		public void The_swing_window_is_the_front_part_of_the_cycle()
		{
			Assert.That(GaitMath.InSwingWindow(0.1f, 0.6f), Is.True);
			Assert.That(GaitMath.InSwingWindow(0.39f, 0.6f), Is.True);
			Assert.That(GaitMath.InSwingWindow(0.4f, 0.6f), Is.False);
			Assert.That(GaitMath.InSwingWindow(0.9f, 0.6f), Is.False);
		}

		[Test]
		public void Two_alternating_groups_never_swing_together_when_the_duty_factor_is_at_least_half()
		{
			for (float clock = 0f; clock < 3f; clock += 0.01f)
			{
				bool first = GaitMath.InSwingWindow(GaitMath.Phase(clock, 0f), 0.6f);
				bool second = GaitMath.InSwingWindow(GaitMath.Phase(clock, 0.5f), 0.6f);
				Assert.That(first && second, Is.False);
			}
		}
	}
}
