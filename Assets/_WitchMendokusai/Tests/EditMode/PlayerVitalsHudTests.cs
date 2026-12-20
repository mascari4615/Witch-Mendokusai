using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.Tests
{
	// 왼쪽 아래 체력 묶음의 값과 상태 표시
	public class PlayerVitalsHudTests
	{
		private PlayerVitalsHud hud;

		[SetUp]
		public void SetUp()
		{
			hud = new PlayerVitalsHud();
			hud.SetThresholds(70, 0.3f);
		}

		[Test]
		public void First_values_fill_without_hit_reaction()
		{
			Show(health: 50);
			Assert.AreEqual("50", hud.Q<Label>(null, PlayerVitalsHud.USS_HEALTH).text);
			Assert.AreEqual(50f, hud.Q(null, PlayerVitalsHud.USS_FILL).style.width.value.value, 0.01f);
			Assert.IsFalse(hud.ClassListContains(PlayerVitalsHud.USS_HIT));
		}

		[Test]
		public void Losing_health_reacts_and_healing_does_not()
		{
			Show(health: 50);
			Show(health: 70);
			Assert.IsFalse(hud.ClassListContains(PlayerVitalsHud.USS_HIT));
			Show(health: 60);
			Assert.IsTrue(hud.ClassListContains(PlayerVitalsHud.USS_HIT));
		}

		[Test]
		public void Changing_character_does_not_count_as_hit()
		{
			Show(health: 100);
			hud.SetPortrait(null);
			Show(health: 40);
			Assert.IsFalse(hud.ClassListContains(PlayerVitalsHud.USS_HIT));
		}

		[Test]
		public void Low_state_follows_ratio()
		{
			Show(health: 30);
			Assert.IsTrue(hud.ClassListContains(PlayerVitalsHud.USS_LOW));
			Show(health: 31);
			Assert.IsFalse(hud.ClassListContains(PlayerVitalsHud.USS_LOW));
		}

		[Test]
		public void Zero_maximum_is_empty_not_error()
		{
			Assert.AreEqual(0f, new PlayerVitals(0, 0, 1, 0, 0).HealthRatio);
			Assert.AreEqual(0f, new PlayerVitals(0, 0, 1, 0, 0).ExpRatio);
		}

		// 경험치는 초상 둘레의 게이지
		[Test]
		public void Experience_goes_to_portrait_gauge()
		{
			Show(health: 100);
			Assert.AreEqual(0.25f, hud.Q<DiamondGauge>().Ratio, 0.001f);
		}

		[Test]
		public void Plate_shape_follows_size()
		{
			Assert.AreEqual(5, DiamondPlate.Points(new Vector2(100f, 20f), 0f, isLeftFlat: true).Count);
			Assert.AreEqual(new Vector2(100f, 10f), DiamondPlate.Points(new Vector2(100f, 20f), 0f, isLeftFlat: true)[2]);
			Assert.AreEqual(new Vector2(22f, 0f), DiamondPlate.Points(new Vector2(44f, 52f), 0f, isLeftFlat: false)[0]);
		}

		[Test]
		public void Cover_stops_at_height()
		{
			foreach (Vector2 point in DiamondPlate.ClipBelow(DiamondPlate.Points(new Vector2(80f, 80f), 0f, isLeftFlat: false), 30f))
				Assert.LessOrEqual(point.y, 30.001f);
		}

		private void Show(int health) => hud.Show(new PlayerVitals(health, 100, 3, 20, 80));
	}
}
