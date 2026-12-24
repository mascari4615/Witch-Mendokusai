using UnityEditor;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방 놀이에 바로 들어가는 개발 메뉴. 정식 문은 티메토 허브</summary>
	public static class RoomGamesDevLauncher
	{
		[MenuItem("WM/RoomGames/Enter Rent Day")]
		public static void EnterRentDay() => SetMode(GameMode.RentDay);

		[MenuItem("WM/RoomGames/Enter No Work")]
		public static void EnterNoWork() => SetMode(GameMode.NoWork);

		[MenuItem("WM/RoomGames/Exit Mode")]
		public static void ExitMode() => SetMode(GameMode.Default);

		private static void SetMode(GameMode mode)
		{
			if (GameModeManager.TryGetExistingInstance(out GameModeManager gameModeManager) == false)
			{
				Debug.LogWarning($"{nameof(RoomGamesDevLauncher)}: World 를 Play 로 부팅한 뒤 실행");
				return;
			}
			gameModeManager.SetMode(mode);
		}
	}
}
