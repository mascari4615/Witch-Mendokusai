using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 에디터에서 개발 기능 (DevFeature) 을 하나씩 켜고 끄는 메뉴. 설정창 기능 토글과 같은 PlayerPrefs 키 (WM.Dev.Feature.이름)
	// 값은 Play 시작 때 고정되므로 바꾼 뒤 Play 를 다시 시작해야 적용. 마스터 (WM/Dev/Dev Mode - Toggle) 가 꺼져 있으면 켜도 동작하지 않음
	// MenuItem 은 상수 경로만 받아 기능마다 한 쌍씩 둠. 새 DevFeature 를 넣으면 한 쌍을 추가 (시험이 빠진 항목을 잡음)
	public static class DevFeatureMenu
	{
		public const string FEATURES_MENU = "WM/Dev/Features/";

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DevWindow))]
		private static void ToggleDevWindow() => Toggle(DevFeature.DevWindow);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DevWindow), true)]
		private static bool ValidateDevWindow() => ValidateChecked(DevFeature.DevWindow);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.Multiplayer))]
		private static void ToggleMultiplayer() => Toggle(DevFeature.Multiplayer);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.Multiplayer), true)]
		private static bool ValidateMultiplayer() => ValidateChecked(DevFeature.Multiplayer);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.SequenceLibrary))]
		private static void ToggleSequenceLibrary() => Toggle(DevFeature.SequenceLibrary);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.SequenceLibrary), true)]
		private static bool ValidateSequenceLibrary() => ValidateChecked(DevFeature.SequenceLibrary);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DevStages))]
		private static void ToggleDevStages() => Toggle(DevFeature.DevStages);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DevStages), true)]
		private static bool ValidateDevStages() => ValidateChecked(DevFeature.DevStages);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DiscoveryDev))]
		private static void ToggleDiscoveryDev() => Toggle(DevFeature.DiscoveryDev);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.DiscoveryDev), true)]
		private static bool ValidateDiscoveryDev() => ValidateChecked(DevFeature.DiscoveryDev);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.MagicBookSpells))]
		private static void ToggleMagicBookSpells() => Toggle(DevFeature.MagicBookSpells);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.MagicBookSpells), true)]
		private static bool ValidateMagicBookSpells() => ValidateChecked(DevFeature.MagicBookSpells);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.ScrollDrop))]
		private static void ToggleScrollDrop() => Toggle(DevFeature.ScrollDrop);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.ScrollDrop), true)]
		private static bool ValidateScrollDrop() => ValidateChecked(DevFeature.ScrollDrop);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.PlayerModels))]
		private static void TogglePlayerModels() => Toggle(DevFeature.PlayerModels);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.PlayerModels), true)]
		private static bool ValidatePlayerModels() => ValidateChecked(DevFeature.PlayerModels);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.HotbarKeys))]
		private static void ToggleHotbarKeys() => Toggle(DevFeature.HotbarKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.HotbarKeys), true)]
		private static bool ValidateHotbarKeys() => ValidateChecked(DevFeature.HotbarKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.BuildKeys))]
		private static void ToggleBuildKeys() => Toggle(DevFeature.BuildKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.BuildKeys), true)]
		private static bool ValidateBuildKeys() => ValidateChecked(DevFeature.BuildKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.ViewKeys))]
		private static void ToggleViewKeys() => Toggle(DevFeature.ViewKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.ViewKeys), true)]
		private static bool ValidateViewKeys() => ValidateChecked(DevFeature.ViewKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.AimToggleKeys))]
		private static void ToggleAimToggleKeys() => Toggle(DevFeature.AimToggleKeys);

		[MenuItem(FEATURES_MENU + nameof(DevFeature.AimToggleKeys), true)]
		private static bool ValidateAimToggleKeys() => ValidateChecked(DevFeature.AimToggleKeys);

		private static void Toggle(DevFeature feature)
		{
			bool next = DevContent.GetStoredFeature(feature) == false;
			DevContent.SetStoredFeature(feature, next);
			string masterNote = DevContent.StoredChoice ? string.Empty : " (개발자 모드가 꺼져 있어 켜도 동작하지 않음. WM/Dev/Dev Mode - Toggle)";
			Debug.Log($"[DEV] 에디터 개발 기능 {feature} 저장값 {(next ? "ON" : "OFF")} (Play 를 다시 시작하면 적용){masterNote}");
		}

		private static bool ValidateChecked(DevFeature feature)
		{
			Menu.SetChecked(FEATURES_MENU + feature, DevContent.GetStoredFeature(feature));
			return true;
		}
	}
}
