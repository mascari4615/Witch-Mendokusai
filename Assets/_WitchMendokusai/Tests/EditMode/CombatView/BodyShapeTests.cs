using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 보이는 몸 타원체: 탄이 지나온 길과 조준 레이가 닿는지
	public class BodyShapeTests
	{
		private const float TOLERANCE = 0.001f;

		private static readonly BodyShape TALL = new(new Vector3(0f, 1.2f, 10f), new Vector3(0.5f, 1.2f, 0.5f));

		[Test]
		public void A_shot_that_jumps_over_the_body_in_one_frame_still_touches_it()
		{
			Assert.IsTrue(TALL.IsTouched(new Vector3(0f, 1.2f, 0f), new Vector3(0f, 1.2f, 20f), 0.1f));
		}

		[Test]
		public void The_upper_body_above_a_one_metre_collider_is_touched()
		{
			Assert.IsTrue(TALL.IsTouched(new Vector3(0f, 2f, 9f), new Vector3(0f, 2f, 11f), 0.1f));
		}

		[Test]
		public void A_shot_beside_the_body_misses_and_its_radius_counts()
		{
			Vector3 from = new(0.8f, 1.2f, 9f);
			Vector3 to = new(0.8f, 1.2f, 11f);

			Assert.IsFalse(TALL.IsTouched(from, to, 0.1f));
			Assert.IsTrue(TALL.IsTouched(from, to, 0.4f));
		}

		[Test]
		public void A_shot_that_stops_short_misses()
		{
			Assert.IsFalse(TALL.IsTouched(new Vector3(0f, 1.2f, 0f), new Vector3(0f, 1.2f, 8f), 0.1f));
		}

		[Test]
		public void A_shot_that_does_not_move_is_tested_where_it_is()
		{
			Assert.IsTrue(TALL.IsTouched(TALL.Center, TALL.Center, 0f));
			Assert.IsFalse(TALL.IsTouched(Vector3.zero, Vector3.zero, 0.1f));
		}

		[Test]
		public void A_ray_reports_where_it_enters_the_body()
		{
			Assert.IsTrue(TALL.Raycast(new Vector3(0f, 1.2f, 0f), Vector3.forward, 0f, out float entry, out Vector3 point));
			Assert.AreEqual(9.5f, entry, TOLERANCE);
			Assert.AreEqual(10f, point.z, TOLERANCE);
		}

		[Test]
		public void A_ray_pointing_away_or_past_the_margin_misses()
		{
			Assert.IsFalse(TALL.Raycast(new Vector3(0f, 1.2f, 0f), Vector3.back, 0f, out _, out _));
			Assert.IsFalse(TALL.Raycast(new Vector3(0.6f, 1.2f, 0f), Vector3.forward, 0f, out _, out _));
			Assert.IsTrue(TALL.Raycast(new Vector3(0.6f, 1.2f, 0f), Vector3.forward, 0.2f, out _, out _));
		}
	}
}
