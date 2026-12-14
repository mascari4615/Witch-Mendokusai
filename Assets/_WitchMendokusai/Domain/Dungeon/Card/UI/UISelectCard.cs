using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WitchMendokusai
{
	public class UISelectCard : UIPanel
	{
		[SerializeField] private Transform deckPanelContent;
		[SerializeField] private List<UICardSlot> cardSelectButtons;
		// 패널이 튀어나오는 시간.
		[SerializeField] private float openAnimDuration = 0.5f;
		[SerializeField] private UIDeckTabs deckTabs;
		[SerializeField] private UICardChoiceActions actions;
		[SerializeField] private UIEvolutionStrip evolutionStrip;
		[SerializeField] private UIChestReward chestReward;
		// 옆 패널 없이 가운데 정렬할 때의 확대 배율
		[SerializeField] private float centeredScale = 1.1f;
		// 화면이 열린 직후의 고르기 입력을 버리는 시간. 공격하던 클릭이 카드를 고르지 않게
		[SerializeField] private float choiceGuardSeconds = 0.4f;

		private UICardFocusSound focusSound;
		private UICardRevealDirector reveal;
		private Sequence receipt;
		private UICardSlot receivingSlot;
		private Vector3 receiptHome;
		private Vector3 receiptScale;
		private float cardPitch;
		private int shownCardCount;
		private readonly List<CardRevealEntry> revealEntries = new();
		private SkillTree cachedSkillTree;
		private EquipmentData cachedEquipment;
		private IReadOnlyList<EquipmentData> cachedEquipments;
		private IReadOnlyList<CardData> cachedSelectedCards;
		private IReadOnlyList<CardData> cachedOfferedCards;
		private SkillTreeCatalog cachedSkillTrees;
		private IReadOnlyList<CardData> cachedDeckCards;
		private CardChoiceScreen choiceScreen;

		public override bool IsFullscreen => true;
		public bool IsChestRevealing => chestReward.IsRevealing;

		public override void UpdateUI()
		{
			focusSound.Silence();
			CardManager cardManager = PanelGroup as CardManager;
			evolutionStrip.Set(cardManager.GetEvolutionProgress());
			actions.ExitBanMode();
			ApplyNavigation(cardManager.OfferedCardCount);
			if (ShowChoiceScreen(cardManager))
				return;

			// 연출을 끈 설정이나 공개 스킨 없음이면 예전 튀어나오기
			if (UIEffects.Enabled == false || PlayReveal() == false)
			{
				deckPanelContent.localScale = Vector3.zero;
				deckPanelContent.DOScale(Vector3.one * ContentScale, openAnimDuration).SetEase(Ease.OutBack).SetUpdate(true);
			}
			// 첫 카드 포커스. 공개가 먼저 시작돼야 선택 정보가 공개 전에 뜨지 않음
			cardSelectButtons[0].Select();
		}

		// 형태 카드 둘레의 빛은 공개 연출이 끝난 뒤에 켬 (연출이 없거나 다시 뽑았을 때는 바로)
		private void LateUpdate()
		{
			if (reveal == null || reveal.IsRevealing)
				return;
			foreach (UICardSlot slot in cardSelectButtons)
				if (slot.ChoiceView.FormFace != null)
					slot.ChoiceView.FormFace.Reveal();
		}

		private void RegisterCardHotkeys()
		{
			if (InputManager.TryGetExistingInstance(out InputManager im))
			{
				im.RegisterInputEvent(InputEventType.HotbarSlot1, InputEventResponseType.Performed, OnCardHotkey1);
				im.RegisterInputEvent(InputEventType.HotbarSlot2, InputEventResponseType.Performed, OnCardHotkey2);
				im.RegisterInputEvent(InputEventType.HotbarSlot3, InputEventResponseType.Performed, OnCardHotkey3);
			}
		}

		private void UnregisterCardHotkeys()
		{
			if (InputManager.TryGetExistingInstance(out InputManager im))
			{
				im.UnregisterInputEvent(InputEventType.HotbarSlot1, InputEventResponseType.Performed, OnCardHotkey1);
				im.UnregisterInputEvent(InputEventType.HotbarSlot2, InputEventResponseType.Performed, OnCardHotkey2);
				im.UnregisterInputEvent(InputEventType.HotbarSlot3, InputEventResponseType.Performed, OnCardHotkey3);
			}
		}

		private void OnCardHotkey1() => SelectCardByHotkeyIndex(0);
		private void OnCardHotkey2() => SelectCardByHotkeyIndex(1);
		private void OnCardHotkey3() => SelectCardByHotkeyIndex(2);

		private void SelectCardByHotkeyIndex(int hotkeyIndex)
		{
			if (choiceScreen != null && choiceScreen.IsShown)
			{
				if (UIDeckTreeFullscreenOverlay.IsOpen == false)
					choiceScreen.Choose(hotkeyIndex);
				return;
			}
			if (IsShowing == false || UIDeckTreeFullscreenOverlay.IsOpen || (reveal != null && reveal.IsRevealing) || chestReward.IsOpen || actions.IsBanMode || ConsumeInput())
				return;
			CardManager cardManager = PanelGroup as CardManager;
			if (cardManager == null || hotkeyIndex < 0 || hotkeyIndex >= cardSelectButtons.Count)
				return;
			UICardSlot targetSlot = cardSelectButtons[hotkeyIndex];
			if (targetSlot != null && targetSlot.gameObject.activeSelf && targetSlot.DataSO is CardData)
				ReceiveCard(targetSlot, cardManager);
		}

		// 레벨업 강화 카드는 UI Toolkit 화면이 그림. 옛 uGUI 카드는 숨기고 판정 통로만 같이 씀
		private bool ShowChoiceScreen(CardManager cardManager)
		{
			UIRoot root = UIRoot.Instance;
			if (root == null || cachedOfferedCards == null || chestReward.IsOpen)
				return false;
			choiceScreen ??= new CardChoiceScreen(root, choiceGuardSeconds);
			SetOldCardsVisible(false);
			choiceScreen.Show(cardManager, actions, cachedOfferedCards, cachedSelectedCards, cachedDeckCards, cachedEquipment, OpenFullscreenDeckTree);
			return true;
		}

		private void SetOldCardsVisible(bool visible)
		{
			for (int i = 0; i < cardSelectButtons.Count; i++)
				CardHolder(i).gameObject.SetActive(visible);
			actions.gameObject.SetActive(visible);
			actions.SetTitleVisible(visible);
			evolutionStrip.gameObject.SetActive(visible);
		}

		private void OnDestroy() => choiceScreen?.Dispose();

		private bool PlayReveal()
		{
			if (devPending != null)
			{
				DevRevealRequest request = devPending;
				devPending = null;
				DevReplay(request);
				return true;
			}
			revealEntries.Clear();
			CardManager cardManager = PanelGroup as CardManager;
			foreach (UICardSlot slot in cardSelectButtons)
			{
				if (slot.gameObject.activeSelf == false || slot.DataSO is not CardData card)
					continue;
				FormCardLook formLook = cardManager.FormLookOf(card);
				revealEntries.Add(new CardRevealEntry((RectTransform)slot.transform, UICardRevealDirector.TierOf(card), formLook?.Main, formLook?.Back, formLook?.BackEffect));
			}
			return reveal.Play(Theme.Reveal.SelectCard, revealEntries, chained: cardManager.IsChainedChoice);
		}

		public SurvivalUITheme Theme => cardSelectButtons[0].ChoiceView.ChoiceCard.Theme;
		public bool IsShowing => gameObject.activeInHierarchy;

		// 개발 창 reveal. 다음 공개를 이 스킨과 등급으로
		public sealed class DevRevealRequest
		{
			public CardRevealSkin Skin;
			public bool Chained;
			// null 이면 실제 카드 등급
			public CardRevealTier? Best;
		}

		private static DevRevealRequest devPending;

		public static void DevQueue(DevRevealRequest request) => devPending = request;

		// 지금 열린 카드로 다시 공개. 등급을 정하면 가운데 칸이 그 등급, 영웅이면 왼쪽 희귀
		public void DevReplay(DevRevealRequest request)
		{
			revealEntries.Clear();
			int index = 0;
			foreach (UICardSlot slot in cardSelectButtons)
			{
				CardData card = slot.DataSO as CardData;
				if (slot.gameObject.activeSelf == false || card == null)
					continue;
				CardRevealTier tier = UICardRevealDirector.TierOf(card);
				if (request.Best.HasValue)
					tier = index == 1 ? request.Best.Value : index == 0 && request.Best.Value >= CardRevealTier.Epic ? CardRevealTier.Rare : CardRevealTier.Common;
				slot.ChoiceView.ShowTier(tier);
				revealEntries.Add(new CardRevealEntry((RectTransform)slot.transform, tier));
				index++;
			}
			reveal.PlayExact(request.Skin, revealEntries, chained: request.Chained);
		}

		private void ShowSelectedInfo()
		{
			GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
			foreach (UICardSlot slot in cardSelectButtons)
				if (slot.gameObject == selected && slot.DataSO is CardData card)
					deckTabs.ShowInfo(card, slot.ChoiceDetail);
		}

		protected override void OnInit()
		{
			UIDimBlurBackdrop.AttachTo(transform);
			CardManager cardManager = PanelGroup as CardManager;
			focusSound = UICardFocusSound.AttachTo(gameObject, selected => chestReward.IsOpen || deckTabs.IsTabButton(selected));
			reveal = UICardRevealDirector.AttachTo(gameObject, (RectTransform)transform, deckPanelContent);
			reveal.Finished += ShowSelectedInfo;
			actions.Init(cardManager);
			actions.SetInputGate(ConsumeInput);
			actions.SetDeckTreeAction(OpenFullscreenDeckTree);
			if (deckTabs != null)
				deckTabs.gameObject.SetActive(false);
			shownCardCount = cardSelectButtons.Count;
			// 프리팹의 칸 간격. 가운데 정렬이 위치를 바꾸기 전에 읽어 둠
			if (cardSelectButtons.Count > 1)
				cardPitch = CardHolder(1).anchoredPosition.x - CardHolder(0).anchoredPosition.x;
			CenterCardSelectionLayout();
			chestReward.Bind(cardManager);
			for (int i = 0; i < cardSelectButtons.Count; i++)
			{
				// cardSelectAction: (slot) => { SelectCard(cardSlots[i].Artifact as Card); }
				// 원래 위 코드를 썼는데, 클로저 문제로 인해 아래처럼 바꿈
				cardSelectButtons[i].Init();
				cardSelectButtons[i].SetClickAction((slot) =>
				{
					if (ConsumeInput())
						return;
					if (actions.IsBanMode)
					{
						CardData target = slot.DataSO as CardData;
						if (cardManager.BanCard(target))
						{
							UiSfx.Play(UiSfxEvent.Blocked);
						}
						else
						{
							UiSfx.Play(UiSfxEvent.PurchaseFail);
							actions.ShowBanDenied(cardManager.BanDeniedText(target));
						}
					}
					else
						ReceiveCard((UICardSlot)slot, cardManager);
				});
				cardSelectButtons[i].SetSelectAction((slot) =>
				{
					// 공개 중 정보 표시는 결과 노출, 끝난 뒤로 미룸
					if (receipt == null && reveal.IsRevealing == false && slot.DataSO is CardData card)
						deckTabs.ShowInfo(card, (slot as UICardSlot).ChoiceDetail);
				});
			}
		}
		
		private bool IsSidePanelShown => deckTabs != null && deckTabs.gameObject.activeInHierarchy;
		private float ContentScale => IsSidePanelShown ? 1f : centeredScale;
		private RectTransform CardHolder(int index) => (RectTransform)cardSelectButtons[index].transform.parent;

		private void CenterCardSelectionLayout()
		{
			if (IsSidePanelShown)
				return;
			if (deckPanelContent is RectTransform contentRect)
			{
				contentRect.anchoredPosition = new Vector2(0f, contentRect.anchoredPosition.y);
				contentRect.localScale = Vector3.one * centeredScale;
			}
			CenterCards();
			if (actions != null)
				actions.CenterLayoutForFullscreen();
		}

		// 보이는 장수만큼 화면 가운데에 좌우 대칭으로 배치
		private void CenterCards()
		{
			for (int i = 0; i < shownCardCount; i++)
			{
				RectTransform holder = CardHolder(i);
				holder.anchorMin = new Vector2(0.5f, holder.anchorMin.y);
				holder.anchorMax = new Vector2(0.5f, holder.anchorMax.y);
				float center = (i - (shownCardCount - 1) * 0.5f) * cardPitch;
				float pivotShift = (holder.pivot.x - 0.5f) * holder.rect.width * holder.localScale.x;
				holder.anchoredPosition = new Vector2(center + pivotShift, holder.anchoredPosition.y);
			}
		}

		private void OnEnable()
		{
			UIHideWhileChatting.Request(this, true);
			RegisterCardHotkeys();
			CenterCardSelectionLayout();
		}

		private void OpenFullscreenDeckTree()
		{
			UIDeckTreeFullscreenOverlay.Show(
				cachedSkillTree,
				cachedEquipment,
				cachedEquipments,
				cachedSelectedCards,
				cachedOfferedCards,
				cachedSkillTrees,
				onClosed: () =>
				{
					if (choiceScreen != null && choiceScreen.IsShown)
						choiceScreen.FocusCards();
					else if (IsShowing && cardSelectButtons.Count > 0 && cardSelectButtons[0] != null)
						cardSelectButtons[0].Select();
				});
		}

		private bool ConsumeInput() => receipt != null || UIDeckTreeFullscreenOverlay.IsOpen || reveal.ConsumeBlockedChoice();

		private void ReceiveCard(UICardSlot slot, CardManager manager)
		{
			CardData card = slot.DataSO as CardData;
			if (card == null)
				return;
			if (UIEffects.Enabled == false)
			{
				manager.SelectCard(card);
				return;
			}

			Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
			int before = manager.HeldCount(card);
			RectTransform rect = (RectTransform)slot.transform;
			RectTransform target = actions.DeckTreeButtonRect != null ? actions.DeckTreeButtonRect : deckTabs.ReceiptTarget(card);
			receivingSlot = slot;
			receiptHome = rect.localPosition;
			receiptScale = rect.localScale;
			receipt = DOTween.Sequence().SetUpdate(true);
			slot.ChoiceView.ChoiceCard.PlayConfirm();
			if (slot.ChoiceView.FormFace != null)
				slot.ChoiceView.FormFace.PlayPicked(canvas);
			foreach (UICardSlot other in cardSelectButtons)
			{
				if (other == slot || other.gameObject.activeSelf == false)
					continue;
				if (other.TryGetComponent(out CanvasGroup group) == false)
					group = other.gameObject.AddComponent<CanvasGroup>();
				receipt.Insert(0f, group.DOFade(0.26f, 0.16f));
			}

			receipt.Insert(0f, rect.DOScale(receiptScale * 1.1f, 0.17f).SetEase(Ease.OutQuad));
			receipt.Insert(0f, rect.DOLocalMoveY(receiptHome.y + 16f, 0.17f));
			receipt.Insert(0.36f, rect.DOMove(target.TransformPoint(target.rect.center), 0.38f).SetEase(Ease.InOutCubic));
			receipt.Insert(0.36f, rect.DOScale(receiptScale * 0.14f, 0.38f).SetEase(Ease.InQuad));
			receipt.OnComplete(() =>
			{
				receipt = null;
				RestoreChoice();
				manager.SelectCard(card);
				int count = manager.HeldCount(card);
				if (count > before && canvas != null)
					slot.ChoiceView.ShowReceipt(card, count, canvas);
			});
		}

		private void RestoreChoice()
		{
			if (receivingSlot == null)
				return;
			receipt?.Kill();
			receipt = null;
			receivingSlot.transform.localPosition = receiptHome;
			receivingSlot.transform.localScale = receiptScale;
			receivingSlot = null;
			foreach (UICardSlot slot in cardSelectButtons)
				if (slot.TryGetComponent(out CanvasGroup group))
					group.alpha = 1f;
		}

		private void OnDisable()
		{
			UIDeckTreeFullscreenOverlay.Close();
			UnregisterCardHotkeys();
			RestoreChoice();
			UIHideWhileChatting.Request(this, false);
			choiceScreen?.Hide();
		}

		private void ApplyNavigation(int count)
		{
			actions.Refresh();
			actions.SetUpTarget(cardSelectButtons[0].Selectable);
			bool sidePanelVisible = deckTabs != null && deckTabs.gameObject.activeInHierarchy;
			int visibleCount = Mathf.Min(count, cardSelectButtons.Count);
			for (int i = 0; i < visibleCount; i++)
			{
				cardSelectButtons[i].SetNavigation(new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnLeft = i > 0 ? cardSelectButtons[i - 1].Selectable : null,
					selectOnRight = i < visibleCount - 1 ? cardSelectButtons[i + 1].Selectable : (sidePanelVisible ? deckTabs.CurrentTabButton : null),
					selectOnDown = actions.FirstEnabled,
				});
			}
			if (visibleCount > 0 && sidePanelVisible)
				deckTabs.SetCardNeighbor(cardSelectButtons[visibleCount - 1].Selectable);
		}

		public void SetSkillTree(SkillTree tree, EquipmentData equipment, IReadOnlyList<CardData> selectedCards, IReadOnlyList<CardData> offeredCards)
		{
			cachedSkillTree = tree;
			cachedEquipment = equipment;
			cachedSelectedCards = selectedCards;
			cachedOfferedCards = offeredCards;
			if (deckTabs != null && deckTabs.gameObject.activeInHierarchy)
				deckTabs.SetSkillTree(tree, equipment, selectedCards, offeredCards);
		}

		public void SetCardSelectButtons(List<CardData> cardDataList, EquipmentData equipment, IReadOnlyList<EquipmentData> equipments, IReadOnlyList<CardData> selectedCards, IReadOnlyList<CardData> deckCards, SkillTreeCatalog skillTrees)
		{
			RestoreChoice();
			reveal.Cancel();
			cachedEquipment = equipment;
			cachedEquipments = equipments;
			cachedSelectedCards = selectedCards;
			cachedOfferedCards = cardDataList;
			cachedSkillTrees = skillTrees;
			cachedDeckCards = deckCards;
			shownCardCount = Mathf.Min(cardDataList.Count, cardSelectButtons.Count);
			CenterCardSelectionLayout();
			if (deckTabs != null && deckTabs.gameObject.activeInHierarchy)
				deckTabs.SetOverview(equipments, selectedCards, skillTrees);
			ApplyNavigation(cardDataList.Count);
			for (int i = 0; i < cardSelectButtons.Count; i++)
			{
				cardSelectButtons[i].SetActive(i < cardDataList.Count);
				if (i < cardDataList.Count)
				{
					cardSelectButtons[i].SetChoice(cardDataList[i], equipment, selectedCards, deckCards, ((CardManager)PanelGroup).FormLookOf(cardDataList[i]));
					cardSelectButtons[i].UpdateUI();
				}
				else
				{
					cardSelectButtons[i].SetChoice(null, equipment, selectedCards, deckCards, null);
				}
			}
		}
	}
}
