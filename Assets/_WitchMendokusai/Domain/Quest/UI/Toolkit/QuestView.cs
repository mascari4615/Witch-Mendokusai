using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 퀘스트 화면. 왼쪽 분류와 목록, 오른쪽 상세.
	/// 위아래로 고르고, 좌우로 분류를 바꾸고, 확인 키로 작업 시작이나 보상 받기.
	/// 던전에서는 화면이 전투를 다 가리므로 여는 동안 멈춤. 마을에서는 작업이 흘러야 해서 멈추지 않음
	/// </summary>
	public class QuestView : MonoBehaviour
	{
		private const string WINDOW_ID = "Quest";
		private const long REFRESH_INTERVAL_MS = 100;

		private MenuWindow window;
		private QuestGrid questGrid;
		private QuestMenuDetail questDetail;
		// UIRoot 오브젝트를 정지 열쇠로 쓰면 다른 화면의 정지를 풀어 버림
		private GameObject pauseKey;
		private bool isPausing;

		private UIRoot uiRoot;
		private QuestManager questManager;
		private InputManager inputManager;
		private TimeManager timeManager;

		[Inject]
		public void Construct(UIRoot uiRoot, QuestManager questManager, InputManager inputManager, TimeManager timeManager)
		{
			this.uiRoot = uiRoot;
			this.questManager = questManager;
			this.inputManager = inputManager;
			this.timeManager = timeManager;
		}

		private void Start()
		{
			pauseKey = new GameObject("QuestPauseKey");
			pauseKey.transform.SetParent(transform, false);

			window = new MenuWindow(uiRoot, WINDOW_ID);
			VisualElement header = MenuWindow.Part(window.Stage, "wm-menu-title");
			header.AddToClassList("wm-quest-title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "퀘스트";

			questDetail = new QuestMenuDetail(questManager);
			questGrid = new QuestGrid(questManager);
			questGrid.OnQuestSelected += questDetail.Bind;
			questGrid.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
			window.Stage.Add(questGrid);
			window.Stage.Add(questDetail);
			window.AddCloseButton();

			window.InitialFocus = () => questGrid.SelectedEntry;
			window.NavigationStep = StepFilter;
			window.OnOpened += OnOpened;
			window.OnClosed += Resume;
			window.schedule.Execute(RefreshValues).Every(REFRESH_INTERVAL_MS);

			inputManager.RegisterInputEvent(InputEventType.QuestToggle, InputEventResponseType.Performed, OnToggle);
		}

		private void OnDestroy()
		{
			questGrid?.Unbind();
			Resume();

			if (inputManager != null)
				inputManager.UnregisterInputEvent(InputEventType.QuestToggle, InputEventResponseType.Performed, OnToggle);
		}

		private void OnToggle()
		{
			// 레벨업 카드처럼 다른 화면이 게임을 멈춘 동안에는 그 위에 열지 않음
			if (window.IsOpen == false && timeManager.IsPaused)
				return;
			window.Toggle();
		}

		private void OnOpened()
		{
			questDetail.Bind(questGrid.SelectedEntry?.Quest);
			RefreshValues();
			if (isPausing || DungeonManagerBridge.IsDungeon == false)
				return;
			isPausing = true;
			timeManager.Pause(pauseKey);
		}

		private void Resume()
		{
			if (isPausing == false)
				return;
			isPausing = false;
			if (TimeManager.TryGetExistingInstance(out TimeManager existingTimeManager))
				existingTimeManager.Resume(pauseKey);
		}

		private void RefreshValues()
		{
			if (window.IsOpen == false)
				return;
			questGrid.RefreshValues();
			questDetail.RefreshValues();
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			if (evt.target is QuestEntry == false)
				return;
			questDetail.Act();
			// 보상을 받으면 그 줄이 사라짐
			questGrid.SelectedEntry?.Focus();
			evt.StopPropagation();
		}

		// 목록에서 좌우는 분류. 끝 분류에서는 null 이라 화면 자리로 넘어가 분류 줄, 버튼, 닫기에 닿음
		private VisualElement StepFilter(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (current is QuestEntry == false)
				return null;
			return direction switch
			{
				NavigationMoveEvent.Direction.Left => questGrid.StepFilter(-1),
				NavigationMoveEvent.Direction.Right => questGrid.StepFilter(1),
				_ => null,
			};
		}
	}
}
