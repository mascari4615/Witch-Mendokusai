using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	/// <summary>판의 약속. 수치 대조는 <see cref="AugmentDefenseReplayTests"/></summary>
	public class AugmentDefenseRunTests
	{
		private const double FREE_X = 400;
		private const double FREE_Y = 200;

		private static AugmentDefenseRun Rich()
		{
			AugmentDefenseContent content = AugmentDefenseContentFile.Load();
			content.Rules.StartGold = 100;
			return new AugmentDefenseRun(content, 4615);
		}

		[Test]
		public void Content_has_every_unit_skill_and_augment_once()
		{
			AugmentDefenseContent content = AugmentDefenseContentFile.Load();
			Assert.That(content.Units, Has.Count.EqualTo(19));
			Assert.That(content.Units.Select(unit => unit.Id), Is.Unique);
			Assert.That(content.Augments.Select(augment => augment.Kind), Is.EquivalentTo(System.Enum.GetValues(typeof(AugmentDefenseAugmentKind))));
			Assert.That(content.Units.Select(unit => unit.Attack).Distinct(), Is.SubsetOf(content.Attacks.Select(attack => attack.Kind)));
			Assert.That(content.Units, Has.All.Matches<AugmentDefenseUnitDefinition>(unit => unit.Cells.Count >= 2 && unit.Cells.Count <= 4));
		}

		[Test]
		public void Shop_never_shows_the_same_unit_twice()
		{
			AugmentDefenseRun run = Rich();
			for (int i = 0; i < 50; i++)
			{
				Assert.That(run.Shop.Offers.Select(offer => offer.Id), Is.Unique);
				run.TryReroll();
			}
		}

		[Test]
		public void Cancel_gives_gold_and_shop_slot_back()
		{
			AugmentDefenseRun run = Rich();
			AugmentDefenseUnitDefinition offer = run.Shop.Offers[0];
			Assert.That(run.TryBuy(0), Is.True);
			Assert.That(run.TryBuy(1), Is.False, "안 놓은 유닛이 있으면 더 못 삼");
			Assert.That(run.CanStart, Is.False);

			Assert.That(run.TryCancelPending(), Is.True);
			Assert.That(run.Gold, Is.EqualTo(100));
			Assert.That(run.Shop.Offers[0], Is.SameAs(offer));
		}

		[Test]
		public void Units_stay_off_road_rock_pond_and_each_other()
		{
			AugmentDefenseRun run = Rich();
			run.TryBuy(0);
			int id = run.Pending.Id;
			Assert.That(run.JudgeUnit(id, 100, 140, 0), Is.EqualTo(AugmentDefensePlacementFailure.OnRoad));
			Assert.That(run.JudgeUnit(id, 30, 40, 0), Is.EqualTo(AugmentDefensePlacementFailure.OnObstacle));
			Assert.That(run.JudgeUnit(id, -50, 40, 0), Is.EqualTo(AugmentDefensePlacementFailure.OutsideField));

			Assert.That(run.TryPlaceTerrain(run.Content.Terrain("pond"), FREE_X, FREE_Y, 0), Is.True);
			Assert.That(run.JudgeUnit(id, FREE_X, FREE_Y, 0), Is.EqualTo(AugmentDefensePlacementFailure.OnPond));
			Assert.That(run.TryRemoveTerrain(run.Board.Terrains[0].Id), Is.True);

			Assert.That(run.TryPlaceUnit(id, FREE_X, FREE_Y, 0), Is.True);
			run.TryBuy(1);
			Assert.That(run.JudgeUnit(run.Pending.Id, FREE_X, FREE_Y, 0), Is.EqualTo(AugmentDefensePlacementFailure.OverlapsUnit));
		}

		[Test]
		public void Only_one_move_is_allowed_while_fighting()
		{
			AugmentDefenseRun run = Rich();
			run.TryBuy(0);
			int id = run.Pending.Id;
			run.TryPlaceUnit(id, FREE_X, FREE_Y, 0);
			Assert.That(run.TryStartWave(), Is.True);

			Assert.That(run.TryPlaceUnit(id, 100, 140, 0), Is.False, "길 위는 거절");
			Assert.That(run.RepositionsLeft, Is.EqualTo(1), "실패한 이동은 횟수를 안 씀");
			Assert.That(run.TryPlaceUnit(id, FREE_X + 50, FREE_Y, 1), Is.True);
			Assert.That(run.JudgeUnit(id, FREE_X, FREE_Y, 0), Is.EqualTo(AugmentDefensePlacementFailure.RepositionUsed));
		}

		[Test]
		public void Rotating_four_times_returns_the_same_shape()
		{
			AugmentDefenseRun run = Rich();
			foreach (AugmentDefenseUnitDefinition unit in run.Content.Units)
			{
				Assert.That(AugmentDefensePlan.Rotate(unit.Cells, 4), Is.EquivalentTo(unit.Cells), unit.Id);
			}
		}
	}
}
