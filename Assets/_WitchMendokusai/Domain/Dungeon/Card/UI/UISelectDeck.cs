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
				deckSelectButtons[i].Init();
				deckSelectButtons[i].SetSlotIndex(i);
				deckSelectButtons[i].SetClickAction((slot) =>
				{
					if (reveal.ConsumeBlockedChoice())
						return;
					HideTooltip();
					cardManager.SelectDeck(slot.Index);
				});
				deckSelectButtons[i].SetSelectAction(OnSlotFocused);
			}
		}

		private void LateUpdate()
		{
			if (reveal != null && reveal.IsRevealing)
			{
				HideTooltip();
				return;
			}
			GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
			if (current == null)
			{
				HideTooltip();
				return;
			}
			for (int i = 0; i < deckSelectButtons.Count; i++)
			{
				if (deckSelectButtons[i] != null && deckSelectButtons[i].gameObject == current)
					return;
			}
			HideTooltip();
		}

		private void OnSlotFocused(UISlot slot)
		{
			if (slot == null || (reveal != null && reveal.IsRevealing))
				return;
			if (slot.TryGetComponent(out UIDeckChoiceView view) == false || view.TooltipData == null)
			{
				HideTooltip();
				return;
			}
			TooltipController controller = ResolveTooltipController();
			if (controller == null)
				return;
			Vector2 anchorPos = ComputeCardTooltipScreenPos((RectTransform)slot.transform);
			controller.ShowAnchored(view.TooltipData, anchorPos, TooltipMode.Detailed);
		}

		private void ShowFocusedSlotTooltip()
		{
			GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
			for (int i = 0; i < deckSelectButtons.Count; i++)
			{
				if (deckSelectButtons[i] != null && deckSelectButtons[i].gameObject == current)
				{
					OnSlotFocused(deckSelectButtons[i]);
					return;
				}
			}
		}

		private Vector2 ComputeCardTooltipScreenPos(RectTransform rect)
		{
			rect.GetWorldCorners(slotCorners);
			Canvas rootCanvas = GetComponentInParent<Canvas>();
			Camera uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
			Vector2 topRight = RectTransformUtility.WorldToScreenPoint(uiCamera, slotCorners[2]);
			return new Vector2(topRight.x, topRight.y - 8f);
		}

		private TooltipController ResolveTooltipController()
		{
			if (tooltipController == null)
				tooltipController = FindAnyObjectByType<TooltipController>(FindObjectsInactive.Include);
			return tooltipController;
		}

		private void HideTooltip()
		{
			if (tooltipController != null)
				tooltipController.Hide();
		}

		private void OnEnable() => UIHideWhileChatting.Request(this, true);

		private void OnDisable()
		{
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