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
					// 복제된 차단 아이콘 제거 후 깔끔한 라벨 표시
					for (int i = deckTreeLabel.transform.childCount - 1; i >= 0; i--)
						Destroy(deckTreeLabel.transform.GetChild(i).gameObject);
					deckTreeLabel.text = "덱 / 스킬트리";
				}
			}
			deckTreeButton.gameObject.SetActive(true);
			deckTreeButton.interactable = true;
			ApplyNavigation();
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
