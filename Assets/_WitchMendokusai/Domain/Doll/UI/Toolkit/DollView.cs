using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 인형 화면. 왼쪽 목록, 가운데 큰 그림, 오른쪽 정보와 능력치. 장비 칸을 누르면 큰 그림 자리에 가방의 장비가 뜸.
	/// 스탯 키도 이 화면을 지금 쓰는 인형으로 엶
	/// </summary>
	public class DollView : MonoBehaviour
	{
		private const string WINDOW_ID = "Doll";
		private const string USS_CLASS = "wm-menu-doll";
		private const string USS_PICKING = "wm-menu-doll--picking";
		private const string USS_PORTRAIT = "wm-menu-doll--portrait";
		private const long STAT_INTERVAL_MS = 200;

		private MenuWindow window;
		private MenuDungeonPause dungeonPause;
		private HeldItemView heldView;
		private DollList dollList;
		private DollDetail dollDetail;
		private DollEquipmentPicker picker;
		private DollIllustration illustration;
		// 큰 그림이 없는 인형의 초상. 네모로 잘린 그림이라 마름모 틀에 담음
		private MenuDiamondImage portrait;
		private ItemSlot pickingSlot;

		private UIRoot uiRoot;
		private SOManager soManager;
		private InputManager inputManager;
		private DataManager dataManager;
		private PlayerProvider playerProvider;
		private TimeManager timeManager;
		private HoldingManager holdingManager;
		private ResourceManager resourceManager;

		[Inject]
		public void Construct(UIRoot uiRoot, SOManager soManager, InputManager inputManager, DataManager dataManager, PlayerProvider playerProvider,
			TimeManager timeManager, HoldingManager holdingManager, ResourceManager resourceManager)
		{
			this.uiRoot = uiRoot;
			this.soManager = soManager;
			this.inputManager = inputManager;
			this.dataManager = dataManager;
			this.playerProvider = playerProvider;
			this.timeManager = timeManager;
			this.holdingManager = holdingManager;
			this.resourceManager = resourceManager;
		}

		private void Start()
		{
			window = new MenuWindow(uiRoot, WINDOW_ID);
			window.AddToClassList(USS_CLASS);

			VisualElement hero = MenuWindow.Part(window.Stage, "wm-menu-doll__hero");
			illustration = new DollIllustration();
			hero.Add(illustration);
			VisualElement portraitFrame = MenuWindow.Part(hero, "wm-menu-doll__portrait");
			MenuWindow.Part(portraitFrame, "wm-menu-doll__portrait-back");
			portrait = new MenuDiamondImage();
			portrait.AddToClassList("wm-menu-doll__portrait-picture");
			portraitFrame.Add(portrait);
			MenuWindow.Part(portraitFrame, "wm-menu-doll__portrait-edge");
			MenuWindow.Part(portraitFrame, "wm-menu-doll__portrait-line");

			VisualElement header = MenuWindow.Part(window.Stage, "wm-menu-title");
			header.AddToClassList("wm-menu-doll__title");
			MenuWindow.Text(header, "wm-menu-title__name").text = "인형";

			dollList = new DollList(soManager.DollBuffer);
			window.Stage.Add(dollList);
			dollDetail = new DollDetail(SwitchDoll);
			window.Stage.Add(dollDetail);
			picker = new DollEquipmentPicker(soManager.ItemInventory, dollDetail.Equipment, holdingManager, () => ClosePicker(true));
			window.Stage.Add(picker);
			window.AddCloseButton();
			_ = new ItemSlotClick(dollDetail.EquipmentGrid, holdingManager, TogglePicker);

			heldView = new HeldItemView(window, holdingManager, uiRoot.HoldingOverlay);
			dungeonPause = new MenuDungeonPause(window, timeManager, transform);
			window.InitialFocus = () => pickingSlot != null ? picker.FirstTarget() : dollList.SelectedEntry;
			window.NavigationStep = Step;
			window.CancelHandler = Cancel;
			window.OnOpened += dollList.Refresh;
			window.OnClosed += () => ClosePicker(false);
			window.schedule.Execute(RefreshStats).Every(STAT_INTERVAL_MS);

			dollList.DollSelected += OnDollSelected;
			dollList.SelectDoll(dataManager.CurDollID);

			inputManager.RegisterInputEvent(InputEventType.DollToggle, InputEventResponseType.Performed, OnToggle);
			inputManager.RegisterInputEvent(InputEventType.Status, InputEventResponseType.Performed, OnStatus);
		}

		private void OnDestroy()
		{
			// Start 전에 사라짐
			if (window == null)
				return;
			dollList.Unbind();
			heldView.Dispose();
			dungeonPause.Dispose();
			picker.Dispose();
			dollDetail.Dispose();
			inputManager.UnregisterInputEvent(InputEventType.DollToggle, InputEventResponseType.Performed, OnToggle);
			inputManager.UnregisterInputEvent(InputEventType.Status, InputEventResponseType.Performed, OnStatus);
		}

		// 키 말고 다른 입구 (마을 인형 공방) 에서 엶
		public void Open() => window.Open();

		private void OnToggle() => dungeonPause.ToggleWindow();

		private void OnStatus()
		{
			if (window.IsOpen == false)
				dollList.SelectDoll(dataManager.CurDollID);
			dungeonPause.ToggleWindow();
		}

		// 세이브를 다시 읽는 동안에는 인형이 없음
		private void OnDollSelected(Doll doll)
		{
			ClosePicker(false);
			if (doll == null)
			{
				dollDetail.Equipment.BindDoll(null);
				return;
			}
			dollDetail.Bind(doll);
			illustration.Sprite = doll.Illustration;
			portrait.Sprite = doll.Sprite;
			window.EnableInClassList(USS_PORTRAIT, doll.Illustration == null);
			RefreshSelected();
		}

		private void RefreshSelected()
		{
			// 던전 중 전환은 스탯과 장비를 초기화
			dollDetail.SetSwitchable(IsCurrent == false && DungeonManagerBridge.IsDungeon == false);
			ShowStats();
		}

		private bool IsCurrent => dollList.SelectedEntry.Doll.ID == dataManager.CurDollID;

		private void RefreshStats()
		{
			if (window.IsOpen && dollList.SelectedEntry != null)
				ShowStats();
		}

		// 지금 쓰는 인형은 장비와 강화까지 든 실제 값, 나머지는 타고난 값
		private void ShowStats()
		{
			if (IsCurrent && playerProvider.HasPlayer)
			{
				dollDetail.Stats.Show(playerProvider.Current.UnitStat);
				return;
			}
			UnitStat unitStat = new();
			unitStat.Set(dollList.SelectedEntry.Doll.InitStatInfos.GetUnitStat(resourceManager.UnitBaseStats));
			dollDetail.Stats.Show(unitStat);
		}

		private void SwitchDoll()
		{
			int dollId = dollList.SelectedEntry.Doll.ID;
			dataManager.SetCurDoll(dollId);
			playerProvider.CurrentObject.SetDoll(dollId);
			RefreshSelected();
			// 꺼진 버튼에 포커스가 남으면 방향 키가 멈춤
			dollList.SelectedEntry.Focus();
		}

		private void TogglePicker(ItemSlot slot)
		{
			if (slot == pickingSlot)
			{
				ClosePicker(true);
				return;
			}
			pickingSlot?.SetSelected(false);
			pickingSlot = slot;
			pickingSlot.SetSelected(true);
			picker.SetTarget(slot.Index);
			window.AddToClassList(USS_PICKING);
			// 숨어 있던 칸은 배치가 끝나야 포커스를 받음
			window.schedule.Execute(FocusPicker).ExecuteLater(window.FocusDelayMs);
		}

		private void FocusPicker()
		{
			if (pickingSlot != null)
				picker.FirstTarget().Focus();
		}

		private void ClosePicker(bool returnsFocus)
		{
			if (pickingSlot == null)
				return;
			ItemSlot slot = pickingSlot;
			pickingSlot = null;
			slot.SetSelected(false);
			window.RemoveFromClassList(USS_PICKING);
			// 판에서 집은 채 닫으면 떠난 칸이 숨음
			holdingManager.ReturnHeld();
			if (returnsFocus)
				slot.Focus();
		}

		// 취소 키는 든 물건, 장비 고르기, 창 순으로
		private bool Cancel()
		{
			if (holdingManager.ReturnHeld())
				return true;
			if (pickingSlot == null)
				return false;
			ClosePicker(true);
			return true;
		}

		// 목록은 포커스가 곧 고르기라, 화면 자리로 찾으면 다른 인형이 골라짐
		private VisualElement Step(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			if (current is DollEntry)
			{
				return direction switch
				{
					NavigationMoveEvent.Direction.Up => dollList.Step(-1) ?? FindNext(current, direction),
					NavigationMoveEvent.Direction.Down => dollList.Step(1) ?? current,
					NavigationMoveEvent.Direction.Right when pickingSlot != null => picker.FirstTarget(),
					NavigationMoveEvent.Direction.Right => dollDetail.EquipmentGrid.Slots[0],
					_ => current,
				};
			}

			if (current == dollDetail.Stats)
			{
				int step = direction == NavigationMoveEvent.Direction.Up ? -1 : direction == NavigationMoveEvent.Direction.Down ? 1 : 0;
				if (step != 0 && dollDetail.Stats.Step(step))
					return current;
			}

			VisualElement next = FindNext(current, direction);
			if (next != null)
				return next;
			return direction == NavigationMoveEvent.Direction.Left ? dollList.SelectedEntry : current;
		}

		private bool CanReach(VisualElement element)
		{
			bool isInPicker = picker.Contains(element);
			return pickingSlot == null ? isInPicker == false : isInPicker || dollDetail.EquipmentGrid.Contains(element);
		}

		// 목록을 뺀 칸에서. 장비를 고르는 동안에는 그 판과 장비 칸만.
		// 닫힌 판의 칸은 판째 숨어도 마지막 자리가 남아 후보에 들어오므로 뺌
		private VisualElement FindNext(VisualElement current, NavigationMoveEvent.Direction direction)
		{
			List<VisualElement> candidates = window.CollectNavigable()
				.Where(element => element is not DollEntry && CanReach(element)).ToList();
			return WMFocusNavigation.FindNext(current, candidates, direction, window.NavOverlapTolerance, window.NavAcrossWeight);
		}
	}
}
