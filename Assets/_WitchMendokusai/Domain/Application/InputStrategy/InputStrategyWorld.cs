using System.Collections.Generic;

namespace WitchMendokusai
{
	public class InputStrategyWorld : InputStrategyBase
	{
		// 씬 매니저 셋. World 씬 스코프가 InputStrategySelector.BindWorld 로 넘기고 선택기가 여기 꽂음 (static Instance 대신)
		private readonly CameraManager cameraManager;
		private readonly GameModeManager gameModeManager;
		private readonly UIManager uiManager;

		public InputStrategyWorld(CameraManager cameraManager, GameModeManager gameModeManager, UIManager uiManager)
		{
			this.cameraManager = cameraManager;
			this.gameModeManager = gameModeManager;
			this.uiManager = uiManager;
		}

		private List<InputRegisterData> _inputRegisterDataList;
		public override List<InputRegisterData> InputRegisterDataList
		{
			get
			{
				_inputRegisterDataList ??= new List<InputRegisterData>()
					{
						#region Player
						new(
							InputEventType.Space,
							InputEventResponseType.Performed,
							() => EventBusBridge.Publish(new PlayerSkillUseRequestedEvent { SkillIndex = 0 }),
							() => CanExecute(InputEventType.Space)
						),
						new(
							InputEventType.Jump,
							InputEventResponseType.Performed,
							() => EventBusBridge.Publish(new PlayerJumpRequestedEvent()),
							() => CanExecute(InputEventType.Jump)
						),
						new(
							InputEventType.Jump,
							InputEventResponseType.Canceled,
							() => EventBusBridge.Publish(new PlayerJumpReleasedEvent()),
							() => CanExecute(InputEventType.Jump)
						),
						// 좌클릭 1 번 칸, 우클릭 2 번 칸 스킬. 2026-11-18 에 껐다가 2026-11-21 사용자 "좌클릭, 우클릭 공격 다시 활성화"로 복구
						new(
							InputEventType.Click0,
							InputEventResponseType.Get,
							() => EventBusBridge.Publish(new PlayerSkillUseRequestedEvent { SkillIndex = 1 }),
							() => CanExecute(InputEventType.Click0)
						),
						new(
							InputEventType.Click1,
							InputEventResponseType.Get,
							() => EventBusBridge.Publish(new PlayerSkillUseRequestedEvent { SkillIndex = 2 }),
							() => CanExecute(InputEventType.Click1)
						),
						new(
							InputEventType.Sprint,
							InputEventResponseType.Started,
							() => EventBusBridge.Publish(new PlayerSprintChangedEvent { IsSprinting = true }),
							() => CanExecute(InputEventType.Sprint)
						),
						new(
							InputEventType.Sprint,
							InputEventResponseType.Canceled,
							() => EventBusBridge.Publish(new PlayerSprintChangedEvent { IsSprinting = false }),
							() => CanExecute(InputEventType.Sprint)
						),
						new(
							InputEventType.Crouch,
							InputEventResponseType.Started,
							() => EventBusBridge.Publish(new PlayerCrouchChangedEvent { IsCrouching = true }),
							() => CanExecute(InputEventType.Crouch)
						),
						new(
							InputEventType.Crouch,
							InputEventResponseType.Canceled,
							() => EventBusBridge.Publish(new PlayerCrouchChangedEvent { IsCrouching = false }),
							() => CanExecute(InputEventType.Crouch)
						),

						new(
							InputEventType.ChangeMode,
							InputEventResponseType.Performed,
							() => EventBusBridge.Publish(new PlayerAutoAimToggledEvent()),
							() => CanExecute(InputEventType.ChangeMode)
						),

						new(
							InputEventType.Barrage,
							InputEventResponseType.Performed,
							() => EventBusBridge.Publish(new PlayerBarrageRequestedEvent()),
							() => CanExecute(InputEventType.Barrage)
						),

						new(
							InputEventType.BuildModeToggle,
							InputEventResponseType.Performed,
							() => gameModeManager.ToggleBuildMode(),
							() => CanExecute(InputEventType.BuildModeToggle)
						),

						new(
							InputEventType.Scroll,
							InputEventResponseType.Performed,
							() => cameraManager.Zoom(),
							() => CanExecute(InputEventType.Scroll)
						),

						// 시점 조작 방식은 설정창에서 고른다 (CameraViewSettings). Tab 은 누르는 동안 마우스를 푸는 키라 여기 등록이 없다 (InputManager.IsFreeCursorHeld).
						// 같은 Tab 사건을 상점, 집 패널이 탭 넘기기로 따로 등록해 사용
						new(
							InputEventType.CameraPerspectiveToggle,
							InputEventResponseType.Performed,
							() => cameraManager.TogglePerspective(),
							() => CanExecute(InputEventType.CameraPerspectiveToggle) && cameraManager.IsSweepView == false
						),
						// TASK-WM-193 — 마을 경영 시점 순환 (Normal/CityView/FreeFly).
						new(
							InputEventType.CameraViewCycle,
							InputEventResponseType.Performed,
							() => cameraManager.CycleContentView(),
							() => CanExecute(InputEventType.CameraViewCycle) && cameraManager.IsSweepView == false
						),
						#endregion

						#region UI
						new(
							InputEventType.Submit,
							InputEventResponseType.Performed,
							() => EventBusBridge.Publish(new PlayerInteractRequestedEvent()),
							() => CanExecute(InputEventType.Submit)
						),
						new(
							InputEventType.Cancel,
							InputEventResponseType.Performed,
							() => uiManager.OnCancelInput(),
							() => CanExecute(InputEventType.Cancel)
						),
						#endregion
					};

				return _inputRegisterDataList;
			}
		}

		protected override Dictionary<InputEventType, GameConditionType[]> EventReturnConditions => new()
		{
			{ InputEventType.Space, new[] { GameConditionType.IsTyping, GameConditionType.IsFreeCameraMode } },
			
			{
				InputEventType.Jump,
				new[]
				{
					GameConditionType.IsPaused,
					GameConditionType.IsTyping,
					GameConditionType.IsDied,
					GameConditionType.IsBuilding,
					GameConditionType.IsViewingUI,
					GameConditionType.IsFreeCameraMode
				}
			},
			{
				InputEventType.Click0,
				new[]
				{
					GameConditionType.IsMouseOnUI,
					// Tab 을 누르는 동안과 포인터 UI 가 열린 동안은 커서가 풀려 UI 를 누르는 데 쓰임. 월드 빈 곳 클릭은 공격 아님. 무기 자동 공격과는 무관
					GameConditionType.IsFreeCursorHeld,
					GameConditionType.IsPointerUIOpen,
					GameConditionType.IsTyping,
					GameConditionType.IsPaused,
					GameConditionType.IsDied,
					GameConditionType.IsBuilding,
					GameConditionType.IsFreeCameraMode,
					// 전체 화면 창 (ESC 메뉴, 설정) 의 빈 곳, 장면 전환, 투기장 관전 중 클릭은 공격 아님 (2026-11-21 클릭 공격 복구)
					GameConditionType.IsViewingUI,
					GameConditionType.IsInTransition,
					GameConditionType.IsSpectating
				}
			},
			{
				InputEventType.Click1,
				new[]
				{
					GameConditionType.IsMouseOnUI,
					GameConditionType.IsFreeCursorHeld,
					GameConditionType.IsPointerUIOpen,
					GameConditionType.IsTyping,
					GameConditionType.IsPaused,
					GameConditionType.IsDied,
					GameConditionType.IsBuilding,
					GameConditionType.IsFreeCameraMode,
					// 전체 화면 창 (ESC 메뉴, 설정) 의 빈 곳, 장면 전환, 투기장 관전 중 클릭은 공격 아님 (2026-11-21 클릭 공격 복구)
					GameConditionType.IsViewingUI,
					GameConditionType.IsInTransition,
					GameConditionType.IsSpectating
				}
			},
			{ InputEventType.ChangeMode, new[] { GameConditionType.IsTyping } },
			{ InputEventType.Barrage, new[] { GameConditionType.IsTyping, GameConditionType.IsPaused, GameConditionType.IsDied, GameConditionType.IsViewingUI, GameConditionType.IsInTransition } },
			{
				InputEventType.BuildModeToggle,
				new[]
				{
					GameConditionType.IsTyping,
					GameConditionType.IsPaused,
					GameConditionType.IsDied,
					// IsViewingUI 제외 — Tab 패턴과 동일. 빌드 모드는 플레이어 상태라
					// fullscreen UI 뒤에서도 G 로 해제 가능해야.
				}
			},
			{ InputEventType.Scroll, new[] { GameConditionType.IsTyping } },
			{ InputEventType.CameraPerspectiveToggle, new[] { GameConditionType.IsPaused, GameConditionType.IsTyping } },
			{ InputEventType.CameraViewCycle, new[] { GameConditionType.IsPaused, GameConditionType.IsTyping } },

			{
				InputEventType.Submit,
				new[]
				{
					GameConditionType.IsFreeCameraMode,
					GameConditionType.IsPaused,
					GameConditionType.IsTyping,
					GameConditionType.IsDied,
					GameConditionType.IsBuilding,
					GameConditionType.IsInTransition,
					GameConditionType.IsViewingUI
				}
			},
			{ InputEventType.Cancel, new[] { GameConditionType.IsTyping } },
			{ InputEventType.Status, new[] { GameConditionType.IsTyping } },
		};

		protected override Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions => new()
		{
			{
				InputAxisType.Move,
				new[]
				{
					GameConditionType.IsPaused,
					GameConditionType.IsTyping,
					GameConditionType.IsDied,
					GameConditionType.IsInTransition,
					GameConditionType.IsViewingUI,
					// TASK-WM-193 — 자유 카메라 모드 시 플레이어 이동 정지 (카메라 전용 축이 대신 활성).
					GameConditionType.IsFreeCameraMode
				}
			},
			{
				InputAxisType.CameraRotate,
				new[]
				{
					GameConditionType.IsPaused,
					GameConditionType.IsTyping,
					GameConditionType.IsDied,
					GameConditionType.IsInTransition,
					GameConditionType.IsViewingUI
				}
			},
			// TASK-WM-193 — 자유 카메라 전용 축. 자유 모드 무관(컨트롤러가 활성 판단) — UI/일시정지/타이핑만 게이트.
			{
				InputAxisType.CameraMove,
				new[] { GameConditionType.IsPaused, GameConditionType.IsTyping, GameConditionType.IsViewingUI }
			},
			{
				InputAxisType.CameraVertical,
				new[] { GameConditionType.IsPaused, GameConditionType.IsTyping, GameConditionType.IsViewingUI }
			},
			{
				InputAxisType.ScrollWheel,
				new[] { GameConditionType.IsPaused, GameConditionType.IsTyping, GameConditionType.IsViewingUI }
			},
			{
				InputAxisType.Look,
				new[]
				{
					GameConditionType.IsPaused,
					GameConditionType.IsTyping,
					GameConditionType.IsDied,
					GameConditionType.IsInTransition,
					GameConditionType.IsViewingUI,
					// 커서가 풀린 동안 마우스는 UI 를 가리킴. 시점이 같이 돌지 않게 (Tab 은 InputManager.UpdateLookInput 이 따로 막음)
					GameConditionType.IsPointerUIOpen
				}
			}
		};
	}
}