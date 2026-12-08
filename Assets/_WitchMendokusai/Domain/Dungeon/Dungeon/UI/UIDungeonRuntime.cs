using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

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
		private DungeonDifficulty lastDifficulty;
		[SerializeField] private TextMeshProUGUI nextEventText;
		[SerializeField] private string eliteLabel = "다음 정예";
		[SerializeField] private string swarmLabel = "다음 웨이브";
		[SerializeField] private Color nextEventNormalColor = new(0.902f, 0.902f, 0.914f, 1f);
		[SerializeField] private Color nextEventSoonColor = new(0.878f, 0.604f, 0.18f, 1f);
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
			CacheSceneRefs();
		}

		protected override void OnOpen()
		{
			StartLoop();
		}

		protected override void OnClose()
		{
			StopLoop();
			isSelecting = false;
			SetHudVisible(true);
			RunEquipment.Hide();
			HideMasteryHud();
		}

		// 던전 도중 로비 이동으로 씬이 내려가면 OnClose 없이 파괴됨
		private void OnDestroy()
		{
			StopLoop();
			runEquipmentBinder?.Hide();
			HideMasteryHud();
		}

		private void Update()
		{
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
			WaitForSeconds wait = new(.05f);

			while (true)
			{
				UpdateUI();
				yield return wait;
			}
		}

		private void UpdateTime(TimeSpan timeSpan)
		{
			progressBar.fillAmount = 1 - (float)(timeSpan.TotalSeconds / dungeonManager.Context.InitialDungeonTime.TotalSeconds);
			timeText.text = timeSpan == TimeSpan.Zero && dungeonManager.CurDungeon.ObjectiveType == DungeonObjectiveType.Boss ? "보스전" : timeSpan.ToString(@"mm\:ss");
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
			difficultyRemainText.text = isHard ? string.Empty : TimeSpan.FromSeconds(stepSeconds - elapsedSeconds % stepSeconds).ToString(@"m\:ss");
			Color haloColor = difficultyColor;
			haloColor.a = UIEffects.Enabled ? Mathf.Lerp(haloMinAlpha, haloMaxAlpha, Mathf.PingPong(Time.unscaledTime * haloPulseSpeed, 1f)) : haloMinAlpha;
			difficultyHalo.color = haloColor;
			if (curDifficulty != lastDifficulty)
			{
				lastDifficulty = curDifficulty;
				difficultyBurst.Play(difficultyColor);
				UIEffects.Punch(difficultyText.transform, theme.PunchAmount, theme.PunchDuration);
			}

			difficultyText.text = DungeonDifficultyText.Name(curDifficulty);
		}

		private void UpdateNextEvent()
		{
			EnsureMonsterSpawner();
			if (monsterSpawner == null)
				return;
			SurvivalEventEntry nextEvent = monsterSpawner.NextEvent;
			nextEventText.gameObject.SetActive(nextEvent != null);
			if (nextEvent == null)
				return;
			float remain = Mathf.Max(0f, nextEvent.Time - (float)dungeonManager.Context.ElapsedTime.TotalSeconds);
			bool isElite = nextEvent.Type == SurvivalEventType.Elite;
			string label = isElite ? eliteLabel : swarmLabel;
			UITermIcon.Attach(nextEventText, theme, isElite ? SurvivalTerm.NextElite : SurvivalTerm.NextWave);
			string remainText = TimeSpan.FromSeconds(remain).ToString(@"m\:ss");
			nextEventText.text = $"{label} {remainText}";
			nextEventText.color = remain <= nextEvent.AnnounceLead ? nextEventSoonColor : nextEventNormalColor;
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
