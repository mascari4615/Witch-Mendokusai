using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 전투 시야 설정의 기본값과 저장 왕복. 실제 설정 키는 건드리지 않고 시험 전용 키를 쓰고 지움
	public class CombatViewSettingsTests
	{
		private const string STYLE_KEY = "WM.Tests.CombatView.Style";
		private const string SIDE_KEY = "WM.Tests.CombatView.Side";
		private const string OFFSET_KEY = "WM.Tests.CombatView.OffsetStep";

		[SetUp]
		public void SetUp() => DeleteKeys();

		[TearDown]
		public void TearDown() => DeleteKeys();

		private static void DeleteKeys()
		{
			PlayerPrefs.DeleteKey(STYLE_KEY);
			PlayerPrefs.DeleteKey(SIDE_KEY);
			PlayerPrefs.DeleteKey(OFFSET_KEY);
		}

		[Test]
		public void Defaults_are_shoulder_style_center_side_middle_offset()
		{
			Assert.AreEqual(CombatViewStyle.Shoulder, CombatViewSettings.DEFAULT_STYLE);
			Assert.AreEqual(ShoulderSide.Center, CombatViewSettings.DEFAULT_SIDE);
			Assert.AreEqual(1, CombatViewSettings.DEFAULT_OFFSET_STEP);
		}

		[Test]
		public void Engage_defaults_to_in_combat_and_unknown_numbers_fall_back()
		{
			Assert.AreEqual(ShoulderEngage.InCombat, CombatViewSettings.DEFAULT_ENGAGE);
			Assert.AreEqual(ShoulderEngage.HoldAttack, CombatViewSettings.DecodeEngage((int)ShoulderEngage.HoldAttack));
			Assert.AreEqual(ShoulderEngage.Always, CombatViewSettings.DecodeEngage((int)ShoulderEngage.Always));
			Assert.AreEqual(ShoulderEngage.InCombat, CombatViewSettings.DecodeEngage(-7));
		}

		[Test]
		public void Unset_keys_read_the_defaults()
		{
			Assert.AreEqual(CombatViewSettings.DEFAULT_STYLE, CombatViewSettings.LoadStyle(STYLE_KEY));
			Assert.AreEqual(CombatViewSettings.DEFAULT_SIDE, CombatViewSettings.LoadSide(SIDE_KEY));
			Assert.AreEqual(CombatViewSettings.DEFAULT_OFFSET_STEP, CombatViewSettings.LoadOffsetStep(OFFSET_KEY));
		}

		[Test]
		public void Style_survives_a_round_trip()
		{
			CombatViewSettings.SaveStyle(STYLE_KEY, CombatViewStyle.Quarter);
			Assert.AreEqual(CombatViewStyle.Quarter, CombatViewSettings.LoadStyle(STYLE_KEY));
			CombatViewSettings.SaveStyle(STYLE_KEY, CombatViewStyle.Shoulder);
			Assert.AreEqual(CombatViewStyle.Shoulder, CombatViewSettings.LoadStyle(STYLE_KEY));
		}

		[TestCase(ShoulderSide.Center)]
		[TestCase(ShoulderSide.Right)]
		[TestCase(ShoulderSide.Left)]
		public void Side_survives_a_round_trip(ShoulderSide side)
		{
			CombatViewSettings.SaveSide(SIDE_KEY, side);
			Assert.AreEqual(side, CombatViewSettings.LoadSide(SIDE_KEY));
		}

		[TestCase(0)]
		[TestCase(1)]
		[TestCase(2)]
		public void Offset_step_survives_a_round_trip(int step)
		{
			CombatViewSettings.SaveOffsetStep(OFFSET_KEY, step);
			Assert.AreEqual(step, CombatViewSettings.LoadOffsetStep(OFFSET_KEY));
		}

		[Test]
		public void Unknown_stored_numbers_fall_back_to_defaults()
		{
			Assert.AreEqual(CombatViewSettings.DEFAULT_STYLE, CombatViewSettings.DecodeStyle(99));
			Assert.AreEqual(CombatViewSettings.DEFAULT_SIDE, CombatViewSettings.DecodeSide(-3));
			Assert.AreEqual(CombatViewSettings.DEFAULT_OFFSET_STEP, CombatViewSettings.DecodeOffsetStep(7));
			Assert.AreEqual(CombatViewSettings.DEFAULT_OFFSET_STEP, CombatViewSettings.DecodeOffsetStep(-1));
		}

		[Test]
		public void Saving_an_out_of_range_step_stores_the_default()
		{
			CombatViewSettings.SaveOffsetStep(OFFSET_KEY, 9);
			Assert.AreEqual(CombatViewSettings.DEFAULT_OFFSET_STEP, CombatViewSettings.LoadOffsetStep(OFFSET_KEY));
		}

		[Test]
		public void Stored_numbers_match_the_enums()
		{
			Assert.AreEqual(CombatViewStyle.Shoulder, CombatViewSettings.DecodeStyle(0));
			Assert.AreEqual(CombatViewStyle.Quarter, CombatViewSettings.DecodeStyle(1));
			Assert.AreEqual(ShoulderSide.Center, CombatViewSettings.DecodeSide(0));
			Assert.AreEqual(ShoulderSide.Right, CombatViewSettings.DecodeSide(1));
			Assert.AreEqual(ShoulderSide.Left, CombatViewSettings.DecodeSide(2));
		}
	}
}
