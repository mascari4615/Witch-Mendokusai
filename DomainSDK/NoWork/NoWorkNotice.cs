namespace WitchMendokusai
{
	/// <summary>방금 일어난 일 하나. 안 쓰는 값은 Slot -1, Amount 0, Text 빈 글</summary>
	public readonly struct NoWorkNotice
	{
		public const int NO_SLOT = -1;

		public NoWorkNoticeKind Kind { get; }
		public int Slot { get; }
		public double Amount { get; }
		public bool IsBig { get; }
		/// <summary>가운데 크게 띄울 글. 없으면 빈 글</summary>
		public string Text { get; }
		public NoWorkUpgradeKind? Upgrade { get; }

		public NoWorkNotice(NoWorkNoticeKind kind, int slot = NO_SLOT, double amount = 0, bool isBig = false, string text = "", NoWorkUpgradeKind? upgrade = null)
		{
			Kind = kind;
			Slot = slot;
			Amount = amount;
			IsBig = isBig;
			Text = text;
			Upgrade = upgrade;
		}
	}
}
