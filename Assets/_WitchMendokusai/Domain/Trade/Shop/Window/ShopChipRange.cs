using System;

namespace WitchMendokusai
{
	/// <summary>장바구니 칸에 보일 범위. 칸보다 많이 담으면 앞뒤 끝 칸이 하나씩 남은 수로 바뀜</summary>
	public sealed class ShopChipRange
	{
		// 앞이 숨으면 남은 수가 한 칸을 차지해 처음 한 걸음은 두 칸
		private const int FIRST_STEP = 2;

		private readonly int slotCount;
		private int total;

		public int Offset { get; private set; }
		public int Shown => Math.Min(RoomFrom(Offset), total - Offset);
		public int HiddenAfter => total - Offset - Shown;

		public ShopChipRange(int slotCount) => this.slotCount = slotCount;

		/// <summary>줄어서 뒤가 비면 앞을 당겨 채움</summary>
		public void SetTotal(int newTotal)
		{
			total = newTotal;
			while (Offset > 0 && (Offset >= total || total - Previous(Offset) <= RoomFrom(Previous(Offset))))
				Offset = Previous(Offset);
		}

		/// <summary>그 순번이 보일 때까지 밂</summary>
		public void Reach(int index)
		{
			if (index < 0 || index >= total)
				throw new ArgumentOutOfRangeException(nameof(index));
			while (index < Offset)
				Offset = Previous(Offset);
			while (index >= Offset + RoomFrom(Offset))
				Offset = Offset > 0 ? Offset + 1 : FIRST_STEP;
		}

		private int RoomFrom(int offset)
		{
			int room = offset > 0 ? slotCount - 1 : slotCount;
			return total - offset > room ? room - 1 : room;
		}

		private static int Previous(int offset) => offset <= FIRST_STEP ? 0 : offset - 1;
	}
}
