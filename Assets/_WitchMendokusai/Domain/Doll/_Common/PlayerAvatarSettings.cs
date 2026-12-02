using UnityEngine;

namespace WitchMendokusai
{
	// 캐릭터 표현 설정. 3D 모델 (기본) 또는 2D 픽셀, 3D 일 때 어느 모델인지. 값 목록과 해석은 PlayerAvatarModels
	// 바꾼 값은 다음 플레이어 생성부터 적용 (PlayerObject 가 처음 Init 될 때 한 번 읽음). 모델 고르기는 개발자 설정이라 개발 모드에서만 효력
	public static class PlayerAvatarSettings
	{
		private const string USE_3D_KEY = "WM.PlayerAvatar.Use3D";
		private const string MODEL_ID_KEY = "WM.PlayerAvatar.ModelId";

		// 3D 모델 (true, 기본) 또는 2D 픽셀 (false)
		public static bool Use3D
		{
			get => PlayerPrefs.GetInt(USE_3D_KEY, 1) == 1;
			set
			{
				PlayerPrefs.SetInt(USE_3D_KEY, value ? 1 : 0);
				PlayerPrefs.Save();
			}
		}

		// 고른 3D 모델의 Id. 빈 글자는 고른 적 없음 (기본 모델). 저장값이 목록에 없거나 개발 모드가 꺼져 있으면 PlayerAvatarModels.Resolve 가 기본으로 돌림
		public static string ModelId
		{
			get => PlayerPrefs.GetString(MODEL_ID_KEY, string.Empty);
			set
			{
				PlayerPrefs.SetString(MODEL_ID_KEY, value);
				PlayerPrefs.Save();
			}
		}
	}
}
