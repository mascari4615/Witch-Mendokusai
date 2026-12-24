using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>먹기와 자라기. 자란 값은 물건에 계속 남음</summary>
	public sealed partial class RentDaySettler
	{
		private double FeedTimes => run.HasRelic(RentDayItemKind.DeliveryMagnet) ? content.Item(RentDayItemKind.DeliveryMagnet).Times : 1;
		private double GrowTimes => run.HasRelic(RentDayItemKind.GrowthPlate) ? content.Item(RentDayItemKind.GrowthPlate).Times : 1;

		private void Eat()
		{
			foreach (RentDayCell ai in Live(IsAi))
			{
				foreach (RentDayCell drink in Beside(ai, RentDayItemKind.EnergyDrink))
				{
					Remove(drink);
					double times = ai.Multiply(drink.Kind, drink.Definition.Times + drink.ExtraLevels);
					Report(RentDayEventKind.Drink, drink, Only(ai), times, true);
					Create(RentDayItemKind.EmptyCan, drink.Index);
				}
			}

			foreach (RentDayCell me in Live(RentDayItemKind.Me))
			{
				foreach (RentDayCell food in Beside(me, RentDayItemKind.Ramen, RentDayItemKind.Chicken))
					Feed(me, food, food.Definition.Give * food.Factor, food.Definition.Grow * food.Factor * FeedTimes, false);
			}

			foreach (RentDayCell cleaner in Live(cell => cell.Kind == RentDayItemKind.RobotCleaner || cell.Kind == RentDayItemKind.Cat))
			{
				foreach (RentDayCell mess in Beside(cleaner, RentDayItemKind.EmptyCan, RentDayItemKind.Bug))
					Feed(cleaner, mess, cleaner.Definition.Give * cleaner.Factor, cleaner.Definition.Grow * cleaner.Factor * FeedTimes, true);
			}

			foreach (RentDayCell cat in Live(RentDayItemKind.Cat))
			{
				foreach (RentDayCell tuna in Beside(cat, RentDayItemKind.TunaCan))
					Feed(cat, tuna, tuna.Definition.Give * tuna.Factor, tuna.Definition.Grow * tuna.Factor * FeedTimes, false);
			}

			foreach (RentDayCell hammer in Live(RentDayItemKind.Hammer))
			{
				foreach (RentDayCell pig in Beside(hammer, RentDayItemKind.PiggyBank).FindAll(cell => cell.Piece.Days >= hammer.Definition.Every))
					Feed(hammer, pig, hammer.Definition.Times * pig.Piece.Grown * hammer.Factor, 0, false);
			}
		}

		/// <summary>먹힌 것은 사라지고, 먹은 쪽은 오늘 given, 내일부터 계속 grown</summary>
		private void Feed(RentDayCell eater, RentDayCell food, double given, double grown, bool isOwn)
		{
			Remove(food);
			eater.Piece.Grown += grown;
			eater.Added += given - grown;
			eater.NoteAdded(food.Kind, given, isOwn);
			Report(RentDayEventKind.Eat, food, Only(eater), given);
		}

		private void GrowUp()
		{
			foreach (RentDayCell cell in Live(cell => cell.Definition.Daily > 0))
			{
				double grown = cell.Definition.Daily * cell.Factor * GrowTimes;
				cell.Piece.Grown += grown;
				Report(RentDayEventKind.Grow, cell, Only(cell), grown);
			}

			Tend(RentDayItemKind.WateringCan, can => Beside(can, RentDayItemKind.Plant));
			Tend(RentDayItemKind.Yarn, yarn => Beside(yarn, RentDayItemKind.Cat));
			Tend(RentDayItemKind.ServerRack, rack => Live().FindAll(IsAi));

			foreach (RentDayCell plant in Live(RentDayItemKind.Plant))
			{
				List<RentDayCell> lamps = Beside(plant, RentDayItemKind.Lamp);
				if (lamps.Count > 0 || plant.Piece.Days % plant.Definition.Every == 0)
				{
					double grown = plant.Definition.Grow * plant.Factor * GrowTimes;
					plant.Piece.Grown += grown;
					Report(RentDayEventKind.Grow, lamps.Count > 0 ? lamps[0] : plant, Only(plant), grown);
				}
				foreach (RentDayCell lamp in lamps)
				{
					double times = plant.Multiply(lamp.Kind, lamp.Definition.Times + lamp.ExtraLevels);
					Report(RentDayEventKind.Multiply, lamp, Only(plant), times, true);
				}
			}
		}

		private void Tend(RentDayItemKind kind, System.Func<RentDayCell, List<RentDayCell>> targetsOf)
		{
			foreach (RentDayCell cell in Live(kind))
			{
				List<RentDayCell> targets = targetsOf(cell);
				if (targets.Count == 0)
					continue;
				double grown = cell.Definition.Grow * cell.Factor;
				foreach (RentDayCell target in targets)
					target.Piece.Grown += grown;
				Report(RentDayEventKind.Grow, cell, targets, grown);
			}
		}

		private void MakeThings()
		{
			foreach (RentDayCell parcel in Live(cell => cell.Kind == RentDayItemKind.Parcel && cell.Piece.Days >= cell.Definition.Every))
			{
				Remove(parcel);
				RentDayGrade grade = random.Next() < parcel.Definition.Chance ? RentDayGrade.Precious : RentDayGrade.Rare;
				RentDayItemKind made = shop.Draw(grade);
				Create(made, parcel.Index, parcel.Piece.Level);
				Report(RentDayEventKind.Open, parcel, new List<RentDayCell>(), 0).Made = made;
			}

			foreach (RentDayCell fridge in Live(cell => cell.Kind == RentDayItemKind.Fridge && cell.Piece.Days % cell.Definition.Every == 0))
			{
				if (TryFindSpot(fridge, out int spot) == false)
					continue;
				RentDayItemKind made = random.Next() < fridge.Definition.Chance ? RentDayItemKind.Chicken : RentDayItemKind.Ramen;
				Create(made, spot, fridge.Piece.Level);
				Report(RentDayEventKind.Give, fridge, Only(fridge), 0).Made = made;
			}

			foreach (RentDayCell contractor in Live(RentDayItemKind.Contractor))
			{
				if (random.Next() >= contractor.Definition.Chance || TryFindSpot(contractor, out int spot) == false)
					continue;
				Create(RentDayItemKind.Bug, spot);
				Report(RentDayEventKind.Give, contractor, Only(contractor), 0).Made = RentDayItemKind.Bug;
			}
		}

		/// <summary>직접 놓는 방은 옆 빈칸이 있어야 새 물건이 나옴. 떨어지는 방은 자리를 안 따짐</summary>
		private bool TryFindSpot(RentDayCell cell, out int spot)
		{
			spot = cell.Index;
			if (content.Mode(run.Mode).PlacesByHand == false)
				return true;
			List<int> empty = room.OpenCells().FindAll(open => room.IsNear(open, cell.Index)
				&& Live().Exists(other => other.Index == open) == false
				&& settlement.Born.Exists(piece => piece.Place == open) == false);
			if (empty.Count == 0)
				return false;
			spot = empty[0];
			return true;
		}
	}
}
