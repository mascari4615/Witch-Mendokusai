using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace WitchMendokusai.Tests
{
	// 마디 사슬 수학: 앞마디와 늘 같은 거리, 꺾임은 최대각까지만, 겹쳐도 NaN 이 안 남
	public sealed class ChainFollowMathTests
	{
		private const float SPACING = 0.5f;
		private const float MAX_BEND = 30f;
		private static readonly float DISTANCE_TOLERANCE = 0.0001f;
		private static readonly float ANGLE_TOLERANCE = 0.05f;

		private static float[] Spacings(int count)
		{
			float[] spacings = new float[count];
			for (int i = 0; i < count; i++)
				spacings[i] = SPACING;
			return spacings;
		}

		private static Vector3[] StraightChain(int count)
		{
			Vector3[] positions = new Vector3[count];
			ChainFollowMath.Lay(positions, Vector3.zero, Vector3.back, Spacings(count));
			return positions;
		}

		[Test]
		public void Lay_puts_segments_in_a_line_behind_the_head()
		{
			Vector3[] positions = StraightChain(4);

			for (int i = 0; i < positions.Length; i++)
				Assert.That(positions[i], Is.EqualTo(Vector3.back * (SPACING * i)).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Follow_keeps_every_segment_at_spacing_from_the_one_ahead()
		{
			Vector3[] positions = StraightChain(8);
			positions[0] = new Vector3(3f, 0f, 2f);

			ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			for (int i = 1; i < positions.Length; i++)
				Assert.That(Vector3.Distance(positions[i], positions[i - 1]), Is.EqualTo(SPACING).Within(DISTANCE_TOLERANCE));
		}

		[Test]
		public void Follow_drags_the_tail_along_a_straight_pull()
		{
			Vector3[] positions = StraightChain(5);
			positions[0] = Vector3.forward * 10f;

			for (int step = 0; step < 40; step++)
				ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			Assert.That(positions[4].z, Is.EqualTo(10f - SPACING * 4).Within(DISTANCE_TOLERANCE));
			Assert.That(positions[4].x, Is.EqualTo(0f).Within(DISTANCE_TOLERANCE));
		}

		[Test]
		public void Follow_limits_the_bend_between_neighbouring_segments()
		{
			Vector3[] positions = StraightChain(10);
			// 머리가 옆으로 확 꺾어도 몸이 접히지 않아야 함
			positions[0] = new Vector3(2f, 0f, 0f);

			ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			for (int i = 2; i < positions.Length; i++)
			{
				Vector3 ahead = positions[i - 1] - positions[i - 2];
				Vector3 current = positions[i] - positions[i - 1];
				Assert.That(Vector3.Angle(ahead, current), Is.LessThanOrEqualTo(MAX_BEND + ANGLE_TOLERANCE), $"segment {i}");
			}
		}

		[Test]
		public void Follow_bends_exactly_the_limit_when_a_segment_sits_further_round_than_allowed()
		{
			Vector3[] positions = StraightChain(5);
			// 둘째 마디가 앞 구간에서 직각으로 꺾인 자리에 있음. 한계 (30도) 로 줄어들어야 함
			positions[2] = positions[1] + Vector3.right * SPACING;

			ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			Vector3 ahead = positions[1] - positions[0];
			Vector3 current = positions[2] - positions[1];
			Assert.That(Vector3.Angle(ahead, current), Is.EqualTo(MAX_BEND).Within(ANGLE_TOLERANCE));
		}

		[Test]
		public void Follow_uses_each_segments_own_spacing()
		{
			Vector3[] positions = StraightChain(4);
			float[] spacings = { 0f, 0.5f, 0.3f, 0.1f };
			positions[0] = new Vector3(0f, 0f, 5f);

			ChainFollowMath.Follow(positions, spacings, MAX_BEND);

			for (int i = 1; i < positions.Length; i++)
				Assert.That(Vector3.Distance(positions[i], positions[i - 1]), Is.EqualTo(spacings[i]).Within(DISTANCE_TOLERANCE));
		}

		[Test]
		public void Follow_leaves_the_head_where_it_is()
		{
			Vector3[] positions = StraightChain(4);
			Vector3 head = new Vector3(1f, 2f, 3f);
			positions[0] = head;

			ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			Assert.That(positions[0], Is.EqualTo(head));
		}

		[Test]
		public void Lay_follows_the_given_tailward_direction()
		{
			Vector3[] positions = new Vector3[3];

			ChainFollowMath.Lay(positions, Vector3.up, Vector3.right, Spacings(3));

			Assert.That(positions[2], Is.EqualTo(Vector3.up + Vector3.right * (SPACING * 2)).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Follow_survives_segments_stacked_on_one_point()
		{
			Vector3[] positions = new Vector3[6];

			ChainFollowMath.Follow(positions, Spacings(positions.Length), MAX_BEND);

			for (int i = 0; i < positions.Length; i++)
				Assert.That(float.IsFinite(positions[i].x + positions[i].y + positions[i].z), Is.True, $"segment {i}");
			Assert.That(Vector3.Distance(positions[5], positions[4]), Is.EqualTo(SPACING).Within(DISTANCE_TOLERANCE));
		}
	}
}
