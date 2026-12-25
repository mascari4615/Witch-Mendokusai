using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 단축키 안내 화면. KeybindRegistry 의 묶음, 표시명, 현재 키를 묶음별 판으로 네 단에 나눔. 스크롤 없음.
	/// 새 InputEventType 항목을 추가하면 자동으로 나타남. 모양은 KeybindHelp.uss
	/// </summary>
	public class KeybindHelpView : MonoBehaviour
	{
		private const string WINDOW_ID = "KeybindHelp";
		// 첫 스테이지 진입 때 한 번 자동 열기, 이후 F1
		private const string SHOWN_PREF_KEY = "KeybindHelpShownOnce";
		private const int COLUMN_COUNT = 4;
		private const string USS_COMPACT = "wm-keys--compact";
		// 가장 긴 단이 이보다 길면 촘촘한 줄. 릴리스는 10, 개발 기능을 다 켜면 14
		private const int ROOMY_MAX_ROWS = 10;

		private MenuWindow window;
		private MenuDungeonPause dungeonPause;
		private VisualElement columnsRoot;
		// 첫 진입 때 저절로 열린 채인지. 사람이 F1 로 연 창은 저절로 안 닫음
		private bool isOpenedForFirstTime;
		private UIRoot uiRoot;
		private InputManager inputManager;
		private TimeManager timeManager;

		[Inject]
		public void Construct(InputManager inputManager, TimeManager timeManager)
		{
			this.inputManager = inputManager;
			this.timeManager = timeManager;
		}

		private void Start()
		{
			uiRoot = GetComponent<UIRoot>();
			window = new MenuWindow(uiRoot, WINDOW_ID);
			uiRoot.MarkPersistent(window);
			VisualElement header = MenuWindow.Part(window.Stage, "wm-menu-title");
			header.AddToClassList("wm-keys__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "단축키";
			columnsRoot = MenuWindow.Part(window.Stage, "wm-keys");
			window.AddCloseButton();

			dungeonPause = new MenuDungeonPause(window, timeManager, transform);
			// 던전 안팎과 개발 기능에 따라 보일 줄이 달라 열 때마다 새로 지음
			window.OnOpened += Rebuild;
			KeybindRegistry.OnChanged += OnKeysChanged;
			SceneManager.sceneUnloaded += OnSceneUnloaded;

			inputManager.RegisterInputEvent(InputEventType.KeybindHelpToggle, InputEventResponseType.Performed, OnToggle);

			if (PlayerPrefs.GetInt(SHOWN_PREF_KEY, 0) == 1)
				return;
			// 스테이지가 이 창보다 먼저 뜬 경우 (StageManager.Start 선행) 알림을 놓치므로 바로 확인
			if (StageManager.TryGetExistingInstance(out StageManager stageManager) && stageManager.CurStage != null)
				StartCoroutine(OpenFirstTime());
			else
				StageManager.OnStageChanged += OnFirstStage;
		}

		private void OnDestroy()
		{
			dungeonPause?.Dispose();
			KeybindRegistry.OnChanged -= OnKeysChanged;
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			inputManager.UnregisterInputEvent(InputEventType.KeybindHelpToggle, InputEventResponseType.Performed, OnToggle);
			StageManager.OnStageChanged -= OnFirstStage;
			StageManager.OnStageChanged -= OnStageLeft;
		}

		private void OnFirstStage(Stage stage, StageObject stageObject)
		{
			if (isActiveAndEnabled)
				StartCoroutine(OpenFirstTime());
		}

		// 한 프레임 뒤 판정: 씬 전환 중 사라질 이전 씬 UI 가 받으면 코루틴째 끊겨 기록이 안 남음
		private IEnumerator OpenFirstTime()
		{
			yield return null;
			// 화면을 다 덮으므로 장면 전환, 대화, 다른 전체 화면이 끝난 뒤에
			yield return new WaitWhile(IsScreenTaken);
			if (UIRoot.Instance != uiRoot || PlayerPrefs.GetInt(SHOWN_PREF_KEY, 0) == 1)
				yield break;
			// 키보드 단축키 창이라 손가락 조작에서는 안 띄움. 기록도 안 남겨 나중에 키보드로 하면 그때 한 번 (2026-11-17 폰)
			// 폰은 첫 터치 전엔 터치 모드로 안 잡혀서 기기 종류도 같이 봄
			if (inputManager.IsTouchMode || Application.isMobilePlatform)
				yield break;
			// 처음에 손가락으로 시작했다가 던전에서 키보드로 바꾼 경우. 판을 덮지 않게 다음 스테이지에서
			if (DungeonManagerBridge.IsDungeon)
				yield break;
			StageManager.OnStageChanged -= OnFirstStage;
			PlayerPrefs.SetInt(SHOWN_PREF_KEY, 1);
			PlayerPrefs.Save();
			// 사람이 먼저 F1 로 열어 둔 창은 그대로
			if (window.IsOpen)
				yield break;
			window.Open();
			isOpenedForFirstTime = true;
			StageManager.OnStageChanged += OnStageLeft;
		}

		// 사람이 연 단축키 안내는 막는 화면이 아님. 기록을 남기러 지나가야 함
		private bool IsScreenTaken()
			=> window.IsOpen == false
				&& (GameConditionBridge.Get(GameConditionType.IsInTransition)
					|| GameConditionBridge.Get(GameConditionType.IsTyping)
					|| GameConditionBridge.Get(GameConditionType.IsPaused)
					|| GameConditionBridge.Get(GameConditionType.IsViewingUI));

		// 저절로 연 안내는 처음 스테이지를 떠나면 닫음. 판 안까지 남아 카드 고르기와 결과창을 덮던 것
		private void OnStageLeft(Stage stage, StageObject stageObject) => CloseIfAutoOpened();

		// 스테이지 전환이나 로비 복귀 시 첫 자동 오픈 안내 닫기
		internal void CloseIfAutoOpened()
		{
			StageManager.OnStageChanged -= OnStageLeft;
			if (isOpenedForFirstTime && window != null && window.IsOpen)
				window.Close();
			isOpenedForFirstTime = false;
		}

		// 화면을 다 덮은 채 다음 씬으로 넘어가지 않게. 사람이 연 창도 닫음
		private void OnSceneUnloaded(Scene scene)
		{
			if (window.IsOpen)
				window.Close();
		}

		// 설정창의 안내 버튼. 이미 열려 있으면 그대로
		public void Open()
		{
			isOpenedForFirstTime = false;
			window.Open();
		}

		private void OnToggle()
		{
			isOpenedForFirstTime = false;
			// 전체 메뉴의 정지가 남아 있으면 안 열림. 메뉴도 같은 키로 닫히지만 이 처리가 먼저 불림
			if (uiRoot.FullMenuView.IsOpen)
				uiRoot.FullMenuView.Close();
			dungeonPause.ToggleWindow();
		}

		private void OnKeysChanged()
		{
			if (window.IsOpen)
				Rebuild();
		}

		private void Rebuild()
		{
			columnsRoot.Clear();
			List<KeybindGroupTile> tiles = new();
			foreach (IGrouping<string, KeybindEntry> group in KeybindRegistry.EnumerateGroupedByCategory())
			{
				List<KeybindEntry> entries = group.Where(IsShown).ToList();
				// 릴리스에서 전부 숨은 묶음 (핫바) 은 제목도 빼기
				if (entries.Count > 0 || group.Key == KeybindRegistry.MOVE_CATEGORY)
					tiles.Add(new KeybindGroupTile(group.Key, entries));
			}

			List<List<int>> columns = KeybindColumns.Split(tiles.Select(tile => tile.HeightInRows).ToList(), COLUMN_COUNT);
			foreach (List<int> members in columns)
			{
				VisualElement column = MenuWindow.Part(columnsRoot, "wm-keys__column");
				foreach (int index in members)
					column.Add(tiles[index]);
			}
			columnsRoot.EnableInClassList(USS_COMPACT, columns.Max(members => members.Sum(index => tiles[index].HeightInRows)) > ROOMY_MAX_ROWS);
		}

		// 릴리스에서 안 받는 키, 던전 안의 달리기, 던전 밖의 큰 지도는 쓸 수 없어 숨김
		private static bool IsShown(KeybindEntry entry)
			=> KeybindRegistry.IsEnabledInThisBuild(entry.EventType)
				&& entry.EventType switch
				{
					InputEventType.Sprint => DungeonManagerBridge.IsDungeon == false,
					InputEventType.MinimapLargeView => DungeonManagerBridge.IsDungeon,
					_ => true,
				};
	}
}
