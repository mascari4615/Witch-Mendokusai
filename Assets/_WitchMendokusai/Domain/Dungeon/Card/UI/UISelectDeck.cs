using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	public class UISelectDeck : UIPanel
	{
		[SerializeField] private Transform selectDeckPanelContent;
		[SerializeField] private List<UISlot> deckSelectButtons;
		// 패널이 튀어나오는 시간.
		[SerializeField] private float openAnimDuration = 0.5f;
		[SerializeField] private UICardChoiceActions actions;

		private UICardFocusSound focusSound;
		private UICardRevealDirector reveal;
		private TooltipController tooltipController;
		private UISlot hoveredSlot;
		private UISlot shownTooltipSlot;
		private readonly Vector3[] slotCorners = new Vector3[4];
		private readonly List<CardRevealEntry> revealEntries = new();
		private readonly HashSet<UISlot> newDeckSlots = new();

		public override bool IsFullscreen => true;
		public int ChoiceCount => deckSelectButtons.Count;

		public override void UpdateUI()
		{
			focusSound.Silence();
			actions.Refresh();
			actions.SetUpTarget(deckSelectButtons[0].Selectable);
			ApplyNavigation();

			// 연출을 끈 설정이나 공개 스킨 없음이면 예전 튀어나오기
			if (UIEffects.Enabled == false || PlayReveal() == false)
			{
				selectDeckPanelContent.localScale = Vector3.zero;
				selectDeckPanelContent.DOScale(Vector3.one, openAnimDuration).SetEase(Ease.OutBack).SetUpdate(true);
			}
			deckSelectButtons[0].Select();
		}

		private bool PlayReveal()
		{
			revealEntries.Clear();
			UIChoiceCard firstCard = null;
			foreach (UISlot slot in deckSelectButtons)
			{
				if (slot.gameObject.activeInHierarchy == false || slot.DataSO == null)
					continue;
				// 새 장비는 희귀로 예고
				CardRevealTier tier = newDeckSlots.Contains(slot) ? CardRevealTier.Rare : CardRevealTier.Common;
				revealEntries.Add(new CardRevealEntry((RectTransform)slot.transform, tier));
				firstCard ??= slot.GetComponent<UIDeckChoiceView>().ChoiceCard;
			}
			CardRevealSkin skin = firstCard != null ? firstCard.Theme.Reveal.SelectDeck : null;
			return reveal.Play(skin, revealEntries);
		}

		protected override void OnInit()
		{
			UIDimBlurBackdrop.AttachTo(transform);
			CardManager cardManager = PanelGroup as CardManager;
			focusSound = UICardFocusSound.AttachTo(gameObject);
			reveal = UICardRevealDirector.AttachTo(gameObject, (RectTransform)transform, selectDeckPanelContent);
			reveal.Finished += ShowFocusedSlotTooltip;
			actions.Init(cardManager);
			actions.SetInputGate(reveal.ConsumeBlockedChoice);
			for (int i = 0; i < deckSelectButtons.Count; i++)
			{
				UISlot boundSlot = deckSelectButtons[i];
				boundSlot.Init();
				boundSlot.SetSlotIndex(i);
				boundSlot.SetClickAction((slot) =>
				{
					if (reveal.ConsumeBlockedChoice())
						return;
					HideTooltip();
					cardManager.SelectDeck(slot.Index);
				});
				boundSlot.SetSelectAction(OnSlotFocused);
				if (boundSlot.TryGetComponent(out UIDeckChoiceView view) && view.ChoiceCard != null)
				{
					view.ChoiceCard.HoverChanged += isHovering =>
					{
						if (isHovering)
							hoveredSlot = boundSlot;
						else if (hoveredSlot == boundSlot)
							hoveredSlot = null;
						RefreshTooltipForCurrentMode();
					};
				}
			}
		}

		private void LateUpdate()
		{
			RefreshTooltipForCurrentMode();
		}

		private void OnSlotFocused(UISlot slot) => RefreshTooltipForCurrentMode();

		private void ShowFocusedSlotTooltip() => RefreshTooltipForCurrentMode();

		// UI 입력 모드 규칙: 마우스 모드 = 호버 중에만 표시, 키보드/패드 모드 = 포커스 카드에 표시
		private void RefreshTooltipForCurrentMode()
		{
			if (reveal != null && reveal.IsRevealing)
			{
				HideTooltip();
				return;
			}
			UIInputDeviceMode mode = InputManager.Instance != null ? InputManager.Instance.UIInputMode : UIInputDeviceMode.Mouse;
			UISlot targetSlot = mode == UIInputDeviceMode.Mouse ? hoveredSlot : FindFocusedDeckSlot();
			if (targetSlot == null || targetSlot.gameObject.activeInHierarchy == false)
			{
				HideTooltip();
				return;
			}
			if (targetSlot == shownTooltipSlot)
				return;
			if (targetSlot.TryGetComponent(out UIDeckChoiceView view) == false || view.TooltipData == null)
			{
				HideTooltip();
				return;
			}
			TooltipController controller = ResolveTooltipController();
			if (controller == null)
				return;
			shownTooltipSlot = targetSlot;
			Rect cardScreenRect = ComputeCardScreenRect((RectTransform)targetSlot.transform);
			controller.ShowAnchoredOutsideRect(view.TooltipData, cardScreenRect, TooltipMode.Detailed);
		}

		private UISlot FindFocusedDeckSlot()
		{
			GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
			if (current == null)
				return null;
			for (int i = 0; i < deckSelectButtons.Count; i++)
			{
				if (deckSelectButtons[i] != null && deckSelectButtons[i].gameObject == current)
					return deckSelectButtons[i];
			}
			return null;
		}

		private Rect ComputeCardScreenRect(RectTransform rect)
		{
			rect.GetWorldCorners(slotCorners);
			Canvas rootCanvas = GetComponentInParent<Canvas>();
			Camera uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
			Vector2 bl = RectTransformUtility.WorldToScreenPoint(uiCamera, slotCorners[0]);
			Vector2 tr = RectTransformUtility.WorldToScreenPoint(uiCamera, slotCorners[2]);
			return Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
		}

		private TooltipController ResolveTooltipController()
		{
			if (tooltipController == null)
				tooltipController = FindAnyObjectByType<TooltipController>(FindObjectsInactive.Include);
			return tooltipController;
		}

		private void HideTooltip()
		{
			shownTooltipSlot = null;
			if (tooltipController != null)
				tooltipController.Hide();
		}

		private void OnUIInputModeChanged(UIInputDeviceMode _) => RefreshTooltipForCurrentMode();

		private void OnEnable()
		{
			hoveredSlot = null;
			shownTooltipSlot = null;
			if (InputManager.Instance != null)
				InputManager.Instance.OnUIInputModeChanged += OnUIInputModeChanged;
			UIHideWhileChatting.Request(this, true);
		}

		private void OnDisable()
		{
			hoveredSlot = null;
			if (InputManager.Instance != null)
				InputManager.Instance.OnUIInputModeChanged -= OnUIInputModeChanged;
			HideTooltip();
			UIHideWhileChatting.Request(this, false);
		}

		private void ApplyNavigation()
		{
			List<UISlot> visible = deckSelectButtons.FindAll(button => button.gameObject.activeInHierarchy);
			for (int i = 0; i < visible.Count; i++)
			{
				visible[i].SetNavigation(new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnLeft = i > 0 ? visible[i - 1].Selectable : null,
					selectOnRight = i < visible.Count - 1 ? visible[i + 1].Selectable : null,
					selectOnDown = actions.FirstEnabled,
				});
			}
		}

		public void SetDeckSelectButtons(List<EquipmentData> equipmentList, IReadOnlyList<CardData> selectedCards, ICollection<EquipmentData> newEquipments, SkillTreeCatalog skillTrees)
		{
			reveal.Cancel();
			newDeckSlots.Clear();
			for (int i = 0; i < deckSelectButtons.Count; i++)
			{
				if (i < equipmentList.Count && newEquipments.Contains(equipmentList[i]))
					newDeckSlots.Add(deckSelectButtons[i]);
				deckSelectButtons[i].transform.parent.gameObject.SetActive(i < equipmentList.Count);
				deckSelectButtons[i].SetActive(i < equipmentList.Count);
				if (i < equipmentList.Count)
				{
					deckSelectButtons[i].SetSlot(equipmentList[i]);
					deckSelectButtons[i].UpdateUI();
					deckSelectButtons[i].GetComponent<UIDeckChoiceView>().Set(equipmentList[i], skillTrees.CardsFor(equipmentList[i]), selectedCards, newEquipments.Contains(equipmentList[i]), skillTrees.Find(equipmentList[i].ID));
				}
				else
				{
					deckSelectButtons[i].SetSlot(null);
				}
			}
		}
	}
}