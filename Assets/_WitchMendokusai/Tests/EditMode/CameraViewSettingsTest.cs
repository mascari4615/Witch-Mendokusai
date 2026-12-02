using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 시점 설정의 기본값과 저장 왕복. 실제 설정 키는 건드리지 않고 시험 전용 키를 쓰고 지움
	public class CameraViewSettingsTest
	{
		private const string TEST_KEY = "WM.Tests.CameraViewSettings.ControlMode";

		[SetUp]
		public void SetUp() => PlayerPrefs.DeleteKey(TEST_KEY);

		[TearDown]
		public void TearDown() => PlayerPrefs.DeleteKey(TEST_KEY);

		[Test]
		public void Unset_key_is_free_look()
			=> Assert.AreEqual(CameraControlMode.MouseLook, CameraViewSettings.Load(TEST_KEY));

		[Test]
		public void Default_mode_is_free_look()
			=> Assert.AreEqual(CameraControlMode.MouseLook, CameraViewSettings.DEFAULT_MODE);

		[Test]
		public void Fixed_view_survives_a_round_trip()
		{
			CameraViewSettings.Save(TEST_KEY, CameraControlMode.PointAndClick);
			Assert.AreEqual(CameraControlMode.PointAndClick, CameraViewSettings.Load(TEST_KEY));
		}

		[Test]
		public void Free_look_survives_a_round_trip_after_fixed_view()
		{
			CameraViewSettings.Save(TEST_KEY, CameraControlMode.PointAndClick);
			CameraViewSettings.Save(TEST_KEY, CameraControlMode.MouseLook);
			Assert.AreEqual(CameraControlMode.MouseLook, CameraViewSettings.Load(TEST_KEY));
		}

		[Test]
		public void Unknown_stored_number_falls_back_to_default()
			=> Assert.AreEqual(CameraViewSettings.DEFAULT_MODE, CameraViewSettings.Decode(99));

		[Test]
		public void Stored_numbers_match_the_enum()
		{
			Assert.AreEqual(CameraControlMode.PointAndClick, CameraViewSettings.Decode(0));
			Assert.AreEqual(CameraControlMode.MouseLook, CameraViewSettings.Decode(1));
		}
	}
}
