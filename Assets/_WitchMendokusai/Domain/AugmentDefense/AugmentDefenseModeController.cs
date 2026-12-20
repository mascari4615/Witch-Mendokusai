using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 증강 타워 디펜스 모드의 들고남과 매 프레임 순서. 규칙은 Run, 손은 Session, 그림은 Stage, 화면은 Hud.
	/// 여기는 그 넷을 잇고 입력을 손으로 옮기는 일만
	/// </summary>
	public sealed class AugmentDefenseModeController : MonoBehaviour
	{
		public static AugmentDefenseModeController Instance { get; private set; }

		public static bool TryGetExistingInstance(out AugmentDefenseModeController controller)
		{
			controller = Instance;
			return controller != null;
		}

		[SerializeField] private AugmentDefenseSettings settings;
		[SerializeField] private Transform stageRoot;

		private readonly ModeControllerEdgeTrigger modeEdge = new();
		private GameModeManager gameModeManager;
		private InputManager inputManager;
		private InputStrategySelector inputStrategySelector;
		private UIRoot uiRoot;
		private BaseGameUIVeil baseGameUI;

		private AugmentDefenseContent content;
		private AugmentDefenseStage stage;
		private AugmentDefenseView view;
		private AugmentDefenseHud hud;
		private AugmentDefensePortraits portraits;
		private AugmentDefenseHudContext hudContext;

		/// <summary>지금 판. 모드 밖이면 null</summary>
		public AugmentDefenseSession Session { get; private set; }

		[Inject]
		public void Construct(GameModeManager gameModeManager, InputManager inputManager, InputStrategySelector inputStrategySelector, UIRoot uiRoot)
		{
			this.gameModeManager = gameModeManager;
			this.inputManager = inputManager;
			this.inputStrategySelector = inputStrategySelector;
			this.uiRoot = uiRoot;
			baseGameUI = new BaseGameUIVeil(uiRoot);
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		private void Start()
		{
			gameModeManager.OnModeChanged += ApplyMode;
			ApplyMode(gameModeManager.CurrentMode);
		}

		private void OnDestroy()
		{
			if (gameModeManager != null)
				gameModeManager.OnModeChanged -= ApplyMode;
			if (Instance == this)
				Instance = null;
		}

		private void ApplyMode(GameMode mode)
		{
			if (modeEdge.Crossed(mode == GameMode.AugmentDefense) == false)
				return;
			if (modeEdge.IsActive)
				Enter();
			else
				Leave();
		}

		private void Enter()
		{
			content ??= AugmentDefenseContentLoader.LoadContent(settings.Content);
			portraits = AugmentDefensePortraits.Create(transform, settings);
			BeginRun();
			stage = new AugmentDefenseStage(stageRoot, settings, Session.Run.Field);
			view = new AugmentDefenseView(settings, Session.Run.Field, stageRoot.position);
			baseGameUI.Hide();
			inputManager.SetInputStrategy(new InputStrategyAugmentDefense(this, inputManager));
		}

		private void Leave()
		{
			inputStrategySelector.RestoreWorldStrategy();
			EndRun();
			view.Release();
			stage.Dispose();
			Destroy(portraits.gameObject);
			baseGameUI.Restore();
		}

		private void BeginRun()
		{
			Session = new AugmentDefenseSession(content, Random.Range(1, int.MaxValue), settings.MaxSpeed);
			Session.Noticed += OnNoticed;
			hudContext = new AugmentDefenseHudContext
			{
				Settings = settings,
				Session = Session,
				Portraits = portraits,
				IsTouch = () => inputManager.IsTouchMode,
				Restart = Restart,
				Exit = () => gameModeManager.SetMode(GameMode.Default),
				OpenMenu = () => hud.Dialogs.OpenMenu(),
				Zoom = notches => view.Zoom(notches),
				Fit = () => view.Fit(),
			};
			if (DataManager.TryGetExistingInstance(out DataManager dataManager))
				hudContext.BestWave = dataManager.FeatureSave<AugmentDefenseSaveSlice>().BestWave;
			hud = new AugmentDefenseHud(uiRoot, hudContext);
		}

		private void EndRun()
		{
			Session.Noticed -= OnNoticed;
			hud.Dispose();
			hud = null;
			Session = null;
		}

		private void Restart()
		{
			EndRun();
			// 유닛 번호가 판마다 처음부터라, 안 비우면 새 유닛이 지난 판의 그림을 물려받음
			stage.Actors.Clear();
			BeginRun();
			view.Fit();
		}

		private void OnNoticed(AugmentDefenseNotice notice)
		{
			if (notice != AugmentDefenseNotice.RoundCleared && notice != AugmentDefenseNotice.Won && notice != AugmentDefenseNotice.Lost)
				return;
			if (DataManager.TryGetExistingInstance(out DataManager dataManager) == false)
				return;
			AugmentDefenseSaveSlice record = dataManager.FeatureSave<AugmentDefenseSaveSlice>();
			bool isLost = notice == AugmentDefenseNotice.Lost;
			record.Record(isLost ? Session.Run.Wave - 1 : Session.Run.Wave, notice == AugmentDefenseNotice.Won);
			hudContext.BestWave = record.BestWave;
			dataManager.SaveManager.SaveData();
		}

		private void Update()
		{
			if (modeEdge.IsActive == false)
				return;
			if (hud.Dialogs.IsOpen == false)
				ReadPointer();
			Session.Advance(Time.unscaledDeltaTime);
			view.Tick(Session.IsPlacing, Time.unscaledDeltaTime);
		}

		// 카메라가 자리를 잡은 뒤에 그려야 세운 그림과 이름표가 한 프레임 밀리지 않음
		private void LateUpdate()
		{
			if (modeEdge.IsActive == false)
				return;
			Camera viewCamera = ViewCameraResolver.Current;
			float elapsed = Session.IsPaused ? 0f : Time.unscaledDeltaTime * Session.Speed;
			stage.Draw(Session, viewCamera, elapsed);
			hud.Refresh(stage.Actors, viewCamera);
		}

		private void ReadPointer()
		{
			if (inputManager.IsTouchMode)
			{
				if (inputManager.PointerTappedThisFrame == false || inputManager.IsPointerOverUI())
					return;
				// 손가락은 톡 한 번으로 자리만 정하고, 놓기는 확정 버튼
				if (Session.IsHolding)
					PointAt(inputManager.PointerTapPosition);
				else
					Touch(inputManager.PointerTapPosition);
				return;
			}
			if (Session.IsHolding && inputManager.IsPointerOverUI() == false)
				PointAt(inputManager.MouseScreenPosition);
		}

		private void PointAt(Vector2 screen)
		{
			if (stage.TryPoint(Session.Run.Field, ViewCameraResolver.Current, screen, out AugmentDefensePoint point))
				Session.PointAt(point.X, point.Y);
		}

		private void Touch(Vector2 screen)
		{
			Camera viewCamera = ViewCameraResolver.Current;
			if (stage.TryPoint(Session.Run.Field, viewCamera, screen, out AugmentDefensePoint point) == false)
				return;
			AugmentDefenseCell cell = Session.Run.Field.CellAt(point.X, point.Y);
			AugmentDefenseUnit unit = stage.UnitUnder(Session.Run, viewCamera, screen) ?? Session.Run.Board.UnitAt(cell);
			Session.Touch(unit, Session.Run.Board.TerrainAt(cell));
		}

		public void ClickField()
		{
			if (hud.Dialogs.IsOpen)
				return;
			if (Session.IsHolding == false)
			{
				Touch(inputManager.MouseScreenPosition);
				return;
			}
			PointAt(inputManager.MouseScreenPosition);
			Session.TryDrop();
		}

		public void StepBack()
		{
			if (hud.Dialogs.IsOpen == false)
				Session.TryStepBack();
		}

		public void CancelOrMenu()
		{
			if (hud.Dialogs.IsMenuOpen)
				hud.Dialogs.CloseMenu();
			else if (hud.Dialogs.IsOpen || Session.TryStepBack() == false)
				hud.Dialogs.OpenMenu();
		}

		public void Rotate() => Session.Rotate();
		public void StartOrPause() => hud.StartOrPause();

		public void CycleSpeed()
		{
			if (hud.Dialogs.IsOpen == false)
				Session.CycleSpeed();
		}

		public void ToggleEditing()
		{
			if (hud.Dialogs.IsOpen == false)
				Session.ToggleEditing();
		}

		public void Buy(int index)
		{
			if (hud.Dialogs.IsOpen == false)
				Session.TryBuy(index);
		}
	}
}
