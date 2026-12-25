using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public class ShopChipRangeTest
	{
		private const int SLOTS = 6;

		[Test]
		public void AllShownWhenTheyFit()
		{
			ShopChipRange range = new(SLOTS);
			range.SetTotal(SLOTS);
			Assert.AreEqual(0, range.Offset);
			Assert.AreEqual(SLOTS, range.Shown);
			Assert.AreEqual(0, range.HiddenAfter);
		}

		[Test]
		public void EveryIndexIsReachableWithinSlots()
		{
			for (int total = 1; total <= 20; total++)
			{
				ShopChipRange range = new(SLOTS);
				range.SetTotal(total);
				for (int index = 0; index < total; index++)
					AssertShows(range, index, total);
				for (int index = total - 1; index >= 0; index--)
					AssertShows(range, index, total);
				Assert.AreEqual(0, range.Offset);
			}
		}

		[Test]
		public void ShrinkingPullsTheFrontBack()
		{
			ShopChipRange range = new(SLOTS);
			range.SetTotal(9);
			range.Reach(8);
			Assert.Greater(range.Offset, 0);
			range.SetTotal(SLOTS);
			Assert.AreEqual(0, range.Offset);
			Assert.AreEqual(SLOTS, range.Shown);
			range.SetTotal(0);
			Assert.AreEqual(0, range.Shown);
		}

		private static void AssertShows(ShopChipRange range, int index, int total)
		{
			range.Reach(index);
			Assert.GreaterOrEqual(index, range.Offset);
			Assert.Less(index, range.Offset + range.Shown);
			int restSlots = (range.Offset > 0 ? 1 : 0) + (range.HiddenAfter > 0 ? 1 : 0);
			Assert.LessOrEqual(range.Shown + restSlots, SLOTS);
			Assert.AreEqual(total, range.Offset + range.Shown + range.HiddenAfter);
		}
	}
}
