using UnityEngine;

namespace WitchMendokusai
{
	// CameraManager 의 시점 설정 (자유 시점, 고정 시점) 적용과 마우스 커서 잠금.
	// 커서 잠금의 소유자는 이 한 곳. 자유 시점일 때만 잠금, 자유 커서 (Tab 꾹) 를 누르는 동안과 포인터 UI 가 열린 동안은 해제 (판정 규칙 CursorLockRule)
	public partial class CameraManager
	{
		/// <summary> 부팅 때 저장된 시점을 읽어 적용. 이벤트는 내지 않음 (아직 아무도 안 들음) </summary>
		private void ApplySavedControlMode()
		{
			ControlMode = CameraViewSettings.ControlMode;
		}

		/// <summary> 설정창에서 시점을 바꿨을 때. 저장은 부르는 쪽이 CameraViewSettings 에 </summary>
		public void ApplyViewSetting(CameraControlMode mode)
		{
			// 훑기 시점은 조작 방식을 잠깐 빌린 상태. 끝날 때 되돌려줄 값만 바꿔 둠
			if (IsSweepView)
			{
				sweepReturnMode = mode;
				return;
			}
			SetControlMode(mode);
		}

		// 마우스가 시선인 화면인가. 자유 위치 카메라 (부감, 투기장, 개척) 는 시점 구동을 멈추고 마우스로 가리켜 고르는 판이라 잠그지 않음. 자유비행만 마우스가 시선
		private bool IsMouseLookView => IsFreePositionMode == false || CurrentContentMode == ContentCameraMode.FreeFly;

		private bool isCursorLockedForLook;

		private void UpdateCursorState()
		{
			bool lockCursor = inputManager != null
				&& CursorLockRule.ShouldLock(new CursorLockRule.Inputs
				{
					IsMouseLookControl = ControlMode == CameraControlMode.MouseLook,
					IsMouseLookView = IsMouseLookView,
					IsFreeCursorHeld = inputManager.IsFreeCursorHeld,
					IsTouchMode = inputManager.IsTouchMode,
					IsFocused = Application.isFocused,
					IsPointerUIOpen = GameConditionBridge.Get(GameConditionType.IsPointerUIOpen),
					IsPaused = GameConditionBridge.Get(GameConditionType.IsPaused),
					IsTyping = GameConditionBridge.Get(GameConditionType.IsTyping)
				});

			// 잠김은 마우스가 시선을 쥔 상태. 휠 줌의 허용 여부를 이 한 값으로 판정
			isCursorLockedForLook = lockCursor;
			CursorLockMode nextLock = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
			// 잠금이 바뀌는 프레임은 커서가 중앙으로 옮겨지며 큰 델타가 생김. 그 한 프레임의 시점 입력을 버림
			if (Cursor.lockState != nextLock)
				suppressLookFrame = true;
			Cursor.lockState = nextLock;
			Cursor.visible = lockCursor == false;
		}

		private static void ReleaseCursor()
		{
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}
	}
}
