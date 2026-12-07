using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 설정 창 언어 선택 줄과 실시간 재구축. 1단계 동안 반쪽 영어 노출 방지를 위해 개발 기능(DevFeature.Language)에서만 언어 줄 노출
	public partial class SettingView
	{
		private Slider languageSlider;
		private Label languageValue;
		private bool isRebuildingLanguage;
		private bool isLanguageSectionBuilt;

		private void SubscribeLanguage()
		{
			LanguageSettings.OnLanguageChanged -= OnLanguageChanged;
			LanguageSettings.OnLanguageChanged += OnLanguageChanged;
			DevContent.Changed -= OnDevContentChangedForLanguage;
			DevContent.Changed += OnDevContentChangedForLanguage;
		}

		private void UnsubscribeLanguage()
		{
			LanguageSettings.OnLanguageChanged -= OnLanguageChanged;
			DevContent.Changed -= OnDevContentChangedForLanguage;
		}

		private void OnDevContentChangedForLanguage()
		{
			if (isLanguageSectionBuilt != DevContent.IsEnabled(DevFeature.Language))
				OnLanguageChanged();
		}

		private void BuildLanguageSection(VisualElement content)
		{
			languageSlider = null;
			languageValue = null;
			isLanguageSectionBuilt = DevContent.IsEnabled(DevFeature.Language);
			if (isLanguageSectionBuilt == false)
				return;

			Label languageHeader = new Label(WMLoc.UI("setting.general.header_language"));
			languageHeader.AddToClassList("wm-setting-header");
			content.Add(languageHeader);

			VisualElement row = CreateStepSlider(
				WMLoc.UI("setting.general.language"),
				LanguageSettings.CHOICE_COUNT,
				LanguageSettings.ChoiceIndex,
				LanguageSettings.GetDisplayLabel,
				OnLanguageChoiceSelected,
				out languageSlider,
				out languageValue);
			content.Add(row);
		}

		private void OnLanguageChoiceSelected(int choiceIndex)
		{
			LanguageSettings.ChoiceIndex = choiceIndex;
		}

		private void SyncLanguageRow()
		{
			if (languageSlider == null || languageValue == null)
				return;

			int index = LanguageSettings.ChoiceIndex;
			languageSlider.SetValueWithoutNotify(index);
			languageValue.text = LanguageSettings.GetDisplayLabel(index);
		}

		private void OnLanguageChanged()
		{
			if (isRebuildingLanguage || safeContent == null || stage == null)
				return;

			isRebuildingLanguage = true;
			try
			{
				string savedTab = currentTabKey ?? TAB_KEY_GENERAL;
				int savedPage = currentPages.TryGetValue(savedTab, out int pageIndex) ? pageIndex : 0;

				if (IsConfirmOpen)
					CancelConfirm();
				inputManager?.CancelRebind();
				KeybindRegistry.OnChanged -= RefreshKeyRows;

				tabContents.Clear();
				tabButtons.Clear();
				tabOrder.Clear();
				sideGroups.Clear();
				sectionPages.Clear();
				currentPages.Clear();
				keyButtons.Clear();
				keyResetButtons.Clear();
				developerFeatureToggles.Clear();
				firstCreditGroup = null;
				currentTabKey = null;
				appliedFitScale = float.NaN;
				appliedFitLeft = float.NaN;
				appliedFitTop = float.NaN;

				selectFrame?.RemoveFromHierarchy();
				safeContent.Clear();

				BuildUI();
				BuildConfirm();

				if (tabContents.ContainsKey(savedTab))
					SwitchTab(savedTab);
				if (sectionPages.TryGetValue(savedTab, out List<VisualElement> pages) && savedPage > 0 && savedPage < pages.Count)
					SelectPage(savedTab, savedPage, false);

				if (IsOpen)
				{
					SyncToggle(fpsDisplayToggle, UIFPS.IsVisible, DescribeOnOff);
					SyncDisplayRows();
					SyncLanguageRow();
					SyncClearData();

					VisualElement focusTarget = languageSlider != null && savedTab == TAB_KEY_GENERAL
						? languageSlider
						: masterVolume;
					focusTarget?.schedule.Execute(() =>
					{
						focusTarget.Focus();
						MoveFrameTo(focusTarget);
					});
				}
			}
			finally
			{
				isRebuildingLanguage = false;
			}
		}
	}
}
