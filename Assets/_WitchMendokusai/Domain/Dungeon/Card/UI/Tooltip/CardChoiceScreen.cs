using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 레벨업 강화 고르기 화면. 무엇을 고를 수 있는지와 그 결과는 CardManager 가 정함
	public sealed class CardChoiceScreen : IDisposable
	{
		private readonly FullScreenFrame frame;
		private readonly Label title;
		private readonly VisualElement cardRow;
		private readonly Button rerollButton;
		private readonly Button skipButton;
		private readonly Button banButton;
		private readonly Button treeButton;
		private readonly List<CardTooltipElement> cardElements = new();
		private readonly List<CardData> offered = new();
		private readonly float guardSeconds;

		private CardManager cardManager;
		private UICardChoiceActions texts;
		private Action openTree;
		private bool banning;
		private float shownAt;

		public bool IsShown { get; private set; }

		public CardChoiceScreen(UIRoot root, float guardSeconds)
		{
			this.guardSeconds = guardSeconds;
			frame = root.CreateFullScreenFrame(root.ScreenLayer, "CardChoiceScreen");
			frame.Root.AddToClassList("wm-cardchoice");
			// 안전 영역 칸은 절대 배치라 뿌리의 가운데 정렬을 안 받음
			frame.Content.AddToClassList("wm-cardchoice__content");

			title = Add(frame.Content, new Label(), "title");
			cardRow = Add(frame.Content, new VisualElement(), "cards");
			VisualElement actionRow = Add(frame.Content, new VisualElement(), "actions");
			rerollButton = Add(actionRow, new Button(Reroll), "button");
			skipButton = Add(actionRow, new Button(Skip), "button");
			banButton = Add(actionRow, new Button(ToggleBan), "button");
			treeButton = Add(actionRow, new Button(OpenTree) { text = "덱 / 스킬트리" }, "button");

			frame.Root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			frame.Root.style.display = DisplayStyle.None;
		}

		public void Show(CardManager manager, UICardChoiceActions actionTexts, IReadOnlyList<CardData> offeredCards,
			IReadOnlyList<CardData> selectedCards, IReadOnlyList<CardData> deckCards, EquipmentData equipment, Action openDeckTree)
		{
			cardManager = manager;
			texts = actionTexts;
			openTree = openDeckTree;
			banning = false;

			offered.Clear();
			offered.AddRange(offeredCards);
			cardElements.Clear();
			cardRow.Clear();
			for (int i = 0; i < offered.Count; i++)
			{
				CardData card = offered[i];
				CardTooltipElement element = new();
				Sprite sprite = card.Sprite != null || equipment == null ? card.Sprite : equipment.Sprite;
				element.Bind(CardTooltipModel.From(card, selectedCards, deckCards), sprite);
				int index = i;
				element.RegisterCallback<ClickEvent>(_ => Choose(index));
				element.RegisterCallback<NavigationSubmitEvent>(_ => Choose(index));
				element.RegisterCallback<PointerEnterEvent>(_ => element.Focus());
				element.AddToClassList(UIMotion.RISE);
				cardElements.Add(element);
				cardRow.Add(element);
				UIMotion.Show(element);
			}

			shownAt = Time.unscaledTime;
			IsShown = true;
			frame.Root.style.display = DisplayStyle.Flex;
			frame.Root.BringToFront();
			Refresh();
			FocusCards();
		}

		public void Hide()
		{
			IsShown = false;
			frame.Root.style.display = DisplayStyle.None;
		}

		public void Dispose() => frame.Root.RemoveFromHierarchy();

		// 배치 계산 전에는 포커스가 안 잡혀 다음 프레임에
		public void FocusCards()
		{
			if (cardElements.Count > 0)
				frame.Root.schedule.Execute(() => cardElements[0].Focus());
		}

		public void Choose(int index)
		{
			if (Blocked() || index < 0 || index >= offered.Count)
				return;
			CardData card = offered[index];
			if (banning == false)
			{
				UiSfx.Play(UiSfxEvent.Confirm);
				cardManager.SelectCard(card);
				return;
			}
			if (cardManager.BanCard(card))
			{
				UiSfx.Play(UiSfxEvent.Blocked);
			}
			else
			{
				UiSfx.Play(UiSfxEvent.PurchaseFail);
				string denied = cardManager.BanDeniedText(card);
				if (string.IsNullOrEmpty(denied) == false)
					title.text = denied;
			}
		}

		private bool Blocked() => IsShown == false || Time.unscaledTime - shownAt < guardSeconds;

		private void Refresh()
		{
			title.text = banning ? texts.BanTitle : texts.NormalTitle;
			rerollButton.text = texts.RerollText;
			skipButton.text = texts.SkipText;
			banButton.text = texts.BanText(banning);
			rerollButton.SetEnabled(cardManager.CanReroll);
			skipButton.SetEnabled(cardManager.CanSkip);
			banButton.SetEnabled(cardManager.BansLeft > 0);
		}

		private void Reroll()
		{
			if (Blocked())
				return;
			if (cardManager.RerollCards())
				UiSfx.Play(UiSfxEvent.Reroll);
		}

		private void Skip()
		{
			if (Blocked())
				return;
			if (cardManager.SkipLevelUp())
				UiSfx.Play(UiSfxEvent.Cancel);
		}

		private void ToggleBan()
		{
			if (Blocked())
				return;
			banning = banning == false;
			UiSfx.Play(banning ? UiSfxEvent.Confirm : UiSfxEvent.Cancel);
			Refresh();
			if (banning)
				FocusCards();
		}

		private void OpenTree()
		{
			if (Blocked())
				return;
			UiSfx.Play(UiSfxEvent.Tab);
			openTree?.Invoke();
		}

		// 카드 줄과 버튼 줄 두 줄뿐이라 좌우는 같은 줄, 위아래는 줄 바꿈
		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			List<VisualElement> cards = new(cardElements);
			List<VisualElement> buttons = new();
			foreach (Button button in new[] { rerollButton, skipButton, banButton, treeButton })
				if (button.enabledSelf)
					buttons.Add(button);

			VisualElement focused = frame.Root.focusController?.focusedElement as VisualElement;
			bool onButtons = buttons.Contains(focused);
			List<VisualElement> row = onButtons ? buttons : cards;
			int index = row.IndexOf(focused);
			VisualElement next = evt.direction switch
			{
				NavigationMoveEvent.Direction.Left when index > 0 => row[index - 1],
				NavigationMoveEvent.Direction.Right when index >= 0 && index < row.Count - 1 => row[index + 1],
				NavigationMoveEvent.Direction.Down when onButtons == false && buttons.Count > 0 => buttons[0],
				NavigationMoveEvent.Direction.Up when onButtons && cards.Count > 0 => cards[0],
				_ => null,
			};
			if (index < 0 && cards.Count > 0)
				next = cards[0];

			next?.Focus();
			evt.StopPropagation();
			frame.Root.focusController?.IgnoreEvent(evt);
		}

		private static T Add<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"wm-cardchoice__{part}");
			parent.Add(child);
			return child;
		}
	}
}
