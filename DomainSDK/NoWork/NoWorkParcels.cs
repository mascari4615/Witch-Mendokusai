using System;

namespace WitchMendokusai
{
	/// <summary>택배와 그 안의 룰렛</summary>
	internal sealed class NoWorkParcels
	{
		private readonly NoWorkContent content;
		private readonly NoWorkState state;
		private readonly NoWorkRandom random;
		private readonly NoWorkFormulas formulas;
		private readonly NoWorkFormat format;
		private readonly NoWorkJobs jobs;
		private readonly Action<NoWorkNotice> raise;

		public NoWorkParcels(NoWorkContent content, NoWorkState state, NoWorkRandom random, NoWorkFormulas formulas, NoWorkFormat format, NoWorkJobs jobs, Action<NoWorkNotice> raise)
		{
			this.content = content;
			this.state = state;
			this.random = random;
			this.formulas = formulas;
			this.format = format;
			this.jobs = jobs;
			this.raise = raise;
		}

		private NoWorkParcelRules Rules => content.Rules.Parcel;
		private NoWorkRouletteRules RouletteRules => content.Rules.Roulette;

		public bool IsRouletteWaiting => state.Roulette != null && state.Roulette.Phase == NoWorkRoulettePhase.Waiting;

		public void StepParcel(double seconds)
		{
			if (state.Parcel != null)
			{
				state.Parcel.Age += seconds;
				if (state.Parcel.Age > Rules.OpenByItselfSeconds)
					Open(isByHand: false);
				return;
			}
			if (state.Taps <= Rules.TapsBeforeFirst)
				return;
			state.NextParcelIn -= seconds;
			if (state.NextParcelIn >= 0)
				return;
			state.Parcel = new NoWorkParcel { Spot = random.Pick(Rules.Spots) };
			raise(new NoWorkNotice(NoWorkNoticeKind.ParcelArrived));
		}

		/// <summary>손으로 열어야 룰렛이 나옴. 저절로 열리면 날도 절반</summary>
		public void Open(bool isByHand)
		{
			state.NextParcelIn = (Rules.Seconds + (random.Next() * Rules.SecondsSpread)) / (1 + state.LevelOf(NoWorkPerkKind.ParcelAddict));
			state.Parcel = null;
			double drawn = random.Next();
			if (isByHand && state.Roulette == null && random.Next() < Rules.RouletteChance)
				OpenRoulette();
			else if (drawn < Rules.DaysBelow)
				GiveDays(isByHand);
			else if (drawn < Rules.DrinkBelow)
				GiveDrink();
			else if (drawn < Rules.GamesBelow)
				MultiplyGames();
			else
				GiveNothing();
		}

		public void StepRoulette(double seconds)
		{
			NoWorkRoulette roulette = state.Roulette;
			if (roulette == null)
				return;
			roulette.Time += seconds;
			switch (roulette.Phase)
			{
				case NoWorkRoulettePhase.Waiting:
					roulette.IdleTime += seconds;
					if (roulette.IdleTime > RouletteRules.TakeByItselfSeconds)
						TakePot();
					break;
				case NoWorkRoulettePhase.Spinning:
					if (roulette.Time >= RouletteRules.SpinSeconds)
						StopSpin(roulette);
					break;
				default:
					if (roulette.Time > RouletteRules.BustSeconds)
						state.Roulette = null;
					break;
			}
		}

		public void Spin()
		{
			NoWorkRoulette roulette = state.Roulette;
			double drawn = random.Next();
			roulette.Result = drawn < formulas.BustChance(roulette) ? 0 : PrizeOf(drawn);
			roulette.Phase = NoWorkRoulettePhase.Spinning;
			roulette.Time = 0;
			roulette.IdleTime = 0;
			raise(new NoWorkNotice(NoWorkNoticeKind.RouletteSpinning));
		}

		public void TakePot()
		{
			NoWorkRoulette roulette = state.Roulette;
			state.Days += roulette.Pot;
			state.Roulette = null;
			string text = string.Format(content.Texts.Gain, format.Days(roulette.Pot));
			raise(new NoWorkNotice(NoWorkNoticeKind.RouletteTaken, amount: roulette.Pot, isBig: roulette.Spins > RouletteRules.BigSpins, text: text));
		}

		private void OpenRoulette()
		{
			double pot = (state.Days * Rules.RouletteDaysRatio) + (formulas.Power * Rules.RoulettePowerRatio);
			state.Roulette = new NoWorkRoulette { Pot = Math.Max(RouletteRules.MinimumPot, pot) };
			raise(new NoWorkNotice(NoWorkNoticeKind.RouletteOpened, amount: state.Roulette.Pot));
		}

		private void GiveDays(bool isByHand)
		{
			double ratio = Rules.DaysRatio + (random.Next() * Rules.DaysRatioSpread);
			double days = ((state.Days * ratio) + (formulas.Power * Rules.DaysPowerRatio)) * (isByHand ? 1 : Rules.UnopenedRatio);
			state.Days += days;
			raise(new NoWorkNotice(NoWorkNoticeKind.ParcelDays, amount: days, text: string.Format(content.Texts.ParcelDays, format.Days(days))));
		}

		private void GiveDrink()
		{
			state.FeverLeft = formulas.FeverSeconds;
			raise(new NoWorkNotice(NoWorkNoticeKind.ParcelDrink, text: content.Texts.ParcelDrink));
		}

		private void MultiplyGames()
		{
			jobs.MultiplyUnsold(Rules.GamesMultiplier);
			raise(new NoWorkNotice(NoWorkNoticeKind.ParcelGames, amount: Rules.GamesMultiplier, text: content.Texts.ParcelGames));
		}

		private void GiveNothing()
		{
			bool hasCat = state.LevelOf(NoWorkUpgradeKind.Cat) > 0;
			raise(new NoWorkNotice(NoWorkNoticeKind.ParcelEmpty, text: hasCat ? content.Texts.ParcelEmptyWithCat : content.Texts.ParcelEmpty));
		}

		private void StopSpin(NoWorkRoulette roulette)
		{
			roulette.Time = 0;
			if (roulette.Result == 0)
			{
				roulette.Phase = NoWorkRoulettePhase.Bust;
				state.BustCount++;
				raise(new NoWorkNotice(NoWorkNoticeKind.RouletteBust));
				return;
			}
			roulette.Phase = NoWorkRoulettePhase.Waiting;
			roulette.Pot *= roulette.Result;
			roulette.Spins++;
			raise(new NoWorkNotice(NoWorkNoticeKind.RouletteHit, amount: roulette.Result, isBig: roulette.Result > RouletteRules.Multiplier));
		}

		private int PrizeOf(double drawn)
		{
			NoWorkPrize prize = RouletteRules.Prizes.Find(candidate => drawn > candidate.Above);
			return prize == null ? RouletteRules.Multiplier : prize.Multiplier;
		}
	}
}
