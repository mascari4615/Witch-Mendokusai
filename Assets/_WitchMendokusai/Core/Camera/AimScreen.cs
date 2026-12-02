using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// "조준하는 화면 위치". 중앙 조준 중에는 크로스헤어가 있는 화면 중앙, 아니면 포인터 위치.
	/// 월드 좌표 없이 뜨는 글자 (경고 등) 가 잠긴 마우스 자리가 아니라 크로스헤어 옆에 뜨게 함.
	/// Core 가 Domain 의 카메라를 못 알아서 중앙 조준 여부는 CameraManager 가 매 프레임 IsCenterAim 에 씀
	/// </summary>
	public static class AimScreen
	{
		public static bool IsCenterAim { get; set; }

		public static Vector2 Position(InputManager inputManager)
			=> IsCenterAim
				? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
				: inputManager.MouseScreenPosition;
	}
}
