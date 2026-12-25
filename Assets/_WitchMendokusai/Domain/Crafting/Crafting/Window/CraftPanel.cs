using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>
	/// 제작 화면 (제작대, 모루, 용광로). 왼쪽 목록, 오른쪽 상세. 시설마다 하나씩 만들고 다른 점은 CraftSettings.
	/// 위아래로 고르고, 좌우로 분류를 바꾸고, 확인 키로 만듦. 실패할 수 있는 것은 확인 키가 버튼으로 옮겨 가고 한 번 더 눌러야 만듦.
	/// 판정은 내 가방으로 직접 함. 세계 쪽 제작 통로 (WorldCraftBridge) 는 다른 가방을 보고 갑옷과 제련 레시피를 모름
	/// </summary>
	public class CraftPanel : MenuWindowPanel
	{
		private const string USS_SINGLE = "wm-craft--single";
		private const string USS_EMPTY = "wm-craft__empty";

		private CraftSettings settings;
		private CraftSettings.Station station;
		private CraftSettings.Work work;
		private CraftWorkshop workshop;
		private CraftDetail detail;
		private ScrollView list;
		private readonly List<Button> workButtons = new();
		private readonly List<CraftRow> rows = new();
		private CraftRow selectedRow;
		private IVisualElementScheduledItem verdictTimer;
		private bool isShowingVerdict;

		private SOManager soManager;
		private DataManager dataManager;

		public override string Name => station.Name;
		protected override string WindowId => station.Panel.ToString();
		public override Sprite PanelIcon => station.Icon;

		[Inject]
		public void Construct(SOManager soManager, DataManager dataManager)
		{
			this.soManager = soManager;
			this.dataManager = dataManager;
		}

		/// <summary>패널 묶음이 Init 을 부르기 전에</summary>
		public void SetStation(CraftSettings newSettings, CraftSettings.Station newStation)
		{
			settings = newSettings;
			station = newStation;
			work = station.Works[station.DefaultWork];
		}

		protected override void Build()
		{
			workshop = new CraftWorkshop(soManager.ItemInventory, dataManager.GameStat, () => Random.value * CraftOption.PERCENT);

			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList("wm-craft__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = station.Name;

			Window.EnableInClassList(USS_SINGLE, station.Works.Count == 1);
			if (station.Works.Count > 1)
				BuildWorkButtons();

			list = new ScrollView();
			list.AddToClassList("wm-craft__list");
			list.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
			Window.Stage.Add(list);

			detail = new CraftDetail(workshop, Craft);
			Window.Stage.Add(detail);
			Window.AddCloseButton();

			verdictTimer = Window.schedule.Execute(EndVerdict);
			verdictTimer.Pause();
			Window.InitialFocus = () => selectedRow;
			Window.NavigationStep = StepWork;
			Window.OnClosed += EndVerdict;
		}

		private void BuildWorkButtons()
		{
			VisualElement bar = MenuWindow.Part(Window.Stage, "wm-craft__works");
			foreach (CraftSettings.Work entry in station.Works)
			{
				Button button = new(() => SelectWork(entry));
				button.AddToClassList("wm-menu-tab");
				button.AddToClassList(WMWindow.NAV_CLASS);
				MenuWindow.Part(button, "wm-menu-tab__mark");
				MenuWindow.Part(button, "wm-menu-tab__icon").style.backgroundImage = entry.Icon;
				MenuWindow.Text(button, "wm-menu-tab__label").text = entry.Name;
				bar.Add(button);
				workButtons.Add(button);
			}
		}

		// 열 때마다. 새로 배운 레시피와 바뀐 가방
		public override void UpdateUI() => SelectWork(work);

		private void SelectWork(CraftSettings.Work newWork)
		{
			CraftOption previous = newWork == work ? selectedRow?.Option : null;
			work = newWork;
			for (int i = 0; i < workButtons.Count; i++)
				workButtons[i].EnableInClassList("wm-menu-tab--active", station.Works[i] == work);

			list.Clear();
			rows.Clear();
			List<ItemData> items = new();
			ForEach<ItemData>(items.Add);
			foreach (CraftOption option in CraftWorkshop.OptionsOf(items, work.RecipeType, dataManager.IsItemUnlocked))
			{
				CraftRow row = new(option);
				// 누르기와 방향 키 모두 포커스가 곧 고르기
				row.RegisterCallback<FocusInEvent>(_ => Select(row));
				list.Add(row);
				rows.Add(row);
			}
			if (rows.Count == 0)
				MenuWindow.Text(list, USS_EMPTY).text = "알고 있는 레시피가 없습니다.";

			RefreshRows();
			selectedRow = null;
			Select(rows.FirstOrDefault(row => previous != null && row.Option.Result == previous.Result) ?? rows.FirstOrDefault());
		}

		private void Select(CraftRow row)
		{
			if (row != null && row == selectedRow)
				return;
			EndVerdict();
			selectedRow = row;
			foreach (CraftRow other in rows)
				other.SetSelected(other == row);
			detail.Show(row?.Option, work.Name);
		}

		private void RefreshRows()
		{
			foreach (CraftRow row in rows)
				row.SetCraftable(workshop.BlockOf(row.Option) == CraftBlock.None);
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			if (evt.target is CraftRow == false)
				return;
			evt.StopPropagation();
			if (selectedRow.Option.CanFail && detail.ActionButton.enabledSelf)
				detail.ActionButton.Focus();
			else
				Craft();
		}

		private void Craft()
		{
			if (selectedRow == null || isShowingVerdict)
				return;
			CraftOption option = selectedRow.Option;
			if (workshop.BlockOf(option) != CraftBlock.None)
			{
				UiSfx.Play(UiSfxEvent.Blocked);
				return;
			}

			bool isSuccess = workshop.Craft(option);
			UiSfx.Play(isSuccess ? UiSfxEvent.Purchase : UiSfxEvent.PurchaseFail);
			RefreshRows();
			detail.Refresh(option, work.Name);
			detail.ShowVerdict(option, work.Name, isSuccess);
			isShowingVerdict = true;
			verdictTimer.ExecuteLater(settings.ResultMilliseconds);
			// 꺼진 버튼에 포커스가 남으면 방향 키가 멈춤
			if (detail.ActionButton.enabledSelf == false)
				selectedRow.Focus();
		}

		private void EndVerdict()
		{
			isShowingVerdict = false;
			verdictTimer.Pause();
			detail.ClearVerdict();
		}

		// 목록에서 좌우는 분류. 끝에서는 null 이라 화면 자리로 넘어가 버튼과 닫기에 닿음
		private VisualElement StepWork(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			// 버튼에서 왼쪽은 고른 줄. 화면 자리로 찾으면 다른 줄이 골라짐
			if (current == detail.ActionButton && direction == NavigationMoveEvent.Direction.Left)
				return selectedRow;
			if (current is CraftRow == false)
				return null;
			int step = direction == NavigationMoveEvent.Direction.Left ? -1 : direction == NavigationMoveEvent.Direction.Right ? 1 : 0;
			int next = station.Works.IndexOf(work) + step;
			if (step == 0 || next < 0 || next >= station.Works.Count)
				return null;
			SelectWork(station.Works[next]);
			return selectedRow != null ? selectedRow : workButtons[next];
		}
	}
}
