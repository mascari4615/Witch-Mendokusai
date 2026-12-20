using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>
	/// 투기장 입력. 플레이어의 이동과 전투와 본편 창 단축키를 막고, 카메라 줌과 시점 전환, 취소만 남김.
	/// 들어갈 때와 나갈 때 <see cref="ArenaModeController"/> 가 바꿔 끼움
	/// </summary>
	public class InputStrategyArena : InputStrategyBase
	{
		// ArenaModeController 가 자기 스코프에서 받아 넘김. 카메라는 씬에 없기도 해서 null 허용 (그때 카메라 조작만 무시)
		private readonly CameraManager cameraManager;
		private readonly Action back;

		public InputStrategyArena(CameraManager cameraManager, Action back)
		{
			this.cameraManager = cameraManager;
			this.back = back;
		}

		// 본편 창은 투기장이 여는 동안 가려져 있어, 열리면 보이지 않는 채로 취소 키를 가져감
		private static readonly HashSet<InputEventType> BLOCKED_WINDOW_KEYS = new()
		{
			InputEventType.Status,
			InputEventType.Inventory,
			InputEventType.QuestToggle,
			InputEventType.DollToggle,
			InputEventType.MagicBookToggle,
		};

		public override bool BlocksComponentEvent(InputEventType eventType) => BLOCKED_WINDOW_KEYS.Contains(eventType);

		private List<InputRegisterData> _inputRegisterDataList;
		public override List<InputRegisterData> InputRegisterDataList
		{
			get
			{
				_inputRegisterDataList ??= new List<InputRegisterData>()
					{
						#region Camera (관전 카메라 조작 — 유지)
						new(
							InputEventType.Scroll,
							InputEventResponseType.Performed,
							() => cameraManager?.Zoom(),
							() => CanExecute(InputEventType.Scroll)
						),
						new(
							InputEventType.CameraPerspectiveToggle,
							InputEventResponseType.Performed,
							() => cameraManager?.TogglePerspective(),
							() => CanExecute(InputEventType.CameraPerspectiveToggle)
						),
						#endregion

						#region UI
						// 뜻은 LeagueDirector.Back 이 정함
						new(
							InputEventType.Cancel,
							InputEventResponseType.Performed,
							() => back(),
							() => CanExecute(InputEventType.Cancel)
						),
						#endregion

						// 플레이어 이벤트(Space/Jump/Click0/Click1/Sprint/Crouch/BuildModeToggle/Submit)
						// = 의도적으로 미등록 → 관전 중 전투·상호작용 입력 무효 (strategyEvents 가 매 스왑 clear 됨).
					};

				return _inputRegisterDataList;
			}
		}

		protected override Dictionary<InputEventType, GameConditionType[]> EventReturnConditions => new()
		{
			{ InputEventType.Scroll, new[] { GameConditionType.IsTyping } },
			{ InputEventType.CameraPerspectiveToggle, new[] { GameConditionType.IsPaused, GameConditionType.IsTyping } },
			{ InputEventType.Cancel, new[] { GameConditionType.IsTyping } },
		};

		protected override Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions => new()
		{
			// v1 관전 = 고정 카메라뷰(autobattler 방송 스타일) — 전 축 차단(IsSpectating = GameMode.Arena 파생,
			// 이 전략 활성 동안 항상 true). 플레이어 카메라 리그(원점 기준 추종)에 정적 아레나 카메라를 얹어
			// spectator 회전 시 아레나가 아닌 원점 기준 orbit 되는 리그 결합 회피. 자유 관전 카메라(아레나 중심
			// 궤도)는 전용 리그(후속). 이동(Move)은 본디 관전 중 불가.
			{
				InputAxisType.Move,
				new[] { GameConditionType.IsSpectating }
			},
			{
				InputAxisType.CameraRotate,
				new[] { GameConditionType.IsSpectating }
			},
			{
				InputAxisType.Look,
				new[] { GameConditionType.IsSpectating }
			}
		};
	}
}
