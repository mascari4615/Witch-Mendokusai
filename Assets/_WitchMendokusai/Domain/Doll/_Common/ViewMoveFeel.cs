namespace WitchMendokusai
{
	/// <summary>
	/// 시점별 이동 조작감 선택 (사용자 2026-12-03 요청, 기준 게임과 같은 조작감). 옛 ViewSpeedScale (자유 시점 이동 배율 1.5) 를 대체
	/// - 3D 자유 시점 (마우스로 시선 회전, 추적 카메라) 에서만 조작감 묶음 (MoveFeelProfile) 이 걸림. 던전, 마을, 어깨 시점 모두 같음
	/// - 고정 시점 (PointAndClick), 자유 위치 카메라 (부감, 투기장, 개척), 터치 모드 (폰) 는 기존 이동 값 그대로
	///   터치 모드는 시점 항목이 설정창에 없어 사용자가 되돌릴 방법이 없고 달리기 버튼이 따로 있어서 제외
	/// - 값은 Player 의 인스펙터에 있고, 이 클래스는 선택만 하는 순수 함수
	/// </summary>
	public static class ViewMoveFeel
	{
		public static bool AppliesTo(CameraControlMode controlMode, bool isFreePositionCamera, bool isTouchMode)
			=> controlMode == CameraControlMode.MouseLook && isFreePositionCamera == false && isTouchMode == false;

		public static MoveFeel Resolve(CameraControlMode controlMode, bool isFreePositionCamera, bool isTouchMode, MoveFeelProfile profile)
			=> AppliesTo(controlMode, isFreePositionCamera, isTouchMode) ? profile.Resolve() : MoveFeel.None;
	}
}
