using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 방 놀이 모드의 들고남. 놀이가 무엇이든 본편 화면 가리기, 손, 무대, 저장 자리는 같아서 여기 한 곳에 두고
	/// 놀이마다 다른 것은 IRoomGame 이 맡음
	/// </summary>
	public sealed class RoomGameModeController : MonoBehaviour
	{
		// 이보다 긴 프레임은 잘라, 창을 끌다 놓아도 연출이 건너뛰지 않음
		private const float LONGEST_FRAME = 0.05f;

		public static RoomGameModeController Instance { get; private set; }

		[SerializeField] private RoomGameSettings settings;
		[SerializeField] private Transform stageRoot;

		private GameModeManager gameModeManager;
		private InputManager inputManager;
		private InputStrategySelector inputStrategySelector;
		private UIRoot uiRoot;
		private BaseGameUIVeil baseGameUI;
		private GameMode openMode = GameMode.Default;
		private RoomGameContext context;

		/// <summary>지금 열린 놀이. 모드 밖이면 null</summary>
		public IRoomGame Game { get; private set; }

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
			GameMode wanted = mode == GameMode.RentDay || mode == GameMode.NoWork ? mode : GameMode.Default;
			if (wanted == openMode)
				return;
			if (Game != null)
				Leave();
			openMode = wanted;
			if (wanted != GameMode.Default)
				Enter();
		}

		private void Enter()
		{
			context = new RoomGameContext
			{
				Settings = settings,
				UiRoot = uiRoot,
				Stage = stageRoot,
				Models = new RoomModelLibrary(settings.Models, settings.Solid, settings.Glass),
				Icons = new RoomIcons(settings.IconSheet, settings.IconIndex),
				Shapes = new RoomShapes(),
				Exit = () => gameModeManager.SetMode(GameMode.Default),
				Load = Load,
				Store = Store,
				Flush = Flush,
			};
			baseGameUI.Hide();
			if (openMode == GameMode.RentDay)
				Game = new RentDayGame(context);
			else
				Game = new NoWorkGame(context);
			inputManager.SetInputStrategy(new InputStrategyRoomGame(Game));
		}

		private void Leave()
		{
			inputStrategySelector.RestoreWorldStrategy();
			Game.Dispose();
			Game = null;
			Flush();
			foreach (Transform child in stageRoot)
				Destroy(child.gameObject);
			context.Models.Dispose();
			context.Icons.Dispose();
			context.Shapes.Dispose();
			context = null;
			baseGameUI.Restore();
		}

		private void Update()
		{
			if (Game != null)
				Game.Tick(Mathf.Min(Time.unscaledDeltaTime, LONGEST_FRAME));
		}

		// 카메라가 자리를 잡은 뒤에 맞춰야 글이 한 프레임 밀리지 않음
		private void LateUpdate()
		{
			if (Game != null)
				Game.LateTick(Mathf.Min(Time.unscaledDeltaTime, LONGEST_FRAME), ViewCameraResolver.Current);
		}

		private static string Load(string name) =>
			DataManager.TryGetExistingInstance(out DataManager dataManager) ? dataManager.FeatureSave<RoomGameSaveSlice>().Load(name) : string.Empty;

		private static void Store(string name, string record)
		{
			if (DataManager.TryGetExistingInstance(out DataManager dataManager))
				dataManager.FeatureSave<RoomGameSaveSlice>().Store(name, record);
		}

		private static void Flush()
		{
			if (DataManager.TryGetExistingInstance(out DataManager dataManager))
				dataManager.SaveManager.SaveData();
		}
	}
}
