using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>손의 약속. 든 것, 무르기 순서, 배속</summary>
	public class AugmentDefenseSessionTests
	{
		private const double FREE_X = 400;
		private const double FREE_Y = 200;
		private const double ROAD_Y = 335;

		private static AugmentDefenseSession Rich()
		{
			AugmentDefenseContent content = AugmentDefenseContentFile.Load();
			content.Rules.StartGold = 100;
			return new AugmentDefenseSession(content, 4615, maxSpeed: 3);
		}

		private static AugmentDefenseUnit Place(AugmentDefenseSession session, double x, double y)
		{
			Assert.That(session.TryBuy(FirstOffer(session)), Is.True);
			AugmentDefenseUnit unit = session.HeldUnit;
			session.PointAt(x, y);
			Assert.That(session.TryDrop(), Is.True, session.Failure.ToString());
			return unit;
		}

		private static int FirstOffer(AugmentDefenseSession session) =>
			Enumerable.Range(0, session.Run.Shop.Offers.Count).First(index => session.Run.Shop.Offers[index] != null);

		[Test]
		public void Bought_unit_goes_to_the_hand_and_then_to_the_field()
		{
			AugmentDefenseSession session = Rich();
			AugmentDefenseUnit unit = Place(session, FREE_X, FREE_Y);
			Assert.That(session.IsHolding, Is.False);
			Assert.That(session.Run.Board.Units, Is.EquivalentTo(new[] { unit }));
		}

		[Test]
		public void Piece_centre_follows_the_pointer()
		{
			AugmentDefenseSession session = Rich();
			session.TryBuy(0);
			for (int i = 0; i < 4; i++)
			{
				session.PointAt(FREE_X, FREE_Y);
				Assert.That(session.Plan.Center.X, Is.EqualTo(FREE_X).Within(session.Run.Field.CellSize));
				Assert.That(session.Plan.Center.Y, Is.EqualTo(FREE_Y).Within(session.Run.Field.CellSize));
				session.Rotate();
			}
		}

		[Test]
		public void Refused_drop_keeps_the_piece_in_hand()
		{
			AugmentDefenseSession session = Rich();
			session.TryBuy(0);
			int gold = session.Run.Gold;
			session.PointAt(FREE_X, ROAD_Y);
			Assert.That(session.TryDrop(), Is.False);
			Assert.That(session.Failure, Is.EqualTo(AugmentDefensePlacementFailure.OnRoad));
			Assert.That(session.HeldUnit, Is.Not.Null);
			Assert.That(session.Run.Gold, Is.EqualTo(gold));
		}

		[Test]
		public void Step_back_returns_the_purchase_then_leaves_editing_then_selection()
		{
			AugmentDefenseSession session = Rich();
			AugmentDefenseUnit unit = Place(session, FREE_X, FREE_Y);
			int gold = session.Run.Gold;

			session.Touch(unit, null);
			Assert.That(session.SelectedUnit, Is.EqualTo(unit));
			Assert.That(session.TryStepBack(), Is.True);
			Assert.That(session.SelectedUnit, Is.Null);

			session.ToggleEditing();
			session.TryBuy(FirstOffer(session));
			Assert.That(session.TryStepBack(), Is.True);
			Assert.That(session.Run.Gold, Is.EqualTo(gold));
			Assert.That(session.IsEditing, Is.True);
			Assert.That(session.TryStepBack(), Is.True);
			Assert.That(session.IsEditing, Is.False);
			Assert.That(session.TryStepBack(), Is.False);
		}

		[Test]
		public void Cancelled_move_leaves_the_unit_where_it_stood()
		{
			AugmentDefenseSession session = Rich();
			AugmentDefenseUnit unit = Place(session, FREE_X, FREE_Y);
			AugmentDefensePlan before = unit.Plan;
			session.ToggleEditing();
			session.Touch(unit, null);
			Assert.That(session.HeldUnit, Is.EqualTo(unit));
			session.PointAt(FREE_X + 100, FREE_Y);
			session.TryStepBack();
			Assert.That(unit.Plan, Is.SameAs(before));
		}

		[Test]
		public void Dropping_on_the_same_unit_merges_into_the_one_on_the_field()
		{
			AugmentDefenseSession session = Rich();
			AugmentDefenseUnit first = Place(session, FREE_X, FREE_Y);
			for (int i = 0; i < 400 && session.Run.Shop.Offers.Contains(first.Definition) == false; i++)
				session.TryReroll();
			Assume.That(session.Run.Shop.Offers.Contains(first.Definition), Is.True);
			Assume.That(session.TryBuy(session.Run.Shop.Offers.ToList().IndexOf(first.Definition)), Is.True);

			session.PointAt(first.Position.X, first.Position.Y);
			Assert.That(session.MergeTarget, Is.EqualTo(first));
			Assert.That(session.TryDrop(), Is.True);
			Assert.That(first.Level, Is.EqualTo(2));
			Assert.That(session.Run.Board.Units, Has.Count.EqualTo(1));
		}

		[Test]
		public void Pause_stops_time_and_speed_multiplies_it()
		{
			AugmentDefenseSession session = Rich();
			Place(session, FREE_X, FREE_Y);
			Assert.That(session.TryStartWave(), Is.True);
			session.Advance(0.04);
			double once = session.Run.Battle.Time;
			Assert.That(once, Is.EqualTo(0.04).Within(1e-9));

			session.TogglePause();
			session.Advance(1);
			Assert.That(session.Run.Battle.Time, Is.EqualTo(once));

			session.TogglePause();
			session.CycleSpeed();
			session.Advance(0.04);
			Assert.That(session.Run.Battle.Time, Is.EqualTo(once + 0.08).Within(1e-9));
		}

		[Test]
		public void Whole_run_reaches_an_end_through_the_hand()
		{
			AugmentDefenseSession session = Rich();
			List<AugmentDefenseNotice> notices = new();
			session.Noticed += notices.Add;
			for (int i = 0; i < 5; i++)
				Place(session, 300 + (i * 75), 230);

			for (int i = 0; i < 200000 && session.Run.IsOver == false; i++)
			{
				switch (session.Run.Phase)
				{
					case AugmentDefensePhase.Build:
						Assert.That(session.TryStartWave(), Is.True);
						break;
					case AugmentDefensePhase.Augment:
						session.TryChooseAugment(session.Run.AugmentChoices[0].Kind);
						break;
					case AugmentDefensePhase.Reward:
						session.TryChooseReward(session.Run.Rewards.Count - 1);
						break;
					default:
						session.Advance(0.05);
						break;
				}
			}
			Assert.That(session.Run.IsOver, Is.True);
			Assert.That(notices.Last(), Is.EqualTo(AugmentDefenseNotice.Won).Or.EqualTo(AugmentDefenseNotice.Lost));
		}
	}
}
