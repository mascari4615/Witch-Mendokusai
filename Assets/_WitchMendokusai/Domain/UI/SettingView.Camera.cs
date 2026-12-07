using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 시점 묶음: 자유 시점, 탑뷰, TPS 중 고름 (게임 중 Tab 꾹 퀵 메뉴와 같은 선택). 값은 CameraViewPresets 가 기존 두 설정으로 저장.
	// 부르는 곳은 환경설정 탭을 짓는 BuildGeneralContent 한 줄 (BuildCameraSettings(content))
	public partial class SettingView
	{
		private Label cameraViewNote;

		// 첫 요소는 머리글이어야 함 (BuildSections). 폰과 손가락 조작에는 마우스 시점이 없어 통째로 안 짓음
		private void BuildCameraSettings(VisualElement parent)
		{
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				return;

			Label header = new Label(WMLoc.UI("setting.camera.header"));
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int current = System.Array.IndexOf(CameraViewPresets.ALL, CameraViewPresets.Current);
			parent.Add(CreateStepSlider(WMLoc.UI("setting.camera.mode"), CameraViewPresets.ALL.Length, current, index => CameraViewPresets.Name(CameraViewPresets.ALL[index]), ChooseCameraView, out Slider _, out Label _));

			cameraViewNote = new Label(CameraViewPresets.Note(CameraViewPresets.ALL[current]));
			cameraViewNote.AddToClassList("wm-setting-note");
			parent.Add(cameraViewNote);

			Label tabNote = new Label("게임 중 Tab 을 누르고 있으면 가운데에 시점 퀵 메뉴가 열립니다. 전투 중에 시점이 저절로 바뀌지 않습니다.");
			tabNote.AddToClassList("wm-setting-note");
			parent.Add(tabNote);
		}

		private void ChooseCameraView(int index)
		{
			CameraViewPreset preset = CameraViewPresets.ALL[index];
			CameraViewPresetSwitch.Apply(preset);
			cameraViewNote.text = CameraViewPresets.Note(preset);
		}
	}
}
