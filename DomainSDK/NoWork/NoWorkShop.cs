using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>지르기. 값, 살 수 있는지, 보이는 순서. 사는 문은 <see cref="NoWorkSession.TryBuy"/></summary>
	public sealed class NoWorkShop
	{
		private readonly NoWorkContent content;
		private readonly NoWorkState state;
		private readonly NoWorkFormulas formulas;
		private readonly NoWorkFormat format;

		public NoWorkShop(NoWorkContent content, NoWorkState state, NoWorkFormulas formulas, NoWorkFormat format)
		{
			this.content = content;
			this.state = state;
			this.formulas = formulas;
			this.format = format;
		}

		public bool IsLocked(NoWorkUpgradeKind kind) => content.Upgrade(kind).House > state.House;
		public bool IsSoldOut(NoWorkUpgradeKind kind) => state.LevelOf(kind) >= content.Upgrade(kind).Costs.Count;

		/// <summary>다음 하나의 값. 다 산 물건에는 부르지 않음</summary>
		public double Cost(NoWorkUpgradeKind kind)
		{
			NoWorkShopRules rules = content.Rules.Shop;
			double cost = content.Upgrade(kind).Costs[state.LevelOf(kind)];
			return Math.Max(rules.MinimumCost, cost * formulas.Unit * Math.Pow(rules.DiscountFactor, state.LevelOf(NoWorkPerkKind.RegularDiscount)));
		}

		public bool CanBuy(NoWorkUpgradeKind kind) =>
			IsLocked(kind) == false && IsSoldOut(kind) == false && state.Days >= Cost(kind) + (content.Rules.Shop.KeptDays * formulas.Unit);

		/// <summary>진열 순서. 열린 것과 다음에 열릴 하나, 다 산 것은 맨 아래</summary>
		public List<NoWorkUpgradeKind> Shelf()
		{
			NoWorkUpgradeDefinition nextLocked = content.Upgrades.Find(upgrade => IsLocked(upgrade.Kind));
			return content.Upgrades
				.Where(upgrade => upgrade == nextLocked || IsLocked(upgrade.Kind) == false)
				.Select(upgrade => upgrade.Kind)
				.OrderBy(kind => IsSoldOut(kind) ? 1 : 0)
				.ToList();
		}

		/// <summary>값을 치르고 가운데 띄울 글을 돌려줌</summary>
		internal string Buy(NoWorkUpgradeKind kind)
		{
			string before = Measure(kind);
			state.Days -= Cost(kind);
			state.Upgrades[kind] = state.LevelOf(kind) + 1;
			return string.Format(content.Upgrade(kind).BoughtText, before, Measure(kind));
		}

		/// <summary>사면 달라지는 값의 지금 모습</summary>
		private string Measure(NoWorkUpgradeKind kind)
		{
			switch (kind)
			{
				case NoWorkUpgradeKind.Keyboard:
				case NoWorkUpgradeKind.ServerRoom:
				case NoWorkUpgradeKind.GoldenToilet:
					return format.Hours(formulas.Power);
				case NoWorkUpgradeKind.WristSnap:
					return NoWorkFormat.Percent(formulas.CriticalChance);
				case NoWorkUpgradeKind.EnergyDrink:
					return NoWorkFormat.Number(formulas.FeverSeconds);
				case NoWorkUpgradeKind.Maker:
					return NoWorkFormat.Number(formulas.Slots);
				case NoWorkUpgradeKind.GraphicsCard:
					return NoWorkFormat.OneDecimal(formulas.JobSpeed);
				case NoWorkUpgradeKind.Promoter:
					return NoWorkFormat.OneDecimal(formulas.PromoterMultiplier);
				case NoWorkUpgradeKind.Satellite:
					return NoWorkFormat.Percent(formulas.SequelChance);
				default:
					return NoWorkFormat.Number(state.LevelOf(kind));
			}
		}
	}
}
