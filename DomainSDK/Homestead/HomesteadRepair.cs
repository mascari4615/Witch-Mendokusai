using System.Collections.Generic;

namespace WitchMendokusai.DomainSDK.Homestead
{
	// 세이브 경계. 자료에서 사라진 이름을 여기서만 버림. 안쪽 규칙은 모르는 이름에서 그대로 던짐
	public static class HomesteadRepair
	{
		// 자료가 바뀐 뒤 옛 세이브를 맞춤. 이미 받은 이정표의 옷 (보상 자리가 앞으로 옮겨진 것) 과
		// 크기 기록 전에 놓인 물고기 받침 크기. 돌려줌은 새로 준 옷
		public static List<string> CatchUp(HomesteadState state, HomesteadCatalog catalog)
		{
			List<string> granted = new List<string>();
			foreach (WingDef wing in catalog.Wings)
			{
				int claimed = state.WingClaims.TryGetValue(wing.Id, out int count) ? count : 0;
				for (int i = 0; i < claimed && i < wing.Milestones.Count; i++)
				{
					foreach (string costume in wing.Milestones[i].Reward.Costumes)
					{
						if (state.OwnedCostumes.Contains(costume) == false)
						{
							state.OwnedCostumes.Add(costume);
							granted.Add(costume);
						}
					}
				}
			}
			foreach (string goodsId in state.Donated)
			{
				if (catalog.Get<GoodsDef>(goodsId).Kind == GoodsKind.Fish && state.ExhibitSizes.ContainsKey(goodsId) == false)
				{
					state.ExhibitSizes[goodsId] = state.FishRecords.TryGetValue(FishOf(catalog, goodsId), out FishRecord record) ? record.BestSize : 0f;
				}
			}
			return granted;
		}

		// 물고기 물건의 물고기 id. 물고기가 아니거나 짝이 없으면 던짐
		public static string FishOf(HomesteadCatalog catalog, string goodsId)
		{
			foreach (FishDef fish in catalog.Fishes)
			{
				if (fish.Goods == goodsId)
				{
					return fish.Id;
				}
			}
			throw new System.ArgumentException($"물고기가 아닌 물건 {goodsId}");
		}

		public static List<string> DropUnknown(HomesteadState state, HomesteadCatalog catalog)
		{
			List<string> dropped = new List<string>();
			DropKeys<GoodsDef>(state.Store, catalog, dropped);
			DropItems<GoodsDef>(state.Known, catalog, dropped);
			DropItems<GoodsDef>(state.Donated, catalog, dropped);
			DropItems<ConstellationDef>(state.Constellations, catalog, dropped);
			DropKeys<BuildingDef>(state.Buildings, catalog, dropped);
			DropKeys<ResidentDef>(state.Residents, catalog, dropped);
			foreach (ResidentState resident in state.Residents.Values)
			{
				DropItems<GoodsDef>(resident.KnownGifts, catalog, dropped);
			}
			DropKeys<FurnitureDef>(state.OwnedFurniture, catalog, dropped);
			DropItems<CostumeDef>(state.OwnedCostumes, catalog, dropped);
			foreach (Dictionary<CostumeSlot, string> preset in state.CostumePresets.Values)
			{
				List<CostumeSlot> badSlots = new List<CostumeSlot>();
				foreach (KeyValuePair<CostumeSlot, string> pair in preset)
				{
					if (catalog.TryGet<CostumeDef>(pair.Value, out CostumeDef _) == false)
					{
						badSlots.Add(pair.Key);
						dropped.Add(pair.Value);
					}
				}
				foreach (CostumeSlot slot in badSlots)
				{
					preset.Remove(slot);
				}
			}
			DropKeys<JobDef>(state.Jobs, catalog, dropped);
			DropKeys<FishDef>(state.FishRecords, catalog, dropped);
			DropKeys<GoodsDef>(state.ExhibitSizes, catalog, dropped);
			Drop<BuildingDef, WorkState>(state.Works, work => work.Building, catalog, dropped);
			Drop<FurnitureDef, PlacedFurniture>(state.Placed, piece => piece.Id, catalog, dropped);
			Drop<PlaceableDef, PlacedPiece>(state.Village, piece => piece.Id, catalog, dropped);
			Drop<AnimalDef, AnimalState>(state.Animals, animal => animal.Id, catalog, dropped);
			Drop<RecipeDef, CraftState>(state.Crafts, craft => craft.Recipe, catalog, dropped);
			Drop<RequestDef, RequestState>(state.Requests, request => request.Template, catalog, dropped);
			Drop<GoodsDef, RequestState>(state.Requests, request => request.Goods, catalog, dropped);
			foreach (PlotState plot in state.Plots)
			{
				if (plot.Crop.Length > 0 && catalog.TryGet<CropDef>(plot.Crop, out CropDef _) == false)
				{
					dropped.Add(plot.Crop);
					plot.Crop = string.Empty;
					plot.Growth = 0f;
					plot.Harvests = 0;
					plot.Stock = 0;
				}
			}
			foreach (CostumeSlot slot in new List<CostumeSlot>(state.Worn.Keys))
			{
				if (catalog.TryGet<CostumeDef>(state.Worn[slot], out CostumeDef _) == false)
				{
					dropped.Add(state.Worn[slot]);
					state.Worn.Remove(slot);
				}
			}
			if (state.Restoring != null && catalog.TryGet<RelicDef>(state.Restoring.Relic, out RelicDef _) == false)
			{
				dropped.Add(state.Restoring.Relic);
				state.Restoring = null;
			}
			Drop<FamiliarDef, FamiliarState>(state.Familiars, familiar => familiar.Id, catalog, dropped);
			if (state.FamiliarWith.Length > 0 && state.Familiars.Exists(familiar => familiar.Id == state.FamiliarWith) == false)
			{
				dropped.Add(state.FamiliarWith);
				state.FamiliarWith = string.Empty;
			}
			// 옛 식탁 한 칸은 먹은 음식으로 옮김. 요리법이 자료에서 빠진 음식은 먹지 않고 비움
			if (state.Meal.Length > 0)
			{
				state.Meals.Add(state.Meal);
				state.Meal = string.Empty;
			}
			// 선반 물약과 처방 노트도 자료에 있는 솥 물약만
			if (state.Potion.Length > 0 && catalog.Brews.Exists(brew => brew.Output == state.Potion) == false)
			{
				dropped.Add(state.Potion);
				state.Potion = string.Empty;
			}
			DropKeys<BrewDef>(state.BrewNotes, catalog, dropped);
			// 노트 재료가 솥 재료에서 빠졌으면 그 노트는 버림 (다시 솥에서 찾으면 새로 적힘)
			foreach (string brewId in new List<string>(state.BrewNotes.Keys))
			{
				foreach (string goodsId in state.BrewNotes[brewId].Inputs.Keys)
				{
					if (catalog.TryGet(goodsId, out BrewIngredientDef _) == false)
					{
						state.BrewNotes.Remove(brewId);
						dropped.Add(brewId);
						break;
					}
				}
			}
			foreach (string meal in new List<string>(state.Meals))
			{
				if (catalog.Cooks.Exists(cook => cook.Output == meal) == false)
				{
					dropped.Add(meal);
					state.Meals.Remove(meal);
				}
			}
			// 자료에서 빠진 주문은 잊음
			dropped.AddRange(state.Spells.FindAll(spell => catalog.TryGet<SpellDef>(spell, out SpellDef _) == false));
			state.Spells.RemoveAll(spell => catalog.TryGet<SpellDef>(spell, out SpellDef _) == false);
			if (state.Omen.Length > 0 && catalog.TryGet<ConstellationDef>(state.Omen, out ConstellationDef _) == false)
			{
				dropped.Add(state.Omen);
				state.Omen = string.Empty;
			}
			return dropped;
		}

		private static void DropKeys<T>(System.Collections.IDictionary map, HomesteadCatalog catalog, List<string> dropped) where T : HomesteadDef
		{
			List<string> gone = new List<string>();
			foreach (string key in map.Keys)
			{
				if (catalog.TryGet<T>(key, out T _) == false)
				{
					gone.Add(key);
				}
			}
			foreach (string key in gone)
			{
				map.Remove(key);
			}
			dropped.AddRange(gone);
		}

		private static void DropItems<T>(List<string> ids, HomesteadCatalog catalog, List<string> dropped) where T : HomesteadDef
		{
			Drop<T, string>(ids, id => id, catalog, dropped);
		}

		private static void Drop<T, TItem>(List<TItem> items, System.Func<TItem, string> idOf, HomesteadCatalog catalog, List<string> dropped) where T : HomesteadDef
		{
			for (int i = items.Count - 1; i >= 0; i--)
			{
				string id = idOf(items[i]);
				if (catalog.TryGet<T>(id, out T _) == false)
				{
					dropped.Add(id);
					items.RemoveAt(i);
				}
			}
		}
	}
}
