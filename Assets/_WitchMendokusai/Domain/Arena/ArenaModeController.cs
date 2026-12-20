using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 투기장 모드의 들어가기와 나가기. GameMode.Arena 가 되면 관전 입력으로 바꾸고 리그를 열고, 벗어나면 닫고 월드 입력으로 되돌림.
	/// 카메라는 여기서 안 다룸. CameraManager 가 GameMode 를 보고 투기장 vcam 을 올림.
	/// OnModeChanged 는 같은 모드로도 다시 올 수 있어 <see cref="ModeControllerEdgeTrigger"/> 로 전이 때만 움직임
	/// </summary>
	public class ArenaModeController : MonoBehaviour
	{
		public static ArenaModeController Instance { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => Instance = null;

		public static bool TryGetExistingInstance(out ArenaModeController controller)
		{
			controller = Instance;
			return controller != null;
		}

		/// <summary>리그 화면이 떠 있는지. 검증 하네스가 읽음</summary>
		public bool IsLeagueOpen => leagueDirector.IsOpen;

		[SerializeField] private LeagueDirector leagueDirector;

		private readonly ModeControllerEdgeTrigger modeEdge = new();
		private GameModeManager gameModeManager;
		private InputManager inputManager;
		// 관전 카메라는 씬에 있을 때만 (RegisterInHierarchyIfPresent). 전략을 만들 때 물어봄
		private IObjectResolver resolver;
		private InputStrategySelector inputStrategySelector;

		[Inject]
		public void Construct(GameModeManager gameModeManager, InputManager inputManager, UIRoot uiRoot, DataManager dataManager, ObjectPoolManager objectPoolManager, IObjectResolver resolver, InputStrategySelector inputStrategySelector)
		{
			this.gameModeManager = gameModeManager;
			this.inputManager = inputManager;
			this.resolver = resolver;
			this.inputStrategySelector = inputStrategySelector;
			// 리그는 이 프리팹의 부품이라 스코프가 직접 못 줌. 여기서 전달
			leagueDirector.Construct(uiRoot, dataManager, objectPoolManager);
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
			leagueDirector.LeaveRequested += LeaveArena;
			ApplyMode(gameModeManager.CurrentMode);
		}

		private void OnDestroy()
		{
			if (gameModeManager != null)
			{
				gameModeManager.OnModeChanged -= ApplyMode;
			}
			if (Instance == this)
			{
				Instance = null;
			}
		}

		private void LeaveArena() => gameModeManager.SetMode(GameMode.Default);

		private void ApplyMode(GameMode mode)
		{
			bool isArena = mode == GameMode.Arena;
			if (modeEdge.Crossed(isArena) == false)
			{
				return;
			}

			if (isArena)
			{
				resolver.TryResolve(out CameraManager cameraManager);
				inputManager.SetInputStrategy(new InputStrategyArena(cameraManager, leagueDirector.Back));
				leagueDirector.Open();
			}
			else
			{
				leagueDirector.Close();
				inputStrategySelector.RestoreWorldStrategy();
			}
		}
	}
}
