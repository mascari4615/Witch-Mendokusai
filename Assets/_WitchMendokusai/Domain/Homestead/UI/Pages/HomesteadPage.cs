using System;
using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 화면 내용들이 같이 쓰는 조각. 값 줄, 보상 글, 조작 묶음
	public abstract class HomesteadPage : IHomesteadPage
	{
		protected HomesteadManager Manager { get; }
		protected HomesteadSim Sim => Manager.Sim;
		protected HomesteadCatalog Catalog => Manager.Sim.Catalog;
		protected static HomesteadArt Art => HomesteadArt.Instance;

		protected HomesteadPage(HomesteadManager manager) => Manager = manager;

		public abstract string Title { get; }
		protected abstract string IconKey { get; }
		public Sprite Icon => Art.Icon(IconKey);
		public abstract IReadOnlyList<string> Tabs { get; }
		public virtual Sprite TabIcon(int tab) => Icon;
		public virtual bool IsGrid(int tab) => false;
		public abstract List<HomesteadEntry> Entries(int tab);
		public virtual string Status => string.Empty;
		public virtual bool HasWallet => true;
		public virtual string EmptyText(int tab) => string.Empty;
		public virtual int EmptyTab(int tab) => -1;

		protected void AddCost(HomesteadDetail detail, CostDef cost)
		{
			foreach (KeyValuePair<string, int> pair in cost.Goods)
				AddGoods(detail, pair.Key, pair.Value);
			if (cost.Nyang > 0)
				detail.Costs.Add(new HomesteadCostLine { Icon = Art.Icon("nyang"), Name = "냥", Have = Sim.Purse.Nyang, Need = cost.Nyang });
		}

		protected void AddGoods(HomesteadDetail detail, string goodsId, int need)
		{
			GoodsDef goods = Catalog.Get<GoodsDef>(goodsId);
			detail.Costs.Add(new HomesteadCostLine { Icon = Art.IconOf(goods), Name = goods.Name, Have = Sim.Count(goodsId), Need = need });
		}

		protected static void AddAction(HomesteadDetail detail, string label, HomesteadResult can, Func<HomesteadResult> run, UiSfxEvent sound = UiSfxEvent.Confirm, int nyang = 0, string blockedText = "") =>
			detail.Actions.Add(new HomesteadAction { Label = label, Can = can, Run = run, Sound = sound, Nyang = nyang, BlockedText = blockedText });

		// 0 은 안 보임
		protected static string CountText(int count) => count > 0 ? count.ToString("N0") : string.Empty;

		// 줄 목록에서는 수만 있으면 값인지 만들 수 있는 수인지 헷갈림
		protected static string OwnedText(int count) => count > 0 ? $"보유 {count:N0}" : string.Empty;

		// 지었지만 단이 낮은 것. 규칙의 사유는 안 지은 것과 같아 몇 단인지 여기서
		protected string LevelText(HomesteadResult can, string buildingId, int level) =>
			can.Failure == HomesteadFailure.NotBuilt && Sim.IsBuilt(buildingId) ? $"{Catalog.Get<BuildingDef>(buildingId).Name} {level}단 필요" : string.Empty;

		protected static HomesteadResult Done(Action action)
		{
			action();
			return HomesteadResult.Success;
		}
	}
}
