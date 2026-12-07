using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 TPS 시점 묶음: 어깨 방향, 어깨 오프셋 크기. 시점 고르기는 SettingView.Camera. 값은 CombatViewSettings, 바꾸면 카메라가 바로 반영.
	// 부르는 곳은 환경설정 탭을 짓는 BuildExtraSettings 한 줄 (BuildCombatViewSettings(content))
	public partial class SettingView
	{
		private static readonly ShoulderSide[] SHOULDER_SIDE_CHOICES = { ShoulderSide.Center, ShoulderSide.Right, ShoulderSide.Left };
		private static readonly string[] SHOULDER_SIDE_KEYS = { "setting.combat_view.side_center", "setting.combat_view.side_right", "setting.combat_view.side_left" };
		private static readonly string[] SHOULDER_OFFSET_KEYS = { "setting.combat_view.offset_small", "setting.combat_view.offset_medium", "setting.combat_view.offset_large" };

		private Slider shoulderOffsetSlider;

		// 첫 요소는 머리글이어야 함 (BuildSections). 폰과 손가락 조작은 전투 시야가 없어 통째로 안 짓음
		private void BuildCombatViewSettings(VisualElement parent)
		{
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				return;

			Label header = new Label(WMLoc.UI("setting.combat_view.header"));
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int sideIndex = System.Array.IndexOf(SHOULDER_SIDE_CHOICES, CombatViewSettings.Side);
			parent.Add(CreateStepSlider(WMLoc.UI("setting.combat_view.side"), SHOULDER_SIDE_CHOICES.Length, sideIndex, index => WMLoc.UI(SHOULDER_SIDE_KEYS[index]), ChooseShoulderSide, out Slider _, out Label _));

			parent.Add(CreateStepSlider(WMLoc.UI("setting.combat_view.offset"), CombatViewSettings.OFFSET_STEP_COUNT, CombatViewSettings.OffsetStep, index => WMLoc.UI(SHOULDER_OFFSET_KEYS[index]), ChooseShoulderOffset, out shoulderOffsetSlider, out Label _));
			// 중앙이면 오프셋이 쓰이지 않아 끔
			shoulderOffsetSlider.SetEnabled(CombatViewSettings.Side != ShoulderSide.Center);

			Label sideNote = new Label(WMLoc.UI("setting.combat_view.side_note"));
			sideNote.AddToClassList("wm-setting-note");
			parent.Add(sideNote);
		}

		// 저장하면 CombatViewSettings.Changed 로 카메라가 바로 읽음
		private void ChooseShoulderSide(int index)
		{
			ShoulderSide side = SHOULDER_SIDE_CHOICES[index];
			CombatViewSettings.Side = side;
			shoulderOffsetSlider.SetEnabled(side != ShoulderSide.Center);
		}

		private void ChooseShoulderOffset(int index) => CombatViewSettings.OffsetStep = index;
	}
}
