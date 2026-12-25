namespace WitchMendokusai
{
	/// <summary>상점 칸과 상세가 같이 보는 물건 하나의 지금 상태. 장바구니가 바뀔 때마다 새로 만듦</summary>
	public sealed class ShopOffer
	{
		public ItemData Item { get; }
		public ShopGoods Goods { get; }
		public ShopCartSide Side { get; }
		/// <summary>값을 받지 않는 상점</summary>
		public bool IsFree { get; }
		/// <summary>장바구니에 담은 수</summary>
		public int Amount { get; }
		/// <summary>지금 담을 수 있는 끝 수</summary>
		public int Reachable { get; }
		/// <summary>아직 안 담았고 남은 냥으로 하나도 못 삼</summary>
		public bool IsShort { get; }

		public bool IsSell => Side == ShopCartSide.Sell;
		public int Price => IsSell ? Goods.SalePrice : Goods.BuyPrice;
		/// <summary>하나만 담을 수 있는 물건. 수량 대신 담기와 빼기</summary>
		public bool IsSingle => (IsSell ? Goods.OwnedAmount : Goods.MaxAmount) == 1;
		public bool IsDimmed => IsShort || (IsSell && Price == 0);

		public ShopOffer(ItemData item, ShopGoods goods, ShopCartSide side, bool isFree, ShopCart cart, int wallet)
		{
			Item = item;
			Goods = goods;
			Side = side;
			IsFree = isFree && side == ShopCartSide.Buy;
			Amount = cart.AmountOf(goods.ItemId, side);
			Reachable = cart.ReachableAmount(goods, side, wallet);
			IsShort = side == ShopCartSide.Buy && Amount == 0 && goods.BuyPrice > cart.WalletAfter(wallet);
		}
	}
}
