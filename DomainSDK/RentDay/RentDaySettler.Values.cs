using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>오늘 값만 바꾸는 효과. 더하기를 다 끝낸 뒤 곱하기</summary>
	public sealed partial class RentDaySettler
	{
		private void AddUp()
		{
			AddToSelf(RentDayItemKind.Ai, cell => AiBeside(cell).Count);
			AddToOthers(RentDayItemKind.Keyboard, AiBeside);
			AddToOthers(RentDayItemKind.GoldenHand, Beside);
			AddToOthers(RentDayItemKind.Megaphone, cell => Live().FindAll(other => other != cell && IsSameRow(other, cell)));

			foreach (RentDayCell console in Live(RentDayItemKind.GameConsole))
			{
				List<RentDayCell> players = Beside(console, RentDayItemKind.Me);
				if (players.Count == 0)
					continue;
				double given = console.Definition.Give * console.Factor;
				console.Added += given;
				console.NoteAdded(RentDayItemKind.Me, given, true);
				foreach (RentDayCell player in players)
				{
					player.Added += given;
					player.NoteAdded(console.Kind, given);
				}
				players.Insert(0, console);
				Report(RentDayEventKind.Add, console, players, given);
			}

			AddToSelf(RentDayItemKind.ServerRack, cell => Live().Count(IsAi), RentDayItemKind.Ai);
			AddToOthers(RentDayItemKind.CoolingFan, cell => Beside(cell, RentDayItemKind.GraphicsCard, RentDayItemKind.ServerRack, RentDayItemKind.Contractor));
			AddToOthers(RentDayItemKind.Guitar, cell => Live().FindAll(other => other != cell && IsSameColumn(other, cell)));
			AddToOthers(RentDayItemKind.Piano, cell => Live().FindAll(other => other != cell && (IsSameColumn(other, cell) || IsSameRow(other, cell))));

			AddToSelf(RentDayItemKind.Figure, cell => Beside(cell, RentDayItemKind.Poster).Count, RentDayItemKind.Poster);
			AddToSelf(RentDayItemKind.Poster, cell => room.RowOf(cell.Index) == 0 ? 1 : 0);
			AddToSelf(RentDayItemKind.Beehive, cell => Beside(cell, RentDayItemKind.Plant).Count, RentDayItemKind.Plant);
			AddToSelf(RentDayItemKind.BigMonitor, cell => Beside(cell, RentDayItemKind.Me).Count > 0 && AiBeside(cell).Count > 0 ? 1 : 0);
			foreach (RentDayCell dice in Live(RentDayItemKind.Dice))
				AddToSelf(dice, 1 + random.Next((int)dice.Definition.Give), dice.Kind);
			AddToSelf(RentDayItemKind.Speaker, cell => Beside(cell, RentDayItemKind.Guitar, RentDayItemKind.GameConsole, RentDayItemKind.Megaphone, RentDayItemKind.Piano).Count);
			AddToSelf(RentDayItemKind.Bookshelf, cell => Beside(cell).Select(other => other.Kind).Distinct().Count());
			AddToSelf(RentDayItemKind.Rug, cell => room.OpenCells().Count(open => room.IsNear(open, cell.Index) && Live().Exists(other => other.Index == open) == false));

			AddToOthers(RentDayItemKind.Satellite, cell => Live().FindAll(other => other != cell));
		}

		private void AddToOthers(RentDayItemKind kind, Func<RentDayCell, List<RentDayCell>> targetsOf)
		{
			foreach (RentDayCell cell in Live(kind))
			{
				List<RentDayCell> targets = targetsOf(cell);
				if (targets.Count == 0)
					continue;
				double given = cell.Definition.Give * cell.Factor;
				foreach (RentDayCell target in targets)
				{
					target.Added += given;
					target.NoteAdded(kind, given);
				}
				Report(RentDayEventKind.Add, cell, targets, given);
			}
		}

		private void AddToSelf(RentDayItemKind kind, Func<RentDayCell, int> countOf, RentDayItemKind thanksTo = RentDayItemKind.None)
		{
			foreach (RentDayCell cell in Live(kind))
				AddToSelf(cell, cell.Definition.Give * countOf(cell), thanksTo == RentDayItemKind.None ? kind : thanksTo);
		}

		private void AddToSelf(RentDayCell cell, double amount, RentDayItemKind thanksTo)
		{
			double given = amount * cell.Factor;
			if (given <= 0)
				return;
			cell.Added += given;
			cell.NoteAdded(thanksTo, given, true);
			Report(RentDayEventKind.Add, cell, Only(cell), given);
		}

		private void MultiplyUp()
		{
			MultiplyOthers(RentDayItemKind.GraphicsCard, AiBeside);
			MultiplyOthers(RentDayItemKind.Quilt, cell => Beside(cell, RentDayItemKind.Me));
			MultiplyOthers(RentDayItemKind.GoldenToilet, cell => Beside(cell, RentDayItemKind.Me));
			MultiplyOthers(RentDayItemKind.FishTank, cell => Beside(cell, RentDayItemKind.Cat));
			MultiplyOthers(RentDayItemKind.DisplayCase, cell => Beside(cell, RentDayItemKind.Figure, RentDayItemKind.Poster, RentDayItemKind.LimitedEdition));
			MultiplyOthers(RentDayItemKind.CatTower, cell => Live().FindAll(other => other.Kind == RentDayItemKind.Cat));

			foreach (RentDayCell kotatsu in Live(RentDayItemKind.Kotatsu))
			{
				List<RentDayCell> guests = Beside(kotatsu, RentDayItemKind.Me, RentDayItemKind.Cat);
				if (guests.Select(guest => guest.Kind).Distinct().Count() < 2)
					continue;
				double times = kotatsu.Definition.Times + kotatsu.ExtraLevels;
				foreach (RentDayCell guest in guests)
					guest.Multiply(kotatsu.Kind, times);
				Report(RentDayEventKind.Multiply, kotatsu, guests, times, true);
			}

			foreach (RentDayCell limited in Live(RentDayItemKind.LimitedEdition))
			{
				if (Live(RentDayItemKind.LimitedEdition).Count == 1)
					MultiplySelf(limited);
			}
			foreach (RentDayCell telescope in Live(RentDayItemKind.Telescope))
			{
				if (room.RowOf(telescope.Index) == 0)
					MultiplySelf(telescope);
			}

			foreach (RentDayCell stock in Live(RentDayItemKind.Stock))
			{
				double times = random.Next() < BustChance(stock) ? 0 : stock.Definition.Times + stock.ExtraLevels;
				stock.Multiply(stock.Kind, times);
				Report(times > 0 ? RentDayEventKind.Multiply : RentDayEventKind.Bust, stock, Only(stock), times, true);
			}
			foreach (RentDayCell roulette in Live(RentDayItemKind.Roulette))
				Spin(roulette);

			Reflect();
		}

		private double BustChance(RentDayCell cell) => run.HasRelic(RentDayItemKind.Clover) ? cell.Definition.LuckyChance : cell.Definition.Chance;

		private void Spin(RentDayCell roulette)
		{
			List<RentDayCell> candidates = Beside(roulette)
				.Where(cell => cell.Kind != RentDayItemKind.Roulette && cell.Value > 0)
				.OrderByDescending(cell => cell.Value).ToList();
			if (candidates.Count == 0)
				return;
			RentDayCell target = candidates[random.Next(candidates.Count)];
			double roll = random.Next();
			RentDayItemDefinition definition = roulette.Definition;
			RentDayEventKind kind = RentDayEventKind.Multiply;
			double times = definition.Times + roulette.ExtraLevels;
			if (roll < BustChance(roulette))
			{
				kind = RentDayEventKind.Bust;
				times = 0;
			}
			else if (roll >= 1 - definition.JackpotChance)
			{
				kind = RentDayEventKind.Jackpot;
				times = definition.JackpotTimes;
			}
			target.Multiply(roulette.Kind, times);
			Report(kind, roulette, Only(target), times, true);
		}

		/// <summary>거울은 옆에서 제일 센 값을 비춤. 한 물건에 거울 하나</summary>
		private void Reflect()
		{
			HashSet<RentDayCell> reflected = new();
			foreach (RentDayCell mirror in Live(RentDayItemKind.Mirror).OrderByDescending(cell => cell.Piece.Level))
			{
				RentDayCell target = Beside(mirror)
					.Where(cell => cell.Kind != RentDayItemKind.Mirror && reflected.Contains(cell) == false)
					.OrderByDescending(cell => cell.Value).FirstOrDefault();
				if (target == null || target.Value <= 0)
					continue;
				reflected.Add(target);
				double given = Math.Max(1, RentDayCell.Round(target.Value * mirror.Factor * mirror.Definition.Times));
				mirror.Added += given;
				mirror.NoteAdded(target.Kind, given, true);
				Report(RentDayEventKind.Add, target, Only(mirror), given);
			}
		}

		private void MultiplySelf(RentDayCell cell) =>
			Report(RentDayEventKind.Multiply, cell, Only(cell), cell.Multiply(cell.Kind, cell.Definition.Times + cell.ExtraLevels), true);

		private void MultiplyOthers(RentDayItemKind kind, Func<RentDayCell, List<RentDayCell>> targetsOf)
		{
			foreach (RentDayCell cell in Live(kind))
			{
				List<RentDayCell> targets = targetsOf(cell);
				if (targets.Count == 0)
					continue;
				double times = cell.Definition.Times + cell.ExtraLevels;
				double shown = 0;
				foreach (RentDayCell target in targets)
					shown = target.Multiply(kind, times);
				Report(RentDayEventKind.Multiply, cell, targets, targets.Count > 1 ? times : shown, true);
			}
		}

		/// <summary>유물과 이번 주 규칙. 방 전체에 한꺼번에 걸림</summary>
		private void ApplyRules()
		{
			ApplyRelic(RentDayItemKind.PhotoFrame, cell => cell.Kind != RentDayItemKind.Bug && IsOnlyOne(cell));
			ApplyRelic(RentDayItemKind.Skylight, cell => room.RowOf(cell.Index) == 0);
			ApplyRelic(RentDayItemKind.CornerLight, cell => room.IsCorner(cell.Index));
			ApplyRelic(RentDayItemKind.Chisel, cell => cell.Piece.Level > 1);
			if (run.HasRelic(RentDayItemKind.ButlerContract))
			{
				RentDayItemDefinition butler = content.Item(RentDayItemKind.ButlerContract);
				ApplyRule(butler.Kind, butler.Times, cell => cell.Kind == RentDayItemKind.Cat);
				ApplyRule(butler.Kind, butler.Chance, cell => cell.Kind == RentDayItemKind.Me);
			}
			if (run.Week != RentDayWeekKind.None)
				ApplyRule(RentDayItemKind.ThisWeek, content.Week(run.Week).Times, IsInWeek);
		}

		private void ApplyRelic(RentDayItemKind kind, Func<RentDayCell, bool> filter)
		{
			if (run.HasRelic(kind))
				ApplyRule(kind, content.Item(kind).Times, filter);
		}

		private void ApplyRule(RentDayItemKind by, double times, Func<RentDayCell, bool> filter)
		{
			List<RentDayCell> targets = Live().Where(filter).ToList();
			if (targets.Count == 0)
				return;
			foreach (RentDayCell target in targets)
				target.Multiply(by, times);
			Report(times > 1 ? RentDayEventKind.Multiply : RentDayEventKind.Bust, targets[0], targets, times, true).By = by;
		}

		private bool IsOnlyOne(RentDayCell cell) => Live().Count(other => other.Kind == cell.Kind) == 1;

		private bool IsInWeek(RentDayCell cell) => run.Week switch
		{
			RentDayWeekKind.Corner => room.IsCorner(cell.Index),
			RentDayWeekKind.Sun => room.RowOf(cell.Index) == 0,
			RentDayWeekKind.Solo => IsOnlyOne(cell),
			RentDayWeekKind.Plain => cell.Definition.Grade == RentDayGrade.Common,
			RentDayWeekKind.Alone => Live().Count(other => room.IsNear(cell.Index, other.Index)) > CROWD,
			RentDayWeekKind.Power => IsAi(cell),
			RentDayWeekKind.Tired => cell.Kind == RentDayItemKind.Me,
			RentDayWeekKind.Vet => cell.Kind == RentDayItemKind.Cat,
			RentDayWeekKind.Thief => cell.Definition.Grade == RentDayGrade.Precious,
			RentDayWeekKind.Front => room.RowOf(cell.Index) == room.Size.Rows - 1,
			_ => throw new ArgumentOutOfRangeException(nameof(run.Week), run.Week, "모르는 주간 규칙"),
		};

		/// <summary>거리 두기 주에 붐빈다고 치는 이웃 수</summary>
		private const int CROWD = 3;
	}
}
