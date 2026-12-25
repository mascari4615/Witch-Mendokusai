using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	public class UIDungeonRuntime : UIPanel
	{
		[field: Header("_" + nameof(UIDungeonRuntime))]
		// 옛 uGUI 머리. 목표 목록 (UIQuestGrid) 의 갱신만 쓰고 실행 중에는 투명하게
		[SerializeField] private GameObject header;
		[SerializeField] private SurvivalUITheme theme;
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
		[SerializeField] private string eliteLabel = "다음 정예";
		[SerializeField] private string swarmLabel = "다음 웨이브";
		private bool lastFeverActive;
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
		private MonsterSpawner monsterSpawner;
		[SerializeField, Min(0f), Tooltip("숙련 조각이 HUD 로 날아 나오는 높이 (인물 발에서 m)")] private float masteryPickupHeight = 0.6f;
		[SerializeField] private string battleHudObjectName = "[Block] Lower";
		private CardManager cardManager;
		private CanvasGroup battleHudGroup;
		private bool isSelecting;
		private UIQuestGrid questGrid;
		private Coroutine loop;
		// VisualElement 는 MonoBehaviour 생성 때 못 만들어서 처음 쓸 때 만듦
		private RunEquipmentHudBinder runEquipmentBinder;
		private RunEquipmentHudBinder RunEquipment => runEquipmentBinder ??= new RunEquipmentHudBinder();
		// 오른쪽 위 시간, 난이도, 목표, 다음 정예
		private DungeonRunHud runHud;
		private DungeonRunHud RunHud => runHud ??= new DungeonRunHud();
		// 위 가운데 보스 체력
		private BossHpHudBinder bossHp;
		private BossHpHudBinder BossHp => bossHp ??= new BossHpHudBinder();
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
			HideHeader();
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
			lastChallengeBellSeconds = -1;
			lastLiveDpsSecond = int.MinValue;
			lastSynergyHudText = string.Empty;
			lastRelicCount = -1;
			overtimeAnnounced = false;
			SetLiveDpsMeterVisible(LiveDpsMeterSettings.IsEnabled());
			if (synergyChipRow != null)
				synergyChipRow.Clear();
			BossHp.Attach();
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
			runHud?.RemoveFromHierarchy();
			bossHp?.Detach();
		}

		// 던전 도중 로비 이동으로 씬이 내려가면 OnClose 없이 파괴됨
		private void OnDestroy()
		{
			StopLoop();
			runEquipmentBinder?.Hide();
			HideMasteryHud();
			HideTelemetryHud();
			runHud?.RemoveFromHierarchy();
			bossHp?.Detach();
		}

		private void Update()
		{
			if (telemetryHud != null)
			{
				bool paused = TimeManager.Instance != null && TimeManager.Instance.IsPaused;
				telemetryHud.EnableInClassList("wm-run-telemetry--hidden", isSelecting || paused || UIBossRelicChoice.IsOpen);
			}
			BossHp.Refresh();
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
			CacheBattleHudGroup();
			EnsureCardManager();
			EnsureMonsterSpawner();
		}

		// 끄면 그 안의 목표 목록 (UIQuestGrid) 갱신이 멈춰서 투명하게만
		private void HideHeader()
		{
			CanvasGroup headerGroup = EnsureGroup(header);
			headerGroup.alpha = 0f;
			headerGroup.interactable = false;
			headerGroup.blocksRaycasts = false;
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
			CacheBattleHudGroup();
			if (battleHudGroup != null)
			{
				battleHudGroup.alpha = isVisible ? 1f : 0f;
				battleHudGroup.blocksRaycasts = isVisible;
				battleHudGroup.interactable = isVisible;
			}
			RunEquipment.SetVisible(isVisible);
			MasteryHud.SetVisible(isVisible);
			RunHud.SetVisible(isVisible);
			BossHp.SetVisible(isVisible);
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
			// 체력 묶음의 맨 아래 줄. 묶음이 아직 안 떴으면 다음 갱신에
			if (MasteryHud.parent == null)
			{
				PlayerVitalsHud vitalsHud = UIRoot.Instance.HudLayer.Q<PlayerVitalsHud>();
				if (vitalsHud == null)
					return;
				vitalsHud.AttachExtraRow(MasteryHud);
			}
			MasteryHud.Refresh(DollMasteryRun.Data, DollMasteryRun.Active, DollMasteryRun.Version, MasteryPickupOrigin(), Time.unscaledTime);
		}

		// 조각이 HUD 로 날아 나올 자리. 인물 몸 가운데의 패널 좌표
		private Vector2 MasteryPickupOrigin()
		{
			Vector3 body = PlayerProvider.Instance.CurrentObject.transform.position + Vector3.up * masteryPickupHeight;
			Vector3 screen = Camera.main.WorldToScreenPoint(body);
			return RuntimePanelUtils.ScreenToPanel(MasteryHud.panel, new Vector2(screen.x, Screen.height - screen.y));
		}

		private void HideMasteryHud()
		{
			if (masteryHud == null)
				return;
			if (masteryHud.parent is PlayerVitalsHud vitalsHud)
				vitalsHud.DetachExtraRow(masteryHud);
			masteryHud.ResetShown();
		}

		// 스킬창: 이동 스킬과 장비. 장착 모드와 랜덤 모드 둘 다 (사용자 2026-11-18 "스킬창에는 장비들")
		private void UpdateRunEquipment()
		{
			EnsureCardManager();
			RunEquipment.Refresh(dungeonManager, playerProvider, cardManager);
			// 건축 막대가 이 자리를 씀. 마을 스킬 바 (UISkillBar) 와 같은 조건
			RunEquipment.SetVisible(isSelecting == false && UIHideWhileChatting.IsHidden == false);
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
			label = new Label(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("wm-run-telemetry__text");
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
			SOHelper.TryGet(equipmentId, out EquipmentData data);
			return data != null && string.IsNullOrEmpty(data.Name) == false ? data.Name : "기타";
		}

		private void UpdateTime(TimeSpan timeSpan)
		{
			UpdateLiveDpsMeter();
			UpdateSynergyHud();
			bool isBoss = timeSpan == TimeSpan.Zero && dungeonManager.CurDungeon.ObjectiveType == DungeonObjectiveType.Boss;
			bool isFever = SurvivalFeel.Instance != null && SurvivalFeel.Instance.IsFeverActive;
			if (dungeonManager.Context.IsOvertime && overtimeAnnounced == false)
			{
				overtimeAnnounced = true;
				if (UIManager.TryGetExistingInstance(out UIManager otUi) && playerProvider != null && playerProvider.Current != null)
					otUi.PopText("오버타임 돌입! 보상 증가", TextType.Warning, playerProvider.Current.transform.position + Vector3.up * 2.0f);
			}
			int challengeSeconds = monsterSpawner != null && monsterSpawner.IsChallengeBellActive ? monsterSpawner.ChallengeBellRemainingWholeSeconds : 0;
			int displaySeconds = (int)timeSpan.TotalSeconds;
			if (isBoss != lastDisplayedBossText || displaySeconds != lastDisplayedTimeSeconds || isFever != lastFeverActive || challengeSeconds != lastChallengeBellSeconds)
			{
				bool tickCountdown = displaySeconds != lastDisplayedTimeSeconds && isBoss == false && displaySeconds > 0 && displaySeconds <= 10;
				lastDisplayedBossText = isBoss;
				lastDisplayedTimeSeconds = displaySeconds;
				lastFeverActive = isFever;
				lastChallengeBellSeconds = challengeSeconds;
				string baseText = isBoss ? "보스전" : timeSpan.ToString(@"mm\:ss");
				if (isFever)
					RunHud.SetTime(baseText, "FEVER", isFever: true);
				else if (challengeSeconds > 0)
					RunHud.SetTime(baseText, $"BELL {challengeSeconds}s", isFever: false);
				else
					RunHud.SetTime(baseText, string.Empty, isFever: false);
				if (tickCountdown)
				{
					UiSfx.Play(UiSfxEvent.Confirm);
					if (UIEffects.Enabled)
						RunHud.PulseTime();
				}
			}
		}

		private void UpdateDifficulty(DungeonDifficulty curDifficulty)
		{
			bool isHard = curDifficulty == DungeonDifficulty.Hard;
			RunHud.SetDifficultyProgress(isHard ? 1f : dungeonManager.Context.DifficultyProgress);
			double elapsedSeconds = dungeonManager.Context.ElapsedTime.TotalSeconds;
			double stepSeconds = dungeonManager.Context.DifficultyStepSeconds;
			double remainSeconds = stepSeconds - elapsedSeconds % stepSeconds;
			int remainWholeSeconds = (int)remainSeconds;
			if (difficultyInitialized == false || isHard != lastDifficultyHard || remainWholeSeconds != lastDifficultyRemainSeconds)
			{
				lastDifficultyHard = isHard;
				lastDifficultyRemainSeconds = remainWholeSeconds;
				RunHud.SetDifficultyRemain(isHard ? string.Empty : TimeSpan.FromSeconds(remainSeconds).ToString(@"m\:ss"));
			}
			bool changed = curDifficulty != lastDifficulty;
			if (changed || difficultyInitialized == false)
				RunHud.SetDifficulty(DungeonDifficultyText.Name(curDifficulty), theme.Difficulty(curDifficulty));
			if (changed && UIEffects.Enabled)
				RunHud.PulseDifficulty();
			lastDifficulty = curDifficulty;
			difficultyInitialized = true;
		}

		private void UpdateNextEvent()
		{
			EnsureMonsterSpawner();
			SurvivalEventEntry nextEvent = monsterSpawner != null ? monsterSpawner.NextEvent : null;
			if (nextEvent == null)
			{
				lastNextEventVisible = false;
				lastNextEventSeconds = int.MinValue;
				RunHud.HideNextEvent();
				return;
			}
			float remain = Mathf.Max(0f, nextEvent.Time - (float)dungeonManager.Context.ElapsedTime.TotalSeconds);
			int remainWholeSeconds = (int)remain;
			if (lastNextEventVisible == false || nextEvent.Type != lastNextEventType || remainWholeSeconds != lastNextEventSeconds)
			{
				lastNextEventVisible = true;
				lastNextEventType = nextEvent.Type;
				lastNextEventSeconds = remainWholeSeconds;
				bool isElite = nextEvent.Type == SurvivalEventType.Elite;
				RunHud.SetNextEvent(theme.TermIcon(isElite ? SurvivalTerm.NextElite : SurvivalTerm.NextWave), isElite ? eliteLabel : swarmLabel,
					TimeSpan.FromSeconds(remain).ToString(@"m\:ss"));
			}
			bool isSoon = remain <= nextEvent.AnnounceLead;
			RunHud.SetNextEventSoon(isSoon, ComputeNextEventPulseScale(isSoon, UIEffects.Enabled, Time.unscaledTime, nextEventSoonPulseAmplitude, nextEventSoonPulseSpeed));
		}

		// 목표 목록. 고르는 규칙은 UIQuestGrid 것을 그대로 받아 이름과 달성만 보임
		private void UpdateObjectives()
		{
			questGrid.UpdateUI();
			int count = Mathf.Min(questGrid.ShownQuests.Count, questGrid.Slots.Count);
			RunHud.SetObjectiveCount(count);
			for (int i = 0; i < count; i++)
			{
				RuntimeQuest quest = questGrid.ShownQuests[i];
				QuestSO data = quest.QuestSOID == -1 ? null : SOHelper.GetQuestSO(quest.QuestSOID);
				RunHud.SetObjective(i, data != null ? data.Name : quest.Name, quest.State >= RuntimeQuestState.CanComplete);
			}
		}

		private void AttachRunHud()
		{
			if (RunHud.parent == null && UIRoot.Instance != null && UIRoot.Instance.HudLayer != null)
				UIRoot.Instance.HudLayer.Add(RunHud);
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
			AttachRunHud();
			UpdateDifficulty(dungeonManager.Context.CurDifficulty);
			UpdateTime(dungeonManager.Context.DungeonCurTime);
			UpdateNextEvent();
			UpdateRunEquipment();
			UpdateMasteryHud();
			UpdateObjectives();
		}
	}
}
