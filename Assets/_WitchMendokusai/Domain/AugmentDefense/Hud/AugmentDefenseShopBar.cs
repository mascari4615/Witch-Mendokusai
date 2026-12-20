using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>아래쪽 줄. 영입 다섯 칸, 지형 조각, 배속과 시작</summary>
	public sealed class AugmentDefenseShopBar
	{
		private sealed class Offer
		{
			public Button Root;
			public VisualElement Portrait;
			public VisualElement Family;
			public VisualElement Footprint;
			public Label Cost;
			public AugmentDefenseUnitDefinition Shown;
		}

		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement root;
		private readonly VisualElement shop;
		private readonly List<Offer> offers = new();
		private readonly Button reroll;
		private readonly Button lockButton;
		private readonly VisualElement lockIcon;
		private readonly VisualElement terrainRow;
		private readonly Dictionary<AugmentDefenseTerrainDefinition, Button> terrains = new();
		private readonly Label speed;
		private readonly Button start;
		private readonly VisualElement startIcon;

		public AugmentDefenseShopBar(VisualElement parent, AugmentDefenseHudContext context)
		{
			this.context = context;
			root = AugmentDefenseHudKit.Box(parent, "ad-bottom");
			shop = AugmentDefenseHudKit.Panel(root, "ad-shop");

			VisualElement tools = AugmentDefenseHudKit.Box(shop, "ad-shop__tools");
			reroll = AugmentDefenseHudKit.IconButton(tools, "refresh", () => context.Session.TryReroll());
			AugmentDefenseHudKit.Text(reroll, "ad-button__cost", context.Run.Content.Rules.RerollCost.ToString());
			context.Card.Attach(reroll, () => Tool("새로고침", $"{context.Run.Content.Rules.RerollCost} 골드로 다섯 명을 새로 부름"));
			lockButton = AugmentDefenseHudKit.Button(tools, "ad-button--icon", () => context.Run.ToggleShopLock());
			lockIcon = AugmentDefenseHudKit.Icon(lockButton, "unlock");
			context.Card.Attach(lockButton, () => Tool("상점 잠금", "다음 라운드에도 이 다섯 명을 그대로 둠"));

			for (int i = 0; i < context.Run.Content.Rules.ShopSize; i++)
				offers.Add(AddOffer(i));

			VisualElement side = AugmentDefenseHudKit.Panel(root, "ad-actions");
			terrainRow = AugmentDefenseHudKit.Box(side, "ad-actions__row");
			foreach (AugmentDefenseTerrainDefinition terrain in context.Run.Content.Terrains)
				AddTerrain(terrain);
			VisualElement play = AugmentDefenseHudKit.Box(side, "ad-actions__row");
			Button speedButton = AugmentDefenseHudKit.Button(play, "ad-button--icon", () => context.Session.CycleSpeed());
			speed = AugmentDefenseHudKit.Text(speedButton, "ad-button__speed");
			context.Card.Attach(speedButton, () => Tool("배속 (F6)", ""));
			start = AugmentDefenseHudKit.Button(play, "ad-button--start", StartOrPause);
			startIcon = AugmentDefenseHudKit.Icon(start, "play");
			context.Card.Attach(start, () => Tool(context.Run.Phase == AugmentDefensePhase.Wave ? "멈춤 (스페이스)" : "전투 시작 (스페이스)", StartNote()));
		}

		public void StartOrPause()
		{
			if (context.Run.Phase == AugmentDefensePhase.Wave)
				context.Session.TogglePause();
			else if (context.Run.Phase == AugmentDefensePhase.Build)
				context.Session.TryStartWave();
		}

		public void Refresh()
		{
			AugmentDefenseRun run = context.Run;
			AugmentDefenseSession session = context.Session;
			bool isWave = run.Phase == AugmentDefensePhase.Wave;
			AugmentDefenseHudKit.Show(root, session.IsHolding == false && run.IsOver == false);
			AugmentDefenseHudKit.Show(shop, isWave == false);
			AugmentDefenseHudKit.Show(terrainRow, isWave == false);
			for (int i = 0; i < offers.Count; i++)
				RefreshOffer(offers[i], run.Shop.Offers[i], run.CanBuy(i));

			reroll.EnableInClassList("ad-button--off", run.CanReroll == false);
			lockIcon.EnableInClassList("ad-icon--lock", run.Shop.IsLocked);
			lockIcon.EnableInClassList("ad-icon--unlock", run.Shop.IsLocked == false);
			lockButton.EnableInClassList("ad-button--on", run.Shop.IsLocked);
			speed.text = $"{session.Speed}×";
			bool isRunning = isWave && session.IsPaused == false;
			startIcon.EnableInClassList("ad-icon--pause", isRunning);
			startIcon.EnableInClassList("ad-icon--play", isRunning == false);
			start.EnableInClassList("ad-button--running", isRunning);
			start.EnableInClassList("ad-button--off", isWave == false && run.CanStart == false);
		}

		private static AugmentDefenseInfoCard.Content Tool(string title, string description) => new() { Title = title, Description = description };

		private string StartNote() => context.Run.Board.Units.Count == 0 ? "유닛을 하나 이상 배치해야 시작함" : "";

		private Offer AddOffer(int index)
		{
			Offer offer = new();
			offer.Root = AugmentDefenseHudKit.Button(shop, "ad-offer", () =>
			{
				// 손가락은 설명을 먼저 보고 그 안의 버튼으로 영입
				if (context.IsTouch() == false)
					context.Session.TryBuy(index);
			});
			offer.Portrait = AugmentDefenseHudKit.Box(offer.Root, "ad-offer__portrait");
			offer.Family = AugmentDefenseHudKit.Box(offer.Root, "ad-offer__family");
			offer.Footprint = AugmentDefenseHudKit.Box(offer.Root, "ad-offer__footprint");
			VisualElement price = AugmentDefenseHudKit.Box(offer.Root, "ad-offer__price");
			AugmentDefenseHudKit.Icon(price, "coin").AddToClassList("ad-icon--small");
			offer.Cost = AugmentDefenseHudKit.Text(price, "ad-offer__cost");
			context.Card.Attach(offer.Root, () => offer.Shown == null ? null : new AugmentDefenseInfoCard.Content
			{
				Title = offer.Shown.Name,
				Note = offer.Shown.Skill.Role,
				Description = $"{offer.Shown.Skill.Name}\n{offer.Shown.Skill.Description}",
				ActionLabel = "영입",
				Action = () => context.Session.TryBuy(index),
			});
			return offer;
		}

		private void RefreshOffer(Offer offer, AugmentDefenseUnitDefinition unit, bool isAffordable)
		{
			offer.Root.EnableInClassList("ad-offer--poor", unit != null && isAffordable == false);
			if (offer.Shown == unit)
				return;
			offer.Shown = unit;
			context.Card.Hide();
			offer.Root.EnableInClassList("ad-offer--empty", unit == null);
			foreach (VisualElement part in offer.Root.Children())
				part.style.visibility = unit == null ? Visibility.Hidden : Visibility.Visible;
			if (unit == null)
				return;

			Color family = context.Settings.Family(unit.Family);
			offer.Portrait.style.backgroundImage = new StyleBackground(context.Settings.UnitSprite(unit.Id));
			offer.Cost.text = unit.Cost.ToString();
			offer.Root.style.borderBottomColor = family;
			offer.Family.Clear();
			AugmentDefenseHudKit.Icon(offer.Family, AugmentDefenseHudKit.FamilyIcon(unit.Family)).style.unityBackgroundImageTintColor = family;
			DrawFootprint(offer.Footprint, unit.Cells, family);
		}

		private void AddTerrain(AugmentDefenseTerrainDefinition terrain)
		{
			Button button = AugmentDefenseHudKit.Button(terrainRow, "ad-button--icon", () => context.Session.ToggleTerrain(terrain));
			DrawFootprint(AugmentDefenseHudKit.Box(button, "ad-terrain"), terrain.Cells, context.Settings.Terrain(terrain.Id));
			context.Card.Attach(button, () => Tool(terrain.Name, terrain.BlocksUnits ? "유닛을 세울 수 없음. 길 옆 장식" : "위에 유닛을 세울 수 있음"));
			terrains.Add(terrain, button);
		}

		// 바닥에서 차지하는 모양을 점 네모로
		private static void DrawFootprint(VisualElement parent, IReadOnlyList<AugmentDefenseCell> cells, Color color)
		{
			const float SIZE = 7f;
			const float STEP = 8f;
			parent.Clear();
			int columns = 0;
			int rows = 0;
			foreach (AugmentDefenseCell cell in cells)
			{
				VisualElement dot = AugmentDefenseHudKit.Box(parent, "ad-footprint__cell");
				dot.style.left = cell.Column * STEP;
				dot.style.top = cell.Row * STEP;
				dot.style.width = SIZE;
				dot.style.height = SIZE;
				dot.style.backgroundColor = color;
				columns = Mathf.Max(columns, cell.Column + 1);
				rows = Mathf.Max(rows, cell.Row + 1);
			}
			parent.style.width = columns * STEP;
			parent.style.height = rows * STEP;
		}
	}
}
