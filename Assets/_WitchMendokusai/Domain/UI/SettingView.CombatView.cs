using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 TPS 시점 묶음: 어깨 방향, 어깨 오프셋 크기. 시점 고르기는 SettingView.Camera. 값은 CombatViewSettings, 바꾸면 카메라가 바로 반영.
	// 부르는 곳은 환경설정 탭을 짓는 BuildExtraSettings 한 줄 (BuildCombatViewSettings(content))
	public partial class SettingView
	{
		private static readonly ShoulderSide[] SHOULDER_SIDE_CHOICES = { ShoulderSide.Center, ShoulderSide.Right, ShoulderSide.Left };
		private static readonly string[] SHOULDER_SIDE_NAMES = { "중앙", "오른쪽", "왼쪽" };
		private static readonly string[] SHOULDER_OFFSET_NAMES = { "작게", "보통", "크게" };

		private Slider shoulderOffsetSlider;

		// 첫 요소는 머리글이어야 함 (BuildSections). 폰과 손가락 조작은 전투 시야가 없어 통째로 안 짓음
		private void BuildCombatViewSettings(VisualElement parent)
		{
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				return;

			Label header = new Label("TPS 시점");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int sideIndex = System.Array.IndexOf(SHOULDER_SIDE_CHOICES, CombatViewSettings.Side);
			parent.Add(CreateStepSlider("어깨 방향", SHOULDER_SIDE_CHOICES.Length, sideIndex, index => SHOULDER_SIDE_NAMES[index], ChooseShoulderSide, out Slider _, out Label _));

			parent.Add(CreateStepSlider("어깨 오프셋", CombatViewSettings.OFFSET_STEP_COUNT, CombatViewSettings.OffsetStep, index => SHOULDER_OFFSET_NAMES[index], ChooseShoulderOffset, out shoulderOffsetSlider, out Label _));
			// 중앙이면 오프셋이 쓰이지 않아 끔
			shoulderOffsetSlider.SetEnabled(CombatViewSettings.Side != ShoulderSide.Center);

			Label sideNote = new Label("카메라가 캐릭터의 어느 쪽 어깨 위에 놓일지 고릅니다. 중앙이면 캐릭터 바로 뒤입니다.");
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
