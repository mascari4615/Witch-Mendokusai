using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>저장하는 판 전부. 규칙은 없고 값만. 목록은 읽을 때 덧붙지 않게 빈 채로 시작</summary>
	public sealed class NoWorkState
	{
		public int Version { get; set; } = 1;
		public NoWorkPhase Phase { get; set; }

		/// <summary>출근 안 해도 되는 날. 이 놀이의 돈</summary>
		public double Days { get; set; }
		public double Time { get; set; }
		/// <summary>지나온 집 수. 여섯마다 다음 생</summary>
		public int House { get; set; }

		/// <summary>이 집에서 판 게임</summary>
		public int Made { get; set; }
		public int Sold { get; set; }
		public double Best { get; set; }
		public int Taps { get; set; }
		public int WorkDays { get; set; }
		public int BustCount { get; set; }

		public Dictionary<NoWorkUpgradeKind, int> Upgrades { get; set; } = new();
		public Dictionary<NoWorkPerkKind, int> Perks { get; set; } = new();
		public List<NoWorkJob> Jobs { get; set; } = new();
		/// <summary>고르는 중인 능력. ChoosingPerk 일 때만</summary>
		public List<NoWorkPerkKind> Offers { get; set; } = new();

		public int Combo { get; set; }
		/// <summary>0 아래로 내려가면 콤보가 끊긴 상태</summary>
		public double ComboLeft { get; set; }
		/// <summary>폭주까지 모은 누름</summary>
		public double Heat { get; set; }
		public double FeverLeft { get; set; }
		/// <summary>초폭주까지 모은 누름</summary>
		public int SuperHeat { get; set; }
		public double SuperLeft { get; set; }
		public double AutoTapCharge { get; set; }

		public double NextParcelIn { get; set; }
		/// <summary>방에 와 있는 택배. 없으면 null</summary>
		public NoWorkParcel Parcel { get; set; }
		/// <summary>돌리는 중인 룰렛. 없으면 null</summary>
		public NoWorkRoulette Roulette { get; set; }

		public int LevelOf(NoWorkUpgradeKind kind) => Upgrades.TryGetValue(kind, out int level) ? level : 0;
		public int LevelOf(NoWorkPerkKind kind) => Perks.TryGetValue(kind, out int level) ? level : 0;

		public static NoWorkState CreateNew(NoWorkContent content) => new()
		{
			Days = content.Rules.StartDays,
			NextParcelIn = content.Rules.Parcel.FirstSeconds,
		};
	}

	/// <summary>AI 하나가 붙잡은 게임</summary>
	public sealed class NoWorkJob
	{
		public NoWorkJobPhase Phase { get; set; }
		/// <summary>지금 Phase 에서 흐른 시간. 누르면 더 빨리 감</summary>
		public double Time { get; set; }
		public double Length { get; set; }

		/// <summary>편수를 뺀 이름</summary>
		public string Name { get; set; } = "";
		public int Edition { get; set; } = 1;
		public string Title => Edition > 1 ? Name + " " + Edition : Name;
		public string Line { get; set; } = "";

		public double BaseDays { get; set; }
		public double Multiplier { get; set; } = 1;
		public int Retries { get; set; }
		public double Polish { get; set; }
		public double Gain { get; set; }
		public NoWorkCatVisit Cat { get; set; }
		public bool HasSequel { get; set; }
		public bool IsBig { get; set; }
	}

	public sealed class NoWorkParcel
	{
		public double Age { get; set; }
		/// <summary>떨어진 자리 (원본 방 좌표)</summary>
		public NoWorkSpot Spot { get; set; }
	}

	public sealed class NoWorkRoulette
	{
		public NoWorkRoulettePhase Phase { get; set; }
		public double Pot { get; set; }
		public int Spins { get; set; }
		public double Time { get; set; }
		public double IdleTime { get; set; }
		/// <summary>이번에 나올 배수. 0 은 꽝. 도는 동안 이미 정해져 있음</summary>
		public int Result { get; set; }
	}
}
