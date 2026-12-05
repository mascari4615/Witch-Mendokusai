namespace WitchMendokusai
{
	/// <summary> 고른 시점 (CameraViewPreset) 을 기존 두 설정에 저장하고 카메라에 바로 적용. 퀵 메뉴와 설정 창이 같이 씀 </summary>
	public static class CameraViewPresetSwitch
	{
		/// <summary> 카메라가 없는 씬 (시작 화면) 이면 저장만. 다음 씬의 카메라가 저장값을 읽음 </summary>
		public static void Apply(CameraViewPreset preset)
		{
			CameraControlMode controlMode = preset == CameraViewPreset.TopDown ? CameraControlMode.PointAndClick : CameraControlMode.MouseLook;
			CombatViewStyle style = preset == CameraViewPreset.Shoulder ? CombatViewStyle.Shoulder : CombatViewStyle.Quarter;
			CameraViewSettings.ControlMode = controlMode;
			CombatViewSettings.Style = style;
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager))
				cameraManager.ApplyViewSetting(controlMode);
		}
	}
}
