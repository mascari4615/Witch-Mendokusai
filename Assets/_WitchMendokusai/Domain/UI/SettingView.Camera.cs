using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 시점 묶음: 자유 시점 (마우스로 돌림) 과 고정 시점 (Q/E 로 돌림) 중 고름. 값은 CameraViewSettings.
	// 부르는 곳은 환경설정 탭을 짓는 BuildGeneralContent 한 줄 (BuildCameraSettings(content))
	public partial class SettingView
	{
		private static readonly CameraControlMode[] CAMERA_VIEW_CHOICES = { CameraControlMode.MouseLook, CameraControlMode.PointAndClick };
		private static readonly string[] CAMERA_VIEW_NAMES = { "자유 시점", "고정 시점 (Q/E 회전)" };
		private static readonly string[] CAMERA_VIEW_NOTES =
		{
			"마우스를 움직여 시점을 돌립니다. Tab 을 누르는 동안은 마우스가 풀려 메뉴를 누를 수 있습니다.",
			"Q, E 로 시점을 돌립니다. 마우스는 늘 화면을 가리키는 데 쓰입니다.",
		};

		private Label cameraViewNote;

		// 첫 요소는 머리글이어야 함 (BuildSections). 폰과 손가락 조작에는 마우스 시점이 없어 통째로 안 짓음
		private void BuildCameraSettings(VisualElement parent)
		{
			if (Application.isMobilePlatform || inputManager.IsTouchMode)
				return;

			Label header = new Label("시점");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			int current = System.Array.IndexOf(CAMERA_VIEW_CHOICES, CameraViewSettings.ControlMode);
			parent.Add(CreateStepSlider("시점 방식", CAMERA_VIEW_CHOICES.Length, current, index => CAMERA_VIEW_NAMES[index], ChooseCameraView, out Slider _, out Label _));

			cameraViewNote = new Label(CAMERA_VIEW_NOTES[current]);
			cameraViewNote.AddToClassList("wm-setting-note");
			parent.Add(cameraViewNote);
		}

		// 저장하고, 카메라가 있는 씬이면 바로 적용. 시작 화면처럼 카메라가 없으면 다음 씬의 카메라가 저장값을 읽음
		private void ChooseCameraView(int index)
		{
			CameraControlMode mode = CAMERA_VIEW_CHOICES[index];
			CameraViewSettings.ControlMode = mode;
			cameraViewNote.text = CAMERA_VIEW_NOTES[index];
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager))
				cameraManager.ApplyViewSetting(mode);
		}
	}
}
