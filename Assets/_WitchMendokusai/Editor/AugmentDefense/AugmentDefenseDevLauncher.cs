using UnityEditor;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>증강 타워 디펜스에 바로 들어가는 개발 메뉴. 정식 문은 티메토 허브</summary>
	public static class AugmentDefenseDevLauncher
	{
		[MenuItem("WM/AugmentDefense/Enter Mode")]
		public static void EnterMode() => SetMode(GameMode.AugmentDefense);

		[MenuItem("WM/AugmentDefense/Exit Mode")]
		public static void ExitMode() => SetMode(GameMode.Default);

		private static void SetMode(GameMode mode)
		{
			if (GameModeManager.TryGetExistingInstance(out GameModeManager gameModeManager) == false)
			{
				Debug.LogWarning($"{nameof(AugmentDefenseDevLauncher)}: World 를 Play 로 부팅한 뒤 실행");
				return;
			}
			gameModeManager.SetMode(mode);
		}
	}
}
