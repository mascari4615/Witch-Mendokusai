using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>수치 묶음. 값은 NoWorkContent.json 에만 있음</summary>
	public sealed class NoWorkRules
	{
		/// <summary>한 걸음의 가장 긴 시간 (초)</summary>
		public double MaxStep { get; set; }
		/// <summary>한 번의 Advance 로 흐르는 가장 긴 시간. 자리를 비운 긴 프레임을 몰아 돌리지 않음</summary>
		public double LongestAdvance { get; set; }
		public double SecondsPerDay { get; set; }
		public double HoursPerDay { get; set; }
		public double StartDays { get; set; }
		public double WageDays { get; set; }
		/// <summary>이보다 적으면 날 글자를 붉게 (집 단위)</summary>
		public double LowDays { get; set; }

		public NoWorkHouseRules House { get; set; } = new();
		public NoWorkShopRules Shop { get; set; } = new();
		public NoWorkTapRules Tap { get; set; } = new();
		public NoWorkFeverRules Fever { get; set; } = new();
		public NoWorkAutoTapRules AutoTap { get; set; } = new();
		public NoWorkJobRules Job { get; set; } = new();
		public NoWorkReleaseRules Release { get; set; } = new();
		public NoWorkRetryRules Retry { get; set; } = new();
		public NoWorkParcelRules Parcel { get; set; } = new();
		public NoWorkRouletteRules Roulette { get; set; } = new();
	}

	public sealed class NoWorkHouseRules
	{
		/// <summary>집마다 날의 단위가 커지는 배수</summary>
		public double UnitGrowth { get; set; }
		public double NeedBase { get; set; }
		/// <summary>집별 이사 목표. 표를 넘으면 마지막 두 값의 비율로 계속 자람</summary>
		public List<double> Needs { get; set; } = new();
		public int OfferCount { get; set; }
		public int LateOfferCount { get; set; }
		/// <summary>이 집으로 갈 때부터 LateOfferCount 장</summary>
		public int LateOfferHouse { get; set; }
	}

	public sealed class NoWorkShopRules
	{
		public double MinimumCost { get; set; }
		/// <summary>사고 나서도 남아야 하는 날 (집 단위)</summary>
		public double KeptDays { get; set; }
		public double DiscountFactor { get; set; }
	}

	public sealed class NoWorkTapRules
	{
		public double Hours { get; set; }
		public double KeyboardGrowth { get; set; }
		public double HoursPerMade { get; set; }
		public double ComboSeconds { get; set; }
		public int ComboInterestLimit { get; set; }
		public double ComboInterestStep { get; set; }
		/// <summary>이 횟수까지는 콤보를 안 보임</summary>
		public int ComboHiddenUntil { get; set; }
		public double CriticalChance { get; set; }
		public double CriticalPerWristSnap { get; set; }
		public double CriticalPerGoldenWrist { get; set; }
		public double CriticalMultiplier { get; set; }
		public double GoldenWristGrowth { get; set; }
		public double FeverPush { get; set; }
	}

	public sealed class NoWorkFeverRules
	{
		public double Taps { get; set; }
		public double MinimumTaps { get; set; }
		public double WarmHandsFactor { get; set; }
		public double CoolingPerSecond { get; set; }
		public double Seconds { get; set; }
		public double SecondsPerDrink { get; set; }
		public double Multiplier { get; set; }
		public double MultiplierPerTrain { get; set; }
		public int SuperHouse { get; set; }
		public int SuperTaps { get; set; }
		public double SuperSeconds { get; set; }
		public double SuperMinimumFever { get; set; }
		public double SuperMultiplier { get; set; }
		public double SuperMultiplierPerTrain { get; set; }
	}

	public sealed class NoWorkAutoTapRules
	{
		public double PerStandIn { get; set; }
		public double PerRobot { get; set; }
		public double PowerRatio { get; set; }
		public double Push { get; set; }
	}

	public sealed class NoWorkJobRules
	{
		public int BaseSlots { get; set; }
		/// <summary>집 전용 소재가 공통 소재보다 잘 뽑히는 배수</summary>
		public int LocalThemeWeight { get; set; }
		public double LengthBase { get; set; }
		public double LengthSpread { get; set; }
		public double SpeedPerGraphicsCard { get; set; }
		public double BaseDays { get; set; }
		public double BaseSpread { get; set; }
		public double DaysPerMade { get; set; }
		public double PromoterGrowth { get; set; }
		public double ServerRoomGrowth { get; set; }
		public double GoldenToiletGrowth { get; set; }
		public double PushWorking { get; set; }
		public double PushRolling { get; set; }
		public double PushResultEarly { get; set; }
		public double PushResult { get; set; }
		public double ResultEarlySeconds { get; set; }
		public double CatCheckRatio { get; set; }
		public double CatChance { get; set; }
		public double CatMultiplier { get; set; }
		public double SoldSeconds { get; set; }
		public double LostSeconds { get; set; }
	}

	public sealed class NoWorkReleaseRules
	{
		public double AutoSeconds { get; set; }
		public double PolishGoal { get; set; }
		public double PolishGrowth { get; set; }
		public double PolishMinimumSeconds { get; set; }
		/// <summary>뽑은 값이 Below 보다 작은 첫 줄</summary>
		public List<NoWorkOutcome> Outcomes { get; set; } = new();
		public double BigFactor { get; set; }
		public double BigMultiplier { get; set; }
		public double BadFactor { get; set; }
		public double BadMultiplierLimit { get; set; }
		public double ChainChance { get; set; }
		public int SequelHouse { get; set; }
		public double SequelChance { get; set; }
		public double SequelPerSatellite { get; set; }
		public double SequelMultiplier { get; set; }
		public int SequelGrowthLimit { get; set; }
		public int LateSequelEdition { get; set; }
	}

	public sealed class NoWorkOutcome
	{
		public double Below { get; set; }
		public double Factor { get; set; }
	}

	public sealed class NoWorkRetryRules
	{
		public double Seconds { get; set; }
		public double LoseChance { get; set; }
		public double LosePerRetry { get; set; }
		public double LosePerSavingHabit { get; set; }
		public double LosePerGambler { get; set; }
		public double LoseMinimum { get; set; }
		public double LoseMaximum { get; set; }
		public double JackpotChance { get; set; }
		public double JackpotPerGambler { get; set; }
		public double JackpotMultiplier { get; set; }
		public double Multiplier { get; set; }
		public double UninsuredFactor { get; set; }
		/// <summary>고치는 동안 화면이 번갈아 보일 배수. 규칙과 무관</summary>
		public List<int> ReelFaces { get; set; } = new();
	}

	public sealed class NoWorkParcelRules
	{
		public double FirstSeconds { get; set; }
		public double AfterMoveSeconds { get; set; }
		public double Seconds { get; set; }
		public double SecondsSpread { get; set; }
		/// <summary>이보다 많이 눌러야 택배가 오기 시작</summary>
		public int TapsBeforeFirst { get; set; }
		public double OpenByItselfSeconds { get; set; }
		public double RouletteChance { get; set; }
		public double RouletteDaysRatio { get; set; }
		public double RoulettePowerRatio { get; set; }
		public double DaysBelow { get; set; }
		public double DrinkBelow { get; set; }
		public double GamesBelow { get; set; }
		public double DaysRatio { get; set; }
		public double DaysRatioSpread { get; set; }
		public double DaysPowerRatio { get; set; }
		public double UnopenedRatio { get; set; }
		public double GamesMultiplier { get; set; }
		public List<NoWorkSpot> Spots { get; set; } = new();
	}

	public struct NoWorkSpot
	{
		public double X { get; set; }
		public double Z { get; set; }
	}

	public sealed class NoWorkRouletteRules
	{
		public double MinimumPot { get; set; }
		public double BustChance { get; set; }
		public double BustPerSpin { get; set; }
		public double BustMaximum { get; set; }
		public int Multiplier { get; set; }
		/// <summary>뽑은 값이 Above 보다 큰 첫 줄. 없으면 Multiplier</summary>
		public List<NoWorkPrize> Prizes { get; set; } = new();
		public double SpinSeconds { get; set; }
		public double BustSeconds { get; set; }
		public double TakeByItselfSeconds { get; set; }
		/// <summary>이보다 많이 돌리고 챙기면 크게 축하</summary>
		public int BigSpins { get; set; }
		/// <summary>도는 동안 화면이 번갈아 보일 배수. 0 은 꽝. 규칙과 무관</summary>
		public List<int> ReelFaces { get; set; } = new();
		public List<int> UpperFaces { get; set; } = new();
		public List<int> LowerFaces { get; set; } = new();
	}

	public sealed class NoWorkPrize
	{
		public double Above { get; set; }
		public int Multiplier { get; set; }
	}
}
