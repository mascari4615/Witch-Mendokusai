using UnityEngine.InputSystem;

namespace WitchMendokusai
{
	// 한 프레임에 읽은 대화 진행 입력. 장치 접근은 InputManager 가, 판정은 DialogueAdvanceRule 이 맡음
	public readonly struct DialogueAdvanceReading
	{
		// Space, Enter
		public bool ConfirmKey { get; }
		// UI Submit (기본 F, 패드 확인)
		public bool Submit { get; }
		// 위 둘과 제외 키를 뺀 나머지 키
		public bool OtherKey { get; }
		// 마우스 왼쪽 또는 첫 손가락
		public bool Pointer { get; }

		public DialogueAdvanceReading(bool confirmKey, bool submit, bool otherKey, bool pointer)
		{
			ConfirmKey = confirmKey;
			Submit = submit;
			OtherKey = otherKey;
			Pointer = pointer;
		}
	}

	// 대화 진행 입력 정책. 값은 DialogueStageSettings 가 가짐
	public readonly struct DialogueAdvancePolicy
	{
		public bool AnyKey { get; }
		public bool Click { get; }

		public DialogueAdvancePolicy(bool anyKey, bool click)
		{
			AnyKey = anyKey;
			Click = click;
		}
	}

	// 대화 본문 넘기기 판정. 선택지가 떠 있으면 진행이 아니라 선택지 입력만 받으므로 항상 거짓
	public static class DialogueAdvanceRule
	{
		public static bool ShouldAdvance(in DialogueAdvanceReading reading, in DialogueAdvancePolicy policy, bool isChoosing)
		{
			if (isChoosing)
				return false;
			if (reading.ConfirmKey || reading.Submit)
				return true;
			if (policy.AnyKey && reading.OtherKey)
				return true;
			return policy.Click && reading.Pointer;
		}

		// 아무 키 진행에서 뺄 키. 이동, 시점, 취소, 대화 도구 (P 건너뛰기, O 자동, L 기록), 보조키, 개발 키
		public static bool IsAnyKeyExcluded(Key key)
		{
			switch (key)
			{
				case Key.W:
				case Key.A:
				case Key.S:
				case Key.D:
				case Key.UpArrow:
				case Key.DownArrow:
				case Key.LeftArrow:
				case Key.RightArrow:
				case Key.Q:
				case Key.E:
				case Key.X:
				case Key.P:
				case Key.O:
				case Key.L:
				case Key.Escape:
				case Key.Tab:
				case Key.LeftShift:
				case Key.RightShift:
				case Key.LeftCtrl:
				case Key.RightCtrl:
				case Key.LeftAlt:
				case Key.RightAlt:
				case Key.LeftMeta:
				case Key.RightMeta:
				case Key.ContextMenu:
				case Key.CapsLock:
				case Key.NumLock:
				case Key.ScrollLock:
				case Key.PrintScreen:
				case Key.Pause:
				case Key.Backquote:
					return true;
				default:
					return key >= Key.F1 && key <= Key.F12;
			}
		}
	}
}
