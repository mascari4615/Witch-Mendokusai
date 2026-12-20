using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>증강 타워 디펜스의 손. 이 모드에는 걸어 다니는 인물이 없어 이동과 전투 입력은 등록하지 않음</summary>
	public sealed class InputStrategyAugmentDefense : InputStrategyBase
	{
		private readonly AugmentDefenseModeController controller;
		private readonly InputManager inputManager;
		private List<InputRegisterData> inputRegisterDataList;

		public InputStrategyAugmentDefense(AugmentDefenseModeController controller, InputManager inputManager)
		{
			this.controller = controller;
			this.inputManager = inputManager;
		}

		public override List<InputRegisterData> InputRegisterDataList => inputRegisterDataList ??= new List<InputRegisterData>
		{
			// 손가락은 누름과 끌기를 갈라야 해서 컨트롤러가 포인터의 톡 판정을 직접 읽음
			new(InputEventType.Click0, InputEventResponseType.Performed, controller.ClickField,
				() => CanExecute(InputEventType.Click0) && inputManager.IsTouchMode == false && inputManager.IsPointerOverUI() == false),
			On(InputEventType.Click1, controller.StepBack),
			On(InputEventType.Barrage, controller.Rotate),
			On(InputEventType.Jump, controller.StartOrPause),
			On(InputEventType.MagicBookToggle, controller.ToggleEditing),
			On(InputEventType.CameraViewCycle, controller.CycleSpeed),
			On(InputEventType.Cancel, controller.CancelOrMenu),
			On(InputEventType.HotbarSlot1, () => controller.Buy(0)),
			On(InputEventType.HotbarSlot2, () => controller.Buy(1)),
			On(InputEventType.HotbarSlot3, () => controller.Buy(2)),
			On(InputEventType.HotbarSlot4, () => controller.Buy(3)),
			On(InputEventType.HotbarSlot5, () => controller.Buy(4)),
		};

		// 본편 창과 핫바가 컴포넌트로 직접 받는 입력. 판이 열린 동안 가려져 있어, 열리면 안 보이는 채로 취소 키를 가져가고 손의 물건이 바뀜
		private static readonly HashSet<InputEventType> BLOCKED_BASE_GAME_EVENTS = new()
		{
			InputEventType.Scroll,
			InputEventType.HotbarSlot1,
			InputEventType.HotbarSlot2,
			InputEventType.HotbarSlot3,
			InputEventType.HotbarSlot4,
			InputEventType.HotbarSlot5,
			InputEventType.HotbarSlot6,
			InputEventType.HotbarSlot7,
			InputEventType.HotbarSlot8,
			InputEventType.HotbarSlot9,
			InputEventType.Status,
			InputEventType.Inventory,
			InputEventType.DiscoveryToggle,
			InputEventType.QuestToggle,
			InputEventType.DollToggle,
			InputEventType.KeybindHelpToggle,
			InputEventType.MagicBookToggle,
			InputEventType.CauldronMapToggle,
			InputEventType.AchievementToggle,
		};

		public override bool BlocksComponentEvent(InputEventType eventType) => BLOCKED_BASE_GAME_EVENTS.Contains(eventType);

		protected override Dictionary<InputEventType, GameConditionType[]> EventReturnConditions { get; } = new()
		{
			{ InputEventType.Click0, new[] { GameConditionType.IsMouseOnUI, GameConditionType.IsTyping } },
			{ InputEventType.Click1, new[] { GameConditionType.IsTyping } },
			{ InputEventType.Barrage, new[] { GameConditionType.IsTyping } },
			{ InputEventType.Jump, new[] { GameConditionType.IsTyping } },
			{ InputEventType.MagicBookToggle, new[] { GameConditionType.IsTyping } },
			{ InputEventType.CameraViewCycle, new[] { GameConditionType.IsTyping } },
			{ InputEventType.Cancel, new[] { GameConditionType.IsTyping } },
			{ InputEventType.HotbarSlot1, new[] { GameConditionType.IsTyping } },
			{ InputEventType.HotbarSlot2, new[] { GameConditionType.IsTyping } },
			{ InputEventType.HotbarSlot3, new[] { GameConditionType.IsTyping } },
			{ InputEventType.HotbarSlot4, new[] { GameConditionType.IsTyping } },
			{ InputEventType.HotbarSlot5, new[] { GameConditionType.IsTyping } },
		};

		protected override Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions { get; } = new()
		{
			{ InputAxisType.Move, new[] { GameConditionType.IsAugmentDefenseMode } },
			{ InputAxisType.CameraRotate, new[] { GameConditionType.IsAugmentDefenseMode } },
			{ InputAxisType.Look, new[] { GameConditionType.IsAugmentDefenseMode } },
		};

		private InputRegisterData On(InputEventType inputEventType, System.Action action) =>
			new(inputEventType, InputEventResponseType.Performed, action, () => CanExecute(inputEventType));
	}
}
