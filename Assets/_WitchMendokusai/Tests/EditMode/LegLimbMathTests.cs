using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 두 마디 다리: 마디 길이가 늘 같고, 위로 굽고, 닿지 못하면 펴고, 너무 가까워도 깨지지 않음
	public sealed class LegLimbMathTests
	{
		private static readonly float UPPER = 0.4f;
		private static readonly float LOWER = 0.3f;
		private static readonly float EPSILON = 0.0005f;

		[Test]
		public void Both_segments_keep_their_length_when_the_foot_is_reachable()
		{
			Vector3 hip = new Vector3(0f, 0.5f, 0f);
			Vector3 foot = new Vector3(0.4f, 0f, 0.1f);

			Vector3 knee = LegLimbMath.Knee(hip, foot, UPPER, LOWER, Vector3.up);

			Assert.That(Vector3.Distance(hip, knee), Is.EqualTo(UPPER).Within(EPSILON));
			Assert.That(Vector3.Distance(knee, foot), Is.EqualTo(LOWER).Within(EPSILON));
		}

		[Test]
		public void A_fully_stretched_leg_still_bows_by_the_minimum_ratio()
		{
			Vector3 hip = Vector3.zero;
			Vector3 foot = new Vector3(1f, 0f, 0f);
			Vector3 straightKnee = new Vector3(0.5f, 0f, 0f);

			Vector3 knee = LegLimbMath.EnsureBow(hip, foot, straightKnee, Vector3.up, 0.2f);

			Assert.That(knee.x, Is.EqualTo(0.5f).Within(EPSILON));
			Assert.That(knee.y, Is.EqualTo(0.2f).Within(EPSILON));
		}

		[Test]
		public void The_visible_bend_goes_sideways_of_the_leg_so_it_shows_from_above()
		{
			// 다리가 옆으로 뻗으면 몸 앞쪽 (z) 으로, 앞으로 뻗으면 몸 바깥쪽 (x) 으로 굽음
			Vector3 sideways = LegLimbMath.VisibleBend(Vector3.zero, new Vector3(1f, -0.3f, 0f), Vector3.forward, Vector3.right, 1f, 0.8f);
			Assert.That(sideways.z, Is.EqualTo(0.8f).Within(EPSILON));
			Assert.That(sideways.y, Is.EqualTo(1f).Within(EPSILON));

			Vector3 forwardLeg = LegLimbMath.VisibleBend(Vector3.zero, new Vector3(0f, -0.3f, 1f), Vector3.forward, Vector3.right, 1f, 0.8f);
			Assert.That(forwardLeg.x, Is.EqualTo(0.8f).Within(EPSILON));
			Assert.That(forwardLeg.y, Is.EqualTo(1f).Within(EPSILON));
		}

		[Test]
		public void A_knee_that_already_bows_enough_is_left_alone()
		{
			Vector3 hip = Vector3.zero;
			Vector3 foot = new Vector3(1f, 0f, 0f);
			Vector3 bentKnee = new Vector3(0.5f, 0.4f, 0f);

			Vector3 knee = LegLimbMath.EnsureBow(hip, foot, bentKnee, Vector3.up, 0.2f);

			Assert.That(Vector3.Distance(knee, bentKnee), Is.LessThan(EPSILON));
		}

		[Test]
		public void The_knee_bends_toward_the_bend_direction()
		{
			Vector3 hip = new Vector3(0f, 0.3f, 0f);
			Vector3 foot = new Vector3(0.5f, 0f, 0f);
			Vector3 midpoint = (hip + foot) * 0.5f;

			Vector3 knee = LegLimbMath.Knee(hip, foot, UPPER, LOWER, Vector3.up);

			Assert.That(knee.y, Is.GreaterThan(midpoint.y));
		}

		[Test]
		public void The_leg_straightens_when_the_foot_is_out_of_reach()
		{
			Vector3 hip = Vector3.zero;
			Vector3 foot = new Vector3(2f, 0f, 0f);

			Vector3 knee = LegLimbMath.Knee(hip, foot, UPPER, LOWER, Vector3.up);

			Assert.That(knee.y, Is.EqualTo(0f).Within(EPSILON));
			Assert.That(knee.x, Is.EqualTo(2f * UPPER / (UPPER + LOWER)).Within(EPSILON));
		}

		[Test]
		public void A_foot_under_the_hip_still_gives_a_finite_knee_off_the_axis()
		{
			Vector3 hip = new Vector3(0f, 0.5f, 0f);
			Vector3 foot = new Vector3(0f, 0f, 0f);

			Vector3 knee = LegLimbMath.Knee(hip, foot, UPPER, LOWER, Vector3.up);

			Assert.That(float.IsNaN(knee.x) || float.IsNaN(knee.y) || float.IsNaN(knee.z), Is.False);
			Assert.That(Vector3.Distance(hip, knee), Is.EqualTo(UPPER).Within(EPSILON));
		}

		[Test]
		public void Foot_on_the_hip_does_not_produce_nan()
		{
			Vector3 knee = LegLimbMath.Knee(Vector3.one, Vector3.one, UPPER, LOWER, Vector3.up);

			Assert.That(float.IsNaN(knee.x) || float.IsNaN(knee.y) || float.IsNaN(knee.z), Is.False);
		}
	}
}
