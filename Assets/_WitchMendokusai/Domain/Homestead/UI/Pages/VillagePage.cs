using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 회관. 회관 키우기와 건물 공사, 도구, 마을 완성도
	public sealed class VillagePage : HomesteadPage
	{
		private const int TAB_TOOLS = 1;
		private const int TAB_COMPLETION = 2;
		private const string HALL_ID = "townhall";
		private const string COMPLETION_ICON = "guild_banner";

		private static readonly string[] TABS = { "공사", "도구", "완성도" };
		private static readonly string[] TAB_ICONS = { HALL_ID, "hoe", COMPLETION_ICON };

		public VillagePage(HomesteadManager manager) : base(manager)
		{
		}

		public override string Title => "회관";
		protected override string IconKey => HALL_ID;
		public override IReadOnlyList<string> Tabs => TABS;
		public override Sprite TabIcon(int tab) => Art.Icon(TAB_ICONS[tab]);
		public override string Status => $"공사 {Sim.BusyWorks} / {Sim.WorkSlots}";

		public override List<HomesteadEntry> Entries(int tab)
		{
			List<HomesteadEntry> entries = new();
			if (tab == TAB_TOOLS)
			{
				foreach (ToolDef tool in Catalog.Tools)
					entries.Add(ToolEntry(tool));
				return entries;
			}
			if (tab == TAB_COMPLETION)
			{
				AddCompletionEntries(entries);
				return entries;
			}
			entries.Add(HallEntry());
			foreach (BuildingDef building in Catalog.Buildings)
				entries.Add(BuildingEntry(building));
			return entries;
		}

		private HomesteadEntry HallEntry()
		{
			bool canRaise = Sim.CanUpgradeTownHall().Ok;
			return new HomesteadEntry
			{
				Id = HALL_ID,
				Icon = Art.Icon(HALL_ID),
				Name = Sim.TownHallDef(Sim.State.TownHall).Name,
				State = $"{Sim.State.TownHall}단",
				IsMarked = canRaise,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(HALL_ID), Title = Sim.TownHallDef(Sim.State.TownHall).Name };
					if (Sim.TownHallRareBonus > 0f)
						detail.Note = $"던전 희귀 재료 +{Sim.TownHallRareBonus * 100f:0.#}%";
					if (Sim.TryGetNextTownHall(out TownHallDef next) == false)
					{
						return detail;
					}
					// 한 줄에 하나씩. 다음 단에서 달라지는 것만
					TownHallDef current = Sim.TownHallDef(Sim.State.TownHall);
					detail.Lines.Add($"다음 단계: {next.Name}");
					if (next.PlotCount != current.PlotCount)
						detail.Lines.Add($"밭 {current.PlotCount}칸에서 {next.PlotCount}칸으로");
					if (next.WorkSlots != current.WorkSlots)
						detail.Lines.Add($"동시에 하는 공사 {current.WorkSlots}곳에서 {next.WorkSlots}곳으로");
					detail.Lines.Add(next.Note);
					AddCost(detail, next.Cost);
					AddAction(detail, "회관 키우기", Sim.CanUpgradeTownHall(), () => Saved(Sim.UpgradeTownHall()), UiSfxEvent.LevelUp);
					return detail;
				},
			};
		}

		// ---- 마을 완성도. 회관 건물의 수치로 읽히지 않게 따로

		private void AddCompletionEntries(List<HomesteadEntry> entries)
		{
			HomesteadCompletion completion = Sim.GetCompletion();
			entries.Add(CompletionEntry("total", COMPLETION_ICON, "마을 완성도", $"{completion.Percent:0.#}%", completion.Percent / 100f, "아래 다섯 가지의 평균"));
			entries.Add(AxisEntry(completion.TownHall, HALL_ID, "회관", "회관을 키우면 오름"));
			entries.Add(AxisEntry(completion.Guild, "board", "길드", "길드 레벨이 오르면 오름"));
			entries.Add(AxisEntry(completion.Museum, HomesteadSim.MUSEUM, "박물관", "새 전시품을 기증하면 오름"));
			entries.Add(AxisEntry(completion.Residents, "r_shop", "주민", "주민의 호감을 가득 채우면 오름"));
			entries.Add(AxisEntry(completion.Costumes, HomesteadSim.TAILOR, "옷장", "새 옷을 얻으면 오름"));
		}

		private static HomesteadEntry AxisEntry(CompletionAxis axis, string iconKey, string name, string note) =>
			CompletionEntry(axis.Id, iconKey, name, $"{axis.Current} / {axis.Total}", axis.Ratio, note);

		private static HomesteadEntry CompletionEntry(string id, string iconKey, string name, string amount, float ratio, string note) => new()
		{
			Id = id,
			Icon = Art.Icon(iconKey),
			Name = name,
			State = amount,
			Detail = () => new HomesteadDetail { Icon = Art.Icon(iconKey), Title = name, Note = note, Bar = ratio, BarText = amount },
		};

		private HomesteadEntry BuildingEntry(BuildingDef building)
		{
			int level = Sim.BuildingLevel(building.Id);
			WorkState work = Sim.WorkOn(building.Id);
			bool isDone = work != null && Sim.IsWorkDone(work);
			return new HomesteadEntry
			{
				Id = building.Id,
				Icon = Art.Icon(building.Id),
				Name = building.Name,
				State = StateText(building, work, isDone, level),
				IsDim = level == 0 && work == null,
				IsMarked = isDone || Sim.CanBuild(building.Id).Ok,
				Detail = () => BuildingDetail(building),
			};
		}

		private string StateText(BuildingDef building, WorkState work, bool isDone, int level)
		{
			if (work != null)
				return isDone ? "완공" : HomesteadText.Minutes(work.ReadyAt - Sim.State.Minutes);
			if (level > 0 && Sim.IsOpen(building.Id) == false)
				return "사람 없음";
			return level > 0 ? $"{level}단" : string.Empty;
		}

		private HomesteadDetail BuildingDetail(BuildingDef building)
		{
			HomesteadDetail detail = new() { Icon = Art.Icon(building.Id), Title = building.Name, Note = building.Note };
			int level = Sim.BuildingLevel(building.Id);
			if (level > 0)
				detail.Lines.Add($"지금 {building.Levels[level - 1].Effect}");
			if (building.Resident.Length > 0 && Sim.HasArrived(building.Resident) == false)
			{
				detail.Lines.Add("맡을 사람이 와야 열립니다. 부르는 길은 하나면 충분");
				foreach (RecruitDef recruit in Catalog.Get<ResidentDef>(building.Resident).Recruits)
					detail.Lines.Add(recruit.Hint);
			}

			WorkState work = Sim.WorkOn(building.Id);
			if (work != null)
			{
				detail.Lines.Add(Sim.IsWorkDone(work) ? "가림막을 걷으러 가세요." : "던전에 한 번 다녀오면 바로 끝납니다.");
				detail.Bar = Sim.IsWorkDone(work) ? 1f : 1f - (work.ReadyAt - Sim.State.Minutes) / (float)building.Levels[work.Level - 1].Minutes;
				detail.BarText = Sim.IsWorkDone(work) ? "완공" : HomesteadText.Minutes(work.ReadyAt - Sim.State.Minutes);
				return detail;
			}
			if (Sim.TryGetNextLevel(building.Id, out BuildingLevelDef next) == false)
				return detail;
			detail.Lines.Add($"다음 {next.Effect}, 공사 {HomesteadText.Minutes(next.Minutes)}");
			int needHall = System.Math.Max(next.TownHall, building.TownHall);
			if (Sim.State.TownHall < needHall)
				detail.Lines.Add($"회관 {needHall}단부터");
			if (Sim.State.TownHall > needHall && Catalog.Tuning.CatchUpDiscountRate > 0f)
				detail.Lines.Add($"늦게 지어 {Catalog.Tuning.CatchUpDiscountRate * 100f:0}% 할인");
			AddCost(detail, Sim.EffectiveBuildCost(building.Id));
			HomesteadResult canBuild = Sim.CanBuild(building.Id);
			AddAction(detail, level == 0 ? "짓기" : "키우기", canBuild, () => Saved(Sim.StartBuild(building.Id)), UiSfxEvent.Purchase);
			if (canBuild.Ok == false && (canBuild.Failure == HomesteadFailure.NotEnoughGoods || canBuild.Failure == HomesteadFailure.NotEnoughNyang))
				AddAction(detail, "던전 가기", HomesteadResult.Success, () => Done(Manager.OpenDungeonEntrance));
			return detail;
		}

		private HomesteadEntry ToolEntry(ToolDef tool)
		{
			ToolTierDef current = tool.Tiers[Sim.ToolTier(tool.Kind)];
			return new HomesteadEntry
			{
				Id = tool.Id,
				Icon = Art.Icon(tool.Id),
				Name = current.Name,
				State = $"{Sim.ToolTier(tool.Kind) + 1} / {tool.Tiers.Count}",
				IsMarked = Sim.CanUpgradeTool(tool.Kind).Ok,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(tool.Id), Title = current.Name, Note = tool.Name };
					if (Sim.TryGetNextToolTier(tool.Kind, out ToolTierDef next) == false)
						return detail;
					detail.Lines.Add($"다음은 {next.Name}, 힘 +{next.Power - current.Power}");
					if (Sim.State.TownHall < next.TownHall)
						detail.Lines.Add($"회관 {next.TownHall}단부터");
					AddCost(detail, next.Cost);
					HomesteadResult canUpgrade = Sim.CanUpgradeTool(tool.Kind);
					string blockedText = canUpgrade.Failure == HomesteadFailure.TownHallTooLow ? $"회관 {next.TownHall}단 필요" : string.Empty;
					AddAction(detail, "벼리기", canUpgrade, () => Saved(Sim.UpgradeTool(tool.Kind)), UiSfxEvent.LevelUp, blockedText: blockedText);
					return detail;
				},
			};
		}

		// 되돌릴 수 없는 값을 치른 자리는 바로 저장
		private HomesteadResult Saved(HomesteadResult result)
		{
			if (result.Ok)
				Manager.Save();
			return result;
		}
	}
}
