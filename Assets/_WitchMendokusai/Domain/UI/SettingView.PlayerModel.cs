using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 캐릭터 묶음. 표현 (3D 모델 또는 2D 픽셀) 은 항상, 3D 모델 고르기는 개발 기능 PlayerModels 가 켜져 있을 때만 (켜고 끄면 바로 보이거나 숨음). 값은 PlayerAvatarSettings, 모델 목록은 PlayerAvatarModels
	// 바꾸면 바로 적용. 지금 플레이 중인 캐릭터도 그 자리에서 모습이 바뀜 (PlayerObject)
	public partial class SettingView
	{
		private static readonly string[] AVATAR_FORM_KEYS = { "setting.avatar.form_3d", "setting.avatar.form_2d" };
		private const int AVATAR_FORM_INDEX_3D = 0;
		private const int AVATAR_FORM_INDEX_2D = 1;

		// 개발자 전용 줄이라 번역 표에 안 올림
		private const string FOLLOW_DOLL_LABEL = "인형 따라";

		private VisualElement playerModelRow;

		// 개발 기능 PlayerModels 를 켜고 끌 때 (DevContent.Changed) 모델 고르기 줄을 보이거나 숨김
		private void RefreshPlayerModelRow()
		{
			if (playerModelRow != null)
				playerModelRow.style.display = DevContent.IsEnabled(DevFeature.PlayerModels) ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void BuildPlayerModelSettings(VisualElement parent)
		{
			Label header = new Label(WMLoc.UI("setting.avatar.header"));
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int formIndex = PlayerAvatarSettings.Use3D ? AVATAR_FORM_INDEX_3D : AVATAR_FORM_INDEX_2D;
			parent.Add(CreateStepSlider(WMLoc.UI("setting.avatar.form"), AVATAR_FORM_KEYS.Length, formIndex, index => WMLoc.UI(AVATAR_FORM_KEYS[index]),
				index => PlayerAvatarSettings.Use3D = index == AVATAR_FORM_INDEX_3D, out Slider _, out Label _));

			// 모델 고르기는 개발자 설정. 줄은 늘 만들어 두고 보임만 개발 기능에 맞춤
			PlayerAvatarModels avatarModels = PlayerAvatarModels.Load();
			IReadOnlyList<PlayerAvatarModels.Entry> models = avatarModels.Entries;
			// 첫 칸은 조작 인형을 따름
			int modelIndex = avatarModels.IndexOf(PlayerAvatarSettings.ModelId) + 1;
			playerModelRow = CreateStepSlider(WMLoc.UI("setting.avatar.model_dev"), models.Count + 1, modelIndex, index => index == 0 ? FOLLOW_DOLL_LABEL : models[index - 1].DisplayName,
				index => PlayerAvatarSettings.ModelId = index == 0 ? string.Empty : models[index - 1].Id, out Slider _, out Label _);
			parent.Add(playerModelRow);
			RefreshPlayerModelRow();

			parent.Add(CreatePlayerModelNote(WMLoc.UI("setting.avatar.note")));
		}

		private static Label CreatePlayerModelNote(string text)
		{
			Label note = new Label(text);
			note.AddToClassList("wm-setting-note");
			return note;
		}
	}
}
