using System;
using System.Collections.Generic;
using System.Linq;
using MessagePipe;
using UnityEngine;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	public class GameManager : MonoBehaviour, IMendTarget
	{
		public static GameManager Instance { get; private set; }

		public static bool TryGetExistingInstance(out GameManager mgr)
		{
			mgr = Instance;
			return mgr != null;
		}

		public GameCondition Conditions { get; private set; }

		private InputManager inputManager;
		private DataManager dataManager;
		private ObjectPoolManager objectPoolManager;
		private TimeManager timeManager;
		private SOManager soManager;
		private IEffectRunner effectRunner;
		private UnitObject playerObject;
		// TASK-WM-107 Slice 4 — SkillContext 가 운반할 app 서비스 (PlayerProvider 는 RegisterLeaf 싱글턴).
		private PlayerProvider playerProvider;
		private SkillTreeCatalog skillTrees;

		private IDisposable objectBoundSub;
		private IDisposable despawnedSub;

		[Inject]
		public void Construct(InputManager inputManager, DataManager dataManager, ObjectPoolManager objectPoolManager, TimeManager timeManager, SOManager soManager,
			IEffectRunner effectRunner, PlayerProvider playerProvider, SkillTreeCatalog skillTrees,
			ISubscriber<PlayerObjectBoundEvent> objectBoundSubscriber, ISubscriber<PlayerDespawnedEvent> despawnedSubscriber)
		{
			this.skillTrees = skillTrees;
			this.inputManager = inputManager;
			this.dataManager = dataManager;
			this.objectPoolManager = objectPoolManager;
			this.timeManager = timeManager;
			this.soManager = soManager;
			this.effectRunner = effectRunner;
			this.playerProvider = playerProvider;
			objectBoundSub = objectBoundSubscriber.Subscribe(OnPlayerObjectBound);
			despawnedSub = despawnedSubscriber.Subscribe(OnPlayerDespawned);
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;

			Conditions = new GameCondition(() => playerObject, inputManager, timeManager);
			GameConditionBridge.Register(Conditions);

			FloatVariable joystickX = soManager.JoystickX;
			FloatVariable joystickY = soManager.JoystickY;
			JoystickBridge.GetX = () => joystickX.RuntimeValue;
			JoystickBridge.GetY = () => joystickY.RuntimeValue;
			WindowLayoutBridge.Register(soManager.WindowLayoutData);

		}

		private void OnDestroy()
		{
			objectBoundSub?.Dispose();
			despawnedSub?.Dispose();

			if (Instance == this)
				Instance = null;
		}

		private void OnPlayerObjectBound(PlayerObjectBoundEvent evt) => playerObject = evt.Object;
		private void OnPlayerDespawned(PlayerDespawnedEvent evt) => playerObject = null;

		// 게임 상태 초기화
		public void Init()
		{
			ObjectBufferManager.ClearObjects(ObjectType.Drop);
			ObjectBufferManager.ClearObjects(ObjectType.Monster);
			ObjectBufferManager.ClearObjects(ObjectType.ResourceNode);
			ObjectBufferManager.ClearObjects(ObjectType.Skill);
			ObjectBufferManager.ClearObjects(ObjectType.SpawnCircle);

			playerObject.Init(GetDoll(dataManager.CurDollID));
			// 스탯 초기화는 알림이 없어 획득 범위를 직접 되돌림
			playerProvider.Current.UpdatePickupRange();

			dataManager.QuestManager.RemoveQuests(QuestType.Dungeon);
			dataManager.GameStat.UpdateData(dataManager.DungeonStat);
		}

		private DollPassiveRunner dollPassive;
		// 지금 도는 전용 무기 오브젝트. 형태가 바뀌면 이것을 갈아 끼움
		private GameObject signatureObject;

		public void InitEquipment()
		{
			ApplyDollPassive();
			if (mendRunner != null)
				mendRunner.Release();
			mendRunner = null;
			if (levelGrowthRunner != null)
				levelGrowthRunner.Release();
			levelGrowthRunner = null;
			DollMasteryRun.Begin(GetDoll(dataManager.CurDollID).Mastery);
			HitMarks.Clear();
			formMoment = new DollFormMoment();
			signatureObject = null;
			EquipmentData signature = dataManager.RunLoadout.Signature;
			List<EquipmentData> equipments = dataManager.RunLoadout.Equipments();
			foreach (EquipmentData equipment in equipments)
			{
				if (equipment == null)
					continue;

				GameObject spawned = ApplyEquipment(equipment);
				if (equipment == signature)
					signatureObject = spawned;
			}
		}

		// 형태 카드를 받았을 때. 전용 무기 동작, 몸 색, 숙련 확정을 한 번에
		public void ApplyDollForm(string formKey)
		{
			DollFormData form = GetDoll(dataManager.CurDollID).FindForm(formKey);
			if (form.SignatureObject != null)
			{
				if (signatureObject != null)
					signatureObject.SetActive(false);
				signatureObject = SpawnEquipmentObject(form.SignatureObject, dataManager.RunLoadout.Signature);
			}
			playerProvider.CurrentObject.ApplyFormTint(form.BodyTint);
			if (form.ConfirmMasteryTrack != DollMastery.NO_TRACK)
				DollMasteryRun.TryConfirm(form.ConfirmMasteryTrack);
			PlayFormTransform(form);
			Debug.Log($"[DollForm] {form.Key} ({form.DisplayName})");
		}

		// 변신 연출 중. 카드 창은 이 동안 열리지 않음
		public bool IsFormMomentPlaying => formMoment.IsPlaying;

		private DollFormMoment formMoment = new();

		private void PlayFormTransform(DollFormData form)
		{
			if (form.TransformFx != null)
				StartCoroutine(formMoment.Play(form, playerProvider.CurrentObject.transform));
		}

		// 인형 고유 패시브. 판마다 새로 걸고 지난 판 것은 걷음
		private void ApplyDollPassive()
		{
			if (dollPassive != null)
				dollPassive.Release();
			dollPassive = DollPassiveRunner.Begin(playerProvider.CurrentObject, GetDoll(dataManager.CurDollID).Passive, GameEventManager.Instance);
		}

		private MendRunner mendRunner;
		private LevelGrowthRunner levelGrowthRunner;

		// 수선을 주는 장비가 판에 있으면 판마다 새로 걸고 지난 판 것은 걷음. 판 중 얻은 장비는 EquipDuringRun 에서
		private void ApplyMend(EquipmentData equipment)
		{
			if (equipment.Mend == null || mendRunner != null)
				return;
			mendRunner = MendRunner.Begin(playerProvider.CurrentObject, equipment.Mend, GameEventManager.Instance, this);
		}

		// 레벨 기준 성장 카드를 가진 장비 (지금은 전용 무기만). 판마다 새로 걸고 지난 판 것은 걷음
		private void ApplyLevelGrowth(EquipmentData equipment)
		{
			if (equipment.LevelGrowth == null || levelGrowthRunner != null)
				return;
			levelGrowthRunner = LevelGrowthRunner.Begin(playerProvider.CurrentObject, equipment.LevelGrowth, GameEventManager.Instance);
		}

		// 수선 후보는 판 장비 순서 그대로 (0 번이 전용 무기). 빈 칸은 null
		IReadOnlyList<EquipmentData> IMendTarget.MendCandidates() => dataManager.RunLoadout.Equipments();

		int IMendTarget.PickCount(EquipmentData equipment) => RunLoadout.PickCount(skillTrees, equipment, soManager.SelectedCardBuffer.Data);

		public void EquipDuringRun(EquipmentData equipment)
		{
			ApplyEquipment(equipment);
			playerProvider.Current.UpdatePickupRange();
		}

		// 장비 효과를 걸고 동작 오브젝트를 띄움. 오브젝트가 없는 장비는 null
		private GameObject ApplyEquipment(EquipmentData equipment)
		{
			effectRunner.ApplyEffects(equipment.Effects);
			ApplyMend(equipment);
			ApplyLevelGrowth(equipment);
			return equipment.Object != null ? SpawnEquipmentObject(equipment.Object, equipment) : null;
		}

		private GameObject SpawnEquipmentObject(GameObject prefab, EquipmentData equipment)
		{
			GameObject spawned = objectPoolManager.Spawn(prefab);

			if (spawned.TryGetComponent(out SkillObject skillObject))
				skillObject.InitContext(new SkillContext(playerObject, playerProvider, objectPoolManager, equipment));

			spawned.SetActive(true);
			return spawned;
		}

		// θ — SceneLifetimeScope 에서 씬 의존 조건을 Root 스코프로 바인딩 (TASK-WM-078, 2026-05-13).
		public void BindSceneConditions(GameModeManager gameModeManager, UIManager uiManager, CameraManager cameraManager)
			=> Conditions.BindSceneDependencies(gameModeManager, uiManager, cameraManager);

		public void ApplyUpgradeEffects()
		{
			List<UpgradeData> upgrades = soManager.DataSOs[typeof(UpgradeData)].Values.Cast<UpgradeData>().ToList();
			foreach (UpgradeData upgrade in upgrades)
			{
				if (upgrade.CurLevel <= 0)
					continue;

				// 대응 스탯이 없는 강화 (Luck). UpgradeData.Luck 로 직접 읽음
				if (upgrade.UnitStatType == UnitStatType.NONE)
					continue;

				// TASK-WM-107 Slice 3-3 — static Effect 우회 폐기: DI runner 경유 dispatch.
				effectRunner.ApplyEffect(upgrade.ToEffectInfo());
			}

			playerProvider.Current.UpdatePickupRange();

			// 강화로 늘어난 최대 체력까지 충전
			playerObject.UnitStat[UnitStatType.HP_CUR] = playerObject.UnitStat[UnitStatType.HP_MAX];
		}
	}

	public class GameCondition : IGameConditionBridge
	{
		private readonly Func<UnitObject> getPlayerObject;
		private readonly Dictionary<GameConditionType, Func<bool>> gameConditionActions;

		public GameCondition(Func<UnitObject> getPlayerObject, InputManager inputManager, TimeManager timeManager)
		{
			this.getPlayerObject = getPlayerObject;

			gameConditionActions = new()
			{
				{ GameConditionType.IsPaused, () => timeManager.IsPaused }, // Setting, Dungeon Card 선택, Transition, ...
				{ GameConditionType.IsTyping, () => UIChat.IsChatting || DialogueStageBridge.IsHoldingInput || (DevWindowController.TryGetExistingInstance(out DevWindowController dwc) && dwc.IsCommandLineFocused) || UIToolkitFocus.IsAnyTextFieldFocused() },
				{ GameConditionType.IsMouseOnUI, () => inputManager.IsPointerOverUI() },
				{ GameConditionType.IsPlayerCasting, IsPlayerCasting },
				{ GameConditionType.IsDied, IsDied },
				// 씬 의존 조건 — SceneLifetimeScope.RegisterBuildCallback 에서 BindSceneDependencies 로 교체 (TASK-WM-078 θ).
				{ GameConditionType.IsBuilding, () => false },
				{ GameConditionType.IsInTransition, () => TransitionView.IsInTransition },
				{ GameConditionType.IsViewingUI, () => false },
				// 씬 의존. BindSceneDependencies 에서 uiManager 파생으로 교체 (IsViewingUI 와 대칭)
				{ GameConditionType.IsPointerUIOpen, () => false },
				{ GameConditionType.IsFreeCursorHeld, () => inputManager.IsFreeCursorHeld },
				{ GameConditionType.IsInDungeon, () => DungeonManagerBridge.IsDungeon },
				// 씬 의존 — BindSceneDependencies 에서 gameModeManager 파생으로 교체 (IsBuilding 대칭, TASK-WM-165 item9).
				{ GameConditionType.IsSpectating, () => false },
				// TASK-WM-193. 자유 위치 카메라 모드는 CameraManager 파생. 씬 의존이라 BindSceneDependencies 에서 교체 (IsBuilding 대칭)
				{ GameConditionType.IsFreeCameraMode, () => false },
				// 씬 의존 — BindSceneDependencies 에서 gameModeManager 파생으로 교체 (IsSpectating 대칭, TASK-WM-194).
				{ GameConditionType.IsTowerDefenseMode, () => false },
				{ GameConditionType.IsAugmentDefenseMode, () => false },
				{ GameConditionType.IsRoomGameMode, () => false },
			};
		}

		// θ — Root 스코프에서 static Instance 없이 Scene 의존 조건 수신 (TASK-WM-078, 2026-05-13).
		// 호출자: SceneLifetimeScope.RegisterBuildCallback (child scope 가 parent GameManager 리졸브 후 바인딩).
		public void BindSceneDependencies(GameModeManager gameModeManager, UIManager uiManager, CameraManager cameraManager)
		{
			gameConditionActions[GameConditionType.IsBuilding] = () => gameModeManager.IsBuildMode;
			// 카메라는 씬에 없기도 함 (ResolveIfPresent). 없으면 자유 카메라 모드도 없음
			gameConditionActions[GameConditionType.IsFreeCameraMode] = () => cameraManager != null && cameraManager.IsFreePositionMode;
			gameConditionActions[GameConditionType.IsViewingUI] = () => uiManager.IsAnyPanelFullscreenOpen;
			gameConditionActions[GameConditionType.IsPointerUIOpen] = () => uiManager.IsPointerUIOpen;
			// TASK-WM-165 item9 — 관전 = 투기장 모드 파생 (IsBuilding↔IsBuildMode 동형). 명령형 setter 0.
			gameConditionActions[GameConditionType.IsSpectating] = () => gameModeManager.IsArenaMode;
			// TASK-WM-194 — TD 모드 파생 (IsSpectating 동형). 명령형 setter 0.
			gameConditionActions[GameConditionType.IsTowerDefenseMode] = () => gameModeManager.IsTowerDefenseMode;
			gameConditionActions[GameConditionType.IsAugmentDefenseMode] = () => gameModeManager.IsAugmentDefenseMode;
			gameConditionActions[GameConditionType.IsRoomGameMode] = () => gameModeManager.IsRoomGameMode;
		}

		private bool IsPlayerCasting()
		{
			UnitObject playerObject = getPlayerObject();
			return playerObject != null && playerObject.UnitStat[UnitStatType.CASTING_SKILL] > 0;
		}

		private bool IsDied()
		{
			UnitObject playerObject = getPlayerObject();
			return playerObject != null && playerObject.UnitStat[UnitStatType.HP_CUR] <= 0;
		}

		public bool this[GameConditionType conditionType]
		{
			get
			{
				return gameConditionActions[conditionType].Invoke();
			}
		}

		public bool IsGameConditionAny(params GameConditionType[] conditions)
		{
			if (conditions.Any(c => IsGameCondition(c) == true))
				return true;

			return false;
		}

		public bool IsGameCondition(GameConditionType gameCondition)
		{
			if (gameConditionActions.ContainsKey(gameCondition) && gameConditionActions[gameCondition].Invoke())
				return true;

			return false;
		}
	}
}
