using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 던전 보상 상자 화면. 보상은 이미 지급됨, 여기는 보여 주기만
	public sealed class ChestRewardScreen : RewardScreen
	{
		private const string EVOLUTION_CLASS = "wm-cardtip--evolution";
		private const string EVOLUTION_TAG_CLASS = "wm-cardtip__tag";

		private readonly SurvivalUITheme theme;
		private readonly Sprite nyangSprite;
		private readonly SurvivalUIKind nyangKind;
		private readonly Action onClose;
		private readonly Button closeButton;
		private readonly VisualElement timer;

		public ChestRewardScreen(UIRoot root, SurvivalUITheme theme, Sprite nyangSprite, SurvivalUIKind nyangKind, string closeText, Action onClose)
			: base(root, "ChestRewardScreen")
		{
			this.theme = theme;
			this.nyangSprite = nyangSprite;
			this.nyangKind = nyangKind;
			this.onClose = onClose;
			Root.AddToClassList("wm-reward--chest");
			AddPart(Head, new VisualElement(), "line");
			AddBadge(Head, theme.TermIcon(SurvivalTerm.ChestReward));
			AddPart(Head, new VisualElement(), "line");

			closeButton = new Button(Close);
			closeButton.AddToClassList("wm-menu-tile");
			closeButton.AddToClassList("wm-menu-action");
			closeButton.AddToClassList("wm-reward__close");
			Label label = new(closeText) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("wm-reward__close-label");
			closeButton.Add(label);
			// 저절로 닫힐 때까지 남은 시간
			timer = new VisualElement { pickingMode = PickingMode.Ignore };
			timer.AddToClassList("wm-reward__timer");
			closeButton.Add(timer);
			Actions.Add(closeButton);
		}

		// 공개 연출을 시작했으면 true
		public bool Show(IReadOnlyList<ChestReward> rewards, IReadOnlyList<CardData> heldCards, RewardRevealTiming fullTiming, RewardRevealTiming shortTiming)
		{
			List<VisualElement> cards = new(rewards.Count);
			List<CardRevealTier> tiers = new(rewards.Count);
			for (int i = 0; i < rewards.Count; i++)
			{
				ChestReward reward = rewards[i];
				if (reward.Card == null)
				{
					cards.Add(new RewardIconCard(nyangSprite, theme.Style(nyangKind), false, $"+{reward.Nyang}"));
					tiers.Add(CardRevealTier.Common);
					continue;
				}
				cards.Add(CreateCard(reward, HeldBefore(rewards, heldCards, i)));
				tiers.Add(UICardRevealDirector.TierOf(reward.Card, reward.IsEvolution));
			}
			Row.SetCards(cards);
			SetTimer(1f);

			Open();
			FocusNextFrame(closeButton);
			return Reveal.Play(theme.Reveal.Chest, fullTiming, shortTiming, Row.Slots, tiers, theme.TermIcon(SurvivalTerm.ChestReward));
		}

		public void SetTimerVisible(bool isVisible) => timer.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

		public void SetTimer(float remainRatio) => timer.style.width = Length.Percent(remainRatio * 100f);

		// 보상은 여는 순간 이미 받은 카드에 들어 있음. 이 보상과 그 뒤 보상을 뺀 것이 받기 직전
		public static List<CardData> HeldBefore(IReadOnlyList<ChestReward> rewards, IReadOnlyList<CardData> heldCards, int index)
		{
			List<CardData> held = new(heldCards);
			for (int i = index; i < rewards.Count; i++)
			{
				CardData granted = rewards[i].Card;
				if (granted == null)
					continue;
				int last = held.FindLastIndex(card => card.ID == granted.ID);
				if (last >= 0)
					held.RemoveAt(last);
			}
			return held;
		}

		private static CardTooltipElement CreateCard(ChestReward reward, IReadOnlyList<CardData> heldBefore)
		{
			CardTooltipElement card = new() { focusable = false, pickingMode = PickingMode.Ignore };
			card.Bind(CardTooltipModel.From(reward.Card, heldBefore, null), reward.Card.Sprite);
			if (reward.IsEvolution)
			{
				card.AddToClassList(EVOLUTION_CLASS);
				card.Q(className: EVOLUTION_TAG_CLASS).style.display = DisplayStyle.Flex;
			}
			return card;
		}

		private void Close()
		{
			if (IsShown == false || Reveal.ConsumeBlockedChoice())
				return;
			UiSfx.Play(UiSfxEvent.Confirm);
			onClose();
		}

		// 누를 것이 확인 하나뿐
		protected override VisualElement Step(VisualElement focused, NavigationMoveEvent.Direction direction) => closeButton;
	}
}
