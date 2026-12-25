using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 캐릭터 표현 설정. 3D 모델 (기본) 또는 2D 픽셀, 3D 일 때 어느 모델인지. 값 목록과 해석은 PlayerAvatarModels
	// 바꾸면 바로 적용: 값이 달라지면 Changed 가 울리고 PlayerObject 가 그 자리에서 모습을 다시 입음. 모델 고르기는 개발자 설정이라 개발 모드에서만 효력
	public static class PlayerAvatarSettings
	{
		private const string USE_3D_KEY = "WM.PlayerAvatar.Use3D";
		private const string MODEL_ID_KEY = "WM.PlayerAvatar.ModelOverrideId";

		private static bool? cachedUse3D;
		private static string cachedModelId;

		/// <summary> 저장값을 다시 읽게 함. 플레이 시작과 시험에서 </summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void ResetStaticState()
		{
			cachedUse3D = null;
			cachedModelId = null;
		}

		/// <summary> 표현이나 고른 모델이 실제로 달라진 직후 한 번 </summary>
		public static event Action Changed = delegate { };

		// 3D 모델 (true, 기본) 또는 2D 픽셀 (false)
		public static bool Use3D
		{
			get => cachedUse3D ?? (cachedUse3D = PlayerPrefs.GetInt(USE_3D_KEY, 1) == 1).Value;
			set
			{
				if (Use3D == value)
					return;
				cachedUse3D = value;
				PlayerPrefs.SetInt(USE_3D_KEY, value ? 1 : 0);
				PlayerPrefs.Save();
				Changed();
			}
		}

		// 고른 3D 모델의 Id. 빈 글자는 조작 인형의 모델을 따름 (기본). 저장값이 목록에 없거나 개발 모드가 꺼져 있어도 같음 (PlayerAvatarModels.Resolve)
		public static string ModelId
		{
			get => cachedModelId ?? (cachedModelId = PlayerPrefs.GetString(MODEL_ID_KEY, string.Empty));
			set
			{
				string normalized = value ?? string.Empty;
				if (ModelId == normalized)
					return;
				cachedModelId = normalized;
				PlayerPrefs.SetString(MODEL_ID_KEY, normalized);
				PlayerPrefs.Save();
				Changed();
			}
		}

		// 두 설정을 함께 바꿀 때 단일 플러시로 묶어 저장
		public static void Apply(bool use3D, string modelId)
		{
			string normalized = modelId ?? string.Empty;
			bool changed = false;
			if (Use3D != use3D)
			{
				cachedUse3D = use3D;
				PlayerPrefs.SetInt(USE_3D_KEY, use3D ? 1 : 0);
				changed = true;
			}
			if (ModelId != normalized)
			{
				cachedModelId = normalized;
				PlayerPrefs.SetString(MODEL_ID_KEY, normalized);
				changed = true;
			}
			if (changed)
			{
				PlayerPrefs.Save();
				Changed();
			}
		}
	}
}
