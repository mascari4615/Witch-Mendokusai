using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 실시간 미니 DPS 미터기 영구 토글 옵션 (기본 OFF)
	public static class LiveDpsMeterSettings
	{
		public const string PREFS_KEY = "WM_LIVE_DPS_METER_V1";

		public static bool IsEnabled(string prefsKey = PREFS_KEY)
			=> PlayerPrefs.GetInt(prefsKey, 0) == 1;

		public static void SetEnabled(bool enabled, string prefsKey = PREFS_KEY)
		{
			PlayerPrefs.SetInt(prefsKey, enabled ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	// 환경설정(ESC/일시정지) 탭의 생존 던전 HUD 및 피드백 옵션 묶음 (5A + 1)
	public partial class SettingView
	{
		private static readonly string[] POPUP_MODE_LABELS = { "끄기", "핵심만", "전체" };
		private static readonly string[] TOGGLE_LABELS = { "끄기", "켜기" };

		private void BuildSurvivalHudSettings(VisualElement parent)
		{
			Label header = new("전투 HUD 및 피드백");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int dpsIdx = LiveDpsMeterSettings.IsEnabled() ? 1 : 0;
			parent.Add(CreateStepSlider("실시간 미니 DPS 미터기", TOGGLE_LABELS.Length, dpsIdx, idx => TOGGLE_LABELS[idx], ChooseLiveDpsMeter, out Slider _, out Label _));

			int popupIdx = (int)CombatPopupTextSettings.Current();
			parent.Add(CreateStepSlider("전투 팝 텍스트", POPUP_MODE_LABELS.Length, popupIdx, idx => POPUP_MODE_LABELS[idx], ChooseCombatPopupMode, out Slider _, out Label _));

			Button quickRetryBtn = new(TriggerQuickRetryFromSettings) { text = "던전 즉석 재시작 (던전 중)" };
			quickRetryBtn.style.marginTop = 6;
			quickRetryBtn.SetEnabled(DungeonManagerBridge.IsDungeon);
			quickRetryBtn.RegisterCallback<AttachToPanelEvent>(_ => quickRetryBtn.SetEnabled(DungeonManagerBridge.IsDungeon));
			parent.Add(quickRetryBtn);
		}

		private void TriggerQuickRetryFromSettings()
		{
			if (DungeonManagerBridge.IsDungeon == false || DungeonManager.TryGetExistingInstance(out DungeonManager mgr) == false)
				return;
			UiSfx.Play(UiSfxEvent.Confirm);
			Close();
			mgr.QuickRetryDuringRun();
		}

		private void ChooseLiveDpsMeter(int index)
		{
			bool enabled = index > 0;
			LiveDpsMeterSettings.SetEnabled(enabled);
			UIDungeonRuntime runtime = Object.FindAnyObjectByType<UIDungeonRuntime>(FindObjectsInactive.Include);
			if (runtime != null)
				runtime.SetLiveDpsMeterVisible(enabled);
		}

		private void ChooseCombatPopupMode(int index)
		{
			int clamped = Mathf.Clamp(index, 0, POPUP_MODE_LABELS.Length - 1);
			CombatPopupTextSettings.Set((CombatPopupMode)clamped);
		}
	}
}
