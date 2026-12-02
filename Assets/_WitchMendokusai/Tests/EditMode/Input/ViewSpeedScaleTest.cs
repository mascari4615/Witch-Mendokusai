using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 시점별 이동 배율 고르기. 자유 시점에서만 배율이 걸리고 나머지 (고정 시점, 자유 위치 카메라, 터치 모드, 어깨 시점) 는 1배
	public class ViewSpeedScaleTest
	{
		private static readonly float MULTIPLIER = 1.5f;
		private const float EPSILON = 0.0001f;

		[Test]
		public void Free_look_following_the_player_applies_multiplier()
			=> Assert.That(ViewSpeedScale.Resolve(CameraControlMode.MouseLook, false, false, false, MULTIPLIER), Is.EqualTo(MULTIPLIER).Within(EPSILON));

		[Test]
		public void Fixed_view_is_neutral()
			=> Assert.That(ViewSpeedScale.Resolve(CameraControlMode.PointAndClick, false, false, false, MULTIPLIER), Is.EqualTo(ViewSpeedScale.NEUTRAL).Within(EPSILON));

		[Test]
		public void Free_position_camera_is_neutral_even_in_free_look()
			=> Assert.That(ViewSpeedScale.Resolve(CameraControlMode.MouseLook, true, false, false, MULTIPLIER), Is.EqualTo(ViewSpeedScale.NEUTRAL).Within(EPSILON));

		[Test]
		public void Touch_mode_is_neutral_even_in_free_look()
			=> Assert.That(ViewSpeedScale.Resolve(CameraControlMode.MouseLook, false, true, false, MULTIPLIER), Is.EqualTo(ViewSpeedScale.NEUTRAL).Within(EPSILON));

		[Test]
		public void Shoulder_view_is_neutral_even_in_free_look()
			=> Assert.That(ViewSpeedScale.Resolve(CameraControlMode.MouseLook, false, false, true, MULTIPLIER), Is.EqualTo(ViewSpeedScale.NEUTRAL).Within(EPSILON));
	}
}
