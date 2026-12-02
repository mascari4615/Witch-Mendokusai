using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 커서 잠금 규칙. Tab 해방과 포인터 UI 가 열린 동안은 커서가 풀려 UI 를 누를 수 있어야 함 (사용자 2026-12-02)
	public class CursorLockRuleTests
	{
		private static CursorLockRule.Inputs Playing() => new()
		{
			IsMouseLookControl = true,
			IsMouseLookView = true,
			IsFocused = true
		};

		[Test]
		public void Playing_in_mouse_look_locks_the_cursor()
			=> Assert.IsTrue(CursorLockRule.ShouldLock(Playing()));

		[Test]
		public void Fixed_control_never_locks()
		{
			CursorLockRule.Inputs inputs = Playing();
			inputs.IsMouseLookControl = false;
			Assert.IsFalse(CursorLockRule.ShouldLock(inputs));
		}

		[Test]
		public void Free_position_view_never_locks()
		{
			CursorLockRule.Inputs inputs = Playing();
			inputs.IsMouseLookView = false;
			Assert.IsFalse(CursorLockRule.ShouldLock(inputs));
		}

		[Test]
		public void Holding_tab_releases_the_cursor()
		{
			CursorLockRule.Inputs inputs = Playing();
			inputs.IsFreeCursorHeld = true;
			Assert.IsFalse(CursorLockRule.ShouldLock(inputs));
		}

		// 전체화면이 아닌 창 (인벤토리, 개발 창, 솥 지도) 도 IsPointerUIOpen 으로 들어와 커서를 풂
		[Test]
		public void Open_pointer_ui_releases_the_cursor()
		{
			CursorLockRule.Inputs inputs = Playing();
			inputs.IsPointerUIOpen = true;
			Assert.IsFalse(CursorLockRule.ShouldLock(inputs));
		}

		[Test]
		public void Pause_typing_touch_and_lost_focus_release_the_cursor()
		{
			CursorLockRule.Inputs paused = Playing();
			paused.IsPaused = true;
			Assert.IsFalse(CursorLockRule.ShouldLock(paused));

			CursorLockRule.Inputs typing = Playing();
			typing.IsTyping = true;
			Assert.IsFalse(CursorLockRule.ShouldLock(typing));

			CursorLockRule.Inputs touch = Playing();
			touch.IsTouchMode = true;
			Assert.IsFalse(CursorLockRule.ShouldLock(touch));

			CursorLockRule.Inputs unfocused = Playing();
			unfocused.IsFocused = false;
			Assert.IsFalse(CursorLockRule.ShouldLock(unfocused));
		}
	}
}
