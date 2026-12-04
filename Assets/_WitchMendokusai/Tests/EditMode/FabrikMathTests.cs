using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace WitchMendokusai.Tests
{
	// FABRIK: 닿는 목표에는 끝이 닿고, 길이와 뿌리는 그대로, 못 닿으면 곧게 뻗고, 겹쳐도 NaN 이 안 남
	public sealed class FabrikMathTests
	{
		private const int JOINT_COUNT = 5;
		private const int ITERATIONS = 20;
		private static readonly float SEGMENT = 0.5f;
		private static readonly float TOLERANCE = 0.001f;
		private static readonly float DISTANCE_TOLERANCE = 0.0001f;

		private static Vector3[] UprightChain()
		{
			Vector3[] joints = new Vector3[JOINT_COUNT];
			for (int i = 0; i < JOINT_COUNT; i++)
				joints[i] = Vector3.up * (SEGMENT * i);
			return joints;
		}

		private static float[] Lengths()
		{
			float[] lengths = new float[JOINT_COUNT - 1];
			for (int i = 0; i < lengths.Length; i++)
				lengths[i] = SEGMENT;
			return lengths;
		}

		[Test]
		public void The_tip_reaches_a_target_within_reach()
		{
			Vector3[] joints = UprightChain();
			Vector3 target = new Vector3(1f, 0.5f, 0.3f);

			float remaining = FabrikMath.Solve(joints, Lengths(), target, ITERATIONS, TOLERANCE);

			Assert.That(remaining, Is.LessThanOrEqualTo(TOLERANCE));
			Assert.That(Vector3.Distance(joints[JOINT_COUNT - 1], target), Is.LessThanOrEqualTo(TOLERANCE));
		}

		[Test]
		public void The_root_stays_and_every_segment_keeps_its_length()
		{
			Vector3[] joints = UprightChain();

			FabrikMath.Solve(joints, Lengths(), new Vector3(-0.8f, 0.2f, 1f), ITERATIONS, TOLERANCE);

			Assert.That(joints[0], Is.EqualTo(Vector3.zero));
			for (int i = 1; i < JOINT_COUNT; i++)
				Assert.That(Vector3.Distance(joints[i], joints[i - 1]), Is.EqualTo(SEGMENT).Within(DISTANCE_TOLERANCE), $"segment {i}");
		}

		[Test]
		public void An_unreachable_target_stretches_the_chain_straight_toward_it()
		{
			Vector3[] joints = UprightChain();
			Vector3 target = new Vector3(10f, 0f, 0f);

			float remaining = FabrikMath.Solve(joints, Lengths(), target, ITERATIONS, TOLERANCE);

			Assert.That(joints[JOINT_COUNT - 1], Is.EqualTo(new Vector3(SEGMENT * (JOINT_COUNT - 1), 0f, 0f)).Using(Vector3EqualityComparer.Instance));
			Assert.That(remaining, Is.EqualTo(10f - SEGMENT * (JOINT_COUNT - 1)).Within(DISTANCE_TOLERANCE));
		}

		[Test]
		public void A_target_on_the_root_does_not_produce_nan()
		{
			Vector3[] joints = UprightChain();

			FabrikMath.Solve(joints, Lengths(), Vector3.zero, ITERATIONS, TOLERANCE);

			foreach (Vector3 joint in joints)
				Assert.That(float.IsFinite(joint.x + joint.y + joint.z), Is.True);
		}

		[Test]
		public void Joints_stacked_on_one_point_still_solve_without_nan()
		{
			Vector3[] joints = new Vector3[JOINT_COUNT];

			FabrikMath.Solve(joints, Lengths(), new Vector3(0.5f, 0.5f, 0f), ITERATIONS, TOLERANCE);

			foreach (Vector3 joint in joints)
				Assert.That(float.IsFinite(joint.x + joint.y + joint.z), Is.True);
		}

		[Test]
		public void A_tip_already_on_the_target_is_left_alone()
		{
			Vector3[] joints = UprightChain();
			Vector3 target = joints[JOINT_COUNT - 1];

			FabrikMath.Solve(joints, Lengths(), target, ITERATIONS, TOLERANCE);

			Assert.That(joints[2], Is.EqualTo(Vector3.up * (SEGMENT * 2f)).Using(Vector3EqualityComparer.Instance));
		}
	}
}
