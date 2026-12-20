using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>영입 상점. 한 번에 서로 다른 유닛만 보이고, 판 칸은 다음 새로고침까지 비어 있음</summary>
	public sealed class AugmentDefenseShop
	{
		private readonly AugmentDefenseContent content;
		private readonly AugmentDefenseRandom random;
		private readonly AugmentDefenseUnitDefinition[] offers;

		public AugmentDefenseShop(AugmentDefenseContent content, AugmentDefenseRandom random)
		{
			this.content = content;
			this.random = random;
			offers = new AugmentDefenseUnitDefinition[content.Rules.ShopSize];
			Refresh();
		}

		/// <summary>빈 칸은 null</summary>
		public IReadOnlyList<AugmentDefenseUnitDefinition> Offers => offers;
		public bool IsLocked { get; internal set; }

		internal void Refresh()
		{
			List<AugmentDefenseUnitDefinition> pool = new(content.Units);
			for (int i = 0; i < offers.Length; i++)
			{
				int picked = Draw(pool);
				offers[i] = pool[picked];
				pool.RemoveAt(picked);
			}
		}

		internal AugmentDefenseUnitDefinition Take(int index)
		{
			AugmentDefenseUnitDefinition offer = offers[index];
			offers[index] = null;
			return offer;
		}

		internal void PutBack(int index, AugmentDefenseUnitDefinition offer) => offers[index] = offer;

		private int Draw(List<AugmentDefenseUnitDefinition> pool)
		{
			List<double> weights = content.Rules.ShopCostWeights;
			double sum = 0;
			foreach (AugmentDefenseUnitDefinition unit in pool)
				sum += weights[unit.Cost];

			double draw = random.Next() * sum;
			int index = 0;
			while (index < pool.Count - 1 && draw >= weights[pool[index].Cost])
			{
				draw -= weights[pool[index].Cost];
				index++;
			}
			return index;
		}
	}
}
