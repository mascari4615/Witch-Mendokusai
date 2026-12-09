using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 상자 보상 패널. 보상은 이벤트 발행 전 지급 완료, 이 화면은 표시만 담당
	public class UIChestReward : MonoBehaviour
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private GameObject content;
		[SerializeField] private Transform cellsParent;
		[SerializeField] private GameObject cellTemplate;
		[SerializeField] private Button closeButton;
		[SerializeField] private Image closeTimer;
		[SerializeField] private UIBurst burst;
		[SerializeField] private Sprite nyangSprite;
		[SerializeField] private string nyangName = "냥";
		[SerializeField] private TextMeshProUGUI title;
		[SerializeField] private string evolutionTag = "진화 2";
		[SerializeField] private SurvivalUIKind nyangKind = SurvivalUIKind.Speed;

		private sealed class CellEntry
		{
			public GameObject Root;
			public RectTransform Rect;
			public Image Diamond;
			public Image Line;
			public Image Icon;
			public TextMeshProUGUI Name;
			public GameObject Tag;
			public TextMeshProUGUI TagText;
		}

		private readonly List<CellEntry> cells = new();
		private CardManager cardManager;
		private float autoCloseSeconds;
		private float openedAt;
		private RectTransform rewardLayout;
		// 공개 연출의 확대 층. 화면 맞춤 배율 (rewardLayout) 과 따로 둬야 연출 중 창 크기가 바뀌어도 확대가 덮이지 않음
		private RectTransform rewardZoom;
		private UICardRevealDirector reveal;
		private RectTransform chestAnchor;
		private readonly List<CardRevealEntry> revealEntries = new();

		public bool IsOpen => content.activeSelf;
		// 상자 개봉 공개 중. 자동 닫기 대기 기준
		public bool IsRevealing => reveal.IsRevealing;

		private void Awake()
		{
			BuildRewardLayout();
			reveal = UICardRevealDirector.AttachTo(gameObject, (RectTransform)content.transform, rewardZoom);
			chestAnchor = (RectTransform)cellsParent;
			closeButton.onClick.AddListener(Close);
			UITermIcon.Attach(title, theme, SurvivalTerm.ChestReward);
			content.SetActive(false);
			cellTemplate.SetActive(false);
		}

		private void BuildRewardLayout()
		{
			RectTransform viewport = (RectTransform)content.transform;
			List<RectTransform> children = new();
			foreach (Transform child in viewport)
				if (child is RectTransform rect)
					children.Add(rect);
			GameObject zoom = new("Reward zoom", typeof(RectTransform));
			rewardZoom = (RectTransform)zoom.transform;
			rewardZoom.SetParent(viewport, false);
			rewardZoom.anchorMin = Vector2.zero;
			rewardZoom.anchorMax = Vector2.one;
			rewardZoom.offsetMin = rewardZoom.offsetMax = Vector2.zero;
			GameObject layout = new("Reward layout", typeof(RectTransform));
			rewardLayout = (RectTransform)layout.transform;
			rewardLayout.SetParent(rewardZoom, false);
			rewardLayout.anchorMin = rewardLayout.anchorMax = new Vector2(.5f, .5f);
			rewardLayout.sizeDelta = new Vector2(1920f, 1080f);
			foreach (RectTransform child in children)
			{
				Vector2 position = child.anchoredPosition;
				child.SetParent(rewardLayout, false);
				child.anchoredPosition = position;
			}
			FitRewardLayout();
		}

		private void OnRectTransformDimensionsChange() => FitRewardLayout();

		private void FitRewardLayout()
		{
			if (rewardLayout == null)
				return;
			Rect viewport = ((RectTransform)content.transform).rect;
			if (viewport.width <= 0f || viewport.height <= 0f)
				return;
			float scale = Mathf.Min(1f, viewport.width / 1920f, viewport.height / 1080f);
			rewardLayout.localScale = Vector3.one * scale;
		}

		private void OnEnable()
		{
			EventBusBridge.Subscribe<ChestOpenedEvent>(OnChestOpened);
			EventBusBridge.Subscribe<ChestClosedEvent>(OnChestClosed);
		}

		private void OnDisable()
		{
			EventBusBridge.Unsubscribe<ChestOpenedEvent>(OnChestOpened);
			EventBusBridge.Unsubscribe<ChestClosedEvent>(OnChestClosed);
			UIHideWhileChatting.Request(this, false);
		}

		private void Update()
		{
			if (content.activeSelf == false || autoCloseSeconds <= 0f)
				return;
			// 자동 닫기 시간은 연출이 끝난 뒤부터
			if (IsRevealing)
				openedAt = Time.unscaledTime;
			closeTimer.fillAmount = Mathf.Clamp01(1f - (Time.unscaledTime - openedAt) / autoCloseSeconds);
		}

		public void Bind(CardManager manager) => cardManager = manager;

		private void Close()
		{
			if (reveal.ConsumeBlockedChoice())
				return;
			UiSfx.Play(UiSfxEvent.Confirm);
			cardManager.CloseChest();
		}

		private void OnChestClosed(ChestClosedEvent closedEvent)
		{
			reveal.Cancel();
			content.SetActive(false);
			UIHideWhileChatting.Request(this, false);
		}

		private CellEntry RentCell(int index)
		{
			if (index < cells.Count)
			{
				CellEntry cached = cells[index];
				cached.Rect.localScale = Vector3.one;
				cached.Root.SetActive(true);
				return cached;
			}
			GameObject cell = Instantiate(cellTemplate, cellsParent);
			cell.SetActive(true);
			Transform cellTransform = cell.transform;
			GameObject tag = cellTransform.Find("[Block] Tag").gameObject;
			CellEntry entry = new()
			{
				Root = cell,
				Rect = (RectTransform)cellTransform,
				Diamond = cellTransform.Find("[Image] Diamond").GetComponent<Image>(),
				Line = cellTransform.Find("[Image] Diamond/[Image] Line").GetComponent<Image>(),
				Icon = cellTransform.Find("[Image] Icon").GetComponent<Image>(),
				Name = cellTransform.Find("[Text] Name").GetComponent<TextMeshProUGUI>(),
				Tag = tag,
				TagText = tag.GetComponentInChildren<TextMeshProUGUI>(true),
			};
			entry.TagText.text = evolutionTag;
			UITermIcon.Attach(entry.TagText, theme, SurvivalTerm.Evolution);
			cells.Add(entry);
			return entry;
		}

		private void OnChestOpened(ChestOpenedEvent openedEvent)
		{
			reveal.Cancel();

			content.SetActive(true);
			FitRewardLayout();
			UIHideWhileChatting.Request(this, true);
			autoCloseSeconds = openedEvent.AutoCloseSeconds;
			openedAt = Time.unscaledTime;
			closeTimer.gameObject.SetActive(autoCloseSeconds > 0f);
			closeTimer.fillAmount = 1f;

			bool hasEvolution = false;
			revealEntries.Clear();
			int rewardCount = openedEvent.Rewards.Count;
			for (int i = 0; i < rewardCount; i++)
			{
				ChestReward reward = openedEvent.Rewards[i];
				hasEvolution |= reward.IsEvolution;
				CellEntry cell = RentCell(i);
				FillCell(cell, reward);
				revealEntries.Add(new CardRevealEntry(cell.Rect, RevealTier(reward)));
			}
			for (int i = rewardCount; i < cells.Count; i++)
				cells[i].Root.SetActive(false);

			closeButton.Select();
			if (UIEffects.Enabled)
			{
				// 칸 자리가 정해진 뒤 공개. 상자는 칸 묶음 가운데에서 열림
				LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)cellsParent);
				if (reveal.Play(theme.Reveal.Chest, revealEntries, theme.TermIcon(SurvivalTerm.ChestReward), chestAnchor) || revealEntries.Count == 0)
					return;
			}
			// 연출을 끈 설정이나 공개 스킨 없음
			for (int i = 0; i < rewardCount; i++)
				UIEffects.PopIn(cells[i].Rect, theme.CardAppearDuration, i * theme.CardAppearInterval);
			if (hasEvolution)
				UiSfx.Play(UiSfxEvent.Evolve);
			burst.Play(hasEvolution ? theme.Style(SurvivalUIKind.Advanced).Main : theme.MaxColor);
		}

		private static CardRevealTier RevealTier(ChestReward reward)
		{
			return reward.Card != null ? UICardRevealDirector.TierOf(reward.Card, reward.IsEvolution) : CardRevealTier.Common;
		}

		private void FillCell(CellEntry cell, ChestReward reward)
		{
			bool isCard = reward.Card != null;
			SurvivalUITheme.KindStyle style = theme.Style(isCard ? reward.Card.UIKind : nyangKind);
			cell.Diamond.color = style.Dark;
			cell.Line.color = style.Main;
			cell.Icon.sprite = isCard ? reward.Card.Sprite : nyangSprite;
			cell.Name.text = isCard ? reward.Card.Name : $"{reward.Nyang} {nyangName}";
			cell.Tag.SetActive(reward.IsEvolution);
		}
	}
}
