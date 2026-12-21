using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using VContainer;
using UnityEngine.UI;

namespace WitchMendokusai
{
	public class UIDungeonResult : UIPanel
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private TextMeshProUGUI titleText;
		[SerializeField, Tooltip("결과 뒤 게임 화면을 어둡게 가리는 막 색")] private Color backdropColor = new(0.02f, 0.02f, 0.05f, 0.62f);
		[SerializeField] private string clearTitle = "승리";
		[SerializeField] private string defeatTitle = "패배";
		[SerializeField, Tooltip("0: 승패 제목, 1: 단계")] private string threatTitleFormat = "{0} (위협 단계 {1})";
		[SerializeField] private Color defeatTitleColor = new(0.886f, 0.345f, 0.298f, 1f);
		[SerializeField] private Color clearTitleColor = new(0.949f, 0.886f, 0.478f, 1f);
		[SerializeField] private UIRing difficultyRing;
		[SerializeField] private TextMeshProUGUI difficultyText;
		[SerializeField] private TextMeshProUGUI playTimeText;
		[SerializeField] private TextMeshProUGUI levelText;
		[SerializeField] private TextMeshProUGUI killCountText;
		[SerializeField] private TextMeshProUGUI bossKillCountText;
		[SerializeField] private CanvasGroup bossRowGroup;
		[SerializeField] private float emptyBossRowAlpha = 0.45f;
		[SerializeField] private CanvasGroup[] rowGroups;
		[SerializeField] private TextMeshProUGUI nyangText;
		[SerializeField] private CanvasGroup totalGroup;
		[SerializeField] private Image totalOutline;
		[SerializeField] private Color defeatOutline = new(0.43f, 0.42f, 0.46f, 1f);
		[SerializeField] private Color clearOutline = new(0.949f, 0.886f, 0.478f, 1f);
		[SerializeField] private UIBurst totalBurst;
		[SerializeField] private TextMeshProUGUI cardCountText;
		[SerializeField] private Transform cardParent;
		[SerializeField] private Transform itemParent;
		[SerializeField] private UIMiniCard entryTemplate;
		[SerializeField] private Button retryButton;
		[SerializeField, Tooltip("결과창 정식 빌드 복사 버튼 (미할당 시 런타임 자동 복제)")] private Button copySnapshotButton;
		[SerializeField, Tooltip("결과창 정식 화력 및 기록 요약 텍스트 (미할당 시 런타임 자동 복제)")] private TextMeshProUGUI damageReportText;
		[SerializeField, Tooltip("마도서 페이지 진행 줄을 강화 수 글보다 왼쪽으로 넓히는 폭. 재료가 둘인 페이지가 한 줄에 들어가게")] private float pageLineExtraWidth = 290f;
		[SerializeField, Tooltip("화력 및 기록 요약 줄을 아이템 칸 아래에서 띄우는 간격")] private float damageReportGap = 6f;
		[SerializeField, Tooltip("화력 및 기록 요약 줄의 높이. 두 줄까지 들어가게")] private float damageReportHeight = 60f;
		[SerializeField, Tooltip("요약이 길어 칸을 넘을 때 줄일 수 있는 가장 작은 글자 크기")] private float damageReportMinFontSize = 12f;

		[SerializeField] private string battleHudObjectName = "[Block] Lower";

		private const int INITIAL_CARD_POOL_SIZE = 8;
		private const int INITIAL_ITEM_POOL_SIZE = 4;

		private readonly List<UIMiniCard> entries = new();
		private readonly List<UIMiniCard> cardPool = new();
		private readonly List<UIMiniCard> itemPool = new();
		private readonly List<CardData> uniqueCards = new();
		private readonly Dictionary<int, int> cardCounts = new();
		private readonly List<ItemData> uniqueItems = new();
		private readonly HashSet<int> seenItemIds = new();
		private GridLayoutGroup cardGrid;
		private GridLayoutGroup itemGrid;
		private CanvasGroup battleHudGroup;
		private TextMeshProUGUI pageText;
		private TextMeshProUGUI copySnapshotLabel;
		public string LastBuildSnapshot { get; private set; } = string.Empty;
		private Vector2 cardArea;
		private Vector2 itemArea;

		private DungeonManager dungeonManager;
		private SOManager soManager;
		private TimeManager timeManager;
		private QuestManager questManager;

		[Inject]
		public void Construct(DungeonManager dungeonManager, SOManager soManager, TimeManager timeManager, QuestManager questManager)
		{
			this.questManager = questManager;
			this.dungeonManager = dungeonManager;
			this.soManager = soManager;
			this.timeManager = timeManager;
		}

		public override bool IsFullscreen => true;

		protected override void OnOpen()
		{
			timeManager.Pause(gameObject);
			SetBattleHudVisible(false);
			UIHideWhileChatting.Request(this, true);
		}

		protected override void OnClose()
		{
			DOTween.Kill(this);
			timeManager.Resume(gameObject);
			SetBattleHudVisible(true);
			UIHideWhileChatting.Request(this, false);
		}

		private void OnDestroy() => DOTween.Kill(this);

		private void CacheBattleHudGroup()
		{
			if (battleHudGroup != null)
				return;
			GameObject battleHud = GameObject.Find(battleHudObjectName);
			if (battleHud == null)
				return;
			battleHudGroup = battleHud.GetComponent<CanvasGroup>();
			if (battleHudGroup == null)
				battleHudGroup = battleHud.AddComponent<CanvasGroup>();
		}

		private void SetBattleHudVisible(bool isVisible)
		{
			CacheBattleHudGroup();
			if (battleHudGroup == null)
				return;
			battleHudGroup.alpha = isVisible ? 1f : 0f;
			battleHudGroup.blocksRaycasts = isVisible;
			battleHudGroup.interactable = isVisible;
		}

		public void Retry()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			dungeonManager.Retry();
		}

		public void CopyBuildSnapshot()
		{
			if (string.IsNullOrEmpty(LastBuildSnapshot))
				return;
			GUIUtility.systemCopyBuffer = LastBuildSnapshot;
			UiSfx.Play(UiSfxEvent.Confirm);
			if (copySnapshotLabel != null)
			{
				copySnapshotLabel.text = "복사됨!";
				DOVirtual.DelayedCall(2f, () =>
				{
					if (copySnapshotLabel != null)
						copySnapshotLabel.text = "빌드 복사";
				}).SetUpdate(true).SetTarget(this);
			}
		}

		public void Continue()
		{
			UiSfx.Play(UiSfxEvent.Confirm);
			dungeonManager.Continue();
		}

		protected override void OnInit()
		{
			BuildBackdrop();
			BuildPageLine();
			BuildCopySnapshotButton();
			CacheBattleHudGroup();
			retryButton.onClick.AddListener(Retry);
			entryTemplate.gameObject.SetActive(false);
			cardArea = ((RectTransform)cardParent).rect.size;
			itemArea = ((RectTransform)itemParent).rect.size;
			cardGrid = cardParent.GetComponent<GridLayoutGroup>();
			itemGrid = itemParent.GetComponent<GridLayoutGroup>();
			PrewarmPool(cardPool, cardParent, INITIAL_CARD_POOL_SIZE);
			PrewarmPool(itemPool, itemParent, INITIAL_ITEM_POOL_SIZE);
		}

		public override void UpdateUI()
		{
			DungeonRecord record = dungeonManager.Result;
			bool cleared = record.IsCleared;
			float speed = cleared ? 1f : theme.DefeatSpeedScale;

			string title = cleared ? clearTitle : defeatTitle;
			// 단계 0은 기본 판이라 제목에 단계 미표시
			string resolvedTitle = dungeonManager.CurDungeon.HasThreatLevels && record.ThreatLevel > 0 ? string.Format(threatTitleFormat, title, record.ThreatLevel) : title;
			titleText.text = record.IsNewRecord ? $"{resolvedTitle}  NEW RECORD" : resolvedTitle;
			titleText.color = cleared ? clearTitleColor : defeatTitleColor;
			difficultyText.text = DungeonDifficultyText.Name(record.Difficulty);
			difficultyRing.color = theme.Difficulty(record.Difficulty);
			totalOutline.color = cleared ? clearOutline : defeatOutline;
			nyangText.color = cleared ? theme.ValueColor : Color.white;
			bossRowGroup.alpha = 1f;

			RebuildEntries();
			Play(record, speed);
		}

		// 결과 판이 몬스터와 효과 위에 바로 떠서 읽기 어려움. 맨 뒤에 화면 전체 막
		private void BuildBackdrop()
		{
			GameObject backdrop = new("[Image] Backdrop", typeof(RectTransform), typeof(Image));
			RectTransform rect = (RectTransform)backdrop.transform;
			rect.SetParent(transform, false);
			rect.SetAsFirstSibling();
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			Image image = backdrop.GetComponent<Image>();
			image.color = backdropColor;
			image.raycastTarget = false;
		}

		private void PrewarmPool(List<UIMiniCard> pool, Transform parent, int count)
		{
			for (int i = pool.Count; i < count; i++)
			{
				UIMiniCard entry = Instantiate(entryTemplate, parent);
				entry.gameObject.SetActive(false);
				pool.Add(entry);
			}
		}

		private UIMiniCard RentEntry(List<UIMiniCard> pool, Transform parent, int index)
		{
			UIMiniCard entry;
			if (index < pool.Count)
			{
				entry = pool[index];
			}
			else
			{
				entry = Instantiate(entryTemplate, parent);
				pool.Add(entry);
			}
			entry.transform.localScale = Vector3.one;
			entry.gameObject.SetActive(true);
			return entry;
		}

		private static void DisableUnused(List<UIMiniCard> pool, int usedCount)
		{
			for (int i = usedCount; i < pool.Count; i++)
				pool[i].gameObject.SetActive(false);
		}

		private void RebuildEntries()
		{
			entries.Clear();

			IReadOnlyList<CardData> selected = soManager.SelectedCardBuffer.Data;
			uniqueCards.Clear();
			cardCounts.Clear();
			for (int i = 0; i < selected.Count; i++)
			{
				CardData card = selected[i];
				if (card == null)
					continue;
				if (cardCounts.TryGetValue(card.ID, out int count))
					cardCounts[card.ID] = count + 1;
				else
				{
					cardCounts[card.ID] = 1;
					uniqueCards.Add(card);
				}
			}
			for (int i = 0; i < uniqueCards.Count; i++)
			{
				CardData card = uniqueCards[i];
				UIMiniCard entry = RentEntry(cardPool, cardParent, i);
				entry.SetCard(card, cardCounts[card.ID]);
				entries.Add(entry);
			}
			DisableUnused(cardPool, uniqueCards.Count);
			FitGrid(cardParent, cardGrid, cardArea, uniqueCards.Count);
			cardCountText.text = $"{selected.Count}회 강화";

			ItemDataBuffer buffer = soManager.DungeonItemBuffer;
			uniqueItems.Clear();
			seenItemIds.Clear();
			for (int i = 0; i < buffer.Data.Count; i++)
			{
				ItemData itemData = buffer.Data[i];
				if (itemData != null && seenItemIds.Add(itemData.ID))
					uniqueItems.Add(itemData);
			}
			for (int i = 0; i < uniqueItems.Count; i++)
			{
				ItemData itemData = uniqueItems[i];
				UIMiniCard entry = RentEntry(itemPool, itemParent, i);
				entry.SetItem(itemData, buffer.itemCountDic.TryGetValue(itemData.ID, out int count) ? count : 1);
				entries.Add(entry);
			}
			DisableUnused(itemPool, uniqueItems.Count);
			FitGrid(itemParent, itemGrid, itemArea, uniqueItems.Count);
			pageText.text = PageLine(questManager.CurrentMagicBookPage);
			string dungeonName = dungeonManager.CurDungeon != null ? dungeonManager.CurDungeon.Name : "던전";
			LastBuildSnapshot = BuildSnapshotFormatter.Format(dungeonName, string.Empty, dungeonManager.Result, selected, ResolveEquipmentName);
			if (copySnapshotLabel != null)
				copySnapshotLabel.text = "빌드 복사";
			if (damageReportText != null)
			{
				string damageLine = FormatDamageReport(dungeonManager.Result, ResolveEquipmentName);
				string synergySummary = CardSynergyRules.FormatBonusSummary(CardSynergyRules.ComputeTotalBonuses(selected));
				string historySummary = FormatHistorySummary(DungeonHistoryStorage.Load());
				List<string> sections = new(3);
				if (string.IsNullOrEmpty(damageLine) == false)
					sections.Add(damageLine);
				if (string.IsNullOrEmpty(synergySummary) == false)
					sections.Add($"시너지 {synergySummary}");
				if (string.IsNullOrEmpty(historySummary) == false)
					sections.Add(historySummary);
				damageReportText.text = string.Join("  |  ", sections);
			}
		}

		private string ResolveEquipmentName(int equipmentId)
		{
			if (equipmentId == DamageInfo.NO_DATA_ID)
				return "스킬";
			SOHelper.TryGet(equipmentId, out EquipmentData data);
			return data != null && string.IsNullOrEmpty(data.Name) == false ? data.Name : "기타";
		}

		// 상위 무기별 DPS 기여도와 최대 일격 한 줄 요약
		public static string FormatDamageReport(DungeonRecord record, Func<int, string> resolveEquipmentName)
		{
			if (record.TotalDamage <= 0 || record.EquipmentDamages == null || record.EquipmentDamages.Length == 0)
				return string.Empty;
			string[] parts = new string[record.EquipmentDamages.Length];
			for (int i = 0; i < record.EquipmentDamages.Length; i++)
			{
				EquipmentDamageSummary item = record.EquipmentDamages[i];
				string name = resolveEquipmentName != null ? resolveEquipmentName(item.EquipmentId) : "장비";
				int sharePercent = Mathf.RoundToInt(item.ShareRatio * 100f);
				parts[i] = $"{name} {sharePercent}% ({Mathf.RoundToInt(item.Dps):N0}/s)";
			}
			string report = $"화력  {string.Join(", ", parts)}";
			return record.MaxSingleHit > 0 ? $"{report}  |  최대 일격 {record.MaxSingleHit:N0}" : report;
		}

		// 마도서 페이지 진행 한 줄. 아이템 칸 제목 줄의 오른쪽, 카드 칸의 강화 수 글과 같은 자리 관계.
		// 프리팹에 칸을 더하지 않고 강화 수 글을 복제해 글꼴과 색을 따름
		private void BuildPageLine()
		{
			pageText = Instantiate(cardCountText, cardCountText.transform.parent);
			pageText.name = "[Text] MagicBookPage";
			RectTransform rect = pageText.rectTransform;
			Vector2 sectionOffset = ((RectTransform)itemParent).anchoredPosition - ((RectTransform)cardParent).anchoredPosition;
			rect.anchoredPosition = cardCountText.rectTransform.anchoredPosition + sectionOffset - new Vector2(pageLineExtraWidth, 0f);
			rect.sizeDelta += new Vector2(pageLineExtraWidth, 0f);
			pageText.text = string.Empty;

			if (damageReportText == null)
			{
				damageReportText = Instantiate(pageText, pageText.transform.parent);
				damageReportText.name = "[Text] DamageReport";
				PlaceDamageReportBelowItems();
			}
			damageReportText.text = string.Empty;
		}

		// 아이템 칸 바로 아래, 아이템 칸 폭 안. 페이지 줄 밑에 두면 아이템 아이콘과 겹치고 긴 요약이 패널 밖으로 나감
		private void PlaceDamageReportBelowItems()
		{
			RectTransform reportRect = damageReportText.rectTransform;
			Vector3[] itemCorners = new Vector3[4];
			((RectTransform)itemParent).GetWorldCorners(itemCorners);
			Vector3 itemBottomLeft = reportRect.parent.InverseTransformPoint(itemCorners[0]);
			Vector3 itemBottomRight = reportRect.parent.InverseTransformPoint(itemCorners[3]);
			reportRect.anchorMin = new Vector2(0.5f, 0.5f);
			reportRect.anchorMax = new Vector2(0.5f, 0.5f);
			reportRect.pivot = new Vector2(0f, 1f);
			reportRect.sizeDelta = new Vector2(itemBottomRight.x - itemBottomLeft.x, damageReportHeight);
			reportRect.localPosition = itemBottomLeft - new Vector3(0f, damageReportGap, 0f);
			damageReportText.alignment = TextAlignmentOptions.TopLeft;
			damageReportText.textWrappingMode = TextWrappingModes.Normal;
			damageReportText.fontSizeMax = damageReportText.fontSize;
			damageReportText.fontSizeMin = damageReportMinFontSize;
			damageReportText.enableAutoSizing = true;
		}

		// 버튼 아래에서 자신과 부모가 모두 켜져 있는지. 패널 자체가 아직 꺼져 있을 수 있어 activeInHierarchy 는 못 씀
		private static bool IsShownUnder(Transform child, Transform root)
		{
			for (Transform current = child; current != null && current != root; current = current.parent)
			{
				if (current.gameObject.activeSelf == false)
					return false;
			}
			return true;
		}

		private void BuildCopySnapshotButton()
		{
			if (copySnapshotButton == null)
			{
				if (retryButton == null)
					return;
				copySnapshotButton = Instantiate(retryButton, retryButton.transform.parent);
				copySnapshotButton.name = "[Button] CopyBuildSnapshot";
				RectTransform sourceRect = (RectTransform)retryButton.transform;
				RectTransform copyRect = (RectTransform)copySnapshotButton.transform;
				copyRect.anchoredPosition = sourceRect.anchoredPosition + new Vector2(0f, sourceRect.sizeDelta.y + 10f);
			}
			copySnapshotButton.onClick.RemoveAllListeners();
			copySnapshotButton.onClick.AddListener(CopyBuildSnapshot);
			// 버튼 안에 꺼 둔 글 (수량, 설명) 이 먼저 잡히면 보이는 글은 복제 원본의 "다시 도전" 으로 남음. 켜진 글만
			copySnapshotLabel = Array.Find(copySnapshotButton.GetComponentsInChildren<TextMeshProUGUI>(true), label => IsShownUnder(label.transform, copySnapshotButton.transform));
			if (copySnapshotLabel != null)
				copySnapshotLabel.text = "빌드 복사";
		}

		public static string FormatHistorySummary(IReadOnlyList<DungeonHistoryEntry> history)
		{
			if (history == null || history.Count == 0)
				return string.Empty;
			long bestDamage = 0;
			int fastestClear = int.MaxValue;
			for (int i = 0; i < history.Count; i++)
			{
				if (history[i].TotalDamage > bestDamage)
					bestDamage = history[i].TotalDamage;
				if (history[i].IsCleared && history[i].PlaySeconds > 0 && history[i].PlaySeconds < fastestClear)
					fastestClear = history[i].PlaySeconds;
			}
			string dmgText = FormatCompactDamage(bestDamage);
			if (fastestClear < int.MaxValue)
				return $"기록 최고 피해 {dmgText}, 최단 {TimeSpan.FromSeconds(fastestClear):mm\\:ss}";
			return bestDamage > 0 ? $"기록 최고 피해 {dmgText}" : string.Empty;
		}

		public static string FormatCompactDamage(long damage)
		{
			if (damage >= 1000000L)
				return $"{damage / 1000000.0:0.0}M";
			return damage.ToString("N0");
		}

		// 페이지 이름 뒤에 재료마다 모은 수 / 필요 수. 수는 인벤토리 총량 (마도서 화면과 같은 값). 열린 페이지가 없으면 빈 줄
		private static string PageLine(RuntimeQuest page)
		{
			if (page == null)
				return string.Empty;
			int count = page.Criteria.Count;
			if (count == 0)
				return page.Name;
			string[] lines = new string[count];
			for (int i = 0; i < count; i++)
				lines[i] = CriteriaText.LineOf(page.Criteria[i]);
			return $"{page.Name}  {string.Join(", ", lines)}";
		}

		// 넘친 줄의 겹침 방지. 묶음 전체를 줄여 제 영역 안에 배치
		private static void FitGrid(Transform parent, GridLayoutGroup grid, Vector2 area, int count)
		{
			GridFit fit = GridFit.Compute(count, area, grid.cellSize, grid.spacing);
			grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			grid.constraintCount = fit.Columns;
			RectTransform rect = (RectTransform)parent;
			rect.localScale = new Vector3(fit.Scale, fit.Scale, 1f);
			rect.sizeDelta = area / fit.Scale;
		}

		private void Play(DungeonRecord record, float speed)
		{
			DOTween.Kill(this);
			float timeDuration = theme.ResultTimeDuration * speed;
			int seconds = (int)record.PlayTime.TotalSeconds;
			UIEffects.CountUp(playTimeText, seconds, timeDuration, 0f, value => TimeSpan.FromSeconds(value).ToString(@"mm\:ss"));

			float targetFill = record.DifficultyProgress;
			if (UIEffects.Enabled)
			{
				difficultyRing.SetFill(0f);
				float current = 0f;
				DOTween.To(() => current, value => { current = value; difficultyRing.SetFill(value); }, targetFill, timeDuration).SetUpdate(true).SetTarget(this);
			}
			else
			{
				difficultyRing.SetFill(targetFill);
			}

			float rowTime = theme.ResultRowStart * speed;
			int[] rowValues = { record.Level, record.KillCount, record.BossKillCount };
			TextMeshProUGUI[] rowTexts = { levelText, killCountText, bossKillCountText };
			for (int i = 0; i < rowGroups.Length; i++)
			{
				UIEffects.FadeIn(rowGroups[i], theme.HoverDuration, rowTime);
				UIEffects.CountUp(rowTexts[i], rowValues[i], theme.ResultRowCountDuration * speed, rowTime, value => value.ToString());
				rowTime += theme.ResultRowInterval * speed;
			}
			if (record.BossKillCount == 0)
				bossRowGroup.DOFade(emptyBossRowAlpha, theme.HoverDuration).SetDelay(rowTime).SetUpdate(true).SetTarget(this);

			float entryTime = rowTime;
			foreach (UIMiniCard entry in entries)
			{
				UIEffects.PopIn(entry.transform, theme.CardAppearDuration, entryTime);
				entryTime += theme.ResultEntryInterval * speed;
			}

			float totalTime = entryTime + theme.HoverDuration;
			UIEffects.FadeIn(totalGroup, theme.HoverDuration, totalTime);
			UIEffects.CountUp(nyangText, record.Nyang, theme.ResultTotalDuration * speed, totalTime, value => value.ToString("N0"));
			if (UIEffects.Enabled && record.IsCleared)
			{
				DOVirtual.DelayedCall(totalTime + theme.ResultTotalDuration, () =>
				{
					UIEffects.Punch(nyangText.transform, theme.PunchAmount, theme.PunchDuration);
					totalBurst.Play(theme.ValueColor);
				}).SetUpdate(true).SetTarget(this);
			}
		}

	}
}
