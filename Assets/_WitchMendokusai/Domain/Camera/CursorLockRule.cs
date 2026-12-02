namespace WitchMendokusai
{
	// 마우스 커서를 잠글지의 판정 규칙. CameraManager.UpdateCursorState 가 값을 모아 한 번 물음
	// 잠금은 마우스가 시선을 쥔 상태. 시선을 쥐는 시점이어도 아래가 하나라도 해당하면 풂
	//   Tab 누름 (자유 커서), 손가락 조작, 창 포커스 없음, 포인터 UI 열림 (UIManager.IsPointerUIOpen), 일시정지, 타이핑
	public static class CursorLockRule
	{
		public struct Inputs
		{
			// 조작 방식이 마우스 시선인지 (고정 시점과 구분)
			public bool IsMouseLookControl;
			// 지금 화면이 마우스 시선인 화면인지 (자유 위치 카메라는 마우스로 가리켜 고르는 판이라 아님)
			public bool IsMouseLookView;
			public bool IsFreeCursorHeld;
			public bool IsTouchMode;
			public bool IsFocused;
			public bool IsPointerUIOpen;
			public bool IsPaused;
			public bool IsTyping;
		}

		public static bool ShouldLock(Inputs inputs)
			=> inputs.IsMouseLookControl
				&& inputs.IsMouseLookView
				&& inputs.IsFreeCursorHeld == false
				&& inputs.IsTouchMode == false
				&& inputs.IsFocused
				&& inputs.IsPointerUIOpen == false
				&& inputs.IsPaused == false
				&& inputs.IsTyping == false;
	}
}
