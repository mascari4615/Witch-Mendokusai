using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 전투 시야 묶음: 스타일 (어깨 너머, 쿼터뷰), 어깨 방향, 어깨 오프셋 크기. 값은 CombatViewSettings, 바꾸면 카메라가 바로 반영.
	// 부르는 곳은 환경설정 탭을 짓는 BuildExtraSettings 한 줄 (BuildCombatViewSettings(content))
	public partial class SettingView
	{
		private static readonly CombatViewStyle[] COMBAT_VIEW_STYLE_CHOICES = { CombatViewStyle.Shoulder, CombatViewStyle.Quarter };
		private static readonly string[] COMBAT_VIEW_STYLE_NAMES = { "어깨 너머", "쿼터뷰 (40도)" };
		private static readonly string[] COMBAT_VIEW_STYLE_NOTES =
		{
			"캐릭터 어깨 너머로 자유롭게 둘러보고 화면 중앙을 겨눕니다. 자유 시점일 때만 적용됩니다.",
			"원래 시점 (위에서 내려다봄) 그대로입니다.",
		};

		private static readonly ShoulderEngage[] SHOULDER_ENGAGE_CHOICES = { ShoulderEngage.InCombat, ShoulderEngage.HoldAttack, ShoulderEngage.Always };
		private static readonly string[] SHOULDER_ENGAGE_NAMES = { "전투 중", "전투 중 좌클릭 누름", "늘" };

		private static readonly ShoulderSide[] SHOULDER_SIDE_CHOICES = { ShoulderSide.Center, ShoulderSide.Right, ShoulderSide.Left };
		private static readonly string[] SHOULDER_SIDE_NAMES = { "중앙", "오른쪽", "왼쪽" };
		private static readonly string[] SHOULDER_OFFSET_NAMES = { "작게", "보통", "크게" };

		private Label combatViewNote;
		private Slider shoulderOffsetSlider;

		// 첫 요소는 머리글이어야 함 (BuildSections). 폰과 손가락 조작은 전투 시야가 없어 통째로 안 짓음
		private void BuildCombatViewSettings(VisualElement parent)
		{
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				return;

			Label header = new Label("전투 시야");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int styleIndex = System.Array.IndexOf(COMBAT_VIEW_STYLE_CHOICES, CombatViewSettings.Style);
			parent.Add(CreateStepSlider("전투 시야 스타일", COMBAT_VIEW_STYLE_CHOICES.Length, styleIndex, index => COMBAT_VIEW_STYLE_NAMES[index], ChooseCombatViewStyle, out Slider _, out Label _));

			combatViewNote = new Label(COMBAT_VIEW_STYLE_NOTES[styleIndex]);
			combatViewNote.AddToClassList("wm-setting-note");
			parent.Add(combatViewNote);

			int engageIndex = System.Array.IndexOf(SHOULDER_ENGAGE_CHOICES, CombatViewSettings.Engage);
			parent.Add(CreateStepSlider("어깨 시점을 쓰는 때", SHOULDER_ENGAGE_CHOICES.Length, engageIndex, index => SHOULDER_ENGAGE_NAMES[index], index => CombatViewSettings.Engage = SHOULDER_ENGAGE_CHOICES[index], out Slider _, out Label _));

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
		private void ChooseCombatViewStyle(int index)
		{
			CombatViewSettings.Style = COMBAT_VIEW_STYLE_CHOICES[index];
			combatViewNote.text = COMBAT_VIEW_STYLE_NOTES[index];
		}

		private void ChooseShoulderSide(int index)
		{
			ShoulderSide side = SHOULDER_SIDE_CHOICES[index];
			CombatViewSettings.Side = side;
			shoulderOffsetSlider.SetEnabled(side != ShoulderSide.Center);
		}

		private void ChooseShoulderOffset(int index) => CombatViewSettings.OffsetStep = index;
	}
}
