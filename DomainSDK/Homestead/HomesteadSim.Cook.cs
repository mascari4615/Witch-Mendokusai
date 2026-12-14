using System.Collections.Generic;

namespace WitchMendokusai.DomainSDK.Homestead
{
	// 집 부엌과 식탁
	// - 요리는 손으로 한 번에 하나, 시간 없음. 공작소의 시간 제작 (Village) 과 따로
	// - 식탁: 먹은 음식은 포만감 한도까지 쌓이고, 다음 던전이 시작될 때 버프로 걸림 (EatMeals). 한 판만
	public sealed partial class HomesteadSim
	{
		// 처음 얻은 목록 (Known) 은 창고에 들어온 것만. 던전 가방에만 있는 재료도 지금 가지고 있으면 열림
		public bool IsCookOpen(CookDef cook) => cook.Start || IsKnown(cook.UnlockBy) || Count(cook.UnlockBy) > 0;

		public HomesteadResult CanCook(string cookId)
		{
			CookDef cook = Catalog.Get<CookDef>(cookId);
			if (IsCookOpen(cook) == false)
			{
				return HomesteadResult.Fail(HomesteadFailure.Locked, cook.UnlockBy);
			}
			foreach (KeyValuePair<string, int> pair in cook.Inputs)
			{
				if (Count(pair.Key) < pair.Value)
				{
					return HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods, pair.Key);
				}
			}
			return HomesteadResult.Success;
		}

		// 바늘 하나. 재료는 Cook 에서 냄 (굽다 그만두면 그대로)
		public CookTiming StartCookTiming() => new CookTiming(Tuning, random);

		public HomesteadResult Cook(string cookId, bool wellDone)
		{
			HomesteadResult result = CanCook(cookId);
			if (result.Ok == false)
			{
				return result;
			}
			CookDef cook = Catalog.Get<CookDef>(cookId);
			foreach (KeyValuePair<string, int> pair in cook.Inputs)
			{
				Take(pair.Key, pair.Value);
			}
			Give(cook.Output, wellDone ? 1 + Tuning.CookWellDoneBonus : 1);
			RecordFirstExperience(FIRST_COOK);
			NotifyChanged();
			return HomesteadResult.Success;
		}

		// 음식의 버프와 포만감. 요리법이 없는 물건은 못 먹음
		public bool TryGetMeal(string goodsId, out CookDef meal)
		{
			meal = null;
			foreach (CookDef cook in Catalog.Cooks)
			{
				if (cook.Output == goodsId)
				{
					meal = cook;
					return true;
				}
			}
			return false;
		}

		// ---- 식탁. 포만감 한도 안에서 여러 개를 먹고, 버프는 쌓여 다음 던전 한 판에 걸림

		public int Satiety => State.Satiety;
		public int SatietyMax => Tuning.SatietyMax;
		public IReadOnlyList<string> Meals => State.Meals;

		public HomesteadResult CanEat(string goodsId)
		{
			if (TryGetMeal(goodsId, out CookDef meal) == false)
			{
				return HomesteadResult.Fail(HomesteadFailure.Locked, goodsId);
			}
			if (Count(goodsId) < 1)
			{
				return HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods, goodsId);
			}
			return State.Satiety + meal.Satiety > Tuning.SatietyMax ? HomesteadResult.Fail(HomesteadFailure.Full, goodsId) : HomesteadResult.Success;
		}

		// 같이 먹은 주민의 호감. 하루 한 번, 가장 좋아하는 음식이면 두 배
		public int MealSharePoints(string residentId, string goodsId) =>
			Catalog.Get<ResidentDef>(residentId).Favorites.Contains(goodsId) ? Tuning.MealSharePoints * 2 : Tuning.MealSharePoints;

		public bool CanShareMeal(string residentId) => HasArrived(residentId) && ResidentOf(residentId).MealDay != Day;

		public HomesteadResult Eat(string goodsId, IReadOnlyList<string> companions)
		{
			HomesteadResult result = CanEat(goodsId);
			if (result.Ok == false)
			{
				return result;
			}
			if (companions.Count > Tuning.MealCompanions)
			{
				return HomesteadResult.Fail(HomesteadFailure.NoRoom);
			}
			foreach (string resident in companions)
			{
				if (CanShareMeal(resident) == false)
				{
					return HomesteadResult.Fail(HomesteadFailure.DailyLimit, resident);
				}
			}
			TryGetMeal(goodsId, out CookDef meal);
			Take(goodsId, 1);
			State.Satiety += meal.Satiety;
			State.Meals.Add(goodsId);
			foreach (string resident in companions)
			{
				ResidentOf(resident).MealDay = Day;
				AddAffinity(resident, MealSharePoints(resident, goodsId));
			}
			NotifyChanged();
			return HomesteadResult.Success;
		}

		// 던전 시작에 부름. 먹은 음식들의 요리법 (버프), 비우고 포만감도 0
		public List<CookDef> EatMeals()
		{
			List<CookDef> eaten = new List<CookDef>();
			foreach (string goodsId in State.Meals)
			{
				TryGetMeal(goodsId, out CookDef meal);
				eaten.Add(meal);
			}
			State.Meals.Clear();
			State.Satiety = 0;
			NotifyChanged();
			return eaten;
		}
	}
}
