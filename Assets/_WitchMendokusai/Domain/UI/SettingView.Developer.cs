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
		private const string DEVELOPER_FORCED_TEXT = "실행 옵션으로 켜짐";

		private readonly Dictionary<DevFeature, Toggle> developerFeatureToggles = new();
		private Label developerForcedFeaturesNote;
		private VisualElement developerFeatureList;

		private void BuildDeveloperSettings(VisualElement parent)
		{
			Label header = new Label("개발자");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			bool isForced = DevContent.IsForcedByFlag;
			Toggle toggle = null;
			toggle = CreateToggle("개발자 모드", isForced || DevContent.StoredChoice, isOn => isForced ? DEVELOPER_FORCED_TEXT : DescribeOnOff(isOn),
				isOn => OnDeveloperModeChanged(toggle, isOn), parent);
			if (isForced)
			{
				toggle.SetEnabled(false);
				toggle.parent.AddToClassList(ROW_DISABLED_CLASS);
			}

			parent.Add(CreateNote("켜면 아래 기능 목록이 나타납니다. 개발 중인 기능은 목록에서 하나씩 켜야 보입니다. 바꾸면 바로 적용됩니다."));
			if (isForced)
				parent.Add(CreateNote($"실행 옵션 ({DevContent.COMMAND_LINE_FLAG} 또는 {DevContent.ENVIRONMENT_VARIABLE}) 으로 켜져 있어 여기서 끌 수 없습니다."));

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
			=> DevContent.IsFeatureForcedByFlag(feature) ? DEVELOPER_FORCED_TEXT : DescribeOnOff(isOn);

		private static string DescribeForcedFeatures()
		{
			List<string> names = new();
			foreach (DevFeature feature in DevContent.AllFeatures)
			{
				if (DevContent.IsFeatureForcedByFlag(feature))
					names.Add(DevFeatureInfo.GetDisplayName(feature));
			}
			return names.Count == 0 ? string.Empty : $"실행 옵션 ({DevContent.COMMAND_LINE_FEATURES_PREFIX}이름 또는 {DevContent.ENVIRONMENT_FEATURES_VARIABLE}) 으로 켜진 기능: {string.Join(", ", names)}";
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
			AskConfirm("개발자 모드를 켤까요?", "개발 기능 목록이 나타나고, 켠 기능에 따라 세이브에 개발용 아이템이 남을 수 있습니다. 기능은 모두 꺼진 채로 시작합니다.", "켜기", () =>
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
