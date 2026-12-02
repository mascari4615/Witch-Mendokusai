using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// "조준하는 화면 위치". 중앙 조준 중에는 크로스헤어가 있는 화면 중앙, 아니면 포인터 위치.
	/// 월드 좌표 없이 뜨는 글자 (경고 등) 가 잠긴 마우스 자리가 아니라 크로스헤어 옆에 뜨게 함
	/// </summary>
	public static class AimScreen
	{
		public static Vector2 Position(InputManager inputManager)
			=> CameraManager.TryGetExistingInstance(out CameraManager cameraManager) && cameraManager.IsCenterAimActive
				? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
				: inputManager.MouseScreenPosition;
	}
}
