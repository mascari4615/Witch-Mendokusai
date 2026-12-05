using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 몬스터 표현 설정. 3D 모델 (기본) 또는 2D 픽셀. 값은 PlayerPrefs, 화면은 설정 창의 환경설정 탭
	// - 3D 몸 (Monster.BodyPrefab3D) 이 없는 몬스터는 어느 쪽이든 2D 로 나옴
	// - 바꾸면 바로 적용: 값이 달라지면 Changed 가 울리고, 나와 있는 몬스터 (MonsterObject) 가 그 자리에서 몸을 바꿔 끼움. 도감은 열 때마다 읽음
	public static class MonsterViewSettings
	{
		private const string USE_3D_KEY = "WM.Monster.Use3D";

		/// <summary> 표현이 실제로 달라진 직후 한 번 </summary>
		public static event Action Changed = delegate { };

		// 3D 모델 (true, 기본) 또는 2D 픽셀 (false)
		public static bool Use3D
		{
			get => PlayerPrefs.GetInt(USE_3D_KEY, 1) == 1;
			set
			{
				if (Use3D == value)
					return;
				PlayerPrefs.SetInt(USE_3D_KEY, value ? 1 : 0);
				PlayerPrefs.Save();
				Changed();
			}
		}

		// 지금 설정과 자료로 쓸 3D 몸. null 이면 2D 몸 그대로
		public static GameObject ResolveBody(GameObject bodyPrefab3D) => ResolveBody(bodyPrefab3D, Use3D);

		public static GameObject ResolveBody(GameObject bodyPrefab3D, bool use3D) => use3D ? bodyPrefab3D : null;
	}
}
