namespace WitchMendokusai
{
	/// <summary>놀이 넷. 값은 저장에 남으므로 새 놀이는 끝에 더함</summary>
	public enum RentDayMode
	{
		Fight = 0,
		Plus = 1,
		Room = 2,
		Rain = 3,
	}

	/// <summary>물건과 유물. 유물은 100 부터</summary>
	public enum RentDayItemKind
	{
		None = 0,
		Me = 1,
		Ai = 2,
		Contractor = 3,
		Keyboard = 4,
		EnergyDrink = 5,
		Ramen = 6,
		Plant = 7,
		Lamp = 8,
		Cat = 9,
		FishTank = 10,
		Parcel = 11,
		Quilt = 12,
		Fridge = 13,
		Chicken = 14,
		GraphicsCard = 15,
		RobotCleaner = 16,
		GoldenHand = 17,
		GameConsole = 18,
		Megaphone = 19,
		ServerRack = 20,
		GoldenToilet = 21,
		CatTower = 22,
		Roulette = 23,
		Satellite = 24,
		Mirror = 25,
		Figure = 26,
		Poster = 27,
		DisplayCase = 28,
		LimitedEdition = 29,
		PiggyBank = 30,
		Hammer = 31,
		WateringCan = 32,
		Beehive = 33,
		TunaCan = 34,
		Yarn = 35,
		CoolingFan = 36,
		BigMonitor = 37,
		Dice = 38,
		Guitar = 39,
		Speaker = 40,
		Piano = 41,
		Stock = 42,
		Telescope = 43,
		Rug = 44,
		Bookshelf = 45,
		Kotatsu = 46,
		ThisWeek = 47,
		EmptyCan = 48,
		Bug = 49,
		PowerStrip = 100,
		RevolvingDoor = 101,
		PhotoFrame = 102,
		TwinDolls = 103,
		LoyaltyCard = 104,
		Clover = 105,
		Skylight = 106,
		CornerLight = 107,
		ButlerContract = 108,
		DeliveryMagnet = 109,
		BigBasket = 110,
		Chisel = 111,
		GrowthPlate = 112,
	}

	/// <summary>나올 확률과 값을 가르는 등급</summary>
	public enum RentDayGrade
	{
		Common = 0,
		Rare = 1,
		Precious = 2,
		Special = 9,
	}

	/// <summary>주마다 바뀌는 규칙</summary>
	public enum RentDayWeekKind
	{
		None = 0,
		Corner = 1,
		Sun = 2,
		Solo = 3,
		Plain = 4,
		Alone = 5,
		Power = 6,
		Tired = 7,
		Vet = 8,
		Thief = 9,
		Front = 10,
	}

	/// <summary>밤에 오는 적</summary>
	public enum RentDayFoeKind
	{
		Tie = 0,
		Alarm = 1,
		Mail = 2,
		Paper = 3,
		Train = 4,
		Monday = 5,
	}

	/// <summary>물건이 때리는 방식</summary>
	public enum RentDayStyleKind
	{
		Beam = 0,
		Pounce = 1,
		Blast = 2,
		Chill = 3,
		Toss = 4,
	}

	/// <summary>정산 중에 차례로 보여 줄 일</summary>
	public enum RentDayEventKind
	{
		Eat = 0,
		Drink = 1,
		Grow = 2,
		Add = 3,
		Multiply = 4,
		Jackpot = 5,
		Bust = 6,
		Give = 7,
		Open = 8,
	}

	/// <summary>밤에 일어난 일</summary>
	public enum RentDayBattleEventKind
	{
		Shot = 0,
		Call = 1,
		FoeDown = 2,
		PieceHit = 3,
		PieceDown = 4,
		MeHit = 5,
	}

	/// <summary>지금 할 수 있는 일을 가르는 상태</summary>
	public enum RentDayPhase
	{
		Choose = 0,
		Day = 1,
		Night = 2,
		Lost = 3,
	}

	/// <summary>조작의 결과. 안 되면 그 까닭</summary>
	public enum RentDayActionResult
	{
		Done = 0,
		NotNow = 1,
		NoMoney = 2,
		BenchFull = 3,
		CellTaken = 4,
	}
}
