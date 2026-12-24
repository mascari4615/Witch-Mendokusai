using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>가진 물건 하나. Place 는 방 안 칸, 보관함이면 -1</summary>
	public sealed class RentDayPiece
	{
		public const int NO_PLACE = -1;

		public RentDayItemKind Kind { get; set; }
		public int Level { get; set; } = 1;
		public double Grown { get; set; }
		public int Days { get; set; }
		public int Place { get; set; } = NO_PLACE;

		public bool IsPlaced => Place >= 0;
	}

	public sealed class RentDayWaveFoe
	{
		public RentDayFoeKind Kind { get; set; }
		public bool IsFromRight { get; set; }
		public double Lane { get; set; }
		public int Order { get; set; }
	}

	/// <summary>누가 얼마 벌었나. Self 는 제 값, Other 는 남에게 보탠 값</summary>
	public sealed class RentDayTally
	{
		public double Self { get; set; }
		public double Other { get; set; }
		public int Count { get; set; }

		public double Total => Self + Other;
	}

	/// <summary>기록 한 줄. 누가 누구에게 무엇을</summary>
	public sealed class RentDayNote
	{
		public RentDayEventKind Kind { get; set; }
		public RentDayItemKind Source { get; set; }
		public List<RentDayItemKind> Targets { get; set; } = new();
		public double Amount { get; set; }
		public RentDayItemKind Made { get; set; }

		/// <summary>받은 것이 하나일 때 받은 뒤의 값</summary>
		public double? After { get; set; }
	}

	public sealed class RentDayRecordRow
	{
		public RentDayItemKind Kind { get; set; }
		public int Level { get; set; }
		public double Value { get; set; }
		public double Own { get; set; }
		public List<RentDayLogEntry> Log { get; set; } = new();
	}

	public sealed class RentDayRecord
	{
		public int Rent { get; set; }
		public int Day { get; set; }
		public double Sum { get; set; }
		public Dictionary<RentDayItemKind, RentDayTally> Tally { get; set; } = new();
		public List<RentDayNote> Notes { get; set; } = new();
		public List<RentDayRecordRow> Rows { get; set; } = new();
	}

	/// <summary>한 판의 상태 전부. 그대로 저장됨</summary>
	public sealed class RentDayRun
	{
		public RentDayMode Mode { get; set; }
		public List<RentDayPiece> Pieces { get; set; } = new();
		public double Cash { get; set; }
		public int Day { get; set; }

		/// <summary>낸 월세 수. 전투에서는 버틴 밤 수</summary>
		public int Rent { get; set; }
		public int Bins { get; set; }
		public double BestSum { get; set; }
		public double TotalSum { get; set; }
		public double Health { get; set; }
		public RentDayWeekKind Week { get; set; }
		public List<RentDayItemKind> Relics { get; set; } = new();
		public List<RentDayItemKind> RelicChoices { get; set; } = new();

		/// <summary>상점 칸. 산 칸은 None</summary>
		public List<RentDayItemKind> Offers { get; set; } = new();
		public bool IsBigOffer { get; set; }
		public int Rerolls { get; set; }
		public List<RentDayWaveFoe> Wave { get; set; } = new();
		public Dictionary<RentDayItemKind, RentDayTally> Ledger { get; set; } = new();
		public List<RentDayRecord> History { get; set; } = new();
		public bool IsLost { get; set; }

		public bool HasRelic(RentDayItemKind kind) => Relics.Contains(kind);
		public IEnumerable<RentDayPiece> Bench => Pieces.Where(piece => piece.IsPlaced == false);
		public RentDayPiece Me => Pieces.Find(piece => piece.Kind == RentDayItemKind.Me);
	}

	/// <summary>방의 칸 셈. 칸 번호는 뒤쪽 왼쪽부터 가로로</summary>
	public sealed class RentDayRoom
	{
		private readonly RentDayContent content;
		private readonly RentDayRun run;

		public RentDayRoom(RentDayContent content, RentDayRun run)
		{
			this.content = content;
			this.run = run;
		}

		private RentDayModeDefinition Mode => content.Mode(run.Mode);

		public int House => run.Rent / Mode.RentsPerHouse;

		public RentDayRoomSize Size => Mode.PlacesByHand
			? content.Rules.RoomSizes[Math.Min(content.Rules.RoomSizes.Count - 1, House)]
			: new RentDayRoomSize { Columns = content.Rules.Columns, Rows = content.Rules.Rows };

		public int ColumnOf(int cell) => cell % content.Rules.Columns;
		public int RowOf(int cell) => cell / content.Rules.Columns;

		public bool IsOpen(int cell)
		{
			RentDayRoomSize size = Size;
			return cell >= 0 && cell < content.Rules.CellCount && ColumnOf(cell) < size.Columns && RowOf(cell) < size.Rows;
		}

		public List<int> OpenCells() => Enumerable.Range(0, content.Rules.CellCount).Where(IsOpen).ToList();

		/// <summary>대각선까지 여덟 칸</summary>
		public bool IsNear(int first, int second) =>
			first != second && Math.Abs(ColumnOf(first) - ColumnOf(second)) < 2 && Math.Abs(RowOf(first) - RowOf(second)) < 2;

		/// <summary>유물까지 친 옆</summary>
		public bool IsBeside(int first, RentDayItemKind firstKind, int second, RentDayItemKind secondKind)
		{
			if (first == second)
				return false;
			if (IsNear(first, second))
				return true;
			if (run.HasRelic(RentDayItemKind.PowerStrip) && IsAi(firstKind) && IsAi(secondKind))
				return true;
			return run.HasRelic(RentDayItemKind.RevolvingDoor)
				&& Math.Abs(ColumnOf(first) - ColumnOf(second)) == Size.Columns - 1
				&& Math.Abs(RowOf(first) - RowOf(second)) < 2;
		}

		public bool IsCorner(int cell)
		{
			RentDayRoomSize size = Size;
			int column = ColumnOf(cell);
			int row = RowOf(cell);
			return (column == 0 || column == size.Columns - 1) && (row == 0 || row == size.Rows - 1);
		}

		public static bool IsAi(RentDayItemKind kind) => kind == RentDayItemKind.Ai || kind == RentDayItemKind.Contractor;
	}
}
