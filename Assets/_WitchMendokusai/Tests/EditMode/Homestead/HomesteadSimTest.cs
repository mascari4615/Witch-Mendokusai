using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai.Tests
{
	public class HomesteadSimTest
	{
		[Test]
		public void Catalog_has_no_broken_links()
		{
			List<string> problems = HomesteadCatalogCheck.Run(HomesteadTestKit.LoadCatalog());
			Assert.That(problems, Is.Empty, string.Join("\n", problems));
		}

		[Test]
		public void Catalog_check_reports_a_broken_link()
		{
			HomesteadCatalog catalog = HomesteadTestKit.LoadCatalog();
			catalog.Crops[0].Seed = "없는 씨앗";
			Assert.That(HomesteadCatalogCheck.Run(catalog), Is.Not.Empty);
		}

		// ---- 밭

		[Test]
		public void Crop_grows_while_away_and_never_dies()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("seed_turnip", 1);
			sim.Till(0);
			Assert.That(sim.Plant(0, "turnip").Ok);
			sim.AdvanceMinutes(239);
			Assert.That(sim.PhaseOf(sim.State.Plots[0]), Is.EqualTo(PlotPhase.Growing));
			sim.AdvanceMinutes(1);
			Assert.That(sim.PhaseOf(sim.State.Plots[0]), Is.EqualTo(PlotPhase.Ripe));
			sim.AdvanceMinutes(100000);
			Assert.That(sim.PhaseOf(sim.State.Plots[0]), Is.EqualTo(PlotPhase.Ripe));
			Assert.That(sim.Harvest(0, 3).Ok);
			Assert.That(sim.Count("turnip"), Is.GreaterThan(0));
		}

		[Test]
		public void Water_speeds_up_only_while_wet()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("seed_pumpkin", 1);
			sim.Till(0);
			sim.Plant(0, "pumpkin");
			sim.Water(0);
			sim.AdvanceMinutes(720);
			Assert.That(sim.State.Plots[0].Growth, Is.EqualTo(900f).Within(0.01f), "젖은 720분은 1.5배라 1080, 900에서 익음");
		}

		[Test]
		public void Water_boundary_is_split_inside_one_step()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("seed_moonbean", 1);
			sim.Till(0);
			sim.Plant(0, "moonbean");
			sim.State.Plots[0].WetUntil = 100;
			sim.AdvanceMinutes(300);
			Assert.That(sim.State.Plots[0].Growth, Is.EqualTo(350f).Within(0.01f));
		}

		[Test]
		public void Refused_plant_changes_nothing()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Till(0);
			Assert.That(sim.Plant(0, "turnip").Failure, Is.EqualTo(HomesteadFailure.NotEnoughGoods));
			Assert.That(sim.State.Plots[0].Crop, Is.Empty);
		}

		[Test]
		public void Regrowing_crop_stays_planted()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("seed_tomato", 1);
			sim.Till(0);
			sim.Plant(0, "tomato");
			sim.AdvanceMinutes(540);
			sim.Harvest(0, 0);
			Assert.That(sim.PhaseOf(sim.State.Plots[0]), Is.EqualTo(PlotPhase.Growing));
			sim.AdvanceMinutes(240);
			Assert.That(sim.PhaseOf(sim.State.Plots[0]), Is.EqualTo(PlotPhase.Ripe));
		}

		// ---- 값

		[Test]
		public void Cost_takes_store_first_then_dungeon_bag()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			sim.Give("wood", 5);
			purse.Bag[0] = 5;
			sim.Give("stone", 4);
			Assert.That(sim.Count("wood"), Is.EqualTo(10));
			Assert.That(sim.StartBuild("farm").Ok);
			Assert.That(sim.StoredCount("wood"), Is.EqualTo(0));
			Assert.That(purse.Bag[0], Is.EqualTo(2));
		}

		[Test]
		public void Unaffordable_build_takes_nothing()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("wood", 8);
			Assert.That(sim.StartBuild("farm").Failure, Is.EqualTo(HomesteadFailure.NotEnoughGoods));
			Assert.That(sim.StoredCount("wood"), Is.EqualTo(8));
			Assert.That(sim.State.Works, Is.Empty);
		}

		// ---- 마을

		[Test]
		public void Expedition_finishes_work_and_unveil_raises_level()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			sim.TryGetNextLevel("farm", out BuildingLevelDef level);
			HomesteadTestKit.Afford(sim, purse, level.Cost);
			sim.StartBuild("farm");
			Assert.That(sim.Unveil("farm").Failure, Is.EqualTo(HomesteadFailure.NotReady));
			sim.NotifyExpedition();
			Assert.That(sim.IsBuilt("farm"), Is.False, "가림막을 걷기 전에는 안 선 것");
			int plots = sim.State.Plots.Count;
			Assert.That(sim.Unveil("farm").Ok);
			Assert.That(sim.State.Plots.Count, Is.EqualTo(plots + sim.Catalog.Tuning.PlotsPerFarmLevel));
		}

		[Test]
		public void Building_with_resident_opens_only_when_both_are_there()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "training");
			Assert.That(sim.IsBuilt("training"));
			Assert.That(sim.IsOpen("training"), Is.False);
			RecruitDef favor = sim.Catalog.Get<ResidentDef>("r_training").Recruits.Find(recruit => recruit.Kind == RecruitKind.Favor);
			HomesteadTestKit.Afford(sim, purse, favor.Cost);
			Assert.That(sim.PayFavor("r_training", favor).Ok);
			Assert.That(sim.IsOpen("training"));
		}

		[Test]
		public void Materials_are_not_sold_so_shop_goods_cannot_be_flipped()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.Give("gold_bar", 1);
			Assert.That(sim.Sell("gold_bar", 1).Failure, Is.EqualTo(HomesteadFailure.Locked));
			foreach (RecipeDef recipe in sim.Catalog.Recipes)
			{
				GoodsDef made = sim.Catalog.Get<GoodsDef>(recipe.Output);
				if (HomesteadSim.CanSell(made) == false)
				{
					continue;
				}
				// 팔 수 있는 것은 밭, 물, 동물에서 난 것이 하나는 들어감
				bool needsHands = false;
				foreach (string input in recipe.Inputs.Keys)
				{
					needsHands |= sim.Catalog.Get<GoodsDef>(input).Kind != GoodsKind.Material;
				}
				Assert.That(needsHands, recipe.Id);
			}
		}

		[Test]
		public void Resting_works_once_per_calendar_day_and_always_turns_the_day()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			long day = sim.Day;
			Assert.That(sim.Rest(3, 60).Ok);
			Assert.That(sim.Day, Is.EqualTo(day + 1));
			Assert.That(sim.Rest(3, 60).Failure, Is.EqualTo(HomesteadFailure.AlreadyDone));
			Assert.That(sim.Rest(4, 60).Ok);
		}

		[Test]
		public void Unknown_names_in_a_save_are_dropped_and_the_rest_stays()
		{
			HomesteadState state = new();
			state.Store["wood"] = 5;
			state.Store["gone"] = 3;
			state.Placed.Add(new PlacedFurniture { Uid = 1, Id = "gone" });
			state.Plots.Add(new PlotState { Crop = "gone", Tilled = true });
			state.Worn[CostumeSlot.Hat] = "gone";
			HomesteadCatalog catalog = HomesteadTestKit.LoadCatalog();
			Assert.That(HomesteadRepair.DropUnknown(state, catalog).Count, Is.EqualTo(4));
			Assert.That(state.Store["wood"], Is.EqualTo(5));
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _, state: state);
			sim.AdvanceMinutes(600);
			Assert.That(sim.State.Plots[0].Tilled);
		}

		[Test]
		public void Building_the_shop_reveals_its_resident()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "shop");
			Assert.That(sim.IsOpen("shop"));
		}

		[Test]
		public void Town_hall_needs_only_materials()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			while (sim.TryGetNextTownHall(out TownHallDef next))
			{
				HomesteadTestKit.Afford(sim, purse, next.Cost);
				Assert.That(sim.UpgradeTownHall().Ok, next.Name);
			}
			Assert.That(sim.State.TownHall, Is.EqualTo(sim.Catalog.TownHalls.Count));
			Assert.That(sim.GuildLevel, Is.GreaterThan(1), "승급 보상 경험치");
		}

		[Test]
		public void Every_resident_has_a_path_besides_guild_level()
		{
			foreach (ResidentDef resident in HomesteadTestKit.LoadCatalog().Residents)
			{
				Assert.That(resident.Recruits.Exists(recruit => recruit.Kind != RecruitKind.GuildLevel), resident.Id);
			}
		}

		[Test]
		public void Requests_fill_once_a_day_and_keep_waiting()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.RefreshRequests();
			Assert.That(sim.State.Requests.Count, Is.EqualTo(sim.RequestSlotCount));
			int uid = sim.State.Requests[0].Uid;
			sim.AdvanceMinutes(sim.Catalog.Tuning.MinutesPerDay * 30);
			sim.RefreshRequests();
			Assert.That(sim.State.Requests.Exists(request => request.Uid == uid), "기한 없음");
		}

		[Test]
		public void Gift_is_once_a_day_per_resident()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "shop");
			sim.Give("honey", 3);
			Assert.That(sim.Gift("r_shop", "honey").Ok);
			Assert.That(sim.Gift("r_shop", "honey").Failure, Is.EqualTo(HomesteadFailure.DailyLimit));
			sim.AdvanceMinutes(sim.Catalog.Tuning.MinutesPerDay);
			Assert.That(sim.Gift("r_shop", "honey").Ok);
			Assert.That(sim.AffinityStep("r_shop"), Is.GreaterThan(0));
		}

		// ---- 일

		[Test]
		public void Job_stops_at_cap_without_losing_anything()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "workshop");
			Assert.That(sim.Assign("j_wood", 4).Ok);
			sim.AdvanceMinutes(100000);
			int cap = sim.JobCap(sim.Catalog.Get<JobDef>("j_wood"));
			Assert.That(sim.CollectJob("j_wood"), Is.EqualTo(cap));
			Assert.That(sim.CollectJob("j_wood"), Is.EqualTo(0));
		}

		[Test]
		public void One_doll_does_one_job()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "workshop");
			HomesteadTestKit.BuildNow(sim, purse, "dock");
			sim.Assign("j_wood", 4);
			sim.Assign("j_fish", 4);
			Assert.That(sim.IsStaffed("j_wood"), Is.False);
			Assert.That(sim.JobOf(4), Is.EqualTo("j_fish"));
		}

		[Test]
		public void Watering_job_keeps_every_plot_wet()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "farm");
			sim.Assign("j_water", 0);
			sim.Till(0);
			Assert.That(sim.IsWet(sim.State.Plots[0]));
		}

		// ---- 박물관과 유물

		[Test]
		public void Donation_is_once_per_thing_and_milestones_come_in_order()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "museum");
			foreach (string goods in new[] { "turnip", "potato", "carrot" })
			{
				sim.Give(goods, 2);
				Assert.That(sim.Donate(goods).Ok);
			}
			Assert.That(sim.Donate("turnip").Failure, Is.EqualTo(HomesteadFailure.AlreadyDone));
			Assert.That(sim.ClaimMilestone("plants", out RewardDef _).Ok);
			Assert.That(sim.OwnedCount("plant_pot"), Is.EqualTo(1));
			Assert.That(sim.ClaimMilestone("plants", out RewardDef _).Ok, Is.False);
		}

		[Test]
		public void Wrong_brush_never_breaks_a_relic()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "museum");
			sim.State.DirtyRelics = 1;
			sim.BeginRestore();
			RelicDef relic = sim.Catalog.Get<RelicDef>(sim.State.Restoring.Relic);
			sim.Clean((relic.Grime[0] + 1) % 3, out bool matched, out bool _);
			Assert.That(matched, Is.False);
			bool finished = false;
			foreach (int tool in relic.Grime)
			{
				sim.Clean(tool, out matched, out finished);
				Assert.That(matched);
			}
			Assert.That(finished);
			Assert.That(sim.Count(relic.Goods), Is.EqualTo(1));
		}

		[Test]
		public void All_relics_show_up_without_a_long_tail()
		{
			List<int> tries = new();
			for (int seed = 0; seed < 30; seed++)
			{
				HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse, seed);
				HomesteadTestKit.BuildNow(sim, purse, "museum");
				int count = 0;
				while (sim.Catalog.Relics.Exists(relic => sim.IsKnown(relic.Goods) == false))
				{
					sim.State.DirtyRelics = 1;
					sim.BeginRestore();
					foreach (int tool in sim.Catalog.Get<RelicDef>(sim.State.Restoring.Relic).Grime)
					{
						sim.Clean(tool, out bool _, out bool _);
					}
					count++;
					Assert.That(count, Is.LessThan(200));
				}
				tries.Add(count);
			}
			tries.Sort();
			Assert.That(tries[tries.Count / 2], Is.LessThan(45), "열다섯 점을 다 보는 데 걸린 손질 수의 가운데 값");
		}

		// ---- 갱도

		[Test]
		public void Every_floor_can_be_passed_with_the_first_pickaxe()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.State.MineDeepest = sim.MineMaxDepth;
			foreach (int depth in sim.LiftStops())
			{
				MineRun run = sim.EnterMine(depth);
				bool reachable = run.PassageOpen;
				foreach (MineNode node in run.Nodes)
				{
					reachable |= node.HidesPassage && node.Def.Tier == 0;
				}
				Assert.That(reachable, $"깊이 {depth}");
			}
		}

		[Test]
		public void Weak_pickaxe_spends_no_lantern()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.State.MineDeepest = 30;
			MineRun run = sim.EnterMine(30);
			for (int i = 0; i < run.Nodes.Count; i++)
			{
				if (run.Nodes[i].Def.Tier == 0)
				{
					continue;
				}
				int lantern = run.Lantern;
				Assert.That(run.Strike(i, 1f).Result.Failure, Is.EqualTo(HomesteadFailure.ToolTooWeak));
				Assert.That(run.Lantern, Is.EqualTo(lantern));
			}
		}

		[Test]
		public void Fish_pity_guarantees_rare_fish_at_threshold_and_resets()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _, seed: 7);
			sim.State.Tools[ToolKind.Rod] = 2;
			sim.State.FishPity = sim.Catalog.Tuning.FishPityThreshold - 1;
			FishDef picked = sim.PickFish("pond", 22, 0);
			Assert.That(sim.IsRareFish(picked), Is.True, "천장 도달 시 희귀 어종 확정");
			Assert.That(sim.State.FishPity, Is.EqualTo(0), "희귀 확정 뒤 천장 카운터 초기화");
		}

		[Test]
		public void Completion_report_aggregates_five_axes_into_percent()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			HomesteadCompletion start = sim.GetCompletion();
			Assert.That(start.Percent, Is.GreaterThan(0f).And.LessThan(20f));
			sim.State.TownHall = sim.Catalog.TownHalls.Count;
			sim.State.GuildExp = sim.Catalog.Tuning.GuildSteps[sim.Catalog.Tuning.GuildSteps.Count - 1];
			foreach (WingDef wing in sim.Catalog.Wings)
			{
				foreach (GoodsDef exhibit in sim.ExhibitsOf(wing))
				{
					if (sim.State.Donated.Contains(exhibit.Id) == false)
					{
						sim.State.Donated.Add(exhibit.Id);
					}
				}
			}
			foreach (ResidentDef resident in sim.Catalog.Residents)
			{
				sim.State.Residents[resident.Id] = new ResidentState
				{
					Arrived = true,
					Affinity = resident.AffinitySteps[resident.AffinitySteps.Count - 1],
				};
			}
			foreach (CostumeDef costume in sim.Catalog.Costumes)
			{
				sim.State.OwnedCostumes.Add(costume.Id);
			}
			HomesteadCompletion full = sim.GetCompletion();
			Assert.That(full.Percent, Is.EqualTo(100f));
		}

		[Test]
		public void Catch_up_discount_applies_only_to_earlier_town_hall_buildings()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			CostDef baseCost = sim.EffectiveBuildCost("workshop");
			sim.State.TownHall = 2;
			CostDef discounted = sim.EffectiveBuildCost("workshop");
			Assert.That(discounted.Nyang, Is.LessThan(baseCost.Nyang));
			Assert.That(discounted.Goods["wood"], Is.LessThan(baseCost.Goods["wood"]));
			Assert.That(sim.TownHallRareBonus, Is.EqualTo(sim.Catalog.Tuning.TownHallRareBonusPerTier).Within(0.0001f));
		}

		[Test]
		public void Hive_fills_after_configured_expedition_runs()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.Afford(sim, purse, sim.Catalog.Get<PlaceableDef>(HomesteadSim.HIVE).Cost);
			Assert.That(sim.Put(HomesteadSim.HIVE, -22, -11, 0, out PlacedPiece hive).Ok, Is.True);
			Assert.That(sim.IsHiveFull(hive), Is.False);
			sim.NotifyExpedition();
			Assert.That(sim.IsHiveFull(hive), Is.False);
			sim.NotifyExpedition();
			Assert.That(sim.IsHiveFull(hive), Is.True);
		}

		[Test]
		public void Deliverable_request_count_reflects_inventory()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.RefreshRequests();
			Assert.That(sim.State.Requests.Count, Is.GreaterThan(0));
			Assert.That(sim.DeliverableRequestCount(), Is.EqualTo(0));
			RequestState first = sim.State.Requests[0];
			sim.State.Store[first.Goods] = first.Amount;
			Assert.That(sim.CanDeliver(first), Is.True);
			Assert.That(sim.DeliverableRequestCount(), Is.GreaterThanOrEqualTo(1));
		}

		[Test]
		public void Costume_preset_saves_and_restores_worn_outfit()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.AddCostume("hat_ribbon");
			sim.AddCostume("outfit_violet");
			Assert.That(sim.Wear("hat_ribbon").Ok, Is.True);
			Assert.That(sim.Wear("outfit_violet").Ok, Is.True);
			Assert.That(sim.SaveCostumePreset(0).Ok, Is.True);
			Assert.That(sim.HasCostumePreset(0), Is.True);
			Assert.That(sim.Wear("hat_ribbon").Ok, Is.True);
			Assert.That(sim.WornIn(CostumeSlot.Hat), Is.Empty);
			Assert.That(sim.ApplyCostumePreset(0).Ok, Is.True);
			Assert.That(sim.WornIn(CostumeSlot.Hat), Is.EqualTo("hat_ribbon"));
			Assert.That(sim.WornIn(CostumeSlot.Outfit), Is.EqualTo("outfit_violet"));
			Assert.That(sim.SaveCostumePreset(sim.Catalog.Tuning.CostumePresetSlots).Failure, Is.EqualTo(HomesteadFailure.NoRoom));
		}

		[Test]
		public void Room_recognition_returns_name_and_reason()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			Assert.That(sim.CurrentRoom.IsRecognized, Is.False);
			Assert.That(sim.CurrentRoom.Reason, Is.Not.Empty);
			sim.AddFurniture("wood_table", 1);
			sim.AddFurniture("wood_chair", 1);
			Assert.That(sim.Place("wood_table", 0f, 0f, 0f, out PlacedFurniture _).Ok, Is.True);
			Assert.That(sim.Place("wood_chair", 1.5f, 0f, 0f, out PlacedFurniture _).Ok, Is.True);
			RoomRecognition room = sim.CurrentRoom;
			Assert.That(room.IsRecognized, Is.True);
			Assert.That(room.Name, Is.EqualTo("따뜻한 거실"));
			Assert.That(room.BonusComfort, Is.GreaterThan(0));
			Assert.That(sim.Comfort, Is.EqualTo(RoomRules.Comfort(sim.Catalog, sim.State.Placed) + room.BonusComfort));
		}

		[Test]
		public void Guild_return_bonus_unlocks_at_configured_level()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			Assert.That(sim.GuildReturnBonusMaterials, Is.EqualTo(0));
			int targetIdx = sim.Catalog.Tuning.GuildReturnBonusLevel - 1;
			sim.State.GuildExp = sim.Catalog.Tuning.GuildSteps[targetIdx];
			Assert.That(sim.GuildReturnBonusMaterials, Is.EqualTo(sim.Catalog.Tuning.GuildReturnBonusAmount));
		}

		[Test]
		public void Relic_fragments_assemble_into_dirty_relic_at_four()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.AddRelicFragments(3);
			Assert.That(sim.CanAssembleRelic().Ok, Is.False);
			sim.AddRelicFragments(1);
			Assert.That(sim.AssembleRelic().Ok, Is.True);
			Assert.That(sim.State.RelicFragments, Is.EqualTo(0));
			Assert.That(sim.State.DirtyRelics, Is.EqualTo(1));
		}

		[Test]
		public void Effective_minutes_per_day_scales_with_day_length_setting()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			Assert.That(sim.EffectiveMinutesPerDay, Is.EqualTo(sim.Catalog.Tuning.MinutesPerDay));
			sim.Catalog.Tuning.DayLengthScale = 1.5f;
			Assert.That(sim.EffectiveMinutesPerDay, Is.EqualTo((int)(sim.Catalog.Tuning.MinutesPerDay * 1.5f)));
		}

		[Test]
		public void First_experiences_trigger_once_for_fish_cook_and_request()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			List<string> fired = new List<string>();
			sim.FirstExperienceReached += fired.Add;

			FishDef fish = sim.Catalog.Fishes[0];
			sim.Land(fish, false, out _);
			sim.Land(fish, false, out _);
			Assert.That(sim.HasFirstExperience(HomesteadSim.FIRST_FISH), Is.True);

			CookDef cook = sim.Catalog.Cooks[0];
			foreach (KeyValuePair<string, int> pair in cook.Inputs)
			{
				sim.State.Store[pair.Key] = pair.Value * 2;
			}
			Assert.That(sim.Cook(cook.Id, false).Ok, Is.True);
			Assert.That(sim.HasFirstExperience(HomesteadSim.FIRST_COOK), Is.True);

			sim.RefreshRequests();
			RequestState request = sim.State.Requests[0];
			sim.State.Store[request.Goods] = request.Amount;
			Assert.That(sim.Deliver(request.Uid).Ok, Is.True);
			Assert.That(sim.HasFirstExperience(HomesteadSim.FIRST_REQUEST), Is.True);
			Assert.That(fired, Is.EqualTo(new[] { HomesteadSim.FIRST_FISH, HomesteadSim.FIRST_COOK, HomesteadSim.FIRST_REQUEST }));
		}

		[Test]
		public void Expedition_seed_grant_includes_guild_return_bonus()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _, seed: 5);
			sim.Catalog.Tuning.ExpeditionSeedChance = 1f;
			int targetIdx = sim.Catalog.Tuning.GuildReturnBonusLevel - 1;
			sim.State.GuildExp = sim.Catalog.Tuning.GuildSteps[targetIdx];
			int seedsBefore = TotalSeeds(sim);
			sim.NotifyExpedition();
			Assert.That(TotalSeeds(sim) - seedsBefore, Is.EqualTo(1 + sim.GuildReturnBonusMaterials));
		}

		private static int TotalSeeds(HomesteadSim sim)
		{
			int sum = 0;
			foreach (CropDef crop in sim.Catalog.Crops)
			{
				sum += sim.Count(crop.Seed);
			}
			return sum;
		}

		// ---- 집

		[Test]
		public void Furniture_cannot_overlap_on_the_same_layer()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.AddFurniture("wood_table", 2);
			sim.AddFurniture("round_rug", 1);
			Assert.That(sim.Place("wood_table", 0f, 0f, 0f, out PlacedFurniture _).Ok);
			Assert.That(sim.Place("wood_table", 1f, 0.3f, 30f, out PlacedFurniture _).Failure, Is.EqualTo(HomesteadFailure.Blocked));
			Assert.That(sim.Place("round_rug", 0f, 0f, 0f, out PlacedFurniture _).Ok, "깔개는 다른 층");
			Assert.That(sim.Place("wood_table", 2.8f, 0f, 0f, out PlacedFurniture _).Failure, Is.EqualTo(HomesteadFailure.NoRoom), "벽 밖");
		}

		[Test]
		public void Touching_furniture_is_allowed_and_overlap_is_symmetric()
		{
			HomesteadCatalog catalog = HomesteadTestKit.LoadCatalog();
			FurnitureDef chair = catalog.Get<FurnitureDef>("wood_chair");
			FurnitureDef bed = catalog.Get<FurnitureDef>("wood_bed");
			Assert.That(RoomRules.Overlaps(chair, 0f, 0f, 0f, chair, 0.6f, 0f, 0f), Is.False);
			Random random = new(3);
			for (int i = 0; i < 500; i++)
			{
				float x = (float)random.NextDouble() * 3f - 1.5f;
				float z = (float)random.NextDouble() * 3f - 1.5f;
				float yaw = (float)random.NextDouble() * 360f;
				Assert.That(RoomRules.Overlaps(chair, 0f, 0f, 0f, bed, x, z, yaw), Is.EqualTo(RoomRules.Overlaps(bed, x, z, yaw, chair, 0f, 0f, 0f)));
				Assert.That(RoomRules.Overlaps(chair, 0f, 0f, 0f, bed, x, z, yaw), Is.EqualTo(SampledOverlap(chair, bed, x, z, yaw)), $"{x} {z} {yaw}");
			}
		}

		// 촘촘한 점으로 직접 센 겹침. 분리축 식의 반례 찾기
		private static bool SampledOverlap(FurnitureDef chair, FurnitureDef bed, float x, float z, float yaw)
		{
			const int STEPS = 120;
			double radians = yaw * Math.PI / 180.0;
			double cosine = Math.Cos(radians);
			double sine = Math.Sin(radians);
			float inset = 0.011f;
			for (int i = 0; i <= STEPS; i++)
			{
				for (int j = 0; j <= STEPS; j++)
				{
					double localX = (i / (double)STEPS - 0.5) * (bed.Width - inset);
					double localZ = (j / (double)STEPS - 0.5) * (bed.Depth - inset);
					// 엔진의 y 축 회전과 같은 방향
					double worldX = x + localX * cosine + localZ * sine;
					double worldZ = z - localX * sine + localZ * cosine;
					if (Math.Abs(worldX) < chair.Width / 2f && Math.Abs(worldZ) < chair.Depth / 2f)
					{
						return true;
					}
				}
			}
			return false;
		}

		[Test]
		public void Same_furniture_twice_is_worth_less_than_two_kinds()
		{
			HomesteadCatalog catalog = HomesteadTestKit.LoadCatalog();
			List<PlacedFurniture> same = new() { new() { Id = "wood_chair" }, new() { Id = "wood_chair" } };
			List<PlacedFurniture> mixed = new() { new() { Id = "wood_chair" }, new() { Id = "cushion" } };
			Assert.That(RoomRules.Comfort(catalog, mixed), Is.GreaterThan(RoomRules.Comfort(catalog, same)));
		}

		[Test]
		public void First_placement_of_a_kind_pays_guild_exp_once()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse _);
			sim.AddFurniture("cushion", 2);
			sim.Place("cushion", 0f, 0f, 0f, out PlacedFurniture first);
			int exp = sim.State.GuildExp;
			sim.PickUp(first.Uid);
			sim.Place("cushion", 0f, 0f, 0f, out PlacedFurniture _);
			Assert.That(exp, Is.EqualTo(sim.Catalog.Tuning.FirstPlaceGuildExp));
			Assert.That(sim.State.GuildExp, Is.EqualTo(exp));
		}

		// ---- 저장

		[Test]
		public void State_survives_a_save_round_trip()
		{
			HomesteadSim sim = HomesteadTestKit.MakeSim(out HomesteadTestKit.FakePurse purse);
			HomesteadTestKit.BuildNow(sim, purse, "museum");
			HomesteadTestKit.BuildNow(sim, purse, "workshop");
			sim.Give("seed_turnip", 2);
			sim.Till(0);
			sim.Plant(0, "turnip");
			sim.Assign("j_wood", 4);
			sim.AddFurniture("cushion", 1);
			sim.Place("cushion", 1f, 1f, 45f, out PlacedFurniture _);
			sim.RefreshRequests();
			string first = JsonConvert.SerializeObject(sim.State);
			HomesteadState loaded = JsonConvert.DeserializeObject<HomesteadState>(first);
			Assert.That(JsonConvert.SerializeObject(loaded), Is.EqualTo(first));
		}
	}
}
