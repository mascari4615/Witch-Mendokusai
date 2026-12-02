using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 에디터에서 개발 모드 (DevContent) 를 켜고 끄는 메뉴. 설정창 토글과 같은 PlayerPrefs 키
	// 값은 Play 시작 때 고정되므로 켜고 끈 뒤 Play 를 다시 시작해야 적용
	public static class DevModeMenu
	{
		private const string TOGGLE_MENU_PATH = "WM/Dev/Dev Mode - Toggle";

		[MenuItem("WM/Dev/Dev Mode - Toggle")]
		private static void Toggle()
		{
			bool next = DevContent.StoredChoice == false;
			DevContent.StoredChoice = next;
			Debug.Log($"[DEV] 에디터 개발 모드 저장값 = {(next ? "ON" : "OFF")} (Play 를 다시 시작하면 적용)");
		}

		[MenuItem("WM/Dev/Dev Mode - Toggle", true)]
		private static bool ValidateToggle()
		{
			Menu.SetChecked(TOGGLE_MENU_PATH, DevContent.StoredChoice);
			return true;
		}
	}
}
