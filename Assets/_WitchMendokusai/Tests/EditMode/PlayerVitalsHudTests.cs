using NUnit.Framework;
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

		private void Show(int health) => hud.Show(new PlayerVitals(health, 100, 3, 20, 80));
	}
}
