using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace WitchMendokusai.Tests
{
	// 발 디딤 수학: 멀어졌을 때만 걸음, 시작과 끝은 제자리, 가운데에서 들림, 이동 방향으로 앞서 디딤
	public sealed class FootStepMathTests
	{
		private static readonly float STEP_DISTANCE = 0.4f;
		private static readonly float TOLERANCE = 0.0001f;

		[Test]
		public void ShouldStep_only_when_further_than_the_step_distance()
		{
			Assert.That(FootStepMath.ShouldStep(Vector3.zero, Vector3.right * 0.39f, STEP_DISTANCE), Is.False);
			Assert.That(FootStepMath.ShouldStep(Vector3.zero, Vector3.right * 0.41f, STEP_DISTANCE), Is.True);
		}

		[Test]
		public void Evaluate_starts_at_from_and_ends_at_to_on_the_ground()
		{
			Vector3 from = new Vector3(0f, 0f, 0f);
			Vector3 to = new Vector3(1f, 0f, 2f);

			Assert.That(FootStepMath.Evaluate(from, to, 0f, 0.2f), Is.EqualTo(from).Using(Vector3EqualityComparer.Instance));
			Assert.That(FootStepMath.Evaluate(from, to, 1f, 0.2f), Is.EqualTo(to).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Evaluate_lifts_the_foot_by_the_lift_height_at_the_middle()
		{
			Vector3 middle = FootStepMath.Evaluate(Vector3.zero, Vector3.right, 0.5f, 0.2f);

			Assert.That(middle.y, Is.EqualTo(0.2f).Within(TOLERANCE));
			Assert.That(middle.x, Is.EqualTo(0.5f).Within(TOLERANCE));
		}

		[Test]
		public void Evaluate_clamps_progress_outside_zero_to_one()
		{
			Vector3 to = Vector3.right;

			Assert.That(FootStepMath.Evaluate(Vector3.zero, to, 2f, 0.2f), Is.EqualTo(to).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Step_time_shrinks_as_the_body_speeds_up_within_the_limits()
		{
			Assert.That(FootStepMath.StepSeconds(STEP_DISTANCE, 0f, 0.05f, 0.18f), Is.EqualTo(0.18f));
			Assert.That(FootStepMath.StepSeconds(STEP_DISTANCE, 2f, 0.05f, 0.18f), Is.EqualTo(0.1f).Within(TOLERANCE));
			Assert.That(FootStepMath.StepSeconds(STEP_DISTANCE, 100f, 0.05f, 0.18f), Is.EqualTo(0.05f));
		}

		[Test]
		public void Target_leads_the_rest_position_along_the_flat_move_direction()
		{
			Vector3 target = FootStepMath.Target(Vector3.zero, new Vector3(0f, 5f, 3f), STEP_DISTANCE, 0.5f);

			Assert.That(target, Is.EqualTo(new Vector3(0f, 0f, STEP_DISTANCE * 0.5f)).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Target_stays_at_rest_when_the_body_is_not_moving()
		{
			Vector3 rest = new Vector3(1f, 0f, 1f);

			Assert.That(FootStepMath.Target(rest, Vector3.zero, STEP_DISTANCE, 0.5f), Is.EqualTo(rest));
		}

		[Test]
		public void ClampReach_pulls_a_far_foot_in_and_leaves_a_near_one()
		{
			Vector3 hip = new Vector3(1f, 0.5f, 0f);
			Vector3 far = hip + new Vector3(0f, 0f, 3f);
			Vector3 near = hip + new Vector3(0f, 0f, 0.4f);

			Vector3 clamped = FootStepMath.ClampReach(hip, far, 1f);

			Assert.That(Vector3.Distance(hip, clamped), Is.EqualTo(1f).Within(0.0001f));
			Assert.That(Vector3.Distance(clamped, hip + Vector3.forward), Is.LessThan(0.0001f));
			Assert.That(FootStepMath.ClampReach(hip, near, 1f), Is.EqualTo(near));
			Assert.That(FootStepMath.ClampReach(hip, far, 0f), Is.EqualTo(far));
		}
	}
}
