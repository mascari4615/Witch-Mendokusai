using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>값이 왜 늘었나 한 줄. IsOwn 은 제 힘으로 오른 몫</summary>
	public sealed class RentDayLogEntry
	{
		public RentDayItemKind Source { get; set; }
		public bool IsTimes { get; set; }
		public double Amount { get; set; }
		public bool IsOwn { get; set; }
	}

	public readonly struct RentDayCredit
	{
		public readonly RentDayItemKind Kind;
		public readonly double Amount;
		public readonly bool IsOwn;

		public RentDayCredit(RentDayItemKind kind, double amount, bool isOwn)
		{
			Kind = kind;
			Amount = amount;
			IsOwn = isOwn;
		}
	}

	/// <summary>그날 방에 놓인 물건 하나와 그날의 값</summary>
	public sealed class RentDayCell
	{
		private const double SAME = 1e-9;

		private readonly RentDayContent content;

		public RentDayPiece Piece { get; }
		public int Index { get; }
		public double Added { get; set; }
		public double Times { get; private set; } = 1;
		public bool IsGone { get; set; }
		public List<RentDayLogEntry> Log { get; } = new();

		public RentDayCell(RentDayContent content, RentDayPiece piece, int index)
		{
			this.content = content;
			Piece = piece;
			Index = index;
		}

		public RentDayItemKind Kind => Piece.Kind;
		public RentDayItemDefinition Definition => content.Item(Piece.Kind);
		public double Factor => content.LevelFactor(Piece.Level);
		public int ExtraLevels => Piece.Level - 1;

		private double Sum => (Definition.Base * Factor) + Piece.Grown + Added;

		public double Value => IsGone ? Added : Round(Sum * Times);

		/// <summary>남이 더해 준 몫을 뺀 제 바탕값</summary>
		public double OwnValue => Sum - Log.Where(entry => entry.IsTimes == false).Sum(entry => entry.Amount);

		public static double Round(double value) => Math.Floor(value + 0.5);

		public void NoteAdded(RentDayItemKind source, double amount, bool isOwn = false) =>
			Log.Add(new RentDayLogEntry { Source = source, Amount = amount, IsOwn = isOwn });

		/// <summary>같은 물건의 배수끼리는 더하고 (3배 둘이면 6배), 다른 물건끼리는 곱함. 돌려주는 값은 그 물건의 지금 배수</summary>
		public double Multiply(RentDayItemKind source, double times)
		{
			RentDayLogEntry same = times == 0 ? null : Log.Find(entry => entry.IsTimes && entry.Source == source && entry.Amount > 0);
			if (same == null)
			{
				Times *= times;
				Log.Add(new RentDayLogEntry { Source = source, IsTimes = true, Amount = times });
				return times;
			}
			double before = same.Amount;
			same.Amount = before + times;
			Times = Times * (before + times) / before;
			return before + times;
		}

		/// <summary>누구 덕에 벌었나. 더한 것은 그대로, 곱한 것은 불어난 몫을 배수 크기대로 나눔. 합은 그날 값과 같음</summary>
		public List<RentDayCredit> Credits()
		{
			double sum = Sum;
			double own = sum;
			List<RentDayCredit> credits = new();
			foreach (RentDayLogEntry entry in Log)
			{
				if (entry.IsTimes || entry.IsOwn)
					continue;
				own -= entry.Amount;
				credits.Add(new RentDayCredit(entry.Source, entry.Amount, false));
			}
			credits.Add(new RentDayCredit(Kind, own, true));

			List<RentDayLogEntry> raised = Log.FindAll(entry => entry.IsTimes && entry.Amount > 0);
			List<RentDayLogEntry> emptied = Log.FindAll(entry => entry.IsTimes && entry.Amount == 0);
			double product = 1;
			foreach (RentDayLogEntry entry in raised)
				product *= entry.Amount;
			if (Math.Abs(product - 1) > SAME)
			{
				foreach (RentDayLogEntry entry in raised)
					credits.Add(new RentDayCredit(entry.Source, ((sum * product) - sum) * Math.Log(entry.Amount) / Math.Log(product), false));
			}
			foreach (RentDayLogEntry entry in emptied)
				credits.Add(new RentDayCredit(entry.Source, -sum * product / emptied.Count, false));
			return credits;
		}

		public static Dictionary<RentDayItemKind, RentDayTally> Tally(IEnumerable<RentDayCell> cells)
		{
			Dictionary<RentDayItemKind, RentDayTally> tallies = new();
			foreach (RentDayCell cell in cells)
			{
				TallyOf(tallies, cell.Kind).Count++;
				if (cell.IsGone)
					continue;
				foreach (RentDayCredit credit in cell.Credits())
					Credit(tallies, credit.Kind, credit.Amount, credit.IsOwn);
			}
			return tallies;
		}

		public static void Credit(Dictionary<RentDayItemKind, RentDayTally> tallies, RentDayItemKind kind, double amount, bool isOwn)
		{
			RentDayTally tally = TallyOf(tallies, kind);
			if (isOwn)
				tally.Self += amount;
			else
				tally.Other += amount;
		}

		public static void Merge(Dictionary<RentDayItemKind, RentDayTally> into, Dictionary<RentDayItemKind, RentDayTally> from)
		{
			foreach (KeyValuePair<RentDayItemKind, RentDayTally> pair in from)
			{
				RentDayTally tally = TallyOf(into, pair.Key);
				tally.Self += pair.Value.Self;
				tally.Other += pair.Value.Other;
				tally.Count += pair.Value.Count;
			}
		}

		private static RentDayTally TallyOf(Dictionary<RentDayItemKind, RentDayTally> tallies, RentDayItemKind kind)
		{
			if (tallies.TryGetValue(kind, out RentDayTally tally) == false)
			{
				tally = new RentDayTally();
				tallies.Add(kind, tally);
			}
			return tally;
		}
	}

	/// <summary>화면이 차례로 보여 줄 일 하나</summary>
	public sealed class RentDayEvent
	{
		public RentDayEventKind Kind { get; set; }
		public RentDayCell Source { get; set; }
		public List<RentDayCell> Targets { get; set; } = new();

		/// <summary>더한 값이나 배수. 꽝은 0</summary>
		public double Amount { get; set; }
		public bool IsTimes { get; set; }

		/// <summary>새로 나온 물건 (열기, 주기)</summary>
		public RentDayItemKind Made { get; set; }

		/// <summary>유물이나 이번 주 규칙이 한 일이면 그 이름. 아니면 None</summary>
		public RentDayItemKind By { get; set; }

		/// <summary>받은 뒤의 값, Targets 와 같은 순서</summary>
		public List<double> Values { get; set; } = new();

		public RentDayNote ToNote()
		{
			bool isMade = Kind == RentDayEventKind.Give || Kind == RentDayEventKind.Open;
			bool isRule = By != RentDayItemKind.None;
			return new RentDayNote
			{
				Kind = Kind,
				Source = isRule ? By : Source.Kind,
				Targets = isMade ? new List<RentDayItemKind>() : Targets.Where(cell => isRule || cell != Source).Select(cell => cell.Kind).ToList(),
				Amount = Amount,
				Made = Made,
				After = isRule == false && Kind != RentDayEventKind.Give && Targets.Count == 1 ? Values[0] : (double?)null,
			};
		}
	}

	public sealed class RentDaySettlement
	{
		public List<RentDayCell> Cells { get; set; } = new();
		public List<RentDayEvent> Events { get; } = new();
		public List<RentDayPiece> Born { get; } = new();

		/// <summary>효과가 붙기 전의 값, Cells 와 같은 순서</summary>
		public List<double> StartValues { get; set; } = new();
		public double Sum { get; set; }
	}
}
