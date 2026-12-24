namespace WitchMendokusai
{
	/// <summary>판이 지금 기다리는 것. Playing 이 아니면 시간과 조작이 모두 멈춤</summary>
	public enum NoWorkPhase
	{
		Playing = 0,
		/// <summary>이사 갈 때 가져갈 능력 고르기</summary>
		ChoosingPerk = 1,
		/// <summary>날이 떨어져 하루 출근하고 온 뒤</summary>
		Alarm = 2,
	}

	public enum NoWorkUpgradeKind
	{
		Keyboard = 0,
		WristSnap = 1,
		EnergyDrink = 2,
		Cat = 3,
		Maker = 4,
		GraphicsCard = 5,
		Promoter = 6,
		RobotCleaner = 7,
		ServerRoom = 8,
		GoldenToilet = 9,
		Satellite = 10,
		FishTank = 11,
	}

	public enum NoWorkPerkKind
	{
		BothHands = 0,
		StandIn = 1,
		RunawayTrain = 2,
		WarmHands = 3,
		ComboInterest = 4,
		ChainRelease = 5,
		Insurance = 6,
		Gambler = 7,
		SavingHabit = 8,
		GoldenWrist = 9,
		RegularDiscount = 10,
		SellTwice = 11,
		ParcelAddict = 12,
	}

	public enum NoWorkJobPhase
	{
		Working = 0,
		/// <summary>다 만들어 출시와 고치기를 기다림. 누르면 다듬어짐</summary>
		Ready = 1,
		Retrying = 2,
		Lost = 3,
		Sold = 4,
	}

	public enum NoWorkCatVisit
	{
		NotYet = 0,
		PassedBy = 1,
		Stepped = 2,
	}

	public enum NoWorkRoulettePhase
	{
		Waiting = 0,
		Spinning = 1,
		Bust = 2,
	}

	/// <summary>화면과 소리가 따라야 할 순간. 붙는 값은 <see cref="NoWorkNotice"/></summary>
	public enum NoWorkNoticeKind
	{
		/// <summary>Amount 번 시간, IsBig 한 방</summary>
		Tapped = 0,
		/// <summary>대타 AI 나 로봇청소기의 누르기. Amount 번 시간</summary>
		AutoTapped = 1,
		FeverStarted = 2,
		SuperFeverStarted = 3,

		/// <summary>Slot 의 게임 완성</summary>
		JobReady = 10,
		/// <summary>Slot, Amount 번 날, IsBig 대박</summary>
		JobSold = 11,
		JobRetrying = 12,
		/// <summary>Slot, Amount 붙은 배수, IsBig 열 배</summary>
		JobImproved = 13,
		/// <summary>Slot, Amount 보험으로 받은 날</summary>
		JobLost = 14,
		/// <summary>Slot, Amount 붙은 배수</summary>
		CatStepped = 15,

		ParcelArrived = 20,
		/// <summary>Amount 번 날</summary>
		ParcelDays = 21,
		ParcelDrink = 22,
		ParcelGames = 23,
		ParcelEmpty = 24,

		/// <summary>택배에서 룰렛 나옴. Amount 판돈</summary>
		RouletteOpened = 30,
		RouletteSpinning = 31,
		/// <summary>Amount 붙은 배수, IsBig 두 배보다 큼</summary>
		RouletteHit = 32,
		RouletteBust = 33,
		/// <summary>Amount 챙긴 날, IsBig 여러 번 돌린 뒤</summary>
		RouletteTaken = 34,

		/// <summary>Upgrade, Amount 산 뒤의 개수</summary>
		Bought = 40,
		PerksOffered = 41,
		/// <summary>Amount 새 집 번호</summary>
		Moved = 42,
		AlarmRang = 43,
		AlarmStopped = 44,
	}
}
