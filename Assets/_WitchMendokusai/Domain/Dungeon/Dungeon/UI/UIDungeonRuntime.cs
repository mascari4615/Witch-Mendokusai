using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using VContainer;
using Image = UnityEngine.UI.Image;

namespace WitchMendokusai
{
	public class UIDungeonRuntime : UIPanel
	{
		[field: Header("_" + nameof(UIDungeonRuntime))]
		[SerializeField] private GameObject header; // UI 상단 헤더

		[SerializeField] private Image progressBar;
		[SerializeField] private TextMeshProUGUI timeText;
		[SerializeField] private TextMeshProUGUI difficultyText;
		[SerializeField] private UIRing difficultyRing;
		[SerializeField] private TextMeshProUGUI difficultyRemainText;
		[SerializeField] private Image difficultyHalo;
		[SerializeField] private float haloPulseSpeed = 2.5f;
		[SerializeField] private float haloMinAlpha = 0.1f;
		[SerializeField] private float haloMaxAlpha = 0.3f;
		[SerializeField] private float hardFontSize = 44f;
		[SerializeField] private float normalFontSize = 52f;
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private UIBurst difficultyBurst;
		private static readonly WaitForSeconds LoopWait = new(.05f);

		private DungeonDifficulty lastDifficulty;
		private bool difficultyInitialized;
		private int lastDisplayedTimeSeconds = int.MinValue;
		private bool lastDisplayedBossText;
		private int lastDifficultyRemainSeconds = int.MinValue;
		private bool lastDifficultyHard;
		private int lastNextEventSeconds = int.MinValue;
		private SurvivalEventType lastNextEventType;
		private bool lastNextEventVisible;
		[SerializeField] private TextMeshProUGUI nextEventText;
		[SerializeField] private string eliteLabel = "다음 정예";
		[SerializeField] private string swarmLabel = "다음 웨이브";
		[SerializeField] private Color nextEventNormalColor = new(0.902f, 0.902f, 0.914f, 1f);
		[SerializeField] private Color nextEventSoonColor = new(0.878f, 0.604f, 0.18f, 1f);
		[SerializeField, Tooltip("연쇄 처치 피버 활성 시 상단 시간 글자 강조 색")] private Color feverTimeColor = new(1f, 0.86f, 0.24f, 1f);
		private Color timeTextBaseColor = Color.white;
		private bool lastFeverActive;
		private int lastOvertimeSeconds = -1;
		private int lastChallengeBellSeconds = -1;
		private VisualElement telemetryHud;
		private VisualElement synergyChipRow;
		private VisualElement dpsChip;
		private Label dpsChipLabel;
		private int lastLiveDpsSecond = int.MinValue;
		private string lastSynergyHudText = string.Empty;
		private int lastRelicCount = -1;
		private bool overtimeAnnounced;
		public bool ShowLiveDpsMeter { get; private set; }
		[SerializeField, Range(0f, 0.25f), Tooltip("다음 정예와 웨이브 임박 시 글자 맥동 크기 비율")] private float nextEventSoonPulseAmplitude = 0.08f;
		[SerializeField, Min(0f), Tooltip("다음 정예와 웨이브 임박 시 글자 맥동 속도 (초당 라디안)")] private float nextEventSoonPulseSpeed = 6f;
		private Vector3 nextEventRestScale = Vector3.one;
		private MonsterSpawner monsterSpawner;
		[SerializeField] private string battleHudObjectName = "[Block] Lower";
		private CardManager cardManager;
		private CanvasGroup headerGroup;
		private CanvasGroup battleHudGroup;
		private bool isSelecting;
		private UIQuestGrid questGrid;
		private Coroutine loop;
		// VisualElement 는 MonoBehaviour 생성 때 못 만들어서 처음 쓸 때 만듦
		private RunEquipmentHudBinder runEquipmentBinder;
		private RunEquipmentHudBinder RunEquipment => runEquipmentBinder ??= new RunEquipmentHudBinder();
		private DollMasteryHud masteryHud;
		private DollMasteryHud MasteryHud => masteryHud ??= new DollMasteryHud();

		private DungeonManager dungeonManager;
		private PlayerProvider playerProvider;

		[Inject]
		public void Construct(DungeonManager dungeonManager, PlayerProvider playerProvider)
		{
			this.dungeonManager = dungeonManager;
			this.playerProvider = playerProvider;
		}

		public override bool IsFullscreen => false;

		protected override void OnInit()
		{
			questGrid = GetComponentInChildren<UIQuestGrid>(true);
			questGrid.Init();
			questGrid.SetFilter(QuestType.Dungeon);
			// 판의 목표 (보스) 아래에 지금 채우는 마도서 페이지의 재료 목표. 승리 조건은 아니고 표시만
			questGrid.SetAlsoShow(quest => quest.Type == QuestType.MagicBookPage);
			if (nextEventText != null)
				nextEventRestScale = nextEventText.transform.localScale;
			if (timeText != null)
				timeTextBaseColor = timeText.color;
			CacheSceneRefs();
		}

		protected override void OnOpen()
		{
			difficultyInitialized = false;
			lastDisplayedTimeSeconds = int.MinValue;
			lastDisplayedBossText = false;
			lastDifficultyRemainSeconds = int.MinValue;
			lastDifficultyHard = false;
			lastNextEventSeconds = int.MinValue;
			lastNextEventVisible = false;
			lastFeverActive = false;
			lastOvertimeSeconds = -1;
			lastChallengeBellSeconds = -1;
			lastLiveDpsSecond = int.MinValue;
			lastSynergyHudText = string.Empty;
			lastRelicCount = -1;
			overtimeAnnounced = false;
			SetLiveDpsMeterVisible(LiveDpsMeterSettings.IsEnabled());
			if (synergyChipRow != null)
				synergyChipRow.Clear();
			if (timeText != null)
				timeText.color = timeTextBaseColor;
			StartLoop();
		}

		protected override void OnClose()
		{
			StopLoop();
			isSelecting = false;
			SetHudVisible(true);
			RunEquipment.Hide();
			HideMasteryHud();
			HideTelemetryHud();
		}

		// 던전 도중 로비 이동으로 씬이 내려가면 OnClose 없이 파괴됨
		private void OnDestroy()
		{
			StopLoop();
			runEquipmentBinder?.Hide();
			HideMasteryHud();
			HideTelemetryHud();
		}

		private void Update()
		{
			if (telemetryHud != null)
			{
				bool paused = TimeManager.Instance != null && TimeManager.Instance.IsPaused;
				telemetryHud.EnableInClassList("wm-run-telemetry--hidden", isSelecting || paused || UIBossRelicChoice.IsOpen);
			}
			EnsureCardManager();
			if (cardManager == null)
				return;
			bool selecting = cardManager.CurPanelType != CardPanelType.None;
			if (selecting == isSelecting)
				return;
			isSelecting = selecting;
			SetHudVisible(selecting == false);
		}

		private void CacheSceneRefs()
		{
			if (headerGroup == null && header != null)
				headerGroup = EnsureGroup(header);
			CacheBattleHudGroup();
			EnsureCardManager();
			EnsureMonsterSpawner();
		}

		private void CacheBattleHudGroup()
		{
			if (battleHudGroup != null)
				return;
			GameObject battleHud = GameObject.Find(battleHudObjectName);
			if (battleHud != null)
				battleHudGroup = EnsureGroup(battleHud);
		}

		private void SetHudVisible(bool isVisible)
		{
			if (headerGroup == null && header != null)
				headerGroup = EnsureGroup(header);
			CacheBattleHudGroup();
			if (headerGroup != null)
			{
				headerGroup.alpha = isVisible ? 1f : 0f;
				headerGroup.interactable = isVisible;
			}
			if (battleHudGroup != null)
			{
				battleHudGroup.alpha = isVisible ? 1f : 0f;
				battleHudGroup.blocksRaycasts = isVisible;
				battleHudGroup.interactable = isVisible;
			}
			RunEquipment.SetVisible(isVisible);
			MasteryHud.SetVisible(isVisible);
			if (telemetryHud != null)
				telemetryHud.EnableInClassList("wm-run-telemetry--hidden", isVisible == false);
		}

		// 숙련 막대: 숙련 있는 인물 판에만 (사용자 2026-11-22 22:26 '조각 얼마나 모였는지 보이는 전용 UI')
		private void UpdateMasteryHud()
		{
			if (DollMasteryRun.Active == null || DollMasteryRun.Data == null)
			{
				HideMasteryHud();
				return;
			}
			if (MasteryHud.parent == null)
				UIRoot.Instance.HudLayer.Add(MasteryHud);
			MasteryHud.Refresh(DollMasteryRun.Data, DollMasteryRun.Active, DollMasteryRun.Version);
		}

		private void HideMasteryHud()
		{
			if (masteryHud == null)
				return;
			masteryHud.RemoveFromHierarchy();
			masteryHud.ResetShown();
		}

		// 스킬창: 이동 스킬과 장비. 장착 모드와 랜덤 모드 둘 다 (사용자 2026-11-18 "스킬창에는 장비들")
		private void UpdateRunEquipment()
		{
			EnsureCardManager();
			RunEquipment.Refresh(dungeonManager, playerProvider, cardManager);
		}

		private void EnsureCardManager()
		{
			if (cardManager == null)
				cardManager = FindAnyObjectByType<CardManager>(FindObjectsInactive.Include);
		}

		private void EnsureMonsterSpawner()
		{
			if (monsterSpawner == null)
				monsterSpawner = FindAnyObjectByType<MonsterSpawner>(FindObjectsInactive.Include);
		}

		private static CanvasGroup EnsureGroup(GameObject target)
		{
			CanvasGroup group = target.GetComponent<CanvasGroup>();
			return group != null ? group : target.AddComponent<CanvasGroup>();
		}

		private void StartLoop()
		{
			if (loop != null)
				StopCoroutine(loop);
			loop = StartCoroutine(Loop());
		}

		private void StopLoop()
		{
			if (loop != null)
				StopCoroutine(loop);
		}

		private IEnumerator Loop()
		{
			while (true)
			{
				UpdateUI();
				yield return LoopWait;
			}
		}

		public void ToggleLiveDpsMeter() => SetLiveDpsMeterVisible(ShowLiveDpsMeter == false);

		public void SetLiveDpsMeterVisible(bool visible)
		{
			ShowLiveDpsMeter = visible;
			if (ShowLiveDpsMeter)
				EnsureTelemetryHud();
			if (dpsChip != null)
				dpsChip.style.display = ShowLiveDpsMeter ? DisplayStyle.Flex : DisplayStyle.None;
			lastLiveDpsSecond = int.MinValue;
		}

		private void EnsureTelemetryHud()
		{
			if (telemetryHud != null)
			{
				if (telemetryHud.parent == null && UIRoot.Instance != null && UIRoot.Instance.HudLayer != null)
					UIRoot.Instance.HudLayer.Add(telemetryHud);
				return;
			}
			if (UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
				return;

			telemetryHud = new VisualElement { name = "DungeonRunTelemetryHud", pickingMode = PickingMode.Ignore };
			telemetryHud.AddToClassList("wm-run-telemetry");

			synergyChipRow = new VisualElement { pickingMode = PickingMode.Ignore };
			synergyChipRow.AddToClassList("wm-run-telemetry__row");
			telemetryHud.Add(synergyChipRow);

			dpsChip = CreateTelemetryChip(string.Empty, "wm-run-telemetry__chip--dps", out dpsChipLabel);
			dpsChip.style.display = ShowLiveDpsMeter ? DisplayStyle.Flex : DisplayStyle.None;
			telemetryHud.Add(dpsChip);

			UIRoot.Instance.HudLayer.Add(telemetryHud);
		}

		private void HideTelemetryHud()
		{
			if (telemetryHud == null)
				return;
			telemetryHud.RemoveFromHierarchy();
			lastSynergyHudText = string.Empty;
			lastRelicCount = -1;
			lastLiveDpsSecond = int.MinValue;
		}

		private static VisualElement CreateTelemetryChip(string text, string modifierClass, out Label label)
		{
			VisualElement chip = new() { pickingMode = PickingMode.Ignore };
			chip.AddToClassList("wm-run-telemetry__chip");
			if (string.IsNullOrEmpty(modifierClass) == false)
				chip.AddToClassList(modifierClass);
			VisualElement diamond = new() { pickingMode = PickingMode.Ignore };
			diamond.AddToClassList("wm-run-telemetry__diamond");
			label = new Label(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("wm-run-telemetry__text");
			chip.Add(diamond);
			chip.Add(label);
			return chip;
		}

		private void UpdateSynergyHud()
		{
			if (cardManager == null)
				return;
			if (telemetryHud != null)
			{
				bool paused = TimeManager.Instance != null && TimeManager.Instance.IsPaused;
				telemetryHud.EnableInClassList("wm-run-telemetry--hidden", isSelecting || paused);
			}
			string badge = cardManager.ActiveSynergyBadgeText ?? string.Empty;
			int relicCount = dungeonManager != null && dungeonManager.RunRelics != null ? dungeonManager.RunRelics.Owned.Count : 0;
			if (badge == lastSynergyHudText && relicCount == lastRelicCount)
				return;
			lastSynergyHudText = badge;
			lastRelicCount = relicCount;

			if (string.IsNullOrEmpty(badge) && relicCount <= 0)
			{
				if (synergyChipRow != null)
					synergyChipRow.Clear();
				return;
			}
			EnsureTelemetryHud();
			if (synergyChipRow == null)
				return;

			synergyChipRow.Clear();
			if (string.IsNullOrEmpty(badge) == false)
			{
				string[] parts = badge.Split('/');
				for (int i = 0; i < parts.Length; i++)
				{
					string token = parts[i].Trim();
					if (string.IsNullOrEmpty(token))
						continue;
					synergyChipRow.Add(CreateTelemetryChip(token, null, out _));
				}
			}
			if (relicCount > 0)
				synergyChipRow.Add(CreateTelemetryChip($"유물 x{relicCount}", "wm-run-telemetry__chip--relic", out _));
		}

		private void UpdateLiveDpsMeter()
		{
			if (ShowLiveDpsMeter == false || dungeonManager == null || dungeonManager.Context == null)
				return;
			EnsureTelemetryHud();
			if (dpsChipLabel == null)
				return;
			int wholeSec = (int)dungeonManager.Context.ElapsedTime.TotalSeconds;
			if (wholeSec == lastLiveDpsSecond)
				return;
			lastLiveDpsSecond = wholeSec;
			dpsChipLabel.text = LiveDpsMeterFormatter.FormatTopLine(dungeonManager.Context.ElapsedTime.TotalSeconds, ResolveLiveEquipmentName);
		}

		private static string ResolveLiveEquipmentName(int equipmentId)
		{
			if (equipmentId == DamageInfo.NO_DATA_ID)
				return "스킬";
			EquipmentData data = SOHelper.Get<EquipmentData>(equipmentId);
			return data != null && string.IsNullOrEmpty(data.Name) == false ? data.Name : "기타";
		}

		private void UpdateTime(TimeSpan timeSpan)
		{
			UpdateLiveDpsMeter();
			UpdateSynergyHud();
			progressBar.fillAmount = 1 - (float)(timeSpan.TotalSeconds / dungeonManager.Context.InitialDungeonTime.TotalSeconds);
			bool isBoss = timeSpan == TimeSpan.Zero && dungeonManager.CurDungeon.ObjectiveType == DungeonObjectiveType.Boss;
			bool isFever = SurvivalFeel.Instance != null && SurvivalFeel.Instance.IsFeverActive;
			int overtimeSeconds = dungeonManager.Context.IsOvertime ? (int)dungeonManager.Context.OvertimeSeconds : 0;
			if (overtimeSeconds > 0 && overtimeAnnounced == false)
			{
				overtimeAnnounced = true;
				if (UIManager.TryGetExistingInstance(out UIManager otUi) && playerProvider != null && playerProvider.Current != null)
					otUi.PopText("오버타임 돌입! 보상 증가", TextType.Warning, playerProvider.Current.transform.position + Vector3.up * 2.0f);
			}
			int challengeSeconds = monsterSpawner != null && monsterSpawner.IsChallengeBellActive ? monsterSpawner.ChallengeBellRemainingWholeSeconds : 0;
			int displaySeconds = (int)timeSpan.TotalSeconds;
			if (isBoss != lastDisplayedBossText || displaySeconds != lastDisplayedTimeSeconds || isFever != lastFeverActive || overtimeSeconds != lastOvertimeSeconds || challengeSeconds != lastChallengeBellSeconds)
			{
				bool tickCountdown = displaySeconds != lastDisplayedTimeSeconds && isBoss == false && displaySeconds > 0 && displaySeconds <= 10;
				lastDisplayedBossText = isBoss;
				lastDisplayedTimeSeconds = displaySeconds;
				lastFeverActive = isFever;
				lastOvertimeSeconds = overtimeSeconds;
				lastChallengeBellSeconds = challengeSeconds;
				string baseText = isBoss ? "보스전" : timeSpan.ToString(@"mm\:ss");
				if (isFever)
					timeText.text = $"{baseText}  FEVER";
				else if (challengeSeconds > 0)
					timeText.text = $"{baseText}  BELL {challengeSeconds}s";
				else if (overtimeSeconds > 0)
					timeText.text = $"OT +{TimeSpan.FromSeconds(overtimeSeconds):mm\\:ss}";
				else
					timeText.text = baseText;
				timeText.color = isFever ? feverTimeColor : timeTextBaseColor;
				if (tickCountdown)
				{
					UiSfx.Play(UiSfxEvent.Confirm);
					UIEffects.Punch(timeText.transform, 0.12f, 0.15f);
				}
			}
		}

		private void UpdateDifficulty(DungeonDifficulty curDifficulty)
		{
			bool isHard = curDifficulty == DungeonDifficulty.Hard;
			Color difficultyColor = theme.Difficulty(curDifficulty);
			difficultyRing.color = difficultyColor;
			difficultyRing.SetFill(isHard ? 1f : dungeonManager.Context.DifficultyProgress);
			difficultyText.fontSize = isHard ? hardFontSize : normalFontSize;
			double elapsedSeconds = dungeonManager.Context.ElapsedTime.TotalSeconds;
			double stepSeconds = dungeonManager.Context.DifficultyStepSeconds;
			double remainSeconds = stepSeconds - elapsedSeconds % stepSeconds;
			int remainWholeSeconds = (int)remainSeconds;
			if (difficultyInitialized == false || isHard != lastDifficultyHard || remainWholeSeconds != lastDifficultyRemainSeconds)
			{
				lastDifficultyHard = isHard;
				lastDifficultyRemainSeconds = remainWholeSeconds;
				difficultyRemainText.text = isHard ? string.Empty : TimeSpan.FromSeconds(remainSeconds).ToString(@"m\:ss");
			}
			Color haloColor = difficultyColor;
			haloColor.a = UIEffects.Enabled ? Mathf.Lerp(haloMinAlpha, haloMaxAlpha, Mathf.PingPong(Time.unscaledTime * haloPulseSpeed, 1f)) : haloMinAlpha;
			difficultyHalo.color = haloColor;
			if (curDifficulty != lastDifficulty)
			{
				lastDifficulty = curDifficulty;
				difficultyBurst.Play(difficultyColor);
				UIEffects.Punch(difficultyText.transform, theme.PunchAmount, theme.PunchDuration);
				difficultyText.text = DungeonDifficultyText.Name(curDifficulty);
			}
			else if (difficultyInitialized == false)
			{
				difficultyText.text = DungeonDifficultyText.Name(curDifficulty);
			}
			difficultyInitialized = true;
		}

		private void UpdateNextEvent()
		{
			EnsureMonsterSpawner();
			if (monsterSpawner == null)
				return;
			SurvivalEventEntry nextEvent = monsterSpawner.NextEvent;
			bool hasEvent = nextEvent != null;
			if (hasEvent == false)
			{
				if (lastNextEventVisible)
				{
					lastNextEventVisible = false;
					lastNextEventSeconds = int.MinValue;
					nextEventText.transform.localScale = nextEventRestScale;
				}
				nextEventText.gameObject.SetActive(false);
				return;
			}
			if (lastNextEventVisible == false)
				nextEventText.gameObject.SetActive(true);
			float remain = Mathf.Max(0f, nextEvent.Time - (float)dungeonManager.Context.ElapsedTime.TotalSeconds);
			int remainWholeSeconds = (int)remain;
			bool isElite = nextEvent.Type == SurvivalEventType.Elite;
			bool typeChanged = lastNextEventVisible == false || nextEvent.Type != lastNextEventType;
			if (typeChanged || remainWholeSeconds != lastNextEventSeconds)
			{
				lastNextEventVisible = true;
				lastNextEventType = nextEvent.Type;
				lastNextEventSeconds = remainWholeSeconds;
				string label = isElite ? eliteLabel : swarmLabel;
				if (typeChanged)
					UITermIcon.Attach(nextEventText, theme, isElite ? SurvivalTerm.NextElite : SurvivalTerm.NextWave);
				string remainText = TimeSpan.FromSeconds(remain).ToString(@"m\:ss");
				nextEventText.text = $"{label} {remainText}";
			}
			bool isSoon = remain <= nextEvent.AnnounceLead;
			nextEventText.color = isSoon ? nextEventSoonColor : nextEventNormalColor;
			float pulse = ComputeNextEventPulseScale(isSoon, UIEffects.Enabled, Time.unscaledTime, nextEventSoonPulseAmplitude, nextEventSoonPulseSpeed);
			nextEventText.transform.localScale = nextEventRestScale * pulse;
		}

		// 다음 정예와 웨이브 임박 시 글자 맥동 크기 배율
		public static float ComputeNextEventPulseScale(bool isSoon, bool effectsEnabled, float time, float amplitude, float speed)
		{
			if (isSoon == false || effectsEnabled == false || amplitude <= 0f || speed <= 0f)
				return 1f;
			return 1f + (0.5f + 0.5f * Mathf.Sin(time * speed)) * amplitude;
		}

		public override void UpdateUI()
		{
			UpdateDifficulty(dungeonManager.Context.CurDifficulty);
			UpdateTime(dungeonManager.Context.DungeonCurTime);
			UpdateNextEvent();
			UpdateRunEquipment();
			UpdateMasteryHud();
			questGrid.UpdateUI();
		}
	}
}
