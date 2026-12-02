using System;
using System.Collections.Generic;
using System.Linq;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace WitchMendokusai
{
	public class UIManager : MonoBehaviour
	{
		public static UIManager Instance { get; private set; }

		public static bool TryGetExistingInstance(out UIManager mgr)
		{
			mgr = Instance;
			return mgr != null;
		}

		// Public Properties
		public List<IUIPanelGroup> PanelGroups { get; private set; } = new();
		// TASK-WM-118 I3 — NPC = *cross-wiring*(씬 sibling 참조), 콘텐츠 X.
		// 구: UIManager.Start 가 할당 → 다른 패널그룹(UINPC) Start 가 uiManager.NPC
		// 읽음 = 무보장 Start 순서 → uiManager.NPC null → UINPCMenu.OnInit:74 NRE
		// (마스킹 체인 :51→:47→:74 의 메커니즘). lazy 프로퍼티 = 접근 시 self-resolve
		// → Start 순서 무관(WM-115 R1/R5 eager→lazy 정합). 콘텐츠 생성은 Start 잔존
		// (WM-078 #5b ValueFactory 재앙 회피 제약 보존). R4 자식주입=InjectGameObject 불변.
		private UINPC _npc;
		public UINPC NPC => _npc != null
			? _npc
			: (_npc = FindAnyObjectByType<UINPC>(FindObjectsInactive.Include));
		public TransitionView Transition { get; private set; }
		public UIChat Chat { get; private set; }
		public SpeechBubbleView SpeechBubble { get; private set; }
		public DialogueStageView DialogueStage { get; private set; }
		public CutSceneModule CutSceneModule { get; private set; }
		[field: SerializeField] public Canvas BaseCanvas { get; private set; }

		private UIRoot uiRoot;
		private WindowManager windowManager;
		private IObjectResolver container;
		private IDisposable questCompletedSub;

		[Inject]
		public void Construct(UIRoot uiRoot, WindowManager windowManager, IObjectResolver container, ISubscriber<QuestCompletedEvent> questCompletedSubscriber)
		{
			this.uiRoot = uiRoot;
			this.windowManager = windowManager;
			this.container = container;
			questCompletedSub = questCompletedSubscriber.Subscribe(OnQuestCompleted);
		}

		/// <summary>
		/// Toolkit IUIPanel 을 글로벌 UIRoot 에 AddComponent + DI 주입해 생성.
		/// 씬 prefab 미배치 Toolkit 패널의 owner-push 생성 경로 (InventoryView 등 선례 동형).
		/// 호출 시점 = panel-group Init(Awake, Construct 후) → uiRoot/container 보장.
		/// TASK-WM-113 S2 substrate.
		/// </summary>
		private readonly List<UIToolkitPanel> createdToolkitPanels = new();

		public T CreateToolkitPanel<T>() where T : UIToolkitPanel
		{
			T panel = uiRoot.gameObject.AddComponent<T>();
			createdToolkitPanels.Add(panel);
			container.Inject(panel);
			return panel;
		}
	
		[SerializeField] private UIDungeon dungeonPrefab = null;
		[SerializeField] private UIAdventurerGuild adventurerGuildPrefab = null;

		private FloatingTextView floatingText;
		private UIAdventurerGuild adventurerGuild;

		// 씬(World) 한정 UI Toolkit View — 글로벌 UIRoot 에 AddComponent 후 OnDestroy 에서 정리.
		private InventoryView inventoryView;
		private HotbarView hotbarView;
		private BuildingBarView buildingBarView;
		private QuestView questView;
		private AchievementView achievementView;
		private DollView dollView;
		// 인형 창. 키 말고 마을 인형 공방에서도 엶
		public DollView Dolls => dollView;
		private StatusView statusView;
		private PopupView popupView;
		private StagePopupView stagePopupView;
		private ChestStorageView chestStorageView;

		public bool IsAnyPanelFullscreenOpen
		{
			get
			{
				PanelGroups.RemoveAll(ui => ui == null || ui.Equals(null));
				return PanelGroups.Any(ui => ui.IsPanelOpen && ui.TryGetCurPanel(out IUIPanel panel) && IsLivePanelFullscreen(panel));
			}
		}

		/// <summary>
		/// 포인터로 조작하는 UI 가 하나라도 열려 있는지. 커서 잠금과 시선 입력을 풀지의 단일 판정 지점 (GameConditionType.IsPointerUIOpen)
		/// 새 창이나 패널은 아래 세 갈래 중 하나에 들어가면 따로 등록할 것이 없음
		///   전체화면 패널 묶음 (상점, 제작, 던전 입구 등)
		///   현재 패널 기록이 없는 열린 패널 묶음 (솥 지도)
		///   창 관리자의 열린 창 (인벤토리, 스탯, 퀘스트, 인형, 단축키 안내, 보관 상자, 개발 창)
		/// 이 판정 밖에서 이미 풀리는 UI: 전체 메뉴, 설정, 업적, 도감, 마도서는 열리면 시간이 멈춰 (IsPaused), 대화 화면과 선택지는 입력을 쥐어 (IsTyping)
		/// </summary>
		public bool IsPointerUIOpen => HasPointerPanel(PanelGroups) || windowManager.GetTopmostOpen() != null;

		/// <summary> 열린 전체화면 패널이나, 현재 패널 기록이 없는 채 열린 패널 묶음이 있는지. 창 관리자의 창은 따로 봄 </summary>
		public static bool HasPointerPanel(List<IUIPanelGroup> panelGroups)
		{
			panelGroups.RemoveAll(ui => ui == null || ui.Equals(null));
			return panelGroups.Any(ui => ui.IsPanelOpen && (ui.TryGetCurPanel(out IUIPanel panel) == false || IsLivePanelFullscreen(panel)));
		}

		private static bool IsLivePanelFullscreen(IUIPanel panel) => panel != null && panel.Equals(null) == false && panel.IsFullscreen;

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		private void OnQuestCompleted(QuestCompletedEvent evt)
		{
			if (evt.QuestSOID == -1)
			{
				return;
			}

			QuestSO questSO = SOHelper.GetQuestSO(evt.QuestSOID);
			Debug.Assert(questSO != null, $"OnQuestCompleted: QuestSO ID={evt.QuestSOID} not registered in SOManager");
			if (questSO.Data.ShowCompletePopup == false)
			{
				return;
			}
			Popup(questSO);
		}

		private void OnDestroy()
		{
			questCompletedSub?.Dispose();

			if (inventoryView != null)
				Destroy(inventoryView);
			if (hotbarView != null)
				Destroy(hotbarView);
			if (buildingBarView != null)
				Destroy(buildingBarView);
			if (questView != null)
				Destroy(questView);
			if (achievementView != null)
				Destroy(achievementView);
			if (dollView != null)
				Destroy(dollView);
			if (statusView != null)
				Destroy(statusView);
			if (popupView != null)
				Destroy(popupView);
			if (stagePopupView != null)
				Destroy(stagePopupView);
			if (chestStorageView != null)
				Destroy(chestStorageView);
			if (floatingText != null)
				Destroy(floatingText);
			if (SpeechBubble != null)
				Destroy(SpeechBubble);
			if (DialogueStage != null)
				Destroy(DialogueStage);
			if (Transition != null)
				Destroy(Transition);

			for (int i = createdToolkitPanels.Count - 1; i >= 0; i--)
			{
				if (createdToolkitPanels[i] != null)
					Destroy(createdToolkitPanels[i]);
			}
			createdToolkitPanels.Clear();

			if (Instance == this)
				Instance = null;
		}

		// TASK-WM-115 R2 — Instantiate-before-Inject NRE 차단 seam.
		// prefab 을 비활성 토글한 채 Instantiate → 인스턴스 자식 OnEnable 미발화 →
		// container.Inject 로 deps 주입 완료 후 활성 → OnEnable 이 valid deps 로 실행.
		// (ObjectPoolManager.ObjectPool.CreateObject 와 동일 canonical 패턴.)
		private T InstantiateInjectedActive<T>(T prefab, Transform parent, bool activateAfter) where T : Component
		{
			bool prefabWasActive = prefab.gameObject.activeSelf;
			if (prefabWasActive)
				prefab.gameObject.SetActive(false);

			T inst = Instantiate(prefab, parent);

			if (prefabWasActive)
				prefab.gameObject.SetActive(true);

			foreach (MonoBehaviour mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
			{
				// 스크립트 빠진 컴포넌트는 배열에 null 로 온다. 넘기면 VContainer 가 터지고
				// 조립이 여기서 끊겨 뒤쪽 View 가 전부 null 로 남는다 (2026-09-05 실측)
				// 데이터 문제 자체는 MissingScriptGuardTest 가 잡는다. 여기서는 이름만 남기고 계속
				if (mb == null)
				{
					Debug.LogWarning($"{nameof(UIManager)}: 스크립트 빠진 컴포넌트 건너뜀 -- {prefab.name}");
					continue;
				}

				container.Inject(mb);
			}

			if (activateAfter)
				inst.gameObject.SetActive(true);

			return inst;
		}

		private void Start()
		{
			// container 의존 UI 생성/주입 — Awake(container null) 도 Construct(SceneLifetimeScope Build 중 →
			// 대량 container.Inject 재진입 = ValueFactory catastrophe) 도 아닌 Start.
			// Start = Construct 후 + Build 완료 후 → container valid, 재진입 0 (캐스케이드 d405bfde 검증 패턴, TASK-WM-078 2026-05-16).
			// Content UIs — 계층 전체 inject (UIDungeonRuntime / UIDungeonResult / UIDungeonEntrance 등)
			// TASK-WM-115 R2 — 비활성 Instantiate → 자식 전체 Inject → 활성. active prefab 을
			// 그냥 Instantiate 하면 자식 OnEnable 이 container.Inject *전* 발화 → deps null NRE
			// (UIQuestGrid.OnEnable timeManager null). ObjectPoolManager.CreateObject 와 동일 검증 패턴.
			UIDungeon dungeonInst = InstantiateInjectedActive(dungeonPrefab, BaseCanvas.transform, activateAfter: true);

			adventurerGuild = InstantiateInjectedActive(adventurerGuildPrefab, BaseCanvas.transform, activateAfter: false);

			// Common UIs
			// init-order-ok: 둘 다 씬·프리팹에 미리 놓인 것이다 — 코드로 만드는 곳이 0곳(전수 확인 2026-08-08).
			CutSceneModule = FindAnyObjectByType<CutSceneModule>(FindObjectsInactive.Include);
			Chat = FindAnyObjectByType<UIChat>(FindObjectsInactive.Include); // init-order-ok: 위와 같은 이유.
			container.Inject(Chat);

			// TASK-WM-118 I3 — NPC 할당 제거(이제 lazy 프로퍼티, 접근 시 self-resolve =
			// Start 순서 무관). 아래 NPC 접근이 lazy resolve 트리거 + 자식 주입.
			// TASK-WM-115 R4 — container.Inject(NPC) = UINPC 컴포넌트만 → 씬배치 자식 패널
			// ([Panel] NPC/DungeonEntrance·Shop·Pot·… 의 [Inject] Construct) 미주입 →
			// UIDungeonEntrance.dungeonManager null → EnterTheDungeon NRE. R3b 와 동일 root.
			// InjectGameObject = VContainer 표준 계층-재귀 (established 패턴 수렴).
			container.InjectGameObject(NPC.gameObject);

			// 씬 한정 view 등록 — 글로벌 UIRoot 에 AddComponent
			GameObject uiRootGameObject = uiRoot.gameObject;
			inventoryView = uiRootGameObject.AddComponent<InventoryView>();
			container.Inject(inventoryView);
			hotbarView = uiRootGameObject.AddComponent<HotbarView>();
			container.Inject(hotbarView);
			buildingBarView = uiRootGameObject.AddComponent<BuildingBarView>();
			container.Inject(buildingBarView);
			questView = uiRootGameObject.AddComponent<QuestView>();
			container.Inject(questView);
			achievementView = uiRootGameObject.AddComponent<AchievementView>();
			achievementView.Settings = uiRoot.AchievementSettings;
			container.Inject(achievementView);
			dollView = uiRootGameObject.AddComponent<DollView>();
			container.Inject(dollView);
			statusView = uiRootGameObject.AddComponent<StatusView>();
			container.Inject(statusView);
			popupView = uiRootGameObject.AddComponent<PopupView>();
			container.Inject(popupView);
			stagePopupView = uiRootGameObject.AddComponent<StagePopupView>();
			container.Inject(stagePopupView);
			chestStorageView = uiRootGameObject.AddComponent<ChestStorageView>();
			container.Inject(chestStorageView);
			floatingText = uiRootGameObject.AddComponent<FloatingTextView>();
			container.Inject(floatingText);
			floatingText.SetCanvas(BaseCanvas);
			SpeechBubble = uiRootGameObject.AddComponent<SpeechBubbleView>();
			container.Inject(SpeechBubble);
			DialogueStage = uiRootGameObject.AddComponent<DialogueStageView>();
			container.Inject(DialogueStage);
			// DialogueRunner — SceneLifetimeScope.RegisterComponentOnNewGameObject 추출. 여기서 AddComponent X.
			Transition = uiRootGameObject.AddComponent<TransitionView>();
			container.Inject(Transition);

			RegisterOverlayUI(NPC);

			// 조립 끝 표식 (2026-09-05)
			// 없으면 Start 가 중간에서 끊긴 것 -> 뒤쪽 View (floatingText 등) null -> 한참 뒤 엉뚱한 자리에서 NRE
			// 실측: PopText 와 PopDamage 의 NRE 가 floatingText null. 끊긴 지점을 못 짚어 이 표식을 박음
			Debug.Log($"{nameof(UIManager)}: 씬 View 조립 끝");
		}

		public void RegisterOverlayUI(IUIPanelGroup ui)
		{
			if (ui == null || PanelGroups.Contains(ui))
				return;

			PanelGroups.Add(ui);
		}

		public void PopDamage(DamageInfo damageInfo, Vector3? pos = null, ulong targetId = 0)
		{
			// 상태이상 틱은 종류별 색과 아이콘. 피해마다 코루틴을 만들지 않고 바로 띄움
			if (damageInfo.type == DamageType.StatusTick)
			{
				floatingText.ShowStatusTick(damageInfo.statusType, damageInfo.damage.ToString(), pos, targetId);
				return;
			}
			TextType textType = DamageUtil.DamageTypeToTextType(damageInfo.type);
			floatingText.Show(textType, damageInfo.damage.ToString(), pos, targetId);
		}

		public void PopText(string msg, TextType textType, Vector3? pos = null)
		{
			StartCoroutine(floatingText.AniTextUI(textType, msg, pos));
		}

		public void StagePopup(Stage stage)
		{
			stagePopupView.Popup(stage);
		}

		public void Popup(DataSO dataSO)
		{
			popupView.Popup(dataSO);
		}

		public void OnCancelInput()
		{
			SettingView settingView = uiRoot.SettingView;

			// 메뉴 위의 확인 팝업이 가장 위. 취소하면 팝업만 닫혀 메뉴로
			if (uiRoot.MenuConfirmView.IsOpen)
			{
				uiRoot.MenuConfirmView.Cancel();
				return;
			}

			if (settingView.IsOpen == false && DialogueStage != null && DialogueStage.TryHandleCancel())
				return;

			// SettingView가 열려있으면 먼저 닫음
			if (settingView.IsOpen)
			{
				settingView.Close();
				return;
			}

			FullMenuView fullMenuView = uiRoot.FullMenuView;
			if (fullMenuView.IsOpen)
			{
				fullMenuView.Close();
				return;
			}

			// 업적도 창 관리자 밖의 전체 화면. 상세, 도감, 벽 순으로 한 단계씩 뒤로
			if (achievementView != null && achievementView.IsOpen)
			{
				achievementView.Back();
				return;
			}

			// 도감도 창 관리자 밖의 전체 화면. 장, 목록 순으로 한 단계씩 뒤로
			if (DiscoveryScreen.TryGetExistingInstance(out DiscoveryScreen discoveryScreen) && discoveryScreen.IsOpen)
			{
				discoveryScreen.Back();
				return;
			}

			// 마도서는 창 관리자 밖의 전체 화면. 여기서 닫지 않으면 마도서 위에 메뉴가 열림. 팝업, 화면 순으로 한 단계씩
			if (uiRoot.MagicBookView.IsOpen)
			{
				uiRoot.MagicBookView.Back();
				return;
			}

			// UI Toolkit WindowManager가 관리하는 윈도우가 열려있으면 그 쪽이 닫음 (중복 처리 방지)
			if (windowManager != null && windowManager.GetTopmostOpen() != null)
				return;

			PanelGroups.RemoveAll(ui => ui == null || ui.Equals(null));

			// 닫을 수 있는 UI 닫기
			foreach (IUIPanelGroup ui in PanelGroups)
			{
				if (ui.IsPanelOpen && ui.CanBeClosedByCancelInput)
				{
					if (ui.TryGetCurPanel(out IUIPanel panel) && panel is IUIPanelInputOwner owner && owner.HandleCancelInput())
						return;

					ui.ClosePanel();
					return;
				}
			}

			// 닫을 것이 없으면 전체 메뉴. 설정창은 메뉴 안의 버튼
			uiRoot.FullMenuView.Open();
		}

	}
}
