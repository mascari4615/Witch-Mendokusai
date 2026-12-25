using System.Collections.Generic;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 길드 게시판의 축제 탭. 여는 조건, 준비물 칸, 열기, 오늘 축제의 인사
	public sealed partial class GuildPage
	{
		private HomesteadEntry FestivalEntry(FestivalDef festival)
		{
			bool isToday = Sim.TryGetFestivalToday(out FestivalDef today) && today.Id == festival.Id;
			bool canOpen = Sim.CanOpenFestival(festival.Id).Ok;
			bool isLocked = Sim.State.TownHall < festival.TownHall;
			return new HomesteadEntry
			{
				Id = festival.Id,
				Icon = Art.Icon(HomesteadSim.HALL),
				Name = festival.Name,
				State = StateText(festival, isToday),
				IsDim = isLocked,
				IsMarked = canOpen || (isToday && CheerableCount() > 0),
				Detail = () => FestivalDetail(festival),
			};
		}

		private string StateText(FestivalDef festival, bool isToday)
		{
			if (isToday)
				return "오늘";
			long wait = Sim.FestivalReadyDay(festival.Id) - Sim.Day;
			return wait > 0 ? $"{wait}일 뒤" : string.Empty;
		}

		private int CheerableCount() => Catalog.Residents.FindAll(resident => Sim.CanCheer(resident.Id)).Count;

		private HomesteadDetail FestivalDetail(FestivalDef festival)
		{
			FestivalState state = Sim.FestivalOf(festival.Id);
			HomesteadDetail detail = new() { Icon = Art.Icon(HomesteadSim.HALL), Title = festival.Name, Note = festival.Note };
			if (Sim.TryGetFestivalToday(out FestivalDef today) && today.Id == festival.Id)
			{
				detail.Lines.Add($"회관 앞 주민에게 말을 걸면 호감 +{festival.CheerPoints}");
				detail.Lines.Add($"남은 주민 {CheerableCount()}");
				return detail;
			}
			RewardDef reward = state.Times == 0 ? festival.FirstReward : festival.Reward;
			detail.Lines.Add($"{(state.Times == 0 ? "첫 보상" : "보상")} {HomesteadText.Reward(reward, Catalog)}");
			HomesteadResult canOpen = Sim.CanOpenFestival(festival.Id);
			AddAction(detail, "축제 열기", canOpen, () => Sim.OpenFestival(festival.Id), UiSfxEvent.LevelUp, blockedText: BlockedText(festival, canOpen));
			foreach (FestivalNeed need in Sim.FestivalNeeds(festival))
				detail.Costs.Add(new HomesteadCostLine { Icon = Art.Icon(NeedIcon(need.Kind)), Name = NeedName(need.Kind), Have = need.Now, Need = need.Need });
			for (int slot = 0; slot < festival.Slots.Count; slot++)
			{
				FestivalSlotDef def = festival.Slots[slot];
				int captured = slot;
				if (def.Optional)
					detail.Lines.Add($"{def.Name}까지 채우면 온 주민 호감 +{festival.FeastPoints}");
				AddAction(detail, $"{def.Name} 바치기 {Sim.Given(festival.Id, slot)} / {def.Amount}", Sim.CanOffer(festival.Id, slot), () => Sim.Offer(festival.Id, captured), UiSfxEvent.Purchase);
			}
			return detail;
		}

		// 규칙의 공용 사유는 축제에 맞지 않아 따로. 몇이 모자란지는 조건 칸의 붉은 수가 보임
		private string BlockedText(FestivalDef festival, HomesteadResult can) => can.Failure switch
		{
			HomesteadFailure.TownHallTooLow => $"회관 {festival.TownHall}단 필요",
			HomesteadFailure.NobodyThere => "주민 부족",
			HomesteadFailure.Locked => "마을 꾸밈 부족",
			HomesteadFailure.NotEnoughGoods => "바칠 것 부족",
			HomesteadFailure.NotReady => $"{Sim.FestivalReadyDay(festival.Id) - Sim.Day}일 뒤",
			HomesteadFailure.DailyLimit => "다른 축제 중",
			_ => string.Empty,
		};

		private static string NeedName(FestivalNeedKind kind) => kind switch
		{
			FestivalNeedKind.TownHall => "회관 단계",
			FestivalNeedKind.Residents => "온 주민",
			_ => "마을 꾸밈",
		};

		private static string NeedIcon(FestivalNeedKind kind) => kind switch
		{
			FestivalNeedKind.TownHall => HomesteadSim.HALL,
			FestivalNeedKind.Residents => "r_shop",
			_ => "flowerbed",
		};
	}
}
