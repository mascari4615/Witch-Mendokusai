using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.Tests
{
	public class BossHpHudTests
	{
		[TestCase(1, 1, 0, 0)]
		[TestCase(3, 1, 3, 1)]
		[TestCase(3, 2, 3, 2)]
		public void Pips_fill_up_to_current_phase(int phaseCount, int phase, int pipCount, int filledCount)
		{
			BossHpEntry entry = new("Boss", phaseCount);
			entry.SetPhase(phase);
			Assert.AreEqual(pipCount, entry.Query(null, BossHpEntry.USS_PIP).ToList().Count);
			Assert.AreEqual(filledCount, entry.Query(null, BossHpEntry.USS_PIP_ON).ToList().Count);
		}

		[TestCase("아쿠아쿠 3D", "아쿠아쿠")]
		[TestCase("아쿠아쿠", "아쿠아쿠")]
		public void Display_name_drops_mesh_suffix(string assetName, string expected)
		{
			Monster monster = ScriptableObject.CreateInstance<Monster>();
			monster.Name = assetName;
			Assert.AreEqual(expected, monster.DisplayName);
			Object.DestroyImmediate(monster);
		}

		[Test]
		public void Only_losing_health_flashes()
		{
			BossHpEntry entry = Entry(0.5f);
			Assert.IsFalse(entry.ClassListContains(BossHpEntry.USS_HIT));
			entry.SetRatio(0.7f);
			Assert.IsFalse(entry.ClassListContains(BossHpEntry.USS_HIT));
			entry.SetRatio(0.6f);
			Assert.IsTrue(entry.ClassListContains(BossHpEntry.USS_HIT));
			Assert.AreEqual(60f, entry.Q(null, BossHpEntry.USS_FILL).style.width.value.value, 0.01f);
		}

		[Test]
		public void Low_state_follows_ratio()
		{
			BossHpEntry entry = Entry(0.5f);
			entry.SetLowRatio(0.25f);
			entry.SetRatio(0.25f);
			Assert.IsTrue(entry.ClassListContains(BossHpEntry.USS_LOW));
			entry.SetRatio(0.4f);
			Assert.IsFalse(entry.ClassListContains(BossHpEntry.USS_LOW));
		}

		[Test]
		public void Phase_goes_to_weakest_boss_not_yet_in_that_phase()
		{
			BossHpEntry healthy = Entry(0.9f);
			BossHpEntry wounded = Entry(0.5f);
			BossHpEntry already = Entry(0.3f);
			already.SetPhase(2);
			BossHpEntry[] bosses = { healthy, already, wounded };
			Assert.AreSame(wounded, BossHpHudBinder.FindPhaseOwner(bosses, 2));
			Assert.AreSame(already, BossHpHudBinder.FindPhaseOwner(bosses, 3));
			Assert.IsNull(BossHpHudBinder.FindPhaseOwner(new BossHpEntry[0], 2));
		}

		private static BossHpEntry Entry(float ratio)
		{
			BossHpEntry entry = new("Boss", 3);
			entry.SetRatio(ratio);
			return entry;
		}
	}
}
