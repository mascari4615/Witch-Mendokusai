using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchMendokusai
{
	// 전역 UI 입력 장치 모드(마우스 / 키보드 / 게임패드) 실시간 감지 및 전환 알림
	public partial class InputManager : MonoBehaviour
	{
		private const float MOUSE_SWITCH_DELTA_SQR = 9f;
		private const float GAMEPAD_STICK_DEADZONE = 0.25f;

		public UIInputDeviceMode UIInputMode { get; private set; } = UIInputDeviceMode.Mouse;
		public event Action<UIInputDeviceMode> OnUIInputModeChanged = delegate { };

		private Vector2 lastUiMousePos;
		private bool hasLastUiMousePos;

		private void UpdateUIInputDeviceMode()
		{
			bool keyboardActive = IsKeyboardPressedThisFrame();
			bool gamepadActive = IsGamepadActiveThisFrame();
			bool mouseActive = IsMouseActiveThisFrame();

			UIInputDeviceMode next = ResolveNextUIInputMode(UIInputMode, keyboardActive, gamepadActive, mouseActive);
			if (next == UIInputMode)
				return;

			UIInputMode = next;
			OnUIInputModeChanged(UIInputMode);
		}

		// 마지막으로 입력이 들어온 장치로 UI 입력 모드 결정 (동시 입력 시 패드 > 키보드 > 마우스 우선)
		public static UIInputDeviceMode ResolveNextUIInputMode(UIInputDeviceMode current, bool keyboardActive, bool gamepadActive, bool mouseActive)
		{
			if (gamepadActive)
				return UIInputDeviceMode.Gamepad;
			if (keyboardActive)
				return UIInputDeviceMode.Keyboard;
			if (mouseActive)
				return UIInputDeviceMode.Mouse;
			return current;
		}

		private bool IsKeyboardPressedThisFrame()
		{
			Keyboard keyboard = Keyboard.current;
			return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
		}

		private bool IsMouseActiveThisFrame()
		{
			Mouse mouse = Mouse.current;
			if (mouse == null)
				return false;
			if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
				return true;
			Vector2 pos = mouse.position.ReadValue();
			if (hasLastUiMousePos == false)
			{
				lastUiMousePos = pos;
				hasLastUiMousePos = true;
				return false;
			}
			float distSqr = (pos - lastUiMousePos).sqrMagnitude;
			if (distSqr >= MOUSE_SWITCH_DELTA_SQR)
			{
				lastUiMousePos = pos;
				return true;
			}
			return false;
		}

		private static bool IsGamepadActiveThisFrame()
		{
			Gamepad gamepad = Gamepad.current;
			if (gamepad == null)
				return false;
			if (gamepad.leftStick.ReadValue().sqrMagnitude > GAMEPAD_STICK_DEADZONE * GAMEPAD_STICK_DEADZONE)
				return true;
			if (gamepad.rightStick.ReadValue().sqrMagnitude > GAMEPAD_STICK_DEADZONE * GAMEPAD_STICK_DEADZONE)
				return true;
			if (gamepad.dpad.ReadValue().sqrMagnitude > GAMEPAD_STICK_DEADZONE * GAMEPAD_STICK_DEADZONE)
				return true;
			return gamepad.buttonSouth.wasPressedThisFrame
				|| gamepad.buttonEast.wasPressedThisFrame
				|| gamepad.buttonWest.wasPressedThisFrame
				|| gamepad.buttonNorth.wasPressedThisFrame
				|| gamepad.leftShoulder.wasPressedThisFrame
				|| gamepad.rightShoulder.wasPressedThisFrame
				|| gamepad.startButton.wasPressedThisFrame
				|| gamepad.selectButton.wasPressedThisFrame;
		}
	}
}
