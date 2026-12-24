using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>기록 대조가 못 보는 약속. 합의 출처, 저장, 막힌 조작</summary>
	public class RentDaySessionTests
	{
		private const int SEED = 7;

		private static RentDayPiece Put(RentDaySession session, RentDayItemKind kind, int place, int level = 1)
		{
			RentDayPiece piece = new RentDayPiece { Kind = kind, Place = place, Level = level };
			session.Run.Pieces.Add(piece);
			return piece;
		}

		private static RentDaySession Empty(RentDayMode mode, int rent = 0)
		{
			RentDaySession session = RentDaySession.Start(RentDayContentFile.Load(), mode, SEED);
			session.Run.Rent = rent;
			session.Run.Pieces.RemoveAll(piece => piece.Kind != RentDayItemKind.Me);
			session.Run.Me.Place = 6;
			return session;
		}

		[Test]
		public void Credits_add_up_to_the_value_of_the_day()
		{
			RentDaySession session = Empty(RentDayMode.Room, 6);
			Put(session, RentDayItemKind.Ramen, 1);
			Put(session, RentDayItemKind.Quilt, 5);
			Put(session, RentDayItemKind.GoldenToilet, 7);
			Put(session, RentDayItemKind.GameConsole, 11);

			RentDaySettlement settlement = session.BeginDay();
			RentDayCell me = settlement.Cells.Find(cell => cell.Kind == RentDayItemKind.Me);

			Assert.That(me.Value, Is.EqualTo((1 + 8 + 7) * 2 * 3));
			Assert.That(me.Credits().Sum(credit => credit.Amount), Is.EqualTo(me.Value).Within(1e-6));
			Assert.That(me.Piece.Grown, Is.EqualTo(2));
		}

		[Test]
		public void Same_multipliers_add_and_different_ones_multiply()
		{
			RentDaySession session = Empty(RentDayMode.Room, 6);
			Put(session, RentDayItemKind.Quilt, 5);
			Put(session, RentDayItemKind.Quilt, 7);
			Put(session, RentDayItemKind.GoldenToilet, 1);

			RentDayCell me = session.BeginDay().Cells.Find(cell => cell.Kind == RentDayItemKind.Me);

			Assert.That(me.Value, Is.EqualTo(1 * (2 + 2) * 3));
		}

		[Test]
		public void Three_of_a_kind_become_one_of_the_next_level()
		{
			RentDaySession session = Empty(RentDayMode.Room);
			Put(session, RentDayItemKind.Dice, 0);
			Put(session, RentDayItemKind.Dice, RentDayPiece.NO_PLACE);
			session.Run.Offers[0] = RentDayItemKind.Dice;

			Assert.That(session.Take(0, out System.Collections.Generic.List<RentDayMerged> merged), Is.EqualTo(RentDayActionResult.Done));
			Assert.That(merged.Count, Is.EqualTo(1));
			Assert.That(merged[0].Level, Is.EqualTo(2));
			Assert.That(merged[0].Piece.Place, Is.EqualTo(0));
		}

		[Test]
		public void Bought_slot_stays_empty_and_cannot_be_bought_again()
		{
			RentDaySession session = RentDaySession.Start(RentDayContentFile.Load(), RentDayMode.Fight, SEED);
			session.Run.Cash = 100;

			Assert.That(session.Take(0, out _), Is.EqualTo(RentDayActionResult.Done));
			Assert.That(session.Run.Offers[0], Is.EqualTo(RentDayItemKind.None));
			Assert.That(session.Take(0, out _), Is.EqualTo(RentDayActionResult.NotNow));
			Assert.That(session.Run.Offers.Count, Is.EqualTo(5));
		}

		[Test]
		public void Me_cannot_be_stored_sold_or_swapped_with_the_bench()
		{
			RentDaySession session = Empty(RentDayMode.Fight);
			RentDayPiece dice = Put(session, RentDayItemKind.Dice, RentDayPiece.NO_PLACE);

			Assert.That(session.Store(session.Run.Me), Is.EqualTo(RentDayActionResult.NotNow));
			Assert.That(session.Discard(session.Run.Me), Is.EqualTo(RentDayActionResult.NotNow));
			Assert.That(session.Place(dice, 6), Is.EqualTo(RentDayActionResult.CellTaken));
		}

		[Test]
		public void Missing_the_rent_ends_the_run()
		{
			RentDaySession session = Empty(RentDayMode.Room);
			for (int day = 1; day < 6; day++)
			{
				session.BeginDay();
				Assert.That(session.FinishDay().IsLost, Is.False);
			}
			session.BeginDay();

			Assert.That(session.FinishDay().IsLost, Is.True);
			Assert.That(session.Phase, Is.EqualTo(RentDayPhase.Lost));
		}

		[TestCase(RentDayMode.Fight)]
		[TestCase(RentDayMode.Plus)]
		[TestCase(RentDayMode.Room)]
		[TestCase(RentDayMode.Rain)]
		public void Saved_run_comes_back_the_same(RentDayMode mode)
		{
			RentDayContent content = RentDayContentFile.Load();
			RentDaySession session = RentDaySession.Start(content, mode, SEED);
			if (mode != RentDayMode.Fight)
			{
				session.BeginDay();
				session.FinishDay();
			}
			string saved = JsonConvert.SerializeObject(session.Run);

			RentDaySession resumed = RentDaySession.Resume(content, JsonConvert.DeserializeObject<RentDayRun>(saved), SEED);

			Assert.That(JsonConvert.SerializeObject(resumed.Run), Is.EqualTo(saved));
			Assert.That(resumed.Phase, Is.EqualTo(RentDayPhase.Choose));
		}
	}
}
