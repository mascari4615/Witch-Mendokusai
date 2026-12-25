using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public sealed class TalkCameraPoseTest
	{
		private const float TOLERANCE = 0.001f;

		// 머리가 설정한 화면 자리와 깊이에, 카메라는 정한 방향에
		[TestCase(16f / 9f, 1f)]
		[TestCase(20f / 9f, 0.6f)]
		public void Head_lands_on_the_set_screen_position(float aspect, float depthRatio)
		{
			TalkCameraShot shot = new();
			Vector3 head = new(3f, 1.5f, -2f);
			Vector3 direction = Quaternion.Euler(0f, 40f, 0f) * Vector3.forward;
			float depth = shot.Distance * depthRatio;

			Pose pose = CameraManager.TalkPose(head, direction, depth, shot, aspect);

			Vector3 inView = Quaternion.Inverse(pose.rotation) * (head - pose.position);
			float halfHeight = Mathf.Tan(shot.FieldOfView * 0.5f * Mathf.Deg2Rad) * depth;
			Assert.That(inView.z, Is.EqualTo(depth).Within(TOLERANCE));
			Assert.That((inView.x / (halfHeight * aspect) + 1f) * 0.5f, Is.EqualTo(shot.HeadViewportPosition.x).Within(TOLERANCE));
			Assert.That((inView.y / halfHeight + 1f) * 0.5f, Is.EqualTo(shot.HeadViewportPosition.y).Within(TOLERANCE));

			Vector3 toCamera = pose.position - head;
			toCamera.y = 0f;
			Assert.That(Vector3.Angle(toCamera, direction), Is.LessThan(0.5f));
		}
	}
}
