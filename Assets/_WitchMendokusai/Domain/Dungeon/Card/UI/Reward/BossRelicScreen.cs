using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 보스 유물 고르기 화면. 정지, 숫자 키, 고른 뒤 처리는 UIBossRelicChoice
	public sealed class BossRelicScreen : RewardScreen
	{
		private readonly List<BossRelicCard> cards = new();

		// 씬이 내려가면 UIRoot 가 층에서 떼어 냄
		public bool IsAttached => Root.panel != null;

		public BossRelicScreen(UIRoot root, string title) : base(root, "BossRelicScreen")
		{
			AddPart(Head, new VisualElement(), "line");
			AddPart(Head, new Label(title), "title");
			AddPart(Head, new VisualElement(), "line");
			// 고르기 전에는 못 닫음
			Root.RegisterCallback<NavigationCancelEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
		}

		public void Show(IReadOnlyList<RunRelicId> options, IReadOnlyList<Action> picks)
		{
			cards.Clear();
			for (int i = 0; i < options.Count; i++)
			{
				BossRelicCard card = new(RunRelicInventory.SpecOf(options[i]));
				Action pick = picks[i];
				card.RegisterCallback<ClickEvent>(_ => Choose(pick));
				card.RegisterCallback<NavigationSubmitEvent>(_ => Choose(pick));
				card.RegisterCallback<PointerEnterEvent>(_ => card.Focus());
				RegisterFocusSound(card);
				cards.Add(card);
			}
			Row.SetCards(cards);
			Open();
			FocusFirst(cards[0]);
		}

		// 닫힌 뒤 이어지는 확인 키는 버림
		private void Choose(Action pick)
		{
			if (IsShown)
				pick();
		}

		protected override VisualElement Step(VisualElement focused, NavigationMoveEvent.Direction direction)
		{
			int index = cards.FindIndex(card => card == focused);
			if (index < 0)
				return cards[0];
			return direction switch
			{
				NavigationMoveEvent.Direction.Left when index > 0 => cards[index - 1],
				NavigationMoveEvent.Direction.Right when index < cards.Count - 1 => cards[index + 1],
				_ => null,
			};
		}
	}
}
