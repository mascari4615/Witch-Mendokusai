using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	public sealed class RentDayMerged
	{
		public RentDayItemKind Kind { get; set; }
		public int Level { get; set; }
		public RentDayPiece Piece { get; set; }
	}

	/// <summary>하루나 밤이 끝난 결과. 화면은 이것만 보고 무엇을 띄울지 정함</summary>
	public sealed class RentDayOutcome
	{
		public bool IsLost { get; set; }
		public bool HasWon { get; set; }
		public bool HasPaidRent { get; set; }
		public double Paid { get; set; }
		public bool HasMoved { get; set; }
		public List<RentDayMerged> Merged { get; set; } = new();
	}

	/// <summary>
	/// 판의 진행. 고르고, 놓고, 하루를 보내고, 월세를 냄.
	/// 화면은 조작을 여기로만 보내고 결과를 읽기만 함
	/// </summary>
	public sealed class RentDaySession
	{
		private readonly RentDayContent content;
		private readonly RentDayRandom random;

		public RentDayRun Run { get; }
		public RentDayPhase Phase { get; private set; }
		public RentDayRoom Room { get; }
		public RentDayShop Shop { get; }
		public RentDaySettlement Settlement { get; private set; }

		/// <summary>전투에서 다음 밤에 올 적. 고르는 동안에도 밖에 서 있음</summary>
		public RentDayBattle Battle { get; private set; }

		private RentDaySession(RentDayContent content, RentDayRun run, RentDayRandom random)
		{
			this.content = content;
			this.random = random;
			Run = run;
			Room = new RentDayRoom(content, run);
			Shop = new RentDayShop(content, run, random);
			Phase = run.IsLost ? RentDayPhase.Lost : RentDayPhase.Choose;
		}

		public bool IsFight => Run.Mode == RentDayMode.Fight;
		public RentDayModeDefinition Mode => content.Mode(Run.Mode);
		public int WinRent => IsFight ? content.Battle.Nights : content.Rules.WinRent;
		public bool HasSold => Run.Offers.Contains(RentDayItemKind.None);

		public static RentDaySession Start(RentDayContent content, RentDayMode mode, int seed)
		{
			bool isFight = mode == RentDayMode.Fight;
			RentDayRun run = new()
			{
				Mode = mode,
				Pieces = content.Rules.StartPieces.Select(start => new RentDayPiece { Kind = start.Kind, Place = start.Place }).ToList(),
				Cash = isFight ? content.Battle.StartCoins : 0,
				Health = isFight ? content.Battle.StartHealth : 0,
				Bins = content.Rules.StartBins,
			};
			RentDaySession session = new(content, run, new RentDayRandom(seed));
			if (isFight)
				run.Wave = session.Shop.DrawWave();
			run.Offers = session.Shop.DrawOffers(false);
			session.PrepareBattle();
			return session;
		}

		public static RentDaySession Resume(RentDayContent content, RentDayRun run, int seed)
		{
			RentDaySession session = new(content, run, new RentDayRandom(seed));
			session.PrepareBattle();
			return session;
		}

		private void PrepareBattle() => Battle = IsFight ? new RentDayBattle(content, Run, random) : null;

		public int CountOf(RentDayItemKind kind, int level = 1) => Run.Pieces.Count(piece => piece.Kind == kind && piece.Level == level);

		public bool IsBenchFullFor(RentDayItemKind kind) => Run.Bench.Count() >= Shop.BenchSize && CountOf(kind) < Shop.MergeCountOf(kind) - 1;

		/// <summary>상점에서 하나. 전투는 값을 내고 여러 번, 다른 놀이는 하루 하나</summary>
		public RentDayActionResult Take(int index, out List<RentDayMerged> merged)
		{
			merged = new List<RentDayMerged>();
			if (Phase != RentDayPhase.Choose || Run.RelicChoices.Count > 0 || index < 0 || index >= Run.Offers.Count || Run.Offers[index] == RentDayItemKind.None)
				return RentDayActionResult.NotNow;
			RentDayItemKind kind = Run.Offers[index];
			if (Mode.PlacesByHand && IsBenchFullFor(kind))
				return RentDayActionResult.BenchFull;
			if (IsFight)
			{
				if (Run.Cash < Shop.PriceOf(kind))
					return RentDayActionResult.NoMoney;
				Run.Cash -= Shop.PriceOf(kind);
				Run.Offers[index] = RentDayItemKind.None;
			}
			else
			{
				Run.Offers.Clear();
			}
			Run.Pieces.Add(new RentDayPiece { Kind = kind });
			merged = Merge();
			return RentDayActionResult.Done;
		}

		public RentDayActionResult Reroll()
		{
			if (Phase != RentDayPhase.Choose || Run.RelicChoices.Count > 0 || Run.Offers.Count == 0 || Mode.PlacesByHand == false)
				return RentDayActionResult.NotNow;
			if (Run.Cash < Shop.RerollCost)
				return RentDayActionResult.NoMoney;
			Run.Cash -= Shop.RerollCost;
			Run.Rerolls++;
			Run.Offers = Shop.DrawOffers(Run.IsBigOffer);
			return RentDayActionResult.Done;
		}

		public RentDayActionResult ChooseRelic(int index, out List<RentDayMerged> merged)
		{
			merged = new List<RentDayMerged>();
			if (Phase != RentDayPhase.Choose || index < 0 || index >= Run.RelicChoices.Count)
				return RentDayActionResult.NotNow;
			Run.Relics.Add(Run.RelicChoices[index]);
			Run.RelicChoices.Clear();
			merged = Merge();
			return RentDayActionResult.Done;
		}

		/// <summary>방의 칸으로. 찬 칸이면 서로 자리를 바꿈. 나는 보관함에 못 들어감</summary>
		public RentDayActionResult Place(RentDayPiece piece, int cell)
		{
			if (Phase != RentDayPhase.Choose || Mode.PlacesByHand == false || Room.IsOpen(cell) == false)
				return RentDayActionResult.NotNow;
			RentDayPiece other = Run.Pieces.Find(owned => owned.Place == cell);
			if (other != null && other.Kind == RentDayItemKind.Me && piece.IsPlaced == false)
				return RentDayActionResult.CellTaken;
			if (other != null)
				other.Place = piece.Place;
			piece.Place = cell;
			return RentDayActionResult.Done;
		}

		public RentDayActionResult Store(RentDayPiece piece)
		{
			if (Phase != RentDayPhase.Choose || Mode.PlacesByHand == false || piece.Kind == RentDayItemKind.Me || piece.IsPlaced == false)
				return RentDayActionResult.NotNow;
			if (Run.Bench.Count() >= Shop.BenchSize)
				return RentDayActionResult.BenchFull;
			piece.Place = RentDayPiece.NO_PLACE;
			return RentDayActionResult.Done;
		}

		/// <summary>버리기. 전투는 동전을 돌려받고, 떨어지는 방은 버릴 수 있는 횟수가 정해져 있음</summary>
		public RentDayActionResult Discard(RentDayPiece piece)
		{
			if (Phase != RentDayPhase.Choose || piece.Kind == RentDayItemKind.Me)
				return RentDayActionResult.NotNow;
			if (Mode.PlacesByHand == false)
			{
				if (Run.Bins < 1)
					return RentDayActionResult.NotNow;
				Run.Bins--;
			}
			else if (IsFight)
			{
				Run.Cash += Shop.RefundOf(piece);
			}
			Run.Pieces.Remove(piece);
			return RentDayActionResult.Done;
		}

		private List<RentDayMerged> Merge()
		{
			List<RentDayMerged> merged = new();
			while (TryFindMerge(out List<RentDayPiece> same))
			{
				RentDayPiece first = same[0];
				RentDayPiece joined = new()
				{
					Kind = first.Kind,
					Level = first.Level + 1,
					Grown = same.Sum(piece => piece.Grown),
					Days = same.Max(piece => piece.Days),
					Place = same.Max(piece => piece.Place),
				};
				Run.Pieces.RemoveAll(same.Contains);
				Run.Pieces.Add(joined);
				merged.Add(new RentDayMerged { Kind = joined.Kind, Level = joined.Level, Piece = joined });
			}
			return merged;
		}

		private bool TryFindMerge(out List<RentDayPiece> same)
		{
			foreach (RentDayPiece piece in Run.Pieces)
			{
				if (content.Item(piece.Kind).Grade == RentDayGrade.Special)
					continue;
				int count = Shop.MergeCountOf(piece.Kind);
				same = Run.Pieces.Where(other => other.Kind == piece.Kind && other.Level == piece.Level).Take(count).ToList();
				if (same.Count == count)
					return true;
			}
			same = null;
			return false;
		}

		/// <summary>하루 보내기. 정산까지 끝난 결과를 돌려주고, 돈은 FinishDay 에서 들어옴</summary>
		public RentDaySettlement BeginDay()
		{
			if (Phase != RentDayPhase.Choose || IsFight)
				throw new InvalidOperationException($"하루를 보낼 수 없는 때, {Run.Mode} {Phase}");
			Phase = RentDayPhase.Day;
			Run.Day++;
			List<RentDayCell> cells = Mode.PlacesByHand
				? Run.Pieces.Where(piece => piece.IsPlaced).Select(piece => new RentDayCell(content, piece, piece.Place)).ToList()
				: Shop.Scatter();
			Settlement = RentDaySettler.Settle(content, Run, random, cells);
			return Settlement;
		}

		public RentDayOutcome FinishDay()
		{
			if (Phase != RentDayPhase.Day)
				throw new InvalidOperationException($"보내는 중인 하루가 없음, {Phase}");
			Phase = RentDayPhase.Choose;
			Record(new RentDayRecord
			{
				Rent = Run.Rent + 1,
				Day = Run.Day,
				Sum = Settlement.Sum,
				Tally = RentDayCell.Tally(Settlement.Cells),
				Notes = Settlement.Events.Select(happened => happened.ToNote()).ToList(),
				Rows = Settlement.Cells.Where(cell => cell.IsGone == false).OrderByDescending(cell => cell.Value)
					.Select(cell => new RentDayRecordRow { Kind = cell.Kind, Level = cell.Piece.Level, Value = cell.Value, Own = cell.OwnValue, Log = cell.Log }).ToList(),
			});
			Run.Cash += Settlement.Sum;
			Settlement = null;

			RentDayOutcome outcome = new() { Merged = Merge() };
			Run.Rerolls = 0;
			if (Run.Day < content.Rules.DaysPerRent)
			{
				Offer(false);
				return outcome;
			}

			double due = Shop.Due;
			if (Run.Cash < due)
			{
				Lose(outcome);
				return outcome;
			}
			outcome.HasPaidRent = true;
			outcome.Paid = due;
			Run.Cash -= due;
			Run.Rent++;
			Run.Week = Shop.DrawWeek();
			Run.Day = 0;
			Run.Bins++;
			Offer(true);
			if (Mode.PlacesByHand && Run.Rent % content.Rules.RelicEveryRents == 1)
				Run.RelicChoices = Shop.DrawRelics();
			Settle(outcome);
			return outcome;
		}

		public RentDayBattle BeginNight()
		{
			if (Phase != RentDayPhase.Choose || IsFight == false)
				throw new InvalidOperationException($"밤을 시작할 수 없는 때, {Run.Mode} {Phase}");
			Phase = RentDayPhase.Night;
			Run.Day = 1;
			PrepareBattle();
			return Battle;
		}

		public RentDayOutcome FinishNight()
		{
			if (Phase != RentDayPhase.Night || Battle.IsWon.HasValue == false)
				throw new InvalidOperationException($"끝난 밤이 없음, {Phase}");
			Phase = RentDayPhase.Choose;
			Record(new RentDayRecord
			{
				Rent = Run.Rent + 1,
				Sum = Battle.TotalDamage,
				Tally = Battle.Tally,
				Notes = Battle.Settlement.Events.Select(happened => happened.ToNote()).ToList(),
			});
			Run.Day = 0;
			Run.Rerolls = 0;
			RentDayOutcome outcome = new();
			if (Battle.IsWon == false)
			{
				Lose(outcome);
				return outcome;
			}

			RentDayBattleRules rules = content.Battle;
			outcome.Merged = Merge();
			Run.Health = Math.Min(rules.StartHealth, Run.Health + rules.NightHeal);
			Run.Rent++;
			Run.Cash += rules.NightCoins;
			Offer(Run.Rent % rules.BigOfferEveryNights == 0);
			Run.Wave = Shop.DrawWave();
			if (Run.Rent % rules.RelicEveryNights == 0)
				Run.RelicChoices = Shop.DrawRelics();
			PrepareBattle();
			Settle(outcome);
			return outcome;
		}

		private void Settle(RentDayOutcome outcome)
		{
			outcome.HasWon = Run.Rent == WinRent;
			outcome.HasMoved = Run.Rent % Mode.RentsPerHouse == 0;
		}

		private void Offer(bool isBig)
		{
			Run.IsBigOffer = isBig;
			Run.Offers = Shop.DrawOffers(isBig);
		}

		private void Lose(RentDayOutcome outcome)
		{
			outcome.IsLost = true;
			Run.IsLost = true;
			Phase = RentDayPhase.Lost;
		}

		private void Record(RentDayRecord record)
		{
			RentDayCell.Merge(Run.Ledger, record.Tally);
			Run.History.Add(record);
			if (Run.History.Count > content.Rules.HistoryLimit)
				Run.History.RemoveAt(0);
			Run.TotalSum += record.Sum;
			Run.BestSum = Math.Max(Run.BestSum, record.Sum);
		}
	}
}
