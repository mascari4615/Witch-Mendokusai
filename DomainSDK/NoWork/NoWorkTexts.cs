using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>AI 가 게임에 붙이는 한 줄</summary>
	public sealed class NoWorkLines
	{
		public List<string> Bad { get; set; } = new();
		public List<string> Fine { get; set; } = new();
		public List<string> Hit { get; set; } = new();
		public List<string> Lost { get; set; } = new();
		public List<string> Improved { get; set; } = new();
		public string Jackpot { get; set; } = "";
		public string Retrying { get; set; } = "";
		public string Insured { get; set; } = "";
		public string CatStepped { get; set; } = "";
		public string Ready { get; set; } = "";
		public string Sequel { get; set; } = "";
		public string SequelEarly { get; set; } = "";
		public string SequelLate { get; set; } = "";
	}

	/// <summary>화면의 붙박이 글과 틀. 값을 끼운 완성 글은 <see cref="NoWorkCaptions"/></summary>
	public sealed class NoWorkTexts
	{
		public string Title { get; set; } = "";
		public string RoomLabel { get; set; } = "";
		public string HomeTitle { get; set; } = "";
		public string LaterLifeTitle { get; set; } = "";
		public string Goal { get; set; } = "";
		public string GoalUnlock { get; set; } = "";
		public string MoveButton { get; set; } = "";
		public string SoundOn { get; set; } = "";
		public string SoundOff { get; set; } = "";
		public string TapButton { get; set; } = "";
		public string PerTap { get; set; } = "";
		public string Gain { get; set; } = "";
		public string KeepTapping { get; set; } = "";
		public string Fever { get; set; } = "";
		public string SuperFever { get; set; } = "";
		public string SuperFeverToast { get; set; } = "";
		public string MakerLabel { get; set; } = "";
		public string ReleaseButton { get; set; } = "";
		public string ReleaseEstimate { get; set; } = "";
		public string RetryButton { get; set; } = "";
		public string RetryRisk { get; set; } = "";
		public string Lost { get; set; } = "";
		public string Multiplier { get; set; } = "";
		public string ShopLabel { get; set; } = "";
		public string ShopLocked { get; set; } = "";
		public string ShopSoldOut { get; set; } = "";
		public string ShopCount { get; set; } = "";
		public string ShopLockedName { get; set; } = "";
		public string ShopLockedLabel { get; set; } = "";
		public string ShopOpensIn { get; set; } = "";
		public string ShopOpensInTip { get; set; } = "";
		public string ShopTooExpensive { get; set; } = "";
		public string RouletteUnknown { get; set; } = "";
		public string RouletteBust { get; set; } = "";
		public string RouletteRisk { get; set; } = "";
		public string RouletteSpin { get; set; } = "";
		public string RouletteTake { get; set; } = "";
		public string ParcelDays { get; set; } = "";
		public string ParcelDrink { get; set; } = "";
		public string ParcelGames { get; set; } = "";
		public string ParcelEmpty { get; set; } = "";
		public string ParcelEmptyWithCat { get; set; } = "";
		public string AlarmTitle { get; set; } = "";
		public string AlarmBody { get; set; } = "";
		public string AlarmButton { get; set; } = "";
		public string MoveTitleFirst { get; set; } = "";
		public string MoveTitle { get; set; } = "";
		public string MoveTitleNextLife { get; set; } = "";
		public string MoveBodyFirst { get; set; } = "";
		public string MoveBodyLine { get; set; } = "";
		public string MoveBodyNextLife { get; set; } = "";
		public string MoveBodyUnlock { get; set; } = "";
		public string MoveBodyEnd { get; set; } = "";
		public string PerkOwned { get; set; } = "";
	}

	public sealed class NoWorkFormatTexts
	{
		public double DaysPerYear { get; set; }
		/// <summary>이 햇수부터 남은 날을 안 적음</summary>
		public double WholeYears { get; set; }
		/// <summary>큰 단위에서 소수 한 자리를 적는 한계</summary>
		public double ShortNumberBelow { get; set; }
		public double ShortHoursBelow { get; set; }
		public string Hours { get; set; } = "";
		public string Days { get; set; } = "";
		public string Years { get; set; } = "";
		public string YearsAndDays { get; set; } = "";
		public string LargeYears { get; set; } = "";
		/// <summary>큰 것부터</summary>
		public List<NoWorkNumberUnit> Units { get; set; } = new();
	}

	public sealed class NoWorkNumberUnit
	{
		public double Years { get; set; }
		public string Name { get; set; } = "";
	}

	/// <summary>방 물건과 말풍선. 규칙과 무관하고 화면이 골라 씀</summary>
	public sealed class NoWorkRoomTexts
	{
		public List<string> BigShouts { get; set; } = new();
		public List<string> LostShouts { get; set; } = new();
		public List<string> CatStepShouts { get; set; } = new();
		public List<NoWorkRoomThing> Things { get; set; } = new();
		public List<NoWorkRoomPose> Poses { get; set; } = new();

		public NoWorkRoomThing Thing(string id) => Things.Find(thing => thing.Id == id);
		public NoWorkRoomPose Pose(string id) => Poses.Find(pose => pose.Id == id);
	}

	/// <summary>방 물건 하나. 되돌릴 수 없는 물건은 Undo 쪽이 빔</summary>
	public sealed class NoWorkRoomThing
	{
		public string Id { get; set; } = "";
		public string UseLabel { get; set; } = "";
		public string UndoLabel { get; set; } = "";
		public List<string> UseLines { get; set; } = new();
		public List<string> UndoLines { get; set; } = new();
	}

	public sealed class NoWorkRoomPose
	{
		public string Id { get; set; } = "";
		public string Name { get; set; } = "";
		public List<string> Lines { get; set; } = new();
	}
}
