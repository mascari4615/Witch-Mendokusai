using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public sealed class ShopCartTests
	{
		private const int LINE_LIMIT = 99;

		private sealed class FakeBag : IShopBag
		{
			public readonly Dictionary<int, int> Counts = new();
			public int Capacity = int.MaxValue;

			public int Consume(int itemId, int amount)
			{
				Counts.TryGetValue(itemId, out int owned);
				int taken = Math.Min(owned, amount);
				Counts[itemId] = owned - taken;
				return amount - taken;
			}

			public int Add(int itemId, int amount)
			{
				int placed = Math.Min(Capacity, amount);
				Capacity -= placed;
				Counts.TryGetValue(itemId, out int owned);
				Counts[itemId] = owned + placed;
				return amount - placed;
			}
		}

		private static ShopGoods Flask(int owned = 0, int buyPrice = 5) => new(1, buyPrice, 2, 9999, owned);
		private static ShopGoods Weapon(int owned = 0, int buyPrice = 50) => new(2, buyPrice, 20, 1, owned);
		private static ShopGoods Wood(int owned = 12) => new(3, 2, 1, 500, owned);

		[Test]
		public void NetSumsBuyAndSellLines()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Weapon(), ShopCartSide.Buy, 240);
			cart.AddOne(Wood(), ShopCartSide.Sell, 240);
			cart.AddOne(Wood(), ShopCartSide.Sell, 240);

			Assert.AreEqual(-58, cart.Net);
			Assert.AreEqual(182, cart.WalletAfter(240));
			Assert.IsTrue(cart.CanCheckout(240));
		}

		[Test]
		public void AddingDoesNotTouchWallet()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Weapon(), ShopCartSide.Buy, 240);
			Assert.AreEqual(240, cart.WalletAfter(240) + 50);
		}

		[Test]
		public void CannotAddItemPricedAboveWallet()
		{
			ShopCart cart = new(LINE_LIMIT);
			Assert.AreEqual(ShopCartAddResult.CannotAfford, cart.AddOne(Weapon(), ShopCartSide.Buy, 30));
			Assert.IsTrue(cart.IsEmpty);
		}

		[Test]
		public void TotalAboveWalletBlocksCheckoutAndReportsShortfall()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(new ShopGoods(10, 20, 1, 500, 0), ShopCartSide.Buy, 30);
			cart.AddOne(new ShopGoods(10, 20, 1, 500, 0), ShopCartSide.Buy, 30);

			Assert.AreEqual(10, cart.Shortfall(30));
			Assert.IsFalse(cart.CanCheckout(30));

			FakeBag bag = new();
			ShopCheckoutResult result = cart.Checkout(30, bag);
			Assert.IsFalse(result.Succeeded);
			Assert.AreEqual(30, result.Wallet);
			Assert.AreEqual(2, cart.Lines[0].Amount);
			Assert.AreEqual(0, bag.Counts.Count);
		}

		[Test]
		public void SellLinesCanFundBuyLines()
		{
			ShopCart cart = new(LINE_LIMIT);
			ShopGoods expensive = new(10, 35, 1, 500, 0);
			Assert.AreEqual(ShopCartAddResult.Added, cart.AddOne(new ShopGoods(10, 30, 1, 500, 0), ShopCartSide.Buy, 30));
			cart.AddOne(new ShopGoods(10, 30, 1, 500, 0), ShopCartSide.Buy, 30);
			for (int i = 0; i < 30; i++)
				cart.AddOne(new ShopGoods(3, 2, 1, 500, 30), ShopCartSide.Sell, 30);

			Assert.AreEqual(ShopCartAddResult.CannotAfford, cart.AddOne(expensive, ShopCartSide.Buy, 30));
			Assert.IsTrue(cart.CanCheckout(30));
			Assert.AreEqual(0, cart.WalletAfter(30));
		}

		[Test]
		public void SingleItemBuyLimitIgnoresOwned()
		{
			ShopCart cart = new(LINE_LIMIT);
			ShopGoods owned = Weapon(owned: 1);
			Assert.AreEqual(ShopCartAddResult.Added, cart.AddOne(owned, ShopCartSide.Buy, 240));
			Assert.AreEqual(ShopCartAddResult.BuyLimitReached, cart.AddOne(owned, ShopCartSide.Buy, 240));
			Assert.AreEqual(1, cart.AmountOf(owned.ItemId, ShopCartSide.Buy));
		}

		[Test]
		public void CountableBuyStopsAtRemainingRoom()
		{
			ShopCart cart = new(LINE_LIMIT);
			ShopGoods goods = new(3, 1, 1, 500, 498);
			Assert.AreEqual(2, cart.LimitOf(goods, ShopCartSide.Buy));
			cart.AddOne(goods, ShopCartSide.Buy, 240);
			cart.AddOne(goods, ShopCartSide.Buy, 240);
			Assert.AreEqual(ShopCartAddResult.BuyLimitReached, cart.AddOne(goods, ShopCartSide.Buy, 240));
		}

		[Test]
		public void CountableBuyStopsAtLineLimit()
		{
			ShopCart cart = new(3);
			ShopGoods goods = new(1, 0, 2, 9999, 0);
			for (int i = 0; i < 3; i++)
				Assert.AreEqual(ShopCartAddResult.Added, cart.AddOne(goods, ShopCartSide.Buy, 0));
			Assert.AreEqual(ShopCartAddResult.BuyLimitReached, cart.AddOne(goods, ShopCartSide.Buy, 0));
		}

		[Test]
		public void SellStopsAtOwned()
		{
			ShopCart cart = new(LINE_LIMIT);
			ShopGoods goods = Wood(owned: 1);
			Assert.AreEqual(ShopCartAddResult.Added, cart.AddOne(goods, ShopCartSide.Sell, 0));
			Assert.AreEqual(ShopCartAddResult.SellLimitReached, cart.AddOne(goods, ShopCartSide.Sell, 0));
		}

		[Test]
		public void FreeShopChargesNothingButStillPaysSales()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Weapon(buyPrice: 0), ShopCartSide.Buy, 0);
			cart.AddOne(Wood(), ShopCartSide.Sell, 0);

			FakeBag bag = new();
			bag.Counts[3] = 12;
			ShopCheckoutResult result = cart.Checkout(0, bag);
			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(1, result.Wallet);
			Assert.AreEqual(1, bag.Counts[2]);
			Assert.AreEqual(11, bag.Counts[3]);
		}

		[Test]
		public void BuyAndSellOfSameItemAreSeparateLines()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Flask(owned: 6), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(owned: 6), ShopCartSide.Sell, 240);
			Assert.AreEqual(2, cart.Lines.Count);
			Assert.AreEqual(-3, cart.Net);
		}

		[Test]
		public void RemoveOneDropsLineAtZero()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);

			Assert.IsTrue(cart.RemoveOne(1, ShopCartSide.Buy));
			Assert.AreEqual(1, cart.AmountOf(1, ShopCartSide.Buy));
			Assert.IsTrue(cart.RemoveOne(1, ShopCartSide.Buy));
			Assert.IsTrue(cart.IsEmpty);
			Assert.IsFalse(cart.RemoveOne(1, ShopCartSide.Buy));
		}

		[Test]
		public void EmptyCartCannotCheckout()
		{
			ShopCart cart = new(LINE_LIMIT);
			Assert.IsFalse(cart.CanCheckout(240));
			Assert.IsFalse(cart.Checkout(240, new FakeBag()).Succeeded);
		}

		[Test]
		public void CheckoutAppliesWalletAndBagThenClearsCart()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Weapon(), ShopCartSide.Buy, 240);
			cart.AddOne(Wood(), ShopCartSide.Sell, 240);

			FakeBag bag = new();
			bag.Counts[3] = 12;
			ShopCheckoutResult result = cart.Checkout(240, bag);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(181, result.Wallet);
			Assert.AreEqual(-59, result.Net);
			Assert.AreEqual(3, result.BoughtAmount);
			Assert.AreEqual(1, result.SoldAmount);
			Assert.AreEqual(2, bag.Counts[1]);
			Assert.AreEqual(1, bag.Counts[2]);
			Assert.AreEqual(11, bag.Counts[3]);
			Assert.IsTrue(cart.IsEmpty);
		}

		[Test]
		public void FullBagChargesOnlyPlacedItems()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);
			cart.AddOne(Flask(), ShopCartSide.Buy, 240);

			FakeBag bag = new() { Capacity = 1 };
			ShopCheckoutResult result = cart.Checkout(240, bag);

			Assert.AreEqual(235, result.Wallet);
			Assert.AreEqual(1, result.BoughtAmount);
			Assert.AreEqual(2, result.UnplacedAmount);
		}

		[Test]
		public void MissingSaleCannotOverdraftBuys()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.AddOne(new ShopGoods(10, 30, 1, 500, 0), ShopCartSide.Buy, 30);
			cart.AddOne(new ShopGoods(10, 30, 1, 500, 0), ShopCartSide.Buy, 30);
			for (int i = 0; i < 30; i++)
				cart.AddOne(new ShopGoods(3, 2, 1, 500, 30), ShopCartSide.Sell, 30);

			FakeBag bag = new();
			bag.Counts[3] = 0;
			ShopCheckoutResult result = cart.Checkout(30, bag);

			Assert.AreEqual(0, result.Wallet);
			Assert.AreEqual(0, result.SoldAmount);
			Assert.AreEqual(1, result.BoughtAmount);
			Assert.AreEqual(1, result.UnplacedAmount);
		}

		[Test]
		public void ResaleProfitPriceIsReportedAsIs()
		{
			ShopCart cart = new(LINE_LIMIT);
			ShopGoods goldOre = new(28, 4, 6, 500, 5);
			cart.AddOne(goldOre, ShopCartSide.Buy, 240);
			cart.AddOne(goldOre, ShopCartSide.Sell, 240);
			Assert.AreEqual(2, cart.Net);
		}

		private sealed class FakeItemData : IItemData
		{
			public int ID { get; }
			public int MaxAmount { get; }
			public ItemType Type => default;
			public ItemGrade Grade => default;

			public FakeItemData(int id, int maxAmount)
			{
				ID = id;
				MaxAmount = maxAmount;
			}
		}

		[Test]
		public void ReachableAmountCountsWhatTheCartAlreadySpends()
		{
			ShopCart cart = new(LINE_LIMIT);
			Assert.AreEqual(4, cart.ReachableAmount(new ShopGoods(10, 50, 1, 10, 0), ShopCartSide.Buy, 240));
			cart.SetAmount(Flask(), ShopCartSide.Buy, 20, 240);
			Assert.AreEqual(2, cart.ReachableAmount(new ShopGoods(10, 50, 1, 10, 0), ShopCartSide.Buy, 240));
			Assert.AreEqual(48, cart.ReachableAmount(Flask(), ShopCartSide.Buy, 240));
		}

		[Test]
		public void ReachableAmountCountsNyangFromSales()
		{
			ShopCart cart = new(LINE_LIMIT);
			Assert.AreEqual(0, cart.ReachableAmount(Flask(), ShopCartSide.Buy, 0));
			cart.SetAmount(Wood(), ShopCartSide.Sell, 12, 0);
			Assert.AreEqual(2, cart.ReachableAmount(Flask(), ShopCartSide.Buy, 0));
		}

		[Test]
		public void SetAmountStopsAtReachableAmount()
		{
			ShopCart cart = new(LINE_LIMIT);
			Assert.AreEqual(3, cart.SetAmount(Flask(), ShopCartSide.Buy, int.MaxValue, 17));
			Assert.AreEqual(2, cart.WalletAfter(17));
			Assert.AreEqual(12, cart.SetAmount(Wood(), ShopCartSide.Sell, int.MaxValue, 17));
			Assert.AreEqual(LINE_LIMIT, new ShopCart(LINE_LIMIT).SetAmount(Flask(buyPrice: 0), ShopCartSide.Buy, int.MaxValue, 0));
		}

		[Test]
		public void SetAmountLowersEvenWhenShortAndZeroRemovesLine()
		{
			ShopCart cart = new(LINE_LIMIT);
			cart.SetAmount(Wood(), ShopCartSide.Sell, 12, 0);
			cart.SetAmount(Flask(), ShopCartSide.Buy, 2, 0);
			cart.SetAmount(Wood(), ShopCartSide.Sell, 0, 0);
			Assert.IsFalse(cart.CanCheckout(0));
			Assert.AreEqual(2, cart.SetAmount(Flask(), ShopCartSide.Buy, 3, 0));
			Assert.AreEqual(1, cart.SetAmount(Flask(), ShopCartSide.Buy, 1, 0));
			Assert.AreEqual(0, cart.SetAmount(Flask(), ShopCartSide.Buy, 0, 0));
			Assert.IsTrue(cart.IsEmpty);
		}

		[Test]
		public void FitsInUsesStacksAndSlotsFreedBySales()
		{
			FakeItemData flask = new(1, 10);
			FakeItemData weapon = new(2, 1);
			FakeItemData wood = new(3, 500);
			Dictionary<int, IItemData> catalog = new() { { 1, flask }, { 2, weapon }, { 3, wood } };
			List<Item> slots = new() { new Item(Guid.NewGuid(), flask, 7), new Item(Guid.NewGuid(), wood, 12) };

			ShopCart cart = new(LINE_LIMIT);
			cart.SetAmount(new ShopGoods(1, 0, 2, 10, 7), ShopCartSide.Buy, 3, 0);
			Assert.IsTrue(cart.FitsIn(slots, id => catalog[id]));

			cart.SetAmount(Weapon(buyPrice: 0), ShopCartSide.Buy, 1, 0);
			Assert.IsFalse(cart.FitsIn(slots, id => catalog[id]));

			cart.SetAmount(Wood(), ShopCartSide.Sell, 11, 0);
			Assert.IsFalse(cart.FitsIn(slots, id => catalog[id]));
			cart.SetAmount(Wood(), ShopCartSide.Sell, 12, 0);
			Assert.IsTrue(cart.FitsIn(slots, id => catalog[id]));

			Assert.AreEqual(7, slots[0].Amount);
			Assert.AreEqual(12, slots[1].Amount);
		}
	}
}
