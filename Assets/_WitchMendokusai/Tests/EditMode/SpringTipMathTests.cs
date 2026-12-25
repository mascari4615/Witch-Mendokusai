using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 스프링 끝점 수학: 길이를 지키고, 쉴 자리로 수렴하고, 중력에 처지고, 멈춘 시간에는 그대로
	public sealed class SpringTipMathTests
	{
		private static readonly float LENGTH = 1f;
		private static readonly float STIFFNESS = 60f;
		private static readonly float DAMPING = 6f;
		private static readonly float FRAME = 0.016f;
		private static readonly float TOLERANCE = 0.001f;

		private static void Run(Vector3 pivot, Vector3 restTip, ref Vector3 tip, ref Vector3 velocity, Vector3 gravity, float seconds)
		{
			for (float time = 0f; time < seconds; time += FRAME)
				SpringTipMath.Step(pivot, LENGTH, restTip, ref tip, ref velocity, STIFFNESS, DAMPING, gravity, FRAME);
		}

		[Test]
		public void A_sudden_stop_never_swings_a_bone_past_the_angle_limit()
		{
			Vector3 tip = Vector3.down;
			Vector3 velocity = Vector3.zero;
			for (int frame = 0; frame < 60; frame++)
			{
				// 옆으로 6 m/s 로 가다 30 프레임째에 멈춤
				Vector3 pivot = Vector3.right * (Mathf.Min(frame, 30) * 0.1f);
				SpringTipMath.Step(pivot, 1f, pivot + Vector3.down, ref tip, ref velocity, 60f, 6f, Vector3.zero, 1f / 60f, 20f);
				Assert.That(Vector3.Angle(Vector3.down, tip - pivot), Is.LessThanOrEqualTo(20.1f));
				Assert.That(Vector3.Distance(pivot, tip), Is.EqualTo(1f).Within(0.001f));
			}
		}

		[Test]
		public void Tip_stays_at_the_bone_length_from_the_pivot()
		{
			Vector3 tip = Vector3.up;
			Vector3 velocity = new Vector3(5f, 0f, 0f);

			for (int frame = 0; frame < 120; frame++)
			{
				SpringTipMath.Step(Vector3.zero, LENGTH, Vector3.up, ref tip, ref velocity, STIFFNESS, DAMPING, Vector3.zero, FRAME);
				Assert.That(tip.magnitude, Is.EqualTo(LENGTH).Within(TOLERANCE), $"frame {frame}");
			}
		}

		[Test]
		public void Tip_swings_back_to_the_rest_position_when_nothing_pushes_it()
		{
			Vector3 tip = Vector3.right;
			Vector3 velocity = Vector3.zero;

			Run(Vector3.zero, Vector3.up, ref tip, ref velocity, Vector3.zero, 4f);

			Assert.That(Vector3.Distance(tip, Vector3.up), Is.LessThan(0.01f));
		}

		[Test]
		public void Gravity_settles_the_tip_below_the_rest_position()
		{
			Vector3 tip = Vector3.right;
			Vector3 velocity = Vector3.zero;
			Vector3 restTip = Vector3.right;

			Run(Vector3.zero, restTip, ref tip, ref velocity, new Vector3(0f, -9.8f, 0f), 4f);

			Assert.That(tip.y, Is.LessThan(restTip.y - 0.01f));
		}

		[Test]
		public void Zero_delta_time_changes_nothing()
		{
			Vector3 tip = Vector3.right;
			Vector3 velocity = Vector3.up;

			SpringTipMath.Step(Vector3.zero, LENGTH, Vector3.up, ref tip, ref velocity, STIFFNESS, DAMPING, Vector3.zero, 0f);

			Assert.That(tip, Is.EqualTo(Vector3.right));
			Assert.That(velocity, Is.EqualTo(Vector3.up));
		}

		[Test]
		public void Tip_on_the_pivot_does_not_produce_nan()
		{
			Vector3 tip = Vector3.zero;
			Vector3 velocity = Vector3.zero;

			SpringTipMath.Step(Vector3.zero, LENGTH, Vector3.up, ref tip, ref velocity, STIFFNESS, DAMPING, Vector3.zero, FRAME);

			Assert.That(float.IsFinite(tip.x + tip.y + tip.z), Is.True);
			Assert.That(tip.magnitude, Is.EqualTo(LENGTH).Within(TOLERANCE));
		}

		[Test]
		public void Damping_removes_the_swing_energy_over_time()
		{
			Vector3 tip = Vector3.right;
			Vector3 velocity = Vector3.zero;

			Run(Vector3.zero, Vector3.up, ref tip, ref velocity, Vector3.zero, 4f);

			Assert.That(velocity.magnitude, Is.LessThan(0.01f));
		}
	}
}
