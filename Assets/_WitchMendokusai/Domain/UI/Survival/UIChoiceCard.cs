using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace WitchMendokusai
{
	// 레벨업과 카드 선택 칸의 호버, 선택, 등장 연출
	public class UIChoiceCard : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private RectTransform lifted;
		[SerializeField] private Image outline;
		[SerializeField] private Image band;
		[SerializeField] private TextMeshProUGUI bandText;
		[SerializeField] private GameObject selectedFrame;
		[SerializeField] private GameObject sheen;
		[SerializeField] private UIBurst burst;
		[SerializeField] private Button button;

		private SurvivalUIKind kind;
		private bool isSelected;
		private bool isHovered;
		private Tween moveTween;

		public SurvivalUITheme Theme => theme;
		public bool IsHovered => isHovered;
		public event Action<bool> HoverChanged = delegate { };

		public void SetBandVisible(bool visible)
		{
			if (band != null)
				band.gameObject.SetActive(visible);
			if (bandText != null)
				bandText.gameObject.SetActive(visible);
		}

		public void SetKind(SurvivalUIKind newKind)
		{
			kind = newKind;
			ApplyState();
		}

		public void PlayConfirm()
		{
			burst.Play(theme.Style(kind).Main);
		}

		public void OnSelect(BaseEventData eventData)
		{
			isSelected = true;
			ApplyState();
			Move(ComputeTargetLift(isSelected, isHovered, theme.HoverLift));
			if (eventData != null)
				burst.Play(theme.Style(kind).Main, 8);
		}

		public void OnDeselect(BaseEventData eventData)
		{
			isSelected = false;
			ApplyState();
			Move(ComputeTargetLift(isSelected, isHovered, theme.HoverLift));
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			isHovered = true;
			button.Select();
			Move(ComputeTargetLift(isSelected, isHovered, theme.HoverLift));
			HoverChanged(true);
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			isHovered = false;
			Move(ComputeTargetLift(isSelected, isHovered, theme.HoverLift));
			HoverChanged(false);
		}

		// 선택 또는 마우스 호버 상태에 따른 카드 상승 높이
		public static float ComputeTargetLift(bool isSelected, bool isHovered, float hoverLift)
			=> (isSelected || isHovered) ? hoverLift : 0f;

		private void Update()
		{
			if (isSelected)
				UIEffects.TickShaderTime();
		}

		private void OnDisable()
		{
			moveTween?.Kill();
			transform.DOKill();
			transform.localScale = Vector3.one;
			lifted.anchoredPosition = Vector2.zero;
			isSelected = false;
			isHovered = false;
			ApplyState();
		}

		private void Move(float offset)
		{
			moveTween?.Kill();
			if (UIEffects.Enabled)
				moveTween = lifted.DOAnchorPosY(offset, theme.HoverDuration).SetUpdate(true);
			else
				lifted.anchoredPosition = new Vector2(0f, offset);
		}

		private void ApplyState()
		{
			SurvivalUITheme.KindStyle style = theme.Style(kind);
			outline.DOKill();
			outline.color = OutlineColor();
			band.color = style.Dark;
			bandText.color = theme.BandText;
			selectedFrame.SetActive(isSelected);
			sheen.SetActive(isSelected && UIEffects.Enabled);
		}

		private Color OutlineColor() => isSelected ? theme.SelectedLine : kind == SurvivalUIKind.Advanced ? theme.Style(kind).Main : theme.IdleLine;
	}
}
