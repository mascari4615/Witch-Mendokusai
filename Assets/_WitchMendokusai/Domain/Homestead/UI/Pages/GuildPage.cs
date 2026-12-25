using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 길드 게시판. 의뢰, 사람, 인형에게 맡길 일, 축제 (GuildPage.Festival)
	public sealed partial class GuildPage : HomesteadPage
	{
		private const int TAB_REQUESTS = 0;
		private const int TAB_PEOPLE = 1;
		private const int TAB_JOBS = 2;
		private const int GIFT_CHOICES = 5;

		private static readonly string[] TABS = { "의뢰", "사람", "맡길 일", "축제" };
		private static readonly string[] TAB_ICONS = { "board", "r_shop", "doll_shelf", "guild_banner" };

		public GuildPage(HomesteadManager manager) : base(manager)
		{
		}

		public override string Title => "길드 게시판";
		protected override string IconKey => "board";
		public override IReadOnlyList<string> Tabs => TABS;

		public override Sprite TabIcon(int tab) => Art.Icon(TAB_ICONS[tab]);

		public override string Status
		{
			get
			{
				string level = $"레벨 {Sim.GuildLevel}";
				return Sim.TryGetGuildProgress(out int current, out int needed) ? $"{level}   경험치 {current} / {needed}" : level;
			}
		}

		public override string EmptyText(int tab) => tab == TAB_REQUESTS ? "새 의뢰는 내일 붙습니다." : string.Empty;

		public override List<HomesteadEntry> Entries(int tab)
		{
			List<HomesteadEntry> entries = new();
			switch (tab)
			{
				case TAB_REQUESTS:
					foreach (RequestState request in Sim.State.Requests)
						entries.Add(RequestEntry(request));
					break;
				case TAB_PEOPLE:
					foreach (ResidentDef resident in Catalog.Residents)
						entries.Add(ResidentEntry(resident));
					break;
				case TAB_JOBS:
					foreach (JobDef job in Catalog.Jobs)
						entries.Add(JobEntry(job));
					break;
				default:
					foreach (FestivalDef festival in Catalog.Festivals)
						entries.Add(FestivalEntry(festival));
					break;
			}
			return entries;
		}

		// ---- 의뢰

		private HomesteadEntry RequestEntry(RequestState request)
		{
			RequestDef template = Catalog.Get<RequestDef>(request.Template);
			GoodsDef goods = Catalog.Get<GoodsDef>(request.Goods);
			bool ready = Sim.CanDeliver(request);
			return new HomesteadEntry
			{
				Id = request.Uid.ToString(),
				Icon = Art.IconOf(goods),
				Name = template.Name,
				State = $"{Sim.Count(request.Goods)} / {request.Amount}",
				IsMarked = ready,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.IconOf(goods), Title = template.Name, Note = request.Resident.Length > 0 ? $"{Catalog.Get<ResidentDef>(request.Resident).Name}, 호감도 오름" : string.Empty };
					bool isBonus = Sim.State.RequestsDone < Catalog.Tuning.RequestBonusCount;
					detail.Lines.Add($"보상 {request.Nyang}냥");
					detail.Lines.Add($"길드 경험치 {(isBonus ? request.Exp * 2 : request.Exp)}");
					AddGoods(detail, request.Goods, request.Amount);
					HomesteadResult can = ready ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods, request.Goods);
					AddAction(detail, "건네기", can, () => Sim.Deliver(request.Uid), UiSfxEvent.Purchase);
					AddAction(detail, "의뢰 버리기", HomesteadResult.Success, () => Sim.Dismiss(request.Uid), UiSfxEvent.Cancel);
					return detail;
				},
			};
		}

		// ---- 사람

		private HomesteadEntry ResidentEntry(ResidentDef resident)
		{
			bool arrived = Sim.HasArrived(resident.Id);
			return new HomesteadEntry
			{
				Id = resident.Id,
				Icon = Art.Icon(resident.Id),
				Name = resident.Name,
				State = arrived ? $"호감 {Sim.AffinityStep(resident.Id)} / {resident.AffinitySteps.Count}" : string.Empty,
				IsDim = arrived == false,
				IsUnknown = arrived == false,
				IsMarked = arrived ? Sim.CanGiftToday(resident.Id) : CanPayAnyFavor(resident),
				Detail = () => arrived ? PersonDetail(resident) : AbsentDetail(resident),
			};
		}

		private bool CanPayAnyFavor(ResidentDef resident) =>
			resident.Recruits.Exists(recruit => recruit.Kind == RecruitKind.Favor && Sim.CanPay(recruit.Cost).Ok);

		private HomesteadDetail AbsentDetail(ResidentDef resident)
		{
			HomesteadDetail detail = new() { Icon = Art.Icon(resident.Id), Title = resident.Name, Note = "하나만 채우면 마을에 옴" };
			foreach (RecruitDef recruit in resident.Recruits)
			{
				detail.Lines.Add(recruit.Hint);
				if (recruit.Kind != RecruitKind.Favor)
					continue;
				AddCost(detail, recruit.Cost);
				AddAction(detail, "부탁 들어주기", Sim.CanPay(recruit.Cost), () => Sim.PayFavor(resident.Id, recruit), UiSfxEvent.LevelUp);
			}
			return detail;
		}

		private HomesteadDetail PersonDetail(ResidentDef resident)
		{
			ResidentState state = Sim.ResidentOf(resident.Id);
			HomesteadDetail detail = new() { Icon = Art.Icon(resident.Id), Title = resident.Name, Note = SpotName(Sim.ResidentSpot(resident.Id, Manager.Hour), Catalog.Get<BuildingDef>(resident.Building).Name), HasPrimary = false };
			int step = Sim.AffinityStep(resident.Id);
			if (step < resident.AffinitySteps.Count)
			{
				int from = step == 0 ? 0 : resident.AffinitySteps[step - 1];
				detail.Bar = (state.Affinity - from) / (float)(resident.AffinitySteps[step] - from);
				detail.BarText = $"호감 {state.Affinity} / {resident.AffinitySteps[step]}";
				detail.Lines.Add($"다음 보상 {HomesteadText.Reward(resident.AffinityRewards[step], Catalog)}");
			}
			else
			{
				detail.Bar = 1f;
				detail.BarText = "호감 가득";
			}
			if (Sim.CanGiftToday(resident.Id) == false)
			{
				detail.Lines.Add("오늘 선물은 건넸습니다.");
				return detail;
			}
			detail.Lines.Add("오늘의 선물 하나");
			foreach (GoodsDef goods in GiftChoices(resident))
			{
				string points = Sim.KnowsGift(resident.Id, goods.Id) ? $"+{Sim.GiftPoints(resident.Id, goods.Id)}" : "?";
				AddAction(detail, $"{goods.Name} {points}", HomesteadResult.Success, () => Sim.Gift(resident.Id, goods.Id), UiSfxEvent.Purchase);
			}
			return detail;
		}

		private static string SpotName(ResidentSpotKind spot, string buildingName) => spot switch
		{
			ResidentSpotKind.Building => buildingName,
			ResidentSpotKind.Plaza => "마을 광장",
			_ => "집",
		};

		// 가진 것 중 점수가 높고 값이 싼 순. 귀한 것을 무심코 건네지 않게
		private List<GoodsDef> GiftChoices(ResidentDef resident)
		{
			List<GoodsDef> owned = Catalog.Goods.FindAll(goods => goods.Kind != GoodsKind.Seed && Sim.Count(goods.Id) > 0);
			owned.Sort((first, second) =>
			{
				int byPoints = Sim.GiftPoints(resident.Id, second.Id).CompareTo(Sim.GiftPoints(resident.Id, first.Id));
				return byPoints != 0 ? byPoints : first.Price.CompareTo(second.Price);
			});
			return owned.GetRange(0, Mathf.Min(GIFT_CHOICES, owned.Count));
		}

		// ---- 맡길 일

		private HomesteadEntry JobEntry(JobDef job)
		{
			bool built = Sim.IsBuilt(job.Building);
			Doll worker = WorkerOf(job);
			int ready = Sim.JobReady(job.Id);
			return new HomesteadEntry
			{
				Id = job.Id,
				Icon = worker != null ? worker.Sprite : Art.Icon(job.Building),
				Name = job.Name,
				State = worker != null && job.Yields.Count > 0 ? $"{ready} / {Sim.JobCap(job)}" : string.Empty,
				IsDim = built == false,
				IsMarked = ready > 0,
				Detail = () => JobDetail(job),
			};
		}

		private Doll WorkerOf(JobDef job) => Sim.IsStaffed(job.Id) ? SOHelper.GetDoll(Sim.State.Jobs[job.Id].DollId) : null;

		private HomesteadDetail JobDetail(JobDef job)
		{
			Doll worker = WorkerOf(job);
			HomesteadDetail detail = new() { Icon = worker != null ? worker.Sprite : Art.Icon(job.Building), Title = job.Name, Note = worker != null ? worker.Name : string.Empty, HasPrimary = false };
			if (job.Note.Length > 0)
				detail.Lines.Add(job.Note);
			if (job.Yields.Count > 0)
			{
				List<string> names = job.Yields.ConvertAll(drop => Catalog.Get<GoodsDef>(drop.Goods).Name);
				detail.Lines.Add($"{HomesteadText.Minutes(job.IntervalMinutes)}마다 {string.Join(", ", names)} 중 하나");
				detail.HasPrimary = true;
				detail.Bar = Sim.JobReady(job.Id) / (float)Mathf.Max(1, Sim.JobCap(job));
				detail.BarText = $"{Sim.JobReady(job.Id)} / {Sim.JobCap(job)}";
				HomesteadResult can = Sim.JobReady(job.Id) > 0 ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotReady);
				AddAction(detail, "거두기", can, () => Done(() => Sim.CollectJob(job.Id)), UiSfxEvent.Purchase, blockedText: "거둘 것 없음");
			}
			if (Sim.IsBuilt(job.Building) == false)
			{
				detail.Actions.Clear();
				detail.HasPrimary = true;
				AddAction(detail, "맡기기", HomesteadResult.Fail(HomesteadFailure.NotBuilt, job.Building), () => HomesteadResult.Success);
				return detail;
			}
			if (worker != null)
				AddAction(detail, "그만두게 하기", HomesteadResult.Success, () => Sim.Unassign(job.Id), UiSfxEvent.Cancel);
			SOHelper.ForEach<Doll>(doll =>
			{
				if (doll.IsControllable == false || doll == worker)
					return;
				string current = Sim.JobOf(doll.ID);
				string label = current.Length == 0 ? $"{doll.Name}에게" : $"{doll.Name}에게 ({Catalog.Get<JobDef>(current).Name} 중)";
				AddAction(detail, label, HomesteadResult.Success, () => Sim.Assign(job.Id, doll.ID));
			});
			return detail;
		}
	}
}
