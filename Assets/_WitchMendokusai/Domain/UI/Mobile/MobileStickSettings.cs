using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 화면 스틱을 기울인 양을 걷는 속도로 쓸지 고르는 기기 설정 (사용자 2026-11-30).
	///
	/// ★ 켜짐 (기본): 기울인 만큼 속도. 살짝 밀면 천천히
	/// ★ 꺼짐: 죽은 구역만 넘으면 방향만 읽어 늘 최대 속도. 엄지 위치에 따라 속도가 들쭉날쭉한 것이 싫은 사람용
	/// ★ 저장 파일이 아니라 PlayerPrefs: 손에 딸린 값이라 기기마다 다름 (MobileLayoutStore 와 같은 이유)
	/// </summary>
	public static class MobileStickSettings
	{
		private const string ANALOG_SPEED_KEY = "WM.Mobile.Stick.AnalogSpeed";

		public static bool AnalogSpeed
		{
			get => PlayerPrefs.GetInt(ANALOG_SPEED_KEY, 1) == 1;
			set => PlayerPrefs.SetInt(ANALOG_SPEED_KEY, value ? 1 : 0);
		}

		/// <summary> 죽은 구역을 넘은 스틱 값을 설정에 맞게 바꿈. 꺼짐이면 길이 1 </summary>
		public static Vector2 ApplySpeedMode(Vector2 stick) => AnalogSpeed ? stick : stick.normalized;
	}
}
