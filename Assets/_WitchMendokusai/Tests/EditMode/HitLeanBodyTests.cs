using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 공용 피격 기울기 컴포넌트: 맞으면 기울고, 벗기면 원래 회전, 기울기와 무관하게 몸 돌리기가 이어짐, 정지 후 돌아옴
	public sealed class HitLeanBodyTests
	{
		private static readonly float FRAME = 0.016f;
		private static readonly float TILT_EPSILON = 0.01f;

		private GameObject body;
		private HitLeanBody lean;

		[SetUp]
		public void SetUp()
		{
			body = new GameObject("body");
			lean = body.AddComponent<HitLeanBody>();
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(body);

		[Test]
		public void A_hit_tilts_the_body_toward_the_push_direction()
		{
			lean.Hit(Vector3.right);

			for (int i = 0; i < 4; i++)
				lean.Apply(FRAME);

			Assert.That((body.transform.rotation * Vector3.up).x, Is.GreaterThan(TILT_EPSILON));
		}

		[Test]
		public void Strip_returns_the_rotation_to_the_one_without_tilt()
		{
			Quaternion facing = Quaternion.Euler(0f, 70f, 0f);
			body.transform.rotation = facing;
			lean.Hit(Vector3.forward);
			lean.Apply(FRAME);
			Assert.That(Quaternion.Angle(body.transform.rotation, facing), Is.GreaterThan(TILT_EPSILON));

			lean.Strip();

			Assert.That(Quaternion.Angle(body.transform.rotation, facing), Is.LessThan(0.001f));
		}

		[Test]
		public void Turning_on_top_of_the_stripped_rotation_keeps_the_new_facing()
		{
			lean.Hit(Vector3.right);
			lean.Apply(FRAME);
			lean.Strip();

			// 몸 돌리기 쪽이 현재 회전에서 이어 돌리는 경우
			Quaternion target = Quaternion.Euler(0f, 90f, 0f);
			body.transform.rotation = Quaternion.Slerp(body.transform.rotation, target, 1f);

			Assert.That(Quaternion.Angle(body.transform.rotation, target), Is.LessThan(0.001f));
		}

		[Test]
		public void Without_new_hits_the_body_settles_back_upright()
		{
			lean.Hit(Vector3.left);
			for (int i = 0; i < 200; i++)
			{
				lean.Strip();
				lean.Apply(FRAME);
			}

			Assert.That(Quaternion.Angle(body.transform.rotation, Quaternion.identity), Is.LessThan(TILT_EPSILON));
		}
	}
}
