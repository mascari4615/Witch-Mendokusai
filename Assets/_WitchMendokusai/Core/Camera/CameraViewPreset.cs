namespace WitchMendokusai
{
	/// <summary>
	/// 사용자가 카메라 퀵 메뉴 (Tab 꾹) 에서 고르는 시점 세 가지. 저장값을 따로 두지 않고 기존 두 설정 (조작 방식, 전투 시야 스타일) 의 조합으로 정함
	/// Free: 일반 자유 시점 (마우스로 돌림, 평소 카메라). TopDown: 탑뷰 (위에서 내려다보는 고정 시점, Q/E 회전, 기존 뱀서류 시점). Shoulder: TPS 어깨 너머 (마우스로 돌림)
	/// </summary>
	public enum CameraViewPreset
	{
		Free = 0,
		TopDown = 1,
		Shoulder = 2,
	}

	public static class CameraViewPresets
	{
		public static readonly CameraViewPreset[] ALL = { CameraViewPreset.Free, CameraViewPreset.TopDown, CameraViewPreset.Shoulder };

		public static string Name(CameraViewPreset preset) => preset switch
		{
			CameraViewPreset.TopDown => "탑뷰",
			CameraViewPreset.Shoulder => "TPS",
			_ => "자유 시점",
		};

		public static string Note(CameraViewPreset preset) => preset switch
		{
			CameraViewPreset.TopDown => "위에서 내려다봅니다. Q, E 로 돌리고 마우스는 화면을 가리킵니다.",
			CameraViewPreset.Shoulder => "캐릭터 어깨 너머로 둘러보고 화면 중앙을 겨눕니다.",
			_ => "마우스로 시점을 돌립니다. 평소 카메라입니다.",
		};

		/// <summary> 순수 판정 (시험용). 조작 방식이 고정이면 탑뷰, 아니면 스타일이 어깨 너머일 때 TPS, 그 밖은 자유 </summary>
		public static CameraViewPreset Resolve(CameraControlMode controlMode, CombatViewStyle style)
			=> controlMode == CameraControlMode.PointAndClick ? CameraViewPreset.TopDown
			: style == CombatViewStyle.Shoulder ? CameraViewPreset.Shoulder
			: CameraViewPreset.Free;

		public static CameraViewPreset Current => Resolve(CameraViewSettings.ControlMode, CombatViewSettings.Style);
	}
}
