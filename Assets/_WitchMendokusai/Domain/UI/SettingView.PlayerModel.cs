using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 캐릭터 묶음. 표현 (3D 모델 또는 2D 픽셀) 은 항상, 3D 모델 고르기는 개발 모드에서만. 값은 PlayerAvatarSettings, 모델 목록은 PlayerAvatarModels
	// 바꾼 값은 다음 플레이어 생성부터 적용. 지금 플레이 중인 캐릭터는 그대로
	public partial class SettingView
	{
		private static readonly string[] AVATAR_FORM_NAMES = { "3D 모델", "2D 픽셀" };
		private const int AVATAR_FORM_INDEX_3D = 0;
		private const int AVATAR_FORM_INDEX_2D = 1;

		private void BuildPlayerModelSettings(VisualElement parent)
		{
			Label header = new Label("캐릭터");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int formIndex = PlayerAvatarSettings.Use3D ? AVATAR_FORM_INDEX_3D : AVATAR_FORM_INDEX_2D;
			parent.Add(CreateStepSlider("캐릭터 표현", AVATAR_FORM_NAMES.Length, formIndex, index => AVATAR_FORM_NAMES[index],
				index => PlayerAvatarSettings.Use3D = index == AVATAR_FORM_INDEX_3D, out Slider _, out Label _));

			// 모델 고르기는 개발자 설정. 개발 모드는 첫 읽기에서 고정되니 창을 짓는 때 한 번 보면 됨
			if (DevContent.IsEnabled(DevFeature.PlayerModels))
			{
				PlayerAvatarModels avatarModels = PlayerAvatarModels.Load();
				IReadOnlyList<PlayerAvatarModels.Entry> models = avatarModels.Entries;
				int modelIndex = avatarModels.ResolveIndex(true, PlayerAvatarSettings.ModelId);
				parent.Add(CreateStepSlider("3D 모델 (개발자)", models.Count, modelIndex, index => models[index].DisplayName,
					index => PlayerAvatarSettings.ModelId = models[index].Id, out Slider _, out Label _));
			}

			parent.Add(CreatePlayerModelNote("바꾼 뒤 다음 플레이어가 만들어질 때부터 적용됩니다 (던전 입장, 로비 이동 등). 지금 플레이 중인 캐릭터는 그대로입니다."));
		}

		private static Label CreatePlayerModelNote(string text)
		{
			Label note = new Label(text);
			note.AddToClassList("wm-setting-note");
			return note;
		}
	}
}
