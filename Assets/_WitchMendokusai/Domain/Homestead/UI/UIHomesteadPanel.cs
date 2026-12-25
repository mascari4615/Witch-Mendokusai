using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	/// <summary>
	/// 생활 화면 하나. 틀과 조작은 같고 내용 (IHomesteadPage) 만 갈림. 왼쪽 분류, 가운데 목록, 오른쪽 상세와 할 일.
	/// 확인 키는 할 일이 하나면 바로, 여럿이면 할 일로 옮겨 감. Tab 은 다음 분류
	/// </summary>
	public class UIHomesteadPanel : MenuWindowPanel
	{
		private const string USS_CLASS = "wm-hsm";
		private const string USS_SINGLE = "wm-hsm--single";

		[SerializeField] private int popVisibleMilliseconds = 1400;

		[Inject] internal InputManager inputManager;

		private IHomesteadPage page;
		private Label countLabel;
		private VisualElement wallet;
		private Label walletLabel;
		private HomesteadTabBar tabBar;
		private HomesteadListView list;
		private HomesteadDetailView detailView;
		private VisualElement emptyView;
		private Label emptyLabel;
		private Button emptyButton;
		private Button closeButton;

		private List<HomesteadEntry> entries = new();
		private HomesteadDetail detail;
		private int tab;
		private int selected;
		private bool isRefreshQueued;
		private string shownStamp = string.Empty;

		public override string Name => page.Title;
		public override Sprite PanelIcon => page.Icon;
		protected override string WindowId => "Homestead" + page.Title;

		private HomesteadSim Sim => HomesteadManager.Instance.Sim;
		private bool HasTabs => page.Tabs.Count > 1;

		private bool HasEmptyButton => entries.Count == 0 && page.EmptyTab(tab) >= 0;

		/// <summary>목록 쪽으로 돌아올 자리. 목록이 비면 채우러 가는 버튼, 없으면 분류, 분류도 없으면 닫기</summary>
		private VisualElement ListTarget => entries.Count > 0 ? list.ItemAt(selected) : HasEmptyButton ? emptyButton : HasTabs ? tabBar.ActiveButton : closeButton;

		/// <summary>패널 묶음이 Init 을 부르기 전에</summary>
		public void SetPage(IHomesteadPage newPage) => page = newPage;

		// 처음 열 탭. 문을 연 자리가 정함
		public void StartAt(int startTab)
		{
			tab = Mathf.Clamp(startTab, 0, page.Tabs.Count - 1);
			selected = 0;
		}

		protected override void Build()
		{
			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList("wm-hsm-title");
			MenuWindow.Text(header, "wm-menu-title__name").text = page.Title;
			countLabel = MenuWindow.Text(header, "wm-menu-title__count");

			wallet = MenuWindow.Part(Window.Stage, "wm-hsm-wallet");
			MenuWindow.Part(wallet, "wm-menu-coin");
			walletLabel = MenuWindow.Text(wallet, "wm-hsm-wallet__value");
			wallet.style.display = page.HasWallet ? DisplayStyle.Flex : DisplayStyle.None;

			Window.AddToClassList(USS_CLASS);
			Window.EnableInClassList(USS_SINGLE, HasTabs == false);
			if (HasTabs)
			{
				tabBar = new HomesteadTabBar(page, SetTab);
				Window.Stage.Add(tabBar);
			}
			list = new HomesteadListView();
			list.Selected += Select;
			list.Submitted += OnListSubmitted;
			Window.Stage.Add(list);
			detailView = new HomesteadDetailView();
			detailView.ActionClicked += RunAction;
			Window.Stage.Add(detailView);
			BuildEmpty();
			closeButton = Window.AddCloseButton();

			Window.InitialFocus = () => ListTarget;
			Window.NavigationStep = Step;
			Window.CancelHandler = StepBack;
			Window.OnOpened += Listen;
			Window.OnClosed += StopListening;
		}

		// 목록도 상세도 없을 때 가운데 한마디와, 같은 창에서 채울 수 있으면 그 탭으로 가는 버튼
		private void BuildEmpty()
		{
			emptyView = MenuWindow.Part(Window.Stage, "wm-hsm-empty");
			emptyLabel = MenuWindow.Text(emptyView, "wm-hsm-empty__text");
			emptyButton = new Button(OpenEmptyTab);
			emptyButton.AddToClassList(MenuWindow.TILE_CLASS);
			emptyButton.AddToClassList("wm-menu-action");
			emptyButton.AddToClassList("wm-hsm-empty__action");
			emptyButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(emptyButton, "wm-menu-action__label");
			emptyView.Add(emptyButton);
		}

		private void OpenEmptyTab()
		{
			SetTab(page.EmptyTab(tab));
			FocusOn(ListTarget);
		}

		private void Listen()
		{
			inputManager.RegisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);
			Sim.Changed += OnSimChanged;
		}

		private void StopListening()
		{
			detailView.HidePop();
			inputManager.UnregisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);
			if (HomesteadManager.TryGetExistingInstance(out HomesteadManager manager) && manager.Sim != null)
				manager.Sim.Changed -= OnSimChanged;
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			if (Window != null && inputManager != null)
				StopListening();
		}

		// ---- 그리기

		// 분이 흐를 때마다 규칙이 알림. 열린 화면은 다음 프레임에 한 번만 다시 그림
		private void OnSimChanged()
		{
			if (isRefreshQueued)
				return;
			isRefreshQueued = true;
			Window.schedule.Execute(() =>
			{
				isRefreshQueued = false;
				if (Window.IsOpen)
					RefreshInPlace();
			});
		}

		public override void UpdateUI()
		{
			entries = page.Entries(tab);
			selected = Mathf.Clamp(selected, 0, Mathf.Max(0, entries.Count - 1));
			shownStamp = Stamp();
			ShowAll();
			list.ScrollToTop();
		}

		// 고른 것과 포커스를 그대로 두고 내용만
		private void RefreshInPlace()
		{
			string selectedId = selected < entries.Count ? entries[selected].Id : string.Empty;
			entries = page.Entries(tab);
			int found = entries.FindIndex(entry => entry.Id == selectedId);
			selected = Mathf.Clamp(found >= 0 ? found : selected, 0, Mathf.Max(0, entries.Count - 1));
			// 시간만 흐르고 보이는 것이 같으면 그대로 둠
			string stamp = Stamp();
			if (stamp == shownStamp)
				return;
			shownStamp = stamp;

			VisualElement focused = Focused;
			int focusedAction = detailView.IndexOfAction(focused);
			bool wasInList = list.IndexOfItem(focused) >= 0 || focused == emptyButton;
			ShowAll();
			if (focusedAction >= 0)
				FocusOn(detail != null && detail.Actions.Count > 0 ? detailView.Buttons[Mathf.Min(focusedAction, detail.Actions.Count - 1)] : ListTarget);
			else if (wasInList)
				FocusOn(ListTarget);
		}

		private void ShowAll()
		{
			countLabel.text = page.Status;
			walletLabel.text = Sim.Purse.Nyang.ToString("N0");
			tabBar?.SetCurrent(tab);
			list.Show(entries, page.IsGrid(tab));
			ShowEmpty();
			ShowDetail();
		}

		private void ShowEmpty()
		{
			emptyView.style.display = entries.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
			emptyLabel.text = page.EmptyText(tab);
			emptyButton.style.display = HasEmptyButton ? DisplayStyle.Flex : DisplayStyle.None;
			if (HasEmptyButton)
				emptyButton.Q<Label>().text = page.Tabs[page.EmptyTab(tab)];
		}

		private void ShowDetail()
		{
			list.Select(selected);
			detail = entries.Count > 0 ? entries[selected].Detail() : null;
			detailView.Show(detail, detail != null && entries[selected].IsUnknown, Sim.Catalog);
		}

		private string Stamp()
		{
			StringBuilder text = new();
			text.Append(tab).Append('|').Append(selected).Append('|').Append(page.Status).Append('|').Append(Sim.Purse.Nyang);
			foreach (HomesteadEntry entry in entries)
				text.Append('|').Append(entry.Id).Append(',').Append(entry.Name).Append(',').Append(entry.State).Append(',').Append(entry.IsDim).Append(entry.IsMarked).Append(entry.IsUnknown);
			if (entries.Count == 0)
				return text.ToString();
			HomesteadDetail shown = entries[selected].Detail();
			text.Append('#').Append(shown.Title).Append(shown.Note).Append(shown.Bar).Append(shown.BarText);
			foreach (string line in shown.Lines)
				text.Append('|').Append(line);
			foreach (HomesteadCostLine cost in shown.Costs)
				text.Append('|').Append(cost.Name).Append(cost.Have).Append('/').Append(cost.Need);
			foreach (HomesteadAction action in shown.Actions)
				text.Append('|').Append(action.Label).Append(action.Nyang).Append(action.Can.Failure).Append(action.BlockedText);
			return text.ToString();
		}

		// ---- 고르기와 하기

		private void Select(int index)
		{
			if (index == selected)
				return;
			selected = index;
			detailView.HidePop();
			ShowDetail();
			shownStamp = Stamp();
		}

		// 할 일이 하나면 목록에서 바로, 여럿이면 먼저 할 일로
		private void OnListSubmitted()
		{
			if (detail == null || detail.Actions.Count == 0)
				return;
			if (detail.Actions.Count == 1)
				RunAction(0);
			else
				WMFocusNavigation.MoveFocus(detailView.Buttons[0]);
		}

		private void RunAction(int index)
		{
			HomesteadAction action = detail.Actions[index];
			HomesteadResult result = action.Can.Ok ? action.Run() : action.Can;
			if (result.Ok == false)
			{
				UiSfx.Play(UiSfxEvent.PurchaseFail);
				bool hasBlockedText = action.Can.Ok == false && action.BlockedText.Length > 0;
				detailView.Pop(hasBlockedText ? action.BlockedText : HomesteadText.Reason(result, Sim.Catalog), popVisibleMilliseconds);
				return;
			}
			UiSfx.Play(action.Sound);
			// 심기, 솥 지도처럼 할 일이 창을 닫은 뒤일 수 있음
			if (Window.IsOpen)
				RefreshInPlace();
		}

		private void OnTabInput()
		{
			if (HasTabs == false)
				return;
			int count = page.Tabs.Count;
			SetTab((tab + (inputManager.IsShiftHeld ? count - 1 : 1)) % count);
			FocusOn(ListTarget);
		}

		private void SetTab(int newTab)
		{
			if (newTab == tab)
				return;
			tab = newTab;
			selected = 0;
			detailView.HidePop();
			UiSfx.Play(UiSfxEvent.Tab);
			UpdateUI();
		}

		// ---- 방향 키와 취소 키. 포커스가 곧 고르기라 화면 자리로 찾으면 엉뚱한 칸이 골라짐

		private VisualElement Focused => Window.focusController?.focusedElement as VisualElement;

		private void FocusOn(VisualElement target)
		{
			if (target == Focused)
				return;
			target.Focus();
			// 막 만든 칸은 배치된 다음 프레임에야 포커스를 받음
			if (target != Focused)
				Window.schedule.Execute(target.Focus);
		}

		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (current == closeButton)
				return direction switch
				{
					NavigationMoveEvent.Direction.Down => detailView.Buttons.Count > 0 ? detailView.Buttons[0] : ListTarget,
					NavigationMoveEvent.Direction.Left => ListTarget,
					_ => current,
				};
			if (current == emptyButton)
				return direction switch
				{
					NavigationMoveEvent.Direction.Up => closeButton,
					NavigationMoveEvent.Direction.Left => HasTabs ? tabBar.ActiveButton : current,
					_ => current,
				};
			if (list.IndexOfItem(current) >= 0)
				return StepList(direction) ?? current;
			if (detailView.IndexOfAction(current) >= 0)
				return StepAction(current, direction);
			return StepTab(direction) ?? current;
		}

		private VisualElement StepList(NavigationMoveEvent.Direction direction)
		{
			int columns = list.Columns;
			int last = entries.Count - 1;
			int column = selected % columns;
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Left:
					return column > 0 ? list.ItemAt(selected - 1) : HasTabs ? tabBar.ActiveButton : null;
				case NavigationMoveEvent.Direction.Right:
					if (column < columns - 1 && selected < last)
						return list.ItemAt(selected + 1);
					return detailView.Buttons.Count > 0 ? detailView.Buttons[0] : closeButton;
				case NavigationMoveEvent.Direction.Up:
					return selected < columns ? closeButton : list.ItemAt(selected - columns);
				case NavigationMoveEvent.Direction.Down:
					if (selected + columns <= last)
						return list.ItemAt(selected + columns);
					// 아래 줄이 짧으면 그 줄 끝으로
					return selected / columns < last / columns ? list.ItemAt(last) : null;
				default:
					return null;
			}
		}

		private VisualElement StepAction(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			VisualElement next = WMFocusNavigation.FindNext(current, detailView.Buttons, direction, Window.NavOverlapTolerance, Window.NavAcrossWeight);
			if (next != null)
				return next;
			return direction switch
			{
				NavigationMoveEvent.Direction.Left => ListTarget,
				NavigationMoveEvent.Direction.Up => closeButton,
				_ => current,
			};
		}

		private VisualElement StepTab(NavigationMoveEvent.Direction direction)
		{
			switch (direction)
			{
				case NavigationMoveEvent.Direction.Up:
					if (tab == 0)
						return closeButton;
					SetTab(tab - 1);
					return tabBar.ActiveButton;
				case NavigationMoveEvent.Direction.Down:
					if (tab == page.Tabs.Count - 1)
						return null;
					SetTab(tab + 1);
					return tabBar.ActiveButton;
				case NavigationMoveEvent.Direction.Right:
					return ListTarget;
				default:
					return null;
			}
		}

		// 할 일에서는 목록으로, 목록에서는 닫기
		private bool StepBack()
		{
			if (detailView.IndexOfAction(Focused) < 0)
				return false;
			UiSfx.Play(UiSfxEvent.Cancel);
			FocusOn(ListTarget);
			return true;
		}
	}
}
