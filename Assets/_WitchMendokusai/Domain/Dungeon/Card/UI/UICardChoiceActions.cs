using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 레벨업 화면의 리롤, 스킵, 차단 버튼과 잔여 횟수. 덱 화면은 스킵만 사용
	public class UICardChoiceActions : MonoBehaviour
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private Button rerollButton;
		[SerializeField] private Button skipButton;
		[SerializeField] private Button banButton;
		[SerializeField] private TextMeshProUGUI rerollLabel;
		[SerializeField] private TextMeshProUGUI skipLabel;
		[SerializeField] private TextMeshProUGUI banLabel;
		[SerializeField] private TextMeshProUGUI title;
		[SerializeField] private string rerollFormat = "리롤 {0}";
		[SerializeField] private string skipFormat = "스킵 {0}";
		[SerializeField] private string banFormat = "차단 {0}";
		[SerializeField] private string banCancelText = "차단 취소";
		[SerializeField] private string banTitle = "차단할 카드를 고르세요";
		[SerializeField] private string cardChoiceTitle = "강화";
		[SerializeField] private string cardBanTitle = "차단";
		[SerializeField] private string pickText = "선택 Enter";
		[SerializeField] private string banPickText = "차단 Enter";
		[SerializeField] private Color enabledText = Color.white;
		[SerializeField] private Color disabledText = Color.gray;

		private CardManager cardManager;
		private Selectable upTarget;
		private string normalTitle;
		private Button deckTreeButton;
		private TextMeshProUGUI deckTreeLabel;
		private Action onOpenDeckTree;
		// 카드 등장 연출 중 입력 관문. 참이면 입력 소비
		private Func<bool> consumeBlocked = () => false;

		public bool IsBanMode { get; private set; }
		public RectTransform DeckTreeButtonRect => deckTreeButton != null ? (RectTransform)deckTreeButton.transform : null;

		public void Init(CardManager manager)
		{
			cardManager = manager;
			skipButton.onClick.AddListener(OnSkip);
			UITermIcon.Attach(skipLabel, theme, SurvivalTerm.Skip);
			if (rerollButton != null)
			{
				rerollButton.onClick.AddListener(OnReroll);
				banButton.onClick.AddListener(OnBanToggle);
				normalTitle = title.text;
				UITermIcon.Attach(rerollLabel, theme, SurvivalTerm.Reroll);
				UITermIcon.Attach(banLabel, theme, SurvivalTerm.Ban);
			}
		}

		public void SetInputGate(Func<bool> gate) => consumeBlocked = gate;

		// UI Toolkit 고르기 화면이 읽는 표시 문구. 문구의 정본은 여기 직렬화 값 하나
		public string BanTitle => banTitle;
		public string CardChoiceTitle(bool banning) => banning ? cardBanTitle : cardChoiceTitle;
		public string PickText(bool banning) => banning ? banPickText : pickText;
		public string RerollText => string.Format(rerollFormat, cardManager.RerollsLeft);
		public string SkipText => string.Format(skipFormat, cardManager.SkipsLeft);
		public string BanText(bool banning) => banning ? banCancelText : string.Format(banFormat, cardManager.BansLeft);

		// 카드 선택 하단 줄(리롤·스킵·차단 옆)에 전체화면 덱/스킬트리 버튼 생성 및 연결
		public void SetDeckTreeAction(Action openAction)
		{
			onOpenDeckTree = openAction;
			if (openAction == null)
			{
				if (deckTreeButton != null)
					deckTreeButton.gameObject.SetActive(false);
				ApplyNavigation();
				return;
			}
			if (deckTreeButton == null)
			{
				Button template = banButton != null ? banButton : skipButton;
				if (template == null)
					return;
				deckTreeButton = Instantiate(template, template.transform.parent);
				deckTreeButton.name = "[Button] DeckAndSkillTree";
				deckTreeButton.onClick.RemoveAllListeners();
				deckTreeButton.onClick.AddListener(OnDeckTreeClicked);
				deckTreeLabel = deckTreeButton.GetComponentInChildren<TextMeshProUGUI>(true);
				if (deckTreeLabel != null)
				{
					// 복제된 UITermIcon 컴포넌트와 아이콘 자식 제거 + 왼쪽 여백 초기화 (NRE 및 텍스트 겹침 방지)
					if (deckTreeLabel.TryGetComponent(out UITermIcon clonedIcon))
						Destroy(clonedIcon);
					for (int i = deckTreeLabel.transform.childCount - 1; i >= 0; i--)
						Destroy(deckTreeLabel.transform.GetChild(i).gameObject);
					deckTreeLabel.margin = Vector4.zero;
					deckTreeLabel.alignment = TextAlignmentOptions.Center;
					deckTreeLabel.text = "덱 / 스킬트리";
				}
			}
			deckTreeButton.gameObject.SetActive(true);
			deckTreeButton.interactable = true;
			LayoutActionButtonsCentered();
			ApplyNavigation();
		}

		// 사이드 패널 숨김 상태에서 제목과 하단 액션 버튼 줄을 화면 중앙에 겹침 없이 정렬
		public void CenterLayoutForFullscreen()
		{
			if (title != null)
			{
				CenterHorizontally(title.rectTransform);
				title.alignment = TextAlignmentOptions.Center;
			}
			if (transform is RectTransform rowRect)
				CenterHorizontally(rowRect);
			LayoutActionButtonsCentered();
		}

		// 프리팹은 왼쪽 위 고정이라 x만 0으로 두면 화면 왼쪽 끝에 붙음. 고정점과 중심점을 함께 가운데로
		private static void CenterHorizontally(RectTransform rect)
		{
			rect.anchorMin = new Vector2(0.5f, rect.anchorMin.y);
			rect.anchorMax = new Vector2(0.5f, rect.anchorMax.y);
			rect.pivot = new Vector2(0.5f, rect.pivot.y);
			rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);
		}

		private void LayoutActionButtonsCentered()
		{
			List<Button> activeButtons = new(4);
			if (rerollButton != null && rerollButton.gameObject.activeSelf)
				activeButtons.Add(rerollButton);
			if (skipButton != null && skipButton.gameObject.activeSelf)
				activeButtons.Add(skipButton);
			if (banButton != null && banButton.gameObject.activeSelf)
				activeButtons.Add(banButton);
			if (deckTreeButton != null && deckTreeButton.gameObject.activeSelf)
				activeButtons.Add(deckTreeButton);
			if (activeButtons.Count <= 1)
				return;

			Transform parent = activeButtons[0].transform.parent;
			if (parent != null && parent.TryGetComponent(out HorizontalLayoutGroup _))
			{
				if (parent is RectTransform parentRect)
					parentRect.anchoredPosition = new Vector2(0f, parentRect.anchoredPosition.y);
				return;
			}

			RectTransform sample = (RectTransform)activeButtons[0].transform;
			float btnWidth = sample.sizeDelta.x > 1f ? sample.sizeDelta.x : (sample.rect.width > 1f ? sample.rect.width : 170f);
			float gap = 18f;
			float stride = btnWidth + gap;
			float startX = -((activeButtons.Count - 1) * stride) * 0.5f;
			float baseY = sample.anchoredPosition.y;
			for (int i = 0; i < activeButtons.Count; i++)
			{
				RectTransform btnRect = (RectTransform)activeButtons[i].transform;
				btnRect.anchorMin = new Vector2(0.5f, btnRect.anchorMin.y);
				btnRect.anchorMax = new Vector2(0.5f, btnRect.anchorMax.y);
				btnRect.pivot = new Vector2(0.5f, btnRect.pivot.y);
				btnRect.anchoredPosition = new Vector2(startX + i * stride, baseY);
			}
		}

		private void OnDeckTreeClicked()
		{
			if (consumeBlocked())
				return;
			UiSfx.Play(UiSfxEvent.Tab);
			onOpenDeckTree?.Invoke();
		}

		public Selectable FirstEnabled
		{
			get
			{
				List<Selectable> buttons = EnabledButtons();
				return buttons.Count > 0 ? buttons[0] : null;
			}
		}

		public void SetUpTarget(Selectable target)
		{
			upTarget = target;
			ApplyNavigation();
		}

		public void Refresh()
		{
			Apply(skipButton, skipLabel, string.Format(skipFormat, cardManager.SkipsLeft), cardManager.CanSkip);
			if (rerollButton != null)
			{
				Apply(rerollButton, rerollLabel, string.Format(rerollFormat, cardManager.RerollsLeft), cardManager.CanReroll);
				Apply(banButton, banLabel, IsBanMode ? banCancelText : string.Format(banFormat, cardManager.BansLeft), cardManager.BansLeft > 0);
			}
			ApplyNavigation();
		}

		// 전체 화면 패널에서는 PopText가 지워져서 제목 자리에 표시
		public void ShowBanDenied(string text)
		{
			if (string.IsNullOrEmpty(text) == false)
				title.text = text;
		}

		public void SetTitleVisible(bool visible)
		{
			if (title != null)
				title.gameObject.SetActive(visible);
		}

		public void ExitBanMode()
		{
			if (IsBanMode == false)
				return;
			IsBanMode = false;
			title.text = normalTitle;
		}

		private void OnDisable() => ExitBanMode();

		private void OnSkip()
		{
			if (consumeBlocked())
				return;
			if (cardManager.SkipLevelUp())
				UiSfx.Play(UiSfxEvent.Cancel);
		}

		private void OnReroll()
		{
			if (consumeBlocked())
				return;
			ExitBanMode();
			if (cardManager.RerollCards())
				UiSfx.Play(UiSfxEvent.Reroll);
			if (cardManager.CanReroll)
				rerollButton.Select();
		}

		private void OnBanToggle()
		{
			if (consumeBlocked())
				return;
			IsBanMode = IsBanMode == false;
			UiSfx.Play(IsBanMode ? UiSfxEvent.Confirm : UiSfxEvent.Cancel);
			title.text = IsBanMode ? banTitle : normalTitle;
			Refresh();
			if (IsBanMode && upTarget != null)
				upTarget.Select();
		}

		private static void Apply(Button button, TextMeshProUGUI label, string text, bool isEnabled)
		{
			button.interactable = isEnabled;
			label.text = text;
		}

		private void LateUpdate()
		{
			skipLabel.color = skipButton.IsInteractable() ? enabledText : disabledText;
			if (rerollButton != null)
			{
				rerollLabel.color = rerollButton.IsInteractable() ? enabledText : disabledText;
				banLabel.color = banButton.IsInteractable() ? enabledText : disabledText;
			}
			if (deckTreeButton != null && deckTreeLabel != null)
				deckTreeLabel.color = deckTreeButton.IsInteractable() ? enabledText : disabledText;
		}

		private List<Selectable> EnabledButtons()
		{
			List<Selectable> buttons = new();
			if (rerollButton != null && rerollButton.interactable)
				buttons.Add(rerollButton);
			if (skipButton.interactable)
				buttons.Add(skipButton);
			if (banButton != null && banButton.interactable)
				buttons.Add(banButton);
			if (deckTreeButton != null && deckTreeButton.gameObject.activeInHierarchy && deckTreeButton.interactable)
				buttons.Add(deckTreeButton);
			return buttons;
		}

		private void ApplyNavigation()
		{
			List<Selectable> buttons = EnabledButtons();
			for (int i = 0; i < buttons.Count; i++)
			{
				buttons[i].navigation = new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnUp = upTarget,
					selectOnLeft = i > 0 ? buttons[i - 1] : null,
					selectOnRight = i < buttons.Count - 1 ? buttons[i + 1] : null
				};
			}
		}
	}
}
