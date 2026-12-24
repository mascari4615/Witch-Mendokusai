using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>수치와 글 전부. 규칙 코드는 여기 적힌 값만 읽음. 게임과 시험이 같은 파일을 읽음</summary>
	public sealed class RentDayContent
	{
		public RentDayRules Rules { get; set; } = new();
		public RentDayBattleRules Battle { get; set; } = new();
		public List<RentDayModeDefinition> Modes { get; set; } = new();

		/// <summary>순서가 추첨 순서. 같은 씨앗의 판을 지키려면 새 물건은 끝에 더함</summary>
		public List<RentDayItemDefinition> Items { get; set; } = new();
		public List<RentDayWeekDefinition> Weeks { get; set; } = new();
		public List<RentDayFoeDefinition> Foes { get; set; } = new();
		public List<RentDayStyleDefinition> Styles { get; set; } = new();
		public List<RentDayHouseDefinition> Houses { get; set; } = new();

		private Dictionary<RentDayItemKind, RentDayItemDefinition> itemsByKind;

		public RentDayItemDefinition Item(RentDayItemKind kind)
		{
			if (itemsByKind == null)
			{
				itemsByKind = new Dictionary<RentDayItemKind, RentDayItemDefinition>();
				foreach (RentDayItemDefinition item in Items)
					itemsByKind.Add(item.Kind, item);
			}
			return itemsByKind[kind];
		}

		public RentDayModeDefinition Mode(RentDayMode mode) => Modes.Find(definition => definition.Kind == mode);
		public RentDayWeekDefinition Week(RentDayWeekKind kind) => Weeks.Find(definition => definition.Kind == kind);
		public RentDayFoeDefinition Foe(RentDayFoeKind kind) => Foes.Find(definition => definition.Kind == kind);
		public RentDayStyleDefinition Style(RentDayStyleKind kind) => Styles.Find(definition => definition.Kind == kind);

		/// <summary>이사할 때마다 다음 집. 다 돌면 처음 집부터</summary>
		public RentDayHouseDefinition House(int house) => Houses[house % Houses.Count];

		/// <summary>한 단계마다 세 배</summary>
		public double LevelFactor(int level) => Math.Pow(Rules.LevelPower, level - 1);
	}

	public sealed class RentDayRules
	{
		public int Columns { get; set; }
		public int Rows { get; set; }
		public int DaysPerRent { get; set; }
		public int WinRent { get; set; }
		public double RentGrowth { get; set; }
		public List<RentDayRoomSize> RoomSizes { get; set; } = new();
		public List<RentDayStartPiece> StartPieces { get; set; } = new();
		public int StartBins { get; set; }
		public int BenchSize { get; set; }
		public int MergeCount { get; set; }
		public double LevelPower { get; set; }

		public double RerollShare { get; set; }
		public int RerollMinimum { get; set; }
		public int RelicEveryRents { get; set; }
		public int RelicChoices { get; set; }
		public int HistoryLimit { get; set; }

		/// <summary>이만큼 버티면 귀한 물건이 나올 확률이 끝까지 오름</summary>
		public int GrowthRent { get; set; }
		public double PreciousChance { get; set; }
		public double PreciousGrowth { get; set; }
		public double RareChance { get; set; }
		public double RareGrowth { get; set; }
		public double BigPreciousChance { get; set; }
		public double BigPreciousGrowth { get; set; }

		public int CellCount => Columns * Rows;
	}

	public sealed class RentDayBattleRules
	{
		public int Nights { get; set; }
		public int StartHealth { get; set; }
		public int NightHeal { get; set; }
		public int StartCoins { get; set; }
		public int NightCoins { get; set; }
		public int RerollCoins { get; set; }
		public List<int> Prices { get; set; } = new();
		public int OtherPrice { get; set; }
		public int GrowthNight { get; set; }
		public int BigOfferEveryNights { get; set; }
		public int RelicEveryNights { get; set; }

		public double FoeHealth { get; set; }
		public double FoeHealthGrowth { get; set; }
		public double FoeAttack { get; set; }
		public double FoeAttackGrowth { get; set; }
		public int FoeCount { get; set; }
		public double FoeCountPerNight { get; set; }
		public int TwoSidesFromNight { get; set; }
		public int BossEveryNights { get; set; }
		public double BossHealth { get; set; }
		public double BossHealthPerNight { get; set; }
		public double BossCallFirst { get; set; }
		public double BossCallInterval { get; set; }
		public int FoeLimit { get; set; }

		public double SpawnDistance { get; set; }
		public double SpawnGap { get; set; }
		public double ContactRange { get; set; }
		public double SlowedSpeed { get; set; }
		public double SlowSeconds { get; set; }
		public double AttackInterval { get; set; }
		public double FirstAttackDelay { get; set; }
		public double HurtPerAttack { get; set; }

		/// <summary>밤이 이보다 길어지면 적이 점점 빨라지고 세짐</summary>
		public double LateSeconds { get; set; }
		public double LateGrowth { get; set; }
		public double LateSpeedLimit { get; set; }
		public double RamTimes { get; set; }
		public double LaneHalfWidth { get; set; }
		public double FirstShotSpread { get; set; }
		public double RetrySeconds { get; set; }

		public double PieceHealth { get; set; }
		public double PieceHealthPerNight { get; set; }
		public double PieceHealthPerValue { get; set; }
	}

	public sealed class RentDayRoomSize
	{
		public int Columns { get; set; }
		public int Rows { get; set; }
	}

	public sealed class RentDayStartPiece
	{
		public RentDayItemKind Kind { get; set; }
		public int Place { get; set; }
	}

	public sealed class RentDayModeDefinition
	{
		public RentDayMode Kind { get; set; }
		public string Name { get; set; }
		public string Text { get; set; }
		public int RentsPerHouse { get; set; }
		public List<double> Rents { get; set; } = new();
		public bool HasExtraItems { get; set; }
		public bool HasWeeks { get; set; }

		/// <summary>참이면 보관함에서 직접 놓고, 거짓이면 날마다 아무 데나 떨어짐</summary>
		public bool PlacesByHand { get; set; }
		public int OfferCount { get; set; }
	}

	public sealed class RentDayItemDefinition
	{
		public RentDayItemKind Kind { get; set; }

		/// <summary>모델과 아이콘을 찾는 이름</summary>
		public string Art { get; set; }
		public string Name { get; set; }
		public string Text { get; set; }
		public RentDayGrade Grade { get; set; }
		public bool IsRelic { get; set; }
		public bool IsExtra { get; set; }
		public double Base { get; set; }
		public RentDayStyleKind Style { get; set; }

		/// <summary>그날 더해 주는 값</summary>
		public double Give { get; set; }

		/// <summary>먹이거나 돌봐서 계속 남는 값</summary>
		public double Grow { get; set; }

		/// <summary>날마다 스스로 자라는 값</summary>
		public double Daily { get; set; }
		public double Times { get; set; }
		public int Every { get; set; }
		public double Chance { get; set; }

		/// <summary>네잎클로버가 있을 때의 꽝 확률</summary>
		public double LuckyChance { get; set; }
		public double JackpotTimes { get; set; }
		public double JackpotChance { get; set; }
	}

	public sealed class RentDayWeekDefinition
	{
		public RentDayWeekKind Kind { get; set; }
		public string Name { get; set; }
		public string Text { get; set; }
		public double Times { get; set; }
	}

	public sealed class RentDayFoeDefinition
	{
		public RentDayFoeKind Kind { get; set; }
		public string Art { get; set; }
		public string Name { get; set; }
		public string Text { get; set; }
		public double Health { get; set; }
		public double Speed { get; set; }
		public double Attack { get; set; }
		public bool IsFlying { get; set; }
		public bool IsBoss { get; set; }
		public int FromNight { get; set; }
	}

	public sealed class RentDayStyleDefinition
	{
		public RentDayStyleKind Kind { get; set; }
		public string Name { get; set; }
		public string Short { get; set; }
		public string Text { get; set; }
		public double Interval { get; set; }
		public double Power { get; set; }
		public double Reach { get; set; }
		public double Area { get; set; }
	}

	public sealed class RentDayHouseDefinition
	{
		public string Name { get; set; }
		public string Text { get; set; }
	}
}
