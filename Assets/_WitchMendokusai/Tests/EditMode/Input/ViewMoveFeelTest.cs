using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 시점별 이동 조작감 고르기. 3D 자유 시점 (추적 카메라) 에서만 걸리고 고정 시점, 자유 위치 카메라, 터치 모드는 기존 값
	public class ViewMoveFeelTest
	{
		private static readonly MoveFeelProfile PROFILE = new();

		[Test]
		public void Free_look_following_the_player_applies_feel()
			=> Assert.That(ViewMoveFeel.Resolve(CameraControlMode.MouseLook, false, false, PROFILE).Active, Is.True);

		[Test]
		public void Fixed_view_keeps_legacy_movement()
			=> Assert.That(ViewMoveFeel.Resolve(CameraControlMode.PointAndClick, false, false, PROFILE).Active, Is.False);

		[Test]
		public void Free_position_camera_keeps_legacy_movement_even_in_free_look()
			=> Assert.That(ViewMoveFeel.Resolve(CameraControlMode.MouseLook, true, false, PROFILE).Active, Is.False);

		[Test]
		public void Touch_mode_keeps_legacy_movement_even_in_free_look()
			=> Assert.That(ViewMoveFeel.Resolve(CameraControlMode.MouseLook, false, true, PROFILE).Active, Is.False);
	}
}
