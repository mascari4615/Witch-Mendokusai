using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 박물관. 관마다 받침대 격자, 마지막 탭은 유물 손질
	public sealed class MuseumPage : HomesteadPage
	{
		private const string NOTHING_TO_DONATE = "기증할 것 없음";
		private const string RESTORE_ID = "restore";
		private const string FRAGMENT_ID = "fragments";

		private readonly List<string> tabs = new();

		public MuseumPage(HomesteadManager manager) : base(manager)
		{
			foreach (WingDef wing in Catalog.Wings)
				tabs.Add(wing.Name);
			tabs.Add("손질");
		}

		public override string Title => "박물관";
		protected override string IconKey => HomesteadSim.MUSEUM;
		public override IReadOnlyList<string> Tabs => tabs;
		public override Sprite TabIcon(int tab) => tab < Catalog.Wings.Count ? Art.IconOf(Sim.ExhibitsOf(Catalog.Wings[tab])[0]) : Art.Icon("relic_dirty");
		public override bool IsGrid(int tab) => tab < Catalog.Wings.Count;

		public override string Status
		{
			get
			{
				int total = 0;
				foreach (WingDef wing in Catalog.Wings)
					total += Sim.ExhibitsOf(wing).Count;
				return $"{Sim.State.Donated.Count} / {total}";
			}
		}

		public override List<HomesteadEntry> Entries(int tab)
		{
			List<HomesteadEntry> entries = new();
			if (tab >= Catalog.Wings.Count)
			{
				entries.Add(RestoreEntry());
				entries.Add(FragmentEntry());
				return entries;
			}
			WingDef wing = Catalog.Wings[tab];
			foreach (GoodsDef goods in Sim.ExhibitsOf(wing))
				entries.Add(ExhibitEntry(wing, goods));
			return entries;
		}

		private HomesteadEntry ExhibitEntry(WingDef wing, GoodsDef goods)
		{
			bool donated = Sim.IsDonated(goods.Id);
			bool known = donated || Sim.IsKnown(goods.Id) || Sim.Count(goods.Id) > 0;
			bool canDonate = Sim.Count(goods.Id) > 0 && (donated == false || Sim.HasLargerFish(goods.Id));
			return new HomesteadEntry
			{
				Id = goods.Id,
				Icon = Art.IconOf(goods),
				Name = goods.Name,
				IsDim = donated == false,
				IsUnknown = known == false,
				IsMarked = canDonate,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.IconOf(goods), Title = known ? goods.Name : "???", Note = donated ? DonatedText(goods) : string.Empty };
					AddRecord(detail, goods);
					AddWingProgress(detail, wing);
					if (donated == false)
					{
						HomesteadResult can = canDonate ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods);
						AddAction(detail, "기증하기", can, () => Sim.Donate(goods.Id), UiSfxEvent.Chest, blockedText: NOTHING_TO_DONATE);
					}
					else if (Sim.HasLargerFish(goods.Id))
					{
						HomesteadResult can = Sim.Count(goods.Id) > 0 ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods);
						AddAction(detail, "더 큰 것으로", can, () => Sim.Donate(goods.Id), UiSfxEvent.Chest, Sim.LargerFishNyang(goods.Id), NOTHING_TO_DONATE);
					}
					AddClaim(detail, wing);
					return detail;
				},
			};
		}

		private string DonatedText(GoodsDef goods) =>
			goods.Kind == GoodsKind.Fish && Sim.IsExhibitMeasured(goods.Id) ? $"전시 중, {Sim.ExhibitSize(goods.Id)}cm" : "전시 중";

		private void AddRecord(HomesteadDetail detail, GoodsDef goods)
		{
			if (goods.Kind == GoodsKind.Fish && Sim.State.FishRecords.TryGetValue(goods.Id, out FishRecord record))
				detail.Lines.Add($"{record.Count}마리 낚음, 가장 큰 것 {record.BestSize}cm");
			if (goods.Kind == GoodsKind.Relic && Sim.IsKnown(goods.Id))
				detail.Lines.Add($"{Catalog.Get<RelicDef>(goods.Id).Set} 벌");
		}

		private void AddWingProgress(HomesteadDetail detail, WingDef wing)
		{
			int count = Sim.DonatedCount(wing);
			int claimed = Sim.ClaimedMilestones(wing);
			if (claimed >= wing.Milestones.Count)
			{
				detail.Bar = 1f;
				detail.BarText = $"{count} / {Sim.ExhibitsOf(wing).Count}";
				return;
			}
			MilestoneDef next = wing.Milestones[claimed];
			detail.Bar = count / (float)next.Count;
			detail.BarText = $"{count} / {next.Count}";
			detail.Lines.Add($"다음 보상 {HomesteadText.Reward(next.Reward, Catalog)}");
		}

		private void AddClaim(HomesteadDetail detail, WingDef wing)
		{
			if (Sim.HasClaimableMilestone(wing))
				AddAction(detail, "보상 받기", HomesteadResult.Success, () => Sim.ClaimMilestone(wing.Id, out RewardDef _), UiSfxEvent.LevelUp);
		}

		private HomesteadEntry FragmentEntry()
		{
			int have = Sim.State.RelicFragments;
			int need = Catalog.Tuning.RelicFragmentsPerRelic;
			HomesteadResult can = Sim.CanAssembleRelic();
			return new HomesteadEntry
			{
				Id = FRAGMENT_ID,
				Icon = Art.Icon(HomesteadSim.MUSEUM),
				Name = "유물 조각",
				State = $"{have} / {need}",
				IsDim = can.Ok == false,
				IsMarked = can.Ok,
				Detail = () =>
				{
					HomesteadDetail detail = new() { Icon = Art.Icon(HomesteadSim.MUSEUM), Title = "유물 조각", Note = "모으면 흙 묻은 유물 하나" };
					detail.Bar = need > 0 ? Mathf.Clamp01((float)have / need) : 1f;
					detail.BarText = $"{have} / {need}";
					AddAction(detail, "합치기", can, Sim.AssembleRelic, UiSfxEvent.Purchase, blockedText: "조각 부족");
					return detail;
				},
			};
		}

		// ---- 손질

		private HomesteadEntry RestoreEntry()
		{
			RelicRestoration restoring = Sim.State.Restoring;
			return new HomesteadEntry
			{
				Id = RESTORE_ID,
				Icon = Art.Icon("relic_dirty"),
				Name = restoring == null ? "흙 묻은 유물" : "손질 중",
				State = OwnedText(Sim.State.DirtyRelics),
				IsMarked = restoring != null || Sim.State.DirtyRelics > 0,
				Detail = RestoreDetail,
			};
		}

		private HomesteadDetail RestoreDetail()
		{
			RelicRestoration restoring = Sim.State.Restoring;
			HomesteadDetail detail = new() { Icon = Art.Icon("relic_dirty"), Title = restoring == null ? "흙 묻은 유물" : "손질 중", HasPrimary = restoring == null };
			if (restoring == null)
			{
				if (Sim.State.DirtyRelics == 0)
					detail.Lines.Add("밭, 채집, 낚시, 갱도에서 나옵니다.");
				HomesteadResult can = Sim.IsOpen(HomesteadSim.MUSEUM) == false ? HomesteadResult.Fail(HomesteadFailure.NotBuilt, HomesteadSim.MUSEUM)
					: Sim.State.DirtyRelics > 0 ? HomesteadResult.Success : HomesteadResult.Fail(HomesteadFailure.NotEnoughGoods);
				AddAction(detail, "손질하기", can, Sim.BeginRestore, blockedText: Sim.IsOpen(HomesteadSim.MUSEUM) ? "손질할 유물 없음" : string.Empty);
				return detail;
			}
			RelicDef relic = Catalog.Get<RelicDef>(restoring.Relic);
			detail.Bar = restoring.Cleaned / (float)relic.Grime.Count;
			detail.BarText = $"{restoring.Cleaned} / {relic.Grime.Count}";
			int grime = relic.Grime[restoring.Cleaned];
			detail.Lines.Add(Sim.IsGrimeNamed() ? HomesteadText.Grime(grime) : HomesteadText.GrimeClue(grime));
			if (restoring.Mistakes == 0)
				detail.Lines.Add($"안 틀리면 {Catalog.Tuning.RelicPerfectNyang}냥 덤");
			for (int i = 0; i < HomesteadText.BrushCount; i++)
			{
				int tool = i;
				AddAction(detail, HomesteadText.Brush(tool), HomesteadResult.Success, () => Sim.Clean(tool, out bool _, out bool _));
			}
			return detail;
		}
	}
}
