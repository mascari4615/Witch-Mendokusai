using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 어깨 너머 시점의 값 선택: 거리 배율 표, 거리와 FOV와 옆 오프셋, 감도 배수
	public class ShoulderViewProfileTests
	{
		private const float TOLERANCE = 0.001f;

		[TestCase(-70f, 0.333f)]
		[TestCase(-45f, 0.5f)]
		[TestCase(0f, 0.707f)]
		[TestCase(45f, 0.866f)]
		[TestCase(70f, 0.943f)]
		public void Distance_scale_follows_the_pitch_table(float pitch, float expected)
			=> Assert.AreEqual(expected, ShoulderViewProfile.DistanceScale(pitch), TOLERANCE);

		[Test]
		public void PivotHeightLowersToFaceOnlyWhenZoomedIn()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(profile.NearPivotHeight, profile.PivotHeightAt(0.4f, 0.4f), TOLERANCE);
			Assert.AreEqual(profile.PivotHeight, profile.PivotHeightAt(1f, 0.4f), TOLERANCE);
			Assert.AreEqual(profile.PivotHeight, profile.PivotHeightAt(2.2f, 0.4f), TOLERANCE);
		}

		[Test]
		public void Level_view_distance_is_base_times_scale()
		{
			ShoulderViewProfile profile = new();
			ShoulderViewValues values = profile.Evaluate(0f, 1f, ShoulderSide.Center, 1);
			Assert.AreEqual(profile.BaseDistance * 0.7071f, values.Distance, TOLERANCE);
		}

		[Test]
		public void Looking_up_pulls_the_camera_in_and_looking_down_pushes_it_out()
		{
			ShoulderViewProfile profile = new();
			float up = profile.Evaluate(-70f, 1f, ShoulderSide.Center, 1).Distance;
			float level = profile.Evaluate(0f, 1f, ShoulderSide.Center, 1).Distance;
			float down = profile.Evaluate(70f, 1f, ShoulderSide.Center, 1).Distance;
			Assert.Less(up, level);
			Assert.Less(level, down);
		}

		[Test]
		public void Distance_never_goes_below_the_minimum()
		{
			ShoulderViewProfile profile = new();
			Assert.GreaterOrEqual(profile.Evaluate(-89.9f, 1f, ShoulderSide.Center, 1).Distance, profile.MinDistance);
		}

		[Test]
		public void Field_of_view_is_base_times_sprint_factor()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(profile.FieldOfView, profile.Evaluate(0f, 1f, ShoulderSide.Center, 1).FieldOfView, TOLERANCE);
			Assert.AreEqual(profile.FieldOfView * profile.SprintFovMultiplier, profile.Evaluate(0f, profile.SprintFovMultiplier, ShoulderSide.Center, 1).FieldOfView, TOLERANCE);
		}

		[Test]
		public void Pivot_height_comes_straight_from_the_profile()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(profile.PivotHeight, profile.Evaluate(30f, 1f, ShoulderSide.Right, 2).PivotHeight, TOLERANCE);
		}

		[Test]
		public void Center_side_has_no_lateral_offset_at_any_step()
		{
			ShoulderViewProfile profile = new();
			for (int step = 0; step < CombatViewSettings.OFFSET_STEP_COUNT; step++)
				Assert.AreEqual(0f, profile.Evaluate(0f, 1f, ShoulderSide.Center, step).LateralOffset);
		}

		[Test]
		public void Right_is_positive_and_left_is_negative_by_step()
		{
			ShoulderViewProfile profile = new();
			for (int step = 0; step < CombatViewSettings.OFFSET_STEP_COUNT; step++)
			{
				Assert.AreEqual(profile.OffsetChoices[step], profile.Evaluate(0f, 1f, ShoulderSide.Right, step).LateralOffset, TOLERANCE);
				Assert.AreEqual(-profile.OffsetChoices[step], profile.Evaluate(0f, 1f, ShoulderSide.Left, step).LateralOffset, TOLERANCE);
			}
		}

		[Test]
		public void Offset_choices_grow_with_the_step()
		{
			ShoulderViewProfile profile = new();
			for (int step = 1; step < profile.OffsetChoices.Length; step++)
				Assert.Greater(profile.OffsetChoices[step], profile.OffsetChoices[step - 1]);
		}

		[Test]
		public void Offset_choice_count_matches_the_setting_step_count()
			=> Assert.AreEqual(CombatViewSettings.OFFSET_STEP_COUNT, new ShoulderViewProfile().OffsetChoices.Length);

		[Test]
		public void Look_scale_is_one_at_base_field_of_view_and_scales_with_it()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(1f, profile.LookScale(profile.FieldOfView, false), TOLERANCE);
			Assert.AreEqual(1.3f, profile.LookScale(profile.FieldOfView * 1.3f, false), TOLERANCE);
		}

		[Test]
		public void Sprinting_halves_the_look_scale_on_top_of_the_field_of_view_ratio()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(0.5f, profile.LookScale(profile.FieldOfView, true), TOLERANCE);
			Assert.AreEqual(0.65f, profile.LookScale(profile.FieldOfView * 1.3f, true), TOLERANCE);
		}

		[Test]
		public void Pitch_is_clamped_to_the_limits()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(profile.MinPitch, profile.ClampPitch(-200f));
			Assert.AreEqual(profile.MaxPitch, profile.ClampPitch(200f));
			Assert.AreEqual(12f, profile.ClampPitch(12f));
		}

		[Test]
		public void Entry_pitch_is_inside_the_limits()
		{
			ShoulderViewProfile profile = new();
			Assert.AreEqual(profile.EntryPitch, profile.ClampPitch(profile.EntryPitch));
		}
	}
}
