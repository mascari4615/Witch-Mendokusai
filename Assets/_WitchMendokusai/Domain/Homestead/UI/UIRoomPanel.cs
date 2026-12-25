using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 방 꾸미기. 위에서 본 평면에 가구를 놓고 옮기고 돌림. 놓을 자리를 고르는 동안만 옅은 격자
	// 방향키로 옮기고 확인 키로 놓기, Tab 으로 돌리기, X 로 물리기. 마우스와 손가락은 끌기
	// 아래 버튼은 평면 맨 아래에서 더 아래로, 닫기는 목록 맨 위에서 더 위로
	public sealed partial class UIRoomPanel : UIToolkitPanel, IUIPanelInputOwner
	{
		private enum Focus
		{
			Palette = 0,
			Plan = 1,
			Buttons = 2,
			Close = 3,
		}

		private const string BLOCK = "wm-hs-room__";

		[SerializeField] private float moveStep = 0.1f;
		[SerializeField] private float turnStep = 15f;
		[Tooltip("평면 격자 한 칸 (미터). 눈대중용이고 놓는 자리는 moveStep 을 따름")]
		[SerializeField, Min(0.1f)] private float gridStep = 0.5f;
		[SerializeField] private int focusGuardMilliseconds = 200;

		[Inject] internal InputManager inputManager;

		public override string Name => "꾸미기";

		private HomesteadSim Sim => HomesteadManager.Instance.Sim;
		private HomesteadArt Art => HomesteadArt.Instance;

		private MenuBackdrop backdrop;
		private VisualElement view;
		private VisualElement stage;
		private VisualElement palette;
		private ScrollView paletteScroll;
		private VisualElement plan;
		private VisualElement planGrid;
		private Label comfortText;
		private VisualElement comfortFill;
		private Label pieceText;
		private Label hintText;
		private VisualElement closeButton;
		private VisualElement turnButton;
		private VisualElement pickUpButton;
		private VisualElement undoButton;
		private VisualElement pickUpAllButton;

		private readonly List<FurnitureDef> spare = new();
		private readonly Dictionary<int, VisualElement> pieceElements = new();
		private Focus focus;
		private int paletteIndex;
		private int pieceUid;
		private bool isPickUpAllChosen;

		// 지금 든 것. 새것이면 heldUid 0
		private FurnitureDef held;
		private int heldUid;
		private float heldX;
		private float heldZ;
		private float heldYaw;
		private VisualElement heldElement;
		private bool justPicked;

		private readonly Stack<List<PlacedFurniture>> undo = new();

		protected override void BuildUI(VisualElement content)
		{
			view = new VisualElement { focusable = true, tabIndex = 0 };
			view.AddToClassList("wm-hs-room");
			Root.styleSheets.Add(Art.StyleSheet);
			Root.AddToClassList(BLOCK + "backdrop");
			backdrop = new MenuBackdrop(Root, uiRoot.FullMenuView.Settings.BlurOutput);
			Root.schedule.Execute(backdrop.Repaint).Every(0);
			content.Add(view);

			stage = Make(BLOCK + "stage", view);
			VisualElement head = Make(BLOCK + "head", stage);
			MakeLabel(BLOCK + "title", head, "방 꾸미기");
			pieceText = MakeLabel(BLOCK + "status", head);

			// 다른 목록처럼 바깥 판 없이 줄만
			VisualElement left = Make(BLOCK + "palette", stage);
			left.AddToClassList(BLOCK + "panel");
			paletteScroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			paletteScroll.AddToClassList(BLOCK + "scroll");
			left.Add(paletteScroll);
			palette = Make(BLOCK + "palette-content", paletteScroll.contentContainer);

			VisualElement right = MakePanel(BLOCK + "floor");
			VisualElement comfort = Make(BLOCK + "comfort", right);
			comfortText = MakeLabel(BLOCK + "comfort-text", comfort);
			comfortFill = Make(BLOCK + "bar-fill", Make(BLOCK + "bar", comfort));
			VisualElement planBox = Make(BLOCK + "plan-box", right);
			plan = new VisualElement();
			plan.AddToClassList(BLOCK + "plan");
			plan.style.backgroundImage = new StyleBackground((Texture2D)Art.Wood.mainTexture);
			planBox.Add(plan);
			planGrid = Make(BLOCK + "plan-grid", plan);
			planGrid.generateVisualContent += DrawGrid;
			Make(BLOCK + "door", plan);
			hintText = MakeLabel(BLOCK + "hint", right);
			VisualElement buttons = Make(BLOCK + "buttons", right);
			turnButton = AddButton(buttons, "돌리기", () => Turn(1));
			pickUpButton = AddButton(buttons, "거두기", PickUpHeld);
			undoButton = AddButton(buttons, "되돌리기", Undo);
			pickUpAllButton = AddButton(buttons, "전부 거두기", PickUpAll);
			BuildClose();

			KeyHintBar keys = KeyHint.KeyOnly(new KeyHintBar());
			keys.AddToClassList(BLOCK + "keys");
			keys.Show(string.Empty,
				new KeyHintItem("옮기기", "방향키"),
				new KeyHintItem("들기, 놓기", KeybindRegistry.GetCurrentPath(InputEventType.Submit)),
				new KeyHintItem("돌리기", KeybindRegistry.GetCurrentPath(InputEventType.CameraControlModeToggle)),
				new KeyHintItem("거두기, 뒤로", KeybindRegistry.GetCurrentPath(InputEventType.Cancel)));
			stage.Add(keys);

			view.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
			view.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
			view.RegisterCallback<NavigationCancelEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
			view.RegisterCallback<GeometryChangedEvent>(_ => FitStage());
			planBox.RegisterCallback<GeometryChangedEvent>(_ => FitPlan());
			plan.RegisterCallback<PointerMoveEvent>(OnPlanPointerMove);
			plan.RegisterCallback<PointerUpEvent>(OnPlanPointerUp);
			view.schedule.Execute(RestoreLostFocus).Every(focusGuardMilliseconds);
		}

		private static VisualElement Make(string className, VisualElement parent)
		{
			VisualElement made = new() { pickingMode = PickingMode.Ignore };
			made.AddToClassList(className);
			parent.Add(made);
			return made;
		}

		private static Label MakeLabel(string className, VisualElement parent, string text = "")
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}

		private VisualElement MakePanel(string className)
		{
			VisualElement made = Make(className, stage);
			made.AddToClassList(BLOCK + "panel");
			made.AddToClassList(MenuWindow.TILE_CLASS);
			return made;
		}

		// 포커스는 view 하나가 쥐므로 닫기 버튼은 포커스를 받지 않음
		private void BuildClose()
		{
			Button button = MenuWindow.CreateCloseButton("닫기", CloseSelf);
			button.focusable = false;
			stage.Add(button);
			closeButton = button;
		}

		private void CloseSelf()
		{
			UiSfx.Play(UiSfxEvent.WindowClose);
			PanelGroup.ClosePanel();
		}

		private static VisualElement AddButton(VisualElement parent, string label, System.Action run)
		{
			VisualElement button = Make(BLOCK + "button", parent);
			button.pickingMode = PickingMode.Position;
			MakeLabel(BLOCK + "button-name", button, label);
			button.RegisterCallback<ClickEvent>(_ => run());
			return button;
		}

		private void FitStage()
		{
			float width = stage.resolvedStyle.width;
			float height = stage.resolvedStyle.height;
			if (width <= 0 || height <= 0 || view.layout.width <= 0 || view.layout.height <= 0)
				return;
			float scale = Mathf.Min(view.layout.width / width, view.layout.height / height);
			stage.style.scale = new Scale(new Vector3(scale, scale, 1));
			stage.style.left = (view.layout.width - width * scale) / 2;
			stage.style.top = (view.layout.height - height * scale) / 2;
		}

		// 떠다니는 빛과 반짝임은 공용 틀이 붙임. 다른 마을 창에 없고 글자 뒤에서 비쳐서 끔
		protected override void OnInit()
		{
			foreach (VisualElement layer in Root.Query(className: UIIdleFx.LAYER_CLASS).ToList())
			{
				if (layer.parent == Root)
					layer.style.display = DisplayStyle.None;
			}
		}

		protected override void OnOpen()
		{
			inputManager.RegisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);
			undo.Clear();
			Drop();
			focus = Focus.Palette;
			backdrop.SetBlurred(UIEffects.Enabled);
			UiSfx.Play(UiSfxEvent.WindowOpen);
			FocusView();
		}

		protected override void OnClose()
		{
			inputManager.UnregisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);
			backdrop.SetBlurred(false);
			Drop();
			Root?.panel?.focusController?.focusedElement?.Blur();
			if (HomesteadManager.TryGetExistingInstance(out HomesteadManager manager) && manager.Sim != null)
				manager.Save();
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			// 열린 채 씬이 바뀌면 흐림 요청이 남음
			backdrop?.SetBlurred(false);
			if (inputManager != null)
				inputManager.UnregisterInputEvent(InputEventType.CameraControlModeToggle, InputEventResponseType.Performed, OnTabInput);
		}

		private void FocusView() => view.schedule.Execute(() => view.Focus());

		private void RestoreLostFocus()
		{
			if (view.panel != null && Root.resolvedStyle.display == DisplayStyle.Flex && view.focusController.focusedElement == null)
				view.Focus();
		}

		public override void UpdateUI()
		{
			FitPlan();
			RefreshPalette();
			RebuildPieces();
			RefreshComfort();
		}

		private void RefreshPalette()
		{
			spare.Clear();
			foreach (FurnitureDef furniture in Sim.Catalog.Furniture)
			{
				if (Sim.SpareCount(furniture.Id) > 0)
					spare.Add(furniture);
			}
			paletteIndex = Mathf.Clamp(paletteIndex, 0, Mathf.Max(0, spare.Count - 1));
			palette.Clear();
			for (int i = 0; i < spare.Count; i++)
			{
				int index = i;
				VisualElement row = Make(BLOCK + "row", palette);
				row.AddToClassList(MenuWindow.TILE_CLASS);
				row.pickingMode = PickingMode.Position;
				Make(BLOCK + "row-image", row).style.backgroundImage = new StyleBackground(Art.Icon(spare[i].Id));
				MakeLabel(BLOCK + "row-name", row, spare[i].Name);
				MakeLabel(BLOCK + "row-count", row, Sim.SpareCount(spare[i].Id).ToString());
				row.RegisterCallback<ClickEvent>(_ =>
				{
					focus = Focus.Palette;
					paletteIndex = index;
					TakeFromPalette();
				});
			}
			if (spare.Count == 0)
				MakeLabel(BLOCK + "palette-empty", palette, "가구는 공작소에서 짓거나 박물관에서 얻습니다.");
			MarkPalette();
		}

		private void MarkPalette()
		{
			for (int i = 0; i < spare.Count; i++)
				palette[i].EnableInClassList(BLOCK + "row--on", focus == Focus.Palette && held == null && i == paletteIndex);
			if (focus == Focus.Palette && paletteIndex < spare.Count)
			{
				VisualElement target = palette[paletteIndex];
				paletteScroll.schedule.Execute(() =>
				{
					if (target.panel != null && target.layout.height > 0)
						paletteScroll.Reveal(target);
				});
			}
			foreach (KeyValuePair<int, VisualElement> pair in pieceElements)
				pair.Value.EnableInClassList(BLOCK + "piece--on", focus == Focus.Plan && held == null && pair.Key == pieceUid);
			planGrid.EnableInClassList(BLOCK + "plan-grid--on", held != null || focus == Focus.Plan);
			MarkButtons();
			RefreshHint();
		}

		private void MarkButtons()
		{
			bool isTurnable = held != null && held.Layer != FurnitureLayer.Wall;
			turnButton.EnableInClassList(BLOCK + "button--off", isTurnable == false);
			pickUpButton.EnableInClassList(BLOCK + "button--off", held == null);
			undoButton.EnableInClassList(BLOCK + "button--off", undo.Count == 0);
			pickUpAllButton.EnableInClassList(BLOCK + "button--off", Sim.State.Placed.Count == 0);
			bool isOnButtons = focus == Focus.Buttons && held == null;
			undoButton.EnableInClassList(BLOCK + "button--on", isOnButtons && isPickUpAllChosen == false);
			pickUpAllButton.EnableInClassList(BLOCK + "button--on", isOnButtons && isPickUpAllChosen);
			closeButton.EnableInClassList(BLOCK + "close--on", focus == Focus.Close && held == null);
		}

		private void RefreshHint()
		{
			if (held != null)
			{
				HomesteadResult can = Sim.CanPlace(held.Id, heldX, heldZ, heldYaw, heldUid);
				hintText.text = can.Ok ? $"{held.Name}" : $"{held.Name}: {HomesteadText.Reason(can, Sim.Catalog)}";
				return;
			}
			hintText.text = focus == Focus.Palette && paletteIndex < spare.Count
				? $"{spare[paletteIndex].Theme} 결, 아늑함 {spare[paletteIndex].Comfort}"
				: Sim.CurrentRoom.Reason;
		}

		private void RefreshComfort()
		{
			int rank = Sim.ComfortRank;
			List<int> steps = Sim.Catalog.Tuning.ComfortSteps;
			int from = steps[rank];
			bool hasNext = rank + 1 < steps.Count;
			RoomRecognition room = Sim.CurrentRoom;
			string roomTag = room.IsRecognized ? $"   {room.Name}" : string.Empty;
			string amount = hasNext ? $"{Sim.Comfort} / {steps[rank + 1]}" : Sim.Comfort.ToString();
			comfortText.text = $"아늑함 {rank}단   {amount}{roomTag}";
			comfortFill.style.width = Length.Percent(hasNext ? Mathf.Clamp01((Sim.Comfort - from) / (float)(steps[rank + 1] - from)) * 100f : 100f);
			pieceText.text = $"가구 {Sim.State.Placed.Count} / {Sim.HouseTier.PieceLimit}   쉬면 하루 동안 두 배 얻을 확률 {Mathf.RoundToInt(rank * Sim.Catalog.Tuning.RestDoubleChancePerRank * 100f)}%";
		}

		// ---- 조작

		private void OnMove(NavigationMoveEvent evt)
		{
			evt.StopPropagation();
			view.focusController?.IgnoreEvent(evt);
			Vector2 direction = evt.direction switch
			{
				NavigationMoveEvent.Direction.Up => Vector2.up,
				NavigationMoveEvent.Direction.Down => Vector2.down,
				NavigationMoveEvent.Direction.Left => Vector2.left,
				NavigationMoveEvent.Direction.Right => Vector2.right,
				_ => Vector2.zero,
			};
			if (held != null)
			{
				MoveHeld(heldX + direction.x * moveStep, heldZ + direction.y * moveStep);
				return;
			}
			switch (focus)
			{
				case Focus.Palette:
					MovePalette(direction);
					break;
				case Focus.Plan:
					MovePlan(direction);
					break;
				case Focus.Buttons:
					MoveButtons(direction);
					break;
				default:
					if (direction.y < 0f || direction.x < 0f)
						MoveFocusTo(Focus.Palette);
					break;
			}
		}

		private void MoveFocusTo(Focus next)
		{
			focus = next;
			if (next == Focus.Plan && pieceElements.ContainsKey(pieceUid) == false)
				pieceUid = Sim.State.Placed[0].Uid;
			UiSfx.Play(UiSfxEvent.FocusMove);
			MarkPalette();
		}

		// 되돌리기와 전부 거두기. 돌리기와 거두기는 든 동안의 Tab 과 X 가 맡음
		private void MoveButtons(Vector2 direction)
		{
			if (direction.y > 0f)
			{
				MoveFocusTo(Sim.State.Placed.Count > 0 ? Focus.Plan : Focus.Palette);
				return;
			}
			if (direction.x < 0f && isPickUpAllChosen == false)
			{
				MoveFocusTo(Focus.Palette);
				return;
			}
			if (direction.x == 0f)
				return;
			isPickUpAllChosen = direction.x > 0f;
			MoveFocusTo(Focus.Buttons);
		}

		private void MovePalette(Vector2 direction)
		{
			if (direction.x > 0f)
			{
				MoveFocusTo(Sim.State.Placed.Count > 0 ? Focus.Plan : Focus.Buttons);
				return;
			}
			if (direction.y > 0f && paletteIndex == 0)
			{
				MoveFocusTo(Focus.Close);
				return;
			}
			if (direction.x < 0f)
				return;
			paletteIndex = Mathf.Clamp(paletteIndex - (int)direction.y, 0, Mathf.Max(0, spare.Count - 1));
			UiSfx.Play(UiSfxEvent.FocusMove);
			MarkPalette();
		}

		private void OnSubmit(NavigationSubmitEvent evt)
		{
			evt.StopPropagation();
			if (held != null)
				PutDown();
			else if (focus == Focus.Palette)
				TakeFromPalette();
			else if (focus == Focus.Close)
				CloseSelf();
			else if (focus == Focus.Buttons)
				RunChosenButton();
			else if (pieceElements.ContainsKey(pieceUid))
				TakePiece(pieceUid);
		}

		private void RunChosenButton()
		{
			if (isPickUpAllChosen)
				PickUpAll();
			else
				Undo();
			// 이어서 되돌릴 수 있게 버튼에 남김
			focus = Focus.Buttons;
			MarkPalette();
		}

		private void OnTabInput() => Turn(inputManager.IsShiftHeld ? -1 : 1);

		// X 와 Esc. 든 것이 있으면 거두기, 평면이면 목록으로, 목록이면 닫기
		public bool HandleCancelInput()
		{
			if (held != null)
			{
				PickUpHeld();
				return true;
			}
			if (focus != Focus.Palette)
			{
				focus = Focus.Palette;
				UiSfx.Play(UiSfxEvent.Cancel);
				MarkPalette();
				return true;
			}
			UiSfx.Play(UiSfxEvent.WindowClose);
			return false;
		}
	}
}

