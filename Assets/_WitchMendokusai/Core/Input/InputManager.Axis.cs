using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace WitchMendokusai
{
	// InputManager 의 이동과 카메라 입력 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 InputManager.cs 를 본다.
	public partial class InputManager : MonoBehaviour
	{
		public Vector2 MoveInput { get; private set; }
		// 키로 창 칸을 고르는 동안 방향 키가 캐릭터를 움직이지 않게 막음
		public bool IsMoveSuppressed { get; set; }
		// 방향 키를 메뉴가 쓰는 동안 (카메라 퀵 메뉴). 캐릭터는 안 움직이고 RawMoveInput 만 읽힘. IsMoveSuppressed 는 창 이동이 따로 쥐므로 겹치지 않게 분리
		public bool IsMoveCaptured { get; set; }
		// 막기 전 방향 키 값 (WASD, 스틱). 메뉴가 칸을 고르는 데 읽음
		public Vector2 RawMoveInput { get; private set; }
		public float CameraRotateInput { get; private set; }
		// TASK-WM-163 — MouseLook 모드 시야 회전용 마우스 델타 (픽셀/프레임).
		// 캡슐화 경계(InputManager) 내부에서 Mouse.current 직접 read — UpdateMoveInput 패턴과 동일.
		public Vector2 LookDelta { get; private set; }
		// TASK-WM-193 — 자유 위치 카메라 전용 축 (플레이어 Move/Jump 와 분리).
		public Vector2 CameraMoveInput { get; private set; }
		public float CameraVerticalInput { get; private set; }
		public float ScrollWheelDelta { get; private set; }
		// 자유 카메라 가속 (Ctrl) — 캐릭터 sprint 와 동일 키 직관.
		public bool IsCameraBoost { get; private set; }
		// TASK-WM-203 — 줌 보조키 (Ctrl). 휠은 시점 조작과 겹치므로 보조키를 요구한다.
		// 게임 컴포넌트가 Keyboard.current 를 직접 읽지 않도록 여기(캡슐화 경계)서만 만진다.
		public bool IsZoomModifierHeld => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

		// 자유 커서 (Tab 꾹): 누르는 동안 시점이 안 돌고 마우스가 풀려 UI 를 누를 수 있음. 다른 서브컬처 게임의 커서 해제 키와 같은 쓰임.
		// 사건 (Started, Canceled) 이 아니라 누름 상태를 직접 읽음. Alt+Tab 으로 포커스를 잃으면 뗌 사건이 안 올 수 있어서.
		// 읽는 대상은 키가 아니라 CameraControlModeToggle 액션이라 키 재설정을 따라감. 같은 액션을 상점, 집 패널이 탭 넘기기로 빌려 쓰므로 액션과 사건은 그대로 둠
		// 폰 조작에는 없음 (잠글 커서가 없음)
		public bool IsFreeCursorHeld => IsTouchMode == false && GetFreeCursorAction().IsPressed();

		private InputAction freeCursorAction;

		private InputAction GetFreeCursorAction()
			=> freeCursorAction ??= inputActionAsset[$"{InputMapType.UI}/{InputEventType.CameraControlModeToggle}"];

		private void UpdateMoveInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.Move, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				MoveInput = Vector2.zero;
				RawMoveInput = Vector2.zero;
				return;
			}

			Vector2 deviceInput = inputActionAsset["Player/Move"].ReadValue<Vector2>();
			Vector2 touchInput = new(JoystickBridge.GetX(), JoystickBridge.GetY());
			RawMoveInput = Vector2.ClampMagnitude(deviceInput.sqrMagnitude >= touchInput.sqrMagnitude ? deviceInput : touchInput, 1f);
			MoveInput = IsMoveSuppressed || IsMoveCaptured ? Vector2.zero : RawMoveInput;
		}

		private void UpdateCameraRotateInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.CameraRotate, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				CameraRotateInput = 0f;
				return;
			}

			Keyboard kb = Keyboard.current;
			if (kb == null)
			{
				CameraRotateInput = 0f;
				return;
			}

			float rotate = 0f;
			if (kb.qKey.isPressed) rotate += 1f;
			if (kb.eKey.isPressed) rotate -= 1f;
			CameraRotateInput = rotate;
		}

		private void UpdateLookInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.Look, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				LookDelta = Vector2.zero;
				return;
			}

			// 자유 커서를 누르는 동안은 마우스가 UI 를 가리키는 데 쓰임. 시점을 쓰는 쪽 (CameraManager, 자유비행) 이 각자 막지 않게 여기서 0
			if (IsFreeCursorHeld)
			{
				LookDelta = Vector2.zero;
				return;
			}

			// TASK-WM-200 — 손가락에선 「화면 어디를 끌면 시점인가」를 화면 조작 UI 가 정한다.
			// 여기서 raw 끌기를 그대로 쓰면 조이스틱을 움직일 때마다 시점이 함께 돌아간다.
			LookDelta = IsTouchMode ? LookBridge.GetDelta() : pointer.LookDelta;
		}

		// TASK-WM-193 — 자유 위치 카메라 평면 이동 (WASD). 플레이어 Move 와 같은 물리 키지만 별도 축 —
		// 자유 카메라 모드에서 Move 는 차단(플레이어 정지)되고 이 축만 컨트롤러가 소비.
		private void UpdateCameraMoveInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.CameraMove, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				CameraMoveInput = Vector2.zero;
				return;
			}

			Keyboard kb = Keyboard.current;
			float h = 0f;
			float v = 0f;
			if (kb != null)
			{
				if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
				if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
				if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
				if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
			}

			CameraMoveInput = new Vector2(h, v).normalized;
		}

		// TASK-WM-193 — 자유비행 상하 이동 (Space=상승 / Shift=하강).
		private void UpdateCameraVerticalInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.CameraVertical, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				CameraVerticalInput = 0f;
				return;
			}

			Keyboard kb = Keyboard.current;
			float v = 0f;
			if (kb != null)
			{
				if (kb.spaceKey.isPressed) v += 1f;
				if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) v -= 1f;
			}

			CameraVerticalInput = v;
		}

		// TASK-WM-193 — 부감 높이 줌 (스크롤 휠 델타). 자유 카메라 컨트롤러가 소비.
		private void UpdateScrollWheelInput()
		{
			if (CurrentInputStrategy != null &&
				CurrentInputStrategy.TryGetAxisReturnConditions(InputAxisType.ScrollWheel, out GameConditionType[] conditions) &&
				GameConditionBridge.IsGameConditionAny(conditions))
			{
				ScrollWheelDelta = 0f;
				return;
			}

			// 손가락에선 오므리기가 곧 휠이다 — 부르는 쪽(부감 줌)은 어느 쪽인지 알 필요가 없다.
			ScrollWheelDelta = pointer.ZoomDelta;
		}

		// TASK-WM-193 — 자유 카메라 가속 (Ctrl). 캐릭터 sprint(ctrl) 와 동일 키라 직관적.
		private void UpdateCameraBoost()
		{
			Keyboard kb = Keyboard.current;
			IsCameraBoost = kb != null && kb.ctrlKey.isPressed;
		}
	}
}
