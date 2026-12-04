using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 촉수 움직임: 뿌리는 가만, 끝으로 갈수록 크게, 스프링은 목표를 살짝 지나쳤다 가라앉음
	public sealed class TentacleMotionMathTests
	{
		private static readonly float EPSILON = 0.0001f;

		[Test]
		public void The_root_does_not_sway_and_the_tip_sways_the_most()
		{
			float rootMax = 0f;
			float tipMax = 0f;
			for (float time = 0f; time < 5f; time += 0.05f)
			{
				rootMax = Mathf.Max(rootMax, Mathf.Abs(TentacleMotionMath.IdleSway(time, 0, 6, 0, 8f, 2f, 0.5f)));
				tipMax = Mathf.Max(tipMax, Mathf.Abs(TentacleMotionMath.IdleSway(time, 5, 6, 0, 8f, 2f, 0.5f)));
			}
			Assert.That(rootMax, Is.EqualTo(0f).Within(EPSILON));
			Assert.That(tipMax, Is.EqualTo(8f).Within(0.2f));
		}

		[Test]
		public void The_sway_phase_lags_toward_the_tip()
		{
			float middleAtZero = TentacleMotionMath.IdleSway(0f, 3, 7, 0, 8f, 2f, 0.5f);
			float expected = 8f * 0.5f * Mathf.Sin(-3 * 0.5f);
			Assert.That(middleAtZero, Is.EqualTo(expected).Within(EPSILON));
		}

		[Test]
		public void The_spring_overshoots_slightly_and_settles_on_the_target()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = Vector3.zero;
			Vector3 target = Vector3.right * 2f;
			float peak = 0f;
			for (int frame = 0; frame < 600; frame++)
			{
				TentacleMotionMath.SpringStep(ref position, ref velocity, target, 55f, 7f, 1f / 60f, 0f);
				peak = Mathf.Max(peak, position.x);
			}
			Assert.That(peak, Is.GreaterThan(2f));
			Assert.That(peak, Is.LessThan(2.6f));
			Assert.That(position.x, Is.EqualTo(2f).Within(0.01f));
		}

		[Test]
		public void The_speed_limit_caps_how_fast_the_point_moves()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = Vector3.zero;
			for (int frame = 0; frame < 60; frame++)
				TentacleMotionMath.SpringStep(ref position, ref velocity, Vector3.right * 100f, 55f, 7f, 1f / 60f, 9f);
			Assert.That(velocity.magnitude, Is.LessThanOrEqualTo(9f + EPSILON));
		}
	}
}
