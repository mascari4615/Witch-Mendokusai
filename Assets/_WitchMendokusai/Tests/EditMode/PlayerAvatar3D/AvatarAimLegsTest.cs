using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 조준 중 다리: 앞은 그대로, 옆은 한도까지 골반, 뒤는 거꾸로 재생. 상체 방향은 안 바뀌고 조준이 끝나면 풀림
	public sealed class AvatarAimLegsTest
	{
		private const float MAX_YAW = 50f;
		private const float ENTER = 110f;
		private const float EXIT = 75f;
		private const float FRAME = 0.016f;
		private const int SETTLE_FRAMES = 200;
		private const float TOLERANCE = 0.1f;

		private GameObject body;
		private Transform hips;
		private Transform chest;
		private AvatarAimLegs legs;
		private bool canSteer;
		private Vector3 velocity;

		[SetUp]
		public void SetUp()
		{
			body = new GameObject("body");
			hips = AddBone("Hips", body.transform);
			Transform spine = AddBone("Spine", hips);
			chest = AddBone("Chest", spine);
			canSteer = true;
			velocity = Vector3.zero;
			legs = body.AddComponent<AvatarAimLegs>();
			legs.Bind(new AvatarAimLegs.Settings { MaxHipYaw = MAX_YAW, BackwardEnterAngle = ENTER, BackwardExitAngle = EXIT }, () => canSteer, () => velocity);
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(body);

		// 쉴 자세가 기울어 있어도 상체가 원래 방향을 지키는지 보려고 뼈마다 조금 기울여 둠
		private static Transform AddBone(string boneName, Transform parent)
		{
			Transform bone = new GameObject(boneName).transform;
			bone.SetParent(parent, false);
			bone.localPosition = Vector3.up * 0.2f;
			bone.localRotation = Quaternion.Euler(12f, 0f, 5f);
			return bone;
		}

		private void Settle()
		{
			for (int i = 0; i < SETTLE_FRAMES; i++)
				legs.Step(FRAME);
		}

		[TestCase(0f, 0f, false)]
		[TestCase(30f, 30f, false)]
		[TestCase(-90f, -MAX_YAW, false)]
		[TestCase(90f, MAX_YAW, false)]
		[TestCase(180f, 0f, true)]
		[TestCase(-180f, 0f, true)]
		[TestCase(150f, -30f, true)]
		[TestCase(-150f, 30f, true)]
		public void The_hips_follow_the_movement_and_backward_movement_reverses_the_gait(float moveAngle, float expectedYaw, bool expectedBackward)
		{
			AimLegPose pose = AimLegMath.Resolve(moveAngle, false, MAX_YAW, ENTER, EXIT);

			Assert.That(pose.HipYaw, Is.EqualTo(expectedYaw).Within(TOLERANCE));
			Assert.That(pose.IsBackward, Is.EqualTo(expectedBackward));
		}

		[Test]
		public void A_sideways_movement_keeps_the_current_gait_direction()
		{
			Assert.That(AimLegMath.Resolve(95f, false, MAX_YAW, ENTER, EXIT).IsBackward, Is.False);
			Assert.That(AimLegMath.Resolve(85f, true, MAX_YAW, ENTER, EXIT).IsBackward, Is.True);
			Assert.That(AimLegMath.Resolve(70f, true, MAX_YAW, ENTER, EXIT).IsBackward, Is.False);
		}

		[Test]
		public void The_move_angle_ignores_height_and_needs_some_speed()
		{
			Assert.That(AimLegMath.TryMoveAngle(Vector3.forward, new Vector3(2f, 9f, 0f), 0.1f, out float angle), Is.True);
			Assert.That(angle, Is.EqualTo(90f).Within(TOLERANCE));
			Assert.That(AimLegMath.TryMoveAngle(Vector3.forward, new Vector3(0f, 9f, 0f), 0.1f, out _), Is.False);
		}

		[Test]
		public void Strafing_turns_the_hips_but_not_the_chest_and_does_not_pile_up_without_an_animator()
		{
			Quaternion hipsRest = hips.rotation;
			Quaternion chestRest = chest.rotation;
			velocity = Vector3.right * 4f;

			Settle();

			Quaternion expectedHips = Quaternion.AngleAxis(MAX_YAW, Vector3.up) * hipsRest;
			Assert.That(Quaternion.Angle(hips.rotation, expectedHips), Is.LessThan(TOLERANCE));
			Assert.That(Quaternion.Angle(chest.rotation, chestRest), Is.LessThan(TOLERANCE));
			Assert.That(legs.PlayDirection, Is.EqualTo(1f));
		}

		[Test]
		public void Walking_backward_plays_in_reverse_and_blends_back_when_aiming_ends()
		{
			Quaternion hipsRest = hips.rotation;
			velocity = new Vector3(1f, 0f, -3f);

			legs.Step(FRAME);
			Assert.That(legs.PlayDirection, Is.GreaterThan(-1f).And.LessThan(1f), "한 프레임에 뒤집히지 않음");
			Settle();
			Assert.That(legs.PlayDirection, Is.EqualTo(-1f));
			Assert.That(Quaternion.Angle(hips.rotation, hipsRest), Is.GreaterThan(1f));

			canSteer = false;
			Settle();
			Assert.That(legs.PlayDirection, Is.EqualTo(1f));
			Assert.That(Quaternion.Angle(hips.rotation, hipsRest), Is.LessThan(TOLERANCE));
		}
	}
}
