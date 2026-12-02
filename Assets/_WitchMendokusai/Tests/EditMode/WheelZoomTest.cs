using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 휠 줌 거리 계산 (WheelZoom.NextDistance) 과 칸 수 정규화 (OverheadCameraRig.ToNotches)
	public class WheelZoomTest
	{
		// 시험 고정값. 기본 거리는 Camera.prefab 의 Camera_Adventure, Camera_Dungeon 과 같은 14
		private static readonly float DEFAULT_DISTANCE = 14f;
		private const float RATIO_PER_NOTCH = 0.1f;
		private const float MIN_RATIO = 0.5f;
		private const float MAX_RATIO = 1.6f;
		private const float TOLERANCE = 0.0001f;

		private static float Next(float currentDistance, float notches, float maxRatio = MAX_RATIO)
			=> WheelZoom.NextDistance(currentDistance, notches, RATIO_PER_NOTCH, DEFAULT_DISTANCE, MIN_RATIO, maxRatio);

		[Test]
		public void One_notch_in_shrinks_distance_by_ratio()
		{
			Assert.That(Next(DEFAULT_DISTANCE, 1f), Is.EqualTo(DEFAULT_DISTANCE * 0.9f).Within(TOLERANCE));
		}

		[Test]
		public void One_notch_out_grows_distance_by_inverse_ratio()
		{
			Assert.That(Next(DEFAULT_DISTANCE, -1f), Is.EqualTo(DEFAULT_DISTANCE / 0.9f).Within(TOLERANCE));
		}

		[Test]
		public void In_then_out_returns_to_start()
		{
			float zoomedIn = Next(DEFAULT_DISTANCE, 3f);
			Assert.That(Next(zoomedIn, -3f), Is.EqualTo(DEFAULT_DISTANCE).Within(TOLERANCE));
		}

		[Test]
		public void Zero_notches_keeps_distance()
		{
			Assert.That(Next(DEFAULT_DISTANCE, 0f), Is.EqualTo(DEFAULT_DISTANCE).Within(TOLERANCE));
		}

		[Test]
		public void Many_notches_in_stop_at_min_ratio()
		{
			Assert.That(Next(DEFAULT_DISTANCE, 50f), Is.EqualTo(DEFAULT_DISTANCE * MIN_RATIO).Within(TOLERANCE));
		}

		[Test]
		public void Many_notches_out_stop_at_max_ratio()
		{
			Assert.That(Next(DEFAULT_DISTANCE, -50f), Is.EqualTo(DEFAULT_DISTANCE * MAX_RATIO).Within(TOLERANCE));
		}

		[Test]
		public void Max_ratio_one_allows_zoom_in_only()
		{
			Assert.That(Next(DEFAULT_DISTANCE, -1f, 1f), Is.EqualTo(DEFAULT_DISTANCE).Within(TOLERANCE));
			Assert.That(Next(DEFAULT_DISTANCE, 1f, 1f), Is.LessThan(DEFAULT_DISTANCE));
		}

		[Test]
		public void Oversized_ratio_per_notch_stays_finite()
		{
			float result = WheelZoom.NextDistance(DEFAULT_DISTANCE, 1f, 5f, DEFAULT_DISTANCE, MIN_RATIO, MAX_RATIO);
			Assert.That(float.IsFinite(result), Is.True);
			Assert.That(result, Is.EqualTo(DEFAULT_DISTANCE * MIN_RATIO).Within(TOLERANCE));
		}

		[Test]
		public void Missing_default_distance_keeps_current()
		{
			Assert.That(WheelZoom.NextDistance(9f, 1f, RATIO_PER_NOTCH, 0f, MIN_RATIO, MAX_RATIO), Is.EqualTo(9f));
		}

		[TestCase(120f, 1f)]
		[TestCase(-240f, -2f)]
		[TestCase(1f, 1f)]
		[TestCase(-1f, -1f)]
		[TestCase(0f, 0f)]
		public void Raw_wheel_delta_becomes_notches_on_any_backend(float rawDelta, float expectedNotches)
		{
			Assert.That(OverheadCameraRig.ToNotches(rawDelta), Is.EqualTo(expectedNotches).Within(TOLERANCE));
		}
	}
}
