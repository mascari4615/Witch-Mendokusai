using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>지금 판에서 나오는 값. 읽기만 하고 난수와 상태 변경이 없음</summary>
	public sealed class NoWorkFormulas
	{
		private readonly NoWorkContent content;
		private readonly NoWorkState state;

		public NoWorkFormulas(NoWorkContent content, NoWorkState state)
		{
			this.content = content;
			this.state = state;
		}

		private NoWorkRules Rules => content.Rules;

		public NoWorkHouseDefinition House => content.HouseAt(state.House);
		public NoWorkHouseDefinition NextHouse => content.HouseAt(state.House + 1);
		/// <summary>0 이 첫 생</summary>
		public int Life => state.House / content.Houses.Count;
		/// <summary>이번 이사가 다음 생의 시작</summary>
		public bool IsNextLife => (state.House + 1) % content.Houses.Count == 0;

		/// <summary>이 집의 하루 단위</summary>
		public double Unit => Math.Pow(Rules.House.UnitGrowth, state.House);
		public double Need => NeedAt(state.House);
		public bool CanMove => state.Days >= Need;
		public bool IsLow => state.Days < Rules.LowDays * Unit;
		/// <summary>이사 막대 (0~1). 초반이 보이게 제곱근</summary>
		public double MoveProgress => Math.Min(1, Math.Sqrt(Math.Max(0, state.Days) / Need));

		public double NeedAt(int house)
		{
			List<double> needs = Rules.House.Needs;
			int last = needs.Count - 1;
			double need = house <= last ? needs[house] : needs[last] * Math.Pow(needs[last] / needs[last - 1], house - last);
			return Rules.House.NeedBase * Math.Pow(Rules.House.UnitGrowth, house) * need;
		}

		public int Slots => Rules.Job.BaseSlots + Level(NoWorkUpgradeKind.Maker);

		/// <summary>누르기와 게임값에 함께 붙는 배수</summary>
		public double Income =>
			Unit * Math.Pow(Rules.Job.ServerRoomGrowth, Level(NoWorkUpgradeKind.ServerRoom)) * Math.Pow(Rules.Job.GoldenToiletGrowth, Level(NoWorkUpgradeKind.GoldenToilet));

		/// <summary>한 번 누를 때 버는 시간. 폭주와 콤보 전</summary>
		public double Power =>
			Rules.Tap.Hours * Math.Pow(Rules.Tap.KeyboardGrowth, Level(NoWorkUpgradeKind.Keyboard)) * (1 + (state.Made * Rules.Tap.HoursPerMade)) * Income * Hands;

		/// <summary>지금 한 번 누르면 버는 시간. 한 방은 빼고</summary>
		public double HoursPerTap => Power * FeverMultiplier * ComboInterest;
		public double Hands => 1 + Level(NoWorkPerkKind.BothHands);
		public double ComboInterest => 1 + (Math.Min(state.Combo, Rules.Tap.ComboInterestLimit) / Rules.Tap.ComboInterestStep * Level(NoWorkPerkKind.ComboInterest));

		public double CriticalChance =>
			Rules.Tap.CriticalChance + (Level(NoWorkUpgradeKind.WristSnap) * Rules.Tap.CriticalPerWristSnap) + (Level(NoWorkPerkKind.GoldenWrist) * Rules.Tap.CriticalPerGoldenWrist);
		public double CriticalMultiplier => Rules.Tap.CriticalMultiplier * Math.Pow(Rules.Tap.GoldenWristGrowth, Level(NoWorkPerkKind.GoldenWrist));

		public bool IsFever => state.FeverLeft > 0;
		public bool IsSuperFever => state.SuperLeft > 0;
		public double FeverSeconds => Rules.Fever.Seconds + (Level(NoWorkUpgradeKind.EnergyDrink) * Rules.Fever.SecondsPerDrink);
		/// <summary>폭주까지 필요한 누름</summary>
		public double FeverTaps =>
			Math.Max(Rules.Fever.MinimumTaps, NoWorkFormat.Round(Rules.Fever.Taps * Math.Pow(Rules.Fever.WarmHandsFactor, Level(NoWorkPerkKind.WarmHands))));
		/// <summary>폭주 막대 (0~1). 폭주 중에는 남은 시간, 아니면 모은 누름</summary>
		public double FeverProgress => Math.Min(1, IsFever ? state.FeverLeft / FeverSeconds : state.Heat / FeverTaps);

		public double FeverMultiplier
		{
			get
			{
				int trains = Level(NoWorkPerkKind.RunawayTrain);
				if (IsSuperFever)
					return Rules.Fever.SuperMultiplier + (trains * Rules.Fever.SuperMultiplierPerTrain);
				return IsFever ? Rules.Fever.Multiplier + (trains * Rules.Fever.MultiplierPerTrain) : 1;
			}
		}

		public double AutoTapsPerSecond =>
			(Level(NoWorkPerkKind.StandIn) * Rules.AutoTap.PerStandIn) + (Level(NoWorkUpgradeKind.RobotCleaner) * Rules.AutoTap.PerRobot);

		public double JobSpeed => 1 + (Level(NoWorkUpgradeKind.GraphicsCard) * Rules.Job.SpeedPerGraphicsCard);
		public double PromoterMultiplier => Math.Pow(Rules.Job.PromoterGrowth, Level(NoWorkUpgradeKind.Promoter));
		public double SequelChance => Rules.Release.SequelChance + (Level(NoWorkUpgradeKind.Satellite) * Rules.Release.SequelPerSatellite);

		/// <summary>만드는 중의 막대 (0~1)</summary>
		public double WorkProgress(NoWorkJob job) => Math.Min(1, job.Time / job.Length);
		/// <summary>다듬기 막대 (0~1)</summary>
		public double PolishProgress(NoWorkJob job) => Math.Min(1, job.Polish / Rules.Release.PolishGoal);

		public double LoseChance(NoWorkJob job)
		{
			NoWorkRetryRules retry = Rules.Retry;
			double chance = retry.LoseChance + (job.Retries * retry.LosePerRetry)
				- (Level(NoWorkPerkKind.SavingHabit) * retry.LosePerSavingHabit) + (Level(NoWorkPerkKind.Gambler) * retry.LosePerGambler);
			return Math.Max(retry.LoseMinimum, Math.Min(retry.LoseMaximum, chance));
		}

		public double JackpotChance => Rules.Retry.JackpotChance + (Level(NoWorkPerkKind.Gambler) * Rules.Retry.JackpotPerGambler);

		/// <summary>출시 버튼에 적는 어림값. 대박과 두 번 팔기는 안 들어감</summary>
		public double Estimate(NoWorkJob job) => Math.Max(1, job.BaseDays * job.Multiplier);

		public double BustChance(NoWorkRoulette roulette) =>
			Math.Min(Rules.Roulette.BustMaximum, Rules.Roulette.BustChance + (roulette.Spins * Rules.Roulette.BustPerSpin));

		private int Level(NoWorkUpgradeKind kind) => state.LevelOf(kind);
		private int Level(NoWorkPerkKind kind) => state.LevelOf(kind);
	}
}
