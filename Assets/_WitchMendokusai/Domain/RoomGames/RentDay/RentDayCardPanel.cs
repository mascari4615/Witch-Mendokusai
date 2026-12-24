using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>아래 가운데. 고를 카드와 하루를 보내는 버튼. 놓는 중이면 든 물건</summary>
	public sealed class RentDayCardPanel
	{
		private const int FEW_CARDS = 3;

		private readonly RoomGameContext context;
		private readonly RentDayContent content;
		private readonly IRentDayControls controls;
		private readonly VisualElement root;
		private readonly VisualElement hand;

		public RentDayCardPanel(VisualElement parent, RoomGameContext context, RentDayContent content, IRentDayControls controls)
		{
			this.context = context;
			this.content = content;
			this.controls = controls;
			root = RoomHudKit.Box(parent, "rd-cards");
			hand = RoomHudKit.Panel(parent, "rd-hand");
			Hide();
			HideHand();
		}

		public void Hide() => RoomHudKit.Show(root, false);
		public void Show() => RoomHudKit.Show(root, true);
		public void HideHand() => RoomHudKit.Show(hand, false);

		public void ShowHand(RentDaySession session, RentDayPiece piece)
		{
			hand.Clear();
			RoomHudKit.Show(hand, true);
			RentDayItemDefinition item = content.Item(piece.Kind);
			RoomHudKit.Image(hand, "rd-card__icon", context.Icons.Get($"item/{item.Art}"));
			VisualElement words = RoomHudKit.Box(hand, "rd-hand__words");
			RoomHudKit.Text(words, "rd-card__name", item.Name + (piece.Level > 1 ? $" {piece.Level}단계" : string.Empty));
			RoomHudKit.Text(words, "rd-card__text", item.Text);
			RoomHudKit.Text(words, "rd-card__stat", "놓을 칸을 눌러. 빨간 칸은 서로 바뀐다");
			RoomHudKit.TextButton(hand, "rd-hand__button", RentDayTip.DiscardText(session, piece), () => controls.Discard(piece));
			RoomHudKit.TextButton(hand, "rd-hand__button", "그만", controls.StopPlacing);
		}

		public void Refresh(RentDaySession session, bool isShopShut)
		{
			root.Clear();
			RentDayRun run = session.Run;
			bool isChoosingRelic = run.RelicChoices.Count > 0;
			bool hasOffers = run.Offers.Count > 0 && (session.IsFight && isShopShut) == false;
			root.EnableInClassList("rd-cards--many", isChoosingRelic == false && hasOffers && run.Offers.Count > FEW_CARDS);
			if (isChoosingRelic)
				BuildRelics(session);
			else if (hasOffers)
				BuildOffers(session);
			else
				BuildStart(session);
		}

		private void BuildRelics(RentDaySession session)
		{
			RoomHudKit.Text(root, "rd-cards__title", (session.IsFight ? string.Empty : "월세 냈다. ") + "유물을 하나 골라");
			VisualElement row = RoomHudKit.Box(root, "rd-cards__row");
			for (int i = 0; i < session.Run.RelicChoices.Count; i++)
			{
				Button card = AddCard(row, session.Run.RelicChoices[i], "유물", i);
				card.AddToClassList("rd-card--relic");
			}
			Rule("판이 끝날 때까지 방 전체에 걸린다");
		}

		private void BuildStart(RentDaySession session)
		{
			Rule(session.IsFight
				? "물건 숫자만큼 때린다. 적이 나한테 닿으면 의지가 깎인다. 물건을 누르면 때리는 곳이 노랗게 보인다"
				: "보관함에서 방으로 끌어다 놓자. 셋이 모이면 합쳐진다");
			VisualElement row = RoomHudKit.Box(root, "rd-cards__actions");
			if (session.IsFight)
				RoomHudKit.TextButton(row, "rd-cards__small", "상점 열기", controls.ToggleShop);
			RoomHudKit.TextButton(row, "rd-go", session.IsFight ? "밤 시작" : "하루 보내기", controls.Begin);
		}

		private void BuildOffers(RentDaySession session)
		{
			RentDayRun run = session.Run;
			string choose = session.Mode.PlacesByHand ? "하나 골라 보관함에" : "하나 고르면 다음 날";
			RoomHudKit.Text(root, "rd-cards__title", session.IsFight ? $"상점, 동전 {run.Cash:0}" : run.IsBigOffer ? "월세 냈다. 좋은 걸로 하나" : choose);
			VisualElement row = RoomHudKit.Box(root, "rd-cards__row");
			for (int i = 0; i < run.Offers.Count; i++)
			{
				if (run.Offers[i] == RentDayItemKind.None)
					RoomHudKit.Text(RoomHudKit.Panel(row, "rd-card--sold"), "rd-card__sold", "샀다");
				else
					AddOffer(row, session, i);
			}

			string rule = OfferRule(session);
			if (rule.Length > 0)
				Rule(rule);
			AddOfferButtons(session);
		}

		private void AddOffer(VisualElement row, RentDaySession session, int index)
		{
			RentDayItemKind kind = session.Run.Offers[index];
			RentDayItemDefinition item = content.Item(kind);
			string stat = session.IsFight ? $"힘 {item.Base:0.#}\n{content.Style(item.Style).Short}" : $"기본 {item.Base:0.#}만";
			Button card = AddCard(row, kind, stat, index);
			card.AddToClassList($"rd-card--{item.Grade.ToString().ToLowerInvariant()}");

			int owned = session.CountOf(kind);
			int needed = session.Shop.MergeCountOf(kind);
			if (owned == needed - 1)
				RoomHudKit.Text(card, "rd-card__merge", "합쳐진다").AddToClassList("rd-card__merge--now");
			else if (owned > 0)
				RoomHudKit.Text(card, "rd-card__merge", $"합치기 {owned}/{needed}");
			if (session.IsFight == false)
				return;
			int price = session.Shop.PriceOf(kind);
			RoomHudKit.Text(card, "rd-card__price", $"동전 {price}");
			card.EnableInClassList("rd-card--poor", session.Run.Cash < price);
		}

		private Button AddCard(VisualElement row, RentDayItemKind kind, string stat, int index)
		{
			RentDayItemDefinition item = content.Item(kind);
			Button card = RoomHudKit.Button(row, "rd-card", () => controls.Take(index));
			VisualElement head = RoomHudKit.Box(card, "rd-card__head");
			RoomHudKit.Image(head, "rd-card__icon", context.Icons.Get($"item/{item.Art}"));
			VisualElement words = RoomHudKit.Box(head, "rd-card__words");
			RoomHudKit.Text(words, "rd-card__name", item.Name);
			RoomHudKit.Text(words, "rd-card__stat", stat);
			RoomHudKit.Text(card, "rd-card__text", item.Text);
			return card;
		}

		private string OfferRule(RentDaySession session)
		{
			bool isFirst = session.Run.Rent < 1;
			if (session.IsFight)
			{
				return isFirst
					? "물건 숫자만큼 때린다. 적이 나한테 닿으면 의지가 깎인다. 산 물건은 보관함에서 방으로 끌어다 놓자"
					: "산 물건은 보관함에서 방으로. 안 쓰는 건 눌러서 판다";
			}
			if (session.Mode.PlacesByHand)
				return isFirst ? "방에 있는 것만 돈을 번다. 방과 보관함은 끌어서 마음대로 옮긴다" : string.Empty;
			if (session.Run.Pieces.Count > content.Rules.CellCount)
				return $"방에는 {content.Rules.CellCount}개만 떨어진다. 필요 없는 건 버리자";
			return isFirst ? "옆은 대각선까지 여덟 칸. 같은 것 셋은 하나로 합쳐진다" : string.Empty;
		}

		private void AddOfferButtons(RentDaySession session)
		{
			VisualElement row = RoomHudKit.Box(root, "rd-cards__actions");
			if (session.Mode.PlacesByHand)
			{
				double cost = session.Shop.RerollCost;
				string price = cost <= 0d ? "공짜" : session.IsFight ? $"동전 {cost:0}" : RentDayText.Amount(cost, false);
				RoomHudKit.TextButton(row, "rd-cards__small", $"다시 뽑기 {price}", controls.Reroll).SetEnabled(session.Run.Cash >= cost);
			}
			if (session.IsFight)
			{
				RoomHudKit.TextButton(row, "rd-cards__small", "접기", controls.ToggleShop);
				RoomHudKit.TextButton(row, "rd-go", "밤 시작", controls.Begin);
				return;
			}
			RoomHudKit.TextButton(row, "rd-cards__small", "안 받고 다음 날", controls.Begin);
		}

		private void Rule(string text) => RoomHudKit.Text(root, "rd-cards__rule", text);
	}
}
