using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 만들고 사고파는 자리. 집 제작대, 마을 공작소, 상점
	public enum StorePlace
	{
		Bench = 0,
		Workshop = 1,
		Shop = 2,
	}

	// 창고, 가공, 가구. 자리마다 보이는 갈래와 나는 물건이 다름
	public sealed class StorePage : HomesteadPage
	{
		private const string TAB_STORE = "창고";
		private const string TAB_CRAFT = "재료";
		private const string TAB_FURNITURE = "가구";
		private const string TAB_HOUSE = "집";
		private const string HOUSE_ID = "house";
		private const int SELL_TEN = 10;
		private const string COLLECT_ID = "collect";

		private static readonly string[] BENCH_TABS = { TAB_CRAFT, TAB_FURNITURE, TAB_STORE, TAB_HOUSE };
		private static readonly string[] WORKSHOP_TABS = { TAB_CRAFT, TAB_FURNITURE };
		private static readonly string[] SHOP_TABS = { TAB_STORE, TAB_FURNITURE };

		private readonly StorePlace place;

		public StorePage(HomesteadManager manager, StorePlace place) : base(manager) => this.place = place;

		public override string Title => place == StorePlace.Bench ? "제작대" : place == StorePlace.Shop ? "상점" : "공작소";
		protected override string IconKey => place == StorePlace.Shop ? HomesteadSim.SHOP : HomesteadSim.WORKSHOP;
		public override IReadOnlyList<string> Tabs => place == StorePlace.Bench ? BENCH_TABS : place == StorePlace.Shop ? SHOP_TABS : WORKSHOP_TABS;
		public override bool IsGrid(int tab) => Tabs[tab] != TAB_CRAFT && Tabs[tab] != TAB_HOUSE;
		public override string Status => place == StorePlace.Workshop && Sim.CraftSlots > 0 ? $"가공 {Sim.BusyCrafts} / {Sim.CraftSlots}" : string.Empty;
		public override Sprite TabIcon(int tab) => Art.Icon(Tabs[tab] switch
		{
			TAB_STORE => "props",
			TAB_CRAFT => HomesteadSim.WORKSHOP,
			TAB_FURNITURE => "wood_chair",
			_ => HOUSE_ID,
		});
		public override string EmptyText(int tab) => Tabs[tab] == TAB_STORE ? "창고가 비었습니다." : string.Empty;

		private string Source => place == StorePlace.Bench ? HomesteadSim.BENCH : place == StorePlace.Shop ? HomesteadSim.SHOP : HomesteadSim.WORKSHOP;

		public override List<HomesteadEntry> Entries(int tab)
		{
			List<HomesteadEntry> entries = new();
			switch (Tabs[tab])
			{
				case TAB_STORE:
					foreach (GoodsDef goods in Catalog.Goods)
					{
						if (Sim.StoredCount(goods.Id) > 0)
							entries.Add(GoodsEntry(goods));
					}
					break;
				case TAB_CRAFT:
					if (place == StorePlace.Workshop)
						entries.Add(CollectEntry());
					foreach (RecipeDef recipe in Catalog.Recipes)
					{
						if (recipe.Building == Source)
							entries.Add(RecipeEntry(recipe));
					}
					break;
				case TAB_HOUSE:
					entries.Add(HouseEntry());
					break;
				default:
					foreach (FurnitureDef furniture in Catalog.Furniture)
					{
						// 보상으로만 얻는 것은 집 제작대 목록에 같이 보임
						if (furniture.Source == Source || (place == StorePlace.Bench && furniture.Source == HomesteadSim.REWARD_ONLY))
							entries.Add(FurnitureEntry(furniture));
					}
					break;
			}
			return entries;
		}

		// 집 넓히기. 길드, 회관과 상관없음
		private HomesteadEntry HouseEntry()
		{
			return new HomesteadEntry
			{
				Id = HOUSE_ID,
				Icon = Art.Icon(HOUSE_ID),
				Name = Sim.HouseTier.Name,
				IsMarked = Sim.CanExpandHouse().Ok,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(HOUSE_ID), Title = Sim.HouseTier.Name, Note = $"넓이 {Sim.HouseTier.Width} x {Sim.HouseTier.Depth}, 가구 {Sim.State.Placed.Count} / {Sim.HouseTier.PieceLimit}" };
					if (Sim.TryGetNextHouseTier(out HouseTierDef next) == false)
						return detail;
					detail.Lines.Add($"다음은 {next.Name}, 넓이 {next.Width} x {next.Depth}, 가구 {next.PieceLimit}");
					AddCost(detail, next.Cost);
					AddAction(detail, "넓히기", Sim.CanExpandHouse(), () => Sim.ExpandHouse(), UiSfxEvent.LevelUp);
					return detail;
				},
			};
		}

		private HomesteadEntry GoodsEntry(GoodsDef goods)
		{
			int stored = Sim.StoredCount(goods.Id);
			return new HomesteadEntry
			{
				Id = goods.Id,
				Icon = Art.IconOf(goods),
				Name = goods.Name,
				State = stored.ToString("N0"),
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.IconOf(goods), Title = goods.Name, Note = HomesteadText.KindName(goods.Kind) };
					if (goods.Note.Length > 0)
						detail.Lines.Add(goods.Note);
					bool canSell = HomesteadSim.CanSell(goods);
					if (canSell == false)
						detail.Lines.Add("의뢰와 제작에 씁니다.");
					if (Sim.CanExhibit(goods.Id) && Sim.IsDonated(goods.Id) == false)
						detail.Lines.Add("박물관에 아직 없음");
					if (canSell)
						AddAction(detail, "하나 팔기", HomesteadResult.Success, () => Sim.Sell(goods.Id, 1), UiSfxEvent.Purchase, goods.Price);
					if (canSell && stored >= SELL_TEN)
						AddAction(detail, "열 개 팔기", HomesteadResult.Success, () => Sim.Sell(goods.Id, SELL_TEN), UiSfxEvent.Purchase, goods.Price * SELL_TEN);
					return detail;
				},
			};
		}

		private HomesteadEntry CollectEntry()
		{
			int done = Sim.ReadyBatches;
			bool isBuilt = Sim.IsBuilt(HomesteadSim.WORKSHOP);
			return new HomesteadEntry
			{
				Id = COLLECT_ID,
				Icon = Art.Icon(HomesteadSim.WORKSHOP),
				Name = "작업대",
				State = done > 0 ? $"다 된 것 {done:N0}" : string.Empty,
				IsMarked = done > 0,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(HomesteadSim.WORKSHOP), Title = "작업대", Note = "던전에 있는 동안에도 만듦" };
					HomesteadResult can = done > 0 ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotReady);
					string blockedText = isBuilt == false ? "공작소 짓기 전" : Sim.BusyCrafts > 0 ? "만드는 중" : "거둘 것 없음";
					AddAction(detail, "거두기", can, () => Done(() => Sim.CollectCrafts()), UiSfxEvent.Purchase, blockedText: blockedText);
					if (isBuilt == false)
						detail.Lines.Add("회관에서 공작소를 지으면 쓸 수 있습니다.");
					for (int i = 0; i < Sim.State.Crafts.Count; i++)
					{
						CraftState craft = Sim.State.Crafts[i];
						RecipeDef recipe = Catalog.Get<RecipeDef>(craft.Recipe);
						int ready = Sim.DoneBatches(craft);
						string left = Sim.IsCraftDone(craft) ? string.Empty : $", {HomesteadText.Minutes(Sim.CraftFinishAt(craft) - Sim.State.Minutes)} 남음";
						detail.Lines.Add($"{recipe.Name} {ready} / {craft.Batches}{left}");
						int queued = Sim.QueuedBatches(craft);
						int slot = i;
						if (queued > 0)
							AddAction(detail, $"{recipe.Name} {queued}묶음 빼기", HomesteadResult.Success, () => Done(() => Sim.CancelQueuedCraft(slot)));
					}
					return detail;
				},
			};
		}

		private HomesteadEntry RecipeEntry(RecipeDef recipe)
		{
			GoodsDef output = Catalog.Get<GoodsDef>(recipe.Output);
			bool isBench = place == StorePlace.Bench;
			bool locked = isBench == false && Sim.BuildingLevel(recipe.Building) < recipe.Level;
			return new HomesteadEntry
			{
				Id = recipe.Id,
				Icon = Art.IconOf(output),
				Name = recipe.Name,
				State = OwnedText(Sim.Count(recipe.Output)),
				IsDim = locked,
				IsMarked = Sim.CanCraft(recipe.Id).Ok,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.IconOf(output), Title = recipe.Name, Note = isBench ? $"{output.Name} {recipe.Amount}개" : $"{output.Name} {recipe.Amount}개, {HomesteadText.Minutes(recipe.Minutes)}" };
					if (locked)
						detail.Lines.Add($"공작소 {recipe.Level}단부터");
					foreach (KeyValuePair<string, int> pair in recipe.Inputs)
						AddGoods(detail, pair.Key, pair.Value);
					HomesteadResult canCraft = Sim.CanCraft(recipe.Id);
					AddAction(detail, "만들기", canCraft, () => Sim.StartCraft(recipe.Id), blockedText: isBench ? string.Empty : LevelText(canCraft, recipe.Building, recipe.Level));
					int most = Sim.MaxCraftBatches(recipe.Id);
					if (isBench == false && most > 1)
						AddAction(detail, $"{most}묶음 줄 세우기", Sim.CanCraft(recipe.Id, most), () => Sim.StartCraft(recipe.Id, most));
					int finished = Sim.ReadyBatches;
					if (isBench == false && finished > 0)
						AddAction(detail, $"다 된 {finished}묶음 거두기", HomesteadResult.Success, () => Done(() => Sim.CollectCrafts()), UiSfxEvent.Purchase);
					return detail;
				},
			};
		}

		private HomesteadEntry FurnitureEntry(FurnitureDef furniture)
		{
			int owned = Sim.OwnedCount(furniture.Id);
			bool rewardOnly = furniture.Source == HomesteadSim.REWARD_ONLY;
			return new HomesteadEntry
			{
				Id = furniture.Id,
				Icon = Art.Icon(furniture.Id),
				Name = furniture.Name,
				State = CountText(owned),
				IsDim = owned == 0 && (rewardOnly || IsTooEarly(furniture)),
				IsMarked = Sim.CanMakeFurniture(furniture.Id).Ok,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(furniture.Id), Title = furniture.Name, Note = $"{furniture.Theme} 결, 아늑함 {furniture.Comfort}, 크기 {furniture.Width} x {furniture.Depth}" };
					if (Sim.PlacedCount(furniture.Id) > 0)
						detail.Lines.Add($"{owned}개 중 {Sim.PlacedCount(furniture.Id)}개 놓음");
					if (rewardOnly)
					{
						detail.Lines.Add("박물관이나 사람에게서 얻습니다.");
						return detail;
					}
					if (IsTooEarly(furniture))
						detail.Lines.Add($"공작소 {furniture.Level}단부터");
					AddCost(detail, furniture.Cost);
					HomesteadResult canMake = Sim.CanMakeFurniture(furniture.Id);
					string blockedText = furniture.Source == HomesteadSim.WORKSHOP ? LevelText(canMake, HomesteadSim.WORKSHOP, furniture.Level) : string.Empty;
					AddAction(detail, place == StorePlace.Shop ? "사기" : "만들기", canMake, () => Sim.MakeFurniture(furniture.Id), UiSfxEvent.Purchase, blockedText: blockedText);
					return detail;
				},
			};
		}

		private bool IsTooEarly(FurnitureDef furniture) => furniture.Source == HomesteadSim.WORKSHOP && Sim.BuildingLevel(HomesteadSim.WORKSHOP) < furniture.Level;
	}
}
