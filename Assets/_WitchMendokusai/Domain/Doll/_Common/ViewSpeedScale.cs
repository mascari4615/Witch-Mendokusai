namespace WitchMendokusai
{
	/// <summary>
	/// 시점별 플레이어 이동 속도 배율 (사용자 2026-12-02 요청, 3D 에서 기본 이동속도가 느리게 느껴짐)
	/// - 자유 시점 (마우스로 시선 회전) 에서만 배율이 걸림. 근거는 체감 보정
	///   카메라 기본 각도는 던전 40도, 어드벤처 25도이고 시점 설정과 무관하게 같음. 자유 시점은 마우스 Y 로 pitch 를 바꾸므로
	///   배율은 pitch 가 기본각 근처일 때만 맞는 보정이고, pitch 를 많이 바꾸면 어긋남
	/// - 고정 시점은 1배. 자유 위치 카메라 (부감, 투기장, 개척) 도 추적 시점이 아니라 1배
	/// - 터치 모드 (폰) 는 1배. 시점 항목이 설정창에 없어 사용자가 되돌릴 방법이 없음
	/// - 전투 시야의 어깨 시점은 1배. 배율은 40도 시점 보정치라 가까운 어깨 카메라에서는 과함 (사용자 2026-12-02)
	/// - 배율 값은 Player 의 인스펙터에 있고, 이 클래스는 선택만 하는 순수 함수
	/// </summary>
	public static class ViewSpeedScale
	{
		public const float NEUTRAL = 1f;

		public static float Resolve(CameraControlMode controlMode, bool isFreePositionCamera, bool isTouchMode, bool isShoulderView, float freeLookMultiplier)
			=> controlMode == CameraControlMode.MouseLook && isFreePositionCamera == false && isTouchMode == false && isShoulderView == false
				? freeLookMultiplier
				: NEUTRAL;
	}
}
