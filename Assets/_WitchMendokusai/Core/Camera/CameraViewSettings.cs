using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 시점 설정. 자유 시점 (마우스로 돌림, 기본) 또는 고정 시점 (Q/E 로 돌림) 선택
	/// 값은 PlayerPrefs, 고르는 화면은 설정 창의 환경설정 탭. 두 시점은 CameraControlMode 로 그대로 대응.
	/// 저장값은 CameraControlMode 의 정수. 열거형 번호는 저장값이라 변경 금지
	/// </summary>
	public static class CameraViewSettings
	{
		private const string CONTROL_MODE_KEY = "WM.CameraView.ControlMode";

		/// <summary> 고른 적 없을 때의 시점. 자유 시점 </summary>
		public const CameraControlMode DEFAULT_MODE = CameraControlMode.MouseLook;

		public static CameraControlMode ControlMode
		{
			get => Load(CONTROL_MODE_KEY);
			set => Save(CONTROL_MODE_KEY, value);
		}

		/// <summary> 키를 받는 읽기. 시험이 자기 키로 실제 저장값을 건드리지 않게 열어 둠 </summary>
		public static CameraControlMode Load(string key)
			=> Decode(PlayerPrefs.GetInt(key, (int)DEFAULT_MODE));

		/// <summary> 키를 받는 쓰기. 바로 저장해 강제 종료에도 남김 </summary>
		public static void Save(string key, CameraControlMode mode)
		{
			PlayerPrefs.SetInt(key, (int)mode);
			PlayerPrefs.Save();
		}

		/// <summary> 저장된 정수를 시점으로. 모르는 번호 (옛 빌드, 손으로 고친 값) 는 기본 시점 </summary>
		public static CameraControlMode Decode(int stored)
			=> stored == (int)CameraControlMode.PointAndClick ? CameraControlMode.PointAndClick
			: stored == (int)CameraControlMode.MouseLook ? CameraControlMode.MouseLook
			: DEFAULT_MODE;
	}
}
