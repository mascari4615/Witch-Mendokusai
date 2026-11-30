using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	public class SprintInputTest
	{
		[Test]
		public void Toggle_releases_on_stop_and_does_not_resume_on_movement()
		{
			SprintInput input = new();
			input.SetPressed(true);
			input.SetPressed(false);
			Assert.IsTrue(input.Update(toggleEnabled: true, moving: true));
			Assert.IsFalse(input.Update(toggleEnabled: true, moving: false));
			Assert.IsFalse(input.Update(toggleEnabled: true, moving: true));
		}

		[Test]
		public void Second_press_turns_toggle_off_while_moving()
		{
			SprintInput input = new();
			input.SetPressed(true);
			Assert.IsTrue(input.Update(toggleEnabled: true, moving: true));
			input.SetPressed(false);
			Assert.IsTrue(input.Update(toggleEnabled: true, moving: true));
			input.SetPressed(true);
			Assert.IsFalse(input.Update(toggleEnabled: true, moving: true));
		}

		[Test]
		public void Press_while_stopped_does_not_arm_toggle()
		{
			SprintInput input = new();
			input.SetPressed(true);
			Assert.IsFalse(input.Update(toggleEnabled: true, moving: false));
			Assert.IsFalse(input.Update(toggleEnabled: true, moving: true));
		}

		[Test]
		public void Hold_mode_ends_on_release()
		{
			SprintInput input = new();
			input.SetPressed(true);
			Assert.IsTrue(input.Update(toggleEnabled: false, moving: true));
			input.SetPressed(false);
			Assert.IsFalse(input.Update(toggleEnabled: false, moving: true));
		}
	}
}
