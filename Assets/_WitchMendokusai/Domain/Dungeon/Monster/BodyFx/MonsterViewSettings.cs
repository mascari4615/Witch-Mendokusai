using UnityEngine;

namespace WitchMendokusai
{
	// 몬스터 표현 설정. 3D 모델 (기본) 또는 2D 픽셀. 값은 PlayerPrefs, 화면은 설정 창의 환경설정 탭
	// - 3D 몸 (Monster.BodyPrefab3D) 이 없는 몬스터는 어느 쪽이든 2D 로 나옴
	// - 바꾼 값은 다음에 나오는 몬스터부터 적용 (MonsterObject.OnEnable 이 읽음). 지금 있는 몬스터는 그대로
	public static class MonsterViewSettings
	{
		private const string USE_3D_KEY = "WM.Monster.Use3D";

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

		// 지금 설정과 자료로 쓸 3D 몸. null 이면 2D 몸 그대로
		public static GameObject ResolveBody(GameObject bodyPrefab3D) => ResolveBody(bodyPrefab3D, Use3D);

		public static GameObject ResolveBody(GameObject bodyPrefab3D, bool use3D) => use3D ? bodyPrefab3D : null;
	}
}
