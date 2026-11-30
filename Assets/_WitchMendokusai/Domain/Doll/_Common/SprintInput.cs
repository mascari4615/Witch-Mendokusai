using UnityEngine;

namespace WitchMendokusai
{
	public struct SprintInput
	{
		private const string TOGGLE_KEY = "WM.Input.SprintToggle";

		public static bool ToggleEnabled
		{
			get => PlayerPrefs.GetInt(TOGGLE_KEY, 1) == 1;
			set => PlayerPrefs.SetInt(TOGGLE_KEY, value ? 1 : 0);
		}

		private bool isHeld;
		private bool togglePending;
		private bool isLatched;

		public void SetPressed(bool pressed)
		{
			if (pressed && isHeld == false)
				togglePending = togglePending == false;
			isHeld = pressed;
		}

		public bool Update(bool toggleEnabled, bool moving)
		{
			if (moving == false || toggleEnabled == false)
				isLatched = false;
			else if (togglePending)
				isLatched = !isLatched;

			togglePending = false;
			return moving && (toggleEnabled ? isLatched : isHeld);
		}
	}
}
