namespace WitchMendokusai
{
	/// <summary>
	/// 시점별 플레이어 이동 속도 배율 (사용자 2026-12-02 요청, 3D 에서 기본 이동속도가 느리게 느껴짐)
	/// - 자유 시점 (마우스로 시선 회전) 은 앞뒤 이동이 시선 방향과 겹쳐 화면에서 덜 움직여 보임. 그만큼 보정
	/// - 고정 시점은 1배. 자유 위치 카메라 (부감, 투기장, 개척) 도 추적 시점이 아니라 1배
	/// - 배율 값은 Player 의 인스펙터에 있고, 이 클래스는 선택만 하는 순수 함수
	/// </summary>
	public static class ViewSpeedScale
	{
		public const float NEUTRAL = 1f;

		public static float Resolve(CameraControlMode controlMode, bool isFreePositionCamera, float freeLookMultiplier)
			=> controlMode == CameraControlMode.MouseLook && isFreePositionCamera == false
				? freeLookMultiplier
				: NEUTRAL;
	}
}
