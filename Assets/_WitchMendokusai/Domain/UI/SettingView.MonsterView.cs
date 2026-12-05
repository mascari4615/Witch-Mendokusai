using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 몬스터 묶음. 표현 (3D 모델 또는 2D 픽셀). 값은 MonsterViewSettings
	// 3D 몸이 없는 몬스터는 어느 쪽이든 2D. 바꾸면 바로 적용 (나와 있는 몬스터도 그 자리에서 몸이 바뀜. MonsterObject)
	public partial class SettingView
	{
		private static readonly string[] MONSTER_FORM_NAMES = { "3D 모델", "2D 픽셀" };
		private const int MONSTER_FORM_INDEX_3D = 0;
		private const int MONSTER_FORM_INDEX_2D = 1;

		private void BuildMonsterViewSettings(VisualElement parent)
		{
			Label header = new Label("몬스터");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int formIndex = MonsterViewSettings.Use3D ? MONSTER_FORM_INDEX_3D : MONSTER_FORM_INDEX_2D;
			parent.Add(CreateStepSlider("몬스터 표현", MONSTER_FORM_NAMES.Length, formIndex, index => MONSTER_FORM_NAMES[index],
				index => MonsterViewSettings.Use3D = index == MONSTER_FORM_INDEX_3D, out Slider _, out Label _));

			parent.Add(CreatePlayerModelNote("바꾸면 바로 적용됩니다. 3D 모델이 아직 없는 몬스터는 2D 픽셀로 나옵니다."));
		}
	}
}
