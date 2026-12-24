using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>뽑기와 값. 상점 칸, 유물 셋, 월세, 다음 밤에 올 적</summary>
	public sealed class RentDayShop
	{
		private readonly RentDayContent content;
		private readonly RentDayRun run;
		private readonly RentDayRandom random;

		public RentDayShop(RentDayContent content, RentDayRun run, RentDayRandom random)
		{
			this.content = content;
			this.run = run;
			this.random = random;
		}

		private RentDayModeDefinition Mode => content.Mode(run.Mode);
		private RentDayRules Rules => content.Rules;
		private bool IsFight => run.Mode == RentDayMode.Fight;

		public RentDayItemKind Draw(RentDayGrade grade)
		{
			List<RentDayItemDefinition> pool = content.Items.FindAll(item => item.Grade == grade && (Mode.HasExtraItems || item.IsExtra == false));
			return pool[random.Next(pool.Count)].Kind;
		}

		/// <summary>오래 버틸수록 귀한 것이 자주. 월세 낸 날(big)은 흔한 것이 안 나옴</summary>
		public List<RentDayItemKind> DrawOffers(bool isBig)
		{
			double growth = Math.Min(1, run.Rent / (double)(IsFight ? content.Battle.GrowthNight : Rules.GrowthRent));
			List<RentDayItemKind> offers = new();
			while (offers.Count < Mode.OfferCount)
			{
				RentDayItemKind kind = Draw(DrawGrade(isBig, growth));
				if (offers.Contains(kind) == false)
					offers.Add(kind);
			}
			return offers;
		}

		private RentDayGrade DrawGrade(bool isBig, double growth)
		{
			double roll = random.Next();
			if (isBig)
				return roll < Rules.BigPreciousChance + (growth * Rules.BigPreciousGrowth) ? RentDayGrade.Precious : RentDayGrade.Rare;
			if (roll < Rules.PreciousChance + (growth * Rules.PreciousGrowth))
				return RentDayGrade.Precious;
			return roll < Rules.RareChance + (growth * Rules.RareGrowth) ? RentDayGrade.Rare : RentDayGrade.Common;
		}

		public List<RentDayItemKind> DrawRelics()
		{
			List<RentDayItemKind> left = content.Items.Where(item => item.IsRelic && run.HasRelic(item.Kind) == false).Select(item => item.Kind).ToList();
			return Shuffle(left).Take(Rules.RelicChoices).ToList();
		}

		public RentDayWeekKind DrawWeek()
		{
			List<RentDayWeekDefinition> others = content.Weeks.FindAll(week => week.Kind != run.Week);
			return Mode.HasWeeks && run.Rent > 0 ? others[random.Next(others.Count)].Kind : RentDayWeekKind.None;
		}

		public List<RentDayWaveFoe> DrawWave()
		{
			RentDayBattleRules battle = content.Battle;
			int night = run.Rent;
			List<RentDayFoeKind> pool = new();
			foreach (RentDayFoeDefinition foe in content.Foes)
			{
				if (foe.IsBoss || foe.FromNight > night)
					continue;
				pool.Add(foe.Kind);
				if (foe.FromNight == 0)
					pool.Add(foe.Kind);
			}

			int count = battle.FoeCount + (int)Math.Floor(night * battle.FoeCountPerNight);
			bool isTwoSided = night >= battle.TwoSidesFromNight;
			List<RentDayWaveFoe> wave = new();
			for (int i = 0; i < count; i++)
			{
				RentDayFoeKind kind = pool[random.Next(pool.Count)];
				bool isFromRight = isTwoSided && random.Next() < 0.5;
				wave.Add(new RentDayWaveFoe { Kind = kind, IsFromRight = isFromRight, Lane = random.Next(), Order = i });
			}
			if (night % battle.BossEveryNights == battle.BossEveryNights - 1)
			{
				RentDayFoeDefinition boss = content.Foes.Find(foe => foe.IsBoss);
				wave.Add(new RentDayWaveFoe { Kind = boss.Kind, IsFromRight = random.Next() < 0.5, Lane = 0.5, Order = 1 });
			}
			return wave;
		}

		/// <summary>떨어지는 방: 가진 것 가운데 칸 수만큼 아무 데나</summary>
		public List<RentDayCell> Scatter()
		{
			List<RentDayPiece> pieces = Shuffle(new List<RentDayPiece>(run.Pieces)).Take(Rules.CellCount).ToList();
			List<int> places = Shuffle(Enumerable.Range(0, Rules.CellCount).ToList());
			return pieces.Select((piece, i) => new RentDayCell(content, piece, places[i])).ToList();
		}

		private List<T> Shuffle<T>(List<T> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int other = random.Next(i + 1);
				(list[i], list[other]) = (list[other], list[i]);
			}
			return list;
		}

		public double Due
		{
			get
			{
				List<double> rents = Mode.Rents;
				if (rents.Count == 0)
					return 0;
				if (run.Rent < rents.Count)
					return rents[run.Rent];
				return RentDayCell.Round(rents[rents.Count - 1] * Math.Pow(Rules.RentGrowth, run.Rent - rents.Count + 1));
			}
		}

		public double RerollCost
		{
			get
			{
				double cost = IsFight
					? content.Battle.RerollCoins
					: Math.Max(Rules.RerollMinimum, RentDayCell.Round(Due * Rules.RerollShare)) * (1 + run.Rerolls);
				if (run.HasRelic(RentDayItemKind.LoyaltyCard) == false)
					return cost;
				return run.Rerolls == 0 ? 0 : Math.Ceiling(cost * content.Item(RentDayItemKind.LoyaltyCard).Times);
			}
		}

		public int PriceOf(RentDayItemKind kind)
		{
			RentDayGrade grade = content.Item(kind).Grade;
			return grade == RentDayGrade.Special ? content.Battle.OtherPrice : content.Battle.Prices[(int)grade];
		}

		public int RefundOf(RentDayPiece piece) => PriceOf(piece.Kind) * piece.Level;

		public int MergeCountOf(RentDayItemKind kind) =>
			run.HasRelic(RentDayItemKind.TwinDolls) && content.Item(kind).Grade == RentDayGrade.Common ? content.Item(RentDayItemKind.TwinDolls).Every : Rules.MergeCount;

		public int BenchSize => Rules.BenchSize + (run.HasRelic(RentDayItemKind.BigBasket) ? (int)content.Item(RentDayItemKind.BigBasket).Give : 0);
	}
}
