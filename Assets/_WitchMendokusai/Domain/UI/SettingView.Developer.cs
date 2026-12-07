using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 개발자 묶음. 개발자 모드 (마스터) 는 개별 기능 목록을 보이게 하는 스위치이고, 기능은 목록에서 하나씩 켬 (DevContent, DevFeature)
	// 바꾸면 바로 적용 (DevContent 가 저장하고 판정이 달라지면 Changed 를 울림. 켜진 기능을 쓰는 화면들이 그 신호로 다시 맞춤)
	// 마스터를 켜는 순간 저장된 기능은 모두 꺼짐으로 시작. 명령줄이나 환경변수로 켜진 마스터와 기능은 토글을 잠가 둠 (DevContent.IsForcedByFlag, IsFeatureForcedByFlag)
	public partial class SettingView
	{
		private const string NOTE_CLASS = "wm-setting-note";

		private readonly Dictionary<DevFeature, Toggle> developerFeatureToggles = new();
		private Label developerForcedFeaturesNote;
		private VisualElement developerFeatureList;

		private void BuildDeveloperSettings(VisualElement parent)
		{
			Label header = new Label(WMLoc.UI("setting.dev.header"));
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			bool isForced = DevContent.IsForcedByFlag;
			Toggle toggle = null;
			toggle = CreateToggle(WMLoc.UI("setting.dev.mode"), isForced || DevContent.StoredChoice, isOn => isForced ? WMLoc.UI("setting.dev.forced") : DescribeOnOff(isOn),
				isOn => OnDeveloperModeChanged(toggle, isOn), parent);
			if (isForced)
			{
				toggle.SetEnabled(false);
				toggle.parent.AddToClassList(ROW_DISABLED_CLASS);
			}

			parent.Add(CreateNote(WMLoc.UI("setting.dev.note")));
			if (isForced)
				parent.Add(CreateNote(WMLoc.UIFormat("setting.dev.forced_master_format", DevContent.COMMAND_LINE_FLAG, DevContent.ENVIRONMENT_VARIABLE)));

			developerForcedFeaturesNote = CreateNote(DescribeForcedFeatures());
			parent.Add(developerForcedFeaturesNote);
			BuildDeveloperFeatureList(parent);
			RefreshDeveloperList(isForced || DevContent.StoredChoice);
		}

		private static Label CreateNote(string text)
		{
			Label note = new Label(text);
			note.AddToClassList(NOTE_CLASS);
			return note;
		}

		private void BuildDeveloperFeatureList(VisualElement parent)
		{
			developerFeatureToggles.Clear();
			developerFeatureList = new VisualElement();
			parent.Add(developerFeatureList);
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				DevFeature current = feature;
				bool isForced = DevContent.IsFeatureForcedByFlag(current);
				Toggle featureToggle = CreateToggle(DevFeatureInfo.GetDisplayName(current), isForced || DevContent.GetStoredFeature(current),
					isOn => DescribeFeatureState(current, isOn), isOn => OnDeveloperFeatureChanged(current, isOn), developerFeatureList);
				if (isForced)
				{
					featureToggle.SetEnabled(false);
					featureToggle.parent.AddToClassList(ROW_DISABLED_CLASS);
				}
				developerFeatureToggles[current] = featureToggle;
				developerFeatureList.Add(CreateNote(DevFeatureInfo.GetDescription(current)));
			}
		}

		private static string DescribeFeatureState(DevFeature feature, bool isOn)
			=> DevContent.IsFeatureForcedByFlag(feature) ? WMLoc.UI("setting.dev.forced") : DescribeOnOff(isOn);

		private static string DescribeForcedFeatures()
		{
			List<string> names = new();
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				if (DevContent.IsFeatureForcedByFlag(feature))
					names.Add(DevFeatureInfo.GetDisplayName(feature));
			}
			return names.Count == 0
				? string.Empty
				: WMLoc.UIFormat("setting.dev.forced_features_format", DevContent.COMMAND_LINE_FEATURES_PREFIX, DevContent.ENVIRONMENT_FEATURES_VARIABLE, string.Join(", ", names));
		}

		private void OnDeveloperFeatureChanged(DevFeature feature, bool isOn)
		{
			DevContent.SetStoredFeature(feature, isOn);
		}

		// 켤 때만 확인을 받음. 토글은 확인을 받을 때까지 꺼진 채로 되돌려 둠 (CreateToggle 이 콜백 뒤에 글자를 쓰므로 한 틱 미룸)
		private void OnDeveloperModeChanged(Toggle toggle, bool isOn)
		{
			if (isOn == false)
			{
				DevContent.StoredChoice = false;
				RefreshDeveloperList(false);
				return;
			}
			toggle.schedule.Execute(() => SyncToggle(toggle, false, DescribeOnOff));
			AskConfirm(WMLoc.UI("setting.dev.confirm_title"), WMLoc.UI("setting.dev.confirm_desc"), WMLoc.UI("setting.dev.confirm_accept"), () =>
			{
				// 개별을 먼저 꺼 둔 뒤 마스터를 켬. 반대로 하면 이전에 켜 둔 기능이 잠깐 켜졌다 꺼져 화면들이 두 번 다시 맞춤
				DevContent.ClearStoredFeatures();
				DevContent.StoredChoice = true;
				SyncToggle(toggle, true, DescribeOnOff);
				SyncDeveloperFeatureToggles();
				RefreshDeveloperList(true);
			});
		}

		private void SyncDeveloperFeatureToggles()
		{
			foreach (KeyValuePair<DevFeature, Toggle> pair in developerFeatureToggles)
			{
				DevFeature feature = pair.Key;
				SyncToggle(pair.Value, DevContent.IsFeatureForcedByFlag(feature) || DevContent.GetStoredFeature(feature), isOn => DescribeFeatureState(feature, isOn));
			}
		}

		// 기능 목록은 마스터가 켜져 있을 때만. 꺼져 있고 실행 옵션으로 켜진 기능이 있으면 그 안내만 보임
		private void RefreshDeveloperList(bool isMasterOn)
		{
			developerFeatureList.style.display = isMasterOn ? DisplayStyle.Flex : DisplayStyle.None;
			bool showForcedNote = isMasterOn == false && string.IsNullOrEmpty(developerForcedFeaturesNote.text) == false;
			developerForcedFeaturesNote.style.display = showForcedNote ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}
}
