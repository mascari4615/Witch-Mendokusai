using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 피격 기울기: 맞은 방향으로 기울고, 스프링으로 돌아오고, 방향 없으면 그대로, 최대각을 안 넘음
	public sealed class HitLeanMathTests
	{
		private static readonly float STIFFNESS = 120f;
		private static readonly float DAMPING = 9f;
		private static readonly float FRAME = 0.016f;
		private static readonly float MAX_DEGREES = 25f;

		private static void Run(ref HitLeanState state, float seconds)
		{
			for (float time = 0f; time < seconds; time += FRAME)
				state.Step(FRAME, STIFFNESS, DAMPING);
		}

		[Test]
		public void A_push_leans_the_top_of_the_body_toward_the_push_direction()
		{
			HitLeanState state = default;
			state.Impulse(Vector3.right, 4f);

			state.Step(FRAME * 4f, STIFFNESS, DAMPING);

			Vector3 tiltedUp = state.Rotation(MAX_DEGREES) * Vector3.up;
			Assert.That(tiltedUp.x, Is.GreaterThan(0.01f));
			Assert.That(Mathf.Abs(tiltedUp.z), Is.LessThan(0.0001f));
		}

		[Test]
		public void The_lean_settles_back_upright()
		{
			HitLeanState state = default;
			state.Impulse(new Vector3(1f, 0f, 1f), 6f);

			Run(ref state, 3f);

			Assert.That(state.lean.magnitude, Is.LessThan(0.001f));
			Assert.That(Quaternion.Angle(state.Rotation(MAX_DEGREES), Quaternion.identity), Is.LessThan(0.1f));
		}

		[Test]
		public void An_impulse_without_a_direction_does_nothing()
		{
			HitLeanState state = default;

			state.Impulse(Vector3.zero, 6f);
			state.Impulse(Vector3.up, 6f);

			Assert.That(state.velocity, Is.EqualTo(Vector2.zero));
		}

		[Test]
		public void The_rotation_never_exceeds_the_max_angle()
		{
			HitLeanState state = default;
			state.lean = new Vector2(5f, 0f);

			Assert.That(Quaternion.Angle(state.Rotation(MAX_DEGREES), Quaternion.identity), Is.EqualTo(MAX_DEGREES).Within(0.01f));
		}

		[Test]
		public void A_long_frame_does_not_blow_the_spring_up()
		{
			HitLeanState state = default;
			state.Impulse(Vector3.right, 6f);

			state.Step(1f, STIFFNESS, DAMPING);

			Assert.That(float.IsFinite(state.lean.x + state.lean.y), Is.True);
			Assert.That(state.lean.magnitude, Is.LessThan(2f));
		}

		[Test]
		public void The_lean_has_no_rotation_when_upright()
		{
			HitLeanState state = default;

			Assert.That(state.Rotation(MAX_DEGREES), Is.EqualTo(Quaternion.identity));
		}
	}
}
