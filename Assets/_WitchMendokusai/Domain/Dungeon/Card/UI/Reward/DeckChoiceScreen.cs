using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	// 레벨업 첫 단계의 장비 고르기 화면. 카드에는 그림과 이름, 설명과 이번 판 강화는 툴팁
	public sealed class DeckChoiceScreen : RewardScreen
	{
		public readonly struct Offer
		{
			public readonly EquipmentData Equipment;
			public readonly bool IsNew;
			public readonly DeckChoiceTooltipData Tooltip;

			public Offer(EquipmentData equipment, bool isNew, DeckChoiceTooltipData tooltip)
			{
				Equipment = equipment;
				IsNew = isNew;
				Tooltip = tooltip;
			}
		}

		private readonly SurvivalUITheme theme;
		private readonly CardManager cardManager;
		private readonly TooltipController tooltipController;
		private readonly Label hint;
		private readonly Button skipButton;
		private readonly Label skipCount;
		private readonly List<RewardIconCard> cards = new();
		private readonly List<CardRevealTier> tiers = new();
		private IReadOnlyList<Offer> offers;
		private VisualElement hoveredCard;
		private VisualElement tooltipCard;

		public DeckChoiceScreen(UIRoot root, SurvivalUITheme theme, CardManager cardManager, TooltipController tooltipController, string title, string skipName)
			: base(root, "DeckChoiceScreen")
		{
			this.theme = theme;
			this.cardManager = cardManager;
			this.tooltipController = tooltipController;
			AddPart(Head, new VisualElement(), "line");
			AddPart(Head, new Label(title), "title");
			AddPart(Head, new VisualElement(), "line");

			skipButton = AddPart(Actions, new Button(Skip), "button");
			AddPart(skipButton, new CardChoiceShape(true), "button-shape").pickingMode = PickingMode.Ignore;
			VisualElement icon = AddPart(skipButton, new VisualElement(), "button-icon");
			icon.pickingMode = PickingMode.Ignore;
			icon.style.backgroundImage = new StyleBackground(theme.TermIcon(SurvivalTerm.Skip));
			skipCount = AddPart(skipButton, new Label(), "button-count");
			skipCount.pickingMode = PickingMode.Ignore;
			hint = AddPart(Content, new Label(), "hint");
			RegisterFocus(skipButton, skipName);

			Reveal.Finished += RefreshTooltip;
		}

		public void Show(IReadOnlyList<Offer> newOffers, RewardRevealTiming timing, float guardSeconds)
		{
			offers = newOffers;
			hoveredCard = null;
			cards.Clear();
			tiers.Clear();
			for (int i = 0; i < offers.Count; i++)
			{
				Offer offer = offers[i];
				int index = i;
				RewardIconCard card = new(offer.Equipment.Sprite, theme.Style(offer.Equipment.UIKind), offer.IsNew, offer.Equipment.Name) { focusable = true };
				card.AddToClassList("wm-iconcard--named");
				card.RegisterCallback<ClickEvent>(_ => Choose(index));
				card.RegisterCallback<NavigationSubmitEvent>(_ => Choose(index));
				card.RegisterCallback<PointerEnterEvent>(_ => SetHovered(card));
				card.RegisterCallback<PointerLeaveEvent>(_ => SetHovered(null));
				RegisterFocus(card, string.Empty);
				cards.Add(card);
				// 새 장비는 희귀로 예고
				tiers.Add(offer.IsNew ? CardRevealTier.Rare : CardRevealTier.Common);
			}
			Row.SetCards(cards);
			skipCount.text = cardManager.SkipsLeft.ToString();
			skipButton.SetEnabled(cardManager.CanSkip);
			hint.text = string.Empty;

			Open();
			FocusFirst(cards[0]);
			if (Reveal.Play(theme.Reveal.SelectDeck, timing, timing, Row.Slots, tiers, null) == false)
				Reveal.LockInput(guardSeconds);
		}

		public override void Hide()
		{
			HideTooltip();
			base.Hide();
		}

		// 마우스는 올린 카드, 키보드와 패드는 포커스 카드
		public void RefreshTooltip()
		{
			if (IsShown == false || IsRevealing)
			{
				HideTooltip();
				return;
			}
			bool isMouse = InputManager.Instance.UIInputMode == UIInputDeviceMode.Mouse;
			VisualElement target = isMouse ? hoveredCard : Root.focusController?.focusedElement as VisualElement;
			int index = cards.FindIndex(card => card == target);
			if (index < 0)
			{
				HideTooltip();
				return;
			}
			if (target == tooltipCard)
				return;
			tooltipCard = target;
			tooltipController.ShowAnchoredOutsideRect(offers[index].Tooltip, ScreenRectOf(target), TooltipMode.Detailed);
		}

		private void HideTooltip()
		{
			if (tooltipCard == null)
				return;
			tooltipCard = null;
			tooltipController.Hide();
		}

		// 툴팁은 왼쪽 아래가 0 인 화면 픽셀로 받음
		private static Rect ScreenRectOf(VisualElement element)
		{
			Rect whole = element.panel.visualTree.worldBound;
			Rect bound = element.worldBound;
			Vector2 ratio = new(Screen.width / whole.width, Screen.height / whole.height);
			return Rect.MinMaxRect(bound.xMin * ratio.x, Screen.height - bound.yMax * ratio.y, bound.xMax * ratio.x, Screen.height - bound.yMin * ratio.y);
		}

		private void SetHovered(VisualElement card)
		{
			hoveredCard = card;
			card?.Focus();
			RefreshTooltip();
		}

		private void RegisterFocus(VisualElement element, string hintText)
		{
			element.RegisterCallback<FocusInEvent>(_ => hint.text = hintText);
			RegisterFocusSound(element);
		}

		private void Choose(int index)
		{
			if (IsShown == false || Reveal.ConsumeBlockedChoice())
				return;
			HideTooltip();
			cardManager.SelectDeck(index);
		}

		private void Skip()
		{
			if (IsShown == false || Reveal.ConsumeBlockedChoice())
				return;
			if (cardManager.SkipLevelUp())
				UiSfx.Play(UiSfxEvent.Cancel);
		}

		// 카드 줄과 건너뛰기 버튼 두 줄
		protected override VisualElement Step(VisualElement focused, NavigationMoveEvent.Direction direction)
		{
			if (focused == skipButton)
				return direction == NavigationMoveEvent.Direction.Up ? cards[0] : null;
			int index = cards.FindIndex(card => card == focused);
			if (index < 0)
				return cards[0];
			return direction switch
			{
				NavigationMoveEvent.Direction.Left when index > 0 => cards[index - 1],
				NavigationMoveEvent.Direction.Right when index < cards.Count - 1 => cards[index + 1],
				NavigationMoveEvent.Direction.Down when skipButton.enabledSelf => skipButton,
				_ => null,
			};
		}
	}
}
