using System.Collections.Generic;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class BudgetDirectorTests
	{
		private const float TOLERANCE = 0.0001f;

		private static BudgetDirector Director(float income = 2f, float growth = 0f, float cap = 100f, float start = 0f) =>
			new BudgetDirector(new BudgetSettings(income, growth, cap, start));

		private static float CostOf(int index) => index == 0 ? 10f : 40f;

		private static bool Always(int index) => true;

		[Test]
		public void CreditsGrowByIncomeTimesTime()
		{
			BudgetDirector director = Director(income: 2f);

			director.Accrue(3f, 0f, 1f);

			Assert.AreEqual(6f, director.Credits, TOLERANCE);
		}

		[Test]
		public void IncomeGrowsWithElapsedMinutes()
		{
			BudgetDirector director = Director(income: 2f, growth: 1f);

			director.Accrue(1f, 4f, 1f);

			Assert.AreEqual(6f, director.Credits, TOLERANCE);
		}

		[Test]
		public void IncomeMultiplierScalesAndZeroStopsIncome()
		{
			BudgetDirector director = Director(income: 2f);

			director.Accrue(1f, 0f, 3f);
			Assert.AreEqual(6f, director.Credits, TOLERANCE);

			director.Accrue(10f, 0f, 0f);
			Assert.AreEqual(6f, director.Credits, TOLERANCE);
		}

		[Test]
		public void CreditsStopAtTheCap()
		{
			BudgetDirector director = Director(income: 50f, cap: 100f);

			director.Accrue(60f, 0f, 1f);

			Assert.AreEqual(100f, director.Credits, TOLERANCE);
		}

		[Test]
		public void StartCreditsAreClampedToTheCap()
		{
			BudgetDirector director = Director(cap: 100f, start: 500f);

			Assert.AreEqual(100f, director.Credits, TOLERANCE);
		}

		[Test]
		public void CapMustBePositive()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => Director(cap: 0f));
		}

		[Test]
		public void PollBuysWhenAffordableAndSpendsTheCost()
		{
			BudgetDirector director = Director(start: 25f);

			int bought = director.Poll(() => 0, CostOf, Always);

			Assert.AreEqual(0, bought);
			Assert.AreEqual(15f, director.Credits, TOLERANCE);
			Assert.AreEqual(BudgetDirector.NONE, director.HeldPick);
		}

		[Test]
		public void PollHoldsAnUnaffordablePickWithoutSpending()
		{
			BudgetDirector director = Director(start: 25f);

			int bought = director.Poll(() => 1, CostOf, Always);

			Assert.AreEqual(BudgetDirector.NONE, bought);
			Assert.AreEqual(25f, director.Credits, TOLERANCE);
			Assert.AreEqual(1, director.HeldPick);
		}

		[Test]
		public void HeldPickIsBoughtLaterWithoutRolling()
		{
			BudgetDirector director = Director(income: 5f, start: 25f);
			int rolls = 0;
			System.Func<int> pick = () =>
			{
				rolls++;
				return 1;
			};

			director.Poll(pick, CostOf, Always);
			director.Accrue(4f, 0f, 1f);
			int bought = director.Poll(pick, CostOf, Always);

			Assert.AreEqual(1, bought);
			Assert.AreEqual(1, rolls);
			Assert.AreEqual(5f, director.Credits, TOLERANCE);
		}

		[Test]
		public void CheapPickDoesNotJumpTheQueueAheadOfAHeldExpensiveOne()
		{
			BudgetDirector director = Director(start: 25f);
			Queue<int> picks = new Queue<int>(new[] { 1, 0 });

			director.Poll(() => picks.Dequeue(), CostOf, Always);
			int second = director.Poll(() => picks.Dequeue(), CostOf, Always);

			Assert.AreEqual(BudgetDirector.NONE, second);
			Assert.AreEqual(1, picks.Count);
		}

		[Test]
		public void PollWaitsWhileThereIsNoRoomEvenWithEnoughCredits()
		{
			BudgetDirector director = Director(start: 90f);

			int bought = director.Poll(() => 0, CostOf, index => false);

			Assert.AreEqual(BudgetDirector.NONE, bought);
			Assert.AreEqual(90f, director.Credits, TOLERANCE);
			Assert.AreEqual(0, director.HeldPick);
		}

		[Test]
		public void NothingToPickReturnsNone()
		{
			BudgetDirector director = Director(start: 90f);

			Assert.AreEqual(BudgetDirector.NONE, director.Poll(() => BudgetDirector.NONE, CostOf, Always));
		}

		[Test]
		public void RefundReturnsTheCostButNeverPastTheCap()
		{
			BudgetDirector director = Director(cap: 100f, start: 95f);

			director.Poll(() => 0, CostOf, Always);
			Assert.AreEqual(85f, director.Credits, TOLERANCE);

			director.Refund(10f);
			Assert.AreEqual(95f, director.Credits, TOLERANCE);

			director.Refund(50f);
			Assert.AreEqual(100f, director.Credits, TOLERANCE);
		}

		[Test]
		public void CostAboveTheCapFailsFast()
		{
			BudgetDirector director = Director(cap: 30f, start: 30f);

			Assert.Throws<System.InvalidOperationException>(() => director.Poll(() => 1, CostOf, Always));
		}

		[Test]
		public void ZeroCostFailsFast()
		{
			BudgetDirector director = Director(start: 30f);

			Assert.Throws<System.InvalidOperationException>(() => director.Poll(() => 0, index => 0f, Always));
		}
	}
}
