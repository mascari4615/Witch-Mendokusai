using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>방 놀이의 손. 누르고 끄는 것은 화면 요소가 직접 받고 여기는 키만</summary>
	public sealed class InputStrategyRoomGame : InputStrategyBase
	{
		private static readonly InputEventType[] NUMBERS =
		{
			InputEventType.HotbarSlot1,
			InputEventType.HotbarSlot2,
			InputEventType.HotbarSlot3,
			InputEventType.HotbarSlot4,
			InputEventType.HotbarSlot5,
		};

		// 본편 창과 핫바가 컴포넌트로 직접 받는 입력. 가려진 채로 열리면 취소 키를 가져감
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

		private readonly IRoomGame game;
		private List<InputRegisterData> inputRegisterDataList;

		public InputStrategyRoomGame(IRoomGame game)
		{
			this.game = game;
			EventReturnConditions.Add(InputEventType.Jump, new[] { GameConditionType.IsTyping });
			EventReturnConditions.Add(InputEventType.Cancel, new[] { GameConditionType.IsTyping });
			foreach (InputEventType number in NUMBERS)
				EventReturnConditions.Add(number, new[] { GameConditionType.IsTyping });
		}

		public override List<InputRegisterData> InputRegisterDataList => inputRegisterDataList ??= Build();

		public override bool BlocksComponentEvent(InputEventType eventType) => BLOCKED_BASE_GAME_EVENTS.Contains(eventType);

		protected override Dictionary<InputEventType, GameConditionType[]> EventReturnConditions { get; } = new();

		protected override Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions { get; } = new()
		{
			{ InputAxisType.Move, new[] { GameConditionType.IsRoomGameMode } },
			{ InputAxisType.CameraRotate, new[] { GameConditionType.IsRoomGameMode } },
			{ InputAxisType.Look, new[] { GameConditionType.IsRoomGameMode } },
		};

		private List<InputRegisterData> Build()
		{
			List<InputRegisterData> list = new()
			{
				On(InputEventType.Jump, game.PressSkip),
				On(InputEventType.Cancel, game.PressCancel),
			};
			for (int i = 0; i < NUMBERS.Length; i++)
			{
				int index = i;
				list.Add(On(NUMBERS[i], () => game.PressNumber(index)));
			}
			return list;
		}

		private InputRegisterData On(InputEventType inputEventType, Action action) =>
			new(inputEventType, InputEventResponseType.Performed, action, () => CanExecute(inputEventType));
	}
}
