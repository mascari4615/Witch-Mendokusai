using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>
	/// 하루 정산. 방에 놓인 것들이 서로 먹고, 키우고, 더하고, 곱함.
	/// 순서가 곧 규칙이라 단계를 바꾸면 같은 방에서 다른 값이 나옴
	/// </summary>
	public sealed partial class RentDaySettler
	{
		private readonly RentDayContent content;
		private readonly RentDayRun run;
		private readonly RentDayRoom room;
		private readonly RentDayRandom random;
		private readonly RentDayShop shop;
		private readonly List<RentDayCell> cells;
		private readonly RentDaySettlement settlement = new();

		private RentDaySettler(RentDayContent content, RentDayRun run, RentDayRandom random, List<RentDayCell> cells)
		{
			this.content = content;
			this.run = run;
			this.random = random;
			this.cells = cells;
			room = new RentDayRoom(content, run);
			shop = new RentDayShop(content, run, random);
		}

		public static RentDaySettlement Settle(RentDayContent content, RentDayRun run, RentDayRandom random, List<RentDayCell> cells)
		{
			RentDaySettler settler = new(content, run, random, cells);
			settler.Run();
			return settler.settlement;
		}

		private void Run()
		{
			settlement.Cells = cells;
			settlement.StartValues = cells.Select(cell => cell.Value).ToList();
			foreach (RentDayCell cell in Live())
				cell.Piece.Days++;

			Eat();
			GrowUp();
			AddUp();
			MultiplyUp();
			ApplyRules();
			MakeThings();

			settlement.Sum = Math.Max(0, Live().Sum(cell => cell.Value));
		}

		private List<RentDayCell> Live() => cells.FindAll(cell => cell.IsGone == false);
		private List<RentDayCell> Live(Func<RentDayCell, bool> filter) => Live().Where(filter).OrderBy(cell => cell.Index).ToList();
		private List<RentDayCell> Live(RentDayItemKind kind) => Live(cell => cell.Kind == kind);

		private bool AreBeside(RentDayCell first, RentDayCell second) => first != second && room.IsBeside(first.Index, first.Kind, second.Index, second.Kind);
		private List<RentDayCell> Beside(RentDayCell cell) => Live().FindAll(other => AreBeside(cell, other));
		private List<RentDayCell> Beside(RentDayCell cell, params RentDayItemKind[] kinds) => Beside(cell).FindAll(other => kinds.Contains(other.Kind));
		private List<RentDayCell> AiBeside(RentDayCell cell) => Beside(cell).FindAll(IsAi);

		private static bool IsAi(RentDayCell cell) => RentDayRoom.IsAi(cell.Kind);
		private bool IsSameRow(RentDayCell first, RentDayCell second) => room.RowOf(first.Index) == room.RowOf(second.Index);
		private bool IsSameColumn(RentDayCell first, RentDayCell second) => room.ColumnOf(first.Index) == room.ColumnOf(second.Index);

		private void Remove(RentDayCell cell)
		{
			cell.IsGone = true;
			run.Pieces.Remove(cell.Piece);
		}

		private RentDayPiece Create(RentDayItemKind kind, int place, int level = 1)
		{
			RentDayPiece piece = new() { Kind = kind, Level = level, Place = place };
			run.Pieces.Add(piece);
			settlement.Born.Add(piece);
			return piece;
		}

		private RentDayEvent Report(RentDayEventKind kind, RentDayCell source, List<RentDayCell> targets, double amount, bool isTimes = false)
		{
			RentDayEvent report = new()
			{
				Kind = kind,
				Source = source,
				Targets = targets,
				Amount = amount,
				IsTimes = isTimes,
				Values = targets.Select(cell => cell.Value).ToList(),
			};
			settlement.Events.Add(report);
			return report;
		}

		private static List<RentDayCell> Only(RentDayCell cell) => new() { cell };
	}
}
